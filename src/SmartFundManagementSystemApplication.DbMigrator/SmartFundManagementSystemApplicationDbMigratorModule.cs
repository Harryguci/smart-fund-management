using SmartFundManagementSystemApplication.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace SmartFundManagementSystemApplication.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(SmartFundManagementSystemApplicationEntityFrameworkCoreModule),
    typeof(SmartFundManagementSystemApplicationApplicationContractsModule)
)]
public class SmartFundManagementSystemApplicationDbMigratorModule : AbpModule
{
}
