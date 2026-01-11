using InvestorProfileService.Localization;
using Volo.Abp.Application.Services;

namespace InvestorProfileService;

/* Inherit your application services from this class.
 */
public abstract class InvestorProfileServiceAppService : ApplicationService
{
    protected InvestorProfileServiceAppService()
    {
        LocalizationResource = typeof(InvestorProfileServiceResource);
    }
}
