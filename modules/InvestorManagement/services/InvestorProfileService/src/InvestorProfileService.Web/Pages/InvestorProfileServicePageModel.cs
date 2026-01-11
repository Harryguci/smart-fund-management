using InvestorProfileService.Localization;
using Volo.Abp.AspNetCore.Mvc.UI.RazorPages;

namespace InvestorProfileService.Web.Pages;

public abstract class InvestorProfileServicePageModel : AbpPageModel
{
    protected InvestorProfileServicePageModel()
    {
        LocalizationResourceType = typeof(InvestorProfileServiceResource);
    }
}
