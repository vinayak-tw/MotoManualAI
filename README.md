# MotoManual AI

A small learning project for asking questions about a motorcycle using its owner's manual. The application demonstrates the complete retrieval-augmented generation (RAG) flow: extract and chunk a PDF, create and store embeddings, retrieve relevant chunks, and generate an answer grounded in those chunks.

The Angular page includes a developer toolbox for inspecting chunks, previewing embeddings, storing vectors, and searching the selected manual. Chat retrieves up to three chunks for the selected bike and model, applies a cosine-distance relevance check, and asks local Ollama to answer using the manual excerpts only. Unsupported questions receive the manual fallback response.

## Technology

- Angular 22 with TypeScript and plain CSS
- ASP.NET Core Web API on .NET 10
- PdfPig 0.1.16 for PDF text extraction
- Ollama with `nomic-embed-text` for embeddings and `llama3.2` for grounded answer generation
- ChromaDB 1.5.9 for local vector storage and similarity search

PdfPig extracts text from individual PDF pages while retaining their page numbers.

## Prerequisites

- Git
- .NET 10 SDK ([Windows/macOS installer](https://dotnet.microsoft.com/download/dotnet/10.0))
- Node.js 24.15.0 or newer 24.x release and npm ([Node.js downloads](https://nodejs.org/en/download)); Angular 22 also supports Node.js 22.22.3+ and 26+
- Ollama ([Windows/macOS downloads](https://ollama.com/download))
- Docker Desktop ([Windows](https://docs.docker.com/desktop/setup/install/windows-install/) or [macOS](https://docs.docker.com/desktop/setup/install/mac-install/))

Use a supported even-numbered Node.js release; Angular 22 does not support odd-numbered releases such as Node 23. npm is installed with Node.js.

## Project structure

```text
MotoManualAI/
├── backend/       ASP.NET Core API and PDF processing
├── frontend/      Angular application
├── manuals/       Place your PDF manual here (manual PDFs are not included in Git)
├── chroma_data/   Local ChromaDB data, created on first run
└── README.md
```

PDF files in `manuals/` and local ChromaDB files in `chroma_data/` are ignored by Git.

## First-time setup (Windows and macOS)

Follow these steps after cloning the repository. Run commands in PowerShell on Windows or Terminal on macOS unless a step specifies otherwise.

### 1. Install and start the prerequisites

Install Git, the .NET 10 SDK, a supported Node.js release, Ollama, and Docker Desktop from the links above. Start Docker Desktop and the Ollama application after installation. Open a new terminal so the installed commands are on `PATH`.

Check that the tools are available:

```text
git --version
dotnet --version
node --version
npm --version
docker --version
ollama --version
```

### 2. Clone the repository

```bash
git clone https://github.com/vinayak-tw/MotoManualAI.git
cd MotoManualAI
```

These commands work in both macOS Terminal and Windows PowerShell.

### 3. Add a manual PDF

Manual PDFs are intentionally not committed to the repository. Copy a text-based PDF into the repository's `manuals/` folder. For the pre-filled toolbox example, name it `cb350rs.pdf`. In the UI, select **Honda** and **CB350RS**. If your PDF has another filename, enter that filename in the toolbox.

The backend does not index a PDF automatically. You will explicitly store it in step 8. Scanned/image-only PDFs are not supported because OCR is not implemented.

### 4. Download the Ollama models

With Ollama running, download the embedding model and chat model once:

```bash
ollama pull nomic-embed-text
ollama pull llama3.2
ollama list
```

If the Ollama application is not running the local service, start it in its own terminal with `ollama serve` and leave that terminal open.

### 5. Start ChromaDB

Make sure Docker Desktop says its engine is running. Run the command for your shell **from the repository root**. It creates the ignored `chroma_data/` folder and keeps Chroma's database files there.

**macOS Terminal:**

```bash
mkdir -p chroma_data
docker run -d --name moto-manual-chroma --restart unless-stopped \
  -p 8000:8000 \
  -v "$PWD/chroma_data:/data" \
  chromadb/chroma:1.5.9
```

**Windows PowerShell:**

```powershell
New-Item -ItemType Directory -Force .\chroma_data | Out-Null
$chromaDataPath = (Resolve-Path .\chroma_data).Path
docker run -d --name moto-manual-chroma --restart unless-stopped -p 8000:8000 -v "${chromaDataPath}:/data" chromadb/chroma:1.5.9
```

The container is configured to restart when Docker starts. If it already exists but is stopped, start it instead of running the creation command again:

```bash
docker start moto-manual-chroma
```

Confirm Chroma is responding before starting the API:

```bash
curl http://localhost:8000/api/v2/heartbeat
```

In Windows PowerShell, use `Invoke-RestMethod http://localhost:8000/api/v2/heartbeat` or `curl.exe` (PowerShell's `curl` may be an alias). If the API reports **Could not reach ChromaDB**, check that Docker Desktop and this container are running.

### 6. Start the .NET backend

Open a terminal at the repository root and run:

**macOS Terminal:**

```bash
cd backend
dotnet run --urls http://localhost:5000
```

**Windows PowerShell:**

```powershell
Set-Location .\backend
dotnet run --urls http://localhost:5000
```

Leave this terminal running. The first build may take longer while .NET restores the backend dependency.

### 7. Start the Angular frontend

Open a **second terminal** at the repository root:

**macOS Terminal:**

```bash
cd frontend
npm ci
npm start
```

**Windows PowerShell:**

```powershell
Set-Location .\frontend
npm ci
npm start
```

Open <http://localhost:4200>. Keep both the backend and frontend terminals running. The API allows development requests from that Angular origin.

### 8. Index the manual, then ask a question

In the UI:

1. Select **Honda** and **CB350RS**.
2. Expand **Developer toolbox: inspect PDF chunks**.
3. Confirm the PDF filename (default: `cb350rs.pdf`).
4. Click **Store chunks in ChromaDB** and wait for the success message. This extracts the PDF, creates embeddings, and stores chunks; repeating it updates the same chunk IDs.
5. Ask a manual question in the main question box and click **Send**. Chat searches stored chunks and does not index the PDF again.

On Windows PowerShell, you can perform the store and ask steps directly:

```powershell
$storeBody = @{
  manualFileName = "cb350rs.pdf"
  bike = "Honda"
  model = "CB350RS"
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/vector/store" -ContentType "application/json" -Body $storeBody

$questionBody = @{
  bike = "Honda"
  model = "CB350RS"
  question = "How do I adjust the chain?"
} | ConvertTo-Json
Invoke-RestMethod -Method Post -Uri "http://localhost:5000/api/chat/ask" -ContentType "application/json" -Body $questionBody
```

For macOS or other shells with `curl`, the equivalent requests are:

```bash
curl -X POST http://localhost:5000/api/vector/store \
  -H "Content-Type: application/json" \
  -d '{"manualFileName":"cb350rs.pdf","bike":"Honda","model":"CB350RS"}'

curl -X POST http://localhost:5000/api/chat/ask \
  -H "Content-Type: application/json" \
  -d '{"bike":"Honda","model":"CB350RS","question":"How do I adjust the chain?"}'
```

The developer toolbox can also inspect chunks, preview embeddings, or search the top matches and their cosine distances. Full embedding vectors are not returned to Angular.

## API reference

The backend listens at `http://localhost:5000`. Each request below sends JSON and each successful response uses HTTP `200 OK`. Response examples are abbreviated where noted; chunk text, vector values, counts, and search results depend on the selected manual and question.

### POST /api/manual/index

Extracts the PDF text page by page and returns chunks for inspection. This does not create embeddings or save the chunks.

**Request**

```json
{
  "manualFileName": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS"
}
```

**Response** (abbreviated to one chunk; the actual response contains every chunk)

```json
{
  "manual": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS",
  "totalChunks": 169,
  "chunks": [
    {
      "id": "cb350rs.pdf:page-2:chunk-0",
      "bike": "Honda",
      "model": "CB350RS",
      "manual": "cb350rs.pdf",
      "page": 2,
      "text": "<extracted text from this page>"
    }
  ]
}
```

The developer toolbox uses this endpoint to display chunk IDs, page numbers, character counts, and text. The full response is held in browser memory and the UI renders 10 chunks at a time.

### POST /api/manual/embed

Re-extracts and chunks the PDF, then asks Ollama to generate an embedding for each chunk and the sample question. It returns only each vector's dimensions and first five values; it does not save vectors.

**Request**

```json
{
  "manualFileName": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS",
  "sampleQuestion": "How do I adjust the chain?"
}
```

**Response** (abbreviated to one chunk)

```json
{
  "manual": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS",
  "embeddingModel": "nomic-embed-text",
  "sampleQuestion": "How do I adjust the chain?",
  "sampleQuestionVectorDimensions": 768,
  "sampleQuestionVectorPreview": [
    -0.0035193954,
    0.020719647,
    -0.16106762,
    -0.03824861,
    0.04419224
  ],
  "totalChunks": 169,
  "chunks": [
    {
      "id": "cb350rs.pdf:page-2:chunk-0",
      "bike": "Honda",
      "model": "CB350RS",
      "manual": "cb350rs.pdf",
      "page": 2,
      "text": "<extracted text from this page>",
      "vectorDimensions": 768,
      "vectorPreview": [
        -0.0035193954,
        0.020719647,
        -0.16106762,
        -0.03824861,
        0.04419224
      ]
    }
  ]
}
```

The vector preview numbers are examples and change with the input and model. A vector dimension is one numeric value in the model's representation; individual dimensions do not correspond to named concepts. Configure the Ollama URL, embedding model, chat model, and timeout in `backend/appsettings.json` under `Ollama`.

### POST /api/vector/store

Explicitly re-extracts and chunks the PDF, generates embeddings with Ollama, and upserts the chunk IDs, vectors, text, and metadata into the `moto_manual_chunks` ChromaDB collection. Repeating the request updates the same chunk IDs instead of adding duplicate chunks.

**Request**

```json
{
  "manualFileName": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS"
}
```

**Response**

```json
{
  "manual": "cb350rs.pdf",
  "bike": "Honda",
  "model": "CB350RS",
  "collection": "moto_manual_chunks",
  "embeddingModel": "nomic-embed-text",
  "chunksSubmitted": 169
}
```

### POST /api/vector/search

Embeds a question and searches ChromaDB for up to three matching chunks. It does not index or re-index the PDF. Bike and model are exact metadata filters, so results cannot come from another bike's manual.

**Request**

```json
{
  "bike": "Honda",
  "model": "CB350RS",
  "question": "How do I adjust the chain?"
}
```

**Response** (example with one result)

```json
{
  "bike": "Honda",
  "model": "CB350RS",
  "question": "How do I adjust the chain?",
  "collection": "moto_manual_chunks",
  "retrievedCount": 1,
  "results": [
    {
      "id": "cb350rs.pdf:page-95:chunk-0",
      "manual": "cb350rs.pdf",
      "page": 95,
      "text": "<matching text from the manual>",
      "distance": 0.28
    }
  ]
}
```

The collection uses cosine distance. A lower distance means a closer vector match; it is **not** a confidence score and does not by itself prove that a chunk answers the question.

### POST /api/chat/ask

Embeds the question, retrieves up to three chunks for the selected bike and model, applies the configured maximum cosine distance, and asks the chat model to answer using only the retrieved manual text. Before embedding, chat and vector search correct the common typo “anti lock breaking” to “anti-lock braking”; the original question is still sent to the answer model. The API checks that cited pages came from the retrieved context.

**Request**

```json
{
  "bike": "Honda",
  "model": "CB350RS",
  "question": "how to adjust chain lube"
}
```

**Response** (example answer)

```json
{
  "answer": "Turn the adjusting bolts counter clockwise to tighten the chain, clockwise to provide more slack.",
  "manual": "cb350rs.pdf",
  "pages": [
    95
  ],
  "found": true
}
```

If no relevant chunks are found or the manual does not support an answer, the endpoint returns the fallback:

```json
{
  "answer": "I couldn't find this information in the manual. Please write your query to us.",
  "manual": null,
  "pages": [],
  "found": false
}
```

The answer and page numbers depend on the selected manual and question; the example above is illustrative. Set `Rag:MaximumCosineDistance` in `backend/appsettings.json` to tune the relevance pre-check. Its default is `0.35`; a value closer to zero is stricter. This is a small sample calibration, not a universal relevance guarantee.

Requests with an invalid filename or PDF return `400 Bad Request`; a missing manual returns `404 Not Found`; a PDF with no extractable text returns `422 Unprocessable Entity`. Ollama or ChromaDB failures return `503 Service Unavailable`. Scanned PDFs are not supported because OCR is not implemented. The file name must refer to a PDF directly inside `manuals/`, not a path.

Configure ChromaDB's URL, tenant, database, collection name, top-K count, and timeout in `backend/appsettings.json` under `Chroma`. Keep the local ChromaDB container and its `chroma_data` files to preserve stored chunks.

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

## Current application flow

```mermaid
flowchart TD
    UI[Angular page and developer toolbox]
    PDF[Selected PDF in manuals folder]
    EXTRACT[Extract text page by page]
    CHUNK[Split text into overlapping chunks]
    OLLAMA_EMBED[Ollama nomic-embed-text]
    CHROMA[(ChromaDB)]

    UI -->|POST /api/manual/index| INDEX[Inspect manual]
    PDF --> INDEX
    INDEX --> EXTRACT --> CHUNK -->|Chunk metadata and text| UI

    UI -->|POST /api/manual/embed| PREVIEW[Preview embeddings]
    PDF --> PREVIEW
    PREVIEW --> EXTRACT
    CHUNK --> OLLAMA_EMBED
    UI -->|Sample question| OLLAMA_EMBED
    OLLAMA_EMBED -->|Dimensions and vector previews| UI

    UI -->|POST /api/vector/store| STORE[Store manual]
    PDF --> STORE
    STORE --> EXTRACT
    CHUNK --> OLLAMA_EMBED
    OLLAMA_EMBED -->|Chunk vectors| UPSERT[Upsert vectors, text, and metadata]
    UPSERT --> CHROMA

    UI -->|POST /api/vector/search| SEARCH[Search vectors]
    UI -->|Question and selected bike/model| SEARCH
    SEARCH -->|Question embedding| OLLAMA_EMBED
    OLLAMA_EMBED -->|Question vector| QUERY[Top matches filtered by bike/model]
    CHROMA --> QUERY
    QUERY -->|Chunks and cosine distances| UI

    UI -->|POST /api/chat/ask| CHAT[Answer question]
    UI -->|Question and selected bike/model| CHAT
    CHAT -->|Question embedding| OLLAMA_EMBED
    OLLAMA_EMBED -->|Question vector| CHAT_QUERY[Retrieve matching chunks]
    CHROMA --> CHAT_QUERY
    CHAT_QUERY --> GATE[Check relevance threshold]
    GATE -->|No sufficient manual evidence| FALLBACK[Return manual fallback]
    GATE -->|Relevant manual chunks| GENERATE[llama3.2 answers from excerpts]
    GENERATE --> VERIFY[Verify answer and page citations]
    VERIFY -->|Supported| RESPONSE[Return answer, manual, and pages]
    VERIFY -->|Unsupported| FALLBACK
    RESPONSE --> UI
    FALLBACK --> UI
```

The developer toolbox actions explicitly inspect, preview, store, or search the manual. Chat uses chunks already stored in ChromaDB; it does not read or re-index the PDF when a question is asked.

## Limitations

- No motorcycle manual is included. Add a text-based PDF yourself before testing successful extraction.
- Scanned/image-only PDFs have no extractable text and return an error; OCR is not implemented.
- The inspection endpoint returns chunks without saving them. The explicit store action persists vectors, chunk text, and metadata in ChromaDB.
- Embedding preview vectors are not saved; they are generated for learning and discarded.
- The developer toolbox receives the full chunk response in browser memory even though it renders only 10 chunks at a time.
- Similarity distance is a configurable pre-check, not a proof of relevance. The local LLM can still misunderstand manual text; verify safety-critical maintenance instructions against the original manual.
- The application does not include a Docker Compose deployment. Start the frontend, backend, Ollama, and ChromaDB as separate local services; ChromaDB is run in a standalone Docker container in the setup instructions.
