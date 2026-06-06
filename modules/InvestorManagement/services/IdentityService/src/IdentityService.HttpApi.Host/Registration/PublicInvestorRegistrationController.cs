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
[IgnoreAntiforgeryToken]
public class PublicInvestorRegistrationController : AbpControllerBase
{
    private readonly InvestorPortalRegistrationAppService _investorPortalRegistrationAppService;

    public PublicInvestorRegistrationController(InvestorPortalRegistrationAppService investorPortalRegistrationAppService)
    {
        _investorPortalRegistrationAppService = investorPortalRegistrationAppService;
    }

    [HttpPost("investor")]
    [DisableValidation]
    public virtual async Task<IActionResult> RegisterInvestorAsync([FromBody] FinalizeInvestorPublicRegistrationDto dto)
    {
        try
        {
            await _investorPortalRegistrationAppService.RegisterInvestorAsync(dto);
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
        catch (BusinessException ex) when (ex.Code == "IdentityService:EkycValidationFailed")
        {
            return BadRequest(new { error = new { code = ex.Code, message = "The eKYC session is invalid, expired, or incomplete." } });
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
