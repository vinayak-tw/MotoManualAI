namespace MotoManualAI.Models;

/// <summary>Represents one matching manual chunk and its ChromaDB distance.</summary>
public sealed record ManualSearchResult(
    string Id,
    string Manual,
    int Page,
    string Text,
    float Distance);
