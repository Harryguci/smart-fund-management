using InvestorProfileService.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace InvestorProfileService.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class InvestorProfileServiceController : AbpControllerBase
{
    protected InvestorProfileServiceController()
    {
        LocalizationResource = typeof(InvestorProfileServiceResource);
    }
}
