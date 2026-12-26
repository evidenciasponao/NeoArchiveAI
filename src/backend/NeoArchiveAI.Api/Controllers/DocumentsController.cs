using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NeoArchiveAI.Api.Requests.Documents;
using NeoArchiveAI.Api.Security;
using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Application.Documents.Commands.DeleteDocument;
using NeoArchiveAI.Application.Documents.Commands.UpdateDocument;
using NeoArchiveAI.Application.Documents.Queries.DownloadDocument;
using NeoArchiveAI.Application.Documents.Queries.GetDocumentById;
using NeoArchiveAI.Application.Documents.Queries.GetDocuments;

namespace NeoArchiveAI.Api.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class DocumentsController : ControllerBase
{
    private readonly CreateDocumentHandler _createHandler;
    private readonly UpdateDocumentHandler _updateHandler;
    private readonly DeleteDocumentHandler _deleteHandler;
    private readonly GetDocumentByIdHandler _getByIdHandler;
    private readonly GetDocumentsHandler _getDocumentsHandler;
    private readonly DownloadDocumentHandler _downloadHandler;
    private readonly ILogger<DocumentsController> _logger;

    public DocumentsController(
        CreateDocumentHandler createHandler,
        UpdateDocumentHandler updateHandler,
        DeleteDocumentHandler deleteHandler,
        GetDocumentByIdHandler getByIdHandler,
        GetDocumentsHandler getDocumentsHandler,
        DownloadDocumentHandler downloadHandler,
        ILogger<DocumentsController> logger)
    {
        _createHandler = createHandler;
        _updateHandler = updateHandler;
        _deleteHandler = deleteHandler;
        _getByIdHandler = getByIdHandler;
        _getDocumentsHandler = getDocumentsHandler;
        _downloadHandler = downloadHandler;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Get(
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var query = new GetDocumentsQuery(actor);

        var response = await _getDocumentsHandler.Handle(
            query,
            cancellationToken);

        return Ok(response);
    }

    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var query = new GetDocumentByIdQuery(id, actor);

        var response = await _getByIdHandler.Handle(
            query,
            cancellationToken);

        if (response is null)
        {
            return NotFound();
        }

        return Ok(response);
    }

    [HttpGet("{id:guid}/download")]
    public async Task<IActionResult> Download(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var query = new DownloadDocumentQuery(id, actor);

        var response = await _downloadHandler.Handle(
            query,
            cancellationToken);

        if (response is null)
        {
            return NotFound();
        }

        return File(
            response.Content,
            response.ContentType,
            response.FileName);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromForm] CreateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        if (request.File == null)
        {
            _logger.LogWarning(
                "Document upload rejected. Result: {Result}",
                "MissingFile");
            return BadRequest("El archivo no llegó.");
        }

        var fileSizeBytes = request.File.Length;

        using var stream = request.File.OpenReadStream();

        var command = new CreateDocumentCommand(
            stream,
            request.File.FileName,
            request.File.ContentType,
            request.Title,
            request.Description,
            request.CategoryId,
            actor);

        var response = await _createHandler.Handle(
            command,
            cancellationToken);

        _logger.LogInformation(
            "Document upload completed. Result: {Result}; FileSizeBytes: {FileSizeBytes}",
            "Succeeded",
            fileSizeBytes);

        return Ok(response);
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDocumentRequest request,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var command = new UpdateDocumentCommand(
            id,
            request.Title,
            request.Description,
            request.CategoryId,
            actor);

        var updated = await _updateHandler.Handle(
            command,
            cancellationToken);

        if (!updated)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        if (!User.TryGetDocumentActor(out var actor))
        {
            return Unauthorized();
        }

        var command = new DeleteDocumentCommand(id, actor);

        var deleted = await _deleteHandler.Handle(
            command,
            cancellationToken);

        if (!deleted)
        {
            return NotFound();
        }

        return NoContent();
    }
}
