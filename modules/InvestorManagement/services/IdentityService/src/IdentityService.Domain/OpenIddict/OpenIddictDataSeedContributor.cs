using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using OpenIddict.Abstractions;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.OpenIddict;
using Volo.Abp.OpenIddict.Applications;
using Volo.Abp.OpenIddict.Scopes;
using Volo.Abp.Uow;

namespace IdentityService.OpenIddict;

/* Creates initial data that is needed to property run the application
 * and make client-to-server communication possible.
 */
public class OpenIddictDataSeedContributor : OpenIddictDataSeedContributorBase, IDataSeedContributor, ITransientDependency
{
    public OpenIddictDataSeedContributor(
        IConfiguration configuration,
        IOpenIddictApplicationRepository openIddictApplicationRepository,
        IAbpApplicationManager applicationManager,
        IOpenIddictScopeRepository openIddictScopeRepository,
        IOpenIddictScopeManager scopeManager)
        : base(configuration, openIddictApplicationRepository, applicationManager, openIddictScopeRepository, scopeManager)
    {
    }

    [UnitOfWork]
    public virtual async Task SeedAsync(DataSeedContext context)
    {
        await CreateScopesAsync();
        await CreateApplicationsAsync();
    }

    private async Task CreateScopesAsync()
    {
        await CreateScopesAsync(new OpenIddictScopeDescriptor
        {
            Name = "IdentityService",
            DisplayName = "IdentityService API",
            Resources = { "IdentityService" }
        });

        await CreateScopesAsync(new OpenIddictScopeDescriptor
        {
            Name = "SmartFundManagementSystemApplication",
            DisplayName = "SmartFund Management System API",
            Resources = { "SmartFundManagementSystemApplication" }
        });
    }

