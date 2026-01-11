using Volo.Abp.Modularity;

namespace EkycService;

/* Inherit from this class for your domain layer tests. */
public abstract class EkycServiceDomainTestBase<TStartupModule> : EkycServiceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
