using System;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Identity;
using IdentityService.Permissions;
using Volo.Abp.PermissionManagement;
using Volo.Abp.Authorization.Permissions;

namespace IdentityService.Data;

public class RootAdminDataSeedContributor : IDataSeedContributor, ITransientDependency
{
    private const string CanonicalAdminRoleName = "Admin";
    private const string LegacyAdminRoleName = "admin";

    private readonly IdentityRoleManager _roleManager;
    private readonly IdentityUserManager _userManager;
    private readonly IPermissionDataSeeder _permissionDataSeeder;

    public RootAdminDataSeedContributor(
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
        var adminUser = await _userManager.FindByNameAsync("admin")
                        ?? await _userManager.FindByEmailAsync("admin@abp.io");

        if (adminUser == null)
        {
            return;
        }

        var adminRole = await EnsureAdminRoleAsync();

        var roles = await _userManager.GetRolesAsync(adminUser);
        if (!roles.Contains(adminRole.Name))
        {
            await _userManager.AddToRoleAsync(adminUser, adminRole.Name);
        }

        var allSmartFundPermissions = new[]
        {
            IdentityServicePermissions.Investors.Default,
            IdentityServicePermissions.Investors.View,
            IdentityServicePermissions.Investors.Ekyc,
            IdentityServicePermissions.Investors.Accounts,

            IdentityServicePermissions.Portfolio.Default,
            IdentityServicePermissions.Portfolio.Funds,
            IdentityServicePermissions.Portfolio.FundsView,
            IdentityServicePermissions.Portfolio.FundsCreate,
            IdentityServicePermissions.Portfolio.FundsUpdate,
            IdentityServicePermissions.Portfolio.FundsDelete,
            IdentityServicePermissions.Portfolio.Orders,
            IdentityServicePermissions.Portfolio.OrdersView,
            IdentityServicePermissions.Portfolio.OrdersCreate,
            IdentityServicePermissions.Portfolio.OrdersSubmit,
            IdentityServicePermissions.Portfolio.OrdersApprove,
            IdentityServicePermissions.Portfolio.OrdersReject,
            IdentityServicePermissions.Portfolio.OrdersCancel,
            IdentityServicePermissions.Portfolio.Executions,
            IdentityServicePermissions.Portfolio.ExecutionsRecord,
            IdentityServicePermissions.Portfolio.ExecutionsOverride,
            IdentityServicePermissions.Portfolio.Positions,
            IdentityServicePermissions.Portfolio.PositionsView,
            IdentityServicePermissions.Portfolio.Market,
            IdentityServicePermissions.Portfolio.MarketPriceOverride,

            IdentityServicePermissions.Accounting.Default,
            IdentityServicePermissions.Accounting.Nav,
            IdentityServicePermissions.Accounting.Liabilities,
            IdentityServicePermissions.Accounting.Reports,
            IdentityServicePermissions.Accounting.Flows,

            IdentityServicePermissions.AI.Default,
            IdentityServicePermissions.AI.Rag,
            IdentityServicePermissions.AI.Sentiment,
            IdentityServicePermissions.AI.Forecast,

            IdentityServicePermissions.Compliance.Default,
            IdentityServicePermissions.Compliance.Risk,
            IdentityServicePermissions.Compliance.Audit,
            IdentityServicePermissions.Compliance.Alerts,

            IdentityServicePermissions.Notifications.Default,
            IdentityServicePermissions.Notifications.View,
            IdentityServicePermissions.Notifications.Admin
        };

        var identityManagementPermissions = new[]
        {
            "AbpIdentity.Roles",
            "AbpIdentity.Roles.Create",
            "AbpIdentity.Roles.Update",
            "AbpIdentity.Roles.Delete",
            "AbpIdentity.Roles.ManagePermissions",

            "AbpIdentity.Users",
            "AbpIdentity.Users.Create",
            "AbpIdentity.Users.Update",
            "AbpIdentity.Users.Delete",
            "AbpIdentity.Users.ManageClaims",
            "AbpIdentity.Users.ManageRoles",
            "AbpIdentity.Users.ManagePermissions"
        };

        var permissionManagementPermissions = new[]
        {
            "AbpPermissionManagement.Permissions",
            "AbpPermissionManagement.Permissions.Manage"
        };

        var allPermissions = new string[allSmartFundPermissions.Length + identityManagementPermissions.Length + permissionManagementPermissions.Length];
        allSmartFundPermissions.CopyTo(allPermissions, 0);
        identityManagementPermissions.CopyTo(allPermissions, allSmartFundPermissions.Length);
        permissionManagementPermissions.CopyTo(allPermissions, allSmartFundPermissions.Length + identityManagementPermissions.Length);

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            adminRole.Name,
            allPermissions
        );
    }

    private async Task<IdentityRole> EnsureAdminRoleAsync()
    {
        // Prefer canonical casing expected by ApiGateway policies.
        var canonical = await _roleManager.FindByNameAsync(CanonicalAdminRoleName);
        if (canonical != null)
        {
            return canonical;
        }

        // If legacy lowercase role exists, keep it for compatibility but also create the canonical one.
        var legacy = await _roleManager.FindByNameAsync(LegacyAdminRoleName);
        if (legacy != null)
        {
            var newRole = new IdentityRole(Guid.NewGuid(), CanonicalAdminRoleName)
            {
                IsPublic = legacy.IsPublic,
                IsStatic = legacy.IsStatic
            };

            var migrateResult = await _roleManager.CreateAsync(newRole);
            if (!migrateResult.Succeeded)
            {
                throw new Exception($"Failed to create {CanonicalAdminRoleName} role: {string.Join(", ", migrateResult.Errors.Select(e => e.Description))}");
            }

            return newRole;
        }

        var role = new IdentityRole(Guid.NewGuid(), CanonicalAdminRoleName)
        {
            IsPublic = false,
            IsStatic = true
        };

        var result = await _roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            throw new Exception($"Failed to create {CanonicalAdminRoleName} role: {string.Join(", ", result.Errors.Select(e => e.Description))}");
        }

        return role;
    }
}

