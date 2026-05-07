using System.Text.Json;
using System.Threading.Tasks;
using IdentityService.Registration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Validation;

namespace IdentityService.Registration;

[ApiController]
[Route("api/public/registration")]
[AllowAnonymous]
public class PublicInvestorRegistrationController : AbpControllerBase
{
    private readonly InvestorPortalRegistrationAppService _investorPortalRegistrationAppService;

    public PublicInvestorRegistrationController(InvestorPortalRegistrationAppService investorPortalRegistrationAppService)
    {
        _investorPortalRegistrationAppService = investorPortalRegistrationAppService;
    }

    /// <summary>Multipart: form field "metadata" (JSON of RegisterInvestorPublicDto) and optional "document" file.</summary>
    [HttpPost("investor")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [DisableValidation]
    public virtual async Task<IActionResult> RegisterInvestorAsync()
    {
        var form = await Request.ReadFormAsync();
        var metadata = form["metadata"].ToString();
        var document = form.Files.GetFile("document");

        if (string.IsNullOrWhiteSpace(metadata))
        {
            return BadRequest(new { error = new { message = "metadata is required" } });
        }

        RegisterInvestorPublicDto? dto;
        try
        {
            dto = JsonSerializer.Deserialize<RegisterInvestorPublicDto>(metadata, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (JsonException)
        {
            return BadRequest(new { error = new { message = "Invalid metadata JSON" } });
        }

        if (dto == null)
        {
            return BadRequest(new { error = new { message = "Invalid metadata" } });
        }

        if (document == null || document.Length == 0)
        {
            return BadRequest(new { error = new { message = "Identity document file is required" } });
        }

        try
        {
            await using var docStream = document.OpenReadStream();
            await _investorPortalRegistrationAppService.RegisterInvestorAsync(
                dto,
                docStream,
                document.FileName,
                document.ContentType);
        }
        catch (BusinessException ex) when (ex.Code == "InvestorProfileService:EmailAlreadyExists" || ex.Code == "InvestorProfileService:IdentityNumberAlreadyExists")
        {
            return Conflict(new
            {
                error = new
                {
                    code = ex.Code,
                    message = ex.Code == "InvestorProfileService:EmailAlreadyExists"
                        ? "This email is already linked to an existing investor profile."
                        : "This identity number is already linked to an existing investor profile."
                }
            });
        }
        catch (BusinessException ex) when (ex.Code == "IdentityService:InvestorRegistrationFailed")
        {
            return BadRequest(new { error = new { code = ex.Code, message = "Could not create account. Check username/email/password policy." } });
        }

        return Ok(new { success = true });
    }

    /// <summary>Extracts identity document details using DocumentAgent.</summary>
    [HttpPost("ocr-identity-document")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    [Consumes("multipart/form-data")]
    [DisableValidation]
    public virtual async Task<IActionResult> ExtractIdentityDocumentAsync(
        [FromServices] IDocumentAgentClient documentAgentClient)
    {
        var document = Request.Form.Files.GetFile("document");
        if (document == null || document.Length == 0)
        {
            return BadRequest(new { error = new { message = "Identity document file is required" } });
        }

        try
        {
            await using var docStream = document.OpenReadStream();
            var result = await documentAgentClient.ExtractIdentityDocumentAsync(docStream, document.FileName);
            return Ok(result);
        }
        catch (System.Exception ex)
        {
            return StatusCode(500, new { error = new { message = "Failed to process identity document", details = ex.Message } });
        }
    }
}
