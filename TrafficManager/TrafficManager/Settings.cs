using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;

namespace TrafficManager
{
    [FileLocation($"ModsSettings/{nameof(TrafficManager)}/{nameof(TrafficManager)}")]
    [SettingsUITabOrder(GENERAL_TAB, TRAFFICLIGHT_TAB, ADVANCED_TAB)]
    [SettingsUIGroupOrder(
        GENERAL_TAB_VERSION_GROUP,
        TRAFFICLIGHT_DEFAULTSETUP_GROUP,
        TRAFFICLIGHT_DEFAULTOPTIONS_GROUP,
        TRAFFICLIGHT_DEFAULTPHASE_GROUP,
        TRAFFICLIGHT_OPERATION_GROUP,
        ADVANCED_SYSTEMS_GROUP
    )]
    [SettingsUIShowGroupName]
    public partial class Settings : ModSetting
    {
        public partial struct Values(Settings settings) { }

        public Settings(IMod mod)
            : base(mod)
        {
            SetDefaults();
        }

        public bool IsNotInGame()
        {
            return GameManager.instance.gameMode != Game.GameMode.Game;
        }

        private void Normalize() { }

        public override void Apply()
        {
            base.Apply();
            Normalize();
            RegisterInOptionsUI();
            RegisterKeyBindings();
        }

        public override void SetDefaults()
        {
            DefaultCustomPhaseTemplate = Models.CustomPhaseTemplate.Default;
        }
    }
}
