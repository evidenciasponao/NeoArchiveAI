using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using NeoArchiveAI.Api.Controllers;
using NeoArchiveAI.Api.Middleware;
using NeoArchiveAI.Api.Security;
using NeoArchiveAI.Application.Abstractions.Services;
using NeoArchiveAI.Application.Abstractions.Storage;
using NeoArchiveAI.Application.Abstractions.Persistence;
using NeoArchiveAI.Application.AI.Models;
using NeoArchiveAI.Application.DependencyInjection;
using NeoArchiveAI.Application.Documents;
using NeoArchiveAI.Application.Documents.Commands.CreateDocument;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Domain.Enums;
using NeoArchiveAI.Infrastructure.DependencyInjection;
using NeoArchiveAI.Infrastructure.Persistence.Contexts;
using Testcontainers.PostgreSql;

namespace NeoArchiveAI.Tests;

public sealed class AuthorizationApiFixture : IAsyncLifetime
{
    private const string JwtIssuer = "NeoArchiveAI.IntegrationTests";
    private const string JwtAudience = "NeoArchiveAI.IntegrationTests";
    private const string JwtSecret = "integration-tests-only-secret-key-long-enough-for-hmac-sha256";

    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17")
        .WithDatabase("neoarchive_authorization_tests")
        .WithUsername("integration_tests")
        .WithPassword("integration_tests_only")
        .Build();

    private IHost _host = null!;

    public HttpClient Client { get; private set; } = null!;
    public TestUserSet Users { get; private set; } = null!;
    public TestDocumentSet Documents { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = _postgres.GetConnectionString(),
                ["Jwt:SecretKey"] = JwtSecret,
                ["Jwt:Issuer"] = JwtIssuer,
                ["Jwt:Audience"] = JwtAudience,
                ["Jwt:ExpirationMinutes"] = "30",
                ["DocumentUpload:MaxFileSizeBytes"] = DocumentUploadOptions.DefaultMaxFileSizeBytes.ToString()
            })
            .Build();

        _host = await new HostBuilder()
            .ConfigureWebHost(webHost =>
            {
                webHost.UseEnvironment("Testing");
                webHost.UseTestServer();
                webHost.ConfigureServices(services => ConfigureServices(services, configuration));
                webHost.Configure(ConfigurePipeline);
            })
            .StartAsync();

        Client = _host.GetTestClient();
        await ResetDatabaseAsync();
    }

    public async Task ResetDatabaseAsync()
    {
        var png = await File.ReadAllBytesAsync(Path.Combine(
            AppContext.BaseDirectory,
            "TestFiles",
            "ocr-test.png"));

        await using var scope = _host.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        // This context points only at the per-fixture Testcontainers database.
        // EnsureCreated creates the current model directly and does not run migrations.
        await database.Database.EnsureDeletedAsync();
        await database.Database.EnsureCreatedAsync();

        var userA = NewUser("user-a@example.test");
        var userB = NewUser("user-b@example.test");
        var admin = NewUser("admin@example.test");
        admin.PromoteToAdmin();

        var categoryId = Guid.NewGuid();
        var documentA = NewDocument(userA.Id, categoryId, "user-a.png", "seed/user-a.png", png);
        var documentB = NewDocument(userB.Id, categoryId, "user-b.png", "seed/user-b.png", png);
        documentA.SetExtractedText("Text owned by user A.");
        documentB.SetExtractedText("Text owned by user B.");

        database.Users.AddRange(userA, userB, admin);
        database.Categories.Add(new Category("Integration category", "Shared"));
        database.Documents.AddRange(documentA, documentB);
        await database.SaveChangesAsync();

        var storage = scope.ServiceProvider.GetRequiredService<TestFileStorage>();
        storage.Clear();
        storage.Put("seed/user-a.png", png);
        storage.Put("seed/user-b.png", png);

        Users = new TestUserSet(userA, userB, admin);
        Documents = new TestDocumentSet(documentA, documentB, categoryId);
    }

    public string CreateToken(User user)
    {
        using var scope = _host.Services.CreateScope();
        return scope.ServiceProvider.GetRequiredService<IJwtService>().GenerateToken(user);
    }

    public AsyncServiceScope CreateScope() => _host.Services.CreateAsyncScope();

    public async Task DisposeAsync()
    {
        Client?.Dispose();
        if (_host is not null)
        {
            await _host.StopAsync();
            _host.Dispose();
        }

        await _postgres.DisposeAsync();
    }

    private static void ConfigureServices(IServiceCollection services, IConfiguration configuration)
    {
        services.AddControllers()
            .AddApplicationPart(typeof(DocumentsController).Assembly);
        services.AddApplication(DocumentUploadOptions.DefaultMaxFileSizeBytes);
        services.AddInfrastructure(configuration);

        services.RemoveAll<IFileStorageService>();
        services.AddSingleton<TestFileStorage>();
        services.AddSingleton<IFileStorageService>(provider => provider.GetRequiredService<TestFileStorage>());

        services.RemoveAll<IOcrService>();
        services.AddSingleton<IOcrService, TestOcrService>();
        services.RemoveAll<IAiService>();
        services.AddSingleton<IAiService, TestAiService>();

        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(options =>
            {
                options.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidateAudience = true,
                    ValidateLifetime = true,
                    ValidateIssuerSigningKey = true,
                    ValidIssuer = JwtIssuer,
                    ValidAudience = JwtAudience,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(JwtSecret)),
                    RoleClaimType = ClaimTypes.Role,
                    ClockSkew = TimeSpan.Zero
                };
                options.Events = new JwtBearerEvents
                {
                    OnTokenValidated = context =>
                    {
                        if (context.Principal is null ||
                            !JwtClaimNormalizer.EnsureNameIdentifier(context.Principal))
                        {
                            context.Fail("A valid subject claim is required.");
                        }

                        return Task.CompletedTask;
                    }
                };
            });

        services.AddAuthorization(options =>
            options.AddPolicy("AdminOnly", policy => policy
                .RequireAuthenticatedUser()
                .RequireRole("ADMIN")));
    }

    private static void ConfigurePipeline(IApplicationBuilder app)
    {
        app.UseMiddleware<ExceptionMiddleware>();
        app.UseRouting();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseEndpoints(endpoints => endpoints.MapControllers());
    }

    private static User NewUser(string email) =>
        new("Integration", "User", email, "integration-test-password-hash");

    private static Document NewDocument(
        Guid ownerId,
        Guid categoryId,
        string fileName,
        string storagePath,
        byte[] bytes) =>
        new("Document", "Test document", fileName, ".png", "image/png", bytes.Length,
            storagePath, $"hash-{fileName}", categoryId, ownerId);
}

