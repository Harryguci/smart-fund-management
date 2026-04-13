using System;
using System.Threading.Tasks;
using IdentityService;
using IdentityService.Registration;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Identity;
using Xunit;

namespace IdentityService.EntityFrameworkCore.Applications;

[Collection(IdentityServiceTestConsts.CollectionDefinitionName)]
public class EfCoreInvestorRegistrationRollbackTests : IdentityServiceTestBase<IdentityServiceInvestorRegistrationFailureHttpModule>
{
    [Fact]
    public async Task Should_Delete_User_When_Profile_Creation_Fails()
    {
        var registration = GetRequiredService<InvestorPortalRegistrationAppService>();
        var userManager = GetRequiredService<IdentityUserManager>();

        var userName = "invrb_" + Guid.NewGuid().ToString("N")[..8];
        await using var doc = new TimeoutFriendlyMemoryStream(new byte[] { 9 });

        await Should.ThrowAsync<BusinessException>(async () =>
        {
            await WithUnitOfWorkAsync(async () =>
            {
                await registration.RegisterInvestorAsync(
                    new RegisterInvestorPublicDto
                    {
                        UserName = userName,
                        EmailAddress = $"{userName}@test.local",
                        Password = "1q2w3E*",
                        AppName = "SmartFund",
                        FullName = "Rollback Investor",
                        DateOfBirth = new DateTime(1991, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                        IdentityNumber = "RB-" + Guid.NewGuid().ToString("N")[..12],
                        Phone = "+19999999999",
                    },
                    doc,
                    "id.pdf",
                    "application/pdf");
            });
        });

        var user = await userManager.FindByNameAsync(userName);
        user.ShouldBeNull();
    }
}
