import { Component, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ChatRequest, ChatResponse, ChatService } from './chat.service';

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
    { name: 'Honda', models: ['CB350'] },
  ];

  selectedBike = '';
  selectedModel = '';
  question = '';
  readonly answer = signal<ChatResponse | null>(null);
  readonly loading = signal(false);
  validationMessage = '';
  readonly errorMessage = signal('');

  constructor(private readonly chatService: ChatService) {}

  get availableModels(): string[] {
    return this.bikes.find((bike) => bike.name === this.selectedBike)?.models ?? [];
  }

  onBikeChange(): void {
    this.selectedModel = '';
    this.answer.set(null);
    this.validationMessage = '';
    this.errorMessage.set('');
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
}
