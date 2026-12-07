using System.Reflection;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Common;
using Game.Modding;
using Game.Net;
using Game.Pathfind;
using Game.SceneFlow;
using Game.Settings;
using Game.Simulation;
using Game.Tools;
using HarmonyLib;
using TrafficManager.Components;
using TrafficManager.Systems.Net;
using TrafficManager.Systems.Pathfind;
using TrafficManager.Systems.Rendering;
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
            updateSystem.UpdateBefore<MasterLaneRulesModifiedSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateBefore<LaneRulesSystem, LanesModifiedSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<ReprocessMarkSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<ObsoleteMarkSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<IconRenderSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateBefore<TrafficLightMemberSystem, TrafficLightSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedCarNavigationSystem, CarNavigationSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<CarTrackSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightGroupSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateBefore<PatchedCarNavigationSystem, CarNavigationSystem>(SystemUpdatePhase.LoadSimulation);
            updateSystem.UpdateAt<SignsRenderSystem>(SystemUpdatePhase.CompleteRendering);
            updateSystem.UpdateAt<TrafficLightToolSystem>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<RoadRuleToolSystem>(SystemUpdatePhase.ToolUpdate);
            updateSystem.UpdateAt<UISystem>(SystemUpdatePhase.UIUpdate);
            updateSystem.UpdateAt<TooltipSystem>(SystemUpdatePhase.UITooltip);
        }

        public void OnLoad(UpdateSystem updateSystem)
        {
            s_Log.Info(nameof(OnLoad));

            if (GameManager.instance.modManager.TryGetExecutableAsset(this, out var asset))
                s_Log.Info($"Current mod asset at {asset.path}");

            s_Settings = new Settings(this);
            AssetDatabase.global.LoadSettings(nameof(TrafficManager), s_Settings);
            s_Settings.Apply();

            SetupVanillaSystems(updateSystem);
            RegisterSystems(updateSystem);
        }

        public void OnDispose()
        {
            s_Log.Info(nameof(OnDispose));
        }
    }
}
