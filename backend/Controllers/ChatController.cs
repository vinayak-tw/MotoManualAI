using Microsoft.AspNetCore.Mvc;
using MotoManualAI.Models;
using MotoManualAI.Services;

namespace MotoManualAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController(IRagService ragService) : ControllerBase
{
    [HttpPost("ask")]
    [ProducesResponseType<ChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ChatResponse>> Ask(
        [FromBody] ChatRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await ragService.AnswerAsync(request, cancellationToken));
        }
        catch (OllamaEmbeddingException exception)
        {
            return ServiceUnavailable(
                "Embedding service unavailable",
                exception.Message);
        }
        catch (OllamaChatException exception)
        {
            return ServiceUnavailable(
                "Chat model unavailable",
                exception.Message);
        }
        catch (ChromaServiceException exception)
        {
            return ServiceUnavailable(
                "Vector database unavailable",
                exception.Message);
        }
    }

    private ObjectResult ServiceUnavailable(string title, string detail)
    {
        return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
        {
            Status = StatusCodes.Status503ServiceUnavailable,
            Title = title,
            Detail = detail,
        });
    }
}
