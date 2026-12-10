using Game.Net;
using TrafficManager.Components;
using Unity.Collections;
using Unity.Entities;

namespace TrafficManager.Utils
{
    public partial class PhaseGenerateUtils
    {
        public static void SetupCustomPhases(
            TrafficLights trafficLights,
            DynamicBuffer<ConnectedEdge> connectedEdges,
            DynamicBuffer<SubLane> subLanes,
            DynamicBuffer<NodeEdgeGroupMasks> nodeEdgeGroupMasksBuffer,
            DynamicBuffer<NodeSubLaneGroupMasks> nodeSubLaneGroupMasksBuffer,
            ComponentLookup<Lane> laneLookup,
            ComponentLookup<MasterLane> masterLaneLookup,
            ComponentLookup<CarLane> carLaneLookup,
            ComponentLookup<TrackLane> trackLaneLookup,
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

            foreach (var subLane in subLanes)
            {
                if (!laneSignalLookup.TryGetComponent(subLane.m_SubLane, out var laneSignal))
                {
                    continue;
                }
                var isPedestrianLane = pedestrianLaneLookup.TryGetComponent(subLane.m_SubLane, out var pedestrianLane);
                var laneConnection = NodeUtils.GetFullLaneConnection(subLane.m_SubLane, laneConnectionMap);
                var sourceEdge = laneConnection.m_SourceEdge;
                var sourceSubLane = laneConnection.m_SourceSubLane;
                if (isPedestrianLane && (pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) != PedestrianLaneFlags.Crosswalk)
                {
                    continue;
                }
                if (isPedestrianLane)
                {
                    if (sourceEdge == Entity.Null)
                    {
                        sourceEdge = laneConnection.m_DestEdge;
                    }
                    sourceSubLane = subLane.m_SubLane;
                }

                laneSignal.m_GroupMask = 0xff;
                foreach (var nodeEdgeGroupMasks in nodeEdgeGroupMasksBuffer)
                {
                    if (nodeEdgeGroupMasks.m_Edge != sourceEdge)
                    {
                        continue;
                    }
                    if ((nodeEdgeGroupMasks.m_Options & NodeEdgeGroupMasks.Options.PerLane) != 0)
                    {
                        foreach (var nodeSubLaneGroupMasks in nodeSubLaneGroupMasksBuffer)
                        {
                            if (nodeSubLaneGroupMasks.m_SubLane != sourceSubLane)
                            {
                                continue;
                            }
                            if (carLaneLookup.TryGetComponent(subLane.m_SubLane, out var carLane))
                            {
                                if ((carLane.m_Flags & CarLaneFlags.TurnLeft) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Car.m_Left.m_GroupMask;
                                }
                                else if ((carLane.m_Flags & CarLaneFlags.TurnRight) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Car.m_Right.m_GroupMask;
                                }
                                else if ((carLane.m_Flags & CarLaneFlags.UTurnLeft) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Car.m_UTurnLeft.m_GroupMask;
                                }
                                else if ((carLane.m_Flags & CarLaneFlags.UTurnRight) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Car.m_UTurnRight.m_GroupMask;
                                }
                                else
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Car.m_Straight.m_GroupMask;
                                }
                            }
                            if (trackLaneLookup.TryGetComponent(subLane.m_SubLane, out var trackLane))
                            {
                                if ((trackLane.m_Flags & TrackLaneFlags.TurnLeft) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Track.m_Left.m_GroupMask;
                                }
                                else if ((trackLane.m_Flags & TrackLaneFlags.TurnRight) != 0)
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Track.m_Right.m_GroupMask;
                                }
                                else
                                {
                                    laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Track.m_Straight.m_GroupMask;
                                }
                            }
                            if (isPedestrianLane)
                            {
                                laneSignal.m_GroupMask = nodeSubLaneGroupMasks.m_GroupMasks.m_Pedestrian.m_GroupMask;
                            }
                            break;
                        }
                    }
                    else
                    {
                        if (carLaneLookup.TryGetComponent(subLane.m_SubLane, out var carLane))
                        {
                            if ((carLane.m_Flags & CarLaneFlags.TurnLeft) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Car.m_Left.m_GroupMask;
                            }
                            else if ((carLane.m_Flags & CarLaneFlags.TurnRight) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Car.m_Right.m_GroupMask;
                            }
                            else if ((carLane.m_Flags & CarLaneFlags.UTurnLeft) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Car.m_UTurnLeft.m_GroupMask;
                            }
                            else if ((carLane.m_Flags & CarLaneFlags.UTurnRight) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Car.m_UTurnRight.m_GroupMask;
                            }
                            else
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Car.m_Straight.m_GroupMask;
                            }
                        }
                        if (trackLaneLookup.TryGetComponent(subLane.m_SubLane, out var trackLane))
                        {
                            if ((trackLane.m_Flags & TrackLaneFlags.TurnLeft) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Track.m_Left.m_GroupMask;
                            }
                            else if ((trackLane.m_Flags & TrackLaneFlags.TurnRight) != 0)
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Track.m_Right.m_GroupMask;
                            }
                            else
                            {
                                laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Track.m_Straight.m_GroupMask;
                            }
                        }
                        if (isPedestrianLane)
                        {
                            laneSignal.m_GroupMask = nodeEdgeGroupMasks.m_GroupMasks.m_Pedestrian.m_GroupMask;
                        }
                    }
                    break;
                }
                laneSignalLookup[subLane.m_SubLane] = laneSignal;
            }

            SetupMasterLanes(subLanes, masterLaneLookup, laneSignalLookup);
            UpdateLaneSignal(subLanes, ref trafficLights, carLaneLookup, laneSignalLookup);
        }
    }
}