    private async Task CreateApplicationsAsync()
    {
        var commonScopes = new List<string> {
            OpenIddictConstants.Permissions.Scopes.Address,
            OpenIddictConstants.Permissions.Scopes.Email,
            OpenIddictConstants.Permissions.Scopes.Phone,
            OpenIddictConstants.Permissions.Scopes.Profile,
            OpenIddictConstants.Permissions.Scopes.Roles,
            "IdentityService"
        };

        var configurationSection = Configuration.GetSection("OpenIddict:Applications");


        //Console Test / Angular Client
        var consoleAndAngularClientId = configurationSection["IdentityService_App:ClientId"];
        if (!consoleAndAngularClientId.IsNullOrWhiteSpace())
        {
            var consoleAndAngularClientRootUrl = configurationSection["IdentityService_App:RootUrl"]?.TrimEnd('/');
            await CreateOrUpdateApplicationAsync(
                applicationType: OpenIddictConstants.ApplicationTypes.Web,
                name: consoleAndAngularClientId!,
                type: OpenIddictConstants.ClientTypes.Public,
                consentType: OpenIddictConstants.ConsentTypes.Implicit,
                displayName: "Console Test / Angular Application",
                secret: null,
                grantTypes: new List<string> {
                    OpenIddictConstants.GrantTypes.AuthorizationCode,
                    OpenIddictConstants.GrantTypes.Password,
                    OpenIddictConstants.GrantTypes.ClientCredentials,
                    OpenIddictConstants.GrantTypes.RefreshToken,
                    "LinkLogin",
                    "Impersonation"
                },
                scopes: commonScopes,
                redirectUris: new List<string> { consoleAndAngularClientRootUrl },
                postLogoutRedirectUris: new List<string> { consoleAndAngularClientRootUrl },
                clientUri: consoleAndAngularClientRootUrl,
                logoUri: "/images/clients/angular.svg"
            );
        }







        // Swagger Client
        var swaggerClientId = configurationSection["IdentityService_Swagger:ClientId"];
        if (!swaggerClientId.IsNullOrWhiteSpace())
        {
            var swaggerRootUrl = configurationSection["IdentityService_Swagger:RootUrl"]?.TrimEnd('/');

            await CreateOrUpdateApplicationAsync(
                applicationType: OpenIddictConstants.ApplicationTypes.Web,
                name: swaggerClientId!,
                type: OpenIddictConstants.ClientTypes.Public,
                consentType: OpenIddictConstants.ConsentTypes.Implicit,
                displayName: "Swagger Application",
                secret: null,
                grantTypes: new List<string> { OpenIddictConstants.GrantTypes.AuthorizationCode, },
                scopes: commonScopes,
                redirectUris: new List<string> { $"{swaggerRootUrl}/swagger/oauth2-redirect.html" },
                clientUri: swaggerRootUrl.EnsureEndsWith('/') + "swagger",
                logoUri: "/images/clients/swagger.svg"
            );
        }

        // Investor Portal (Next.js) Client
        var investorPortalClientId = configurationSection["InvestorPortal_App:ClientId"];
        if (!investorPortalClientId.IsNullOrWhiteSpace())
        {
            var investorPortalRootUrl = configurationSection["InvestorPortal_App:RootUrl"]?.TrimEnd('/');
            var investorPortalClientSecret = configurationSection["InvestorPortal_App:ClientSecret"];
            var investorPortalRedirectUris = BuildCallbackUris(
                configurationSection["InvestorPortal_App:ExtraRedirectUris"],
                investorPortalRootUrl);
            var investorPortalPostLogoutUris = BuildPostLogoutUris(
                configurationSection["InvestorPortal_App:ExtraPostLogoutRedirectUris"],
                investorPortalRootUrl);

            await CreateOrUpdateApplicationAsync(
                applicationType: OpenIddictConstants.ApplicationTypes.Web,
                name: investorPortalClientId!,
                type: OpenIddictConstants.ClientTypes.Confidential,
                consentType: OpenIddictConstants.ConsentTypes.Implicit,
                displayName: "Investor Portal Application",
                secret: investorPortalClientSecret,
                grantTypes: new List<string>
                {
                    OpenIddictConstants.GrantTypes.AuthorizationCode,
                    OpenIddictConstants.GrantTypes.RefreshToken
                },
                scopes: new List<string>
                {
                    OpenIddictConstants.Permissions.Scopes.Address,
                    OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Scopes.Phone,
                    OpenIddictConstants.Permissions.Scopes.Profile,
                    OpenIddictConstants.Permissions.Scopes.Roles,
                    "offline_access",
                    "IdentityService",
                    "SmartFundManagementSystemApplication"
                },
                redirectUris: investorPortalRedirectUris,
                postLogoutRedirectUris: investorPortalPostLogoutUris,
                clientUri: investorPortalRootUrl,
                logoUri: "/images/clients/nextjs.svg"
            );
        }

        // Compliance Dashboard (Next.js) Client
        var complianceDashboardClientId = configurationSection["ComplianceDashboard_App:ClientId"];
        if (!complianceDashboardClientId.IsNullOrWhiteSpace())
        {
            var complianceDashboardRootUrl = configurationSection["ComplianceDashboard_App:RootUrl"]?.TrimEnd('/');
            var complianceDashboardClientSecret = configurationSection["ComplianceDashboard_App:ClientSecret"];

            await CreateOrUpdateApplicationAsync(
                applicationType: OpenIddictConstants.ApplicationTypes.Web,
                name: complianceDashboardClientId!,
                type: OpenIddictConstants.ClientTypes.Confidential,
                consentType: OpenIddictConstants.ConsentTypes.Implicit,
                displayName: "Compliance Dashboard Application",
                secret: complianceDashboardClientSecret,
                grantTypes: new List<string>
                {
                    OpenIddictConstants.GrantTypes.AuthorizationCode,
                    OpenIddictConstants.GrantTypes.RefreshToken
                },
                scopes: new List<string>
                {
                    OpenIddictConstants.Permissions.Scopes.Address,
                    OpenIddictConstants.Permissions.Scopes.Email,
                    OpenIddictConstants.Permissions.Scopes.Phone,
                    OpenIddictConstants.Permissions.Scopes.Profile,
                    OpenIddictConstants.Permissions.Scopes.Roles,
                    "offline_access",
                    "IdentityService",
                    "SmartFundManagementSystemApplication"
                },
                redirectUris: new List<string> { $"{complianceDashboardRootUrl}/api/auth/callback/abp" },
                postLogoutRedirectUris: new List<string>
                {
                    complianceDashboardRootUrl!,
                    $"{complianceDashboardRootUrl}/auth/signout",
                    $"{complianceDashboardRootUrl}/auth/signout?abp=done"
                },
                clientUri: complianceDashboardRootUrl,
                logoUri: "/images/clients/nextjs.svg"
            );
        }

        // Accounting service machine client
        var accountingServiceClientId = configurationSection["AccountingService_App:ClientId"];
        if (!accountingServiceClientId.IsNullOrWhiteSpace())
        {
            var accountingServiceClientSecret = configurationSection["AccountingService_App:ClientSecret"];

            await CreateOrUpdateApplicationAsync(
                applicationType: OpenIddictConstants.ApplicationTypes.Web,
                name: accountingServiceClientId!,
                type: OpenIddictConstants.ClientTypes.Confidential,
                consentType: OpenIddictConstants.ConsentTypes.Implicit,
                displayName: "Accounting Service Application",
                secret: accountingServiceClientSecret,
                grantTypes: new List<string>
                {
                    OpenIddictConstants.GrantTypes.ClientCredentials
                },
                scopes: new List<string>
                {
                    "SmartFundManagementSystemApplication"
                },
                redirectUris: new List<string>(),
                postLogoutRedirectUris: new List<string>(),
                clientUri: null,
                logoUri: null
            );
        }
    }

    private static List<string> BuildCallbackUris(string? extraRedirectUris, string? rootUrl)
    {
        var uris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!rootUrl.IsNullOrWhiteSpace())
        {
            uris.Add($"{rootUrl.TrimEnd('/')}/api/auth/callback/abp");
        }

        foreach (var uri in ParseUriList(extraRedirectUris))
        {
            uris.Add(uri);
        }

        return uris.ToList();
    }

    private static List<string> BuildPostLogoutUris(string? extraPostLogoutUris, string? rootUrl)
    {
        var uris = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (!rootUrl.IsNullOrWhiteSpace())
        {
            var normalizedRoot = rootUrl.TrimEnd('/');
            uris.Add(normalizedRoot);
            uris.Add($"{normalizedRoot}/auth/signout");
        }

        foreach (var uri in ParseUriList(extraPostLogoutUris))
        {
            uris.Add(uri);
        }

        return uris.ToList();
    }

    private static IEnumerable<string> ParseUriList(string? value)
    {
        if (value.IsNullOrWhiteSpace())
        {
            return Array.Empty<string>();
        }

        return value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(uri => !uri.IsNullOrWhiteSpace());
    }
}
