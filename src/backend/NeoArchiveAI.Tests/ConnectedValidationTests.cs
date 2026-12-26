using NeoArchiveAI.Application.Abstractions.Hashing;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.Abstractions.Services;
using NeoArchiveAI.Application.Abstractions.Storage;
using NeoArchiveAI.Application.Authentication.Commands.Login;
using NeoArchiveAI.Application.Categories.Commands.CreateCategory;
using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Application.Documents;
using NeoArchiveAI.Application.Exceptions;
using NeoArchiveAI.Application.Users.Commands.CreateUser;
using NeoArchiveAI.Application.Users.Commands.UpdateUser;
using NeoArchiveAI.Domain.Entities;

namespace NeoArchiveAI.Tests;

public sealed class ConnectedValidationTests
{
    [Fact]
    public async Task Empty_login_is_rejected_before_repository_access()
    {
        var repository = new RecordingUserRepository();
        var handler = new LoginHandler(
            repository,
            new NoopPasswordHasher(),
            new NoopJwtService(),
            new NoopUnitOfWork(),
            new LoginValidator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new LoginCommand("", ""), CancellationToken.None));

        Assert.False(repository.Accessed);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public async Task Empty_category_name_is_rejected_before_repository_access(string name)
    {
        var repository = new RecordingCategoryRepository();
        var handler = new CreateCategoryHandler(
            repository,
            new NoopUnitOfWork(),
            new CreateCategoryValidator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateCategoryCommand(name, "")));

