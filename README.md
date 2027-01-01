# MotoManual AI

A small learning project for asking questions about a motorcycle using its owner manual. The application is built in phases to make the steps behind retrieval-augmented generation (RAG) easier to understand.

## Current status: Phase 4

The Angular page includes a collapsed developer toolbox for inspecting PDF chunks, generating embeddings with local Ollama, explicitly storing chunks in ChromaDB, and searching the top three chunks for a question filtered by bike and model. Chat questions still receive the Phase 1 hardcoded response; answer generation is not implemented.

## Technology

- Angular 22 with TypeScript and plain CSS
- ASP.NET Core Web API on .NET 10
- PdfPig 0.1.16 for PDF text extraction
- Ollama with the `nomic-embed-text` embedding model
- ChromaDB 1.5.9 for local vector storage and similarity search

PdfPig is used because the backend needs to extract text from individual PDF pages while retaining their page numbers. No PDF text extraction package was used in Phase 1.

## Prerequisites

- .NET 10 SDK
- Node.js supported by Angular 22: 22.22.3+, 24.15.0+, or 26+
- npm
- Ollama
- Docker Engine (to run ChromaDB)

Angular does not support odd-numbered Node.js releases such as Node 23. Ollama should have the `nomic-embed-text` model downloaded.

## Project structure

```text
MotoManualAI/
├── backend/       ASP.NET Core API and PDF processing
├── frontend/      Angular application
├── manuals/       Place the manually supplied PDF here
└── README.md
```

PDF files in `manuals/` are ignored by Git.

## Run locally

Place a text-based PDF manual in `manuals/`. Download the embedding model once:

```bash
ollama pull nomic-embed-text
```

Start ChromaDB in Docker from the repository root. The `chroma_data` folder keeps the indexed collection when the container stops:

```bash
mkdir -p chroma_data
docker run -d --name moto-manual-chroma \
  -p 8000:8000 \
  -v "$(pwd)/chroma_data:/data" \
  chromadb/chroma:1.5.9
```

Ollama must be running at `http://localhost:11434`. If it is not already running through the Ollama application, start it in a terminal:

```bash
ollama serve
```

Then, in another terminal, start the API from the repository root:

```bash
cd backend
dotnet run --urls http://localhost:5000
```

In a second terminal, start Angular:

```bash
cd frontend
npm install
npm start
```

Open <http://localhost:4200>. The API allows development requests from that Angular origin.

Expand **Developer toolbox: inspect PDF chunks**, select a bike and model above it, and enter the PDF filename. The Honda CB350RS manual filename is pre-filled as `cb350rs.pdf`.

- Choose **Index and inspect chunks** to extract and display chunks without Ollama.
- Enter a sample question and choose **Generate embeddings** to send every chunk and that question to Ollama. The toolbox shows each vector's dimension count and first five values.
- Choose **Store chunks in ChromaDB** to extract the PDF, generate embeddings, and upsert the chunks. Stable chunk IDs make repeated indexing update existing IDs instead of creating duplicates.
- Choose **Search top 3 chunks** to embed the sample question and search only the selected bike and model. Each result shows its chunk text, manual, page, and cosine distance.

The manual indexing, embedding preview, and ChromaDB storage buttons each process the PDF independently. Full vectors are not returned to Angular; stored vectors and chunk metadata live in ChromaDB.

## Index and inspect a PDF

Indexing is an explicit API request; asking a chat question does not read or re-index the PDF.

```bash
curl -X POST http://localhost:5000/api/manual/index \
  -H "Content-Type: application/json" \
  -d '{"manualFileName":"cb350rs.pdf","bike":"Honda","model":"CB350RS"}'
```

The API response includes `manual`, `bike`, `model`, `totalChunks`, and a `chunks` array. Each chunk includes a unique ID, its bike and model, manual filename, one-based PDF page number, and extracted text. The response contains the extracted text, so large manuals can produce a large response.

The developer toolbox calls this same endpoint and displays the returned chunk IDs, page numbers, character counts, and text. It keeps the response in browser memory and renders 10 chunks at a time; the backend does not persist the chunks.

## Generate embeddings

The embedding endpoint re-extracts and chunks the PDF, then sends the chunks and sample question to Ollama's local `/api/embed` endpoint:

```bash
curl -X POST http://localhost:5000/api/manual/embed \
  -H "Content-Type: application/json" \
  -d '{"manualFileName":"cb350rs.pdf","bike":"Honda","model":"CB350RS","sampleQuestion":"How do I adjust the chain?"}'
```

The response includes the embedding model name, the vector dimension count and first five values for the sample question, plus the same preview for each manual chunk. The complete embedding vectors are used only for this demonstration and are discarded; they are not saved in a vector database.

The vector dimension count is the number of numeric values returned for a text. Together, those values are the model's numeric representation of the text; individual dimensions do not correspond to named concepts that we can interpret directly.

The Ollama URL, model name, and HTTP timeout are configured in `backend/appsettings.json` under `Ollama`.

If the file is missing, the API returns `404`. A PDF with no extractable text returns `422`; scanned PDFs are not supported because OCR is outside this phase. The file name must refer to a PDF directly inside `manuals/`, not a path.

## Store and search vectors

