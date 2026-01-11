using EkycService.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace EkycService.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class EkycServiceController : AbpControllerBase
{
    protected EkycServiceController()
    {
        LocalizationResource = typeof(EkycServiceResource);
    }
}
