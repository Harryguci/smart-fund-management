using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace EkycService.FaceLogin;

[ApiController]
[Route("api/ekyc/login")]
[AllowAnonymous]
[IgnoreAntiforgeryToken]
public class PublicFaceLoginEkycController : AbpControllerBase
{
    private readonly FaceLoginAppService _faceLoginAppService;

    public PublicFaceLoginEkycController(FaceLoginAppService faceLoginAppService)
    {
        _faceLoginAppService = faceLoginAppService;
    }

    [HttpPost("verify")]
    public async Task<IActionResult> VerifyAsync([FromBody] VerifyFaceLoginDto input)
    {
        try
        {
            var result = await _faceLoginAppService.VerifyAsync(
                input,
                HttpContext.Connection.RemoteIpAddress?.ToString());
            return Ok(result);
        }
        catch (BusinessException ex) when (ex.Code == "EkycService:FaceLoginRateLimited")
        {
            return StatusCode(429, new
            {
                error = new
                {
                    code = "face_login_rate_limited",
                    message = "Too many face login attempts. Please try again later or use password login."
                }
            });
        }
        catch (BusinessException ex) when (ex.Code == "EkycService:FaceLoginFailed")
        {
            return Unauthorized(new
            {
                error = new
                {
                    code = "face_login_failed",
                    message = "Unable to verify face. Check your username and try again, or use password login."
                }
            });
        }
    }
}
