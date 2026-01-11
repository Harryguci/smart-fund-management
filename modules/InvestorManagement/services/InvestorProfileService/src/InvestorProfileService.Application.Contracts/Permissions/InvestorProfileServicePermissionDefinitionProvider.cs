using InvestorProfileService.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace InvestorProfileService.Permissions;

public class InvestorProfileServicePermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(InvestorProfileServicePermissions.GroupName);

        //Define your own permissions here. Example:
        //myGroup.AddPermission(InvestorProfileServicePermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<InvestorProfileServiceResource>(name);
    }
}