        Assert.False(repository.Added);
    }

    [Fact]
    public async Task Category_name_over_limit_is_rejected_before_repository_access()
    {
        var repository = new RecordingCategoryRepository();
        var handler = new CreateCategoryHandler(
            repository,
            new NoopUnitOfWork(),
            new CreateCategoryValidator());

        await Assert.ThrowsAsync<ValidationException>(() =>
            handler.Handle(new CreateCategoryCommand(new string('a', 101), "")));

        Assert.False(repository.Added);
    }

    [Fact]
    public async Task Invalid_document_is_rejected_before_processing_or_persistence()
    {
        var repository = new RecordingDocumentRepository();
        var storage = new RecordingStorage();
        var hash = new RecordingHashService();
        var handler = new CreateDocumentHandler(
            repository,
            storage,
            hash,
            new NoopUnitOfWork(),
            new CreateDocumentValidator());

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new CreateDocumentCommand(
                new MemoryStream(), "", "", "", "", Guid.Empty,
                new DocumentActor(Guid.NewGuid(), false))));

        Assert.False(repository.Added);
        Assert.False(storage.Saved);
        Assert.False(hash.Computed);
    }

    [Fact]
    public async Task Empty_document_is_rejected_before_processing_or_persistence()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler();

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            ValidDocumentCommand(new MemoryStream())));

        Assert.False(repository.Added);
        Assert.False(storage.Saved);
        Assert.False(hash.Computed);
    }

    [Fact]
    public async Task Oversized_document_is_rejected_before_processing_or_persistence()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler(maxFileSizeBytes: 32);

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            ValidDocumentCommand(new MemoryStream(ValidPngBytes()))));

        Assert.False(repository.Added);
        Assert.False(storage.Saved);
        Assert.False(hash.Computed);
    }

    [Fact]
    public async Task Unsupported_extension_is_rejected()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler();
        var command = ValidDocumentCommand(new MemoryStream(ValidPngBytes())) with
        {
            FileName = "document.docx",
            MimeType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document"
        };

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(command));

        AssertNoDocumentSideEffects(repository, storage, hash);
    }

    [Fact]
    public async Task Incompatible_mime_type_is_rejected()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler();
        var command = ValidDocumentCommand(new MemoryStream(ValidPngBytes())) with
        {
            MimeType = "image/jpeg"
        };

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(command));

        AssertNoDocumentSideEffects(repository, storage, hash);
    }

    [Fact]
    public async Task Forged_file_content_is_rejected_before_processing_or_persistence()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler();

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            ValidDocumentCommand(new MemoryStream("not a PNG"u8.ToArray()))));

        AssertNoDocumentSideEffects(repository, storage, hash);
    }

    [Fact]
    public async Task Valid_file_is_accepted_and_persisted()
    {
        var (handler, repository, storage, hash) = CreateDocumentHandler();

        var result = await handler.Handle(
            ValidDocumentCommand(new MemoryStream(ValidPngBytes())));

        Assert.NotEqual(Guid.Empty, result.Id);
        Assert.True(repository.Added);
        Assert.True(storage.Saved);
        Assert.True(hash.Computed);
    }

    [Fact]
    public async Task Invalid_user_creation_is_rejected_before_repository_access()
    {
        var repository = new RecordingUserRepository();
        var handler = new CreateUserHandler(
            repository,
            new NoopPasswordHasher(),
            new NoopUnitOfWork(),
            new CreateUserValidator());

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new CreateUserCommand("", "", "invalid", "weak"), CancellationToken.None));

        Assert.False(repository.Accessed);
    }

    [Fact]
    public async Task Invalid_user_update_is_rejected_before_repository_access()
    {
        var repository = new RecordingUserRepository();
        var handler = new UpdateUserHandler(
            repository,
            new NoopUnitOfWork(),
            new UpdateUserValidator());

        await Assert.ThrowsAsync<ValidationException>(() => handler.Handle(
            new UpdateUserCommand(Guid.Empty, "", "", "invalid"), CancellationToken.None));

        Assert.False(repository.Accessed);
    }

    [Fact]
    public async Task Valid_category_creation_still_reaches_repository()
    {
        var repository = new RecordingCategoryRepository();
        var handler = new CreateCategoryHandler(
            repository,
            new NoopUnitOfWork(),
            new CreateCategoryValidator());

        var result = await handler.Handle(new CreateCategoryCommand("Reports", "Archive"));

        Assert.True(repository.Added);
        Assert.Equal("Reports", result.Name);
    }

    private sealed class RecordingCategoryRepository : ICategoryRepository
    {
        public bool Added { get; private set; }
        public Task<Category?> GetByIdAsync(Guid id) => Task.FromResult<Category?>(null);
        public Task<IReadOnlyList<Category>> GetAllAsync() => Task.FromResult<IReadOnlyList<Category>>([]);
        public Task AddAsync(Category category) { Added = true; return Task.CompletedTask; }
        public Task UpdateAsync(Category category) => Task.CompletedTask;
        public Task DeleteAsync(Category category) => Task.CompletedTask;
    }

    private static (CreateDocumentHandler Handler, RecordingDocumentRepository Repository,
        RecordingStorage Storage, RecordingHashService Hash) CreateDocumentHandler(
            long maxFileSizeBytes = DocumentUploadOptions.DefaultMaxFileSizeBytes)
    {
        var repository = new RecordingDocumentRepository();
        var storage = new RecordingStorage();
        var hash = new RecordingHashService();
        var handler = new CreateDocumentHandler(
            repository,
            storage,
            hash,
            new NoopUnitOfWork(),
            new CreateDocumentValidator(new DocumentUploadOptions(maxFileSizeBytes)));
        return (handler, repository, storage, hash);
    }

    private static CreateDocumentCommand ValidDocumentCommand(Stream stream) => new(
        stream,
        "document.png",
        "image/png",
        "Valid document",
        "",
        Guid.NewGuid(),
        new DocumentActor(Guid.NewGuid(), false));

    private static byte[] ValidPngBytes()
        => File.ReadAllBytes(Path.Combine(
            AppContext.BaseDirectory,
            "TestFiles",
            "ocr-test.png"));

    private static void AssertNoDocumentSideEffects(
        RecordingDocumentRepository repository,
        RecordingStorage storage,
        RecordingHashService hash)
    {
        Assert.False(repository.Added);
        Assert.False(storage.Saved);
        Assert.False(hash.Computed);
    }

    private sealed class RecordingDocumentRepository : IDocumentRepository
    {
        public bool Added { get; private set; }
        public Task<Document?> GetByIdAsync(Guid id, Guid userId, bool isAdmin) => Task.FromResult<Document?>(null);
        public Task<IReadOnlyList<Document>> GetAllAsync(Guid userId, bool isAdmin) => Task.FromResult<IReadOnlyList<Document>>([]);
        public Task AddAsync(Document document) { Added = true; return Task.CompletedTask; }
        public Task UpdateAsync(Document document) => Task.CompletedTask;
        public Task DeleteAsync(Document document) => Task.CompletedTask;
    }

    private sealed class RecordingUserRepository : IUserRepository
    {
        public bool Accessed { get; private set; }
        public Task<User?> GetByIdAsync(Guid id) { Accessed = true; return Task.FromResult<User?>(null); }
        public Task<User?> GetByEmailAsync(string email) { Accessed = true; return Task.FromResult<User?>(null); }
        public Task<IReadOnlyList<User>> GetAllAsync() => Task.FromResult<IReadOnlyList<User>>([]);
        public Task<int> CountActiveAdministratorsAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task AddAsync(User user) { Accessed = true; return Task.CompletedTask; }
        public Task UpdateAsync(User user) { Accessed = true; return Task.CompletedTask; }
        public Task DeleteAsync(User user) { Accessed = true; return Task.CompletedTask; }
    }

    private sealed class NoopUnitOfWork : IUnitOfWork
    {
        public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) => Task.FromResult(0);
        public Task<TResult> ExecuteInSerializableTransactionAsync<TResult>(Func<CancellationToken, Task<TResult>> operation, CancellationToken cancellationToken = default) => operation(cancellationToken);
    }

    private sealed class NoopPasswordHasher : IPasswordHasher
    {
        public string Hash(string password) => password;
        public bool Verify(string password, string passwordHash) => false;
    }

    private sealed class NoopJwtService : IJwtService
    {
        public string GenerateToken(User user) => string.Empty;
        public DateTime GetExpiration() => DateTime.UtcNow;
    }

    private sealed class RecordingStorage : IFileStorageService
    {
        public bool Saved { get; private set; }
        public Task<string> SaveAsync(Stream stream, string fileName, CancellationToken cancellationToken = default) { Saved = true; return Task.FromResult("stored"); }
        public Task<Stream> OpenReadAsync(string storagePath, CancellationToken cancellationToken = default) => Task.FromResult<Stream>(Stream.Null);
    }

    private sealed class RecordingHashService : IHashService
    {
        public bool Computed { get; private set; }
        public Task<string> ComputeHashAsync(Stream stream, CancellationToken cancellationToken = default) { Computed = true; return Task.FromResult("hash"); }
    }
}
