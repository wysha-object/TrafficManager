using Colossal.Entities;
using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Rendering;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Systems.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace TrafficManager.Systems.Tool
{
    public partial class TrafficLightToolSystem
    {
        private void DrawNodeOutline(Entity node, Color color, float lineWidth, float offsetLength)
        {
            var overlayBuffer = m_OverlayRenderSystem.GetBuffer(out JobHandle deps);
            deps.Complete();
            if (EntityManager.TryGetBuffer<ConnectedEdge>(node, true, out var connectedEdges))
            {
                for (var i = 0; i < connectedEdges.Length; i++)
                {
                    ConnectedEdge edge = connectedEdges[i];
                    bool isNearEnd = node == EntityManager.GetComponentData<Edge>(edge.m_Edge).m_End;
                    EdgeGeometry edgeGeometry = EntityManager.GetComponentData<EdgeGeometry>(edge.m_Edge);
                    Segment edgeSegment = !isNearEnd ? edgeGeometry.m_Start : edgeGeometry.m_End;
                    if (offsetLength > 0f && math.all(edgeSegment.m_Length > 0f))
                    {
                        // more or less the offset length :)
                        float2 offsetFrac = math.clamp(offsetLength / edgeSegment.m_Length, float2.zero, new float2(1f));
                        float4 cut = new float4(
                            math.select(new float2(0f, offsetFrac.x), new float2(1f - offsetFrac.x, 1f), isNearEnd),
                            math.select(new float2(0f, offsetFrac.y), new float2(1f - offsetFrac.y, 1f), isNearEnd)
                        );
                        Bezier4x3 leftToCorner = MathUtils.Cut(edgeSegment.m_Left, cut.xy);
                        Bezier4x3 rightToCorner = MathUtils.Cut(edgeSegment.m_Right, cut.zw);
                        float3 leftCorner = math.select(leftToCorner.a, leftToCorner.d, !isNearEnd);
                        float3 rightCorner = math.select(rightToCorner.a, rightToCorner.d, !isNearEnd);
                        overlayBuffer.DrawLine(color, color, 0, 0, new Line3.Segment(leftCorner, rightCorner), lineWidth, 1);
                        overlayBuffer.DrawCurve(color, color, 0, 0, leftToCorner, lineWidth, 1);
                        overlayBuffer.DrawCurve(color, color, 0, 0, rightToCorner, lineWidth, 1);
                    }
                    else
                    {
                        overlayBuffer.DrawLine(
                            color,
                            color,
                            0,
                            0,
                            new Line3.Segment(
                                math.select(edgeSegment.m_Left.a, edgeSegment.m_Left.d, isNearEnd),
                                math.select(edgeSegment.m_Right.a, edgeSegment.m_Right.d, isNearEnd)
                            ),
                            lineWidth,
                            1
                        );
                    }

                    EdgeNodeGeometry edgeNodeGeometry = !isNearEnd
                        ? EntityManager.GetComponentData<StartNodeGeometry>(edge.m_Edge).m_Geometry
                        : EntityManager.GetComponentData<EndNodeGeometry>(edge.m_Edge).m_Geometry;
                    overlayBuffer.DrawCurve(color, color, 0, 0, edgeNodeGeometry.m_Left.m_Left, lineWidth, 1);
                    overlayBuffer.DrawCurve(color, color, 0, 0, edgeNodeGeometry.m_Right.m_Right, lineWidth, 1);
                    if (edgeNodeGeometry.m_MiddleRadius > 0)
                    {
                        overlayBuffer.DrawCurve(color, color, 0, 0, edgeNodeGeometry.m_Left.m_Right, lineWidth, 1);
                        overlayBuffer.DrawCurve(color, color, 0, 0, edgeNodeGeometry.m_Right.m_Left, lineWidth, 1);
                    }
                }
            }
        }

        private void DrawIcons()
        {
            if (State == ToolState.ChooseGroup || State == ToolState.AddMember)
            {
                using var trafficLightArray = SystemAPI.QueryBuilder().WithAll<TrafficLights>().WithNone<TrafficLightMember>().Build().ToEntityArray(Allocator.Temp);
                foreach (var item in trafficLightArray)
                {
                    m_IconRenderSystem.DrawIcon(item, IconRenderSystem.Icon.TrafficLight);
                }
            }

            if (State == ToolState.ChooseGroup)
            {
                using var trafficLightMemberArray = SystemAPI.QueryBuilder().WithAll<TrafficLightMember>().Build().ToEntityArray(Allocator.Temp);
                bool hasSelectedMembers =
                    EntityManager.TryGetBuffer<TrafficLightMemberRef>(SelectedGroupEntity, true, out var trafficLightMemberBuffer) && trafficLightMemberBuffer.Length > 0;
                if (!hasSelectedMembers)
                {
                    foreach (var item in trafficLightMemberArray)
                    {
                        m_IconRenderSystem.DrawIcon(item, IconRenderSystem.Icon.TrafficLightWrench);
                    }
                    return;
                }

                using var selectedMembers = new NativeHashSet<Entity>(trafficLightMemberBuffer.Length, Allocator.Temp);
                foreach (var member in trafficLightMemberBuffer)
                {
                    selectedMembers.Add(member.m_TrafficLightMember);
                }

                foreach (var item in trafficLightMemberArray)
                {
                    var icon = selectedMembers.Contains(item) ? IconRenderSystem.Icon.TrafficLightLinked : IconRenderSystem.Icon.TrafficLightWrench;
                    m_IconRenderSystem.DrawIcon(item, icon);
                }
            }
            else if (State == ToolState.AddMember || State == ToolState.RemoveMember)
            {
                if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(SelectedGroupEntity, true, out var trafficLightMemberBuffer))
                {
                    foreach (var member in trafficLightMemberBuffer)
                    {
                        m_IconRenderSystem.DrawIcon(member.m_TrafficLightMember, IconRenderSystem.Icon.TrafficLightLinked);
                    }
                }
            }
        }

        private void DrawGizmo()
        {
            var overlayBuffer = m_OverlayRenderSystem.GetBuffer(out JobHandle deps);
            deps.Complete();
            if (State != ToolState.Disabled && Mod.s_Settings.DisplayCurrentPhase)
            {
                var entityQuery = SystemAPI.QueryBuilder().WithAll<TrafficLightMember, TrafficLights>().Build();
                using var entityArray = entityQuery.ToEntityArray(Allocator.Temp);
                using var trafficLightMemberArray = entityQuery.ToComponentDataArray<TrafficLightMember>(Allocator.Temp);
                using var trafficLightsArray = entityQuery.ToComponentDataArray<TrafficLights>(Allocator.Temp);
                for (int i = 0; i < entityArray.Length; i++)
                {
                    var entity = entityArray[i];
                    var trafficLightMember = trafficLightMemberArray[i];
                    var trafficLights = trafficLightsArray[i];
                    int displayIndex = trafficLights.m_CurrentSignalGroup - 1;
                    if (
                        (trafficLightMember.m_TrafficLightGroup == SelectedGroupEntity && (SelectedPhaseIndex < 0 || SelectedPhaseIndex == displayIndex))
                        || (
                            EntityManager.TryGetComponent<TrafficLightGroup>(trafficLightMember.m_TrafficLightGroup, out var trafficLightGroup)
                            && trafficLightGroup.m_ManualSignalGroup > 0
                        )
                    )
                    {
                        continue;
                    }
                    if (EntityManager.TryGetBuffer<Game.Net.SubLane>(entity, true, out var subLaneBuffer))
                    {
                        foreach (var subLane in subLaneBuffer)
                        {
                            Entity subLaneEntity = subLane.m_SubLane;
                            bool isPedestrian = EntityManager.TryGetComponent<Game.Net.PedestrianLane>(subLaneEntity, out var pedestrianLane);
                            if (EntityManager.HasComponent<MasterLane>(subLaneEntity))
                            {
                                continue;
                            }
                            if (!EntityManager.HasComponent<Game.Net.CarLane>(subLaneEntity) && !EntityManager.HasComponent<Game.Net.TrackLane>(subLaneEntity) && !isPedestrian)
                            {
                                continue;
                            }
                            if (isPedestrian && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) != PedestrianLaneFlags.Crosswalk))
                            {
                                continue;
                            }
                            if (EntityManager.TryGetComponent<LaneSignal>(subLaneEntity, out var laneSignal) && EntityManager.TryGetComponent<Curve>(subLaneEntity, out var curve))
                            {
                                if ((laneSignal.m_GroupMask & 1 << displayIndex) != 0)
                                {
                                    overlayBuffer.DrawCurve(new Color(Color.green.r * 0.3f, Color.green.g * 0.3f, Color.green.b * 0.3f, Color.green.a * 0.5f), curve.m_Bezier, 2f);
                                }
                            }
                        }
                    }
                }
            }
            {
                if (
                    EntityManager.TryGetBuffer<TrafficLightMemberRef>(SelectedGroupEntity, true, out var trafficLightMemberRefBuffer)
                    && EntityManager.TryGetComponent<TrafficLightGroup>(SelectedGroupEntity, out var trafficLightGroup)
                    && EntityManager.TryGetBuffer<CustomPhase>(SelectedGroupEntity, true, out var customPhaseBuffer)
                    && customPhaseBuffer.Length > 0
                )
                {
                    foreach (var trafficLightMemberRef in trafficLightMemberRefBuffer)
                    {
                        if (EntityManager.TryGetBuffer<Game.Net.SubLane>(trafficLightMemberRef.m_TrafficLightMember, true, out var subLaneBuffer))
                        {
                            int displayIndex = 16;
                            if (SelectedPhaseIndex >= 0)
                            {
                                displayIndex = SelectedPhaseIndex;
                            }
                            else if (trafficLightGroup.m_ManualSignalGroup > 0)
                            {
                                displayIndex = trafficLightGroup.m_ManualSignalGroup - 1;
                            }
                            else if (EntityManager.TryGetComponent<TrafficLights>(trafficLightMemberRef.m_TrafficLightMember, out var trafficLights))
                            {
                                displayIndex = trafficLights.m_CurrentSignalGroup - 1;
                            }
                            foreach (var subLane in subLaneBuffer)
                            {
                                Entity subLaneEntity = subLane.m_SubLane;
                                bool isPedestrian = EntityManager.TryGetComponent<Game.Net.PedestrianLane>(subLaneEntity, out var pedestrianLane);
                                if (EntityManager.HasComponent<MasterLane>(subLaneEntity))
                                {
                                    continue;
                                }
                                if (!EntityManager.HasComponent<Game.Net.CarLane>(subLaneEntity) && !EntityManager.HasComponent<Game.Net.TrackLane>(subLaneEntity) && !isPedestrian)
                                {
                                    continue;
                                }
                                if (isPedestrian && ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) != PedestrianLaneFlags.Crosswalk))
                                {
                                    continue;
                                }
                                if (
                                    EntityManager.TryGetComponent<LaneSignal>(subLaneEntity, out var laneSignal)
                                    && EntityManager.TryGetComponent<Curve>(subLaneEntity, out var curve)
                                )
                                {
                                    if ((laneSignal.m_GroupMask & 1 << displayIndex) != 0)
                                    {
                                        overlayBuffer.DrawCurve(Color.green, curve.m_Bezier, 0.3f);
                                    }
                                }
                            }
                        }
                    }
                }
            }
        }

        private void DrawNames()
        {
            using var groups = SystemAPI.QueryBuilder().WithAll<TrafficLightGroup, TrafficLightMemberRef>().WithNone<Deleted, Temp>().Build().ToEntityArray(Allocator.Temp);
            OverlayRenderSystem.Buffer overlayBuffer = m_OverlayRenderSystem.GetBuffer(out JobHandle deps);
            deps.Complete();
            bool drewPlaceHolder = false;
            foreach (var group in groups)
            {
                if (
                    !m_NameSystem.TryGetCustomName(group, out var name)
                    || string.IsNullOrWhiteSpace(name)
                    || !EntityManager.TryGetBuffer<TrafficLightMemberRef>(group, true, out var members)
                )
                {
                    continue;
                }

                float3 positionSum = float3.zero;
                int count = 0;
                foreach (var member in members)
                {
                    if (EntityManager.TryGetComponent<Node>(member.m_TrafficLightMember, out var node))
                    {
                        positionSum += node.m_Position;
                        count++;
                    }
                }
                if (count == 0)
                {
                    continue;
                }

                float3 center = positionSum / count;
                if (!drewPlaceHolder)
                {
                    overlayBuffer.DrawLine(Color.clear, new Line3.Segment(center, center + new float3(0.02f, 0f, 0f)), 0.001f);
                    drewPlaceHolder = true;
                }
                overlayBuffer.DrawText(group, center, cameraFace: true);
            }
        }
    }
}
