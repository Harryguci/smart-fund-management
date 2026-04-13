using System.Linq;
using System.Threading.Tasks;
using IdentityService.Staffing;
using Microsoft.Extensions.Logging;
using Volo.Abp;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;

namespace IdentityService.Registration;

public class SpecialistPublicRegistrationAppService : IdentityServiceAppService, ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IRepository<SpecialistRegistrationRequest, System.Guid> _requestRepository;
    private readonly ILogger<SpecialistPublicRegistrationAppService> _logger;

    public SpecialistPublicRegistrationAppService(
        IdentityUserManager userManager,
        IRepository<SpecialistRegistrationRequest, System.Guid> requestRepository,
        ILogger<SpecialistPublicRegistrationAppService> logger)
    {
        _userManager = userManager;
        _requestRepository = requestRepository;
        _logger = logger;
    }

    public virtual async Task RegisterAsync(RegisterSpecialistPublicDto input)
    {
        IdentityUser? user = null;
        try
        {
            user = new IdentityUser(GuidGenerator.Create(), input.UserName, input.EmailAddress, CurrentTenant.Id);
            user.SetEmailConfirmed(false);
            user.SetIsActive(false);

            var createResult = await _userManager.CreateAsync(user, input.Password);
            if (!createResult.Succeeded)
            {
                var msg = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new BusinessException("IdentityService:SpecialistRegistrationFailed")
                    .WithData("Details", msg);
            }

            var request = new SpecialistRegistrationRequest(
                GuidGenerator.Create(),
                user.Id,
                input.Department.Trim(),
                input.Reason.Trim());

            await _requestRepository.InsertAsync(request);
        }
        catch (BusinessException)
        {
            if (user != null)
            {
                try
                {
                    await _userManager.DeleteAsync(user);
                }
                catch (System.Exception ex)
                {
                    _logger.LogWarning(ex, "Rollback: failed to delete specialist user {UserId}", user.Id);
                }
            }

            throw;
        }
        catch (System.Exception)
        {
            if (user != null)
            {
                try
                {
                    await _userManager.DeleteAsync(user);
                }
                catch (System.Exception ex)
                {
                    _logger.LogWarning(ex, "Rollback: failed to delete specialist user {UserId}", user.Id);
                }
            }

            throw;
        }
    }
}
