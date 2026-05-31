using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net.Http;
using Volo.Abp.TenantManagement;
using EkycService.Registration;

namespace EkycService;

[DependsOn(
    typeof(EkycServiceDomainModule),
    typeof(EkycServiceApplicationContractsModule),
    typeof(AbpPermissionManagementApplicationModule),
    typeof(AbpFeatureManagementApplicationModule),
    typeof(AbpIdentityApplicationModule),
    typeof(AbpAccountApplicationModule),
    typeof(AbpTenantManagementApplicationModule),
    typeof(AbpSettingManagementApplicationModule)
    )]
public class EkycServiceApplicationModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        var configuration = context.Services.GetConfiguration();

        context.Services.Configure<LuxandSettings>(configuration.GetSection("Luxand"));
        context.Services.Configure<DocumentAgentSettings>(configuration.GetSection("DocumentAgent"));
        context.Services.AddSingleton<LuxandSdkInitializer>();
        context.Services.AddTransient<IDocumentOcrProvider, DocumentAgentOcrProvider>();
        context.Services.AddTransient<IFaceTemplateProvider, LuxandFaceTemplateProvider>();
        context.Services.AddTransient<IFaceVerificationProvider, LuxandFaceTemplateProvider>();
        context.Services.AddHttpClient("DocumentAgent")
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
