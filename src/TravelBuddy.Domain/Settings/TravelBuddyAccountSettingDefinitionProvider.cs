using Volo.Abp.Settings;

namespace TravelBuddy.Settings;

public class TravelBuddyAccountSettingDefinitionProvider : SettingDefinitionProvider
{
    public override void Define(ISettingDefinitionContext context)
    {
        const string name = "Abp.Account.IsSelfRegistrationEnabled";

        if (context.GetOrNull(name) == null)
        {
            context.Add(new SettingDefinition(name, true.ToString(), isVisibleToClients: true));
        }
    }
}