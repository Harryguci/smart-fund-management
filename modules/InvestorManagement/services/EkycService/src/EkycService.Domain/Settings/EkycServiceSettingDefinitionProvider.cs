using Volo.Abp.Settings;

namespace EkycService.Settings;

public class EkycServiceSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        //Define your own settings here. Example:
        //context.Add(new SettingDefinition(EkycServiceSettings.MySetting1));
    }
}
