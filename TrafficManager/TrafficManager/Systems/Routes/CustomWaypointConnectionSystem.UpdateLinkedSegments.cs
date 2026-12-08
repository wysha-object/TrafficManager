using Game;
using Game.Common;
using Game.Routes;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Routes
{
    public partial class CustomWaypointConnectionSystem : GameSystemBase
    {
        [BurstCompile]
        private struct UpdateLinkedSegmentsJob : IJobChunk
        {
            [ReadOnly]
            public ComponentTypeHandle<Waypoint> m_WaypointType;

            [ReadOnly]
            public ComponentTypeHandle<Owner> m_OwnerType;

            [ReadOnly]
            public ComponentLookup<Waypoint> m_Waypoints;

            [ReadOnly]
            public ComponentLookup<Game.Routes.Segment> m_Segments;

            [ReadOnly]
            public ComponentLookup<CustomWaypoint> m_CustomWaypoints;

            [ReadOnly]
            public ComponentLookup<Updated> m_Updated;

            [ReadOnly]
            public ComponentLookup<Deleted> m_Deleted;

            [ReadOnly]
            public ComponentLookup<Temp> m_Temp;

            [ReadOnly]
            public ComponentLookup<LivePath> m_LivePath;

            [ReadOnly]
            public ComponentLookup<VerifiedPath> m_VerifiedPath;

            [ReadOnly]
            public BufferLookup<RouteWaypoint> m_RouteWaypoints;

            [ReadOnly]
            public BufferLookup<RouteSegment> m_RouteSegments;

            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Waypoint> waypoints = chunk.GetNativeArray(ref m_WaypointType);
                NativeArray<Owner> owners = chunk.GetNativeArray(ref m_OwnerType);
                var enumerator = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (enumerator.NextEntityIndex(out int i))
                {
                    Entity route = owners[i].m_Owner;
                    if (
                        !m_RouteWaypoints.TryGetBuffer(route, out var routeWaypoints)
                        || (uint)waypoints[i].m_Index >= (uint)routeWaypoints.Length
                        || !m_RouteSegments.TryGetBuffer(route, out var routeSegments)
                    )
                    {
                        continue;
                    }

                    int leaderIndex = WaypointUtils.GetLeaderIndex(routeWaypoints, waypoints[i].m_Index, out int linkedCount, m_CustomWaypoints);
                    int startIndex = leaderIndex;
                    int updateCount = linkedCount;
                    if (linkedCount < routeWaypoints.Length)
                    {
                        int previousIndex = (leaderIndex + routeWaypoints.Length - 1) % routeWaypoints.Length;
                        startIndex = WaypointUtils.GetLeaderIndex(routeWaypoints, previousIndex, out int previousLinkedCount, m_CustomWaypoints);
                        if (linkedCount == 1 && previousLinkedCount == 1)
                        {
                            continue;
                        }
                        updateCount += previousLinkedCount;
                    }
                    else if (linkedCount == 1)
                    {
                        continue;
                    }

                    for (int j = 0; j < updateCount; j++)
                    {
                        int index = (startIndex + j) % routeWaypoints.Length;
                        Entity waypoint = routeWaypoints[index].m_Waypoint;
                        if (m_Waypoints.HasComponent(waypoint) && !m_Updated.HasComponent(waypoint) && !m_Deleted.HasComponent(waypoint) && !m_Temp.HasComponent(waypoint))
                        {
                            m_CommandBuffer.AddComponent<Updated>(unfilteredChunkIndex, waypoint);
                        }

                        if (index >= routeSegments.Length)
                        {
                            continue;
                        }

                        Entity segment = routeSegments[index].m_Segment;
                        if (
                            m_Segments.HasComponent(segment)
                            && !m_Updated.HasComponent(segment)
                            && !m_Deleted.HasComponent(segment)
                            && !m_Temp.HasComponent(segment)
                            && !m_LivePath.HasComponent(segment)
                            && !m_VerifiedPath.HasComponent(segment)
                        )
                        {
                            m_CommandBuffer.AddComponent<Updated>(unfilteredChunkIndex, segment);
                        }
                    }
                }
            }
        }

        private JobHandle ScheduleUpdateLinkedSegmentsJob(EntityCommandBuffer commandBuffer)
        {
            return new UpdateLinkedSegmentsJob
            {
                m_WaypointType = SystemAPI.GetComponentTypeHandle<Waypoint>(true),
                m_OwnerType = SystemAPI.GetComponentTypeHandle<Owner>(true),
                m_Waypoints = SystemAPI.GetComponentLookup<Waypoint>(true),
                m_Segments = SystemAPI.GetComponentLookup<Game.Routes.Segment>(true),
                m_CustomWaypoints = SystemAPI.GetComponentLookup<CustomWaypoint>(true),
                m_Updated = SystemAPI.GetComponentLookup<Updated>(true),
                m_Deleted = SystemAPI.GetComponentLookup<Deleted>(true),
                m_Temp = SystemAPI.GetComponentLookup<Temp>(true),
                m_LivePath = SystemAPI.GetComponentLookup<LivePath>(true),
                m_VerifiedPath = SystemAPI.GetComponentLookup<VerifiedPath>(true),
                m_RouteWaypoints = SystemAPI.GetBufferLookup<RouteWaypoint>(true),
                m_RouteSegments = SystemAPI.GetBufferLookup<RouteSegment>(true),
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
            }.ScheduleParallel(m_UpdatedWaypointQuery, Dependency);
        }
    }
}
