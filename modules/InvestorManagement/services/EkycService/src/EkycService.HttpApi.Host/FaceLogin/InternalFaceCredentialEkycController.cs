using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;

namespace EkycService.FaceLogin;

[RemoteService(IsMetadataEnabled = false)]
[Route("api/internal/ekyc/face-credentials")]
[ApiController]
[AllowAnonymous]
[ServiceFilter(typeof(InternalEkycApiKeyFilter))]
public class InternalFaceCredentialEkycController : AbpControllerBase
{
    private readonly FaceCredentialAppService _faceCredentialAppService;

    public InternalFaceCredentialEkycController(FaceCredentialAppService faceCredentialAppService)
    {
        _faceCredentialAppService = faceCredentialAppService;
    }

    [HttpPost("enroll")]
    public Task EnrollAsync([FromBody] EnrollFaceCredentialDto input)
    {
        return _faceCredentialAppService.EnrollFromRegistrationSessionAsync(input);
    }
}
