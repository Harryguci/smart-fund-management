using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Volo.Abp;
using Volo.Abp.AspNetCore.Mvc;
using Volo.Abp.Autofac;
using Volo.Abp.Modularity;
using AccountingService.Application;
using AccountingService.Application.Accounting;
using AccountingService.EntityFrameworkCore;
using AccountingService.HttpApi;

namespace AccountingService;

[DependsOn(
    typeof(AbpAspNetCoreMvcModule),
    typeof(AbpAutofacModule),
    typeof(AccountingServiceApplicationModule),
    typeof(AccountingServiceHttpApiModule),
    typeof(AccountingServiceEntityFrameworkCoreModule)
)]
public class AccountingServiceHttpApiHostModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.AddHttpClient();
        context.Services.AddHostedService<HoldingSyncWorker>();
        context.Services.AddHostedService<NavAutoCalculationWorker>();
    }

    public override void OnApplicationInitialization(ApplicationInitializationContext context)
    {
        var app = context.GetApplicationBuilder();

        app.UseRouting();
        app.UseAuthentication();
        app.UseUnitOfWork();
        app.UseAuthorization();
        app.UseConfiguredEndpoints();
    }
}
