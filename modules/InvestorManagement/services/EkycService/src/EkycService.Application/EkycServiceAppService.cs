using EkycService.Localization;
using Volo.Abp.Application.Services;

namespace EkycService;

/* Inherit your application services from this class.
 */
public abstract class EkycServiceAppService : ApplicationService
{
    protected EkycServiceAppService()
    {
        LocalizationResource = typeof(EkycServiceResource);
    }
}
