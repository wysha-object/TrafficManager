using Game;
using Game.Common;
using Game.Net;
using Game.Simulation;
using Game.Tools;
using HarmonyLib;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightMemberSystem : GameSystemBase
    {
        public SimulationSystem m_SimulationSystem;

        private EntityQuery m_TrafficLightQuery;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 4;
        }

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleUpdateTrafficLightMemberJob(new JobHandle());
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_TrafficLightQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadWrite<TrafficLights>(), ComponentType.ReadOnly<UpdateFrame>(), ComponentType.ReadOnly<TrafficLightMember>()],
                    None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Destroyed>(), ComponentType.ReadOnly<Temp>()],
                }
            );
            RequireForUpdate(m_TrafficLightQuery);
            switch (Mod.s_Settings.TrafficLightMemberSystemMode)
            {
                case TrafficManager.Settings.SystemMode.Disabled:
                    Enabled = false;
                    return;
                case TrafficManager.Settings.SystemMode.Normal:
                default:
                    break;
            }
        }
    }
}
