namespace MotoManualAI.Models;

public class ChatResponse
{
    public required string Answer { get; init; }

    public string? Manual { get; init; }

    public required int[] Pages { get; init; }

    public required bool Found { get; init; }
}
