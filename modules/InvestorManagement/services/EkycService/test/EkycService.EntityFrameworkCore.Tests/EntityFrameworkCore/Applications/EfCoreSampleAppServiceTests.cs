using EkycService.Samples;
using Xunit;

namespace EkycService.EntityFrameworkCore.Applications;

[Collection(EkycServiceTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<EkycServiceEntityFrameworkCoreTestModule>
{

}
