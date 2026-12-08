using Game;
using Game.Common;
using Game.Pathfind;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class ReprocessMarkSystem : GameSystemBase
    {
        public ModificationEndBarrier m_ModificationEndBarrier;

        public SimulationSystem m_SimulationSystem;

        public EntityQuery m_NeedMarkEntityQuery;

        public bool Reprocess { get; set; }

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            if (Reprocess)
            {
                deps = ScheduleReprocessMarkJob(new JobHandle(), m_ModificationEndBarrier.CreateCommandBuffer());
                Reprocess = false;
            }
            m_ModificationEndBarrier.AddJobHandleForProducer(deps);
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ModificationEndBarrier = World.GetOrCreateSystemManaged<ModificationEndBarrier>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_NeedMarkEntityQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<PathOwner>(), ComponentType.ReadOnly<Target>()],
                    None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>(), ComponentType.ReadOnly<PathfindReprocessRequest>()],
                }
            );
        }
    }
}
