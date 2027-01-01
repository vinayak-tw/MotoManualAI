using MotoManualAI.Models;

namespace MotoManualAI.Services;

public sealed class RagService : IRagService
{
    private const string FallbackAnswer =
        "I couldn't find this information in the manual. Please write your query to us.";

    private readonly IEmbeddingService _embeddingService;
    private readonly IChromaService _chromaService;
    private readonly IChatCompletionService _chatCompletionService;
    private readonly float _maximumCosineDistance;

    public RagService(
        IEmbeddingService embeddingService,
        IChromaService chromaService,
        IChatCompletionService chatCompletionService,
        IConfiguration configuration)
    {
        _embeddingService = embeddingService;
        _chromaService = chromaService;
        _chatCompletionService = chatCompletionService;
        _maximumCosineDistance = configuration.GetValue("Rag:MaximumCosineDistance", 0.35f);

        if (!float.IsFinite(_maximumCosineDistance) ||
            _maximumCosineDistance is < 0 or > 2)
        {
            throw new InvalidOperationException(
                "Rag:MaximumCosineDistance must be between 0 and 2.");
        }
    }

    public async Task<ChatResponse> AnswerAsync(
        ChatRequest request,
        CancellationToken cancellationToken)
    {
        var embeddings = await _embeddingService.GenerateEmbeddingsAsync(
            [QuestionNormalizer.ForEmbedding(request.Question)],
            cancellationToken);
        var results = await _chromaService.QueryAsync(
            embeddings[0],
            request.Bike,
            request.Model,
            cancellationToken);
        var relevantChunks = results
            .Where(result => result.Distance <= _maximumCosineDistance)
            .ToArray();

        if (relevantChunks.Length == 0)
        {
            return NotFoundResponse();
        }

        var manual = relevantChunks[0].Manual;
        var manualContext = relevantChunks
            .Where(result => string.Equals(result.Manual, manual, StringComparison.Ordinal))
            .ToArray();
        var generatedAnswer = await _chatCompletionService.GenerateAnswerAsync(
            request.Question,
            manualContext,
            cancellationToken);

        if (!generatedAnswer.Found ||
            string.IsNullOrWhiteSpace(generatedAnswer.Answer) ||
            generatedAnswer.Pages is not { Length: > 0 } ||
            generatedAnswer.Pages.Any(page => manualContext.All(chunk => chunk.Page != page)))
        {
            return NotFoundResponse();
        }

        return new ChatResponse
        {
            Answer = generatedAnswer.Answer.Trim(),
            Manual = manual,
            Pages = generatedAnswer.Pages.Distinct().Order().ToArray(),
            Found = true,
        };
    }

    private static ChatResponse NotFoundResponse()
    {
        return new ChatResponse
        {
            Answer = FallbackAnswer,
            Manual = null,
            Pages = [],
            Found = false,
        };
    }
}
