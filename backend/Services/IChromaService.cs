using MotoManualAI.Models;

namespace MotoManualAI.Services;

public interface IChromaService
{
    string CollectionName { get; }

    Task UpsertAsync(
        IReadOnlyList<ManualChunkResponse> chunks,
        IReadOnlyList<float[]> embeddings,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<ManualSearchResult>> QueryAsync(
        float[] queryEmbedding,
        string bike,
        string model,
        CancellationToken cancellationToken);
}
