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

        var staffing = smartFundGroup.AddPermission(IdentityServicePermissions.Staffing.Default, L("Permission:Staffing"));
        staffing.AddChild(IdentityServicePermissions.Staffing.ApproveSpecialistRegistration, L("Permission:Staffing.ApproveSpecialistRegistration"));

        var portfolio = smartFundGroup.AddPermission(IdentityServicePermissions.Portfolio.Default, L("Permission:Portfolio"));
        var funds = portfolio.AddChild(IdentityServicePermissions.Portfolio.Funds, L("Permission:Portfolio.Funds"));
        funds.AddChild(IdentityServicePermissions.Portfolio.FundsView, L("Permission:Portfolio.Funds.View"));
        funds.AddChild(IdentityServicePermissions.Portfolio.FundsCreate, L("Permission:Portfolio.Funds.Create"));
        funds.AddChild(IdentityServicePermissions.Portfolio.FundsUpdate, L("Permission:Portfolio.Funds.Update"));
        funds.AddChild(IdentityServicePermissions.Portfolio.FundsDelete, L("Permission:Portfolio.Funds.Delete"));
        var orders = portfolio.AddChild(IdentityServicePermissions.Portfolio.Orders, L("Permission:Portfolio.Orders"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersView, L("Permission:Portfolio.Orders.View"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersCreate, L("Permission:Portfolio.Orders.Create"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersSubmit, L("Permission:Portfolio.Orders.Submit"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersApprove, L("Permission:Portfolio.Orders.Approve"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersReject, L("Permission:Portfolio.Orders.Reject"));
        orders.AddChild(IdentityServicePermissions.Portfolio.OrdersCancel, L("Permission:Portfolio.Orders.Cancel"));

        var executions = portfolio.AddChild(IdentityServicePermissions.Portfolio.Executions, L("Permission:Portfolio.Executions"));
        executions.AddChild(IdentityServicePermissions.Portfolio.ExecutionsRecord, L("Permission:Portfolio.Executions.Record"));
        executions.AddChild(IdentityServicePermissions.Portfolio.ExecutionsOverride, L("Permission:Portfolio.Executions.Override"));

        var positions = portfolio.AddChild(IdentityServicePermissions.Portfolio.Positions, L("Permission:Portfolio.Positions"));
        positions.AddChild(IdentityServicePermissions.Portfolio.PositionsView, L("Permission:Portfolio.Positions.View"));
        var market = portfolio.AddChild(IdentityServicePermissions.Portfolio.Market, L("Permission:Portfolio.Market"));
        market.AddChild(IdentityServicePermissions.Portfolio.MarketPriceOverride, L("Permission:Portfolio.Market.PriceOverride"));

        var accounting = smartFundGroup.AddPermission(IdentityServicePermissions.Accounting.Default, L("Permission:Accounting"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Nav, L("Permission:Accounting.Nav"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Liabilities, L("Permission:Accounting.Liabilities"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Reports, L("Permission:Accounting.Reports"));
        accounting.AddChild(IdentityServicePermissions.Accounting.Flows, L("Permission:Accounting.Flows"));

        var ai = smartFundGroup.AddPermission(IdentityServicePermissions.AI.Default, L("Permission:AI"));
        ai.AddChild(IdentityServicePermissions.AI.Rag, L("Permission:AI.Rag"));
        ai.AddChild(IdentityServicePermissions.AI.Sentiment, L("Permission:AI.Sentiment"));
        ai.AddChild(IdentityServicePermissions.AI.Forecast, L("Permission:AI.Forecast"));

        var compliance = smartFundGroup.AddPermission(IdentityServicePermissions.Compliance.Default, L("Permission:Compliance"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Risk, L("Permission:Compliance.Risk"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Audit, L("Permission:Compliance.Audit"));
        compliance.AddChild(IdentityServicePermissions.Compliance.Alerts, L("Permission:Compliance.Alerts"));

        var notifications = smartFundGroup.AddPermission(IdentityServicePermissions.Notifications.Default, L("Permission:Notifications"));
        notifications.AddChild(IdentityServicePermissions.Notifications.View, L("Permission:Notifications.View"));
        notifications.AddChild(IdentityServicePermissions.Notifications.Admin, L("Permission:Notifications.Admin"));

        var news = smartFundGroup.AddPermission(IdentityServicePermissions.News.Default, L("Permission:News"));
        news.AddChild(IdentityServicePermissions.News.View, L("Permission:News.View"));
        news.AddChild(IdentityServicePermissions.News.Management, L("Permission:News.Management"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<IdentityServiceResource>(name);
    }
}
