using System.Net;
using NeoArchiveAI.Application.Exceptions;

namespace NeoArchiveAI.Api.Middleware;

public sealed class ExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionMiddleware> _logger;

    public ExceptionMiddleware(
        RequestDelegate next,
        ILogger<ExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (ValidationException exception)
        {
            _logger.LogWarning("Request validation failed.");

            context.Response.StatusCode = (int)HttpStatusCode.BadRequest;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "ValidationError",
                message = exception.Message,
                details = exception.Errors
            });
        }
        catch (ConflictException exception)
        {
            _logger.LogWarning("Request could not be completed because of a state conflict.");

            context.Response.StatusCode = (int)HttpStatusCode.Conflict;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Conflict",
                message = exception.Message
            });
        }
        catch (NotFoundException exception)
        {
            _logger.LogWarning("Requested resource was not found.");

            context.Response.StatusCode = (int)HttpStatusCode.NotFound;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "NotFound",
                message = exception.Message
            });
        }
        catch (UnauthorizedAccessException)
        {
            _logger.LogWarning("Authentication failed.");

            context.Response.StatusCode = (int)HttpStatusCode.Unauthorized;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "Unauthorized",
                message = "Invalid email or password."
            });
        }
        catch (Exception exception)
        {
            _logger.LogError(
                "Unhandled exception. Method: {Method}; TraceId: {TraceId}; ExceptionType: {ExceptionType}; StackTrace: {StackTrace}",
                context.Request.Method,
                context.TraceIdentifier,
                exception.GetType().FullName,
                exception.StackTrace);

            context.Response.StatusCode = (int)HttpStatusCode.InternalServerError;

            await context.Response.WriteAsJsonAsync(new
            {
                error = "ServerError",
                message = "An unexpected error occurred."
            });
        }
    }
}
