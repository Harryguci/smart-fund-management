using System;
using System.Linq;
using System.Threading.Tasks;
using EkycService.Registration;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace EkycService.FaceLogin;

[RemoteService(IsEnabled = false)]
public class FaceCredentialAppService : EkycServiceAppService
{
    private readonly IRepository<InvestorFaceCredential, Guid> _credentialRepository;
    private readonly IRepository<RegistrationSession, Guid> _sessionRepository;
    private readonly IFaceTemplateProvider _faceTemplateProvider;
    private readonly ILogger<FaceCredentialAppService> _logger;

    public FaceCredentialAppService(
        IRepository<InvestorFaceCredential, Guid> credentialRepository,
        IRepository<RegistrationSession, Guid> sessionRepository,
        IFaceTemplateProvider faceTemplateProvider,
        ILogger<FaceCredentialAppService> logger)
    {
        _credentialRepository = credentialRepository;
        _sessionRepository = sessionRepository;
        _faceTemplateProvider = faceTemplateProvider;
        _logger = logger;
    }

    public virtual async Task EnrollFromRegistrationSessionAsync(EnrollFaceCredentialDto input)
    {
        var session = await _sessionRepository.GetAsync(input.RegistrationSessionId);
        if (session.Status != RegistrationSessionStatus.Completed)
        {
            throw new BusinessException("EkycService:SessionNotVerified");
        }

        if (session.DocumentImage == null || session.DocumentImage.Length == 0)
        {
            throw new BusinessException("EkycService:DocumentFaceMissing");
        }

        // Same reference template as registration liveness (document photo → Luxand template).
        var referenceTemplate = await _faceTemplateProvider.ExtractTemplateAsync(session.DocumentImage);

        var existing = await _credentialRepository.FirstOrDefaultAsync(x =>
            x.UserId == input.UserId && x.IsActive);

        if (existing == null)
        {
            var credential = new InvestorFaceCredential(
                GuidGenerator.Create(),
                input.UserId,
                referenceTemplate,
                session.Id);
            await _credentialRepository.InsertAsync(credential, autoSave: true);
            _logger.LogInformation(
                "Enrolled face credential for user {UserId} from session {SessionId} ({TemplateBytes} bytes)",
                input.UserId,
                session.Id,
                referenceTemplate.Length);
            return;
        }

        existing.ReplaceTemplate(referenceTemplate, session.Id);
        await _credentialRepository.UpdateAsync(existing, autoSave: true);
        _logger.LogInformation(
            "Updated face credential for user {UserId} from session {SessionId} ({TemplateBytes} bytes)",
            input.UserId,
            session.Id,
            referenceTemplate.Length);
    }
}
