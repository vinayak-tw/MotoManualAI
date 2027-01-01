namespace MotoManualAI.Models;

/// <summary>Represents one page-aware text chunk extracted from a manual.</summary>
public sealed record ManualChunkResponse(
    string Id,
    string Bike,
    string Model,
    string Manual,
    int Page,
    string Text);
