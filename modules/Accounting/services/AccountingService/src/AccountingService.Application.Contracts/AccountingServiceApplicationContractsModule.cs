using Volo.Abp.Application;
using Volo.Abp.Modularity;

namespace AccountingService.Application.Contracts;

[DependsOn(
    typeof(AbpDddApplicationContractsModule)
)]
public class AccountingServiceApplicationContractsModule : AbpModule
{
}
