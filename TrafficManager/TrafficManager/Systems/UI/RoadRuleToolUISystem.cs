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
    public partial class RoadRuleToolUISystem : BaseModUISystem
    {
        private RoadRuleToolSystem m_RoadRuleToolSystem;
        private ReprocessMarkSystem m_ReprocessMarkSystem;

        private IEnumerable<IGrouping<int, (Entity subLane, Entity edge)>> GetRoadRuleLaneGroups(bool? slave = null)
        {
            var lanes = new List<(int index, Entity subLane, Entity edge)>();
            if (m_RoadRuleToolSystem.ChoosedEdgeCompositionInfo is EdgeUtils.EdgeCompositionInfo edgeCompositionInfo)
            {
                foreach (var edge in m_RoadRuleToolSystem.ChoosedEdges)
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

        private int GetRoadRuleToolState()
        {
            return (int)m_RoadRuleToolSystem.State;
        }

        private List<UITypes.RoadRuleEdge> GetRoadRuleToolEdges()
        {
            var output = new List<UITypes.RoadRuleEdge>();
            foreach (var entity in m_RoadRuleToolSystem.ChoosedEdges)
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
                        else
                        {
                            current.ReadFrom(m_RoadRuleToolSystem.ChoosedEdgeCompositionInfo.Value);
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
            m_RoadRuleToolSystem.ToggleSelectedLaneIndex(laneIndex);
        }

        private void ClearRoadRuleToolSelectedEdges()
        {
            m_RoadRuleToolSystem.ClearSelection();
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
                    EntityManager.AddComponentData(entity, laneRules);
                    EntityManager.AddComponent<Updated>(entity);
                }
            }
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
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_RoadRuleToolSystem = World.GetOrCreateSystemManaged<RoadRuleToolSystem>();
            m_ReprocessMarkSystem = World.GetOrCreateSystemManaged<ReprocessMarkSystem>();

            AddConditionalUpdateGetterValueBinding("GetRoadRuleToolState", GetRoadRuleToolState, () => true, interval: 1);
            AddConditionalUpdateGetterValueBinding(
                "GetRoadRuleToolEdges",
                GetRoadRuleToolEdges,
                () => m_RoadRuleToolSystem.State is not RoadRuleToolSystem.ToolState.Disabled,
                ref m_RoadRuleToolSystem.m_EventOnStateChanged,
                new ListWriter<UITypes.RoadRuleEdge>(),
                EqualityComparerUtils.ListEqualityComparer<UITypes.RoadRuleEdge>.Instance
            );
            AddConditionalUpdateGetterValueBinding(
                "GetRoadRuleToolLanes",
                GetRoadRuleToolLanes,
                () => m_RoadRuleToolSystem.State is not RoadRuleToolSystem.ToolState.Disabled,
                ref m_RoadRuleToolSystem.m_EventOnStateChanged,
                new ListWriter<UITypes.RoadRuleLane>(),
                EqualityComparerUtils.ListEqualityComparer<UITypes.RoadRuleLane>.Instance
            );
            AddConditionalUpdateGetterValueBinding(
                "GetRoadRuleToolMasterLanes",
                GetRoadRuleToolMasterLanes,
                () => m_RoadRuleToolSystem.State is not RoadRuleToolSystem.ToolState.Disabled,
                ref m_RoadRuleToolSystem.m_EventOnStateChanged,
                new ListWriter<UITypes.RoadRuleMasterLane>(),
                EqualityComparerUtils.ListEqualityComparer<UITypes.RoadRuleMasterLane>.Instance
            );
            AddConditionalUpdateGetterValueBinding(
                "GetRoadRuleToolSlaveLanes",
                GetRoadRuleToolSlaveLanes,
                () => m_RoadRuleToolSystem.State is not RoadRuleToolSystem.ToolState.Disabled,
                ref m_RoadRuleToolSystem.m_EventOnStateChanged,
                new ListWriter<UITypes.RoadRuleSlaveLane>(),
                EqualityComparerUtils.ListEqualityComparer<UITypes.RoadRuleSlaveLane>.Instance
            );
            AddConditionalUpdateGetterValueBinding(
                "GetRoadRuleToolSelectedLanes",
                GetRoadRuleToolSelectedLanes,
                () => m_RoadRuleToolSystem.State is not RoadRuleToolSystem.ToolState.Disabled,
                ref m_RoadRuleToolSystem.m_EventOnStateChanged,
                new ListWriter<int>(),
                EqualityComparerUtils.ListEqualityComparer<int>.Instance
            );

            AddTriggerBinding<int>("SetRoadRuleToolState", SetRoadRuleToolState);
            AddTriggerBinding<int>("ToggleRoadRuleToolSelectedLane", ToggleRoadRuleToolSelectedLane);
            AddTriggerBinding("ClearRoadRuleToolSelectedEdges", ClearRoadRuleToolSelectedEdges);
            AddTriggerBinding("UpdateRoadRuleToolLaneRules", UpdateRoadRuleToolLaneRules, new ListReader<UITypes.RoadRuleLane>());
            AddTriggerBinding("UpdateRoadRuleToolMasterLaneRules", UpdateRoadRuleToolMasterLaneRules, new ListReader<UITypes.RoadRuleMasterLane>());
            AddTriggerBinding("UpdateRoadRuleToolSlaveLaneRules", UpdateRoadRuleToolSlaveLaneRules, new ListReader<UITypes.RoadRuleSlaveLane>());
        }
    }
}
