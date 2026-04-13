using System;
using System.Linq;
using System.Threading.Tasks;
using IdentityService.Registration;
using IdentityService.Staffing;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Identity;
using Xunit;

namespace IdentityService.EntityFrameworkCore.Applications;

[Collection(IdentityServiceTestConsts.CollectionDefinitionName)]
public class EfCoreSpecialistRegistrationTests : IdentityServiceEntityFrameworkCoreTestBase
{
    [Fact]
    public async Task Should_Create_Inactive_User_And_Pending_Request()
    {
        var registration = GetRequiredService<SpecialistPublicRegistrationAppService>();
        var userManager = GetRequiredService<IdentityUserManager>();
        var repo = GetRequiredService<IRepository<SpecialistRegistrationRequest, Guid>>();

        var userName = "spec_" + Guid.NewGuid().ToString("N")[..10];

        await WithUnitOfWorkAsync(async () =>
        {
            await registration.RegisterAsync(
                new RegisterSpecialistPublicDto
                {
                    UserName = userName,
                    EmailAddress = $"{userName}@test.local",
                    Password = "1q2w3E*",
                    AppName = "SmartFund",
                    Department = "Operations",
                    Reason = "Integration test application",
                });
        });

        var user = await userManager.FindByNameAsync(userName);
        user.ShouldNotBeNull();
        user.IsActive.ShouldBeFalse();

        var pending = await repo.GetListAsync(r => r.UserId == user.Id && r.Status == SpecialistRegistrationStatus.Pending);
        pending.Count.ShouldBe(1);
    }

    [Fact]
    public async Task Approve_Should_Activate_User_And_Assign_FinanceSpecialist_Role()
    {
        var publicReg = GetRequiredService<SpecialistPublicRegistrationAppService>();
        var admin = GetRequiredService<SpecialistRegistrationAdminAppService>();
        var userManager = GetRequiredService<IdentityUserManager>();
        var repo = GetRequiredService<IRepository<SpecialistRegistrationRequest, Guid>>();

        var userName = "specap_" + Guid.NewGuid().ToString("N")[..8];

        await WithUnitOfWorkAsync(async () =>
        {
            await publicReg.RegisterAsync(
                new RegisterSpecialistPublicDto
                {
                    UserName = userName,
                    EmailAddress = $"{userName}@test.local",
                    Password = "1q2w3E*",
                    AppName = "SmartFund",
                    Department = "Risk",
                    Reason = "Approve test",
                });
        });

        var userBefore = await userManager.FindByNameAsync(userName);
        userBefore.ShouldNotBeNull();

        var requestId = (await repo.GetListAsync(r => r.UserId == userBefore.Id)).Single().Id;

        await WithUnitOfWorkAsync(async () => await admin.ApproveAsync(requestId));

        var userAfter = await userManager.FindByNameAsync(userName);
        userAfter.ShouldNotBeNull();
        userAfter.IsActive.ShouldBeTrue();
        (await userManager.IsInRoleAsync(userAfter, "FinanceSpecialist")).ShouldBeTrue();

        var entity = await repo.GetAsync(requestId);
        entity.Status.ShouldBe(SpecialistRegistrationStatus.Approved);
    }
}
