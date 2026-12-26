using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using NeoArchiveAI.Api.Middleware;
using NeoArchiveAI.Application.Exceptions;

namespace NeoArchiveAI.Tests;

public sealed class ExceptionMiddlewareTests
{
    [Fact]
    public async Task Unexpected_exception_returns_generic_500_without_logging_exception_message()
    {
        const string internalMessage = "Connection string and stack trace details";
        var exception = new InvalidOperationException(internalMessage);
        var logger = new RecordingLogger<ExceptionMiddleware>();

        var (statusCode, body) = await InvokeMiddleware(exception, logger);

        Assert.Equal(StatusCodes.Status500InternalServerError, statusCode);
        Assert.Equal("ServerError", body.RootElement.GetProperty("error").GetString());
        Assert.Equal(
            "An unexpected error occurred.",
            body.RootElement.GetProperty("message").GetString());
        Assert.DoesNotContain(internalMessage, body.RootElement.ToString());
        Assert.Null(logger.Exception);
        Assert.Contains(nameof(InvalidOperationException), logger.Message);
        Assert.DoesNotContain(internalMessage, logger.Message);
    }

    [Fact]
    public async Task Validation_exception_returns_400()
    {
        var exception = new ValidationException(new Dictionary<string, string[]>
        {
            ["Email"] = ["Email is required."]
        });

        var (statusCode, body) = await InvokeMiddleware(exception);

        Assert.Equal(StatusCodes.Status400BadRequest, statusCode);
        Assert.Equal("ValidationError", body.RootElement.GetProperty("error").GetString());
        Assert.True(body.RootElement.TryGetProperty("details", out _));
    }

    [Fact]
    public async Task Unauthorized_exception_returns_401()
    {
        var (statusCode, body) = await InvokeMiddleware(
            new UnauthorizedAccessException("Private auth detail"));

        Assert.Equal(StatusCodes.Status401Unauthorized, statusCode);
        Assert.Equal("Unauthorized", body.RootElement.GetProperty("error").GetString());
        Assert.Equal(
            "Invalid email or password.",
            body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Not_found_exception_returns_404()
    {
        var (statusCode, body) = await InvokeMiddleware(
            new NotFoundException("Document not found."));

        Assert.Equal(StatusCodes.Status404NotFound, statusCode);
        Assert.Equal("NotFound", body.RootElement.GetProperty("error").GetString());
        Assert.Equal("Document not found.", body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Conflict_exception_returns_409()
    {
        var (statusCode, body) = await InvokeMiddleware(
            new ConflictException("The operation conflicts with current state."));

        Assert.Equal(StatusCodes.Status409Conflict, statusCode);
        Assert.Equal("Conflict", body.RootElement.GetProperty("error").GetString());
        Assert.Equal(
            "The operation conflicts with current state.",
            body.RootElement.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Known_exception_messages_are_not_written_to_logs()
    {
        const string privateDetail = "sensitive request detail";
        var logger = new RecordingLogger<ExceptionMiddleware>();
        var exception = new NotFoundException(privateDetail);

        await InvokeMiddleware(exception, logger);

        Assert.DoesNotContain(privateDetail, logger.Message);
        Assert.Null(logger.Exception);
    }

    private static async Task<(int StatusCode, JsonDocument Body)> InvokeMiddleware(
        Exception exception,
        RecordingLogger<ExceptionMiddleware>? logger = null)
    {
        var context = new DefaultHttpContext();
        await using var responseBody = new MemoryStream();
        context.Response.Body = responseBody;

        var middleware = new ExceptionMiddleware(
            _ => throw exception,
            logger ?? new RecordingLogger<ExceptionMiddleware>());

        await middleware.InvokeAsync(context);

        responseBody.Position = 0;
        var body = await JsonDocument.ParseAsync(responseBody);
        return (context.Response.StatusCode, body);
    }

    private sealed class RecordingLogger<T> : ILogger<T>
    {
        public Exception? Exception { get; private set; }
        public string Message { get; private set; } = string.Empty;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            Exception = exception;
            Message = formatter(state, exception);
        }
    }
}
