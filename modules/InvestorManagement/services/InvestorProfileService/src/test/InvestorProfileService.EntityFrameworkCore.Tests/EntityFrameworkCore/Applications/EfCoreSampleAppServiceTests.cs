using InvestorProfileService.Samples;
using Xunit;

namespace InvestorProfileService.EntityFrameworkCore.Applications;

[Collection(InvestorProfileServiceTestConsts.CollectionDefinitionName)]
public class EfCoreSampleAppServiceTests : SampleAppServiceTests<InvestorProfileServiceEntityFrameworkCoreTestModule>
{

}
