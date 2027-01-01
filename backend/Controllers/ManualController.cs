using Microsoft.AspNetCore.Mvc;
using MotoManualAI.Models;
using MotoManualAI.Services;
using UglyToad.PdfPig.Core;

namespace MotoManualAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ManualController(
    IManualService manualService,
    IEmbeddingService embeddingService) : ControllerBase
{
    [HttpPost("index")]
    [ProducesResponseType<ManualIndexResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    public async Task<ActionResult<ManualIndexResponse>> Index(
        [FromBody] ManualIndexRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            return Ok(await manualService.IndexAsync(request, cancellationToken));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid manual file name",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
        catch (FileNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Manual not found",
                Detail = "Place the PDF in the manuals folder and check the file name.",
                Status = StatusCodes.Status404NotFound,
            });
        }
        catch (ManualHasNoExtractableTextException exception)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Title = "No extractable text",
                Detail = exception.Message,
                Status = StatusCodes.Status422UnprocessableEntity,
            });
        }
        catch (PdfDocumentFormatException)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid PDF",
                Detail = "The selected file could not be read as a valid PDF.",
                Status = StatusCodes.Status400BadRequest,
            });
        }
    }

    [HttpPost("embed")]
    [ProducesResponseType<ManualEmbeddingResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ManualEmbeddingResponse>> GenerateEmbeddings(
        [FromBody] ManualEmbeddingRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var manual = await manualService.IndexAsync(
                new ManualIndexRequest
                {
                    ManualFileName = request.ManualFileName,
                    Bike = request.Bike,
                    Model = request.Model,
                },
                cancellationToken);

            var inputTexts = manual.Chunks
                .Select(chunk => chunk.Text)
                .Append(request.SampleQuestion)
                .ToArray();
            var vectors = await embeddingService.GenerateEmbeddingsAsync(
                inputTexts,
                cancellationToken);

            var embeddedChunks = manual.Chunks
                .Select((chunk, index) =>
                {
                    var vector = vectors[index];
                    return new ManualChunkEmbeddingResponse(
                        chunk.Id,
                        chunk.Bike,
                        chunk.Model,
                        chunk.Manual,
                        chunk.Page,
                        chunk.Text,
                        vector.Length,
                        vector.Take(5).ToArray());
                })
                .ToArray();

            var sampleQuestionVector = vectors[^1];
            return Ok(new ManualEmbeddingResponse(
                manual.Manual,
                manual.Bike,
                manual.Model,
                embeddingService.ModelName,
                request.SampleQuestion,
                sampleQuestionVector.Length,
                sampleQuestionVector.Take(5).ToArray(),
                manual.TotalChunks,
                embeddedChunks));
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid manual file name",
                Detail = exception.Message,
                Status = StatusCodes.Status400BadRequest,
            });
        }
        catch (FileNotFoundException)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Manual not found",
                Detail = "Place the PDF in the manuals folder and check the file name.",
                Status = StatusCodes.Status404NotFound,
            });
        }
        catch (ManualHasNoExtractableTextException exception)
        {
            return UnprocessableEntity(new ProblemDetails
            {
                Title = "No extractable text",
                Detail = exception.Message,
                Status = StatusCodes.Status422UnprocessableEntity,
            });
        }
        catch (PdfDocumentFormatException)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Invalid PDF",
                Detail = "The selected file could not be read as a valid PDF.",
                Status = StatusCodes.Status400BadRequest,
            });
        }
        catch (OllamaEmbeddingException exception)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new ProblemDetails
            {
                Title = "Embedding service unavailable",
                Detail = exception.Message,
                Status = StatusCodes.Status503ServiceUnavailable,
            });
        }
    }
}
