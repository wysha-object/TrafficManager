using System.Reflection;
using Colossal.IO.AssetDatabase;
using Colossal.Logging;
using Game;
using Game.Modding;
using Game.SceneFlow;
using TrafficManager.Systems.Net;
using TrafficManager.Systems.Rendering;
using TrafficManager.Systems.Settings;
using TrafficManager.Systems.Simulation;
using TrafficManager.Systems.Tool;
using TrafficManager.Systems.Tooltip;
using TrafficManager.Systems.UI;
using TrafficManager.Systems.Validation;

namespace TrafficManager
{
    public class Mod : IMod
    {
        public static ILog s_Log = LogManager.GetLogger($"{nameof(TrafficManager)}.{nameof(Mod)}").SetShowsErrorsInUI(false);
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
        public static Settings s_Settings;

        private void RegisterSystems(UpdateSystem updateSystem)
        {
            updateSystem.UpdateBefore<SettingsSystem>(SystemUpdatePhase.MainLoop);
            updateSystem.UpdateAt<TrafficLightGroupValidationSystem>(SystemUpdatePhase.Modification4);
            updateSystem.UpdateAt<PatchedTrafficLightInitializationSystem>(SystemUpdatePhase.Modification4B);
            updateSystem.UpdateAt<IconRenderSystem>(SystemUpdatePhase.ModificationEnd);
            updateSystem.UpdateAt<CarTrackSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightGroupSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightMemberSystem>(SystemUpdatePhase.GameSimulation);
            updateSystem.UpdateAt<TrafficLightToolSystem>(SystemUpdatePhase.ToolUpdate);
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

            RegisterSystems(updateSystem);
        }

        public void OnDispose()
        {
            s_Log.Info(nameof(OnDispose));
        }
    }
}
