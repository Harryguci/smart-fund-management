using Volo.Abp.Modularity;

namespace SmartFundManagementSystemApplication;

[DependsOn(
    typeof(SmartFundManagementSystemApplicationDomainModule),
    typeof(SmartFundManagementSystemApplicationTestBaseModule)
)]
public class SmartFundManagementSystemApplicationDomainTestModule : AbpModule
{

}
