using SmartFundManagementSystemApplication.Localization;
using Volo.Abp.Application.Services;

namespace SmartFundManagementSystemApplication;

/* Inherit your application services from this class.
 */
public abstract class SmartFundManagementSystemApplicationAppService : ApplicationService
{
    protected SmartFundManagementSystemApplicationAppService()
    {
        LocalizationResource = typeof(SmartFundManagementSystemApplicationResource);
    }
}
