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

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly endpoint = 'http://localhost:5000/api/chat/ask';

  constructor(private readonly http: HttpClient) {}

  ask(request: ChatRequest): Observable<ChatResponse> {
    return this.http.post<ChatResponse>(this.endpoint, request);
  }
}
