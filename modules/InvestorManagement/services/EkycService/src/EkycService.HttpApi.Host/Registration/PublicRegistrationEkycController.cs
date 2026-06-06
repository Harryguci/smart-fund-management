using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Validation;

namespace EkycService.Registration;

[ApiController]
[Route("api/ekyc/registration")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class PublicRegistrationEkycController : AbpControllerBase
{
    private const int MaxDocumentBytes = 12 * 1024 * 1024;

    private readonly RegistrationSessionAppService _registrationSessionAppService;
    private readonly ILogger<PublicRegistrationEkycController> _logger;

    public PublicRegistrationEkycController(
        RegistrationSessionAppService registrationSessionAppService,
        ILogger<PublicRegistrationEkycController> logger)
    {
        _registrationSessionAppService = registrationSessionAppService;
        _logger = logger;
    }

    [HttpPost("session")]
    public Task<RegistrationSessionDto> CreateSessionAsync()
    {
        return _registrationSessionAppService.CreateSessionAsync();
    }

    [HttpPost("session/{id:guid}/document")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxDocumentBytes)]
    [DisableValidation]
    public Task<IActionResult> UploadDocumentMultipartAsync(Guid id)
    {
        return UploadDocumentFromMultipartAsync(id);
    }

    [HttpPost("session/{id:guid}/document")]
    [Consumes("application/json")]
    [RequestSizeLimit(20 * 1024 * 1024)]
    [DisableValidation]
    public Task<IActionResult> UploadDocumentJsonAsync(Guid id, [FromBody] UploadRegistrationDocumentDto input)
    {
        return UploadDocumentFromJsonAsync(id, input);
    }

    [HttpGet("session/{id:guid}")]
    public Task<RegistrationSessionDto> GetSessionAsync(Guid id)
    {
        return _registrationSessionAppService.GetSessionStatusAsync(id);
    }

    [HttpPut("session/{id:guid}")]
    public Task<RegistrationSessionDto> UpdateSessionAsync(Guid id, [FromBody] UpdateRegistrationSessionDto input)
    {
        return _registrationSessionAppService.UpdateSessionAsync(id, input);
    }

    [HttpPost("session/{id:guid}/tracker/start")]
    public Task<TrackerStartResultDto> StartTrackerAsync(Guid id)
    {
        return _registrationSessionAppService.StartTrackerAsync(id);
    }

    [HttpPost("session/{id:guid}/tracker/feed")]
    public async Task<IActionResult> FeedTrackerAsync(Guid id, [FromBody] TrackerFeedRequestDto input)
    {
        if (!Request.Headers.TryGetValue("X-Tracker-Id", out var trackerHeader) || !Guid.TryParse(trackerHeader, out var trackerId))
        {
            return BadRequest(new { error = new { message = "X-Tracker-Id header is required." } });
        }

        var result = await _registrationSessionAppService.FeedTrackerAsync(id, trackerId, input);
        return Ok(result);
    }

    [HttpDelete("session/{id:guid}/tracker/{trackerId:guid}")]
    public Task StopTrackerAsync(Guid id, Guid trackerId)
    {
        return _registrationSessionAppService.StopTrackerAsync(id, trackerId);
    }

    [HttpPost("session/{id:guid}/verify-face")]
    public Task<TrackerFeedResultDto> VerifyFaceAsync(Guid id, [FromBody] TrackerFeedRequestDto input)
    {
        return _registrationSessionAppService.VerifyFaceAsync(id, input);
    }

    [HttpPost("session/{id:guid}/complete")]
    public Task<CompleteRegistrationSessionResultDto> CompleteAsync(Guid id)
    {
        return _registrationSessionAppService.CompleteSessionAsync(id);
    }

    [HttpPost("session/{id:guid}/validate-completion")]
    public async Task<IActionResult> ValidateCompletionAsync(Guid id)
    {
        using var document = await JsonDocument.ParseAsync(Request.Body);
        if (!document.RootElement.TryGetProperty("completionToken", out var tokenNode))
        {
            return BadRequest(new { error = new { message = "completionToken is required." } });
        }

        var token = tokenNode.GetString() ?? string.Empty;
        var result = await _registrationSessionAppService.ValidateCompletedSessionAsync(id, token);
        return Ok(result);
    }

    private async Task<IActionResult> UploadDocumentFromMultipartAsync(Guid id)
    {
        if (!Request.HasFormContentType)
        {
            _logger.LogWarning(
                "Registration document upload rejected for session {SessionId}: expected multipart/form-data.",
                id);
            return DocumentRequiredError();
        }

        var file = Request.Form.Files.GetFile("document");
        if (file == null || file.Length == 0)
        {
            _logger.LogWarning(
                "Registration document upload rejected for session {SessionId}: missing multipart field 'document'.",
                id);
            return DocumentRequiredError();
        }

        await using var stream = file.OpenReadStream();
        await using var copyStream = new MemoryStream();
        await stream.CopyToAsync(copyStream);
        return await ProcessDocumentUploadAsync(
            id,
            copyStream.ToArray(),
            file.FileName,
            file.ContentType ?? "application/octet-stream");
    }

    private async Task<IActionResult> UploadDocumentFromJsonAsync(Guid id, UploadRegistrationDocumentDto input)
    {
        if (input == null || string.IsNullOrWhiteSpace(input.DataBase64))
        {
            _logger.LogWarning(
                "Registration document upload rejected for session {SessionId}: empty JSON payload.",
                id);
            return DocumentRequiredError();
        }

        byte[] documentBytes;
        try
        {
            documentBytes = DecodeBase64Document(input.DataBase64);
        }
        catch (FormatException ex)
        {
            _logger.LogWarning(
                ex,
                "Registration document upload rejected for session {SessionId}: invalid base64 payload.",
                id);
            return BadRequest(new
            {
                error = new
                {
                    code = "invalid_request",
                    message = "The uploaded document payload is invalid."
                }
            });
        }

        if (documentBytes.Length == 0)
        {
            return DocumentRequiredError();
        }

        if (documentBytes.Length > MaxDocumentBytes)
        {
            _logger.LogWarning(
                "Registration document upload rejected for session {SessionId}: payload size {SizeBytes} exceeds limit.",
                id,
                documentBytes.Length);
            return BadRequest(new
            {
                error = new
                {
                    code = "file_too_large",
                    message = "The identity document must be 12 MB or smaller."
                }
            });
        }

        return await ProcessDocumentUploadAsync(
            id,
            documentBytes,
            input.FileName,
            string.IsNullOrWhiteSpace(input.ContentType) ? "application/octet-stream" : input.ContentType);
    }

    private async Task<IActionResult> ProcessDocumentUploadAsync(
        Guid id,
        byte[] documentBytes,
        string fileName,
        string contentType)
    {
        _logger.LogInformation(
            "Registration document upload started for session {SessionId}: {FileName}, {ContentType}, {SizeBytes} bytes.",
            id,
            fileName,
            contentType,
            documentBytes.Length);

        try
        {
            var session = await _registrationSessionAppService.UploadDocumentAsync(
                id,
                documentBytes,
                fileName,
                contentType);
            _logger.LogInformation(
                "Registration document upload completed for session {SessionId}, status {Status}.",
                id,
                session.Status);
            return Ok(session);
        }
        catch (BusinessException ex) when (ex.Code == "EkycService:SessionNotFound")
        {
            _logger.LogWarning(
                "Registration document upload rejected for session {SessionId}: session not found.",
                id);
            return NotFound(new
            {
                error = new
                {
                    code = "session_not_found",
                    message = "The registration session has expired. Please upload the document again."
                }
            });
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("Failed to load face image", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("No face detected", StringComparison.OrdinalIgnoreCase))
        {
            _logger.LogWarning(
                ex,
                "Registration document upload rejected for session {SessionId}: face not detected in {FileName}.",
                id,
                fileName);
            return BadRequest(new
            {
                error = new
                {
                    code = "face_not_detected",
                    message = "The uploaded document image must be a clear image with a visible face."
                }
            });
        }
    }

    private static IActionResult DocumentRequiredError()
    {
        return new BadRequestObjectResult(new
        {
            error = new
            {
                code = "document_required",
                message = "Identity document image is required."
            }
        });
    }

    private static byte[] DecodeBase64Document(string dataBase64)
    {
        var normalized = dataBase64.Trim();
        var commaIndex = normalized.IndexOf(',');
        if (commaIndex >= 0)
        {
            normalized = normalized[(commaIndex + 1)..];
        }

        return Convert.FromBase64String(normalized);
    }
}
