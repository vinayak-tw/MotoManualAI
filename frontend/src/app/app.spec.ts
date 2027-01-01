import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { App } from './app';

describe('App', () => {
  let httpTestingController: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideHttpClient(), provideHttpClientTesting()],
    })
      .compileComponents();

    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpTestingController.verify();
  });

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    expect(fixture.componentInstance).toBeTruthy();
  });

  it('should reject a blank question before calling the API', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';
    app.question = '   ';

    app.askQuestion();

    expect(app.validationMessage).toBe('Enter a question about your bike.');
    expect(app.loading()).toBe(false);
  });

  it('should display the grounded answer and its manual page sources', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';
    app.question = 'How do I lubricate the chain?';

    app.askQuestion();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Getting a response...');

    httpTestingController.expectOne('http://localhost:5000/api/chat/ask').flush({
      answer: 'Have the drive chain slack adjusted by your dealer.',
      manual: 'cb350rs.pdf',
      pages: [96],
      found: true,
    });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Have the drive chain slack adjusted by your dealer.',
    );
    expect(fixture.nativeElement.textContent).toContain('Manual: cb350rs.pdf');
    expect(fixture.nativeElement.textContent).toContain('Page: 96');
    expect(fixture.nativeElement.textContent).not.toContain('Getting a response...');
    expect(app.loading()).toBe(false);
  });

  it('should show the manual fallback when no supporting answer is found', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';
    app.question = 'What is the best racing helmet?';

    app.askQuestion();
    httpTestingController.expectOne('http://localhost:5000/api/chat/ask').flush({
      answer: "I couldn't find this information in the manual. Please write your query to us.",
      manual: null,
      pages: [],
      found: false,
    });

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      "I couldn't find this information in the manual. Please write your query to us.",
    );
    expect(fixture.nativeElement.textContent).not.toContain('Manual:');
    expect(app.loading()).toBe(false);
  });

  it('should show an API problem detail when the RAG backend is unavailable', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';
    app.question = 'How do I adjust the chain?';

    app.askQuestion();
    httpTestingController
      .expectOne('http://localhost:5000/api/chat/ask')
      .flush(
        {
          title: 'Vector database unavailable',
          detail: 'Start the Docker engine and ChromaDB container, then retry.',
          status: 503,
        },
        { status: 503, statusText: 'Service Unavailable' },
      );

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      'Start the Docker engine and ChromaDB container, then retry.',
    );
    expect(app.loading()).toBe(false);
  });

  it('should index a PDF and display chunk IDs, pages, and text', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';

    app.indexManual();
    fixture.detectChanges();

    const request = httpTestingController.expectOne('http://localhost:5000/api/manual/index');
    expect(request.request.body).toEqual({
      manualFileName: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
    });
    const chunks = Array.from({ length: 11 }, (_, index) => ({
      id: `cb350rs.pdf:page-1:chunk-${index}`,
      bike: 'Honda',
      model: 'CB350RS',
      manual: 'cb350rs.pdf',
      page: 1,
      text: `Extracted test text ${index + 1}`,
    }));
    request.flush({
      manual: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
      totalChunks: chunks.length,
      chunks,
    });

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('11 chunks');
    expect(fixture.nativeElement.textContent).toContain('cb350rs.pdf:page-1:chunk-0');
    expect(fixture.nativeElement.textContent).toContain('Page 1');
    expect(fixture.nativeElement.textContent).toContain('Extracted test text 10');
    expect(fixture.nativeElement.textContent).not.toContain('Extracted test text 11');

    const nextButton = Array.from(
      fixture.nativeElement.querySelectorAll('button') as NodeListOf<HTMLButtonElement>,
    ).find((button) => button.textContent?.includes('Next'));
    nextButton?.click();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Extracted test text 11');
    expect(app.indexingManual()).toBe(false);
  });

  it('should show vector dimensions and previews for chunk and question embeddings', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';

    app.generateEmbeddings();

    const request = httpTestingController.expectOne('http://localhost:5000/api/manual/embed');
    expect(request.request.body).toEqual({
      manualFileName: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
      sampleQuestion: 'How do I adjust the chain?',
    });
    request.flush({
      manual: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
      embeddingModel: 'nomic-embed-text',
      sampleQuestion: 'How do I adjust the chain?',
      sampleQuestionVectorDimensions: 768,
      sampleQuestionVectorPreview: [0.1, 0.2, 0.3, 0.4, 0.5],
      totalChunks: 1,
      chunks: [
        {
          id: 'cb350rs.pdf:page-1:chunk-0',
          bike: 'Honda',
          model: 'CB350RS',
          manual: 'cb350rs.pdf',
          page: 1,
          text: 'Extracted manual text',
          vectorDimensions: 768,
          vectorPreview: [0.6, 0.7, 0.8, 0.9, 1],
        },
      ],
    });

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Model: nomic-embed-text');
    expect(fixture.nativeElement.textContent).toContain('Question vector: 768 dimensions');
    expect(fixture.nativeElement.textContent).toContain('[0.1, 0.2, 0.3, 0.4, 0.5]');
    expect(fixture.nativeElement.textContent).toContain('Vector: 768 dimensions');
    expect(fixture.nativeElement.textContent).toContain('[0.6, 0.7, 0.8, 0.9, 1]');
    expect(fixture.nativeElement.textContent).toContain('Extracted manual text');
    expect(app.generatingEmbeddings()).toBe(false);
  });

  it('should show Ollama errors in the developer toolbox', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';

    app.generateEmbeddings();
    httpTestingController
      .expectOne('http://localhost:5000/api/manual/embed')
      .flush(
        {
          title: 'Embedding service unavailable',
          detail: "Check that the 'nomic-embed-text' model is installed.",
          status: 503,
        },
        { status: 503, statusText: 'Service Unavailable' },
      );

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain(
      "Check that the 'nomic-embed-text' model is installed.",
    );
    expect(app.generatingEmbeddings()).toBe(false);
  });

  it('should store the selected manual in ChromaDB', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';

    app.storeManual();

    const request = httpTestingController.expectOne('http://localhost:5000/api/vector/store');
    expect(request.request.body).toEqual({
      manualFileName: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
    });
    request.flush({
      manual: 'cb350rs.pdf',
      bike: 'Honda',
      model: 'CB350RS',
      collection: 'moto_manual_chunks',
      embeddingModel: 'nomic-embed-text',
      chunksSubmitted: 169,
    });

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Stored in ChromaDB');
    expect(fixture.nativeElement.textContent).toContain('Submitted 169 chunks');
    expect(app.storingManual()).toBe(false);
  });

  it('should search ChromaDB with the selected bike and show distance and source page', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';

    app.searchVectors();

    const request = httpTestingController.expectOne('http://localhost:5000/api/vector/search');
    expect(request.request.body).toEqual({
      bike: 'Honda',
      model: 'CB350RS',
      question: 'How do I adjust the chain?',
    });
    request.flush({
      bike: 'Honda',
      model: 'CB350RS',
      question: 'How do I adjust the chain?',
      collection: 'moto_manual_chunks',
      retrievedCount: 1,
      results: [
        {
          id: 'cb350rs.pdf:page-32:chunk-0',
          manual: 'cb350rs.pdf',
          page: 32,
          text: 'Adjust the chain slack according to the manual instructions.',
          distance: 0.23,
        },
      ],
    });

    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('Top matching chunks');
    expect(fixture.nativeElement.textContent).toContain('Page 32');
    expect(fixture.nativeElement.textContent).toContain('Distance: 0.2300');
    expect(fixture.nativeElement.textContent).toContain(
      'Adjust the chain slack according to the manual instructions.',
    );
    expect(app.searchingVectors()).toBe(false);
  });

  it('should require a bike and model before searching ChromaDB', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;

    app.searchVectors();

    expect(app.manualSearchValidationMessage).toBe(
      'Select a bike and model above before searching.',
    );
    httpTestingController.expectNone('http://localhost:5000/api/vector/search');
  });
});
