using System.Net.Http.Json;

namespace MotoManualAI.Services;

public sealed class OllamaEmbeddingService(
    HttpClient httpClient,
    IConfiguration configuration) : IEmbeddingService
{
    public string ModelName { get; } =
        configuration["Ollama:EmbeddingModel"] ?? "nomic-embed-text";

    public async Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> inputTexts,
        CancellationToken cancellationToken)
    {
        if (inputTexts.Count == 0)
        {
            throw new ArgumentException("At least one text is required.", nameof(inputTexts));
        }

        HttpResponseMessage response;
        try
        {
            response = await httpClient.PostAsJsonAsync(
                "api/embed",
                new OllamaEmbeddingRequest(ModelName, inputTexts),
                cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new OllamaEmbeddingException(
                "Could not reach Ollama. Make sure it is running at the configured URL.",
                exception);
        }
        catch (OperationCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            throw new OllamaEmbeddingException(
                "Ollama did not finish generating embeddings before the timeout.",
                exception);
        }

        using (response)
        {
            if (!response.IsSuccessStatusCode)
            {
                throw new OllamaEmbeddingException(
                    $"Ollama returned HTTP {(int)response.StatusCode}. " +
                    $"Check that the '{ModelName}' model is installed.");
            }

            var result = await response.Content.ReadFromJsonAsync<OllamaEmbeddingResponse>(
                cancellationToken);

            if (result?.Embeddings is null ||
                result.Embeddings.Length != inputTexts.Count ||
                result.Embeddings.Any(embedding => embedding.Length == 0))
            {
                throw new OllamaEmbeddingException(
                    "Ollama returned an unexpected number of embedding vectors.");
            }

            return result.Embeddings;
        }
    }

    private sealed record OllamaEmbeddingRequest(string Model, IReadOnlyList<string> Input);

    private sealed record OllamaEmbeddingResponse(float[][]? Embeddings);
}
