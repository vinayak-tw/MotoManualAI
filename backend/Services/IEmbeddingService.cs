namespace MotoManualAI.Services;

public interface IEmbeddingService
{
    string ModelName { get; }

    Task<IReadOnlyList<float[]>> GenerateEmbeddingsAsync(
        IReadOnlyList<string> inputTexts,
        CancellationToken cancellationToken);
}
