using System;
using System.Threading.Tasks;
using IdentityService;
using IdentityService.Registration;
using Shouldly;
using Volo.Abp.Identity;
using Xunit;

namespace IdentityService.EntityFrameworkCore.Applications;

[Collection(IdentityServiceTestConsts.CollectionDefinitionName)]
public class EfCoreInvestorPortalRegistrationTests : IdentityServiceTestBase<IdentityServiceEntityFrameworkCoreWithInvestorStubTestModule>
{
    [Fact]
    public async Task Should_Register_Investor_With_Profile_And_Document_Stub()
    {
        var registration = GetRequiredService<InvestorPortalRegistrationAppService>();
        var userManager = GetRequiredService<IdentityUserManager>();

        var userName = "inv_" + Guid.NewGuid().ToString("N")[..10];
        await using var doc = new TimeoutFriendlyMemoryStream(new byte[] { 1, 2, 3, 4 });

        await WithUnitOfWorkAsync(async () =>
        {
            await registration.RegisterInvestorAsync(
                new RegisterInvestorPublicDto
                {
                    UserName = userName,
                    EmailAddress = $"{userName}@test.local",
                    Password = "1q2w3E*",
                    AppName = "SmartFund",
                    FullName = "Test Investor",
                    DateOfBirth = new DateTime(1990, 6, 15, 0, 0, 0, DateTimeKind.Utc),
                    IdentityNumber = "ID-" + Guid.NewGuid().ToString("N")[..12],
                    Phone = "+10000000000",
                },
                doc,
                "id.pdf",
                "application/pdf");
        });

        var user = await userManager.FindByNameAsync(userName);
        user.ShouldNotBeNull();
        user.IsActive.ShouldBeTrue();
        (await userManager.IsInRoleAsync(user, "Investor")).ShouldBeTrue();
    }
}
