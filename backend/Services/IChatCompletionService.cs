using MotoManualAI.Models;

namespace MotoManualAI.Services;

public interface IChatCompletionService
{
    string ModelName { get; }

    Task<ManualAnswerDraft> GenerateAnswerAsync(
        string question,
        IReadOnlyList<ManualSearchResult> context,
        CancellationToken cancellationToken);
}
