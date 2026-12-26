using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NeoArchiveAI.Domain.Entities;
using NeoArchiveAI.Infrastructure.Persistence.Contexts;

namespace NeoArchiveAI.Tests;

public sealed class AuthorizationHttpPostgresTests : IClassFixture<AuthorizationApiFixture>
{
    private readonly AuthorizationApiFixture _fixture;

    public AuthorizationHttpPostgresTests(AuthorizationApiFixture fixture)
    {
        _fixture = fixture;
    }

    [Fact]
    public async Task Anonymous_requests_to_documents_and_users_return_401()
    {
        await _fixture.ResetDatabaseAsync();

        using var documents = await _fixture.Client.GetAsync("/api/documents");
        using var users = await _fixture.Client.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.Unauthorized, documents.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, users.StatusCode);
    }

    [Fact]
    public async Task User_gets_403_and_admin_can_access_users_api()
    {
        await _fixture.ResetDatabaseAsync();

        using var userResponse = await SendAsAsync(
            HttpMethod.Get,
            "/api/users",
            _fixture.Users.UserA);
        using var adminResponse = await SendAsAsync(
            HttpMethod.Get,
            "/api/users",
            _fixture.Users.Admin);

        Assert.Equal(HttpStatusCode.Forbidden, userResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, adminResponse.StatusCode);
    }

    [Fact]
    public async Task User_can_list_and_query_own_documents()
    {
        await _fixture.ResetDatabaseAsync();

        using var list = await SendAsAsync(HttpMethod.Get, "/api/documents", _fixture.Users.UserA);
        using var listJson = await JsonDocument.ParseAsync(await list.Content.ReadAsStreamAsync());
        using var own = await SendAsAsync(
            HttpMethod.Get,
            $"/api/documents/{_fixture.Documents.DocumentA.Id}",
            _fixture.Users.UserA);

        Assert.Equal(HttpStatusCode.OK, list.StatusCode);
        Assert.Single(listJson.RootElement.EnumerateArray());
        Assert.Equal(HttpStatusCode.OK, own.StatusCode);
    }

    [Fact]
    public async Task User_cannot_query_another_users_document_and_gets_404()
    {
        await _fixture.ResetDatabaseAsync();

        using var response = await SendAsAsync(
            HttpMethod.Get,
            $"/api/documents/{_fixture.Documents.DocumentB.Id}",
            _fixture.Users.UserA);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task User_cannot_download_another_users_document_and_gets_404()
    {
        await _fixture.ResetDatabaseAsync();

        using var response = await SendAsAsync(
            HttpMethod.Get,
            $"/api/documents/{_fixture.Documents.DocumentB.Id}/download",
            _fixture.Users.UserA);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task User_cannot_update_or_delete_another_users_document()
    {
        await _fixture.ResetDatabaseAsync();
        var documentId = _fixture.Documents.DocumentB.Id;

        using var update = new HttpRequestMessage(HttpMethod.Put, $"/api/documents/{documentId}")
        {
            Content = JsonContent.Create(new
            {
                title = "Unauthorized update",
                description = "",
                categoryId = _fixture.Documents.CategoryId
            })
        };
        update.Headers.Authorization = Bearer(_fixture.Users.UserA);
        using var updateResponse = await _fixture.Client.SendAsync(update);
        using var deleteResponse = await SendAsAsync(
            HttpMethod.Delete,
            $"/api/documents/{documentId}",
            _fixture.Users.UserA);

        Assert.Equal(HttpStatusCode.NotFound, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, deleteResponse.StatusCode);

        await using var scope = _fixture.CreateScope();
        var persisted = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .Documents.SingleAsync(document => document.Id == documentId);
        Assert.Equal("Document", persisted.Title);
        Assert.Equal(NeoArchiveAI.Domain.Enums.EntityStatus.Active, persisted.Status);
    }

    [Fact]
    public async Task User_cannot_run_ocr_or_ai_on_another_users_document()
    {
        await _fixture.ResetDatabaseAsync();
        var documentId = _fixture.Documents.DocumentB.Id;

        using var ocr = await SendAsAsync(
            HttpMethod.Post,
            $"/api/ocr/{documentId}",
            _fixture.Users.UserA);
        using var ai = await SendAsAsync(
            HttpMethod.Post,
            $"/api/ai/analyze/{documentId}",
            _fixture.Users.UserA);

        Assert.Equal(HttpStatusCode.NotFound, ocr.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ai.StatusCode);
    }

    [Fact]
    public async Task Admin_can_access_documents_owned_by_both_users()
    {
        await _fixture.ResetDatabaseAsync();

        using var list = await SendAsAsync(HttpMethod.Get, "/api/documents", _fixture.Users.Admin);
        using var listJson = await JsonDocument.ParseAsync(await list.Content.ReadAsStreamAsync());
        Assert.Equal(2, listJson.RootElement.GetArrayLength());

        foreach (var document in new[] { _fixture.Documents.DocumentA, _fixture.Documents.DocumentB })
        {
            using var get = await SendAsAsync(
                HttpMethod.Get,
                $"/api/documents/{document.Id}",
                _fixture.Users.Admin);
            using var download = await SendAsAsync(
                HttpMethod.Get,
                $"/api/documents/{document.Id}/download",
                _fixture.Users.Admin);
            using var ocr = await SendAsAsync(
                HttpMethod.Post,
                $"/api/ocr/{document.Id}",
                _fixture.Users.Admin);
            using var ai = await SendAsAsync(
                HttpMethod.Post,
                $"/api/ai/analyze/{document.Id}",
                _fixture.Users.Admin);

            Assert.Equal(HttpStatusCode.OK, get.StatusCode);
            Assert.Equal(HttpStatusCode.OK, download.StatusCode);
            Assert.Equal(HttpStatusCode.OK, ocr.StatusCode);
            Assert.Equal(HttpStatusCode.OK, ai.StatusCode);
        }

        using var update = new HttpRequestMessage(
            HttpMethod.Put,
            $"/api/documents/{_fixture.Documents.DocumentB.Id}")
        {
            Content = JsonContent.Create(new
            {
                title = "Admin update",
                description = "",
                categoryId = _fixture.Documents.CategoryId
            })
        };
        update.Headers.Authorization = Bearer(_fixture.Users.Admin);
        using var updateResponse = await _fixture.Client.SendAsync(update);
        using var deleteResponse = await SendAsAsync(
            HttpMethod.Delete,
            $"/api/documents/{_fixture.Documents.DocumentB.Id}",
            _fixture.Users.Admin);
        Assert.Equal(HttpStatusCode.NoContent, updateResponse.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
    }

    [Fact]
    public async Task Upload_ignores_forged_uploaded_by_and_persists_jwt_identity()
    {
        await _fixture.ResetDatabaseAsync();
        var png = await File.ReadAllBytesAsync(Path.Combine(
            AppContext.BaseDirectory,
            "TestFiles",
            "ocr-test.png"));
        using var content = new MultipartFormDataContent();
        var file = new ByteArrayContent(png);
        file.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        content.Add(file, "File", "claimed-user-b.png");
        content.Add(new StringContent("Forged owner upload"), "Title");
        content.Add(new StringContent("Integration test upload"), "Description");
        content.Add(new StringContent(_fixture.Documents.CategoryId.ToString()), "CategoryId");
        content.Add(new StringContent(_fixture.Users.UserB.Id.ToString()), "UploadedBy");

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/documents")
        {
            Content = content
        };
        request.Headers.Authorization = Bearer(_fixture.Users.UserA);
        using var response = await _fixture.Client.SendAsync(request);

        Assert.True(
            response.StatusCode == HttpStatusCode.OK,
            $"Expected OK for document upload; received {(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        await using var scope = _fixture.CreateScope();
        var persisted = await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>()
            .Documents.SingleAsync(document => document.Title == "Forged owner upload");
        Assert.Equal(_fixture.Users.UserA.Id, persisted.UploadedBy);
        Assert.NotEqual(_fixture.Users.UserB.Id, persisted.UploadedBy);
    }

    [Fact]
    public async Task Categories_remain_available_to_both_roles_and_are_shared()
    {
        await _fixture.ResetDatabaseAsync();
        using var userCreate = new HttpRequestMessage(HttpMethod.Post, "/api/categories")
        {
            Content = JsonContent.Create(new
            {
                name = "Created by USER",
                description = "Global category"
            })
        };
        userCreate.Headers.Authorization = Bearer(_fixture.Users.UserA);
        using var created = await _fixture.Client.SendAsync(userCreate);
        using var adminList = await SendAsAsync(
            HttpMethod.Get,
            "/api/categories",
            _fixture.Users.Admin);

        Assert.Equal(HttpStatusCode.OK, created.StatusCode);
        Assert.Equal(HttpStatusCode.OK, adminList.StatusCode);
        using var categories = await JsonDocument.ParseAsync(await adminList.Content.ReadAsStreamAsync());
        Assert.Contains(categories.RootElement.EnumerateArray(), category =>
            category.GetProperty("name").GetString() == "Created by USER");
    }

    private async Task<HttpResponseMessage> SendAsAsync(HttpMethod method, string path, User actor)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = Bearer(actor);
        return await _fixture.Client.SendAsync(request);
    }

    private AuthenticationHeaderValue Bearer(User actor) =>
        new("Bearer", _fixture.CreateToken(actor));

}
