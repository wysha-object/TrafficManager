using Game.Net;
using Unity.Collections;
using Unity.Entities;

namespace TrafficManager.Utils
{
    public partial class PhaseGenerateUtils
    {
        public static void SetupSplitPhasing(
            bool leftHandTraffic,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            DynamicBuffer<SubLane> subLanes,
            out int groupCount,
            ref TrafficLights trafficLights,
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
            groupCount = 0;

            foreach (var subLane in subLanes)
            {
                if (!laneSignalLookup.TryGetComponent(subLane.m_SubLane, out var laneSignal))
                {
                    continue;
                }
                laneSignal.m_GroupMask = 0;
                laneSignalLookup[subLane.m_SubLane] = laneSignal;
            }

            for (int i = 0; i < subLanes.Length; i++)
            {
                Entity subLane = subLanes[i].m_SubLane;
                if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                {
                    continue;
                }
                laneSignal.m_GroupMask = 0;
                laneSignalLookup[subLane] = laneSignal;
            }

            // Set up car lanes
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edge = connectedEdges[i].m_Edge;
                bool modified = false;
                for (int j = 0; j < subLanes.Length; j++)
                {
                    Entity subLane = subLanes[j].m_SubLane;
                    if (laneConnectionMap[subLane].m_SourceEdge != edge)
                    {
                        continue;
                    }
                    if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal))
                    {
                        continue;
                    }
                    if (!carLaneLookup.HasComponent(laneConnectionMap[subLane].m_SourceSubLane))
                    {
                        continue;
                    }
                    laneSignal.m_GroupMask |= (ushort)(1 << groupCount);
                    laneSignalLookup[subLane] = laneSignal;
                    modified = true;
                }
                if (modified)
                {
                    groupCount++;
                }
            }

            // Set up track lanes
            for (int i = 0; i < connectedEdges.Length; i++)
            {
                Entity edge = connectedEdges[i].m_Edge;
                bool modified = false;
                for (int j = 0; j < subLanes.Length; j++)
                {
                    Entity subLane = subLanes[j].m_SubLane;
                    if (laneConnectionMap[subLane].m_SourceEdge != edge)
                    {
                        continue;
                    }
                    if (!laneSignalLookup.TryGetComponent(subLane, out var laneSignal) || !trackLaneLookup.HasComponent(subLane))
                    {
                        continue;
                    }
                    if (carLaneLookup.HasComponent(laneConnectionMap[subLane].m_SourceSubLane))
                    {
                        continue;
                    }
                    laneSignal.m_GroupMask |= (ushort)(1 << groupCount);
                    laneSignalLookup[subLane] = laneSignal;
                    modified = true;
                }
                if (modified)
                {
                    groupCount++;
                }
            }

            SetupNonOverlapLanes(subLanes, groupCount, laneConnectionMap, carLaneLookup, trackLaneLookup, laneSignalLookup, laneOverlapLookup);
            SetupMasterLanes(subLanes, masterLaneLookup, laneSignalLookup);
            RemoveDuplicateGroups(subLanes, ref groupCount, laneSignalLookup);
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
    }
}
