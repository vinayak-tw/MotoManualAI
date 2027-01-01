using MotoManualAI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<IManualService, ManualService>();
builder.Services.AddScoped<IRagService, RagService>();
builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>((services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var ollamaUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
    var timeoutSeconds = configuration.GetValue("Ollama:TimeoutSeconds", 300);

    client.BaseAddress = new Uri($"{ollamaUrl.TrimEnd('/')}/");
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
});
builder.Services.AddHttpClient<IChatCompletionService, OllamaChatService>((services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var ollamaUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
    var timeoutSeconds = configuration.GetValue("Ollama:TimeoutSeconds", 300);

    client.BaseAddress = new Uri($"{ollamaUrl.TrimEnd('/')}/");
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
});
builder.Services.AddHttpClient<IChromaService, ChromaService>((services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var chromaUrl = configuration["Chroma:BaseUrl"] ?? "http://localhost:8000";
    var timeoutSeconds = configuration.GetValue("Chroma:TimeoutSeconds", 120);

    client.BaseAddress = new Uri($"{chromaUrl.TrimEnd('/')}/");
    client.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
});
builder.Services.AddCors(options =>
{
    options.AddPolicy("AngularDevelopment", policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyHeader()
            .AllowAnyMethod();
    });
});

var app = builder.Build();

app.UseCors("AngularDevelopment");
app.MapControllers();

app.Run();
