import { Component, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormsModule } from '@angular/forms';
import {
  ChatRequest,
  ChatResponse,
  ChatService,
  ManualEmbeddingRequest,
  ManualEmbeddingResponse,
  ManualIndexRequest,
  ManualIndexResponse,
} from './chat.service';

@Component({
  imports: [FormsModule],
  selector: 'app-root',
  styleUrl: './app.css',
  templateUrl: './app.html',
})
export class App {
  readonly bikes = [
    { name: 'KTM', models: ['Duke 390'] },
    { name: 'Royal Enfield', models: ['Classic 350'] },
    { name: 'Honda', models: ['CB350RS'] },
  ];

  selectedBike = '';
  selectedModel = '';
  question = '';
  manualFileName = 'cb350rs.pdf';
  sampleQuestion = 'How do I adjust the chain?';
  readonly answer = signal<ChatResponse | null>(null);
  readonly loading = signal(false);
  validationMessage = '';
  readonly errorMessage = signal('');
  readonly manualIndexResult = signal<ManualIndexResponse | null>(null);
  readonly indexingManual = signal(false);
  readonly manualIndexError = signal('');
  manualIndexValidationMessage = '';
  readonly manualEmbeddingResult = signal<ManualEmbeddingResponse | null>(null);
  readonly generatingEmbeddings = signal(false);
  readonly manualEmbeddingError = signal('');
  manualEmbeddingValidationMessage = '';
  readonly chunksPerPage = 10;
  chunkPage = 0;

  constructor(private readonly chatService: ChatService) {}

  get availableModels(): string[] {
    return this.bikes.find((bike) => bike.name === this.selectedBike)?.models ?? [];
  }

  get visibleChunks() {
    const chunks = this.manualIndexResult()?.chunks ?? [];
    const start = this.chunkPage * this.chunksPerPage;
    return chunks.slice(start, start + this.chunksPerPage);
  }

  get chunkPageCount(): number {
    return Math.ceil((this.manualIndexResult()?.totalChunks ?? 0) / this.chunksPerPage);
  }

  get firstVisibleChunkNumber(): number {
    return this.chunkPage * this.chunksPerPage + 1;
  }

  get lastVisibleChunkNumber(): number {
    return Math.min(
      (this.chunkPage + 1) * this.chunksPerPage,
      this.manualIndexResult()?.totalChunks ?? 0,
    );
  }

  getChunkEmbedding(chunkId: string) {
    return this.manualEmbeddingResult()?.chunks.find((chunk) => chunk.id === chunkId);
  }

  onBikeChange(): void {
    this.selectedModel = '';
    this.answer.set(null);
    this.validationMessage = '';
    this.errorMessage.set('');
    this.clearManualIndex();
  }

  onModelChange(): void {
    this.answer.set(null);
    this.validationMessage = '';
    this.errorMessage.set('');
    this.clearManualIndex();
  }

  askQuestion(): void {
    this.validationMessage = '';
    this.errorMessage.set('');

    if (!this.selectedBike || !this.availableModels.includes(this.selectedModel)) {
      this.validationMessage = 'Select a bike and model.';
      return;
    }

    const trimmedQuestion = this.question.trim();
    if (!trimmedQuestion) {
      this.validationMessage = 'Enter a question about your bike.';
      return;
    }

    const request: ChatRequest = {
      bike: this.selectedBike,
      model: this.selectedModel,
      question: trimmedQuestion,
    };

    this.answer.set(null);
    this.loading.set(true);
    this.chatService.ask(request).subscribe({
      next: (response) => {
        this.answer.set(response);
        this.loading.set(false);
      },
      error: () => {
        this.errorMessage.set('Could not contact the API. Check that the backend is running.');
        this.loading.set(false);
      },
    });
  }

