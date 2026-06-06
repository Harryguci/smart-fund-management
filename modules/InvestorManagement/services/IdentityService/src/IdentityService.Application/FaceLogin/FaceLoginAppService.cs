using System;
using System.Threading.Tasks;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using Microsoft.AspNetCore.Identity;

namespace IdentityService.FaceLogin;

[RemoteService(IsEnabled = false)]
public class FaceLoginAppService : ApplicationService, ITransientDependency
{
    private readonly SignInManager<Volo.Abp.Identity.IdentityUser> _signInManager;
    private readonly IdentityUserManager _userManager;
    private readonly IFaceLoginAssertionValidator _assertionValidator;
    private readonly IDistributedCache _distributedCache;
    private readonly ILogger<FaceLoginAppService> _logger;

    public FaceLoginAppService(
        SignInManager<Volo.Abp.Identity.IdentityUser> signInManager,
        IdentityUserManager userManager,
        IFaceLoginAssertionValidator assertionValidator,
        IDistributedCache distributedCache,
        ILogger<FaceLoginAppService> logger)
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _assertionValidator = assertionValidator;
        _distributedCache = distributedCache;
        _logger = logger;
    }

    public virtual async Task CompleteFaceLoginAsync(FaceLoginCompleteDto input)
    {
        var validation = _assertionValidator.Validate(input.Assertion);
        if (!validation.IsValid)
        {
            _logger.LogWarning("Face login assertion rejected: {Reason}", validation.FailureReason);
            throw new BusinessException("IdentityService:FaceLoginFailed");
        }

        var replayKey = $"face-login:jti:{validation.Jti}";
        var existing = await _distributedCache.GetStringAsync(replayKey);
        if (!string.IsNullOrEmpty(existing))
        {
            _logger.LogWarning("Face login assertion replay detected for jti {Jti}", validation.Jti);
            throw new BusinessException("IdentityService:FaceLoginFailed");
        }

        await _distributedCache.SetStringAsync(
            replayKey,
            "1",
            new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(2)
            });

        var user = await _userManager.FindByIdAsync(validation.UserId.ToString());
        if (user == null || !user.IsActive)
        {
            throw new BusinessException("IdentityService:FaceLoginFailed");
        }

        if (!await _userManager.IsInRoleAsync(user, "Investor"))
        {
            throw new BusinessException("IdentityService:FaceLoginFailed");
        }

        await _signInManager.SignInAsync(user, isPersistent: true);
        _logger.LogInformation("Face login completed for user {UserId}", user.Id);
    }
}
