using EkycService.EntityFrameworkCore;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;

namespace EkycService.DbMigrator;

[DependsOn(
    typeof(AbpAutofacModule),
    typeof(EkycServiceEntityFrameworkCoreModule),
    typeof(EkycServiceApplicationContractsModule)
)]
public class EkycServiceDbMigratorModule : AbpModule
{
}
