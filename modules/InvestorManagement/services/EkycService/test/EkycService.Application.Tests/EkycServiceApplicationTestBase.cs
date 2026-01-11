using Volo.Abp.Modularity;

namespace EkycService;

public abstract class EkycServiceApplicationTestBase<TStartupModule> : EkycServiceTestBase<TStartupModule>
    where TStartupModule : IAbpModule
{

}
