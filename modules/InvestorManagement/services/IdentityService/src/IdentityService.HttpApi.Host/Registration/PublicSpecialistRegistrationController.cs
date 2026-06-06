using System.Threading.Tasks;
using IdentityService.Registration;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace IdentityService.Registration;

[ApiController]
[Route("api/public/registration")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class PublicSpecialistRegistrationController : AbpControllerBase
{
    private readonly SpecialistPublicRegistrationAppService _specialistPublicRegistrationAppService;

    public PublicSpecialistRegistrationController(SpecialistPublicRegistrationAppService specialistPublicRegistrationAppService)
    {
        _specialistPublicRegistrationAppService = specialistPublicRegistrationAppService;
    }

    [HttpPost("specialist")]
    public Task RegisterAsync([FromBody] RegisterSpecialistPublicDto input)
    {
        return _specialistPublicRegistrationAppService.RegisterAsync(input);
    }
}
