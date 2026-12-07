using System;
using System.Collections.Generic;
using System.Linq;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Areas;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Models;
using TrafficManager.Models.UI;
using TrafficManager.Systems.Pathfind;
using TrafficManager.Systems.Tool;
using TrafficManager.Utils;
using Unity.Entities;
using CarLane = Game.Net.CarLane;
using SubLane = Game.Net.SubLane;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem
    {
        private RoadRuleToolSystem m_RoadRuleToolSystem;

        private ReprocessMarkSystem m_ReprocessMarkSystem;

        private GetterValueBinding<List<UITypes.RoadRuleEdge>> GetRoadRuleToolEdgesBinding { get; set; }

        private GetterValueBinding<List<UITypes.RoadRuleLane>> GetRoadRuleToolLanesBinding { get; set; }

        private GetterValueBinding<List<UITypes.RoadRuleMasterLane>> GetRoadRuleToolMasterLanesBinding { get; set; }

        private GetterValueBinding<List<UITypes.RoadRuleSlaveLane>> GetRoadRuleToolSlaveLanesBinding { get; set; }

        private GetterValueBinding<List<int>> GetRoadRuleToolSelectedLanesBinding { get; set; }

        private IEnumerable<IGrouping<int, (Entity subLane, Entity edge)>> GetRoadRuleLaneGroups(bool? slave = null)
        {
            var lanes = new List<(int index, Entity subLane, Entity edge)>();
            if (m_RoadRuleToolSystem.ChoosedEdgeCompositionInfo is EdgeUtils.EdgeCompositionInfo edgeCompositionInfo)
            {
                foreach (var edge in m_RoadRuleToolSystem.ChoosedEdgeList)
                {
                    if (!EntityManager.TryGetBuffer<SubLane>(edge, true, out var subLaneBuffer))
                    {
                        continue;
                    }

                    foreach (var subLane in subLaneBuffer)
                    {
                        if (!EntityManager.TryGetComponent<Lane>(subLane.m_SubLane, out var lane) || EntityManager.HasComponent<Game.Net.SecondaryLane>(subLane.m_SubLane))
                        {
                            continue;
                        }

                        int laneIndex = lane.m_MiddleNode.GetLaneIndex() & 0xff;
                        if (edgeCompositionInfo.m_LaneMap.TryGetValue(laneIndex, out var info) && (!slave.HasValue || slave.Value == info.m_IsSlave))
                        {
                            lanes.Add((laneIndex, subLane.m_SubLane, edge));
                        }
                    }
                }
            }
            return lanes.GroupBy(lane => lane.index, lane => (lane.subLane, lane.edge)).OrderBy(group => group.Key);
        }

        private void UpdateRoadRuleTool()
        {
            if (m_RoadRuleToolSystem.State is RoadRuleToolSystem.ToolState.EditLane or RoadRuleToolSystem.ToolState.EditLaneGroup)
            {
                GetRoadRuleToolSelectedLanesBinding.Update();
                GetRoadRuleToolEdgesBinding.Update();
                GetRoadRuleToolLanesBinding.Update();
            }
            if (m_RoadRuleToolSystem.State is RoadRuleToolSystem.ToolState.EditLane)
            {
                GetRoadRuleToolSlaveLanesBinding.Update();
            }
            if (m_RoadRuleToolSystem.State is RoadRuleToolSystem.ToolState.EditLaneGroup)
            {
                GetRoadRuleToolMasterLanesBinding.Update();
            }
        }

        private void AddRoadRuleBindings()
        {
            m_RoadRuleToolSystem = World.GetOrCreateSystemManaged<RoadRuleToolSystem>();
            m_ReprocessMarkSystem = World.GetOrCreateSystemManaged<ReprocessMarkSystem>();

            AddUpdateBinding(new GetterValueBinding<int>(nameof(TrafficManager), "GetRoadRuleToolState", GetRoadRuleToolState));

            AddBinding(
                GetRoadRuleToolEdgesBinding = new GetterValueBinding<List<UITypes.RoadRuleEdge>>(
                    nameof(TrafficManager),
                    "GetRoadRuleToolEdges",
                    GetRoadRuleToolEdges,
                    new ListWriter<UITypes.RoadRuleEdge>()
                )
            );
            AddBinding(
                GetRoadRuleToolLanesBinding = new GetterValueBinding<List<UITypes.RoadRuleLane>>(
                    nameof(TrafficManager),
                    "GetRoadRuleToolLanes",
                    GetRoadRuleToolLanes,
                    new ListWriter<UITypes.RoadRuleLane>()
                )
            );
            AddBinding(
                GetRoadRuleToolMasterLanesBinding = new GetterValueBinding<List<UITypes.RoadRuleMasterLane>>(
                    nameof(TrafficManager),
                    "GetRoadRuleToolMasterLanes",
                    GetRoadRuleToolMasterLanes,
                    new ListWriter<UITypes.RoadRuleMasterLane>()
                )
            );
            AddBinding(
                GetRoadRuleToolSlaveLanesBinding = new GetterValueBinding<List<UITypes.RoadRuleSlaveLane>>(
                    nameof(TrafficManager),
                    "GetRoadRuleToolSlaveLanes",
                    GetRoadRuleToolSlaveLanes,
                    new ListWriter<UITypes.RoadRuleSlaveLane>()
                )
            );
            AddBinding(
                GetRoadRuleToolSelectedLanesBinding = new GetterValueBinding<List<int>>(
                    nameof(TrafficManager),
                    "GetRoadRuleToolSelectedLanes",
                    GetRoadRuleToolSelectedLanes,
                    new ListWriter<int>()
                )
            );

            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "SetRoadRuleToolState", SetRoadRuleToolState));
            AddBinding(new TriggerBinding<int>(nameof(TrafficManager), "ToggleRoadRuleToolSelectedLane", ToggleRoadRuleToolSelectedLane));
            AddBinding(new TriggerBinding(nameof(TrafficManager), "ClearRoadRuleToolSelectedEdges", ClearRoadRuleToolSelectedEdges));
            AddBinding(
                new TriggerBinding<List<UITypes.RoadRuleLane>>(
                    nameof(TrafficManager),
                    "UpdateRoadRuleToolLaneRules",
                    UpdateRoadRuleToolLaneRules,
                    new ListReader<UITypes.RoadRuleLane>()
                )
            );
            AddBinding(
                new TriggerBinding<List<UITypes.RoadRuleMasterLane>>(
                    nameof(TrafficManager),
                    "UpdateRoadRuleToolMasterLaneRules",
                    UpdateRoadRuleToolMasterLaneRules,
                    new ListReader<UITypes.RoadRuleMasterLane>()
                )
            );
            AddBinding(
                new TriggerBinding<List<UITypes.RoadRuleSlaveLane>>(
                    nameof(TrafficManager),
                    "UpdateRoadRuleToolSlaveLaneRules",
                    UpdateRoadRuleToolSlaveLaneRules,
                    new ListReader<UITypes.RoadRuleSlaveLane>()
                )
            );
        }

        private int GetRoadRuleToolState()
        {
            return (int)m_RoadRuleToolSystem.State;
        }

        private List<UITypes.RoadRuleEdge> GetRoadRuleToolEdges()
        {
            var output = new List<UITypes.RoadRuleEdge>();
            foreach (var entity in m_RoadRuleToolSystem.ChoosedEdgeList)
            {
                if (EntityManager.TryGetComponent<EdgeGeometry>(entity, out var geometry))
                {
                    var edge = new UITypes.RoadRuleEdge();
                    edge.ReadFrom(entity, geometry);
                    output.Add(edge);
                }
            }
            return output;
        }

        private List<UITypes.RoadRuleLane> GetRoadRuleToolLanes()
        {
            return GetRoadRuleLaneGroups()
                .Select(group =>
                {
                    var outputItem = new UITypes.RoadRuleLane();
                    var initialized = false;
                    foreach (var item in group)
                    {
                        var current = new UITypes.RoadRuleLane();
                        if (EntityManager.TryGetComponent<LaneRules>(item.subLane, out var laneRules))
                        {
                            current.ReadFrom(laneRules);
                        }
                        else if (EntityManager.TryGetComponent<CarLane>(item.subLane, out var carLane))
                        {
                            current.ReadFrom(carLane);
                        }
                        if (initialized)
                        {
                            outputItem.Merge(current);
                        }
                        else
                        {
                            current.ReadFrom(group.Key, m_RoadRuleToolSystem.ChoosedEdgeCompositionInfo.Value);
                            outputItem = current;
                            initialized = true;
                        }
                    }
                    return outputItem;
                })
                .ToList();
        }

        private List<UITypes.RoadRuleMasterLane> GetRoadRuleToolMasterLanes()
        {
            return GetRoadRuleLaneGroups(false)
                .Select(group =>
                {
                    var outputItem = new UITypes.RoadRuleMasterLane();
                    var initialized = false;
                    foreach (var item in group)
                    {
                        var current = new UITypes.RoadRuleMasterLane();
                        if (EntityManager.TryGetComponent<MasterLaneRules>(item.subLane, out var masterLaneRules))
                        {
                            current.ReadFrom(masterLaneRules);
                        }
                        if (initialized)
                        {
                            outputItem.Merge(current);
                        }
                        else
                        {
                            current.ReadFrom(group.Key);
                            outputItem = current;
                            initialized = true;
                        }
                    }
                    return outputItem;
                })
                .ToList();
        }

        private List<UITypes.RoadRuleSlaveLane> GetRoadRuleToolSlaveLanes()
        {
            return GetRoadRuleLaneGroups(true)
                .Select(group =>
                {
                    var outputItem = new UITypes.RoadRuleSlaveLane();
                    var initialized = false;
                    foreach (var item in group)
                    {
                        var current = new UITypes.RoadRuleSlaveLane();
                        if (EntityManager.TryGetComponent<SlaveLaneRules>(item.subLane, out var slaveLaneRules))
                        {
                            current.ReadFrom(slaveLaneRules);
                        }
                        if (initialized)
                        {
                            outputItem.Merge(current);
                        }
                        else
                        {
                            current.ReadFrom(group.Key);
                            outputItem = current;
                            initialized = true;
                        }
                    }
                    return outputItem;
                })
                .ToList();
        }

        private List<int> GetRoadRuleToolSelectedLanes()
        {
            return m_RoadRuleToolSystem.SelectedLaneIndices.OrderBy(index => index).ToList();
        }

        private void SetRoadRuleToolState(int state)
        {
            m_RoadRuleToolSystem.State = (RoadRuleToolSystem.ToolState)state;
        }

        private void ToggleRoadRuleToolSelectedLane(int laneIndex)
        {
            if (m_RoadRuleToolSystem.SelectedLaneIndices.Contains(laneIndex))
            {
                m_RoadRuleToolSystem.SelectedLaneIndices.Remove(laneIndex);
            }
            else
            {
                m_RoadRuleToolSystem.SelectedLaneIndices.Add(laneIndex);
            }
            GetRoadRuleToolSelectedLanesBinding.Update();
        }

        private void ClearRoadRuleToolSelectedEdges()
        {
            m_RoadRuleToolSystem.ChoosedEdgeList.Clear();
            m_RoadRuleToolSystem.SelectedLaneIndices.Clear();
            GetRoadRuleToolSelectedLanesBinding.Update();
            GetRoadRuleToolEdgesBinding.Update();
            GetRoadRuleToolLanesBinding.Update();
            GetRoadRuleToolMasterLanesBinding.Update();
            GetRoadRuleToolSlaveLanesBinding.Update();
        }

        private void UpdateRoadRuleToolLaneRules(List<UITypes.RoadRuleLane> input)
        {
            var groups = GetRoadRuleLaneGroups().ToDictionary(group => group.Key);
            foreach (var lane in input)
            {
                foreach (var (entity, _) in groups[lane.LaneIndex])
                {
                    EntityManager.TryGetComponent<LaneRules>(entity, out var laneRules);
                    lane.ApplyTo(ref laneRules);
                    if (laneRules.Equals(new LaneRules()))
                    {
                        EntityManager.RemoveComponent<LaneRules>(entity);
                    }
                    else
                    {
                        EntityManager.AddComponentData(entity, laneRules);
                    }
                    EntityManager.AddComponent<Updated>(entity);
                }
            }
            GetRoadRuleToolLanesBinding.Update();
        }

        private void UpdateRoadRuleToolMasterLaneRules(List<UITypes.RoadRuleMasterLane> input)
        {
            var groups = GetRoadRuleLaneGroups(false).ToDictionary(group => group.Key);
            foreach (var lane in input)
            {
                foreach (var (entity, _) in groups[lane.LaneIndex])
                {
                    EntityManager.TryGetComponent<MasterLaneRules>(entity, out var masterLaneRules);
                    lane.ApplyTo(ref masterLaneRules);
                    if (masterLaneRules.Equals(new MasterLaneRules()))
                    {
                        EntityManager.RemoveComponent<MasterLaneRules>(entity);
                    }
                    else
                    {
                        EntityManager.AddComponentData(entity, masterLaneRules);
                    }
                    EntityManager.AddComponent<Updated>(entity);
                }
            }
            m_ReprocessMarkSystem.Reprocess = true;
            GetRoadRuleToolMasterLanesBinding.Update();
        }

        private void UpdateRoadRuleToolSlaveLaneRules(List<UITypes.RoadRuleSlaveLane> input)
        {
            var groups = GetRoadRuleLaneGroups(true).ToDictionary(group => group.Key);
            foreach (var lane in input)
            {
                foreach (var (entity, _) in groups[lane.LaneIndex])
                {
                    EntityManager.TryGetComponent<SlaveLaneRules>(entity, out var slaveLaneRules);
                    lane.ApplyTo(ref slaveLaneRules);
                    if (slaveLaneRules.Equals(new SlaveLaneRules()))
                    {
                        EntityManager.RemoveComponent<SlaveLaneRules>(entity);
                    }
                    else
                    {
                        EntityManager.AddComponentData(entity, slaveLaneRules);
                    }
                    EntityManager.AddComponent<Updated>(entity);
                }
            }
            GetRoadRuleToolSlaveLanesBinding.Update();
        }
    }
}
