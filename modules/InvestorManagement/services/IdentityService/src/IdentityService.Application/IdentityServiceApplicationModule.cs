using System.Net.Http;
using IdentityService.Registration;
using IdentityService.FaceLogin;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Volo.Abp.Account;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.Modularity;
using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.TenantManagement;

namespace IdentityService;

[DependsOn(
    typeof(IdentityServiceDomainModule),
    typeof(IdentityServiceApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule)
    )]
public class IdentityServiceApplicationModule : AbpModule
{
    public const string EkycHttpClientName = "EkycService";

    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();
        context.Services.Configure<FaceLoginSettings>(configuration.GetSection(FaceLoginSettings.SectionName));
        context.Services.AddTransient<IFaceLoginAssertionValidator, FaceLoginAssertionValidator>();

        context.Services.AddHttpClient(InvestorPortalRegistrationAppService.InvestorProfileHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
            {
                var env = serviceProvider.GetRequiredService<IHostEnvironment>();
                if (!env.IsDevelopment())
                {
                    return new HttpClientHandler();
                }

                return new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                };
            });

        context.Services.AddHttpClient(EkycHttpClientName)
            .ConfigurePrimaryHttpMessageHandler(serviceProvider =>
            {
                var env = serviceProvider.GetRequiredService<IHostEnvironment>();
                if (!env.IsDevelopment())
                {
                    return new HttpClientHandler();
                }

                return new HttpClientHandler
                {
                    ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
                };
            });
    }
}
