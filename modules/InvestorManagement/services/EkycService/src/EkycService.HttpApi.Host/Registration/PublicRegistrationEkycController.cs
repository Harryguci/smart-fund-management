using System;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Validation;

namespace EkycService.Registration;

[ApiController]
[Route("api/ekyc/registration")]
[AllowAnonymous]
public class PublicRegistrationEkycController : AbpControllerBase
{
    private readonly RegistrationSessionAppService _registrationSessionAppService;

    public PublicRegistrationEkycController(RegistrationSessionAppService registrationSessionAppService)
    {
        _registrationSessionAppService = registrationSessionAppService;
    }

    [HttpPost("session")]
    public Task<RegistrationSessionDto> CreateSessionAsync()
    {
        return _registrationSessionAppService.CreateSessionAsync();
    }

    [HttpPost("session/{id:guid}/document")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [DisableValidation]
    public async Task<IActionResult> UploadDocumentAsync(Guid id)
    {
        var file = Request.Form.Files.GetFile("document");
        if (file == null || file.Length == 0)
        {
            return BadRequest(new { error = new { message = "Identity document image is required." } });
        }

        try
        {
            await using var stream = file.OpenReadStream();
            await using var copyStream = new MemoryStream();
            await stream.CopyToAsync(copyStream);
            var session = await _registrationSessionAppService.UploadDocumentAsync(id, copyStream.ToArray(), file.FileName, file.ContentType);
            return Ok(session);
        }
        catch (InvalidOperationException ex) when (
            ex.Message.Contains("Failed to load face image", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("No face detected", StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new
            {
                error = new
                {
                    message = "The uploaded document image must be a clear image with a visible face."
                }
            });
        }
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
}
