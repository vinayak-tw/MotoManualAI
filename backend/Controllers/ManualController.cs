using Microsoft.AspNetCore.Mvc;
using MotoManualAI.Models;
using MotoManualAI.Services;
using UglyToad.PdfPig.Core;

namespace MotoManualAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ManualController(IManualService manualService) : ControllerBase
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
}
