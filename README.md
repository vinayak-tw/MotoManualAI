# MotoManual AI

A small learning project for asking questions about a motorcycle using its owner manual. The application is being built in phases to make the steps behind retrieval-augmented generation (RAG) easier to understand.

## Current status: Phase 1

The Angular page sends a bike, model, and question to an ASP.NET Core API. The API returns a fixed demonstration response. There is no manual search or AI integration yet.

## Technology

- Angular 22 with TypeScript
- ASP.NET Core Web API on .NET 10
- Plain CSS

## Prerequisites

- .NET 10 SDK
- Node.js supported by Angular 22: 22.22.3+, 24.15.0+, or 26+
- npm

Angular does not support odd-numbered Node.js releases such as Node 23.

## Project structure

```text
MotoManualAI/
├── backend/       ASP.NET Core API
├── frontend/      Angular application
└── README.md
```

## Run locally

In one terminal, start the API from the repository root:

```bash
cd backend
dotnet run --urls http://localhost:5000
```

In a second terminal, install the frontend packages and start Angular:

```bash
cd frontend
npm install
npm start
```

Open <http://localhost:4200>. The API allows development requests from that Angular origin.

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

With the API running, send a request:

```bash
curl -X POST http://localhost:5000/api/chat/ask \
  -H "Content-Type: application/json" \
  -d '{"bike":"KTM","model":"Duke 390","question":"How do I lubricate the chain?"}'
```

The Phase 1 response is intentionally static:

```json
{
  "answer": "This is a hardcoded Phase 1 response. Manual search is not implemented yet.",
  "manual": null,
  "pages": [],
  "found": false
}
```

## Current application flow

```mermaid
flowchart LR
    U[Angular page] -->|bike, model, question| API[POST /api/chat/ask]
    API --> R[Hardcoded Phase 1 response]
    R --> U
```

## Limitations

- The answer is not based on a real manual and must not be treated as motorcycle guidance.
- PDF extraction, chunking, embeddings, vector search, and Ollama are not implemented.
- The API is configured for local development at `http://localhost:5000`, with CORS allowing `http://localhost:4200`.
- Docker deployment is not implemented.

The next phase will add PDF reading and simple page-aware text chunking only.
