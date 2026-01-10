using Volo.Abp.Modularity;

namespace SmartFundManagementSystemApplication;

[DependsOn(
    typeof(SmartFundManagementSystemApplicationApplicationModule),
    typeof(SmartFundManagementSystemApplicationDomainTestModule)
)]
public class SmartFundManagementSystemApplicationApplicationTestModule : AbpModule
{

}
