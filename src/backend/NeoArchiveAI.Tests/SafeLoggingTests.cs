using System.Net;
using Microsoft.Extensions.Options;
using NeoArchiveAI.Infrastructure.AI.Clients;
using NeoArchiveAI.Infrastructure.AI.Models.OpenAI;
using NeoArchiveAI.Infrastructure.Configuration;
using NeoArchiveAI.Infrastructure.Services;

namespace NeoArchiveAI.Tests;

public sealed class SafeLoggingTests
{
    [Fact]
    public async Task OpenAi_http_error_does_not_include_response_body()
    {
        const string privateBody = "provider response with sensitive content";
        var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(
            HttpStatusCode.ServiceUnavailable)
        {
            Content = new StringContent(privateBody)
        });
        var client = new OpenAiClient(
            new HttpClient(handler),
            Options.Create(new AiOptions { BaseUrl = "https://example.invalid/v1/" }));

        var exception = await Assert.ThrowsAsync<HttpRequestException>(
            () => client.SendAsync(new ChatRequest()));

        Assert.Equal(HttpStatusCode.ServiceUnavailable, exception.StatusCode);
        Assert.Contains("503", exception.Message);
        Assert.DoesNotContain(privateBody, exception.ToString());
    }

    [Fact]
    public async Task Invalid_ai_response_is_not_in_exception_or_inner_exception()
    {
        const string privateResponse = "private generated response";
        var client = new StubOpenAiClient(new ChatResponse
        {
            Choices =
            [
                new Choice
                {
                    Message = new ChatMessageResponse { Content = privateResponse }
                }
            ]
        });
        var service = new OpenAiService(
            client,
            Options.Create(new AiOptions()));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.AnalyzeTextAsync("private OCR text"));

        Assert.Contains("could not be parsed", exception.Message);
        Assert.DoesNotContain(privateResponse, exception.ToString());
        Assert.DoesNotContain("private OCR text", exception.ToString());
        Assert.Null(exception.InnerException);
    }

    private sealed class StubHttpMessageHandler(
        Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) =>
            Task.FromResult(responseFactory(request));
    }

    private sealed class StubOpenAiClient(ChatResponse response) : IOpenAiClient
    {
        public Task<ChatResponse> SendAsync(
            ChatRequest request,
            CancellationToken cancellationToken = default) => Task.FromResult(response);
    }
}
