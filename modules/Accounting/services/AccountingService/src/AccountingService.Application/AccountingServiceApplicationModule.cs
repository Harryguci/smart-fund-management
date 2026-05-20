using AccountingService.Application.Contracts;
using AccountingService.Application.Contracts.Accounting;
using AccountingService.Application.Accounting;
using AccountingService.Application.Integration;
using AccountingService.Domain;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.Modularity;

namespace AccountingService.Application;

[DependsOn(
    typeof(AccountingServiceDomainModule),
    typeof(AccountingServiceApplicationContractsModule)
)]
public class AccountingServiceApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.AddTransient<IMarketPriceProvider, MarketDataServicePriceProvider>();
        context.Services.Configure<LiabilityAccrualOptions>(
            configuration.GetSection(LiabilityAccrualOptions.SectionName));
        context.Services.Configure<FeeAccrualOptions>(
            configuration.GetSection(FeeAccrualOptions.SectionName));
        context.Services.AddTransient<IFeeAccrualService, FeeAccrualService>();
        NotificationPublisherRegistration.AddNavCalculationNotificationPublisher(context.Services, configuration);
    }
}
