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
    app.selectedBike = 'KTM';
    app.selectedModel = 'Duke 390';
    app.question = '   ';

    app.askQuestion();

    expect(app.validationMessage).toBe('Enter a question about your bike.');
    expect(app.loading()).toBe(false);
  });

  it('should replace the loading message with the API response', async () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    app.selectedBike = 'KTM';
    app.selectedModel = 'Duke 390';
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
});
