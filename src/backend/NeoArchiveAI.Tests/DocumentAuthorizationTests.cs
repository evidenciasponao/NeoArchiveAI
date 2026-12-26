using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Logging;
using NeoArchiveAI.Api.Controllers;
using NeoArchiveAI.Api.Security;
using NeoArchiveAI.Api.Requests.Documents;
using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Abstractions.Services;
using NeoArchiveAI.Application.Abstractions.Storage;
using NeoArchiveAI.Application.AI.Commands.AnalyzeDocument;
using NeoArchiveAI.Application.AI.Models;
using NeoArchiveAI.Application.Documents;
using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Application.Documents.Commands.DeleteDocument;
using NeoArchiveAI.Application.Documents.Commands.UpdateDocument;
using NeoArchiveAI.Application.Documents.Queries.DownloadDocument;
using NeoArchiveAI.Application.Documents.Queries.GetDocumentById;
using NeoArchiveAI.Application.Documents.Queries.GetDocuments;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.OCR.Commands.ExtractText;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;

namespace NeoArchiveAI.Tests;

public sealed class DocumentAuthorizationTests
{
    [Fact]
    public async Task User_lists_only_owned_documents_and_admin_lists_all()
    {
        var ownerA = Guid.NewGuid();
        var ownDocument = CreateDocument(ownerA);
        var otherDocument = CreateDocument(Guid.NewGuid());
        var repository = new TestDocumentRepository(ownDocument, otherDocument);
        var handler = new GetDocumentsHandler(repository);

        var userResults = await handler.Handle(new GetDocumentsQuery(new DocumentActor(ownerA, false)));
        var adminResults = await handler.Handle(new GetDocumentsQuery(new DocumentActor(Guid.NewGuid(), true)));

        Assert.Equal([ownDocument.Id], userResults.Select(document => document.Id));
        Assert.Equal(2, adminResults.Count);
    }

    [Fact]
    public async Task User_can_query_own_document_but_not_another_users_document()
    {
        var ownerA = Guid.NewGuid();
        var ownDocument = CreateDocument(ownerA);
        var otherDocument = CreateDocument(Guid.NewGuid());
        var handler = new GetDocumentByIdHandler(new TestDocumentRepository(ownDocument, otherDocument));

        Assert.NotNull(await handler.Handle(new GetDocumentByIdQuery(
            ownDocument.Id,
            new DocumentActor(ownerA, false))));
        Assert.Null(await handler.Handle(new GetDocumentByIdQuery(
            otherDocument.Id,
            new DocumentActor(ownerA, false))));
    }

    [Fact]
    public async Task User_cannot_download_another_users_document()
    {
        var otherDocument = CreateDocument(Guid.NewGuid());
        var storage = new TestStorage();
        var handler = new DownloadDocumentHandler(
            new TestDocumentRepository(otherDocument),
            storage);

        var response = await handler.Handle(new DownloadDocumentQuery(
            otherDocument.Id,
            new DocumentActor(Guid.NewGuid(), false)));

        Assert.Null(response);
        Assert.Equal(0, storage.OpenReadCalls);
    }

    [Fact]
    public async Task Admin_can_download_another_users_document()
    {
        var otherDocument = CreateDocument(Guid.NewGuid());
        var storage = new TestStorage();
        var handler = new DownloadDocumentHandler(
            new TestDocumentRepository(otherDocument),
            storage);

        var response = await handler.Handle(new DownloadDocumentQuery(
            otherDocument.Id,
            new DocumentActor(Guid.NewGuid(), true)));

        Assert.NotNull(response);
        Assert.Equal(1, storage.OpenReadCalls);
    }

    [Fact]
    public async Task User_cannot_update_or_delete_another_users_document()
    {
        var otherDocument = CreateDocument(Guid.NewGuid());
        var repository = new TestDocumentRepository(otherDocument);
        var unitOfWork = new TestUnitOfWork();
        var actor = new DocumentActor(Guid.NewGuid(), false);
        var updateHandler = new UpdateDocumentHandler(repository, unitOfWork, new UpdateDocumentValidator());
        var deleteHandler = new DeleteDocumentHandler(repository, unitOfWork, new DeleteDocumentValidator());

        Assert.False(await updateHandler.Handle(new UpdateDocumentCommand(
            otherDocument.Id, "Changed", "", otherDocument.CategoryId, actor)));
        Assert.False(await deleteHandler.Handle(new DeleteDocumentCommand(otherDocument.Id, actor)));
        Assert.Equal("Document", otherDocument.Title);
        Assert.Equal(EntityStatus.Active, otherDocument.Status);
        Assert.Equal(0, unitOfWork.SaveChangesCalls);
    }

