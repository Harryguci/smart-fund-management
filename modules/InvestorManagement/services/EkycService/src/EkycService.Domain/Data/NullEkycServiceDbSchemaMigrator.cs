using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;

namespace EkycService.Data;

/* This is used if database provider does't define
 * IEkycServiceDbSchemaMigrator implementation.
 */
public class NullEkycServiceDbSchemaMigrator : IEkycServiceDbSchemaMigrator, ITransientDependency
{
    public Task MigrateAsync()
    {
        return Task.CompletedTask;
    }
}
