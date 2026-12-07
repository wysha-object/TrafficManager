using Game;
using Game.Common;
using Game.Net;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Net
{
    public partial class LaneRulesSystem : GameSystemBase
    {
        private ModificationEndBarrier m_ModificationEndBarrier;

        private EntityQuery m_UpdatedLaneRulesQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ModificationEndBarrier = World.GetOrCreateSystemManaged<ModificationEndBarrier>();

            m_UpdatedLaneRulesQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadOnly<LaneRules>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadWrite<CarLane>()] }
            );

            RequireForUpdate(m_UpdatedLaneRulesQuery);
        }

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleUpdateLaneJob(new JobHandle(), m_ModificationEndBarrier.CreateCommandBuffer());
            m_ModificationEndBarrier.AddJobHandleForProducer(deps);
            Dependency = deps;
        }
    }
}
