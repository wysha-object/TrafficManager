using Game;
using Game.Net;
using TrafficManager.Components;
using TrafficManager.Models;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Validation
{
    public partial class TrafficLightGroupValidationSystem : GameSystemBase
    {
        [BurstCompile]
        public struct TrafficLightGroupValidationJob : IJobChunk
        {
            public EntityStorageInfoLookup m_EntityStorageInfoLookup;

            public EntityTypeHandle m_EntityType;

            public ComponentTypeHandle<TrafficLightGroup> m_TrafficLightGroupType;

            public BufferTypeHandle<TrafficLightMemberRef> m_TrafficLightMemberRefType;

            [ReadOnly]
            public ComponentLookup<Lane> m_LaneLookup;

            [ReadOnly]
            public ComponentLookup<CarLane> m_CarLaneLookup;

            [ReadOnly]
            public ComponentLookup<TrackLane> m_TrackLaneLookup;

            [ReadOnly]
            public ComponentLookup<PedestrianLane> m_PedestrianLaneLookup;

            [ReadOnly]
            public ComponentLookup<LaneSignal> m_LaneSignalLookup;

            [ReadOnly]
            public ComponentLookup<MasterLane> m_MasterLaneLookup;

            [ReadOnly]
            public ComponentLookup<TrafficLights> m_TrafficLightsLookup;

            [ReadOnly]
            public ComponentLookup<TrafficLightMember> m_TrafficLightMemberLookup;

            [ReadOnly]
            public BufferLookup<SubLane> m_SubLaneLookup;

            [ReadOnly]
            public BufferLookup<ConnectedEdge> m_ConnectedEdgeLookup;

            [NativeDisableParallelForRestriction]
            public BufferLookup<CustomPhase> m_CustomPhaseLookup;

            public BufferLookup<NodeEdgeGroupMasks> m_NodeEdgeGroupMasksLookup;

            public BufferLookup<NodeSubLaneGroupMasks> m_NodeSubLaneGroupMasksLookup;

            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            public NativeArray<CustomPhaseTemplate> m_CustomPhaseTemplateArray;

            public void ValidateTrafficLightGroup(
                in int unfilteredChunkIndex,
                in Entity entity,
                ref TrafficLightGroup trafficLightGroup,
                ref DynamicBuffer<TrafficLightMemberRef> trafficLightMemberRefBuffer
            )
            {
                for (int i = trafficLightMemberRefBuffer.Length - 1; i >= 0; i--)
                {
                    if (!ValidateMember(unfilteredChunkIndex, trafficLightMemberRefBuffer[i].m_TrafficLightMember))
                    {
                        trafficLightMemberRefBuffer.RemoveAtSwapBack(i);
                    }
                }
                if (trafficLightMemberRefBuffer.Length == 0)
                {
                    m_CommandBuffer.DestroyEntity(unfilteredChunkIndex, entity);
                    return;
                }
                int phaseCount = 0;
                if (m_CustomPhaseLookup.TryGetBuffer(entity, out DynamicBuffer<CustomPhase> customPhaseBuffer))
                {
                    phaseCount = math.min(customPhaseBuffer.Length, 16);
                    if (customPhaseBuffer.Length > phaseCount)
                    {
                        customPhaseBuffer.ResizeUninitialized(phaseCount);
                    }
                    for (int j = 0; j < phaseCount; j++)
                    {
                        CustomPhase customPhase = customPhaseBuffer[j];
                        ValidateCustomPhase(ref customPhase);
                        customPhaseBuffer[j] = customPhase;
                    }
                }
                else
                {
                    m_CommandBuffer.AddBuffer<CustomPhase>(unfilteredChunkIndex, entity);
                }

                if (trafficLightGroup.m_ManualSignalGroup > phaseCount)
                {
                    trafficLightGroup.m_ManualSignalGroup = 0;
                }
                if (
                    trafficLightGroup.m_CurrentSignalGroup > phaseCount
                    || trafficLightGroup.m_NextSignalGroup > phaseCount
                    || (trafficLightGroup.m_State == TrafficLightState.Ongoing && trafficLightGroup.m_CurrentSignalGroup == 0)
                    || trafficLightGroup.m_State
                        is not (TrafficLightState.None or TrafficLightState.Beginning or TrafficLightState.Ongoing or TrafficLightState.Ending or TrafficLightState.Changing)
                )
                {
                    trafficLightGroup.m_State = TrafficLightState.None;
                    trafficLightGroup.m_CurrentSignalGroup = 0;
                    trafficLightGroup.m_NextSignalGroup = 0;
                    trafficLightGroup.m_Timer = 0;
                }
                trafficLightGroup.m_LowFlowTimer = trafficLightGroup.m_State == TrafficLightState.Ongoing ? (byte)math.min((int)trafficLightGroup.m_LowFlowTimer, 3) : (byte)0;
            }

            private void ValidateCustomPhase(ref CustomPhase customPhase)
            {
                if ((customPhase.m_Options & CustomPhase.Options.BindWithTemplate) != 0)
                {
                    for (int i = 0; i < m_CustomPhaseTemplateArray.Length; i++)
                    {
                        var template = m_CustomPhaseTemplateArray[i];
                        if (template.m_Name == customPhase.m_BindTemplate)
                        {
                            customPhase.m_MinimumDuration = template.m_MinimumDuration;
                            customPhase.m_MaximumDuration = template.m_MaximumDuration;
                            customPhase.m_TargetDurationMultiplier = template.m_TargetDurationMultiplier;
                            customPhase.m_TurnsSinceLastRunExponent = template.m_TurnsSinceLastRunExponent;
                            customPhase.m_CarLaneOccupiedMultiplier = template.m_CarLaneOccupiedMultiplier;
                            customPhase.m_TrackLaneOccupiedMultiplier = template.m_TrackLaneOccupiedMultiplier;
                            customPhase.m_PedestrianLaneOccupiedMultiplier = template.m_PedestrianLaneOccupiedMultiplier;
                            customPhase.m_WeightedWaitingMultiplier = template.m_WeightedWaitingMultiplier;
                            break;
                        }
                    }
                }

                customPhase.m_MaximumDuration = (ushort)math.min((int)customPhase.m_MaximumDuration, 256);
                int minimumDurationLimit = math.min((int)customPhase.m_MaximumDuration, byte.MaxValue);
                customPhase.m_MinimumDuration = (ushort)math.min((int)customPhase.m_MinimumDuration, minimumDurationLimit);
                customPhase.m_TargetDurationMultiplier = math.isfinite(customPhase.m_TargetDurationMultiplier) ? math.clamp(customPhase.m_TargetDurationMultiplier, 0f, 100f) : 1f;
                customPhase.m_TurnsSinceLastRunExponent = math.isfinite(customPhase.m_TurnsSinceLastRunExponent)
                    ? math.clamp(customPhase.m_TurnsSinceLastRunExponent, 0f, 100f)
                    : 1f;
                customPhase.m_CarLaneOccupiedMultiplier = math.isfinite(customPhase.m_CarLaneOccupiedMultiplier)
                    ? math.clamp(customPhase.m_CarLaneOccupiedMultiplier, 0f, 100f)
                    : 1f;
                customPhase.m_TrackLaneOccupiedMultiplier = math.isfinite(customPhase.m_TrackLaneOccupiedMultiplier)
                    ? math.clamp(customPhase.m_TrackLaneOccupiedMultiplier, 0f, 100f)
                    : 1f;
                customPhase.m_PedestrianLaneOccupiedMultiplier = math.isfinite(customPhase.m_PedestrianLaneOccupiedMultiplier)
                    ? math.clamp(customPhase.m_PedestrianLaneOccupiedMultiplier, 0f, 100f)
                    : 1f;
                customPhase.m_WeightedWaitingMultiplier = math.isfinite(customPhase.m_WeightedWaitingMultiplier)
                    ? math.clamp(customPhase.m_WeightedWaitingMultiplier, 0f, 100f)
                    : 1f;
                if (!math.isfinite(customPhase.m_WeightedWaiting) || customPhase.m_WeightedWaiting < 0f)
                {
                    customPhase.m_WeightedWaiting = 0f;
                }
            }

            public bool ValidateMember(in int unfilteredChunkIndex, Entity entity)
            {
                if (!m_EntityStorageInfoLookup.Exists(entity) || !m_TrafficLightsLookup.HasComponent(entity) || !m_TrafficLightMemberLookup.HasComponent(entity))
                {
                    if (m_EntityStorageInfoLookup.Exists(entity) && m_TrafficLightMemberLookup.HasComponent(entity))
                    {
                        m_CommandBuffer.RemoveComponent<TrafficLightMember>(unfilteredChunkIndex, entity);
                    }
                    return false;
                }

                if (!m_NodeEdgeGroupMasksLookup.TryGetBuffer(entity, out var nodeEdgeGroupMasksBuffer))
                {
                    nodeEdgeGroupMasksBuffer = m_CommandBuffer.AddBuffer<NodeEdgeGroupMasks>(unfilteredChunkIndex, entity);
                }
                if (!m_NodeSubLaneGroupMasksLookup.TryGetBuffer(entity, out var nodeSubLaneGroupMasksBuffer))
                {
                    nodeSubLaneGroupMasksBuffer = m_CommandBuffer.AddBuffer<NodeSubLaneGroupMasks>(unfilteredChunkIndex, entity);
                }

                var edgeGroupMasksMap = new NativeHashMap<Entity, NodeEdgeGroupMasks>(0, Allocator.Temp);
                var subLaneGroupMasksMap = new NativeHashMap<Entity, NodeSubLaneGroupMasks>(0, Allocator.Temp);
                var addedEdgeSet = new NativeHashSet<Entity>(0, Allocator.Temp);
                var addedSubLaneSet = new NativeHashSet<Entity>(0, Allocator.Temp);
                var edgeSet = new NativeHashSet<Entity>(0, Allocator.Temp);
                var subLaneSet = new NativeHashSet<Entity>(0, Allocator.Temp);
                for (int i = 0; i < nodeEdgeGroupMasksBuffer.Length; i++)
                {
                    var tmp = nodeEdgeGroupMasksBuffer[i];
                    ClearGroupMasksCount(ref tmp.m_GroupMasks);
                    addedEdgeSet.Add(nodeEdgeGroupMasksBuffer[i].m_Edge);
                    edgeGroupMasksMap[nodeEdgeGroupMasksBuffer[i].m_Edge] = tmp;
                }
                for (int i = 0; i < nodeSubLaneGroupMasksBuffer.Length; i++)
                {
                    var tmp = nodeSubLaneGroupMasksBuffer[i];
                    ClearGroupMasksCount(ref tmp.m_GroupMasks);
                    addedSubLaneSet.Add(nodeSubLaneGroupMasksBuffer[i].m_SubLane);
                    subLaneGroupMasksMap[nodeSubLaneGroupMasksBuffer[i].m_SubLane] = tmp;
                }

                if (m_SubLaneLookup.TryGetBuffer(entity, out var subLaneBuffer) && m_ConnectedEdgeLookup.TryGetBuffer(entity, out var connectedEdgeBuffer))
                {
                    var laneConnectionMap = NodeUtils.GetLaneConnectionMap(Allocator.Temp, subLaneBuffer, connectedEdgeBuffer, m_LaneLookup, m_SubLaneLookup);
                    foreach (var kvp in laneConnectionMap)
                    {
                        if (m_MasterLaneLookup.HasComponent(kvp.Key))
                        {
                            continue;
                        }
                        bool isPedestrianLane = m_PedestrianLaneLookup.TryGetComponent(kvp.Key, out var pedestrianLane);
                        if (isPedestrianLane && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) != PedestrianLaneFlags.Crosswalk))
                        {
                            continue;
                        }
                        if (!isPedestrianLane && !m_CarLaneLookup.HasComponent(kvp.Key) && !m_TrackLaneLookup.HasComponent(kvp.Key))
                        {
                            continue;
                        }
                        var laneConnection = NodeUtils.GetFullLaneConnection(kvp.Key, laneConnectionMap);
                        var sourceEdge = laneConnection.m_SourceEdge;
                        var sourceSubLane = laneConnection.m_SourceSubLane;
                        if (isPedestrianLane)
                        {
                            if (sourceEdge == Entity.Null)
                            {
                                sourceEdge = laneConnection.m_DestEdge;
                            }
                            sourceSubLane = kvp.Key;
                        }
                        if (sourceEdge != Entity.Null && sourceSubLane != Entity.Null)
                        {
                            if (!edgeGroupMasksMap.TryGetValue(sourceEdge, out var edgeGroupMasks))
                            {
                                edgeGroupMasks = new NodeEdgeGroupMasks { m_Edge = sourceEdge };
                            }
                            if (!subLaneGroupMasksMap.TryGetValue(sourceSubLane, out var subLaneGroupMasks))
                            {
                                subLaneGroupMasks = new NodeSubLaneGroupMasks { m_Edge = sourceEdge, m_SubLane = sourceSubLane };
                            }
                            UpdateGroupMasksCount(kvp.Key, ref edgeGroupMasks.m_GroupMasks);
                            UpdateGroupMasksCount(kvp.Key, ref subLaneGroupMasks.m_GroupMasks);
                            edgeGroupMasksMap[sourceEdge] = edgeGroupMasks;
                            subLaneGroupMasksMap[sourceSubLane] = subLaneGroupMasks;
                            edgeSet.Add(sourceEdge);
                            subLaneSet.Add(sourceSubLane);
                            m_CommandBuffer.AddComponent<LaneSignal>(unfilteredChunkIndex, kvp.Key);
                        }
                    }
                }

                for (int i = nodeEdgeGroupMasksBuffer.Length - 1; i >= 0; i--)
                {
                    if (edgeSet.Contains(nodeEdgeGroupMasksBuffer[i].m_Edge))
                    {
                        nodeEdgeGroupMasksBuffer[i] = edgeGroupMasksMap[nodeEdgeGroupMasksBuffer[i].m_Edge];
                    }
                    else
                    {
                        nodeEdgeGroupMasksBuffer.RemoveAtSwapBack(i);
                    }
                }
                for (int i = nodeSubLaneGroupMasksBuffer.Length - 1; i >= 0; i--)
                {
                    if (subLaneSet.Contains(nodeSubLaneGroupMasksBuffer[i].m_SubLane))
                    {
                        nodeSubLaneGroupMasksBuffer[i] = subLaneGroupMasksMap[nodeSubLaneGroupMasksBuffer[i].m_SubLane];
                    }
                    else
                    {
                        nodeSubLaneGroupMasksBuffer.RemoveAtSwapBack(i);
                    }
                }

                foreach (var edge in edgeSet)
                {
                    if (!addedEdgeSet.Contains(edge))
                    {
                        nodeEdgeGroupMasksBuffer.Add(edgeGroupMasksMap[edge]);
                    }
                }
                foreach (var subLane in subLaneSet)
                {
                    if (!addedSubLaneSet.Contains(subLane))
                    {
                        nodeSubLaneGroupMasksBuffer.Add(subLaneGroupMasksMap[subLane]);
                    }
                }

                return true;
            }

            private void ClearGroupMasksCount(ref SignValues<GroupMask> count)
            {
                count.m_Car.m_Left.m_Count = 0;
                count.m_Car.m_Right.m_Count = 0;
                count.m_Car.m_UTurnLeft.m_Count = 0;
                count.m_Car.m_UTurnRight.m_Count = 0;
                count.m_Car.m_Straight.m_Count = 0;
                count.m_Track.m_Left.m_Count = 0;
                count.m_Track.m_Right.m_Count = 0;
                count.m_Track.m_Straight.m_Count = 0;
                count.m_Track.m_UTurnLeft.m_Count = 0;
                count.m_Track.m_UTurnRight.m_Count = 0;
                count.m_Pedestrian.m_Count = 0;
            }

            private void UpdateGroupMasksCount(Entity lane, ref SignValues<GroupMask> count)
            {
                if (m_CarLaneLookup.TryGetComponent(lane, out var carLane))
                {
                    if ((carLane.m_Flags & CarLaneFlags.TurnLeft) != 0)
                    {
                        count.m_Car.m_Left.m_Count++;
                    }
                    else if ((carLane.m_Flags & CarLaneFlags.TurnRight) != 0)
                    {
                        count.m_Car.m_Right.m_Count++;
                    }
                    else if ((carLane.m_Flags & CarLaneFlags.UTurnLeft) != 0)
                    {
                        count.m_Car.m_UTurnLeft.m_Count++;
                    }
                    else if ((carLane.m_Flags & CarLaneFlags.UTurnRight) != 0)
                    {
                        count.m_Car.m_UTurnRight.m_Count++;
                    }
                    else
                    {
                        count.m_Car.m_Straight.m_Count++;
                    }
                }
                if (m_TrackLaneLookup.TryGetComponent(lane, out var trackLane))
                {
                    if ((trackLane.m_Flags & TrackLaneFlags.TurnLeft) != 0)
                    {
                        count.m_Track.m_Left.m_Count++;
                    }
                    else if ((trackLane.m_Flags & TrackLaneFlags.TurnRight) != 0)
                    {
                        count.m_Track.m_Right.m_Count++;
                    }
                    else
                    {
                        count.m_Track.m_Straight.m_Count++;
                    }
                }
                if (
                    m_PedestrianLaneLookup.TryGetComponent(lane, out var pedestrianLane)
                    && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) == PedestrianLaneFlags.Crosswalk)
                )
                {
                    count.m_Pedestrian.m_Count++;
                }
            }

            void IJobChunk.Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<TrafficLightGroup> trafficLightGroupArray = chunk.GetNativeArray(ref m_TrafficLightGroupType);
                BufferAccessor<TrafficLightMemberRef> trafficLightsMemberRefAccessor = chunk.GetBufferAccessor(ref m_TrafficLightMemberRefType);
                NativeList<Entity> memberEntities = new NativeList<Entity>(Allocator.Temp);

                for (int i = 0; i < trafficLightGroupArray.Length; i++)
                {
                    Entity entity = entityArray[i];
                    DynamicBuffer<TrafficLightMemberRef> trafficLightsMemberRefBuffer = trafficLightsMemberRefAccessor[i];

                    var trafficLightGroup = trafficLightGroupArray[i];
                    ValidateTrafficLightGroup(unfilteredChunkIndex, entity, ref trafficLightGroup, ref trafficLightsMemberRefBuffer);
                    trafficLightGroupArray[i] = trafficLightGroup;
                }
            }
        }

        private JobHandle ScheduleTrafficLightGroupValidationJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer)
        {
            JobHandle deps = dependsOn;
            var templateList = Mod.s_Settings.GetCustomPhaseTemplateList();
            NativeArray<CustomPhaseTemplate> customPhaseTemplates = new NativeArray<CustomPhaseTemplate>(templateList.Count, Allocator.TempJob);
            for (int i = 0; i < templateList.Count; i++)
            {
                customPhaseTemplates[i] = templateList[i];
            }
            deps = new TrafficLightGroupValidationJob
            {
                m_EntityStorageInfoLookup = SystemAPI.GetEntityStorageInfoLookup(),
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_TrafficLightGroupType = SystemAPI.GetComponentTypeHandle<TrafficLightGroup>(isReadOnly: false),
                m_TrafficLightMemberRefType = SystemAPI.GetBufferTypeHandle<TrafficLightMemberRef>(isReadOnly: false),
                m_LaneLookup = SystemAPI.GetComponentLookup<Lane>(isReadOnly: true),
                m_CarLaneLookup = SystemAPI.GetComponentLookup<CarLane>(isReadOnly: true),
                m_TrackLaneLookup = SystemAPI.GetComponentLookup<TrackLane>(isReadOnly: true),
                m_PedestrianLaneLookup = SystemAPI.GetComponentLookup<PedestrianLane>(isReadOnly: true),
                m_LaneSignalLookup = SystemAPI.GetComponentLookup<LaneSignal>(isReadOnly: true),
                m_MasterLaneLookup = SystemAPI.GetComponentLookup<MasterLane>(isReadOnly: true),
                m_TrafficLightsLookup = SystemAPI.GetComponentLookup<TrafficLights>(isReadOnly: true),
                m_TrafficLightMemberLookup = SystemAPI.GetComponentLookup<TrafficLightMember>(isReadOnly: true),
                m_SubLaneLookup = SystemAPI.GetBufferLookup<SubLane>(isReadOnly: true),
                m_ConnectedEdgeLookup = SystemAPI.GetBufferLookup<ConnectedEdge>(isReadOnly: true),
                m_CustomPhaseLookup = SystemAPI.GetBufferLookup<CustomPhase>(isReadOnly: false),
                m_NodeEdgeGroupMasksLookup = SystemAPI.GetBufferLookup<NodeEdgeGroupMasks>(isReadOnly: false),
                m_NodeSubLaneGroupMasksLookup = SystemAPI.GetBufferLookup<NodeSubLaneGroupMasks>(isReadOnly: false),
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
                m_CustomPhaseTemplateArray = customPhaseTemplates,
            }.ScheduleParallel(m_TrafficLightGroupQuery, JobHandle.CombineDependencies(deps, Dependency));
            customPhaseTemplates.Dispose(deps);
            return deps;
        }
    }
}
