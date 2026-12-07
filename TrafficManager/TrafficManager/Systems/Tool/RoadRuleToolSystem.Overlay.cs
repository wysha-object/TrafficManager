using System.Collections.Generic;
using Colossal.Entities;
using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Systems.Rendering;
using TrafficManager.Utils;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using Sign = TrafficManager.Systems.Rendering.SignsRenderSystem.Sign;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem
    {
        private SignsRenderSystem m_SignsRenderSystem;
        private Dictionary<ulong, SignsRenderSystem.SignBatch> m_Chunks = new();
        private Dictionary<ulong, SignsRenderSystem.SignBatch> m_NextChunks = new();
        private readonly Sign[] m_Column = new Sign[6];
        private ToolState m_SignMode;

        private readonly HashSet<Entity> m_HighlightedEdges = new HashSet<Entity>();

        private void DrawHighlightedEdges()
        {
            m_HighlightedEdges.RemoveWhere(edge =>
            {
                if (m_DragPath.Contains(edge))
                {
                    return false;
                }
                if (EntityManager.HasComponent<Highlighted>(edge))
                {
                    EntityManager.RemoveComponent<Highlighted>(edge);
                    EntityManager.AddComponent<BatchesUpdated>(edge);
                }
                return true;
            });
            foreach (var edge in m_DragPath)
            {
                if (!EntityManager.HasComponent<Highlighted>(edge))
                {
                    m_HighlightedEdges.Add(edge);
                    EntityManager.AddComponent<Highlighted>(edge);
                    EntityManager.AddComponent<BatchesUpdated>(edge);
                }
            }
        }

        private void DrawRuleSigns()
        {
            m_SignsRenderSystem.Batches.Clear();
            if (m_SignMode != State)
            {
                m_SignMode = State;
                m_Chunks.Clear();
            }
            var curves = SystemAPI.GetComponentTypeHandle<Curve>(true);
            var lanes = SystemAPI.GetComponentTypeHandle<LaneRules>(true);
            var masters = SystemAPI.GetComponentTypeHandle<MasterLaneRules>(true);
            var slaves = SystemAPI.GetComponentTypeHandle<SlaveLaneRules>(true);
            CompleteDependency();

            var query =
                State == ToolState.EditLane
                    ? SystemAPI.QueryBuilder().WithAll<Curve, SlaveLane>().WithAny<LaneRules, SlaveLaneRules>().WithNone<Deleted, Temp>().Build()
                    : SystemAPI.QueryBuilder().WithAll<Curve>().WithAny<LaneRules, MasterLaneRules>().WithNone<SlaveLane, Deleted, Temp>().Build();
            using var chunks = query.ToArchetypeChunkArray(Allocator.Temp);
            foreach (var chunk in chunks)
            {
                bool cached = m_Chunks.TryGetValue(chunk.SequenceNumber, out var data);
                if (!cached)
                {
                    data = new SignsRenderSystem.SignBatch();
                }
                m_NextChunks.Add(chunk.SequenceNumber, data);
                if (
                    cached
                    && !chunk.DidOrderChange(LastSystemVersion)
                    && !chunk.DidChange(ref curves, LastSystemVersion)
                    && !chunk.DidChange(ref lanes, LastSystemVersion)
                    && !chunk.DidChange(ref masters, LastSystemVersion)
                    && !chunk.DidChange(ref slaves, LastSystemVersion)
                )
                {
                    if (data.items.Count != 0)
                    {
                        m_SignsRenderSystem.Batches.Add(data);
                    }
                    continue;
                }
                data.items.Clear();
                data.maxRow = 0;
                var curveData = chunk.GetNativeArray(ref curves);
                var laneData = chunk.GetNativeArray(ref lanes);
                var masterData = chunk.GetNativeArray(ref masters);
                var slaveData = chunk.GetNativeArray(ref slaves);
                for (int lane = 0; lane < chunk.Count; lane++)
                {
                    int count = 0;
                    if (laneData.Length != 0)
                    {
                        m_Column[count++] = (laneData[lane].m_SpeedLimit * 1.8f) switch
                        {
                            <= 35f => Sign.InfoSignSpeedLimit30,
                            <= 45f => Sign.InfoSignSpeedLimit40,
                            <= 55f => Sign.InfoSignSpeedLimit50,
                            <= 70f => Sign.InfoSignSpeedLimit60,
                            <= 90f => Sign.InfoSignSpeedLimit80,
                            <= 110f => Sign.InfoSignSpeedLimit100,
                            _ => Sign.InfoSignSpeedLimit120,
                        };
                    }

                    int emergency = 0,
                        service = 0,
                        publicTransport = 0,
                        privateTransport = 0,
                        bicycle = 0;
                    if (State == ToolState.EditLaneGroup && masterData.Length != 0)
                    {
                        var r = masterData[lane].m_VehicleRules;
                        emergency = math.max((int)r.m_Ambulance.m_Option, math.max((int)r.m_FireTruck.m_Option, (int)r.m_Police.m_Option));
                        service = math.max(math.max((int)r.m_GarbageTruck.m_Option, (int)r.m_Hearse.m_Option), math.max((int)r.m_Maintenance.m_Option, (int)r.m_PostVan.m_Option));
                        publicTransport = math.max((int)r.m_PublicTransport.m_Option, (int)r.m_Taxi.m_Option);
                        privateTransport = math.max((int)r.m_PersonalCar.m_Option, (int)r.m_DeliveryTruck.m_Option);
                        bicycle = (int)r.m_Bicycle.m_Option;
                    }
                    else if (State == ToolState.EditLane && slaveData.Length != 0)
                    {
                        var r = slaveData[lane].m_VehicleRules;
                        emergency = math.max((int)r.m_Ambulance.m_Option, math.max((int)r.m_FireTruck.m_Option, (int)r.m_Police.m_Option));
                        service = math.max(math.max((int)r.m_GarbageTruck.m_Option, (int)r.m_Hearse.m_Option), math.max((int)r.m_Maintenance.m_Option, (int)r.m_PostVan.m_Option));
                        publicTransport = math.max((int)r.m_PublicTransport.m_Option, (int)r.m_Taxi.m_Option);
                        privateTransport = math.max((int)r.m_PersonalCar.m_Option, (int)r.m_DeliveryTruck.m_Option);
                        bicycle = (int)r.m_Bicycle.m_Option;
                    }
                    for (int group = 0; group < 5; group++)
                    {
                        var (option, firstIcon) = group switch
                        {
                            0 => (emergency, Sign.InfoSignEmergencyPrefer),
                            1 => (service, Sign.InfoSignServicePrefer),
                            2 => (publicTransport, Sign.InfoSignPublicPrefer),
                            3 => (privateTransport, Sign.InfoSignPrivatePrefer),
                            _ => (bicycle, Sign.InfoSignBicyclePrefer),
                        };
                        if (option is < 1 or > 3)
                        {
                            continue;
                        }
                        // Slave options start at Prefer; master options start at Forbidden.
                        var index = State == ToolState.EditLaneGroup ? option : option - 1;
                        m_Column[count++] = (Sign)((uint)firstIcon + (uint)index);
                    }
                    if (count == 0)
                    {
                        continue;
                    }
                    Vector3 anchor = MathUtils.Position(curveData[lane].m_Bezier, 0.5f) + new float3(0f, 1.5f, 0f);
                    if (data.items.Count == 0)
                    {
                        data.bounds = new Bounds(anchor, Vector3.zero);
                    }
                    else
                    {
                        data.bounds.Encapsulate(anchor);
                    }
                    data.maxRow = math.max(data.maxRow, count - 1);
                    for (int i = 0; i < count; i++)
                    {
                        data.items.Add((anchor, count - 1 - i, m_Column[i]));
                    }
                }
                if (data.items.Count != 0)
                {
                    m_SignsRenderSystem.Batches.Add(data);
                }
            }
            (m_Chunks, m_NextChunks) = (m_NextChunks, m_Chunks);
            m_NextChunks.Clear();
        }

        private void DrawSelectedLanes()
        {
            if (State == ToolState.Disabled || ChoosedEdgeList.Count == 0)
            {
                return;
            }
            if (!(ChoosedEdgeCompositionInfo is EdgeUtils.EdgeCompositionInfo edgeCompositionInfo))
            {
                return;
            }

            var overlayBuffer = m_OverlayRenderSystem.GetBuffer(out JobHandle deps);
            deps.Complete();

            var laneMap = edgeCompositionInfo.m_LaneMap;
            foreach (var edge in ChoosedEdgeList)
            {
                if (
                    !EntityManager.TryGetComponent<EdgeGeometry>(edge, out var geometry)
                    || !EntityManager.TryGetComponent<Composition>(edge, out var composition)
                    || !EntityManager.TryGetComponent<NetCompositionData>(composition.m_Edge, out var compositionData)
                    || !EntityManager.TryGetBuffer<NetCompositionLane>(composition.m_Edge, true, out var lanes)
                )
                {
                    continue;
                }

                foreach (var lane in lanes)
                {
                    if (!laneMap.TryGetValue(lane.m_Index, out var info) || !EntityManager.TryGetComponent<NetLaneData>(lane.m_Lane, out var laneData))
                    {
                        continue;
                    }

                    bool selected = SelectedLaneIndices.Contains(lane.m_Index);
                    if (info.m_IsSlave)
                    {
                        foreach (var groupLane in laneMap)
                        {
                            if (!groupLane.Value.m_IsSlave && groupLane.Value.m_Group == info.m_Group)
                            {
                                selected |= SelectedLaneIndices.Contains(groupLane.Key);
                                break;
                            }
                        }
                    }
                    else
                    {
                        int? firstLaneIndex = null;
                        bool hasSlaves = false;
                        foreach (var groupLane in laneMap)
                        {
                            if (groupLane.Value.m_Group != info.m_Group)
                            {
                                continue;
                            }
                            if (groupLane.Value.m_IsSlave)
                            {
                                hasSlaves = true;
                            }
                            else
                            {
                                firstLaneIndex ??= groupLane.Key;
                            }
                        }
                        if (firstLaneIndex == lane.m_Index && hasSlaves)
                        {
                            continue;
                        }
                    }

                    float halfWidth = math.max((laneData.m_Width - 0.3f) / 2f, 0.5f);
                    float width = math.max(1f, compositionData.m_Width);
                    float left = (lane.m_Position.x - halfWidth) / width + 0.5f;
                    float right = (lane.m_Position.x + halfWidth) / width + 0.5f;
                    var startLeft = MathUtils.Lerp(geometry.m_Start.m_Left, geometry.m_Start.m_Right, left);
                    var startRight = MathUtils.Lerp(geometry.m_Start.m_Left, geometry.m_Start.m_Right, right);
                    var endLeft = MathUtils.Lerp(geometry.m_End.m_Left, geometry.m_End.m_Right, left);
                    var endRight = MathUtils.Lerp(geometry.m_End.m_Left, geometry.m_End.m_Right, right);
                    var color = selected ? new Color(0f, 0.8f, 1f, 1f) : Color.white;
                    float lineWidth = selected ? 0.2f : 0.1f;

                    overlayBuffer.DrawLine(color, color, 0, 0, new Line3.Segment(startLeft.a, startRight.a), lineWidth, float2.zero);
                    overlayBuffer.DrawCurve(color, color, 0, 0, startLeft, lineWidth, 1);
                    overlayBuffer.DrawCurve(color, color, 0, 0, endLeft, lineWidth, 1);
                    overlayBuffer.DrawCurve(color, color, 0, 0, startRight, lineWidth, 1);
                    overlayBuffer.DrawCurve(color, color, 0, 0, endRight, lineWidth, 1);
                    overlayBuffer.DrawLine(color, color, 0, 0, new Line3.Segment(endLeft.d, endRight.d), lineWidth, float2.zero);
                }
            }
        }
    }
}
