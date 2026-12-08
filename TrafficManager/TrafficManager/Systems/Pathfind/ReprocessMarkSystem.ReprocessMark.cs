using System.Threading;
using Game.Common;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class ReprocessMarkSystem
    {
        [BurstCompile]
        private struct ReprocessMarkJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<Target> m_TargetType;

            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            public uint m_Frame;

            [NativeDisableParallelForRestriction]
            public NativeArray<int> m_RequestCount;

            public unsafe void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<Target> targetArray = chunk.GetNativeArray(ref m_TargetType);
                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entityArray[i];
                    var target = targetArray[i];

                    int minIndex = 0;
                    int minValue = int.MaxValue;
                    for (int j = 0; j < m_RequestCount.Length; j++)
                    {
                        if (m_RequestCount[j] < minValue)
                        {
                            minIndex = j;
                            minValue = m_RequestCount[j];
                        }
                    }
                    Interlocked.Increment(ref ((int*)NativeArrayUnsafeUtility.GetUnsafePtr(m_RequestCount))[minIndex]);

                    m_CommandBuffer.AddComponent(unfilteredChunkIndex, entity, new PathfindReprocessRequest { m_Frame = (uint)(m_Frame + minIndex) });
                }
            }
        }

        private JobHandle ScheduleReprocessMarkJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer)
        {
            JobHandle deps = dependsOn;
            var requestCount = new NativeArray<int>(1024, Allocator.TempJob);
            deps = new ReprocessMarkJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_TargetType = SystemAPI.GetComponentTypeHandle<Target>(true),
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
                m_Frame = m_SimulationSystem.frameIndex,
                m_RequestCount = requestCount,
            }.ScheduleParallel(m_NeedMarkEntityQuery, JobHandle.CombineDependencies(deps, Dependency));
            requestCount.Dispose(deps);
            return deps;
        }
    }
}
