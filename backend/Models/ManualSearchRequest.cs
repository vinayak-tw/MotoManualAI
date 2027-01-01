using System.ComponentModel.DataAnnotations;

namespace MotoManualAI.Models;

/// <summary>Describes a question to search within one selected bike manual.</summary>
public sealed record ManualSearchRequest
{
    [Required]
    public required string Bike { get; init; }

    [Required]
    public required string Model { get; init; }

    [Required, MaxLength(2000)]
    public required string Question { get; init; }
}
