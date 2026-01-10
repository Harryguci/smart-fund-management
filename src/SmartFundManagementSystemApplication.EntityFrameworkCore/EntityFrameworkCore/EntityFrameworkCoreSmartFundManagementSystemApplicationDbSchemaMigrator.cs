using System;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SmartFundManagementSystemApplication.Data;
using Volo.Abp.DependencyInjection;

namespace SmartFundManagementSystemApplication.EntityFrameworkCore;

public class EntityFrameworkCoreSmartFundManagementSystemApplicationDbSchemaMigrator
    : ISmartFundManagementSystemApplicationDbSchemaMigrator, ITransientDependency
{
    private readonly IServiceProvider _serviceProvider;

    public EntityFrameworkCoreSmartFundManagementSystemApplicationDbSchemaMigrator(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
    }

    public async Task MigrateAsync()
    {
        /* We intentionally resolving the SmartFundManagementSystemApplicationDbContext
         * from IServiceProvider (instead of directly injecting it)
         * to properly get the connection string of the current tenant in the
         * current scope.
         */

        await _serviceProvider
            .GetRequiredService<SmartFundManagementSystemApplicationDbContext>()
            .Database
            .MigrateAsync();
    }
}
