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
        private struct CheckSegmentRoutesJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<Owner> m_OwnerType;

            [ReadOnly]
            public ComponentLookup<PrefabRef> m_PrefabRefData;

            [ReadOnly]
            public ComponentLookup<RouteConnectionData> m_RouteConnectionData;

            [ReadOnly]
            public NativeParallelHashSet<RoutePathSystem.RoutePathType> m_PathTypeSet;

            public NativeQueue<Entity>.ParallelWriter m_UpdateQueue;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> nativeArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<Owner> nativeArray2 = chunk.GetNativeArray(ref m_OwnerType);
                for (int i = 0; i < nativeArray2.Length; i++)
                {
                    Owner owner = nativeArray2[i];
                    PrefabRef prefabRef = m_PrefabRefData[owner.m_Owner];
                    if (m_RouteConnectionData.TryGetComponent(prefabRef.m_Prefab, out var componentData))
                    {
                        RoutePathSystem.RoutePathType item = new RoutePathSystem.RoutePathType
                        {
                            m_ConnectionType = componentData.m_RouteConnectionType,
                            m_RoadType = componentData.m_RouteRoadType,
                            m_TrackType = componentData.m_RouteTrackType,
                        };
                        if (m_PathTypeSet.Contains(item))
                        {
                            m_UpdateQueue.Enqueue(nativeArray[i]);
                        }
                    }
                }
            }

            void IJobChunk.Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                Execute(in chunk, unfilteredChunkIndex, useEnabledMask, in chunkEnabledMask);
            }
        }

        private JobHandle ScheduleCheckSegmentRoutesJob(in JobHandle dependsOn, NativeParallelHashSet<RoutePathSystem.RoutePathType> pathTypeSet, NativeQueue<Entity> nativeQueue)
        {
            JobHandle deps = dependsOn;
            deps = new CheckSegmentRoutesJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_OwnerType = SystemAPI.GetComponentTypeHandle<Owner>(true),
                m_PrefabRefData = SystemAPI.GetComponentLookup<PrefabRef>(true),
                m_RouteConnectionData = SystemAPI.GetComponentLookup<RouteConnectionData>(true),
                m_PathTypeSet = pathTypeSet,
                m_UpdateQueue = nativeQueue.AsParallelWriter(),
            }.Schedule(m_SegmentQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
