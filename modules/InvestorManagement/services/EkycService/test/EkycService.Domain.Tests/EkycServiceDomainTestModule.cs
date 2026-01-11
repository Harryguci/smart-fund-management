using Volo.Abp.Modularity;

namespace EkycService;

[DependsOn(
    typeof(EkycServiceDomainModule),
    typeof(EkycServiceTestBaseModule)
)]
public class EkycServiceDomainTestModule : AbpModule
{

}
