namespace MotoManualAI.Models;

/// <summary>Contains the chunks extracted from a manually selected PDF.</summary>
public sealed record ManualIndexResponse(
    string Manual,
    string Bike,
    string Model,
    int TotalChunks,
    IReadOnlyList<ManualChunkResponse> Chunks);
