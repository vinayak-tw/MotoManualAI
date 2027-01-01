# MotoManual AI

A small learning project for asking questions about a motorcycle using its owner manual. The application is built in phases to make the steps behind retrieval-augmented generation (RAG) easier to understand.

## Current status: Phase 2

The Angular page includes a collapsed developer toolbox for indexing a manually provided PDF and inspecting its chunks. Chat questions still receive the Phase 1 hardcoded response.

## Technology

- Angular 22 with TypeScript and plain CSS
- ASP.NET Core Web API on .NET 10
- PdfPig 0.1.16 for PDF text extraction

PdfPig is used because the backend needs to extract text from individual PDF pages while retaining their page numbers. No PDF text extraction package was used in Phase 1.

## Prerequisites

- .NET 10 SDK
- Node.js supported by Angular 22: 22.22.3+, 24.15.0+, or 26+
- npm

Angular does not support odd-numbered Node.js releases such as Node 23.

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

Place a text-based PDF manual in `manuals/`. Then, in one terminal, start the API from the repository root:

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

Expand **Developer toolbox: inspect PDF chunks**, select a bike and model above it, enter the PDF filename, and choose **Index and inspect chunks**. The Honda CB350RS manual filename is pre-filled as `cb350rs.pdf`. The first 10 chunks are shown; use the pagination controls to inspect the rest.

## Index and inspect a PDF

Indexing is an explicit API request; asking a chat question does not read or re-index the PDF.

```bash
curl -X POST http://localhost:5000/api/manual/index \
  -H "Content-Type: application/json" \
  -d '{"manualFileName":"cb350rs.pdf","bike":"Honda","model":"CB350RS"}'
```

The API response includes `manual`, `bike`, `model`, `totalChunks`, and a `chunks` array. Each chunk includes a unique ID, its bike and model, manual filename, one-based PDF page number, and extracted text. The response contains the extracted text, so large manuals can produce a large response.

The developer toolbox calls this same endpoint and displays the returned chunk IDs, page numbers, character counts, and text. It keeps the response in browser memory and renders 10 chunks at a time; the backend does not persist the chunks.

If the file is missing, the API returns `404`. A PDF with no extractable text returns `422`; scanned PDFs are not supported because OCR is outside this phase. The file name must refer to a PDF directly inside `manuals/`, not a path.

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
- Chunks are returned for inspection and are not saved or embedded.
- The developer toolbox receives the full chunk response in browser memory even though it renders only 10 chunks at a time.
- Chat does not use the PDF; its response remains hardcoded and must not be treated as motorcycle guidance.
- Similarity search, ChromaDB, and Ollama are not implemented.
- Docker deployment is not implemented.

The next phase will add Ollama embeddings only; it will not add vector storage or answer generation.
