using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using Unity.Entities;

namespace TrafficManager.Systems.Routes
{
    public partial class CustomWaypointConnectionSystem : GameSystemBase
    {
        private EntityQuery m_UpdatedWaypointQuery;

        private ModificationBarrier4B m_ModificationBarrier4B;

        protected override void OnUpdate()
        {
            Dependency = ScheduleUpdateLinkedSegmentsJob(m_ModificationBarrier4B.CreateCommandBuffer());
            m_ModificationBarrier4B.AddJobHandleForProducer(Dependency);
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_ModificationBarrier4B = World.GetOrCreateSystemManaged<ModificationBarrier4B>();
            m_UpdatedWaypointQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<Waypoint>(), ComponentType.ReadOnly<Owner>(), ComponentType.ReadOnly<Updated>()],
                    None =
                    [
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                    ],
                }
            );
            RequireForUpdate(m_UpdatedWaypointQuery);
        }
    }
}
