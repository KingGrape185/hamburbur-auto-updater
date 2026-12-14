using hamburbur.Mod_Backend;
using hamburbur.Plugins;

namespace HamburburAutoUpdater.Mods;

[HamburburPluginMod("Settings")]
[hamburburmod("Auto Update", "Checks GitHub for new hamburbur releases and installs them automatically",
        ButtonType.Togglable, AccessSetting.Public, EnabledType.Enabled, 0)]
public class AutoUpdateMod : hamburburmod
{
    public override void OnEnable()  => SetAutoUpdate(true);

    public override void OnDisable() => SetAutoUpdate(false);

    private static void SetAutoUpdate(bool value)
    {
        if (UpdaterBehaviour.Instance != null)
            UpdaterBehaviour.Instance.AutoUpdate = value;
    }
}
