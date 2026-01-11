using Volo.Abp.Modularity;

namespace InvestorProfileService;

[DependsOn(
    typeof(InvestorProfileServiceDomainModule),
    typeof(InvestorProfileServiceTestBaseModule)
)]
public class InvestorProfileServiceDomainTestModule : AbpModule
{

}
