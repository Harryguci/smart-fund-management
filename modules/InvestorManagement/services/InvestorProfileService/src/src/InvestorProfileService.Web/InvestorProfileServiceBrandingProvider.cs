using Volo.Abp.Ui.Branding;
using Volo.Abp.DependencyInjection;
using Microsoft.Extensions.Localization;
using InvestorProfileService.Localization;

namespace InvestorProfileService.Web;

[Dependency(ReplaceServices = true)]
public class InvestorProfileServiceBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<InvestorProfileServiceResource> _localizer;

    public InvestorProfileServiceBrandingProvider(IStringLocalizer<InvestorProfileServiceResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
