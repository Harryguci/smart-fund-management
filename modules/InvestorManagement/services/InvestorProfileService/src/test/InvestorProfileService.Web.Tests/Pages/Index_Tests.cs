using System.Threading.Tasks;
using Shouldly;
using Xunit;

namespace InvestorProfileService.Pages;

[Collection(InvestorProfileServiceTestConsts.CollectionDefinitionName)]
public class Index_Tests : InvestorProfileServiceWebTestBase
{
    [Fact]
    public async Task Welcome_Page()
    {
        var response = await GetResponseAsStringAsync("/");
        response.ShouldNotBeNull();
    }
}
