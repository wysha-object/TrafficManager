using System;
using System.Collections.Generic;
using Colossal.Entities;
using Colossal.UI.Binding;
using Game.Common;
using Game.Prefabs;
using Game.Routes;
using Game.UI.InGame;
using TrafficManager.Components;
using TrafficManager.Models.UI;
using TrafficManager.Utils;
using Unity.Entities;

namespace TrafficManager.Systems.UI
{
    public partial class BoardingToolUISystem : BaseModUISystem
    {
        private SelectedInfoUISystem m_SelectedInfoUISystem;

        private List<UITypes.Waypoint> GetWaypoints(Entity input)
        {
            var output = new List<UITypes.Waypoint>();
            if (
                EntityManager.TryGetBuffer(input, true, out DynamicBuffer<RouteWaypoint> routeWaypointBuffer)
                && EntityManager.TryGetComponent<PrefabRef>(input, out var prefabRef)
                && EntityManager.HasComponent<TransportLineData>(prefabRef.m_Prefab)
            )
            {
                for (int i = 0; i < routeWaypointBuffer.Length; i++)
                {
                    var routeWaypoint = routeWaypointBuffer[i];
                    if (EntityManager.TryGetComponent(routeWaypoint.m_Waypoint, out Connected connected))
                    {
                        var stop = connected.m_Connected;
                        var isSelected = false;
                        while (true)
                        {
                            if (Equals(stop, m_SelectedInfoUISystem.selectedEntity))
                            {
                                isSelected = true;
                                break;
                            }
                            if (!EntityManager.TryGetComponent(stop, out Owner owner))
                            {
                                break;
                            }
                            if (EntityManager.HasComponent<TransportStation>(stop) && !EntityManager.HasComponent<TransportStation>(owner.m_Owner))
                            {
                                break;
                            }
                            stop = owner.m_Owner;
                        }
                        if (isSelected)
                        {
                            if (!EntityManager.TryGetComponent(routeWaypoint.m_Waypoint, out CustomWaypoint customWaypoint))
                            {
                                customWaypoint = new CustomWaypoint();
                            }

                            var outputItem = new UITypes.Waypoint();
                            outputItem.ReadFrom(routeWaypoint.m_Waypoint, customWaypoint);
                            output.Add(outputItem);
                        }
                    }
                }
            }
            return output;
        }

        private void SetWaypoint(UITypes.Waypoint input)
        {
            EntityCommandBuffer commandBuffer = new EntityCommandBuffer(Unity.Collections.Allocator.Temp);
            if (!EntityManager.TryGetComponent(input.CustomWaypoint, out CustomWaypoint customWaypoint))
            {
                customWaypoint = new CustomWaypoint();
            }
            input.ApplyTo(ref customWaypoint);
            if (customWaypoint.Equals(new CustomWaypoint()))
            {
                EntityManager.RemoveComponent<CustomWaypoint>(input.CustomWaypoint);
            }
            else
            {
                EntityManager.AddComponentData(input.CustomWaypoint, customWaypoint);
            }

            if (
                EntityManager.TryGetComponent<Owner>(input.CustomWaypoint, out var owner)
                && EntityManager.TryGetBuffer<RouteWaypoint>(owner.m_Owner, true, out var routeWaypointBuffer)
                && EntityManager.TryGetBuffer<RouteSegment>(owner.m_Owner, true, out var routeSegmentBuffer)
            )
            {
                if (m_SelectedInfoUISystem.selectedEntity != Entity.Null)
                {
                    commandBuffer.AddComponent(m_SelectedInfoUISystem.selectedEntity, new Updated());
                }
                commandBuffer.AddComponent(owner.m_Owner, new Updated());
                for (int i = 0; i < routeWaypointBuffer.Length; i++)
                {
                    commandBuffer.AddComponent(routeWaypointBuffer[i].m_Waypoint, new Updated());
                    commandBuffer.AddComponent(routeSegmentBuffer[i].m_Segment, new Updated());
                }
            }
            commandBuffer.Playback(EntityManager);
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_SelectedInfoUISystem = World.GetOrCreateSystemManaged<SelectedInfoUISystem>();

            Action eventSelectionChanged = null;
            AddConditionalUpdateGetterMapBinding<Entity, List<UITypes.Waypoint>>(
                "GetWaypoints",
                GetWaypoints,
                () => m_SelectedInfoUISystem.selectedEntity != Entity.Null,
                ref eventSelectionChanged,
                valueWriter: new ListWriter<UITypes.Waypoint>(),
                comparer: EqualityComparerUtils.ListEqualityComparer<UITypes.Waypoint>.Instance
            );
            m_SelectedInfoUISystem.eventSelectionChanged += (_, _, _) => eventSelectionChanged?.Invoke();

            AddTriggerBinding<UITypes.Waypoint>("SetWaypoint", SetWaypoint);
        }
    }
}
