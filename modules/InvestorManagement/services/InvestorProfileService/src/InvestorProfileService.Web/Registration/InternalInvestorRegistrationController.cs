using System;
using System.Threading.Tasks;
using InvestorProfileService.Investors;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace InvestorProfileService.Web.Registration;

[RemoteService(IsMetadataEnabled = false)]
[Route("api/internal/investors")]
[ApiController]
[AllowAnonymous]
[ServiceFilter(typeof(InternalRegistrationApiKeyFilter))]
public class InternalInvestorRegistrationController : AbpControllerBase
{
    private readonly InvestorRegistrationInternalAppService _registrationInternalAppService;

    public InternalInvestorRegistrationController(InvestorRegistrationInternalAppService registrationInternalAppService)
    {
        _registrationInternalAppService = registrationInternalAppService;
    }

    [HttpPost("profiles")]
    public Task<InvestorDto> CreateProfileAsync([FromBody] CreateInvestorDto input)
    {
        return _registrationInternalAppService.CreateProfileForRegistrationAsync(input);
    }

    [HttpPost("profiles/{investorId:guid}/identity-document")]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<ActionResult<InvestorIdentityDocumentDto>> UploadDocumentAsync(
        Guid investorId)
    {
        var form = await Request.ReadFormAsync();
        var file = form.Files.GetFile("file");
        if (file == null || file.Length == 0)
        {
            return BadRequest();
        }

        await using var stream = file.OpenReadStream();
        var dto = await _registrationInternalAppService.SaveIdentityDocumentAsync(
            investorId,
            stream,
            file.FileName,
            file.ContentType);
        return Ok(dto);
    }

    [HttpDelete("profiles/{investorId:guid}")]
    public Task DeleteProfileAsync(Guid investorId)
    {
        return _registrationInternalAppService.DeleteProfileForRollbackAsync(investorId);
    }

    [HttpGet("profiles/by-user/{userId:guid}")]
    public Task<InvestorDto> GetProfileByUserIdAsync(Guid userId)
    {
        return _registrationInternalAppService.GetProfileByUserIdForInternalAsync(userId);
    }
}
