using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp.AspNetCore.Mvc;

namespace InvestorProfileService.Investors;

[Authorize]
[Route("api/investors/dashboard-preferences")]
public class DashboardPreferencesController : AbpControllerBase
{
    private readonly IInvestorAppService _investorAppService;

    public DashboardPreferencesController(IInvestorAppService investorAppService)
    {
        _investorAppService = investorAppService;
    }

    [HttpGet("me")]
    public virtual Task<DashboardPreferencesDto> GetMyAsync()
    {
        return _investorAppService.GetMyDashboardPreferencesAsync();
    }

    [HttpPut("me")]
    public virtual Task<DashboardPreferencesDto> UpdateMyAsync([FromBody] UpdateDashboardPreferencesDto input)
    {
        return _investorAppService.UpdateMyDashboardPreferencesAsync(input);
    }
}
