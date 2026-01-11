using System.Net;
using System.Text.Json;
using Serilog;

namespace ApiGateway.Middleware;

public class ExceptionHandlingMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private static Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var requestId = context.Request.Headers["X-Gateway-Request-Id"].FirstOrDefault()
                        ?? Guid.NewGuid().ToString();

        Log.Error(
            exception,
            "Unhandled exception occurred. RequestId: {RequestId}, Path: {Path}",
            requestId,
            context.Request.Path
        );

        var (statusCode, errorCode, message) = exception switch
        {
            UnauthorizedAccessException => (HttpStatusCode.Unauthorized, "UNAUTHORIZED", "Access denied"),
            ArgumentException => (HttpStatusCode.BadRequest, "BAD_REQUEST", exception.Message),
            KeyNotFoundException => (HttpStatusCode.NotFound, "NOT_FOUND", "Resource not found"),
            TimeoutException => (HttpStatusCode.GatewayTimeout, "GATEWAY_TIMEOUT", "Request timeout"),
            HttpRequestException => (HttpStatusCode.ServiceUnavailable, "SERVICE_UNAVAILABLE", "Backend service unavailable"),
            _ => (HttpStatusCode.InternalServerError, "INTERNAL_ERROR", "An internal error occurred")
        };

        var errorResponse = new
        {
            error = new
            {
                code = errorCode,
                message = message,
                timestamp = DateTimeOffset.UtcNow.ToString("o"),
                requestId = requestId,
                path = context.Request.Path.ToString()
            }
        };

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        return context.Response.WriteAsJsonAsync(errorResponse);
    }
}
