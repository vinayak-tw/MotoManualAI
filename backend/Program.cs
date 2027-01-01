using MotoManualAI.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddScoped<IManualService, ManualService>();
builder.Services.AddHttpClient<IEmbeddingService, OllamaEmbeddingService>((services, client) =>
{
    var configuration = services.GetRequiredService<IConfiguration>();
    var ollamaUrl = configuration["Ollama:BaseUrl"] ?? "http://localhost:11434";
    var timeoutSeconds = configuration.GetValue("Ollama:TimeoutSeconds", 300);

    client.BaseAddress = new Uri($"{ollamaUrl.TrimEnd('/')}/");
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
