using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using IdentityService.Permissions;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Authorization.Permissions;

namespace IdentityService.Data;

public class FinanceRolesDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionDataSeeder _permissionDataSeeder;

    public FinanceRolesDataSeedContributor(
        IdentityRoleManager roleManager,
        IdentityUserManager userManager,
        IPermissionDataSeeder permissionDataSeeder)
    {
        _roleManager = roleManager;
        _userManager = userManager;
        _permissionDataSeeder = permissionDataSeeder;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        // Ensure finance roles exist
        var financeSpecialistRole = await EnsureRoleAsync("FinanceSpecialist");
        var backofficeRole = await EnsureRoleAsync("Backoffice");
        await EnsureRoleAsync("Investor");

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

        // Seed permissions for roles
        await SeedPermissionsAsync(financeSpecialistRole.Name);
        await SeedPermissionsAsync(backofficeRole.Name);
    }

    private async Task SeedPermissionsAsync(string roleName)
    {
        // For simplicity, granting all SmartFund permissions to these roles
        var allPermissions = new[]
        {
            IdentityServicePermissions.Investors.Default,
            IdentityServicePermissions.Investors.View,
            IdentityServicePermissions.Investors.Ekyc,
            IdentityServicePermissions.Investors.Accounts,

            IdentityServicePermissions.Portfolio.Default,
            IdentityServicePermissions.Portfolio.Funds,
            IdentityServicePermissions.Portfolio.Orders,
            IdentityServicePermissions.Portfolio.Market,

            IdentityServicePermissions.Accounting.Default,
            IdentityServicePermissions.Accounting.Nav,
            IdentityServicePermissions.Accounting.Flows,

            IdentityServicePermissions.AI.Default,
            IdentityServicePermissions.AI.Rag,
            IdentityServicePermissions.AI.Sentiment,
            IdentityServicePermissions.AI.Forecast,

            IdentityServicePermissions.Compliance.Default,
            IdentityServicePermissions.Compliance.Risk,
            IdentityServicePermissions.Compliance.Audit,
            IdentityServicePermissions.Compliance.Alerts
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            allPermissions
        );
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

