using Volo.Abp.Modularity;

namespace EkycService;

[DependsOn(
    typeof(EkycServiceApplicationModule),
    typeof(EkycServiceDomainTestModule)
)]
public class EkycServiceApplicationTestModule : AbpModule
{

}
