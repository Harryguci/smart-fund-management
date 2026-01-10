using Volo.Abp.Modularity;

namespace SmartFundManagementSystemApplication;

/* Inherit from this class for your domain layer tests. */
public abstract class SmartFundManagementSystemApplicationDomainTestBase<TStartupModule> : SmartFundManagementSystemApplicationTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
