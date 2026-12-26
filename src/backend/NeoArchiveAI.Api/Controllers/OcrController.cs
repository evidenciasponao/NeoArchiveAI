using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NeoArchiveAI.Api.Security;
using NeoArchiveAI.Application.Documents;
using NeoArchiveAI.Application.OCR.Commands.ExtractText;

namespace NeoArchiveAI.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public sealed class OcrController : ControllerBase
{
    private readonly ExtractTextHandler _extractTextHandler;

    public OcrController(
        ExtractTextHandler extractTextHandler)
    {
        _extractTextHandler = extractTextHandler;
    }

    [HttpPost("{documentId:guid}")]
    public async Task<IActionResult> ExtractText(
        Guid documentId,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var command = new ExtractTextCommand(
            documentId,
            actor);

        var response = await _extractTextHandler.Handle(
            command,
            cancellationToken);

        return Ok(response);
    }
}
