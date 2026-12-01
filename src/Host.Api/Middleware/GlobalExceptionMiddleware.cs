using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace School.Host.Api.Middleware;

/// <summary>
/// Catches unhandled exceptions across the pipeline, logs structured diagnostics with a trace ID,
/// and returns a safe RFC 7807 ProblemDetails JSON payload without leaking stack traces or SQL details.
/// </summary>
public sealed class GlobalExceptionMiddleware
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            _logger.LogInformation("Request {Method} {Path} was cancelled by client. TraceId={TraceId}",
                context.Request.Method, context.Request.Path, context.TraceIdentifier);
            if (!context.Response.HasStarted)
            {
                context.Response.StatusCode = 499;
            }
        }
        catch (Exception ex)
        {
            var (statusCode, title, detail) = MapException(ex);

            _logger.LogError(ex,
                "Unhandled exception on {Method} {Path} -> HTTP {StatusCode}. TraceId={TraceId}",
                context.Request.Method, context.Request.Path, statusCode, context.TraceIdentifier);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = statusCode,
                Title = title,
                Detail = detail,
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = context.TraceIdentifier;

            await context.Response.WriteAsync(JsonSerializer.Serialize(problem, JsonOptions)).ConfigureAwait(false);
        }
    }

    private static (int StatusCode, string Title, string Detail) MapException(Exception ex) => ex switch
    {
        UnauthorizedAccessException => (
            (int)HttpStatusCode.Forbidden,
            "Access Denied",
            "You do not have permission to perform this action."),
        KeyNotFoundException => (
            (int)HttpStatusCode.NotFound,
            "Resource Not Found",
            "The requested item could not be found."),
        ArgumentException => (
            (int)HttpStatusCode.BadRequest,
            "Invalid Request",
            "The request contains invalid parameters."),
        _ => (
            (int)HttpStatusCode.InternalServerError,
            "Server Error",
            "An unexpected error occurred. Please try again in a moment.")
    };
}
