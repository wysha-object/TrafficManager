using System.Collections.Generic;
using System.Linq;
using System.Text;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.UI;
using TrafficManager.Components;
using TrafficManager.Models;
using TrafficManager.Models.UI;
using TrafficManager.Systems.Tool;
using TrafficManager.Utils;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem
    {
        private TrafficLightToolSystem m_TrafficLightToolSystem;
        private NameSystem m_NameSystem;

        public GetterValueBinding<List<UITypes.TrafficLightEdge>> GetTrafficLightToolEdgesBinding { get; private set; }
        public GetterValueBinding<List<UITypes.TrafficLightLane>> GetTrafficLightToolLanesBinding { get; private set; }
        public GetterValueBinding<List<UITypes.TrafficLightMember>> GetTrafficLightMembersBinding { get; private set; }
        public GetterValueBinding<List<UITypes.CustomPhase>> GetCustomPhasesBinding { get; private set; }
        public GetterValueBinding<List<UITypes.CustomPhase>> GetCustomPhaseTemplatesBinding { get; private set; }
        public GetterValueBinding<string> GetDefaultCustomPhaseTemplateNameBinding { get; private set; }

        private void UpdateTrafficLightTool()
        {
            var state = m_TrafficLightToolSystem.State;
            if (state == TrafficLightToolSystem.ToolState.ChooseGroup || state == TrafficLightToolSystem.ToolState.Editing)
            {
                GetTrafficLightMembersBinding.Update();
                GetCustomPhasesBinding.Update();
                GetCustomPhaseTemplatesBinding.Update();
                GetDefaultCustomPhaseTemplateNameBinding.Update();
            }
        }

        private void UpdateSignalMasksCount(Entity lane, ref UITypes.SignalMasks signalMasks)
        {
            if (EntityManager.TryGetComponent<Game.Net.CarLane>(lane, out var carLane))
            {
                if ((carLane.m_Flags & CarLaneFlags.TurnLeft) != 0)
                {
                    signalMasks.car.left.count++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.TurnRight) != 0)
                {
                    signalMasks.car.right.count++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.UTurnLeft) != 0)
                {
                    signalMasks.car.uTurnLeft.count++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.UTurnRight) != 0)
                {
                    signalMasks.car.uTurnRight.count++;
                }
                else
                {
                    signalMasks.car.straight.count++;
                }
            }
            if (EntityManager.TryGetComponent<Game.Net.TrackLane>(lane, out var trackLane))
            {
                if ((trackLane.m_Flags & (TrackLaneFlags.TurnLeft)) != 0)
                {
                    signalMasks.track.left.count++;
                }
                else if ((trackLane.m_Flags & (TrackLaneFlags.TurnRight)) != 0)
                {
                    signalMasks.track.right.count++;
                }
                else
                {
                    signalMasks.track.straight.count++;
                }
            }
            if (
                EntityManager.TryGetComponent<Game.Net.PedestrianLane>(lane, out var pedestrianLane)
                && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) == PedestrianLaneFlags.Crosswalk)
            )
            {
                signalMasks.pedestrian.count++;
            }
        }

        private void AddTrafficLightBindings()
        {
            m_TrafficLightToolSystem = World.GetOrCreateSystemManaged<TrafficLightToolSystem>();
            m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();

            AddUpdateBinding(new GetterValueBinding<int>(nameof(TrafficManager), "GetTrafficLightToolState", GetTrafficLightToolState));
            AddUpdateBinding(new GetterValueBinding<int>(nameof(TrafficManager), "GetTrafficLightToolSelectedPhaseIndex", GetTrafficLightToolSelectedPhaseIndex));
            AddUpdateBinding(
                new GetterValueBinding<UITypes.TrafficLightGroup?>(
                    nameof(TrafficManager),
                    "GetTrafficLightGroup",
                    GetTrafficLightGroup,
                    new NullableStructWriter<UITypes.TrafficLightGroup>(new ValueWriter<UITypes.TrafficLightGroup>())
                )
            );

            AddBinding(
                GetTrafficLightToolEdgesBinding = new GetterValueBinding<List<UITypes.TrafficLightEdge>>(
                    nameof(TrafficManager),
                    "GetTrafficLightToolEdges",
                    GetTrafficLightToolEdges,
                    new ListWriter<UITypes.TrafficLightEdge>(),
                    EqualityComparerUtils.ListEqualityComparer<UITypes.TrafficLightEdge>.Instance
                )
            );
            AddBinding(
                GetTrafficLightToolLanesBinding = new GetterValueBinding<List<UITypes.TrafficLightLane>>(
                    nameof(TrafficManager),
                    "GetTrafficLightToolLanes",
                    GetTrafficLightToolLanes,
                    new ListWriter<UITypes.TrafficLightLane>(),
                    EqualityComparerUtils.ListEqualityComparer<UITypes.TrafficLightLane>.Instance
                )
            );
            AddBinding(
                GetTrafficLightMembersBinding = new GetterValueBinding<List<UITypes.TrafficLightMember>>(
                    nameof(TrafficManager),
                    "GetTrafficLightMembers",
                    GetTrafficLightMembers,
                    new ListWriter<UITypes.TrafficLightMember>(),
                    EqualityComparerUtils.ListEqualityComparer<UITypes.TrafficLightMember>.Instance
                )
            );
            AddBinding(
                GetCustomPhasesBinding = new GetterValueBinding<List<UITypes.CustomPhase>>(
                    nameof(TrafficManager),
                    "GetCustomPhases",
                    GetCustomPhases,
                    new ListWriter<UITypes.CustomPhase>(),
                    EqualityComparerUtils.ListEqualityComparer<UITypes.CustomPhase>.Instance
                )
            );
            AddBinding(
                GetCustomPhaseTemplatesBinding = new GetterValueBinding<List<UITypes.CustomPhase>>(
                    nameof(TrafficManager),
                    "GetCustomPhaseTemplates",
                    GetCustomPhaseTemplates,
                    new ListWriter<UITypes.CustomPhase>(),
                    EqualityComparerUtils.ListEqualityComparer<UITypes.CustomPhase>.Instance
                )
            );
            AddBinding(
                GetDefaultCustomPhaseTemplateNameBinding = new GetterValueBinding<string>(
                    nameof(TrafficManager),
                    "GetDefaultCustomPhaseTemplateName",
                    GetDefaultCustomPhaseTemplateName
                )
            );

            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "SetTrafficLightToolState", SetTrafficLightToolState));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "SetTrafficLightToolSelectedPhaseIndex", SetTrafficLightToolSelectedPhaseIndex));
            AddBinding(new TriggerBinding<UITypes.TrafficLightEdge>(nameof(TrafficManager), "UpdatetTrafficLightEdge", UpdatetTrafficLightEdge));
            AddBinding(new TriggerBinding<UITypes.TrafficLightLane>(nameof(TrafficManager), "UpdatetTrafficLightLane", UpdatetTrafficLightLane));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "AddCustomPhase", AddCustomPhase));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "CopyCustomPhase", CopyCustomPhase));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "RemoveCustomPhase", RemoveCustomPhase));
            AddBinding(new TriggerBinding<int, int>(nameof(TrafficManager), "SwapCustomPhases", SwapCustomPhases));
            AddBinding(new TriggerBinding<int, UITypes.CustomPhase>(nameof(TrafficManager), "UpdateCustomPhase", UpdateCustomPhase));
            AddBinding(new TriggerBinding<UITypes.TrafficLightGroup>(nameof(TrafficManager), "UpdateTrafficLightGroup", UpdateTrafficLightGroup));
            AddBinding(new TriggerBinding<int, string>(nameof(TrafficManager), "SaveCustomPhaseTemplate", SaveCustomPhaseTemplate));
            AddBinding(new TriggerBinding<string>(nameof(TrafficManager), "RemoveCustomPhaseTemplate", RemoveCustomPhaseTemplate));
        }

        private int GetTrafficLightToolState()
        {
            return (int)m_TrafficLightToolSystem.State;
        }

        private int GetTrafficLightToolSelectedPhaseIndex()
        {
            return m_TrafficLightToolSystem.SelectedPhaseIndex;
        }

        private UITypes.TrafficLightGroup? GetTrafficLightGroup()
        {
            var entity = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (!EntityManager.TryGetComponent<TrafficLightGroup>(entity, out var group))
                return null;

            return new UITypes.TrafficLightGroup
            {
                entity = entity,
                name = m_NameSystem.TryGetCustomName(entity, out var name) ? name : string.Empty,
                currentPhaseIndex = group.m_CurrentSignalGroup - 1,
                manualPhaseIndex = group.m_ManualSignalGroup - 1,
                timer = group.m_Timer,
                targetDuration = group.m_TargetDuration,
                passedCarCount = math.csum(group.m_PassedCarCount) / 4f,
                endPhasePrematurely = (group.m_Options & TrafficLightGroup.Options.EndPhasePrematurely) != 0,
            };
        }

        private List<UITypes.TrafficLightEdge> GetTrafficLightToolEdges()
        {
            var rs = new List<UITypes.TrafficLightEdge>();
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (
                        !EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, true, out var nodeEdgeGroupMasksBuffer)
                        || !EntityManager.TryGetBuffer<Game.Net.SubLane>(trafficLightMemberRef.m_TrafficLightMember, true, out var subLaneBuffer)
                        || !EntityManager.TryGetBuffer<ConnectedEdge>(trafficLightMemberRef.m_TrafficLightMember, true, out var connectedEdgeBuffer)
                    )
                    {
                        continue;
                    }
                    var laneLookup = SystemAPI.GetComponentLookup<Lane>(true);
                    var subLaneLookup = SystemAPI.GetBufferLookup<Game.Net.SubLane>(true);
                    EntityManager.CompleteDependencyBeforeRO<Lane>();
                    EntityManager.CompleteDependencyBeforeRO<Game.Net.SubLane>();
                    var laneConnectionMap = NodeUtils.GetLaneConnectionMap(Allocator.Temp, subLaneBuffer, connectedEdgeBuffer, laneLookup, subLaneLookup);

                    foreach (var nodeEdgeGroupMasks in nodeEdgeGroupMasksBuffer)
                    {
                        if (
                            EntityManager.TryGetComponent<Edge>(nodeEdgeGroupMasks.m_Edge, out var edge)
                            && EntityManager.TryGetComponent<EdgeGeometry>(nodeEdgeGroupMasks.m_Edge, out var edgeGeometry)
                        )
                        {
                            float3 position;
                            float width;
                            if (edge.m_Start == trafficLightMemberRef.m_TrafficLightMember)
                            {
                                position = (edgeGeometry.m_Start.m_Left.a + edgeGeometry.m_Start.m_Right.a) / 2;
                                width = math.distance(edgeGeometry.m_Start.m_Left.a, edgeGeometry.m_Start.m_Right.a);
                            }
                            else
                            {
                                position = (edgeGeometry.m_End.m_Left.d + edgeGeometry.m_End.m_Right.d) / 2;
                                width = math.distance(edgeGeometry.m_End.m_Left.d, edgeGeometry.m_End.m_Right.d);
                            }

                            rs.Add(
                                new UITypes.TrafficLightEdge
                                {
                                    perLane = (nodeEdgeGroupMasks.m_Options & NodeEdgeGroupMasks.Options.PerLane) != 0,
                                    memberEntity = trafficLightMemberRef.m_TrafficLightMember,
                                    edgeEntity = nodeEdgeGroupMasks.m_Edge,
                                    signals = nodeEdgeGroupMasks.m_GroupMasks,
                                    position = position,
                                    width = width,
                                }
                            );
                        }
                    }

                    foreach (var kvp in laneConnectionMap)
                    {
                        if (EntityManager.HasComponent<MasterLane>(kvp.Key) || !EntityManager.HasComponent<LaneSignal>(kvp.Key))
                        {
                            continue;
                        }
                        var isPedestrianLane = EntityManager.HasComponent<Game.Net.PedestrianLane>(kvp.Key);
                        var laneConnection = laneConnectionMap[kvp.Key];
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
                        for (int i = 0; i < rs.Count; i++)
                        {
                            var rsItem = rs[i];
                            if (!rsItem.memberEntity.Equals(trafficLightMemberRef.m_TrafficLightMember) || !rsItem.edgeEntity.Equals(sourceEdge))
                            {
                                continue;
                            }
                            UpdateSignalMasksCount(kvp.Key, ref rsItem.signals);
                            rs[i] = rsItem;
                        }
                    }
                }
            }
            return rs;
        }

        private List<UITypes.TrafficLightLane> GetTrafficLightToolLanes()
        {
            var rs = new List<UITypes.TrafficLightLane>();
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (
                        !EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, true, out var nodeSubLaneGroupMasksBuffer)
                        || !EntityManager.TryGetBuffer<Game.Net.SubLane>(trafficLightMemberRef.m_TrafficLightMember, true, out var subLaneBuffer)
                        || !EntityManager.TryGetBuffer<ConnectedEdge>(trafficLightMemberRef.m_TrafficLightMember, true, out var connectedEdgeBuffer)
                    )
                    {
                        continue;
                    }
                    var laneLookup = SystemAPI.GetComponentLookup<Lane>(true);
                    var subLaneLookup = SystemAPI.GetBufferLookup<Game.Net.SubLane>(true);
                    EntityManager.CompleteDependencyBeforeRO<Lane>();
                    EntityManager.CompleteDependencyBeforeRO<Game.Net.SubLane>();
                    var laneConnectionMap = NodeUtils.GetLaneConnectionMap(Allocator.Temp, subLaneBuffer, connectedEdgeBuffer, laneLookup, subLaneLookup);

                    foreach (var nodeSubLaneGroupMasks in nodeSubLaneGroupMasksBuffer)
                    {
                        var position = float3.zero;
                        if (EntityManager.TryGetComponent<Curve>(nodeSubLaneGroupMasks.m_SubLane, out var curve))
                        {
                            position = EntityManager.HasComponent<Game.Net.PedestrianLane>(nodeSubLaneGroupMasks.m_SubLane) ? curve.m_Bezier.a : curve.m_Bezier.d;
                        }
                        rs.Add(
                            new UITypes.TrafficLightLane
                            {
                                memberEntity = trafficLightMemberRef.m_TrafficLightMember,
                                edgeEntity = nodeSubLaneGroupMasks.m_Edge,
                                subLaneEntity = nodeSubLaneGroupMasks.m_SubLane,
                                signals = nodeSubLaneGroupMasks.m_GroupMasks,
                                position = position,
                            }
                        );
                    }

                    foreach (var kvp in laneConnectionMap)
                    {
                        if (EntityManager.HasComponent<MasterLane>(kvp.Key) || !EntityManager.HasComponent<LaneSignal>(kvp.Key))
                        {
                            continue;
                        }
                        var laneConnection = laneConnectionMap[kvp.Key];
                        var sourceEdge = laneConnection.m_SourceEdge;
                        var sourceSubLane = laneConnection.m_SourceSubLane;
                        if (EntityManager.HasComponent<Game.Net.PedestrianLane>(kvp.Key))
                        {
                            if (sourceEdge == Entity.Null)
                            {
                                sourceEdge = laneConnection.m_DestEdge;
                            }
                            sourceSubLane = kvp.Key;
                        }
                        for (int i = 0; i < rs.Count; i++)
                        {
                            var rsItem = rs[i];
                            if (!rsItem.memberEntity.Equals(trafficLightMemberRef.m_TrafficLightMember) || !rsItem.subLaneEntity.Equals(sourceSubLane))
                            {
                                continue;
                            }
                            UpdateSignalMasksCount(kvp.Key, ref rsItem.signals);
                            rs[i] = rsItem;
                        }
                    }
                }
            }
            return rs;
        }

        private List<UITypes.TrafficLightMember> GetTrafficLightMembers()
        {
            var members = new List<UITypes.TrafficLightMember>();
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var buffer))
            {
                foreach (var member in buffer)
                {
                    var entity = member.m_TrafficLightMember;
                    if (EntityManager.TryGetComponent<Node>(entity, out var node))
                        members.Add(new UITypes.TrafficLightMember { entity = entity, position = node.m_Position });
                }
            }
            return members;
        }

        private List<UITypes.CustomPhase> GetCustomPhases()
        {
            var phases = new List<UITypes.CustomPhase>();
            if (EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var buffer))
                foreach (var phase in buffer)
                    phases.Add(phase);
            return phases;
        }

        private List<UITypes.CustomPhase> GetCustomPhaseTemplates()
        {
            return Mod
                .s_Settings.GetCustomPhaseTemplateList()
                .Select(template => new UITypes.CustomPhase
                {
                    name = template.m_Name.ToString(),
                    bindTemplate = string.Empty,
                    minimumDuration = template.m_MinimumDuration,
                    maximumDuration = template.m_MaximumDuration,
                    targetDurationMultiplier = template.m_TargetDurationMultiplier,
                    turnsSinceLastRunExponent = template.m_TurnsSinceLastRunExponent,
                    carLaneOccupiedMultiplier = template.m_CarLaneOccupiedMultiplier,
                    trackLaneOccupiedMultiplier = template.m_TrackLaneOccupiedMultiplier,
                    pedestrianLaneOccupiedMultiplier = template.m_PedestrianLaneOccupiedMultiplier,
                    weightedWaitingMultiplier = template.m_WeightedWaitingMultiplier,
                })
                .ToList();
        }

        private string GetDefaultCustomPhaseTemplateName()
        {
            return Mod.s_Settings.DefaultCustomPhaseTemplateName;
        }

        private void SetTrafficLightToolState(int state)
        {
            if (state < 0 || state > (int)TrafficLightToolSystem.ToolState.Editing)
                return;
            var toolState = (TrafficLightToolSystem.ToolState)state;
            var toolSystem = World.GetOrCreateSystemManaged<Game.Tools.ToolSystem>();
            if (toolState != TrafficLightToolSystem.ToolState.Disabled && toolSystem.activeTool != m_TrafficLightToolSystem)
                toolSystem.activeTool = m_TrafficLightToolSystem;
            m_TrafficLightToolSystem.State = toolState;
            if (toolState == TrafficLightToolSystem.ToolState.Disabled && toolSystem.activeTool == m_TrafficLightToolSystem)
                toolSystem.activeTool = World.GetOrCreateSystemManaged<Game.Tools.DefaultToolSystem>();
            if (toolState == TrafficLightToolSystem.ToolState.Editing)
            {
                GetTrafficLightToolEdgesBinding.Update();
                GetTrafficLightToolLanesBinding.Update();
            }
        }

        private void SetTrafficLightToolSelectedPhaseIndex(int selectedPhaseIndex)
        {
            m_TrafficLightToolSystem.SelectedPhaseIndex = selectedPhaseIndex;
        }

        private void UpdatetTrafficLightEdge(UITypes.TrafficLightEdge edge)
        {
            if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(edge.memberEntity, false, out var nodeEdgeGroupMasksBuffer))
            {
                for (int i = 0; i < nodeEdgeGroupMasksBuffer.Length; i++)
                {
                    var item = nodeEdgeGroupMasksBuffer[i];
                    if (item.m_Edge.Equals(edge.edgeEntity))
                    {
                        item.m_Options = 0;
                        if (edge.perLane)
                        {
                            item.m_Options |= NodeEdgeGroupMasks.Options.PerLane;
                        }
                        item.m_GroupMasks = edge.signals;
                        nodeEdgeGroupMasksBuffer[i] = item;
                        break;
                    }
                }
                EntityManager.AddComponentData(edge.memberEntity, new Updated());
                GetTrafficLightToolEdgesBinding.Update();
            }
        }

        private void UpdatetTrafficLightLane(UITypes.TrafficLightLane lane)
        {
            if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(lane.memberEntity, false, out var nodeSubLaneGroupMasksBuffer))
            {
                for (int i = 0; i < nodeSubLaneGroupMasksBuffer.Length; i++)
                {
                    var item = nodeSubLaneGroupMasksBuffer[i];
                    if (item.m_SubLane.Equals(lane.subLaneEntity))
                    {
                        GroupMasks groupMasks = lane.signals;
                        item.m_GroupMasks = groupMasks;
                        nodeSubLaneGroupMasksBuffer[i] = item;
                        break;
                    }
                }
                EntityManager.AddComponentData(lane.memberEntity, new Updated());
                GetTrafficLightToolLanesBinding.Update();
            }
        }

        private void AddCustomPhase(int unused)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var phases) || phases.Length >= 16)
                return;
            CustomPhaseTemplate template = CustomPhaseTemplate.Default;
            int newIndex = phases.Length;
            phases.Add(
                new CustomPhase
                {
                    m_MinimumDuration = template.m_MinimumDuration,
                    m_MaximumDuration = template.m_MaximumDuration,
                    m_TargetDurationMultiplier = template.m_TargetDurationMultiplier,
                    m_TurnsSinceLastRunExponent = template.m_TurnsSinceLastRunExponent,
                    m_CarLaneOccupiedMultiplier = template.m_CarLaneOccupiedMultiplier,
                    m_TrackLaneOccupiedMultiplier = template.m_TrackLaneOccupiedMultiplier,
                    m_PedestrianLaneOccupiedMultiplier = template.m_PedestrianLaneOccupiedMultiplier,
                    m_WeightedWaitingMultiplier = template.m_WeightedWaitingMultiplier,
                }
            );
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var members))
            {
                using var memberCopy = members.ToNativeArray(Allocator.Temp);
                foreach (var member in memberCopy)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(member.m_TrafficLightMember, false, out var edges))
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                mask.signals[newIndex] = false;
                            item.m_GroupMasks = signals;
                            edges[i] = item;
                        }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(member.m_TrafficLightMember, false, out var lanes))
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                mask.signals[newIndex] = false;
                            item.m_GroupMasks = signals;
                            lanes[i] = item;
                        }
                    if (!EntityManager.HasComponent<Updated>(member.m_TrafficLightMember))
                        EntityManager.AddComponent<Updated>(member.m_TrafficLightMember);
                }
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void CopyCustomPhase(int index)
        {
            if (
                !EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var phases)
                || index < 0
                || index >= phases.Length
                || phases.Length >= 16
            )
                return;
            int newIndex = phases.Length;
            var phase = phases[index];
            phase.m_TurnsSinceLastRun = 0;
            phase.m_CarLaneOccupied = 0;
            phase.m_TrackLaneOccupied = 0;
            phase.m_PedestrianLaneOccupied = 0;
            phase.m_WeightedWaiting = 0;
            phase.m_Priority = 0;
            phases.Add(phase);
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var members))
            {
                using var memberCopy = members.ToNativeArray(Allocator.Temp);
                foreach (var member in memberCopy)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(member.m_TrafficLightMember, false, out var edges))
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                mask.signals[newIndex] = mask.signals[index];
                            item.m_GroupMasks = signals;
                            edges[i] = item;
                        }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(member.m_TrafficLightMember, false, out var lanes))
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                mask.signals[newIndex] = mask.signals[index];
                            item.m_GroupMasks = signals;
                            lanes[i] = item;
                        }
                    if (!EntityManager.HasComponent<Updated>(member.m_TrafficLightMember))
                        EntityManager.AddComponent<Updated>(member.m_TrafficLightMember);
                }
            }
            m_TrafficLightToolSystem.SelectedPhaseIndex = newIndex;
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void RemoveCustomPhase(int index)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var phases) || index < 0 || index >= phases.Length)
                return;
            phases.RemoveAt(index);
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var members))
            {
                using var memberCopy = members.ToNativeArray(Allocator.Temp);
                foreach (var member in memberCopy)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(member.m_TrafficLightMember, false, out var edges))
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                            {
                                for (int bit = index; bit < 15; bit++)
                                    mask.signals[bit] = mask.signals[bit + 1];
                                mask.signals[15] = false;
                            }
                            item.m_GroupMasks = signals;
                            edges[i] = item;
                        }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(member.m_TrafficLightMember, false, out var lanes))
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                            {
                                for (int bit = index; bit < 15; bit++)
                                    mask.signals[bit] = mask.signals[bit + 1];
                                mask.signals[15] = false;
                            }
                            item.m_GroupMasks = signals;
                            lanes[i] = item;
                        }
                    if (!EntityManager.HasComponent<Updated>(member.m_TrafficLightMember))
                        EntityManager.AddComponent<Updated>(member.m_TrafficLightMember);
                }
            }
            m_TrafficLightToolSystem.SelectedPhaseIndex = -1;
            var groupEntity = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (EntityManager.TryGetComponent<TrafficLightGroup>(groupEntity, out var group))
            {
                group.m_State = TrafficLightState.None;
                group.m_ManualSignalGroup = 0;
                group.m_CurrentSignalGroup = 0;
                group.m_NextSignalGroup = 0;
                EntityManager.SetComponentData(groupEntity, group);
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void SwapCustomPhases(int first, int second)
        {
            if (
                !EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var phases)
                || first < 0
                || second < 0
                || first >= phases.Length
                || second >= phases.Length
                || first == second
            )
                return;
            var phase = phases[first];
            phases[first] = phases[second];
            phases[second] = phase;
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var members))
            {
                using var memberCopy = members.ToNativeArray(Allocator.Temp);
                foreach (var member in memberCopy)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(member.m_TrafficLightMember, false, out var edges))
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                (mask.signals[first], mask.signals[second]) = (mask.signals[second], mask.signals[first]);
                            item.m_GroupMasks = signals;
                            edges[i] = item;
                        }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(member.m_TrafficLightMember, false, out var lanes))
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            UITypes.SignalMasks signals = item.m_GroupMasks;
                            foreach (
                                var mask in new[]
                                {
                                    signals.car.straight,
                                    signals.car.left,
                                    signals.car.right,
                                    signals.car.uTurnLeft,
                                    signals.car.uTurnRight,
                                    signals.track.straight,
                                    signals.track.left,
                                    signals.track.right,
                                    signals.track.uTurnLeft,
                                    signals.track.uTurnRight,
                                    signals.pedestrian,
                                }
                            )
                                (mask.signals[first], mask.signals[second]) = (mask.signals[second], mask.signals[first]);
                            item.m_GroupMasks = signals;
                            lanes[i] = item;
                        }
                    if (!EntityManager.HasComponent<Updated>(member.m_TrafficLightMember))
                        EntityManager.AddComponent<Updated>(member.m_TrafficLightMember);
                }
            }
            if (m_TrafficLightToolSystem.SelectedPhaseIndex == first)
                m_TrafficLightToolSystem.SelectedPhaseIndex = second;
            else if (m_TrafficLightToolSystem.SelectedPhaseIndex == second)
                m_TrafficLightToolSystem.SelectedPhaseIndex = first;
            var groupEntity = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (EntityManager.TryGetComponent<TrafficLightGroup>(groupEntity, out var group))
            {
                group.m_State = TrafficLightState.None;
                group.m_ManualSignalGroup = 0;
                group.m_CurrentSignalGroup = 0;
                group.m_NextSignalGroup = 0;
                EntityManager.SetComponentData(groupEntity, group);
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void UpdateCustomPhase(int index, UITypes.CustomPhase input)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var phases) || index < 0 || index >= phases.Length)
                return;
            if (
                input.name == null
                || input.bindTemplate == null
                || Encoding.UTF8.GetByteCount(input.name) > 61
                || Encoding.UTF8.GetByteCount(input.bindTemplate) > 61
                || input.minimumDuration > ushort.MaxValue
                || input.maximumDuration > ushort.MaxValue
                || input.minimumDuration > input.maximumDuration
                || new[]
                {
                    input.targetDurationMultiplier,
                    input.turnsSinceLastRunExponent,
                    input.carLaneOccupiedMultiplier,
                    input.trackLaneOccupiedMultiplier,
                    input.pedestrianLaneOccupiedMultiplier,
                    input.weightedWaitingMultiplier,
                }.Any(value => float.IsNaN(value) || float.IsInfinity(value) || value < 0 || value > 100)
            )
            {
                Mod.s_Log.Warn($"Rejected invalid custom phase configuration at index {index}");
                return;
            }
            var phase = phases[index];
            bool updateBoundTemplate =
                input.bindWithTemplate
                && (phase.m_Options & CustomPhase.Options.BindWithTemplate) != 0
                && phase.m_BindTemplate != CustomPhaseTemplate.Default.m_Name
                && phase.m_BindTemplate.ToString() == input.bindTemplate;

            phase.m_Name = input.name;
            phase.m_BindTemplate = input.bindTemplate;
            phase.m_Options = (input.linkedWithNextPhase ? CustomPhase.Options.LinkedWithNextPhase : 0) | (input.bindWithTemplate ? CustomPhase.Options.BindWithTemplate : 0);
            phase.m_MinimumDuration = (ushort)input.minimumDuration;
            phase.m_MaximumDuration = (ushort)input.maximumDuration;
            phase.m_TargetDurationMultiplier = input.targetDurationMultiplier;
            phase.m_TurnsSinceLastRunExponent = input.turnsSinceLastRunExponent;
            phase.m_CarLaneOccupiedMultiplier = input.carLaneOccupiedMultiplier;
            phase.m_TrackLaneOccupiedMultiplier = input.trackLaneOccupiedMultiplier;
            phase.m_PedestrianLaneOccupiedMultiplier = input.pedestrianLaneOccupiedMultiplier;
            phase.m_WeightedWaitingMultiplier = input.weightedWaitingMultiplier;
            phases[index] = phase;

            if (updateBoundTemplate && Mod.s_Settings.CustomPhaseTemplates.Exists(template => template.name == input.bindTemplate))
                SaveCustomPhaseTemplate(index, input.bindTemplate);
        }

        private void UpdateTrafficLightGroup(UITypes.TrafficLightGroup input)
        {
            var entity = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (input.entity != entity || !EntityManager.TryGetComponent<TrafficLightGroup>(entity, out var group))
                return;
            if (input.name == null || Encoding.UTF8.GetByteCount(input.name) > 61)
            {
                Mod.s_Log.Warn("Rejected invalid traffic light group name.");
                return;
            }
            var index = input.manualPhaseIndex;
            if (index < -1 || (index >= 0 && (!EntityManager.TryGetBuffer<CustomPhase>(entity, true, out var phases) || index >= phases.Length)))
            {
                Mod.s_Log.Warn($"Rejected invalid manual phase index {index}.");
                return;
            }

            group.m_ManualSignalGroup = (byte)(index + 1);
            if (input.endPhasePrematurely)
                group.m_Options |= TrafficLightGroup.Options.EndPhasePrematurely;
            else
                group.m_Options &= ~TrafficLightGroup.Options.EndPhasePrematurely;
            EntityManager.SetComponentData(entity, group);

            if (input.name != (m_NameSystem.TryGetCustomName(entity, out var name) ? name : string.Empty))
                m_NameSystem.SetCustomName(entity, input.name);
        }

        private void SaveCustomPhaseTemplate(int index, string name)
        {
            if (
                string.IsNullOrWhiteSpace(name)
                || Encoding.UTF8.GetByteCount(name) > 61
                || name == CustomPhaseTemplate.Default.m_Name.ToString()
                || !EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var phases)
                || index < 0
                || index >= phases.Length
            )
            {
                Mod.s_Log.Warn($"Rejected invalid custom phase template at index {index}.");
                return;
            }

            var phase = phases[index];
            var template = new Models.Settings.SettingTypes.CustomPhaseTemplate
            {
                name = name,
                minimumDuration = phase.m_MinimumDuration,
                maximumDuration = phase.m_MaximumDuration,
                targetDurationMultiplier = phase.m_TargetDurationMultiplier,
                turnsSinceLastRunExponent = phase.m_TurnsSinceLastRunExponent,
                carLaneOccupiedMultiplier = phase.m_CarLaneOccupiedMultiplier,
                trackLaneOccupiedMultiplier = phase.m_TrackLaneOccupiedMultiplier,
                pedestrianLaneOccupiedMultiplier = phase.m_PedestrianLaneOccupiedMultiplier,
                weightedWaitingMultiplier = phase.m_WeightedWaitingMultiplier,
            };
            var templates = Mod.s_Settings.CustomPhaseTemplates;
            int templateIndex = templates.FindIndex(item => item.name == name);
            if (templateIndex < 0)
                templates.Add(template);
            else
                templates[templateIndex] = template;
            if (Mod.s_Settings.DefaultCustomPhaseTemplateName == name)
                Mod.s_Settings.DefaultCustomPhaseTemplate = template;
            Mod.s_Settings.Apply();
        }

        private void RemoveCustomPhaseTemplate(string name)
        {
            var templates = Mod.s_Settings.CustomPhaseTemplates;
            int index = templates.FindIndex(template => template.name == name);
            if (index < 0)
            {
                Mod.s_Log.Warn($"Could not find custom phase template '{name}' to remove.");
                return;
            }
            templates.RemoveAt(index);
            if (Mod.s_Settings.DefaultCustomPhaseTemplateName == name)
                Mod.s_Settings.DefaultCustomPhaseTemplate = CustomPhaseTemplate.Default;
            Mod.s_Settings.Apply();
        }
    }
}
