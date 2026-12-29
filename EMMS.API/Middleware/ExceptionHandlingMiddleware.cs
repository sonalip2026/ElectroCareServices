using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace EMMS.API.Middleware;

public sealed class ExceptionHandlingMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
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
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "Resource not found on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(context, StatusCodes.Status404NotFound, "Not Found", ex.Message);
        }
        catch (UnauthorizedAccessException ex)
        {
            _logger.LogWarning(ex, "Forbidden access on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(context, StatusCodes.Status403Forbidden, "Forbidden", ex.Message);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            _logger.LogWarning(ex, "Concurrency conflict on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(
                context,
                StatusCodes.Status409Conflict,
                "Conflict",
                "The record was modified by another request. Refresh and retry.");
        }
        catch (ArgumentException ex)
        {
            _logger.LogWarning(ex, "Invalid argument on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(context, StatusCodes.Status400BadRequest, "Bad Request", ex.Message);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogWarning(ex, "Business rule violation on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(context, StatusCodes.Status400BadRequest, "Bad Request", ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled exception on {Method} {Path} ({TraceId})",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            await WriteErrorResponseAsync(
                context,
                StatusCodes.Status500InternalServerError,
                "Internal Server Error",
                "An unexpected error occurred while processing your request.");
        }
    }

    private static async Task WriteErrorResponseAsync(
        HttpContext context,
        int statusCode,
        string error,
        string message)
    {
        if (context.Response.HasStarted)
            return;

        context.Response.Clear();
        context.Response.StatusCode = statusCode;
        context.Response.ContentType = "application/json";

        var payload = new
        {
            statusCode,
            error,
            message,
            traceId = context.TraceIdentifier
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(payload, JsonOptions));
    }
}
