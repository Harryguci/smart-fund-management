using System;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Http;

namespace EkycService.Registration;

public class RegistrationUploadExceptionMiddleware
{
    private readonly RequestDelegate _next;

    public RegistrationUploadExceptionMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (BadHttpRequestException ex)
        {
            if (!IsRegistrationUploadPath(context.Request))
            {
                throw;
            }

            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                error = new
                {
                    code = "invalid_request",
                    message = "The upload request was rejected. Use a JPEG or PNG image up to 12 MB."
                }
            }));
        }
    }

    private static bool IsRegistrationUploadPath(HttpRequest request) =>
        HttpMethods.IsPost(request.Method)
        && request.Path.StartsWithSegments("/api/ekyc/registration/session", StringComparison.OrdinalIgnoreCase)
        && request.Path.Value?.EndsWith("/document", StringComparison.OrdinalIgnoreCase) == true;
}
