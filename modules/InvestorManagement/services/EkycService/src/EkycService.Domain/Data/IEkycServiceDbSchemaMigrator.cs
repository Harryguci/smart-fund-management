using System.Threading.Tasks;

namespace EkycService.Data;

public interface IEkycServiceDbSchemaMigrator
{
    Task MigrateAsync();
}
