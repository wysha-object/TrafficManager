using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Pathfind;
using Game.Prefabs;
using Game.Routes;
using TrafficManager.Components;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Pathfind
{
    public partial class PatchedRoutesModifiedSystem : GameSystemBase
    {
        [BurstCompile]
        private struct RemovePathEdgeJob : IJob
        {
            [ReadOnly]
            public NativeList<ArchetypeChunk> m_Chunks;

            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public BufferTypeHandle<ExtraSegmentRef> m_ExtraSegmentRefType;

            public NativeList<DeleteActionData> m_DeleteActionDataList;

            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            public void Execute()
            {
                for (int i = 0; i < m_Chunks.Length; i++)
                {
                    NativeArray<Entity> nativeArray = m_Chunks[i].GetNativeArray(m_EntityType);
                    BufferAccessor<ExtraSegmentRef> extraSegmentAccessor = m_Chunks[i].GetBufferAccessor(ref m_ExtraSegmentRefType);
                    for (int j = 0; j < nativeArray.Length; j++)
                    {
                        DeleteActionData value = new DeleteActionData { m_Owner = nativeArray[j] };
                        m_DeleteActionDataList.Add(value);
                        if (extraSegmentAccessor.Length != 0)
                        {
                            DynamicBuffer<ExtraSegmentRef> extraSegmentBuffer = extraSegmentAccessor[j];
                            for (int k = 0; k < extraSegmentBuffer.Length; k++)
                            {
                                DeleteActionData value2 = new DeleteActionData { m_Owner = extraSegmentBuffer[k].m_CustomSegment };
                                m_CommandBuffer.DestroyEntity(k, extraSegmentBuffer[k].m_CustomSegment);
                                m_DeleteActionDataList.Add(value2);
                            }
                        }
                    }
                }
            }
        }

        private JobHandle ScheduleRemovePathEdgeJob(
            in JobHandle dependsOn,
            NativeList<ArchetypeChunk> chunks,
            NativeList<DeleteActionData> deleteActionDataList,
            EntityCommandBuffer commandBuffer
        )
        {
            JobHandle deps = dependsOn;
            deps = new RemovePathEdgeJob
            {
                m_Chunks = chunks,
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_DeleteActionDataList = deleteActionDataList,
                m_ExtraSegmentRefType = SystemAPI.GetBufferTypeHandle<ExtraSegmentRef>(true),
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
            }.Schedule(JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
