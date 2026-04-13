using IdentityService.EntityFrameworkCore;
using IdentityService.Registration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Volo.Abp.Modularity;

namespace IdentityService;

/// <summary>
/// Overrides the InvestorProfile HttpClient with a handler that fails profile creation (for rollback tests).
/// </summary>
[DependsOn(typeof(IdentityServiceEntityFrameworkCoreTestModule))]
public class IdentityServiceInvestorRegistrationFailureHttpModule : AbpModule
{
    public override void ConfigureServices(ServiceConfigurationContext context)
    {
        context.Services.PostConfigure<HttpClientFactoryOptions>(
            InvestorPortalRegistrationAppService.InvestorProfileHttpClientName,
            options =>
            {
                options.HttpMessageHandlerBuilderActions.Clear();
                options.HttpMessageHandlerBuilderActions.Add(b =>
                {
                    b.PrimaryHandler = new InvestorProfileFailingProfileStubHandler();
                });
            });
    }
}
