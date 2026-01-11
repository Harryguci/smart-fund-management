using Volo.Abp.Settings;

namespace InvestorProfileService.Settings;

public class InvestorProfileServiceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(InvestorProfileServiceSettings.MySetting1));
    }
}
