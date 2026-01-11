using InvestorProfileService.Samples;
using Xunit;

namespace InvestorProfileService.EntityFrameworkCore.Domains;

[Collection(InvestorProfileServiceTestConsts.CollectionDefinitionName)]
public class EfCoreSampleDomainTests : SampleDomainTests<InvestorProfileServiceEntityFrameworkCoreTestModule>
{

}
