using Game.Pathfind;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class ObsoleteMarkSystem
    {
        [BurstCompile]
        private struct ObsoleteMarkJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<PathfindReprocessRequest> m_PathfindReprocessRequestType;

            public ComponentTypeHandle<PathOwner> m_PathOwnerType;

            public EntityCommandBuffer.ParallelWriter m_EntityCommandBuffer;

            public uint m_Frame;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<PathfindReprocessRequest> pathfindReprocessRequestArray = chunk.GetNativeArray(ref m_PathfindReprocessRequestType);
                NativeArray<PathOwner> pathOwnerArray = chunk.GetNativeArray(ref m_PathOwnerType);
                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entityArray[i];
                    var pathfindReprocessRequest = pathfindReprocessRequestArray[i];
                    var pathOwner = pathOwnerArray[i];

                    if (m_Frame < pathfindReprocessRequest.m_Frame)
                    {
                        continue;
                    }

                    pathOwner.m_State |= PathFlags.Obsolete;
                    pathOwnerArray[i] = pathOwner;

                    m_EntityCommandBuffer.RemoveComponent<PathfindReprocessRequest>(unfilteredChunkIndex, entity);
                }
            }
        }

        private JobHandle ScheduleObsoleteMarkJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer)
        {
            JobHandle deps = dependsOn;
            deps = new ObsoleteMarkJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_PathfindReprocessRequestType = SystemAPI.GetComponentTypeHandle<PathfindReprocessRequest>(true),
                m_PathOwnerType = SystemAPI.GetComponentTypeHandle<PathOwner>(false),
                m_EntityCommandBuffer = commandBuffer.AsParallelWriter(),
                m_Frame = m_SimulationSystem.frameIndex,
            }.ScheduleParallel(m_NeedReprocessQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
