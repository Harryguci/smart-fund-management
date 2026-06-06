using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace IdentityService.FaceLogin;

[RemoteService(IsEnabled = false)]
public class InternalUserLookupAppService : ApplicationService, ITransientDependency
{
    private readonly IdentityUserManager _userManager;
    private readonly IdentityRoleManager _roleManager;

    public InternalUserLookupAppService(IdentityUserManager userManager, IdentityRoleManager roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public virtual async Task<InternalUserLookupDto> FindByUserNameAsync(string userName)
    {
        var user = await _userManager.FindByNameAsync(userName.Trim());
        if (user == null)
        {
            throw new BusinessException("IdentityService:UserNotFound");
        }

        var investorRole = await _roleManager.FindByNameAsync("Investor");
        var hasInvestorRole = investorRole != null &&
                              await _userManager.IsInRoleAsync(user, investorRole.Name!);

        return new InternalUserLookupDto
        {
            UserId = user.Id,
            UserName = user.UserName ?? userName,
            IsActive = user.IsActive,
            HasInvestorRole = hasInvestorRole
        };
    }
}
