using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using InvestorProfileService.Data;
using Volo.Abp.DependencyInjection;

namespace InvestorProfileService.EntityFrameworkCore;

public class EntityFrameworkCoreInvestorProfileServiceDbSchemaMigrator
    : IInvestorProfileServiceDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreInvestorProfileServiceDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the InvestorProfileServiceDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<InvestorProfileServiceDbContext>()
            .Database
            .MigrateAsync();
    }
}
