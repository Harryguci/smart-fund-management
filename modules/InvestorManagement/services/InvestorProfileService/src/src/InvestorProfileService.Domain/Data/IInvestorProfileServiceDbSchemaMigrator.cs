using System.Threading.Tasks;

namespace InvestorProfileService.Data;

public interface IInvestorProfileServiceDbSchemaMigrator
{
    Task MigrateAsync();
}
