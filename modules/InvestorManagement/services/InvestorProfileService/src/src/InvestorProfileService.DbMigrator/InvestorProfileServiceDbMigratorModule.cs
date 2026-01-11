using InvestorProfileService.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace InvestorProfileService.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(InvestorProfileServiceEntityFrameworkCoreModule),
    typeof(InvestorProfileServiceApplicationContractsModule)
)]
public class InvestorProfileServiceDbMigratorModule : AbpModule
{
}
