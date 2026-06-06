using System;
using System.Linq;
using System.Threading.Tasks;
using EkycService.Registration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace EkycService.FaceLogin;

[RemoteService(IsEnabled = false)]
public class FaceLoginAppService : EkycServiceAppService
{
    private readonly IRepository<InvestorFaceCredential, Guid> _credentialRepository;
    private readonly IRepository<FaceLoginAttempt, Guid> _attemptRepository;
    private readonly IFaceVerificationProvider _faceVerificationProvider;
    private readonly IFaceLoginAssertionService _assertionService;
    private readonly IIdentityUserLookupClient _identityUserLookupClient;
    private readonly FaceLoginSettings _settings;
    private readonly ILogger<FaceLoginAppService> _logger;

    public FaceLoginAppService(
        IRepository<InvestorFaceCredential, Guid> credentialRepository,
        IRepository<FaceLoginAttempt, Guid> attemptRepository,
        IFaceVerificationProvider faceVerificationProvider,
        IFaceLoginAssertionService assertionService,
        IIdentityUserLookupClient identityUserLookupClient,
        IOptions<FaceLoginSettings> settings,
        ILogger<FaceLoginAppService> logger)
    {
        _credentialRepository = credentialRepository;
        _attemptRepository = attemptRepository;
        _faceVerificationProvider = faceVerificationProvider;
        _assertionService = assertionService;
        _identityUserLookupClient = identityUserLookupClient;
        _settings = settings.Value;
        _logger = logger;
    }

    public virtual async Task<FaceLoginVerifyResultDto> VerifyAsync(VerifyFaceLoginDto input, string? clientIp = null)
    {
        var normalizedUserName = input.UserName.Trim().ToUpperInvariant();
        await EnsureNotRateLimitedAsync(normalizedUserName);

        Guid? userId = null;
        float? similarity = null;
        var succeeded = false;

        try
        {
            var user = await _identityUserLookupClient.FindByUserNameAsync(input.UserName.Trim());
            if (user == null || !user.IsActive || !user.HasInvestorRole)
            {
                throw new BusinessException("EkycService:FaceLoginFailed");
            }

            userId = user.UserId;

            var credential = await _credentialRepository.FirstOrDefaultAsync(x =>
                x.UserId == user.UserId && x.IsActive);
            if (credential == null || credential.FaceTemplate.Length == 0)
            {
                throw new BusinessException("EkycService:FaceLoginFailed");
            }

            var imageBytes = DecodeBase64Image(input.ImageBase64);
            similarity = await _faceVerificationProvider.VerifyAsync(credential.FaceTemplate, imageBytes);
            var threshold = _faceVerificationProvider.GetMatchingThreshold();
            if (similarity < threshold)
            {
                _logger.LogWarning(
                    "Face login below threshold for {UserName}: similarity {Similarity} < {Threshold}",
                    input.UserName.Trim(),
                    similarity,
                    threshold);
                throw new BusinessException("EkycService:FaceLoginFailed");
            }


            credential.MarkUsed();
            await _credentialRepository.UpdateAsync(credential, autoSave: true);

            var assertion = _assertionService.CreateAssertion(user.UserId, out _, out _);
            succeeded = true;

            return new FaceLoginVerifyResultDto
            {
                Assertion = assertion,
                ExpiresInSeconds = _settings.AssertionLifetimeSeconds
            };
        }
        finally
        {
            await _attemptRepository.InsertAsync(
                new FaceLoginAttempt(
                    GuidGenerator.Create(),
                    userId,
                    normalizedUserName,
                    succeeded,
                    similarity,
                    clientIp),
                autoSave: true);
        }
    }

    private async Task EnsureNotRateLimitedAsync(string normalizedUserName)
    {
        var windowStart = DateTime.UtcNow.AddMinutes(-_settings.AttemptWindowMinutes);
        var queryable = await _attemptRepository.GetQueryableAsync();
        var recentCount = queryable.Count(x =>
            x.UserNameNormalized == normalizedUserName && x.CreationTime >= windowStart);

        if (recentCount >= _settings.MaxAttemptsPerUserName)
        {
            throw new BusinessException("EkycService:FaceLoginRateLimited");
        }
    }

    private static byte[] DecodeBase64Image(string base64)
    {
        var payload = base64.Trim();
        var commaIndex = payload.IndexOf(',');
        if (commaIndex >= 0)
        {
            payload = payload[(commaIndex + 1)..];
        }

        try
        {
            return Convert.FromBase64String(payload);
        }
        catch (FormatException)
        {
            throw new BusinessException("EkycService:FaceLoginFailed");
        }
    }
}
