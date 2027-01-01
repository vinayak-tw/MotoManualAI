using Microsoft.AspNetCore.Mvc;
using MotoManualAI.Models;
using MotoManualAI.Services;
using UglyToad.PdfPig.Core;

namespace MotoManualAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class VectorController(
    IManualService manualService,
    IEmbeddingService embeddingService,
    IChromaService chromaService) : ControllerBase
{
    [HttpPost("store")]
    [ProducesResponseType<ManualStoreResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status422UnprocessableEntity)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ManualStoreResponse>> StoreManual(
        [FromBody] ManualIndexRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var manual = await manualService.IndexAsync(request, cancellationToken);
            var embeddings = await embeddingService.GenerateEmbeddingsAsync(
                manual.Chunks.Select(chunk => chunk.Text).ToArray(),
                cancellationToken);

            await chromaService.UpsertAsync(manual.Chunks, embeddings, cancellationToken);

            return Ok(new ManualStoreResponse(
                manual.Manual,
                manual.Bike,
                manual.Model,
                chromaService.CollectionName,
                embeddingService.ModelName,
                manual.TotalChunks));
        }
        catch (ArgumentException exception)
            when (exception.ParamName == nameof(ManualIndexRequest.ManualFileName))
        {
            return ProblemResponse(
                StatusCodes.Status400BadRequest,
                "Invalid manual file name",
                exception.Message);
        }
        catch (FileNotFoundException)
        {
            return ProblemResponse(
                StatusCodes.Status404NotFound,
                "Manual not found",
                "Place the PDF in the manuals folder and check the file name.");
        }
        catch (ManualHasNoExtractableTextException exception)
        {
            return ProblemResponse(
                StatusCodes.Status422UnprocessableEntity,
                "No extractable text",
                exception.Message);
        }
        catch (PdfDocumentFormatException)
        {
            return ProblemResponse(
                StatusCodes.Status400BadRequest,
                "Invalid PDF",
                "The selected file could not be read as a valid PDF.");
        }
        catch (OllamaEmbeddingException exception)
        {
            return ProblemResponse(
                StatusCodes.Status503ServiceUnavailable,
                "Embedding service unavailable",
                exception.Message);
        }
        catch (ChromaServiceException exception)
        {
            return ProblemResponse(
                StatusCodes.Status503ServiceUnavailable,
                "Vector database unavailable",
                exception.Message);
        }
    }

    [HttpPost("search")]
    [ProducesResponseType<ManualSearchResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult<ManualSearchResponse>> Search(
        [FromBody] ManualSearchRequest request,
        CancellationToken cancellationToken)
    {
        try
        {
            var embeddings = await embeddingService.GenerateEmbeddingsAsync(
                [QuestionNormalizer.ForEmbedding(request.Question)],
                cancellationToken);
            var results = await chromaService.QueryAsync(
                embeddings[0],
                request.Bike,
                request.Model,
                cancellationToken);

            return Ok(new ManualSearchResponse(
                request.Bike,
                request.Model,
                request.Question,
                chromaService.CollectionName,
                results.Count,
                results));
        }
        catch (OllamaEmbeddingException exception)
        {
            return ProblemResponse(
                StatusCodes.Status503ServiceUnavailable,
                "Embedding service unavailable",
                exception.Message);
        }
        catch (ChromaServiceException exception)
        {
            return ProblemResponse(
                StatusCodes.Status503ServiceUnavailable,
                "Vector database unavailable",
                exception.Message);
        }
    }

    private ObjectResult ProblemResponse(int status, string title, string detail)
    {
        return StatusCode(status, new ProblemDetails
        {
            Status = status,
            Title = title,
            Detail = detail,
        });
    }
}
