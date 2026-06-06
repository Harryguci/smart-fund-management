using Volo.Abp.PermissionManagement;
using Volo.Abp.SettingManagement;
using Volo.Abp.Account;
using Volo.Abp.Identity;
using Volo.Abp.Mapperly;
using Volo.Abp.FeatureManagement;
using Volo.Abp.Modularity;
using Microsoft.Extensions.DependencyInjection;
using Volo.Abp.TenantManagement;
using EkycService.Registration;
using EkycService.FaceLogin;
using Microsoft.Extensions.Hosting;
using System.Net.Http;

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
        context.Services.Configure<GeminiOcrSettings>(configuration.GetSection("GeminiOcr"));
        context.Services.Configure<FaceLoginSettings>(configuration.GetSection(FaceLoginSettings.SectionName));
        context.Services.AddSingleton<LuxandSdkInitializer>();
        context.Services.AddTransient<IDocumentOcrProvider, GeminiDocumentOcrProvider>();
        context.Services.AddTransient<IFaceTemplateProvider, LuxandFaceTemplateProvider>();
        context.Services.AddTransient<IFaceVerificationProvider, LuxandFaceTemplateProvider>();
        context.Services.AddTransient<IFaceLoginAssertionService, FaceLoginAssertionService>();
        context.Services.AddHttpClient("Gemini");
        context.Services.AddHttpClient(IdentityUserLookupClient.HttpClientName)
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
