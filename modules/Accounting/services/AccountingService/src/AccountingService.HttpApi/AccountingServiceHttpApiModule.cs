using Volo.Abp.Modularity;
using Volo.Abp.AspNetCore.Mvc;

namespace AccountingService.HttpApi;

[DependsOn(
    typeof(AbpAspNetCoreMvcModule),
    typeof(AccountingServiceApplicationContractsModule)
)]
public class AccountingServiceHttpApiModule : AbpModule
{
}
