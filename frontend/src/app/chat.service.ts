import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface ChatRequest {
  bike: string;
  model: string;
  question: string;
}

export interface ChatResponse {
  answer: string;
  manual: string | null;
  pages: number[];
  found: boolean;
}

export interface ManualIndexRequest {
  manualFileName: string;
  bike: string;
  model: string;
}

export interface ManualChunk {
  id: string;
  bike: string;
  model: string;
  manual: string;
  page: number;
  text: string;
}

export interface ManualIndexResponse {
  manual: string;
  bike: string;
  model: string;
  totalChunks: number;
  chunks: ManualChunk[];
}

export interface ManualEmbeddingRequest extends ManualIndexRequest {
  sampleQuestion: string;
}

export interface ManualChunkEmbedding extends ManualChunk {
  vectorDimensions: number;
  vectorPreview: number[];
}

export interface ManualEmbeddingResponse {
  manual: string;
  bike: string;
  model: string;
  embeddingModel: string;
  sampleQuestion: string;
  sampleQuestionVectorDimensions: number;
  sampleQuestionVectorPreview: number[];
  totalChunks: number;
  chunks: ManualChunkEmbedding[];
}

export interface ManualStoreResponse {
  manual: string;
  bike: string;
  model: string;
  collection: string;
  embeddingModel: string;
  chunksSubmitted: number;
}

export interface ManualSearchRequest {
  bike: string;
  model: string;
  question: string;
}

export interface ManualSearchResult {
  id: string;
  manual: string;
  page: number;
  text: string;
  distance: number;
}

export interface ManualSearchResponse {
  bike: string;
  model: string;
  question: string;
  collection: string;
  retrievedCount: number;
  results: ManualSearchResult[];
}

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly chatEndpoint = 'http://localhost:5000/api/chat/ask';
  private readonly manualIndexEndpoint = 'http://localhost:5000/api/manual/index';
  private readonly manualEmbeddingEndpoint = 'http://localhost:5000/api/manual/embed';
  private readonly vectorStoreEndpoint = 'http://localhost:5000/api/vector/store';
  private readonly vectorSearchEndpoint = 'http://localhost:5000/api/vector/search';

  constructor(private readonly http: HttpClient) {}

  ask(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.chatEndpoint, request);
  }

  indexManual(request: ManualIndexRequest): Observable<ManualIndexResponse> {
    return this.http.post<ManualIndexResponse>(this.manualIndexEndpoint, request);
  }

  embedManual(request: ManualEmbeddingRequest): Observable<ManualEmbeddingResponse> {
    return this.http.post<ManualEmbeddingResponse>(this.manualEmbeddingEndpoint, request);
  }

  storeManual(request: ManualIndexRequest): Observable<ManualStoreResponse> {
    return this.http.post<ManualStoreResponse>(this.vectorStoreEndpoint, request);
  }

  searchManual(request: ManualSearchRequest): Observable<ManualSearchResponse> {
    return this.http.post<ManualSearchResponse>(this.vectorSearchEndpoint, request);
  }
}
