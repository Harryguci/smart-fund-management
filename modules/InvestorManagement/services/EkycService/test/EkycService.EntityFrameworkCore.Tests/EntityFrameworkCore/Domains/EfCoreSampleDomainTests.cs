using EkycService.Samples;
using Xunit;

namespace EkycService.EntityFrameworkCore.Domains;

[Collection(EkycServiceTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<EkycServiceEntityFrameworkCoreTestModule>
{

}
