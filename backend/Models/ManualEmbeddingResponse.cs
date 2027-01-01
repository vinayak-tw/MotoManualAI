namespace MotoManualAI.Models;

/// <summary>Contains embeddings generated for manual chunks and a sample question.</summary>
public sealed record ManualEmbeddingResponse(
    string Manual,
    string Bike,
    string Model,
    string EmbeddingModel,
    string SampleQuestion,
    int SampleQuestionVectorDimensions,
    IReadOnlyList<float> SampleQuestionVectorPreview,
    int TotalChunks,
    IReadOnlyList<ManualChunkEmbeddingResponse> Chunks);
