using System;
using System.Runtime.CompilerServices;
using Colossal.Entities;
using Colossal.Serialization.Entities;
using Game;
using Game.Buildings;
using Game.Common;
using Game.Net;
using Game.Pathfind;
using Game.Prefabs;
using Game.Routes;
using Game.Tools;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Internal;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Routes
{
    public partial class PatchedRoutePathSystem : GameSystemBase, IDefaultSerializable, ISerializable
    {
        [BurstCompile]
        private struct CheckRoutePathsJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public BufferTypeHandle<PathElement> m_PathElementType;

            [ReadOnly]
            public ComponentLookup<Deleted> m_DeletedData;

            public NativeQueue<Entity>.ParallelWriter m_UpdateQueue;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> nativeArray = chunk.GetNativeArray(m_EntityType);
                BufferAccessor<PathElement> bufferAccessor = chunk.GetBufferAccessor(ref m_PathElementType);
                for (int i = 0; i < bufferAccessor.Length; i++)
                {
                    DynamicBuffer<PathElement> dynamicBuffer = bufferAccessor[i];
                    for (int j = 0; j < dynamicBuffer.Length; j++)
                    {
                        if (m_DeletedData.HasComponent(dynamicBuffer[j].m_Target))
                        {
                            m_UpdateQueue.Enqueue(nativeArray[i]);
                            break;
                        }
                    }
                }
            }

            void IJobChunk.Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                Execute(in chunk, unfilteredChunkIndex, useEnabledMask, in chunkEnabledMask);
            }
        }

        private JobHandle ScheduleCheckRoutePathsJob(in JobHandle dependsOn, NativeQueue<Entity> nativeQueue)
        {
            JobHandle deps = dependsOn;
            deps = new CheckRoutePathsJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_PathElementType = SystemAPI.GetBufferTypeHandle<PathElement>(true),
                m_DeletedData = SystemAPI.GetComponentLookup<Deleted>(true),
                m_UpdateQueue = nativeQueue.AsParallelWriter(),
            }.Schedule(m_SegmentQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
