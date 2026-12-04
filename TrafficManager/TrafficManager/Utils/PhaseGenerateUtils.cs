using System.Linq;
using Game.Net;
using Game.Simulation;
using TrafficManager.Components;
using TrafficManager.Systems.Simulation;
using Unity.Collections;
using Unity.Entities;

namespace TrafficManager.Utils
{
    public static partial class PhaseGenerateUtils
    {
        public static void GetEdgeCount(
            Entity node,
            out int sourceEdgeCount,
            out int destEdgeCount,
            ComponentLookup<Edge> edgeLookup,
            ComponentLookup<EdgeGeometry> edgeGeometryLookup,
            DynamicBuffer<SubLane> subLanes,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            ComponentLookup<Lane> laneLookup,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<SubLane> subLaneLookup
        )
        {
            NativeArray<NodeUtils.EdgeInfo> edgeArray = NodeUtils.GetNodeEdgeArray(Allocator.Temp, node, connectedEdges, edgeLookup, edgeGeometryLookup);
            GetEdges(
                Allocator.Temp,
                edgeArray,
                out var sourceEdgeList,
                out var destEdgeList,
                subLanes,
                connectedEdges,
                laneLookup,
                carLaneLookup,
                trackLaneLookup,
                laneSignalLookup,
                subLaneLookup
            );
            sourceEdgeCount = sourceEdgeList.Length;
            destEdgeCount = destEdgeList.Length;
        }

        private static void GetEdges(
            Allocator allocator,
            NativeArray<NodeUtils.EdgeInfo> edgeArray,
            out NativeList<NodeUtils.EdgeInfo> sourceEdgeList,
            out NativeList<NodeUtils.EdgeInfo> destEdgeList,
            DynamicBuffer<SubLane> subLanes,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            ComponentLookup<Lane> laneLookup,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<SubLane> subLaneLookup
        )
        {
            NativeHashMap<Entity, NodeUtils.LaneConnectionInfo> laneConnectionMap = NodeUtils.GetLaneConnectionMap(
                Allocator.Temp,
                subLanes,
                connectedEdges,
                laneLookup,
                subLaneLookup
            );

            var sourceEdgeSet = new NativeHashSet<Entity>(0, Allocator.Temp);
            var destEdgeSet = new NativeHashSet<Entity>(0, Allocator.Temp);

            foreach (var subLane in subLanes)
            {
                if (!laneSignalLookup.HasComponent(subLane.m_SubLane) || (!carLaneLookup.HasComponent(subLane.m_SubLane) && !trackLaneLookup.HasComponent(subLane.m_SubLane)))
                {
                    continue;
                }
                var laneConnection = laneConnectionMap[subLane.m_SubLane];
                if (laneConnection.m_SourceEdge != Entity.Null)
                {
                    sourceEdgeSet.Add(laneConnection.m_SourceEdge);
                }
                if (laneConnection.m_DestEdge != Entity.Null)
                {
                    destEdgeSet.Add(laneConnection.m_DestEdge);
                }
            }

            sourceEdgeList = new NativeList<NodeUtils.EdgeInfo>(allocator);
            destEdgeList = new NativeList<NodeUtils.EdgeInfo>(allocator);

            foreach (var edgeInfo in edgeArray)
            {
                if (sourceEdgeSet.Contains(edgeInfo.m_Edge))
                {
                    sourceEdgeList.Add(edgeInfo);
                }
                if (destEdgeSet.Contains(edgeInfo.m_Edge))
                {
                    destEdgeList.Add(edgeInfo);
                }
            }
        }

        public static void AddExclusivePedestrianPhase(
            DynamicBuffer<SubLane> subLanes,
            ref int groupCount,
            ref TrafficLights trafficLights,
            ComponentLookup<PedestrianLane> pedestrianLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup
        )
        {
            ushort pedestrianGroupMask = ushort.MaxValue;
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                if (pedestrianLaneLookup.HasComponent(subLane))
                {
                    pedestrianGroupMask &= laneSignal.m_GroupMask;
                }
                else
                {
                    pedestrianGroupMask &= (ushort)~laneSignal.m_GroupMask;
                }
            }

