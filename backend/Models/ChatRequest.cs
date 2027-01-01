using System.ComponentModel.DataAnnotations;

namespace MotoManualAI.Models;

public class ChatRequest
{
    [Required]
    public string Bike { get; init; } = string.Empty;

    [Required]
    public string Model { get; init; } = string.Empty;

    [Required, MaxLength(2000)]
    public string Question { get; init; } = string.Empty;
}
