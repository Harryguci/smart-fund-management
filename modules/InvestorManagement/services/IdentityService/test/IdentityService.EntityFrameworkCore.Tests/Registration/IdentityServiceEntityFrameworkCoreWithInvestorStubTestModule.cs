using IdentityService.EntityFrameworkCore;
using Volo.Abp.Modularity;

namespace IdentityService;

/// <summary>
/// EF Core test stack plus stub InvestorProfile HTTP API (for investor registration integration tests only).
/// </summary>
[DependsOn(
    typeof(IdentityServiceEntityFrameworkCoreTestModule),
    typeof(IdentityServiceInvestorRegistrationStubHttpModule)
)]
public class IdentityServiceEntityFrameworkCoreWithInvestorStubTestModule : AbpModule
{
}
