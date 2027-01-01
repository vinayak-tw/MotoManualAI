namespace MotoManualAI.Models;

/// <summary>Summarizes the manual chunks submitted to ChromaDB for upsert.</summary>
public sealed record ManualStoreResponse(
    string Manual,
    string Bike,
    string Model,
    string Collection,
    string EmbeddingModel,
    int ChunksSubmitted);