    [Fact]
    public async Task User_can_update_and_delete_own_document()
    {
        var owner = Guid.NewGuid();
        var document = CreateDocument(owner);
        var repository = new TestDocumentRepository(document);
        var unitOfWork = new TestUnitOfWork();
        var actor = new DocumentActor(owner, false);
        var updateHandler = new UpdateDocumentHandler(repository, unitOfWork, new UpdateDocumentValidator());
        var deleteHandler = new DeleteDocumentHandler(repository, unitOfWork, new DeleteDocumentValidator());

        Assert.True(await updateHandler.Handle(new UpdateDocumentCommand(
            document.Id, "Updated", "", document.CategoryId, actor)));
        Assert.True(await deleteHandler.Handle(new DeleteDocumentCommand(document.Id, actor)));
        Assert.Equal("Updated", document.Title);
        Assert.Equal(EntityStatus.Deleted, document.Status);
    }

    [Fact]
    public async Task Admin_can_update_and_delete_another_users_document()
    {
        var document = CreateDocument(Guid.NewGuid());
        var repository = new TestDocumentRepository(document);
        var unitOfWork = new TestUnitOfWork();
        var actor = new DocumentActor(Guid.NewGuid(), true);
        var updateHandler = new UpdateDocumentHandler(repository, unitOfWork, new UpdateDocumentValidator());
        var deleteHandler = new DeleteDocumentHandler(repository, unitOfWork, new DeleteDocumentValidator());

        Assert.True(await updateHandler.Handle(new UpdateDocumentCommand(
            document.Id, "Admin updated", "", document.CategoryId, actor)));
        Assert.True(await deleteHandler.Handle(new DeleteDocumentCommand(document.Id, actor)));
        Assert.Equal(EntityStatus.Deleted, document.Status);
    }

    [Fact]
    public async Task User_cannot_run_ocr_or_ai_for_another_users_document()
    {
        var document = CreateDocument(Guid.NewGuid());
        document.SetExtractedText("Stored text");
        var repository = new TestDocumentRepository(document);
        var storage = new TestStorage();
        var ocr = new TestOcrService();
        var ai = new TestAiService();
        var actor = new DocumentActor(Guid.NewGuid(), false);
        var ocrHandler = new ExtractTextHandler(repository, storage, ocr, new TestUnitOfWork());
        var aiHandler = new AnalyzeDocumentHandler(repository, ai);

        await Assert.ThrowsAsync<NotFoundException>(() => ocrHandler.Handle(
            new ExtractTextCommand(document.Id, actor), CancellationToken.None));
        await Assert.ThrowsAsync<NotFoundException>(() => aiHandler.Handle(
            new AnalyzeDocumentCommand(document.Id, actor), CancellationToken.None));
        Assert.Equal(0, ocr.Calls);
        Assert.Equal(0, ai.Calls);
    }

    [Fact]
    public async Task Admin_can_run_ocr_and_ai_for_another_users_document()
    {
        var document = CreateDocument(Guid.NewGuid());
        document.SetExtractedText("Stored text");
        var repository = new TestDocumentRepository(document);
        var storage = new TestStorage();
        var ocr = new TestOcrService();
        var ai = new TestAiService();
        var actor = new DocumentActor(Guid.NewGuid(), true);
        var ocrHandler = new ExtractTextHandler(repository, storage, ocr, new TestUnitOfWork());
        var aiHandler = new AnalyzeDocumentHandler(repository, ai);

        await ocrHandler.Handle(new ExtractTextCommand(document.Id, actor), CancellationToken.None);
        await aiHandler.Handle(new AnalyzeDocumentCommand(document.Id, actor), CancellationToken.None);

        Assert.Equal(1, ocr.Calls);
        Assert.Equal(1, ai.Calls);
    }

