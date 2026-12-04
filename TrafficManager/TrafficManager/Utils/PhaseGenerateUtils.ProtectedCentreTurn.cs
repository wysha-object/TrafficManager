using Game.Net;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace TrafficManager.Utils
{
    public partial class PhaseGenerateUtils
    {
        public static void SetupProtectedCentreTurn(
            bool leftHandTraffic,
            Entity node,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            DynamicBuffer<SubLane> subLanes,
            out int groupCount,
            ref TrafficLights trafficLights,
            ComponentLookup<Edge> edgeLookup,
            ComponentLookup<EdgeGeometry> edgeGeometryLookup,
            ComponentLookup<Lane> laneLookup,
            ComponentLookup<MasterLane> masterLaneLookup,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
            ComponentLookup<PedestrianLane> pedestrianLaneLookup,
            ComponentLookup<LaneSignal> laneSignalLookup,
            BufferLookup<LaneOverlap> laneOverlapLookup,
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
            groupCount = 4;

            foreach (var subLane in subLanes)
            {
                if (!laneSignalLookup.TryGetComponent(subLane.m_SubLane, out var laneSignal))
                {
                    continue;
                }
                laneSignal.m_GroupMask = 0;
                laneSignalLookup[subLane.m_SubLane] = laneSignal;
            }

            foreach (var subLane in subLanes)
            {
                if (
                    !laneSignalLookup.TryGetComponent(subLane.m_SubLane, out var laneSignal)
                    || (!carLaneLookup.HasComponent(subLane.m_SubLane) && !trackLaneLookup.HasComponent(subLane.m_SubLane))
                )
                {
                    continue;
                }

                var laneConnection = laneConnectionMap[subLane.m_SubLane];
                if (laneConnection.m_SourceEdge == Entity.Null || laneConnection.m_DestEdge == Entity.Null)
                {
                    continue;
                }
                int sourceIndex = 0;
                for (int j = 0; j < sourceEdgeList.Length; j++)
                {
                    if (sourceEdgeList[j].m_Edge == laneConnection.m_SourceEdge)
                    {
                        sourceIndex = j;
                        break;
                    }
                }
                int destIndex = 0;
                for (int j = 0; j < destEdgeList.Length; j++)
                {
                    if (destEdgeList[j].m_Edge == laneConnection.m_DestEdge)
                    {
                        destIndex = j;
                        break;
                    }
                }

                bool first = sourceIndex == 0 || sourceIndex == 2;
                if (IsProtectedCentreTurnKerbsideTurn(leftHandTraffic, edgeArray, sourceEdgeList, destEdgeList, sourceIndex, destIndex))
                {
                    if (first)
                    {
                        laneSignal.m_GroupMask |= 1 << 0;
                        laneSignal.m_GroupMask |= 1 << 1;
                    }
                    else
                    {
                        laneSignal.m_GroupMask |= 1 << 2;
                        laneSignal.m_GroupMask |= 1 << 3;
                    }
                }
                else if (destIndex == ProtectedCentreTurnGetStraightEdgeIndex(sourceEdgeList, destEdgeList, sourceIndex))
                {
                    if (first)
                    {
                        laneSignal.m_GroupMask |= 1 << 0;
                    }
                    else
                    {
                        laneSignal.m_GroupMask |= 1 << 2;
                    }
                }
                else
                {
                    if (first)
                    {
                        laneSignal.m_GroupMask |= 1 << 1;
                    }
                    else
                    {
                        laneSignal.m_GroupMask |= 1 << 3;
                    }
                }
                laneSignalLookup[subLane.m_SubLane] = laneSignal;
            }

            SetupNonOverlapLanes(subLanes, groupCount, laneConnectionMap, carLaneLookup, trackLaneLookup, laneSignalLookup, laneOverlapLookup);
            SetupMasterLanes(subLanes, masterLaneLookup, laneSignalLookup);
            SetupPedestrianLanes(
                leftHandTraffic,
                subLanes,
                groupCount,
                laneConnectionMap,
                carLaneLookup,
                trackLaneLookup,
                pedestrianLaneLookup,
                laneSignalLookup,
                laneOverlapLookup
            );
            CheckPedestrianLanes(subLanes, ref groupCount, laneSignalLookup, pedestrianLaneLookup);
            UpdateLaneSignal(subLanes, ref trafficLights, carLaneLookup, laneSignalLookup);
        }

        private static int ProtectedCentreTurnGetStraightEdgeIndex(NativeList<NodeUtils.EdgeInfo> sourceEdgeList, NativeList<NodeUtils.EdgeInfo> destEdgeList, int sourceIndex)
        {
            if (destEdgeList.Length == 4)
            {
                return (sourceIndex + 2) % destEdgeList.Length;
            }

            var sourceEdge = sourceEdgeList[sourceIndex];
            float straightAngle = (sourceEdge.m_Angle + Mathf.PI) % (2 * Mathf.PI);

            var minAngleDiff = float.MaxValue;
            int rs = 0;
            for (int i = 0; i < destEdgeList.Length; i++)
            {
                float angleDiff = math.min(math.abs(destEdgeList[i].m_Angle - straightAngle), 2 * Mathf.PI - math.abs(destEdgeList[i].m_Angle - straightAngle));
                if (angleDiff < minAngleDiff)
                {
                    minAngleDiff = angleDiff;
                    rs = i;
                }
            }
            return rs;
        }

        private static bool IsProtectedCentreTurnKerbsideTurn(
            bool leftHandTraffic,
            NativeArray<NodeUtils.EdgeInfo> edgeArray,
            NativeList<NodeUtils.EdgeInfo> sourceEdgeList,
            NativeList<NodeUtils.EdgeInfo> destEdgeList,
            int sourceIndex,
            int destIndex
        )
        {
            int edgeArraySourceIndex = 0;
            int edgeArrayDestIndex = 0;
            for (int i = 0; i < edgeArray.Length; i++)
            {
                if (edgeArray[i].m_Edge.Equals(sourceEdgeList[sourceIndex].m_Edge))
                {
                    edgeArraySourceIndex = i;
                }
                if (edgeArray[i].m_Edge.Equals(destEdgeList[destIndex].m_Edge))
                {
                    edgeArrayDestIndex = i;
                }
            }

            return leftHandTraffic
                ? edgeArrayDestIndex == (edgeArraySourceIndex + 1) % edgeArray.Length
                : edgeArrayDestIndex == (edgeArraySourceIndex - 1 + edgeArray.Length) % edgeArray.Length;
        }
    }
}
