using Volo.Abp.Modularity;

namespace InvestorProfileService;

/* Inherit from this class for your domain layer tests. */
public abstract class InvestorProfileServiceDomainTestBase<TStartupModule> : InvestorProfileServiceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
