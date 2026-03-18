using Microsoft.AspNetCore.Authorization;

namespace TradingService.Api;

internal static class TradingPolicies
{
    public const string SpecialistOrAdmin = "SpecialistOrAdmin";
    public const string BackofficeOrAdmin = "BackofficeOrAdmin";
}

internal static class TradingPolicyRegistration
{
    public static void AddTradingPolicies(this AuthorizationOptions options)
    {
        options.AddPolicy(TradingPolicies.SpecialistOrAdmin, policy =>
            policy.RequireRole("FinanceSpecialist", "Admin"));

        options.AddPolicy(TradingPolicies.BackofficeOrAdmin, policy =>
            policy.RequireRole("Backoffice", "Admin"));
    }
}

