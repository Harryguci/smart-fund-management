using System.Diagnostics;
using Serilog;

namespace ApiGateway.Middleware;

public class RequestLoggingMiddleware : IMiddleware
{
    public async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = context.Request.Headers["X-Gateway-Request-Id"].FirstOrDefault()
                        ?? Guid.NewGuid().ToString();

        // Log request
        Log.Information(
            "HTTP {Method} {Path} started. RequestId: {RequestId}, RemoteIP: {RemoteIP}",
            context.Request.Method,
            context.Request.Path,
            requestId,
            context.Connection.RemoteIpAddress?.ToString() ?? "Unknown"
        );

        try
        {
            await next(context);
        }
        finally
        {
            stopwatch.Stop();

            // Log response
            Log.Information(
                "HTTP {Method} {Path} completed in {ElapsedMs}ms. RequestId: {RequestId}, StatusCode: {StatusCode}",
                context.Request.Method,
                context.Request.Path,
                stopwatch.ElapsedMilliseconds,
                requestId,
                context.Response.StatusCode
            );
        }
    }
}
