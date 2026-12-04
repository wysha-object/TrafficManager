using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using HarmonyLib;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightMemberSystem : GameSystemBase
    {
        public SimulationSystem m_SimulationSystem;

        private EntityQuery m_TrafficLightQuery;

        private TrafficLightSystem m_TrafficLightSystem;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 4;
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

            m_TrafficLightSystem = World.GetOrCreateSystemManaged<TrafficLightSystem>();
            var trafficLightSystemT = Traverse.Create(m_TrafficLightSystem);
            trafficLightSystemT
                .Field("m_TrafficLightQuery")
                .SetValue(
                    GetEntityQuery(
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
        }

        protected override void OnUpdate()
        {
            JobHandle deps;
            deps = ScheduleUpdateTrafficLightMemberJob(new JobHandle());
            Dependency = deps;
        }
    }
}
