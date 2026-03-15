using IdentityService.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace IdentityService.Permissions;

public class IdentityServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var smartFundGroup = context.AddGroup(IdentityServicePermissions.GroupName, L("Permission:SmartFund"));

        var investors = smartFundGroup.AddPermission(IdentityServicePermissions.Investors.Default, L("Permission:Investors"));
        investors.AddChild(IdentityServicePermissions.Investors.View, L("Permission:Investors.View"));
        investors.AddChild(IdentityServicePermissions.Investors.Ekyc, L("Permission:Investors.Ekyc"));
        investors.AddChild(IdentityServicePermissions.Investors.Accounts, L("Permission:Investors.Accounts"));

        var portfolio = smartFundGroup.AddPermission(IdentityServicePermissions.Portfolio.Default, L("Permission:Portfolio"));
        portfolio.AddChild(IdentityServicePermissions.Portfolio.Funds, L("Permission:Portfolio.Funds"));
        portfolio.AddChild(IdentityServicePermissions.Portfolio.Orders, L("Permission:Portfolio.Orders"));
        portfolio.AddChild(IdentityServicePermissions.Portfolio.Market, L("Permission:Portfolio.Market"));

        var accounting = smartFundGroup.AddPermission(IdentityServicePermissions.Accounting.Default, L("Permission:Accounting"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Nav, L("Permission:Accounting.Nav"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Flows, L("Permission:Accounting.Flows"));

        var ai = smartFundGroup.AddPermission(IdentityServicePermissions.AI.Default, L("Permission:AI"));
        ai.AddChild(IdentityServicePermissions.AI.Rag, L("Permission:AI.Rag"));
        ai.AddChild(IdentityServicePermissions.AI.Sentiment, L("Permission:AI.Sentiment"));
        ai.AddChild(IdentityServicePermissions.AI.Forecast, L("Permission:AI.Forecast"));

        var compliance = smartFundGroup.AddPermission(IdentityServicePermissions.Compliance.Default, L("Permission:Compliance"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Risk, L("Permission:Compliance.Risk"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Audit, L("Permission:Compliance.Audit"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Alerts, L("Permission:Compliance.Alerts"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<IdentityServiceResource>(name);
    }
}
