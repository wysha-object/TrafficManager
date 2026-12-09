using Game;
using Game.Common;
using Unity.Entities;

namespace TrafficManager.Systems.Settings
{
    public partial class SettingsSystem : GameSystemBase
    {
        protected override void OnUpdate()
        {
            var settings = Mod.s_Settings;
            bool modified = false;
            if (settings.ApplyTLECompatibilityPreset)
            {
                settings.ApplyTLECompatibilityPreset = false;
                modified = true;

                settings.TrafficLightInitializationSystemMode = TrafficManager.Settings.SystemMode.Normal;
                settings.TrafficLightSystemMode = TrafficManager.Settings.SystemMode.Normal;

                settings.PatchedTrafficLightInitializationSystemMode = TrafficManager.Settings.SystemMode.Disabled;
                settings.TrafficLightGroupSystemSystemMode = TrafficManager.Settings.SystemMode.Disabled;
                settings.TrafficLightMemberSystemMode = TrafficManager.Settings.SystemMode.Disabled;
            }
            if (modified)
            {
                settings.ApplyAndSave();
            }
        }
    }
}
