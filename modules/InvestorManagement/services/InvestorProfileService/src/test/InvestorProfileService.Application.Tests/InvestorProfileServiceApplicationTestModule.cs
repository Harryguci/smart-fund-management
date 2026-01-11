using Volo.Abp.Modularity;

namespace InvestorProfileService;

[DependsOn(
    typeof(InvestorProfileServiceApplicationModule),
    typeof(InvestorProfileServiceDomainTestModule)
)]
public class InvestorProfileServiceApplicationTestModule : AbpModule
{

}
