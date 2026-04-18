using System;
using System.Threading;
using System.Threading.Tasks;
using InvestorProfileService.Dashboard;
using Microsoft.EntityFrameworkCore;
using Volo.Abp.Domain.Repositories.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;

namespace InvestorProfileService.EntityFrameworkCore.Repositories
{
    public class DashboardPreferencesRepository : EfCoreRepository<InvestorProfileServiceDbContext, DashboardPreferences, Guid>, IDashboardPreferencesRepository
    {
        public DashboardPreferencesRepository(IDbContextProvider<InvestorProfileServiceDbContext> dbContextProvider)
            : base(dbContextProvider)
        {
        }

        public async Task<DashboardPreferences?> FindByInvestorIdAsync(Guid investorId, CancellationToken cancellationToken = default)
        {
            var dbSet = await GetDbSetAsync();
            return await dbSet
                .FirstOrDefaultAsync(x => x.InvestorId == investorId, cancellationToken);
        }

        public async Task<DashboardPreferences> GetOrCreateForInvestorAsync(Guid investorId, CancellationToken cancellationToken = default)
        {
            var existing = await FindByInvestorIdAsync(investorId, cancellationToken);
            if (existing != null)
                return existing;

            var newPreferences = new DashboardPreferences(
                GuidGenerator.Create(),
                investorId
            );

            var dbSet = await GetDbSetAsync();
            var dbContext = await GetDbContextAsync();
            await dbSet.AddAsync(newPreferences, cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);

            return newPreferences;
        }
    }
}
