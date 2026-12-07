using Game;
using Game.Common;
using Game.Pathfind;
using Game.Simulation;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class ObsoleteMarkSystem : GameSystemBase
    {
        public ModificationEndBarrier m_ModificationEndBarrier;

        public SimulationSystem m_SimulationSystem;

        public EntityQuery m_NeedReprocessQuery;

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleObsoleteMarkJob(new JobHandle(), m_ModificationEndBarrier.CreateCommandBuffer());
            m_ModificationEndBarrier.AddJobHandleForProducer(deps);
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ModificationEndBarrier = World.GetOrCreateSystemManaged<ModificationEndBarrier>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_NeedReprocessQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadWrite<PathOwner>(), ComponentType.ReadOnly<Target>(), ComponentType.ReadOnly<PathfindReprocessRequest>()],
                    None = [ComponentType.ReadOnly<Deleted>()],
                }
            );
        }
    }
}
