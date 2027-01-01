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

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly chatEndpoint = 'http://localhost:5000/api/chat/ask';
  private readonly manualIndexEndpoint = 'http://localhost:5000/api/manual/index';

  constructor(private readonly http: HttpClient) {}

  ask(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.chatEndpoint, request);
  }

  indexManual(request: ManualIndexRequest): Observable<ManualIndexResponse> {
    return this.http.post<ManualIndexResponse>(this.manualIndexEndpoint, request);
  }
}
