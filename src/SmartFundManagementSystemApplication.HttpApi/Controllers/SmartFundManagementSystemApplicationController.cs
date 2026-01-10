using SmartFundManagementSystemApplication.Localization;
using Volo.Abp.AspNetCore.Mvc;

namespace SmartFundManagementSystemApplication.Controllers;

/* Inherit your controllers from this class.
 */
public abstract class SmartFundManagementSystemApplicationController : AbpControllerBase
{
    protected SmartFundManagementSystemApplicationController()
    {
        LocalizationResource = typeof(SmartFundManagementSystemApplicationResource);
    }
}
