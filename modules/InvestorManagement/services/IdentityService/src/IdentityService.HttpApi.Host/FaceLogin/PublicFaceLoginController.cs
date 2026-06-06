using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace IdentityService.FaceLogin;

[ApiController]
[Route("api/public/account")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class PublicFaceLoginController : AbpControllerBase
{
    private readonly FaceLoginAppService _faceLoginAppService;

    public PublicFaceLoginController(FaceLoginAppService faceLoginAppService)
    {
        _faceLoginAppService = faceLoginAppService;
    }

    [HttpPost("face-login")]
    public async Task<IActionResult> FaceLoginAsync([FromBody] FaceLoginCompleteDto input)
    {
        try
        {
            await _faceLoginAppService.CompleteFaceLoginAsync(input);
            return Ok(new { success = true });
        }
        catch (BusinessException ex) when (ex.Code == "IdentityService:FaceLoginFailed")
        {
            return Unauthorized(new
            {
                error = new
                {
                    code = "face_login_failed",
                    message = "Unable to complete face login. Please try again or use password login."
                }
            });
        }
    }
}
