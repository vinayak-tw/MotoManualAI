using System.ComponentModel.DataAnnotations;

namespace MotoManualAI.Models;

/// <summary>Identifies a manual and sample question to embed with Ollama.</summary>
public sealed record ManualEmbeddingRequest
{
    [Required]
    public required string ManualFileName { get; init; }

    [Required]
    public required string Bike { get; init; }

    [Required]
    public required string Model { get; init; }

    [Required, MaxLength(2000)]
    public required string SampleQuestion { get; init; }
}
