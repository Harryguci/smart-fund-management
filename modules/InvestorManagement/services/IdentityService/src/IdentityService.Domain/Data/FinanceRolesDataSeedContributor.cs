using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;

namespace IdentityService.Data;

public class FinanceRolesDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;

    public FinanceRolesDataSeedContributor(
        IdentityRoleManager roleManager,
        IdentityUserManager userManager)
    {
        _roleManager = roleManager;
        _userManager = userManager;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        // Ensure finance roles exist
        var financeSpecialistRole = await EnsureRoleAsync("FinanceSpecialist");
        var backofficeRole = await EnsureRoleAsync("Backoffice");

        // Attach roles to default admin user if present
        var adminUser = await _userManager.FindByNameAsync("admin")
                        ?? await _userManager.FindByEmailAsync("admin@abp.io");

        if (adminUser != null)
        {
            async Task EnsureUserInRole(IdentityUser user, IdentityRole role)
            {
                var roles = await _userManager.GetRolesAsync(user);
                if (!roles.Contains(role.Name))
                {
                    await _userManager.AddToRoleAsync(user, role.Name);
                }
            }

            await EnsureUserInRole(adminUser, financeSpecialistRole);
            await EnsureUserInRole(adminUser, backofficeRole);
        }
    }

    private async Task<IdentityRole> EnsureRoleAsync(string roleName)
    {
        var existing = await _roleManager.FindByNameAsync(roleName);
        if (existing != null)
        {
            return existing;
        }

        var role = new IdentityRole(Guid.NewGuid(), roleName)
        {
            IsPublic = true,
            IsStatic = false
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            throw new Exception($"Failed to create role {roleName}: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        return role;
    }
}

