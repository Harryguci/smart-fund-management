using IdentityService.Registration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Volo.Abp.Modularity;

namespace IdentityService;

/// <summary>
/// Test-only named HttpClient for <see cref="InvestorPortalRegistrationAppService"/> (stub InvestorProfile internal API).
/// </summary>
[DependsOn(typeof(IdentityServiceApplicationModule))]
public class IdentityServiceInvestorRegistrationStubHttpModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        // ApplicationModule already registers this named client; replace its primary handler for tests.
        context.Services.PostConfigure<HttpClientFactoryOptions>(
            InvestorPortalRegistrationAppService.InvestorProfileHttpClientName,
            options =>
            {
                options.HttpMessageHandlerBuilderActions.Clear();
                options.HttpMessageHandlerBuilderActions.Add(b =>
                {
                    b.PrimaryHandler = new InvestorProfileSuccessStubHandler();
                });
            });
    }
}