Use the toolbox's **Store chunks in ChromaDB** action or call the endpoint directly. This explicitly re-extracts and chunks the named PDF, obtains one embedding per chunk from Ollama, and upserts the chunks and their metadata into the `moto_manual_chunks` collection:

```bash
curl -X POST http://localhost:5000/api/vector/store \
  -H "Content-Type: application/json" \
  -d '{"manualFileName":"cb350rs.pdf","bike":"Honda","model":"CB350RS"}'
```

Search by sending a question and the exact bike/model metadata values. Search does not index a PDF:

```bash
curl -X POST http://localhost:5000/api/vector/search \
  -H "Content-Type: application/json" \
  -d '{"bike":"Honda","model":"CB350RS","question":"How do I adjust the chain?"}'
```

The response contains at most three results (`Chroma:TopK`), each with its stable chunk ID, manual filename, page, text, and distance. Bike and model are exact metadata filters, so a search for an unsupported or differently named model cannot return another model's chunks.

The collection uses cosine distance. A lower distance means a closer vector match; it is **not** a confidence score and does not prove that a chunk answers the question. No relevance threshold or LLM answer generation is implemented in this phase.

Configure ChromaDB's URL, tenant, database, collection name, top-K count, and timeout in `backend/appsettings.json` under `Chroma`. Stop and start the local container without removing its `chroma_data` bind-mounted files to preserve indexed data. To stop the container, run `docker stop moto-manual-chroma`; restart it with `docker start moto-manual-chroma`.

## Chunk size and overlap

Chunking uses character counts as a simple stand-in for tokens. The defaults are 2,000 characters per chunk and 200 characters of overlap, roughly approximating 500 and 50 tokens respectively. Characters and tokens are not equivalent: token sizes vary with language and text. Each page is chunked independently, so a chunk never combines text from different pages.

Change these values in `backend/appsettings.json`:

```json
"Chunking": {
  "ChunkSizeCharacters": 2000,
  "OverlapCharacters": 200
}
```

The PDF directory is configured as `Manuals:Directory` and defaults to `../manuals` relative to the backend project.

## Test

Build the backend:

```bash
dotnet build backend/MotoManualAI.csproj
```

Build and test the frontend:

```bash
cd frontend
npm run build
npm test -- --watch=false
```

The Phase 1 chat endpoint remains available at `POST /api/chat/ask` and still returns a fixed demonstration response:

```bash
curl -X POST http://localhost:5000/api/chat/ask \
  -H "Content-Type: application/json" \
  -d '{"bike":"Honda","model":"CB350RS","question":"How do I lubricate the chain?"}'
```

## Current application flow

```mermaid
flowchart LR
    PDF[PDF in manuals folder] -->|explicit index request| API[POST /api/manual/index]
    API --> EXTRACT[Extract text by page]
    EXTRACT --> CHUNK[Create fixed-size overlapping chunks]
    CHUNK --> RESPONSE[Return chunk metadata and text]
    TOOLBOX[Angular developer toolbox] --> API
    RESPONSE --> INSPECT[Show 10 chunks at a time]
```

The Phase 3 embedding preview flow is separate from vector storage:

```mermaid
flowchart LR
    PDF[PDF in manuals folder] --> EXTRACT[Extract and chunk text]
    EXTRACT -->|chunks plus sample question| API[POST /api/manual/embed]
    API --> OLLAMA[Local Ollama nomic-embed-text]
    OLLAMA --> VECTORS[Generate numeric vectors]
    VECTORS --> PREVIEW[Show dimensions and first five values]
```

Phase 4 storage and search flow:

```mermaid
flowchart LR
    UI[Angular developer toolbox] -->|explicit store| STORE[POST /api/vector/store]
    STORE --> PDF[Extract PDF and chunk by page]
    PDF --> EMBED[Ollama embeds chunks]
    EMBED --> UPSERT[Upsert IDs, vectors, text, and metadata]
    UPSERT --> CHROMA[(ChromaDB)]
    UI -->|question plus selected bike/model| SEARCH[POST /api/vector/search]
    SEARCH --> QEMBED[Ollama embeds question]
    QEMBED --> QUERY[ChromaDB top 3 with bike/model filter]
    CHROMA --> QUERY
    QUERY --> RESULTS[Show matching chunks and cosine distances]
```

Chat remains a separate Phase 1 flow:

```mermaid
flowchart LR
    UI[Angular page] --> CHAT[POST /api/chat/ask]
    CHAT --> FIXED[Hardcoded response]
    FIXED --> UI
```

## Limitations

- No motorcycle manual is included. Add a text-based PDF yourself before testing successful extraction.
- Scanned/image-only PDFs have no extractable text and return an error; OCR is not implemented.
- The Phase 2 inspection endpoint returns chunks without saving them; the explicit Phase 4 store action persists them in ChromaDB.
- Embedding preview vectors are not saved, but the separate Phase 4 store action persists vectors, chunk text, and metadata in ChromaDB.
- The developer toolbox receives the full chunk response in browser memory even though it renders only 10 chunks at a time.
- Chat does not use the PDF; its response remains hardcoded and must not be treated as motorcycle guidance.
- ChromaDB search returns the nearest three chunks, but distance is not a relevance guarantee. Relevance checks and grounded answer generation are not implemented.
- Docker deployment is not implemented.

The next phase will add relevance checking and grounded answers from retrieved chunks using Ollama's chat model. It will not add Docker deployment.
