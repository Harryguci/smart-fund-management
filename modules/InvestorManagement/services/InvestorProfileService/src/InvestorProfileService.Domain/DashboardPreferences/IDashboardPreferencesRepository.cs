using System;
using System.Threading;
using System.Threading.Tasks;
using Volo.Abp.Domain.Repositories;

namespace InvestorProfileService.Dashboard;

public interface IDashboardPreferencesRepository : IRepository<DashboardPreferences, Guid>
{
    Task<DashboardPreferences?> FindByInvestorIdAsync(Guid investorId, CancellationToken cancellationToken = default);

    Task<DashboardPreferences> GetOrCreateForInvestorAsync(Guid investorId, CancellationToken cancellationToken = default);
}
