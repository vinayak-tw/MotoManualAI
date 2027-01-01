using MotoManualAI.Models;

namespace MotoManualAI.Services;

public interface IRagService
{
    Task<ChatResponse> AnswerAsync(
        ChatRequest request,
        CancellationToken cancellationToken);
}
