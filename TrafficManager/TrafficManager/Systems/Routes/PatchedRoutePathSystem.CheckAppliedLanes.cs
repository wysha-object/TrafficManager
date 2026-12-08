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
        private struct CheckAppliedLanesJob : IJobChunk
        {
            [ReadOnly]
            public ComponentTypeHandle<Game.Net.CarLane> m_CarLaneType;

            [ReadOnly]
            public ComponentTypeHandle<Game.Net.TrackLane> m_TrackLaneType;

            [ReadOnly]
            public ComponentTypeHandle<Game.Net.PedestrianLane> m_PedestrianLaneType;

            [ReadOnly]
            public ComponentTypeHandle<PrefabRef> m_PrefabRefType;

            [ReadOnly]
            public ComponentLookup<CarLaneData> m_CarLaneData;

            [ReadOnly]
            public ComponentLookup<TrackLaneData> m_TrackLaneData;

            public NativeParallelHashSet<RoutePathSystem.RoutePathType> m_PathTypeSet;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                if (chunk.Has(ref m_CarLaneType))
                {
                    NativeArray<PrefabRef> nativeArray = chunk.GetNativeArray(ref m_PrefabRefType);
                    for (int i = 0; i < nativeArray.Length; i++)
                    {
                        PrefabRef prefabRef = nativeArray[i];
                        CarLaneData carLaneData = m_CarLaneData[prefabRef.m_Prefab];
                        if ((carLaneData.m_RoadTypes & RoadTypes.Car) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Road, m_RoadType = RoadTypes.Car });
                        }
                        if ((carLaneData.m_RoadTypes & RoadTypes.Watercraft) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Road, m_RoadType = RoadTypes.Watercraft });
                        }
                        if ((carLaneData.m_RoadTypes & RoadTypes.Helicopter) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Road, m_RoadType = RoadTypes.Helicopter });
                        }
                        if ((carLaneData.m_RoadTypes & RoadTypes.Airplane) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Road, m_RoadType = RoadTypes.Airplane });
                        }
                    }
                }
                if (chunk.Has(ref m_TrackLaneType))
                {
                    NativeArray<PrefabRef> nativeArray2 = chunk.GetNativeArray(ref m_PrefabRefType);
                    for (int j = 0; j < nativeArray2.Length; j++)
                    {
                        PrefabRef prefabRef2 = nativeArray2[j];
                        TrackLaneData trackLaneData = m_TrackLaneData[prefabRef2.m_Prefab];
                        if ((trackLaneData.m_TrackTypes & TrackTypes.Train) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Track, m_TrackType = TrackTypes.Train });
                        }
                        if ((trackLaneData.m_TrackTypes & TrackTypes.Tram) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Track, m_TrackType = TrackTypes.Tram });
                        }
                        if ((trackLaneData.m_TrackTypes & TrackTypes.Subway) != 0)
                        {
                            m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Track, m_TrackType = TrackTypes.Subway });
                        }
                    }
                }
                if (chunk.Has(ref m_PedestrianLaneType))
                {
                    m_PathTypeSet.Add(new RoutePathSystem.RoutePathType { m_ConnectionType = RouteConnectionType.Pedestrian });
                }
            }

            void IJobChunk.Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                Execute(in chunk, unfilteredChunkIndex, useEnabledMask, in chunkEnabledMask);
            }
        }

        private JobHandle ScheduleCheckRoutePathsJob(in JobHandle dependsOn, NativeParallelHashSet<RoutePathSystem.RoutePathType> pathTypeSet)
        {
            JobHandle deps = dependsOn;
            deps = new CheckAppliedLanesJob
            {
                m_CarLaneType = SystemAPI.GetComponentTypeHandle<Game.Net.CarLane>(true),
                m_TrackLaneType = SystemAPI.GetComponentTypeHandle<Game.Net.TrackLane>(true),
                m_PedestrianLaneType = SystemAPI.GetComponentTypeHandle<Game.Net.PedestrianLane>(true),
                m_PrefabRefType = SystemAPI.GetComponentTypeHandle<PrefabRef>(true),
                m_CarLaneData = SystemAPI.GetComponentLookup<CarLaneData>(true),
                m_TrackLaneData = SystemAPI.GetComponentLookup<TrackLaneData>(true),
                m_PathTypeSet = pathTypeSet,
            }.Schedule(m_AppliedLaneQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
