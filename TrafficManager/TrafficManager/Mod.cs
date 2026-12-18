using System.Reflection;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Common;
using Game.Modding;
using Game.Net;
using Game.Pathfind;
using Game.Routes;
using Game.SceneFlow;
using Game.Settings;
using Game.Simulation;
using Game.Tools;
using HarmonyLib;
using TrafficManager.Components;
using TrafficManager.Systems.Net;
using TrafficManager.Systems.Pathfind;
using TrafficManager.Systems.Rendering;
using TrafficManager.Systems.Routes;
using TrafficManager.Systems.Settings;
using TrafficManager.Systems.Simulation;
using TrafficManager.Systems.Tool;
using TrafficManager.Systems.Tooltip;
using TrafficManager.Systems.UI;
using TrafficManager.Systems.Validation;
using Unity.Entities;

namespace TrafficManager
{
    public class Mod : IMod
    {
        public static readonly string s_ReleaseChannel =
#if STABLE
            "Stable"
#elif BETA
            "Beta"
#else
            "UNKNOWN"
#endif
        ;
        public static readonly string s_InformationalVersion = Assembly.GetExecutingAssembly().GetCustomAttribute<AssemblyInformationalVersionAttribute>().InformationalVersion;
        public static ILog s_Log = LogManager.GetLogger($"{nameof(TrafficManager)}.{nameof(Mod)}").SetShowsErrorsInUI(false);
        public static Harmony s_Harmony = new Harmony(nameof(TrafficManager));
        public static Settings s_Settings;

