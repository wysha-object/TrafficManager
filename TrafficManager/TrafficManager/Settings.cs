using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;

namespace TrafficManager
{
    [FileLocation($"ModsSettings/{nameof(TrafficManager)}/{nameof(TrafficManager)}")]
    [SettingsUITabOrder(GENERAL_TAB, TRAFFICLIGHTTOOL_TAB, ADVANCED_TAB)]
    [SettingsUIGroupOrder(
        GENERAL_VERSION_GROUP,
        TRAFFICLIGHTTOOL_OPERATION_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTPHASE_GROUP,
        TRAFFICLIGHTTOOL_GIZMO_GROUP,
        ADVANCED_VANILLA_GROUP,
        ADVANCED_SYSTEMS_GROUP,
        ADVANCED_PATCHES_GROUP
    )]
    [SettingsUIShowGroupName]
    public partial class Settings : ModSetting
    {
        public partial struct Values(Settings settings) { }

        public Settings(IMod mod)
            : base(mod) { }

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
            DefaultCustomPhaseTemplateName = Models.CustomPhaseTemplate.Default.m_Name.ToString();

            TrafficLightInitializationSystemMode = SystemMode.Disabled;
            TrafficLightSystemMode = SystemMode.Restricted;
            CarNavigationSystemMode = SystemMode.Disabled;
            RoutesModifiedSystemMode = SystemMode.Normal;
            RoutePathSystemMode = SystemMode.Normal;
            ResidentAISystemMode = SystemMode.Normal;
            TransportAircraftAISystemMode = SystemMode.Normal;
            TransportCarAISystemMode = SystemMode.Normal;
            TransportTrainAISystemMode = SystemMode.Normal;
            TransportWatercraftAISystemMode = SystemMode.Normal;

            PatchedTrafficLightInitializationSystemMode = SystemMode.Normal;
            PatchedCarNavigationSystemMode = SystemMode.Normal;
            PatchedRoutesModifiedSystemMode = SystemMode.Disabled;
            PatchedRoutePathSystemMode = SystemMode.Disabled;
            PatchedResidentAISystemMode = SystemMode.Disabled;
            PatchedTransportAircraftAISystemMode = SystemMode.Disabled;
            PatchedTransportCarAISystemMode = SystemMode.Disabled;
            PatchedTransportTrainAISystemMode = SystemMode.Disabled;
            PatchedTransportWatercraftAISystemMode = SystemMode.Disabled;

            PathfindQueueSystemMode = SystemMode.Extended;
        }
    }
}