            if (pedestrianGroupMask == 0)
            {
                pedestrianGroupMask = (ushort)(1 << groupCount);
                groupCount++;
            }

            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                if (!pedestrianLaneLookup.HasComponent(subLane))
                {
                    continue;
                }
                laneSignal.m_GroupMask = pedestrianGroupMask;
                TrafficLightSystem.UpdateLaneSignal(trafficLights, ref laneSignal);
                laneSignalLookup[subLane] = laneSignal;
            }
        }

        public static void AddAlwaysGreenKerbsideTurn(
            bool leftHandTraffic,
            Entity node,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            DynamicBuffer<SubLane> subLanes,
            ref int groupCount,
            ref TrafficLights trafficLights,
            ComponentLookup<Edge> edgeLookup,
            ComponentLookup<EdgeGeometry> edgeGeometryLookup,
            ComponentLookup<Lane> laneLookup,
            ComponentLookup<PedestrianLane> pedestrianLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<SubLane> subLaneLookup
        )
        {
            NativeHashMap<Entity, NodeUtils.LaneConnectionInfo> laneConnectionMap = NodeUtils.GetLaneConnectionMap(
                Allocator.Temp,
                subLanes,
                connectedEdges,
                laneLookup,
                subLaneLookup
            );
            NativeArray<NodeUtils.EdgeInfo> edgeArray = NodeUtils.GetNodeEdgeArray(Allocator.Temp, node, connectedEdges, edgeLookup, edgeGeometryLookup);

            ushort pedestrianGroupMask = ushort.MaxValue;
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                if (pedestrianLaneLookup.HasComponent(subLane))
                {
                    pedestrianGroupMask &= laneSignal.m_GroupMask;
                }
                else
                {
                    pedestrianGroupMask &= (ushort)~laneSignal.m_GroupMask;
                }
            }

            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                var laneConnection = laneConnectionMap[subLane];
                if (laneConnection.m_SourceEdge == Entity.Null || laneConnection.m_DestEdge == Entity.Null)
                {
                    continue;
                }

                int sourceIndex = 0;
                for (int j = 0; j < edgeArray.Length; j++)
                {
                    if (edgeArray[j].m_Edge == laneConnection.m_SourceEdge)
                    {
                        sourceIndex = j;
                        break;
                    }
                }
                int destIndex = 0;
                for (int j = 0; j < edgeArray.Length; j++)
                {
                    if (edgeArray[j].m_Edge == laneConnection.m_DestEdge)
                    {
                        destIndex = j;
                        break;
                    }
                }

                if (!leftHandTraffic)
                {
                    if (!(destIndex == (sourceIndex + edgeArray.Length - 1) % edgeArray.Length))
                    {
                        continue;
                    }
                }
                else
                {
                    if (!(destIndex == (sourceIndex + 1) % edgeArray.Length))
                    {
                        continue;
                    }
                }

                ushort groupMask = (ushort)(~pedestrianGroupMask & ~laneSignal.m_GroupMask & ((1 << groupCount) - 1));
                laneSignal.m_GroupMask |= groupMask;

                TrafficLightSystem.UpdateLaneSignal(trafficLights, ref laneSignal);
                laneSignalLookup[subLane] = laneSignal;
            }
        }

        private static void SetupNonOverlapLanes(
            DynamicBuffer<SubLane> subLanes,
            int groupCount,
            NativeHashMap<Entity, NodeUtils.LaneConnectionInfo> laneConnectionMap,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<LaneOverlap> laneOverlapLookup
        )
        {
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                var laneConnection = laneConnectionMap[subLane];
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                if (!carLaneLookup.TryGetComponent(subLane, out var carLane) && !trackLaneLookup.HasComponent(subLane))
                {
                    continue;
                }
                if (!laneOverlapLookup.TryGetBuffer(subLane, out var laneOverlapBuffer) || laneOverlapBuffer.Length == 0)
                {
                    laneSignal.m_GroupMask |= (ushort)((1 << groupCount) - 1);
                }
                else
                {
                    ushort overlapGroupMask = 0;
                    foreach (var laneOverlap in laneOverlapBuffer)
                    {
                        Entity overlapSubLane = laneOverlap.m_Other;
                        var overlapLaneConnection = laneConnectionMap[overlapSubLane];
                        if (!laneSignalLookup.TryGetComponent(overlapSubLane, out var overlapLaneSignal))
                        {
                            continue;
                        }
                        if (laneConnection.m_SourceSubLane == overlapLaneConnection.m_SourceSubLane)
                        {
                            continue;
                        }
                        if (!carLaneLookup.TryGetComponent(overlapSubLane, out var overlapCarLane) && !trackLaneLookup.HasComponent(overlapSubLane))
                        {
                            continue;
                        }
                        overlapGroupMask |= overlapLaneSignal.m_GroupMask;
                    }
                    laneSignal.m_GroupMask |= (ushort)((~overlapGroupMask) & ((1 << groupCount) - 1));
                }
                laneSignalLookup[subLane] = laneSignal;
            }
        }

        private static void RemoveDuplicateGroups(DynamicBuffer<SubLane> subLanes, ref int groupCount, ComponentLookup<LaneSignal> laneSignalLookup)
        {
            NativeList<NativeList<int>> greenLanes = new(groupCount, Allocator.Temp);
            for (int i = 0; i < groupCount; i++)
            {
                greenLanes[i] = new(subLanes.Length, Allocator.Temp);
                for (int j = 0; j < subLanes.Length; j++)
                {
                    Entity subLane = subLanes[j].m_SubLane;
                    if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                    {
                        continue;
                    }
                    if ((laneSignal.m_GroupMask & (1 << i)) != 0)
                    {
                        greenLanes[i].Add(j);
                    }
                }
            }

            NativeHashSet<int> needRemove = new(groupCount, Allocator.Temp);
            for (int i = 0; i < groupCount; i++)
            {
                if (needRemove.Contains(i))
                {
                    continue;
                }
                for (int j = i + 1; j < groupCount; j++)
                {
                    if (needRemove.Contains(j))
                    {
                        continue;
                    }
                    if (greenLanes[i].Length <= greenLanes[j].Length)
                    {
                        bool allContains = true;
                        foreach (var item in greenLanes[i])
                        {
                            if (!greenLanes[j].Contains(item))
                            {
                                allContains = false;
                                break;
                            }
                        }
                        if (allContains)
                        {
                            needRemove.Add(i);
                            break;
                        }
                    }
                    else
                    {
                        bool allContains = true;
                        foreach (var item in greenLanes[j])
                        {
                            if (!greenLanes[i].Contains(item))
                            {
                                allContains = false;
                                break;
                            }
                        }
                        if (allContains)
                        {
                            needRemove.Add(j);
                        }
                    }
                }
            }
            foreach (var index in needRemove)
            {
                RemoveGroup(subLanes, index, laneSignalLookup);
                groupCount--;
            }
        }

        private static void RemoveGroup(DynamicBuffer<SubLane> subLanes, int index, ComponentLookup<LaneSignal> laneSignalLookup)
        {
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                ushort mask = (ushort)((1 << index) - 1);
                laneSignal.m_GroupMask = (ushort)(((laneSignal.m_GroupMask >> 1) & ~mask) | (laneSignal.m_GroupMask & mask));
                laneSignalLookup[subLane] = laneSignal;
            }
        }

        private static void SetupMasterLanes(DynamicBuffer<SubLane> subLanes, ComponentLookup<MasterLane> masterLaneLookup, ComponentLookup<LaneSignal> laneSignalLookup)
        {
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!masterLaneLookup.TryGetComponent(subLane, out MasterLane masterLane))
                {
                    continue;
                }
                if (!laneSignalLookup.TryGetComponent(subLane, out LaneSignal laneSignal))
                {
                    continue;
                }

                laneSignal.m_GroupMask = 0;
                for (int j = masterLane.m_MinIndex; j <= masterLane.m_MaxIndex; j++)
                {
                    Entity slaveSubLane = subLanes[j].m_SubLane;
                    if (!laneSignalLookup.TryGetComponent(slaveSubLane, out LaneSignal slaveLaneSignal))
                    {
                        continue;
                    }
                    laneSignal.m_GroupMask |= slaveLaneSignal.m_GroupMask;
                }

                laneSignalLookup[subLane] = laneSignal;
            }
        }

        private static void SetupPedestrianLanes(
            bool leftHandTraffic,
            DynamicBuffer<SubLane> subLanes,
            int groupCount,
            NativeHashMap<Entity, NodeUtils.LaneConnectionInfo> laneConnectionMap,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
            ComponentLookup<PedestrianLane> pedestrianLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<LaneOverlap> laneOverlapLookup
        )
        {
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal) || !pedestrianLaneLookup.TryGetComponent(subLane, out var pedestrianLane))
                {
                    continue;
                }
                if (!laneOverlapLookup.TryGetBuffer(subLane, out var laneOverlapBuffer) || laneOverlapBuffer.Length == 0)
                {
                    // Set all groups to green since there is no overlap
                    laneSignal.m_GroupMask |= (ushort)((1 << groupCount) - 1);
                }
                else
                {
                    ushort overlapGroupMask = 0;
                    var subLaneConnection = laneConnectionMap[subLane];
                    foreach (var laneOverlap in laneOverlapBuffer)
                    {
                        Entity overlapSubLane = laneOverlap.m_Other;
                        bool isCarLane = !carLaneLookup.TryGetComponent(overlapSubLane, out var overlapCarLane);
                        bool isTrackLane = !trackLaneLookup.TryGetComponent(overlapSubLane, out var overlapTrackLane);
                        if (!laneSignalLookup.TryGetComponent(overlapSubLane, out var overlapLaneSignal))
                        {
                            continue;
                        }
                        if (!isCarLane && !isTrackLane)
                        {
                            continue;
                        }
                        if ((overlapCarLane.m_Flags & (CarLaneFlags.UTurnLeft | CarLaneFlags.UTurnRight)) != 0)
                        {
                            continue;
                        }
                        if (!leftHandTraffic)
                        {
                            if ((overlapCarLane.m_Flags & CarLaneFlags.TurnRight) != 0 || (overlapTrackLane.m_Flags & TrackLaneFlags.TurnRight) != 0)
                            {
                                continue;
                            }
                        }
                        if (leftHandTraffic)
                        {
                            if ((overlapCarLane.m_Flags & CarLaneFlags.TurnLeft) != 0 || (overlapTrackLane.m_Flags & TrackLaneFlags.TurnLeft) != 0)
                            {
                                continue;
                            }
                        }
                        overlapGroupMask |= overlapLaneSignal.m_GroupMask;
                    }
                    laneSignal.m_GroupMask |= (ushort)((~overlapGroupMask) & ((1 << groupCount) - 1));
                }
                laneSignalLookup[subLane] = laneSignal;
            }
        }

        public static void CheckPedestrianLanes(
            DynamicBuffer<SubLane> subLanes,
            ref int groupCount,
            ComponentLookup<LaneSignal> laneSignalLookup,
            ComponentLookup<PedestrianLane> pedestrianLaneLookup
        )
        {
            bool needPedestrianPhase = false;
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal) || !pedestrianLaneLookup.HasComponent(subLane))
                {
                    continue;
                }
                if (laneSignal.m_GroupMask == 0)
                {
                    needPedestrianPhase = true;
                    break;
                }
            }
            if (needPedestrianPhase)
            {
                for (int i = 0; i < subLanes.Length; i++)
                {
                    Entity subLane = subLanes[i].m_SubLane;
                    if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal) || !pedestrianLaneLookup.HasComponent(subLane))
                    {
                        continue;
                    }
                    laneSignal.m_GroupMask |= (ushort)(1 << groupCount);
                    laneSignalLookup[subLane] = laneSignal;
                }
                groupCount++;
            }
        }

        private static void UpdateLaneSignal(
            DynamicBuffer<SubLane> subLanes,
            ref TrafficLights trafficLights,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup
        )
        {
            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                if (carLaneLookup.HasComponent(subLane))
                {
                    laneSignal.m_Flags |= LaneSignalFlags.CanExtend;
                }
                laneSignal.m_Default = 0;
                TrafficLightSystem.UpdateLaneSignal(trafficLights, ref laneSignal);
                laneSignalLookup[subLane] = laneSignal;
            }
        }
    }
}
