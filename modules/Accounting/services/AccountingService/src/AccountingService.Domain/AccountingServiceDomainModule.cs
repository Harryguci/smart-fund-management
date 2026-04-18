using Volo.Abp.Domain;
using Volo.Abp.Modularity;

namespace AccountingService.Domain;

[DependsOn(
    typeof(AbpDddDomainModule)
)]
public class AccountingServiceDomainModule : AbpModule
{
}
