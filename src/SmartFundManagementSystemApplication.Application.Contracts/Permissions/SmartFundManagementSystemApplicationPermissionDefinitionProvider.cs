using SmartFundManagementSystemApplication.Localization;
using Volo.Abp.Authorization.Permissions;
using Volo.Abp.Localization;
using Volo.Abp.MultiTenancy;

namespace SmartFundManagementSystemApplication.Permissions;

public class SmartFundManagementSystemApplicationPermissionDefinitionProvider : PermissionDefinitionProvider
{
    public override void Define(IPermissionDefinitionContext context)
    {
        var myGroup = context.AddGroup(SmartFundManagementSystemApplicationPermissions.GroupName);

        //Define your own permissions here. Example:
        //myGroup.AddPermission(SmartFundManagementSystemApplicationPermissions.MyPermission1, L("Permission:MyPermission1"));
    }

    private static LocalizableString L(string name)
    {
        return LocalizableString.Create<SmartFundManagementSystemApplicationResource>(name);
    }
}
