using Microsoft.Extensions.Localization;
using EkycService.Localization;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Ui.Branding;

namespace EkycService;

[Dependency(ReplaceServices = true)]
public class EkycServiceBrandingProvider : DefaultBrandingProvider
{
    private IStringLocalizer<EkycServiceResource> _localizer;

    public EkycServiceBrandingProvider(IStringLocalizer<EkycServiceResource> localizer)
    {
        _localizer = localizer;
    }

    public override string AppName => _localizer["AppName"];
}
