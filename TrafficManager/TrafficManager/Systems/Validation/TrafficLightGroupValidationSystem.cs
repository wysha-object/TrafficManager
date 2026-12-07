using Game;
using Game.Common;
using Game.Tools;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Validation
{
    public partial class TrafficLightGroupValidationSystem : GameSystemBase
    {
        private ModificationBarrier4 m_ModificationBarrier4;

        private EntityQuery m_TrafficLightGroupQuery;

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleTrafficLightGroupValidationJob(new JobHandle(), m_ModificationBarrier4.CreateCommandBuffer());
            m_ModificationBarrier4.AddJobHandleForProducer(deps);
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ModificationBarrier4 = base.World.GetOrCreateSystemManaged<ModificationBarrier4>();
            m_TrafficLightGroupQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLightGroup>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );
            RequireForUpdate(m_TrafficLightGroupQuery);
        }
    }
}
