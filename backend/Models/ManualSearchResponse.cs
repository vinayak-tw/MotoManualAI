namespace MotoManualAI.Models;

/// <summary>Contains the top matching chunks returned by a filtered vector search.</summary>
public sealed record ManualSearchResponse(
    string Bike,
    string Model,
    string Question,
    string Collection,
    int RetrievedCount,
    IReadOnlyList<ManualSearchResult> Results);
