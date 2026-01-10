using System.Threading.Tasks;

namespace SmartFundManagementSystemApplication.Data;

public interface ISmartFundManagementSystemApplicationDbSchemaMigrator
{
    Task MigrateAsync();
}
