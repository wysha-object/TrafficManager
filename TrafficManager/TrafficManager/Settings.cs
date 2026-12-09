using System.Collections.Generic;
using Colossal.IO.AssetDatabase;
using Game.Modding;
using Game.SceneFlow;
using Game.Settings;
using TrafficManager.Models;
using TrafficManager.Models.Settings;

namespace TrafficManager
{
    [FileLocation($"ModsSettings/{nameof(TrafficManager)}/{nameof(TrafficManager)}")]
    [SettingsUITabOrder(GENERAL_TAB, TRAFFICLIGHTTOOL_TAB, BOARDINGTOOL_TAB, ADVANCED_TAB)]
    [SettingsUIGroupOrder(
        GENERAL_VERSION_GROUP,
        TRAFFICLIGHTTOOL_OPERATION_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTSETUP_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTOPTIONS_GROUP,
        TRAFFICLIGHTTOOL_DEFAULTPHASE_GROUP,
        TRAFFICLIGHTTOOL_GIZMO_GROUP,
        BOARDINGTOOL_CONCURRENTBUSBOARDING_GROUP,
        ADVANCED_OPERATION_GROUP,
        ADVANCED_VANILLA_GROUP,
        ADVANCED_SYSTEMS_GROUP,
        ADVANCED_PATCHES_GROUP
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
            m_Storage = new Dictionary<string, string>();

            ProtectedCentreTurn = false;
            SplitPhasing = false;

            AlwaysGreenKerbsideTurn = false;
            ExclusivePedestrian = false;

            DefaultCustomPhaseTemplateName = CustomPhaseTemplate.Default.m_Name.ToString();

            DisplayCurrentPhase = true;

            CustomPhaseTemplates = new List<SettingTypes.CustomPhaseTemplate>();

            EnableConcurrentBusBoarding = false;

            ApplyTLECompatibilityPreset = false;

            TrafficLightInitializationSystemMode = SystemMode.Disabled;
            TrafficLightSystemMode = SystemMode.Restricted;
            CarNavigationSystemMode = SystemMode.Disabled;
            RoutesModifiedSystemMode = SystemMode.Disabled;
            RoutePathSystemMode = SystemMode.Disabled;
            ResidentAISystemMode = SystemMode.Disabled;
            TransportAircraftAISystemMode = SystemMode.Disabled;
            TransportCarAISystemMode = SystemMode.Disabled;
            TransportTrainAISystemMode = SystemMode.Disabled;
            TransportWatercraftAISystemMode = SystemMode.Disabled;

            PatchedTrafficLightInitializationSystemMode = SystemMode.Normal;
            TrafficLightGroupSystemSystemMode = SystemMode.Normal;
            TrafficLightMemberSystemMode = SystemMode.Normal;
            PatchedCarNavigationSystemMode = SystemMode.Normal;
            PatchedRoutesModifiedSystemMode = SystemMode.Normal;
            PatchedRoutePathSystemMode = SystemMode.Normal;
            PatchedResidentAISystemMode = SystemMode.Normal;
            PatchedTransportAircraftAISystemMode = SystemMode.Normal;
            PatchedTransportCarAISystemMode = SystemMode.Normal;
            PatchedTransportTrainAISystemMode = SystemMode.Normal;
            PatchedTransportWatercraftAISystemMode = SystemMode.Normal;

            PathfindQueueSystemMode = SystemMode.Extended;
        }
    }
}
