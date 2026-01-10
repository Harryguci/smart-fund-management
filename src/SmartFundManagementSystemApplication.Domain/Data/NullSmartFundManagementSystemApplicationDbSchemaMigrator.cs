using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace SmartFundManagementSystemApplication.Data;

/* This is used if database provider does't define
 * ISmartFundManagementSystemApplicationDbSchemaMigrator implementation.
 */
public class NullSmartFundManagementSystemApplicationDbSchemaMigrator : ISmartFundManagementSystemApplicationDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