public sealed record TestUserSet(User UserA, User UserB, User Admin);

public sealed record TestDocumentSet(Document DocumentA, Document DocumentB, Guid CategoryId);

public sealed class TestFileStorage : IFileStorageService
{
    private readonly Dictionary<string, byte[]> _files = new(StringComparer.Ordinal);

    public void Clear() => _files.Clear();

    public void Put(string path, byte[] bytes) => _files[path] = bytes;

    public async Task<string> SaveAsync(
        Stream stream,
        string fileName,
        CancellationToken cancellationToken = default)
    {
        using var contents = new MemoryStream();
        await stream.CopyToAsync(contents, cancellationToken);
        var path = $"uploaded/{Guid.NewGuid():N}/{Path.GetFileName(fileName)}";
        _files[path] = contents.ToArray();
        return path;
    }

    public Task<Stream> OpenReadAsync(
        string storagePath,
        CancellationToken cancellationToken = default)
    {
        if (!_files.TryGetValue(storagePath, out var contents))
        {
            throw new FileNotFoundException("Test file not found.");
        }

        Stream stream = new MemoryStream(contents, writable: false);
        return Task.FromResult(stream);
    }
}

public sealed class TestOcrService : IOcrService
{
    public Task<string> ExtractTextAsync(Stream stream, CancellationToken cancellationToken = default) =>
        Task.FromResult("Extracted test text.");
}

public sealed class TestAiService : IAiService
{
    public Task<AiAnalysisResult> AnalyzeTextAsync(string text, CancellationToken cancellationToken = default) =>
        Task.FromResult(new AiAnalysisResult("Test summary", ["test"], "Integration", ["test"], 0.99m));
}
