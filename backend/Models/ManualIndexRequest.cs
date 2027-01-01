using System.ComponentModel.DataAnnotations;

namespace MotoManualAI.Models;

/// <summary>Identifies a PDF manual and the bike metadata attached to its chunks.</summary>
public sealed record ManualIndexRequest
{
    [Required]
    public required string ManualFileName { get; init; }

    [Required]
    public required string Bike { get; init; }

    [Required]
    public required string Model { get; init; }
}