        private void SetupVanillaSystems(UpdateSystem updateSystem)
        {
            // VANILLA
            var trafficLightInitializationSystem = updateSystem.World.GetOrCreateSystemManaged<TrafficLightInitializationSystem>();
            switch (s_Settings.TrafficLightInitializationSystemMode)
            {
                case Settings.SystemMode.Disabled:
                default:
                    trafficLightInitializationSystem.Enabled = false;
                    break;
                case Settings.SystemMode.Restricted:
                    Traverse
                        .Create(trafficLightInitializationSystem)
                        .Field("m_TrafficLightsQuery")
                        .SetValue(
                            updateSystem.EntityManager.CreateEntityQuery(
                                new EntityQueryDesc
                                {
                                    All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>()],
                                    None = [ComponentType.ReadOnly<TrafficLightMember>()],
                                }
                            )
                        );
                    break;
                case Settings.SystemMode.Normal:
                    break;
            }
            var trafficLightSystem = updateSystem.World.GetOrCreateSystemManaged<TrafficLightSystem>();
            switch (s_Settings.TrafficLightSystemMode)
            {
                case Settings.SystemMode.Restricted:
                default:
                    Traverse
                        .Create(trafficLightSystem)
                        .Field("m_TrafficLightQuery")
                        .SetValue(
                            updateSystem.EntityManager.CreateEntityQuery(
                                new EntityQueryDesc
                                {
                                    All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<UpdateFrame>()],
                                    None =
                                    [
                                        ComponentType.ReadOnly<Deleted>(),
                                        ComponentType.ReadOnly<Destroyed>(),
                                        ComponentType.ReadOnly<Temp>(),
                                        ComponentType.ReadOnly<TrafficLightMember>(),
                                    ],
                                }
                            )
                        );
                    break;
                case Settings.SystemMode.Normal:
                    break;
            }
            var carNavigationSystem = updateSystem.World.GetOrCreateSystemManaged<CarNavigationSystem>();
            switch (s_Settings.CarNavigationSystemMode)
            {
                case Settings.SystemMode.Disabled:
                default:
                    carNavigationSystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                    break;
            }
            var routesModifiedSystem = updateSystem.World.GetOrCreateSystemManaged<RoutesModifiedSystem>();
            switch (s_Settings.RoutesModifiedSystemMode)
            {
                case Settings.SystemMode.Disabled:
                    routesModifiedSystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var routePathSystem = updateSystem.World.GetOrCreateSystemManaged<RoutePathSystem>();
            switch (s_Settings.RoutePathSystemMode)
            {
                case Settings.SystemMode.Disabled:
                    routePathSystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var residentAISystem = updateSystem.World.GetOrCreateSystemManaged<ResidentAISystem>();
            switch (s_Settings.ResidentAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    residentAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var transportAircraftAISystem = updateSystem.World.GetOrCreateSystemManaged<TransportAircraftAISystem>();
            switch (s_Settings.TransportAircraftAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    transportAircraftAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var transportCarAISystem = updateSystem.World.GetOrCreateSystemManaged<TransportCarAISystem>();
            switch (s_Settings.TransportCarAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    transportCarAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var transportTrainAISystem = updateSystem.World.GetOrCreateSystemManaged<TransportTrainAISystem>();
            switch (s_Settings.TransportTrainAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    transportTrainAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var transportWatercraftAISystem = updateSystem.World.GetOrCreateSystemManaged<TransportWatercraftAISystem>();
            switch (s_Settings.TransportWatercraftAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    transportWatercraftAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }

            var patchedResidentAISystem = updateSystem.World.GetOrCreateSystemManaged<PatchedResidentAISystem>();
            switch (s_Settings.PatchedResidentAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    patchedResidentAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var patchedTransportAircraftAISystem = updateSystem.World.GetOrCreateSystemManaged<PatchedTransportAircraftAISystem>();
            switch (s_Settings.PatchedTransportAircraftAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    patchedTransportAircraftAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var patchedTransportCarAISystem = updateSystem.World.GetOrCreateSystemManaged<PatchedTransportCarAISystem>();
            switch (s_Settings.PatchedTransportCarAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    patchedTransportCarAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var patchedTransportTrainAISystem = updateSystem.World.GetOrCreateSystemManaged<PatchedTransportTrainAISystem>();
            switch (s_Settings.PatchedTransportTrainAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    patchedTransportTrainAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }
            var patchedTransportWatercraftAISystem = updateSystem.World.GetOrCreateSystemManaged<PatchedTransportWatercraftAISystem>();
            switch (s_Settings.PatchedTransportWatercraftAISystemMode)
            {
                case Settings.SystemMode.Disabled:
                    patchedTransportWatercraftAISystem.Enabled = false;
                    break;
                case Settings.SystemMode.Normal:
                default:
                    break;
            }

            // PATCHES
            switch (s_Settings.PathfindQueueSystemMode)
            {
                case Settings.SystemMode.Normal:
                    break;
                case Settings.SystemMode.Extended:
                default:
                    s_Harmony.PatchAll();
                    break;
            }
        }

        private void RegisterSystems(UpdateSystem updateSystem)
        {
            updateSystem.UpdateBefore<SettingsSystem>(SystemUpdatePhase.MainLoop);
            updateSystem.UpdateAt<TrafficLightGroupValidationSystem>(SystemUpdatePhase.Modification4);
            updateSystem.UpdateBefore<PatchedTrafficLightInitializationSystem, TrafficLightInitializationSystem>(SystemUpdatePhase.Modification4B);
            updateSystem.UpdateAt<CustomWaypointConnectionSystem>(SystemUpdatePhase.Modification4B);
            updateSystem.UpdateBefore<MasterLaneRulesModifiedSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAfter<LaneRulesSystem, LaneDataSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateBefore<PatchedRoutesModifiedSystem, RoutesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateBefore<PatchedRoutePathSystem, RoutePathSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<ReprocessMarkSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<ObsoleteMarkSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<IconRenderSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateBefore<TrafficLightMemberSystem, TrafficLightSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedCarNavigationSystem, CarNavigationSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedTransportCarAISystem, TransportCarAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedTransportTrainAISystem, TransportTrainAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedTransportWatercraftAISystem, TransportWatercraftAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedTransportAircraftAISystem, TransportAircraftAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedResidentAISystem, ResidentAISystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<CarTrackSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightGroupSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedCarNavigationSystem, CarNavigationSystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateBefore<PatchedTransportCarAISystem, TransportCarAISystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateBefore<PatchedTransportTrainAISystem, TransportTrainAISystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateBefore<PatchedTransportWatercraftAISystem, TransportWatercraftAISystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateBefore<PatchedTransportAircraftAISystem, TransportAircraftAISystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateAt<SignsRenderSystem>(SystemUpdatePhase.CompleteRendering);
            updateSystem.UpdateAt<TrafficLightToolSystem>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<RoadRuleToolSystem>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<CommonUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<TrafficLightToolUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<RoadRuleToolUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<BoardingToolUISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<TooltipSystem>(SystemUpdatePhase.UITooltip);
        }

        public void OnLoad(UpdateSystem updateSystem)
        {
            s_Log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
                s_Log.Info($"Current mod asset at {asset.path}");

            s_Settings = new Settings(this);
            AssetDatabase.global.LoadSettings(nameof(TrafficManager), s_Settings);
            s_Settings.ApplyAndSave();

            SetupVanillaSystems(updateSystem);
            RegisterSystems(updateSystem);
        }

        public void OnDispose()
        {
            s_Log.Info(nameof(OnDispose));
        }
    }
}
