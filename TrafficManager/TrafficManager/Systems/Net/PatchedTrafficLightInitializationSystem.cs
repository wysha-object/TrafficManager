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

        private EntityQuery m_AllTrafficLightsQuery;

        private EntityQuery m_MemberTrafficLightsQuery;

        private TrafficLightInitializationSystem m_TrafficLightInitializationSystem;

        private CityConfigurationSystem m_CityConfigurationSystem;

        private void OnSettingsApplied(Setting setting)
        {
            if (setting is TrafficManager.Settings settings)
            {
                switch (settings.DoNotReplaceTrafficLightInitializationSystem)
                {
                    case false:
                        m_TrafficLightsQuery = m_AllTrafficLightsQuery;
                        m_TrafficLightInitializationSystem.Enabled = false;
                        break;
                    case true:
                        m_TrafficLightsQuery = m_MemberTrafficLightsQuery;
                        m_TrafficLightInitializationSystem.Enabled = true;
                        break;
                }
            }
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_AllTrafficLightsQuery = GetEntityQuery(new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>()] });
            m_MemberTrafficLightsQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<TrafficLightMember>()] }
            );
            RequireForUpdate(m_AllTrafficLightsQuery);

            m_TrafficLightInitializationSystem = World.GetOrCreateSystemManaged<TrafficLightInitializationSystem>();
            Traverse
                .Create(m_TrafficLightInitializationSystem)
                .Field("m_TrafficLightsQuery")
                .SetValue(
                    GetEntityQuery(
                        new EntityQueryDesc
                        {
                            All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<Updated>()],
                            None = [ComponentType.ReadOnly<TrafficLightMember>()],
                        }
                    )
                );
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            Mod.s_Settings.onSettingsApplied += OnSettingsApplied;
            OnSettingsApplied(Mod.s_Settings);
        }

        protected override void OnDestroy()
        {
            Mod.s_Settings.onSettingsApplied -= OnSettingsApplied;
            base.OnDestroy();
        }

        protected override void OnUpdate()
        {
            JobHandle deps;
            deps = ScheduleInitializeTrafficLightsJob(new JobHandle());
            Dependency = deps;
        }
    }
}
