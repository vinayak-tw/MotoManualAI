using Microsoft.AspNetCore.Mvc;
using MotoManualAI.Models;

namespace MotoManualAI.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    [HttpPost("ask")]
    public ActionResult<ChatResponse> Ask([FromBody] ChatRequest request)
    {
        return Ok(new ChatResponse
        {
            Answer = "This is a hardcoded Phase 1 response. Manual search is not implemented yet.",
            Manual = null,
            Pages = [],
            Found = false,
        });
    }
}
