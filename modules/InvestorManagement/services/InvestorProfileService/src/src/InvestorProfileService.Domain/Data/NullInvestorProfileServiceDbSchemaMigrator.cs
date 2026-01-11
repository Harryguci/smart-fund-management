using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace InvestorProfileService.Data;

/* This is used if database provider does't define
 * IInvestorProfileServiceDbSchemaMigrator implementation.
 */
public class NullInvestorProfileServiceDbSchemaMigrator : IInvestorProfileServiceDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
