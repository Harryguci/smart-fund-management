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
        var accountRole = await EnsureRoleAsync("Account");
        var adminRole = await EnsureRoleAsync("Admin");
        var legacyAdminRole = await EnsureRoleAsync("admin");
        var investorRole = await EnsureRoleAsync("Investor");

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
            await EnsureUserInRole(adminUser, accountRole);
            await EnsureUserInRole(adminUser, adminRole);
            await EnsureUserInRole(adminUser, legacyAdminRole);
        }

        // Seed permissions for roles (split duties)
        await SeedInvestorPermissionsAsync(investorRole.Name);
        await SeedFinanceSpecialistPermissionsAsync(financeSpecialistRole.Name);
        await SeedBackofficePermissionsAsync(backofficeRole.Name);
        await SeedAccountPermissionsAsync(accountRole.Name);
        await SeedAdminPermissionsAsync(adminRole.Name);
        await SeedAdminPermissionsAsync(legacyAdminRole.Name);
    }

    private async Task SeedAccountPermissionsAsync(string roleName)
    {
        var permissions = new[]
        {
            IdentityServicePermissions.Investors.View,

            IdentityServicePermissions.Accounting.Default,
            IdentityServicePermissions.Accounting.Nav,
            IdentityServicePermissions.Accounting.Liabilities,
            IdentityServicePermissions.Accounting.Reports,
            IdentityServicePermissions.Accounting.Flows,

            IdentityServicePermissions.Notifications.Default,
            IdentityServicePermissions.Notifications.View,
            IdentityServicePermissions.News.View
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            permissions
        );
    }

    private async Task SeedInvestorPermissionsAsync(string roleName)
    {
        var permissions = new[]
        {
            IdentityServicePermissions.Investors.Default,
            IdentityServicePermissions.Portfolio.Default,
            IdentityServicePermissions.Portfolio.PositionsView,
            IdentityServicePermissions.Portfolio.Market,
            IdentityServicePermissions.Notifications.Default,
            IdentityServicePermissions.Notifications.View,
            IdentityServicePermissions.News.View
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            permissions
        );
    }

    private async Task SeedFinanceSpecialistPermissionsAsync(string roleName)
    {
        var permissions = new[]
        {
            IdentityServicePermissions.Investors.View,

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
            IdentityServicePermissions.Portfolio.Executions,
            IdentityServicePermissions.Portfolio.ExecutionsRecord,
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
            IdentityServicePermissions.Compliance.Alerts,

            IdentityServicePermissions.Notifications.Default,
            IdentityServicePermissions.Notifications.View,
            IdentityServicePermissions.Notifications.Admin,
            IdentityServicePermissions.News.View
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            permissions
        );
    }

    private async Task SeedBackofficePermissionsAsync(string roleName)
    {
        var permissions = new[]
        {
            IdentityServicePermissions.Investors.View,

            IdentityServicePermissions.Portfolio.Default,
            IdentityServicePermissions.Portfolio.Funds,
            IdentityServicePermissions.Portfolio.FundsView,
            IdentityServicePermissions.Portfolio.FundsCreate,
            IdentityServicePermissions.Portfolio.FundsUpdate,
            IdentityServicePermissions.Portfolio.FundsDelete,
            IdentityServicePermissions.Portfolio.Orders,
            IdentityServicePermissions.Portfolio.OrdersView,
            IdentityServicePermissions.Portfolio.OrdersApprove,
            IdentityServicePermissions.Portfolio.OrdersReject,
            IdentityServicePermissions.Portfolio.OrdersCancel,
            IdentityServicePermissions.Portfolio.Executions,
            IdentityServicePermissions.Portfolio.ExecutionsOverride,
            IdentityServicePermissions.Portfolio.Positions,
            IdentityServicePermissions.Portfolio.PositionsView,
            IdentityServicePermissions.Portfolio.Market,

            IdentityServicePermissions.Accounting.Default,
            IdentityServicePermissions.Accounting.Nav,
            IdentityServicePermissions.Accounting.Liabilities,
            IdentityServicePermissions.Accounting.Reports,
            IdentityServicePermissions.Accounting.Flows,

            IdentityServicePermissions.Compliance.Default,
            IdentityServicePermissions.Compliance.Risk,
            IdentityServicePermissions.Compliance.Audit,
            IdentityServicePermissions.Compliance.Alerts,

            IdentityServicePermissions.Notifications.Default,
            IdentityServicePermissions.Notifications.View,
            IdentityServicePermissions.Notifications.Admin,
            IdentityServicePermissions.News.View,

            IdentityServicePermissions.Staffing.Default,
            IdentityServicePermissions.Staffing.ApproveSpecialistRegistration
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            permissions
        );
    }

    private async Task SeedAdminPermissionsAsync(string roleName)
    {
        var permissions = new[]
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
            IdentityServicePermissions.Notifications.Admin,
            IdentityServicePermissions.News.View,
            IdentityServicePermissions.News.Management,

            IdentityServicePermissions.Staffing.Default,
            IdentityServicePermissions.Staffing.ApproveSpecialistRegistration
        };

        await _permissionDataSeeder.SeedAsync(
            RolePermissionValueProvider.ProviderName,
            roleName,
            permissions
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

