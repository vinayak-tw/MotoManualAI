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

  it('should replace the loading message with the API response', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'Honda';
    app.selectedModel = 'CB350RS';
    app.question = 'How do I lubricate the chain?';

    app.askQuestion();
    fixture.detectChanges();
    expect(fixture.nativeElement.textContent).toContain('Getting a response...');

    httpTestingController.expectOne('http://localhost:5000/api/chat/ask').flush({
      answer: 'This is a hardcoded response.',
      manual: null,
      pages: [],
      found: false,
    });
    await fixture.whenStable();
    fixture.detectChanges();

    expect(fixture.nativeElement.textContent).toContain('This is a hardcoded response.');
    expect(fixture.nativeElement.textContent).not.toContain('Getting a response...');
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
});
