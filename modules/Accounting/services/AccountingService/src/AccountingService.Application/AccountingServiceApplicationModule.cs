using Volo.Abp.Modularity;

namespace AccountingService.Application;

[DependsOn(
    typeof(AccountingServiceDomainModule),
    typeof(AccountingServiceApplicationContractsModule)
)]
public class AccountingServiceApplicationModule : AbpModule
{
}
