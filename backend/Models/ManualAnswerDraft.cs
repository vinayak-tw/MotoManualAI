namespace MotoManualAI.Models;

public sealed record ManualAnswerDraft(
    bool Found,
    string? Answer,
    int[]? Pages);