  indexManual(): void {
    this.manualIndexValidationMessage = '';
    this.manualIndexError.set('');
    this.manualEmbeddingValidationMessage = '';
    this.manualEmbeddingError.set('');

    if (!this.selectedBike || !this.availableModels.includes(this.selectedModel)) {
      this.manualIndexValidationMessage = 'Select a bike and model above before indexing.';
      return;
    }

    const trimmedFileName = this.manualFileName.trim();
    if (!trimmedFileName) {
      this.manualIndexValidationMessage = 'Enter the PDF file name from the manuals folder.';
      return;
    }

    const request: ManualIndexRequest = {
      manualFileName: trimmedFileName,
      bike: this.selectedBike,
      model: this.selectedModel,
    };

    this.manualIndexResult.set(null);
    this.manualEmbeddingResult.set(null);
    this.chunkPage = 0;
    this.indexingManual.set(true);
    this.chatService.indexManual(request).subscribe({
      next: (response) => {
        this.manualIndexResult.set(response);
        this.indexingManual.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.manualIndexError.set(this.getManualIndexErrorMessage(error));
        this.indexingManual.set(false);
      },
    });
  }

  generateEmbeddings(): void {
    this.manualEmbeddingValidationMessage = '';
    this.manualEmbeddingError.set('');
    this.manualIndexValidationMessage = '';
    this.manualIndexError.set('');

    if (!this.selectedBike || !this.availableModels.includes(this.selectedModel)) {
      this.manualEmbeddingValidationMessage = 'Select a bike and model above before embedding.';
      return;
    }

    const trimmedFileName = this.manualFileName.trim();
    if (!trimmedFileName) {
      this.manualEmbeddingValidationMessage = 'Enter the PDF file name from the manuals folder.';
      return;
    }

    const trimmedSampleQuestion = this.sampleQuestion.trim();
    if (!trimmedSampleQuestion) {
      this.manualEmbeddingValidationMessage = 'Enter a sample question to embed.';
      return;
    }

    const request: ManualEmbeddingRequest = {
      manualFileName: trimmedFileName,
      bike: this.selectedBike,
      model: this.selectedModel,
      sampleQuestion: trimmedSampleQuestion,
    };

    this.manualIndexResult.set(null);
    this.manualEmbeddingResult.set(null);
    this.chunkPage = 0;
    this.generatingEmbeddings.set(true);
    this.chatService.embedManual(request).subscribe({
      next: (response) => {
        this.manualIndexResult.set({
          manual: response.manual,
          bike: response.bike,
          model: response.model,
          totalChunks: response.totalChunks,
          chunks: response.chunks,
        });
        this.manualEmbeddingResult.set(response);
        this.generatingEmbeddings.set(false);
      },
      error: (error: HttpErrorResponse) => {
        this.manualEmbeddingError.set(
          this.getApiErrorMessage(
            error,
            'Embedding generation failed. Check that Ollama and the embedding model are available.',
          ),
        );
        this.generatingEmbeddings.set(false);
      },
    });
  }

  previousChunkPage(): void {
    this.chunkPage = Math.max(0, this.chunkPage - 1);
  }

  nextChunkPage(): void {
    this.chunkPage = Math.min(this.chunkPage + 1, this.chunkPageCount - 1);
  }

  private clearManualIndex(): void {
    this.manualIndexResult.set(null);
    this.manualIndexError.set('');
    this.manualIndexValidationMessage = '';
    this.manualEmbeddingResult.set(null);
    this.manualEmbeddingError.set('');
    this.manualEmbeddingValidationMessage = '';
    this.chunkPage = 0;
  }

  private getManualIndexErrorMessage(error: HttpErrorResponse): string {
    return this.getApiErrorMessage(
      error,
      'Manual indexing failed. Check that the backend is running and the PDF is in the manuals folder.',
    );
  }

  private getApiErrorMessage(error: HttpErrorResponse, fallback: string): string {
    if (
      typeof error.error === 'object' &&
      error.error !== null &&
      'detail' in error.error &&
      typeof error.error.detail === 'string'
    ) {
      return error.error.detail;
    }

    return `${fallback} (HTTP ${error.status}).`;
  }
}
