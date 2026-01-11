using Volo.Abp.Modularity;

namespace InvestorProfileService;

public abstract class InvestorProfileServiceApplicationTestBase<TStartupModule> : InvestorProfileServiceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
