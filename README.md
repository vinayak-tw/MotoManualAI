# MotoManual AI

A small learning project for asking questions about a motorcycle using its owner manual. The application is built in phases to make the steps behind retrieval-augmented generation (RAG) easier to understand.

## Current status: Phase 5

The Angular page includes a developer toolbox for inspecting, embedding, storing, and searching manual chunks. Chat now embeds a question, retrieves the top three chunks for the selected bike and model, applies a cosine-distance gate, and asks local Ollama to answer from the retrieved manual excerpts only. Unsupported questions receive the manual fallback response.

## Technology

- Angular 22 with TypeScript and plain CSS
- ASP.NET Core Web API on .NET 10
- PdfPig 0.1.16 for PDF text extraction
- Ollama with `nomic-embed-text` for embeddings and `llama3.2` for grounded answer generation
- ChromaDB 1.5.9 for local vector storage and similarity search

PdfPig is used because the backend needs to extract text from individual PDF pages while retaining their page numbers. No PDF text extraction package was used in Phase 1.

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

The Ollama URL, embedding model, chat model, and HTTP timeout are configured in `backend/appsettings.json` under `Ollama`.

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

The collection uses cosine distance. A lower distance means a closer vector match; it is **not** a confidence score and does not by itself prove that a chunk answers the question.

## Ask a manual-grounded question

The chat endpoint uses the same selected-bike/model filter, retrieves up to three chunks, and only sends chunks within the configured maximum cosine distance to the chat model. Before embedding, both chat and toolbox vector search correct the common motorcycle-term typo “anti lock breaking” to “anti-lock braking”; the original question is still sent to the answer model. The prompt instructs the model to use only the manual excerpts, not guess, return the fallback when the evidence is insufficient, and cite only supplied page numbers. The API checks that cited pages came from the retrieved context.

```bash
curl -X POST http://localhost:5000/api/chat/ask \
  -H "Content-Type: application/json" \
  -d '{"bike":"Honda","model":"CB350RS","question":"How do I adjust the chain?"}'
```

For an answer supported by the manual, the response contains `found: true`, the answer, the manual filename, and source `pages`. If no chunks pass the distance gate or the model judges the context insufficient, it returns:

```json
{
  "answer": "I couldn't find this information in the manual. Please write your query to us.",
  "manual": null,
  "pages": [],
  "found": false
}
```

Set `Rag:MaximumCosineDistance` in `backend/appsettings.json` to tune the pre-check. The default `0.35` allowed the CB350RS chain-adjustment query (top distances about `0.23–0.32`) and excluded the sample racing-helmet query (about `0.40–0.43`). This is a small sample calibration, not a universal relevance guarantee; the model must still verify that the text supports its answer. A value closer to zero is stricter.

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

The chat endpoint is now the Phase 5 RAG flow:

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

Phase 5 chat question-answer flow:

```mermaid
flowchart LR
    UI[Angular question] --> CHAT[POST /api/chat/ask]
    CHAT --> EMBED[Embed question with nomic-embed-text]
    EMBED --> QUERY[Top 3 Chroma matches filtered by bike/model]
    QUERY --> GATE[Maximum cosine distance pre-check]
    GATE -->|no candidates| FALLBACK[Manual fallback]
    GATE -->|candidate chunks| PROMPT[llama3.2 with manual excerpts]
    PROMPT --> CHECK[Check support and page citations]
    CHECK -->|supported| ANSWER[Return answer, manual, and pages]
    CHECK -->|unsupported| FALLBACK
    ANSWER --> UI
    FALLBACK --> UI
```

## Limitations

- No motorcycle manual is included. Add a text-based PDF yourself before testing successful extraction.
- Scanned/image-only PDFs have no extractable text and return an error; OCR is not implemented.
- The Phase 2 inspection endpoint returns chunks without saving them; the explicit Phase 4 store action persists them in ChromaDB.
- Embedding preview vectors are not saved, but the separate Phase 4 store action persists vectors, chunk text, and metadata in ChromaDB.
- The developer toolbox receives the full chunk response in browser memory even though it renders only 10 chunks at a time.
- Similarity distance is a configurable pre-check, not a proof of relevance. The local LLM can still misunderstand manual text; verify safety-critical maintenance instructions against the original manual.
- Docker deployment is not implemented.

The next phase adds Docker Compose deployment and complete run/persistence documentation; this README currently documents the manually started local services.
