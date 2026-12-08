using Game.City;
using Game.Common;
using Game.Net;
using Game.Settings;
using HarmonyLib;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;
using TrafficLights = Game.Net.TrafficLights;

namespace TrafficManager.Systems.Net
{
    public partial class PatchedTrafficLightInitializationSystem : Game.GameSystemBase
    {
        private EntityQuery m_TrafficLightsQuery;

        private CityConfigurationSystem m_CityConfigurationSystem;

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleInitializeTrafficLightsJob(new JobHandle(), m_TrafficLightsQuery);
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            switch (Mod.s_Settings.PatchedTrafficLightInitializationSystemMode)
            {
                case TrafficManager.Settings.SystemMode.Disabled:
                    Enabled = false;
                    return;
                case TrafficManager.Settings.SystemMode.Restricted:
                    m_TrafficLightsQuery = GetEntityQuery(
                        new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<TrafficLightMember>()] }
                    );
                    break;
                case TrafficManager.Settings.SystemMode.Normal:
                default:
                    m_TrafficLightsQuery = GetEntityQuery(new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>()] });
                    break;
            }
            RequireForUpdate(m_TrafficLightsQuery);
            return;
        }
    }
}
