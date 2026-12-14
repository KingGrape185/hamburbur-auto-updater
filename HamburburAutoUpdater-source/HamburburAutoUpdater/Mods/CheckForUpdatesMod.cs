using hamburbur.Managers;
using hamburbur.Mod_Backend;
using hamburbur.Plugins;

namespace HamburburAutoUpdater.Mods;

[HamburburPluginMod("Settings")]
[hamburburmod("Check For Updates", "Checks GitHub now and installs a new hamburbur release if there is one",
        ButtonType.Fixed, AccessSetting.Public, EnabledType.Disabled, 0)]
public class CheckForUpdatesMod : hamburburmod
{
    public override void Pressed()
    {
        if (UpdaterBehaviour.Instance == null)
        {
            NotificationManager.SendNotification("<color=#FF9F1C>Hamburbur Updater</color>",
                    "The updater is not loaded.", 5f, false, false);

            return;
        }

        UpdaterBehaviour.Instance.StartCheck(true);
    }
}