    [Fact]
    public async Task Upload_uses_authenticated_user_id_instead_of_client_uploaded_by()
    {
        var authenticatedUserId = Guid.NewGuid();
        var repository = new TestDocumentRepository();
        var storage = new TestStorage();
        var hash = new TestHashService();
        var unitOfWork = new TestUnitOfWork();
        var logger = new RecordingLogger<DocumentsController>();
        var controller = CreateDocumentsController(repository, storage, hash, unitOfWork, logger);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = Principal(authenticatedUserId, "USER")
            }
        };

        var pngPath = Path.Combine(AppContext.BaseDirectory, "TestFiles", "ocr-test.png");
        await using var png = File.OpenRead(pngPath);
        var formFile = new FormFile(png, 0, png.Length, "File", "upload.png")
        {
            Headers = new HeaderDictionary(),
            ContentType = "image/png"
        };
        var request = new CreateDocumentRequest
        {
            File = formFile,
            Title = "Uploaded document",
            Description = "",
            CategoryId = Guid.NewGuid(),
            UploadedBy = Guid.NewGuid()
        };

        var result = await controller.Create(request, CancellationToken.None);

        Assert.IsType<OkObjectResult>(result);
        Assert.Equal(authenticatedUserId, Assert.Single(repository.Documents).UploadedBy);
        var loggedText = string.Join(Environment.NewLine, logger.Messages);
        Assert.DoesNotContain("upload.png", loggedText);
        Assert.DoesNotContain("Uploaded document", loggedText);
        Assert.DoesNotContain(request.CategoryId.ToString(), loggedText);
        Assert.DoesNotContain(request.UploadedBy.ToString(), loggedText);
        Assert.Contains("FileSizeBytes", loggedText);
    }

    [Fact]
    public void Jwt_subject_is_normalized_to_name_identifier_for_actor_resolution()
    {
        var userId = Guid.NewGuid();
        var identity = new ClaimsIdentity(
            [new Claim("sub", userId.ToString()), new Claim(ClaimTypes.Role, "ADMIN")],
            "Bearer",
            ClaimTypes.Name,
            ClaimTypes.Role);
        var principal = new ClaimsPrincipal(identity);

        Assert.True(JwtClaimNormalizer.EnsureNameIdentifier(principal));
        Assert.True(principal.TryGetDocumentActor(out var actor));
        Assert.Equal(userId, actor.UserId);
        Assert.True(actor.IsAdmin);
    }

    [Fact]
    public void Unauthenticated_principal_has_no_document_actor()
    {
        var principal = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, Guid.NewGuid().ToString())]));

        Assert.False(principal.TryGetDocumentActor(out _));
    }

    [Fact]
    public async Task Anonymous_document_action_returns_unauthorized_without_actor()
    {
        var repository = new TestDocumentRepository();
        var controller = CreateDocumentsController(
            repository,
            new TestStorage(),
            new TestHashService(),
            new TestUnitOfWork());
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext
            {
                User = new ClaimsPrincipal(new ClaimsIdentity())
            }
        };

        var result = await controller.Get(CancellationToken.None);

        Assert.IsType<UnauthorizedResult>(result);
    }

    private static DocumentsController CreateDocumentsController(
        TestDocumentRepository repository,
        TestStorage storage,
        TestHashService hash,
        TestUnitOfWork unitOfWork,
        ILogger<DocumentsController>? logger = null)
    {
        return new DocumentsController(
            new CreateDocumentHandler(repository, storage, hash, unitOfWork, new CreateDocumentValidator()),
            new UpdateDocumentHandler(repository, unitOfWork, new UpdateDocumentValidator()),
            new DeleteDocumentHandler(repository, unitOfWork, new DeleteDocumentValidator()),
            new GetDocumentByIdHandler(repository),
            new GetDocumentsHandler(repository),
            new DownloadDocumentHandler(repository, storage),
            logger ?? NullLogger<DocumentsController>.Instance);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public List<string> Messages { get; } = [];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter) =>
            Messages.Add(formatter(state, exception));
    }

    private static ClaimsPrincipal Principal(Guid userId, string role) => new(
        new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
                new Claim(ClaimTypes.Role, role)
            ],
            "Bearer",
            ClaimTypes.Name,
            ClaimTypes.Role));

    private static Document CreateDocument(Guid ownerId)
    {
        return new Document(
            "Document",
            "Description",
            "document.png",
            ".png",
            "image/png",
            45,
            "stored/document.png",
            "hash",
            Guid.NewGuid(),
            ownerId);
    }

    private sealed class TestDocumentRepository : IDocumentRepository
    {
        public List<Document> Documents { get; } = [];

        public TestDocumentRepository(params Document[] documents) => Documents.AddRange(documents);

        public Task<Document?> GetByIdAsync(Guid id, Guid userId, bool isAdmin) =>
            Task.FromResult(Documents.FirstOrDefault(document =>
                document.Id == id && document.Status != EntityStatus.Deleted &&
                (isAdmin || document.UploadedBy == userId)));

        public Task<IReadOnlyList<Document>> GetAllAsync(Guid userId, bool isAdmin) =>
            Task.FromResult<IReadOnlyList<Document>>(Documents.Where(document =>
                document.Status != EntityStatus.Deleted &&
                (isAdmin || document.UploadedBy == userId)).ToList());

        public Task AddAsync(Document document)
        {
            Documents.Add(document);
            return Task.CompletedTask;
        }

        public Task UpdateAsync(Document document) => Task.CompletedTask;
        public Task DeleteAsync(Document document) { Documents.Remove(document); return Task.CompletedTask; }
    }

    private sealed class TestStorage : IFileStorageService
    {
        public int OpenReadCalls { get; private set; }
        public Task<string> SaveAsync(Stream stream, string fileName, CancellationToken cancellationToken = default) => Task.FromResult("stored/file");
        public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default)
        {
            OpenReadCalls++;
            return Task.FromResult<Stream>(new MemoryStream([1]));
        }
    }

    private sealed class TestHashService : IHashService
    {
        public Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default) => Task.FromResult("hash");
    }

    private sealed class TestUnitOfWork : IUnitOfWork
    {
        public int SaveChangesCalls { get; private set; }
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) { SaveChangesCalls++; return Task.FromResult(1); }
        public Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
    }

    private sealed class TestOcrService : IOcrService
    {
        public int Calls { get; private set; }
        public Task<string> ExtractTextAsync(Stream stream, CancellationToken cancellationToken = default) { Calls++; return Task.FromResult("OCR result"); }
    }

    private sealed class TestAiService : IAiService
    {
        public int Calls { get; private set; }
        public Task<AiAnalysisResult> AnalyzeTextAsync(string text, CancellationToken cancellationToken = default)
        {
            Calls++;
            return Task.FromResult(new AiAnalysisResult("summary", [], "category", [], 1m));
        }
    }
}
