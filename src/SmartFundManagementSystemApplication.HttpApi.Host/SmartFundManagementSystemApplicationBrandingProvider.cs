using Microsoft.Extensions.Localization;
using SmartFundManagementSystemApplication.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace SmartFundManagementSystemApplication;

[Dependency(ReplaceServices = true)]
public class SmartFundManagementSystemApplicationBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<SmartFundManagementSystemApplicationResource> _localizer;

    public SmartFundManagementSystemApplicationBrandingProvider(IStringLocalizer<SmartFundManagementSystemApplicationResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
