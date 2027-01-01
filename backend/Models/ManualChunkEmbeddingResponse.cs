namespace MotoManualAI.Models;

/// <summary>Contains one manual chunk and a small preview of its embedding.</summary>
public sealed record ManualChunkEmbeddingResponse(
    string Id,
    string Bike,
    string Model,
    string Manual,
    int Page,
    string Text,
    int VectorDimensions,
    IReadOnlyList<float> VectorPreview);
