using Game;
using Game.Common;
using Game.Net;
using Game.Simulation;
using Game.Tools;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightGroupSystem : GameSystemBase
    {
        private EntityQuery m_TrafficLightGroupQuery;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 4 * 16;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_TrafficLightGroupQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLightGroup>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );
            RequireForUpdate(m_TrafficLightGroupQuery);
        }

        protected override void OnUpdate()
        {
            JobHandle deps;
            deps = ScheduleUpdateTrafficLightGroupJob(Dependency);
            Dependency = deps;
        }
    }
}
