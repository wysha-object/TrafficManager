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
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Validation
{
    public partial class TrafficLightGroupValidationSystem : GameSystemBase
    {
        private ModificationBarrier4 m_ModificationBarrier4;

        private EntityQuery m_TrafficLightGroupQuery;

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ModificationBarrier4 = base.World.GetOrCreateSystemManaged<ModificationBarrier4>();
            m_TrafficLightGroupQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLightGroup>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );
            RequireForUpdate(m_TrafficLightGroupQuery);
        }

        protected override void OnUpdate()
        {
            JobHandle deps;
            deps = ScheduleTrafficLightGroupValidationJob(new JobHandle(), m_ModificationBarrier4.CreateCommandBuffer());
            m_ModificationBarrier4.AddJobHandleForProducer(deps);
            Dependency = deps;
        }
    }
}
