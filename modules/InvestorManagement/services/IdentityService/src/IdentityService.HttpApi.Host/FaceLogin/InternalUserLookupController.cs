using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace IdentityService.FaceLogin;

[RemoteService(IsMetadataEnabled = false)]
[Route("api/internal/users")]
[ApiController]
[AllowAnonymous]
[ServiceFilter(typeof(InternalRegistrationApiKeyFilter))]
public class InternalUserLookupController : AbpControllerBase
{
    private readonly InternalUserLookupAppService _internalUserLookupAppService;

    public InternalUserLookupController(InternalUserLookupAppService internalUserLookupAppService)
    {
        _internalUserLookupAppService = internalUserLookupAppService;
    }

    [HttpGet("by-username/{userName}")]
    public async Task<ActionResult<InternalUserLookupDto>> FindByUserNameAsync(string userName)
    {
        try
        {
            var result = await _internalUserLookupAppService.FindByUserNameAsync(userName);
            return Ok(result);
        }
        catch (BusinessException ex) when (ex.Code == "IdentityService:UserNotFound")
        {
            return NotFound();
        }
    }
}
