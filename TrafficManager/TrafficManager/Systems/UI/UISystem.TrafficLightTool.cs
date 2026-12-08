using System.Collections.Generic;
using System.Linq;
using System.Text;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Common;
using Game.Net;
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
        private GetterValueBinding<List<UITypes.TrafficLightMember>> GetTrafficLightMembersBinding { get; set; }
        private GetterValueBinding<List<UITypes.CustomPhase>> GetCustomPhasesBinding { get; set; }
        private GetterValueBinding<List<UITypes.CustomPhase>> GetCustomPhaseTemplatesBinding { get; set; }
        private GetterValueBinding<string> GetDefaultCustomPhaseTemplateNameBinding { get; set; }

        private void UpdateSignalMasksCount(Entity lane, ref SignValues<int> count)
        {
            if (EntityManager.TryGetComponent<Game.Net.CarLane>(lane, out var carLane))
            {
                if ((carLane.m_Flags & CarLaneFlags.TurnLeft) != 0)
                {
                    count.m_Car.m_Left++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.TurnRight) != 0)
                {
                    count.m_Car.m_Right++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.UTurnLeft) != 0)
                {
                    count.m_Car.m_UTurnLeft++;
                }
                else if ((carLane.m_Flags & CarLaneFlags.UTurnRight) != 0)
                {
                    count.m_Car.m_UTurnRight++;
                }
                else
                {
                    count.m_Car.m_Straight++;
                }
            }
            if (EntityManager.TryGetComponent<Game.Net.TrackLane>(lane, out var trackLane))
            {
                if ((trackLane.m_Flags & (TrackLaneFlags.TurnLeft)) != 0)
                {
                    count.m_Track.m_Left++;
                }
                else if ((trackLane.m_Flags & (TrackLaneFlags.TurnRight)) != 0)
                {
                    count.m_Track.m_Right++;
                }
                else
                {
                    count.m_Track.m_Straight++;
                }
            }
            if (
                EntityManager.TryGetComponent<Game.Net.PedestrianLane>(lane, out var pedestrianLane)
                && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) == PedestrianLaneFlags.Crosswalk)
            )
            {
                count.m_Pedestrian++;
            }
        }

        private void UpdateTrafficLightTool()
        {
            if (m_TrafficLightToolSystem.State is TrafficLightToolSystem.ToolState.ChooseGroup or TrafficLightToolSystem.ToolState.Editing)
            {
                GetTrafficLightMembersBinding.Update();
                GetCustomPhasesBinding.Update();
                GetCustomPhaseTemplatesBinding.Update();
                GetDefaultCustomPhaseTemplateNameBinding.Update();
            }
        }

        private void AddTrafficLightToolBindings()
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
            AddBinding(new TriggerBinding(nameof(TrafficManager), "AddCustomPhase", AddCustomPhase));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "CopyCustomPhase", CopyCustomPhase));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "RemoveCustomPhase", RemoveCustomPhase));
            AddBinding(new TriggerBinding<int, int>(nameof(TrafficManager), "SwapCustomPhases", SwapCustomPhases));
            AddBinding(new TriggerBinding<int, UITypes.CustomPhase>(nameof(TrafficManager), "UpdateCustomPhase", UpdateCustomPhase));
            AddBinding(new TriggerBinding<UITypes.TrafficLightGroup>(nameof(TrafficManager), "UpdateTrafficLightGroup", UpdateTrafficLightGroup));
            AddBinding(new TriggerBinding<UITypes.CustomPhase>(nameof(TrafficManager), "SaveCustomPhaseTemplate", SaveCustomPhaseTemplate));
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
            Entity selectedGroup = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (!EntityManager.TryGetComponent<TrafficLightGroup>(selectedGroup, out var trafficLightGroup))
            {
                return null;
            }
            var output = new UITypes.TrafficLightGroup();
            output.ReadFrom(selectedGroup, m_NameSystem.TryGetCustomName(selectedGroup, out var name) ? name : string.Empty, trafficLightGroup);
            return output;
        }

        private List<UITypes.TrafficLightEdge> GetTrafficLightToolEdges()
        {
            var output = new List<UITypes.TrafficLightEdge>();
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

                            var outputItem = new UITypes.TrafficLightEdge();
                            outputItem.ReadFrom(nodeEdgeGroupMasks, trafficLightMemberRef.m_TrafficLightMember, position, width);

                            SignValues<int> count = new SignValues<int>();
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
                                if (!nodeEdgeGroupMasks.m_Edge.Equals(sourceEdge))
                                {
                                    continue;
                                }
                                UpdateSignalMasksCount(kvp.Key, ref count);
                            }
                            outputItem.ReadFrom(count);

                            output.Add(outputItem);
                        }
                    }
                }
            }
            return output;
        }

        private List<UITypes.TrafficLightLane> GetTrafficLightToolLanes()
        {
            var output = new List<UITypes.TrafficLightLane>();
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

                        var outputItem = new UITypes.TrafficLightLane();
                        outputItem.ReadFrom(nodeSubLaneGroupMasks, trafficLightMemberRef.m_TrafficLightMember, position);

                        SignValues<int> count = new SignValues<int>();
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
                            if (!nodeSubLaneGroupMasks.m_SubLane.Equals(sourceSubLane))
                            {
                                continue;
                            }
                            UpdateSignalMasksCount(kvp.Key, ref count);
                        }
                        outputItem.ReadFrom(count);

                        output.Add(outputItem);
                    }
                }
            }
            return output;
        }

        private List<UITypes.TrafficLightMember> GetTrafficLightMembers()
        {
            var output = new List<UITypes.TrafficLightMember>();
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var buffer))
            {
                foreach (var member in buffer)
                {
                    var entity = member.m_TrafficLightMember;
                    if (EntityManager.TryGetComponent<Node>(entity, out var node))
                        output.Add(new UITypes.TrafficLightMember { entity = entity, position = node.m_Position });
                }
            }
            return output;
        }

        private List<UITypes.CustomPhase> GetCustomPhases()
        {
            var output = new List<UITypes.CustomPhase>();
            if (EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var buffer))
            {
                foreach (var phase in buffer)
                {
                    var outputItem = new UITypes.CustomPhase();
                    outputItem.ReadFrom(phase);
                    output.Add(outputItem);
                }
            }
            return output;
        }

        private List<UITypes.CustomPhase> GetCustomPhaseTemplates()
        {
            return Mod
                .s_Settings.GetCustomPhaseTemplateList()
                .Select(template =>
                {
                    var outputItem = new UITypes.CustomPhase();
                    outputItem.ReadFrom(template);
                    return outputItem;
                })
                .ToList();
        }

        private string GetDefaultCustomPhaseTemplateName()
        {
            return Mod.s_Settings.DefaultCustomPhaseTemplateName;
        }

        private void SetTrafficLightToolState(int input)
        {
            var state = (TrafficLightToolSystem.ToolState)input;
            m_TrafficLightToolSystem.State = state;
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void SetTrafficLightToolSelectedPhaseIndex(int selectedPhaseIndex)
        {
            m_TrafficLightToolSystem.SelectedPhaseIndex = selectedPhaseIndex;
        }

        private void UpdatetTrafficLightEdge(UITypes.TrafficLightEdge edge)
        {
            if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(edge.Member, false, out var nodeEdgeGroupMasksBuffer))
            {
                for (int i = 0; i < nodeEdgeGroupMasksBuffer.Length; i++)
                {
                    var item = nodeEdgeGroupMasksBuffer[i];
                    if (item.m_Edge.Equals(edge.Edge))
                    {
                        edge.ApplyTo(ref item);
                        nodeEdgeGroupMasksBuffer[i] = item;
                        break;
                    }
                }
                EntityManager.AddComponentData(edge.Member, new Updated());
                GetTrafficLightToolEdgesBinding.Update();
            }
        }

        private void UpdatetTrafficLightLane(UITypes.TrafficLightLane lane)
        {
            if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(lane.Member, false, out var nodeSubLaneGroupMasksBuffer))
            {
                for (int i = 0; i < nodeSubLaneGroupMasksBuffer.Length; i++)
                {
                    var item = nodeSubLaneGroupMasksBuffer[i];
                    if (item.m_SubLane.Equals(lane.SubLane))
                    {
                        lane.ApplyTo(ref item);
                        nodeSubLaneGroupMasksBuffer[i] = item;
                        break;
                    }
                }
                EntityManager.AddComponentData(lane.Member, new Updated());
                GetTrafficLightToolLanesBinding.Update();
            }
        }

        private void AddCustomPhase()
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            if (customPhaseBuffer.Length >= 16)
            {
                return;
            }
            int newIndex = customPhaseBuffer.Length;
            CustomPhaseTemplate template = Mod.s_Settings.DefaultCustomPhaseTemplate;
            customPhaseBuffer.Add(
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
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var edges))
                    {
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.SetBit(mask, newIndex, false));
                            edges[i] = item;
                        }
                    }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var lanes))
                    {
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.SetBit(mask, newIndex, false));
                            lanes[i] = item;
                        }
                    }
                    EntityManager.AddComponent<Updated>(trafficLightMemberRef.m_TrafficLightMember);
                }
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void CopyCustomPhase(int index)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            if (customPhaseBuffer.Length >= 16)
            {
                return;
            }
            int newIndex = customPhaseBuffer.Length;
            var phase = customPhaseBuffer[index];
            customPhaseBuffer.Add(phase);
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var edges))
                    {
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.CopyBit(mask, mask, index, newIndex));
                            edges[i] = item;
                        }
                    }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var lanes))
                    {
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.CopyBit(mask, mask, index, newIndex));
                            lanes[i] = item;
                        }
                    }
                    EntityManager.AddComponent<Updated>(trafficLightMemberRef.m_TrafficLightMember);
                }
            }
            m_TrafficLightToolSystem.SelectedPhaseIndex = newIndex;
            if (EntityManager.TryGetComponent<TrafficLightGroup>(m_TrafficLightToolSystem.SelectedGroupEntity, out var group))
            {
                group.m_State = TrafficLightState.None;
                group.m_ManualSignalGroup = 0;
                group.m_CurrentSignalGroup = 0;
                group.m_NextSignalGroup = 0;
                EntityManager.SetComponentData(m_TrafficLightToolSystem.SelectedGroupEntity, group);
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void RemoveCustomPhase(int index)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            customPhaseBuffer.RemoveAt(index);
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var edges))
                    {
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.RemoveBit(mask, index));
                            edges[i] = item;
                        }
                    }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var lanes))
                    {
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            item.m_GroupMasks.ForEach(mask => mask = MaskUtils.RemoveBit(mask, index));
                            lanes[i] = item;
                        }
                    }
                    EntityManager.AddComponent<Updated>(trafficLightMemberRef.m_TrafficLightMember);
                }
            }
            m_TrafficLightToolSystem.SelectedPhaseIndex = -1;
            if (EntityManager.TryGetComponent<TrafficLightGroup>(m_TrafficLightToolSystem.SelectedGroupEntity, out var group))
            {
                group.m_State = TrafficLightState.None;
                group.m_ManualSignalGroup = 0;
                group.m_CurrentSignalGroup = 0;
                group.m_NextSignalGroup = 0;
                EntityManager.SetComponentData(m_TrafficLightToolSystem.SelectedGroupEntity, group);
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void SwapCustomPhases(int first, int second)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            var tmp = customPhaseBuffer[first];
            customPhaseBuffer[first] = customPhaseBuffer[second];
            customPhaseBuffer[second] = tmp;
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(m_TrafficLightToolSystem.SelectedGroupEntity, true, out var trafficLightMemberRefBuffer))
            {
                foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                {
                    if (EntityManager.TryGetBuffer<NodeEdgeGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var edges))
                    {
                        for (int i = 0; i < edges.Length; i++)
                        {
                            var item = edges[i];
                            item.m_GroupMasks.ForEach(mask => MaskUtils.SwapBit(mask, first, second));
                            edges[i] = item;
                        }
                    }
                    if (EntityManager.TryGetBuffer<NodeSubLaneGroupMasks>(trafficLightMemberRef.m_TrafficLightMember, false, out var lanes))
                    {
                        for (int i = 0; i < lanes.Length; i++)
                        {
                            var item = lanes[i];
                            item.m_GroupMasks.ForEach(mask => MaskUtils.SwapBit(mask, first, second));
                            lanes[i] = item;
                        }
                    }
                    EntityManager.AddComponent<Updated>(trafficLightMemberRef.m_TrafficLightMember);
                }
            }
            m_TrafficLightToolSystem.SelectedPhaseIndex = second;
            if (EntityManager.TryGetComponent<TrafficLightGroup>(m_TrafficLightToolSystem.SelectedGroupEntity, out var group))
            {
                group.m_State = TrafficLightState.None;
                group.m_ManualSignalGroup = 0;
                group.m_CurrentSignalGroup = 0;
                group.m_NextSignalGroup = 0;
                EntityManager.SetComponentData(m_TrafficLightToolSystem.SelectedGroupEntity, group);
            }
            GetTrafficLightToolEdgesBinding.Update();
            GetTrafficLightToolLanesBinding.Update();
        }

        private void UpdateCustomPhase(int index, UITypes.CustomPhase input)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            var customPhase = customPhaseBuffer[index];
            input.ApplyTo(ref customPhase);
            if (customPhase.m_Options.HasFlag(CustomPhase.Options.BindWithTemplate) && customPhase.m_BindTemplate != CustomPhaseTemplate.Default.m_Name)
            {
                var templateList = Mod.s_Settings.GetCustomPhaseTemplateList();
                int templateIndex = templateList.FindIndex(item => item.m_Name == customPhase.m_BindTemplate);
                if (templateIndex >= 0)
                {
                    var template = templateList[templateIndex];
                    input.ApplyTo(ref template);
                    Mod.s_Settings.SaveCustomPhaseTemplate(template);
                }
            }
            customPhaseBuffer[index] = customPhase;
        }

        private void UpdateTrafficLightGroup(UITypes.TrafficLightGroup input)
        {
            var selectedGroup = m_TrafficLightToolSystem.SelectedGroupEntity;
            if (!EntityManager.TryGetComponent<TrafficLightGroup>(selectedGroup, out var trafficLightGroup))
            {
                return;
            }
            input.ApplyTo(ref trafficLightGroup);
            EntityManager.SetComponentData(selectedGroup, trafficLightGroup);
            m_NameSystem.SetCustomName(selectedGroup, input.Name);
        }

        private void SaveCustomPhaseTemplate(UITypes.CustomPhase input)
        {
            if (!EntityManager.TryGetBuffer<CustomPhase>(m_TrafficLightToolSystem.SelectedGroupEntity, false, out var customPhaseBuffer))
            {
                return;
            }
            var template = new CustomPhaseTemplate();
            input.ApplyTo(ref template);
            Mod.s_Settings.SaveCustomPhaseTemplate(template);
        }

        private void RemoveCustomPhaseTemplate(string name)
        {
            Mod.s_Settings.RemoveCustomPhaseTemplate(name);
        }
    }
}
