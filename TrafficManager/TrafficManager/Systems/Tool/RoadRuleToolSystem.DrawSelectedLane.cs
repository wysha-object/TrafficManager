using System.Collections.Generic;
using Colossal.Mathematics;
using Game.Net;
using Game.Prefabs;
using Game.Rendering;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem
    {
        [BurstCompile]
        public partial struct DrawSelectedLaneJob : IJobFor
        {
            [ReadOnly]
            public ComponentLookup<EdgeGeometry> m_EdgeGeometryLookup;

            [ReadOnly]
            public ComponentLookup<Composition> m_CompositionLookup;

            [ReadOnly]
            public ComponentLookup<NetCompositionData> m_NetCompositionDataLookup;

            [ReadOnly]
            public ComponentLookup<NetLaneData> m_NetLaneDataLookup;

            [ReadOnly]
            public BufferLookup<NetCompositionLane> m_NetCompositionLaneLookup;

            [ReadOnly]
            public NativeArray<Entity> m_ChoosedEdgeArray;

            [ReadOnly]
            public NativeHashMap<int, EdgeUtils.LaneCompositionInfo> m_LaneCompositionInfoMap;

            [ReadOnly]
            public NativeHashSet<int> m_SelectedLaneIndexSet;

            public OverlayRenderSystem.Buffer m_OverlayBuffer;

            public void Execute(int index)
            {
                var edge = m_ChoosedEdgeArray[index];
                if (
                    !m_EdgeGeometryLookup.TryGetComponent(edge, out var geometry)
                    || !m_CompositionLookup.TryGetComponent(edge, out var composition)
                    || !m_NetCompositionDataLookup.TryGetComponent(composition.m_Edge, out var compositionData)
                    || !m_NetCompositionLaneLookup.TryGetBuffer(composition.m_Edge, out var lanes)
                )
                {
                    return;
                }

                foreach (var lane in lanes)
                {
                    if (!m_LaneCompositionInfoMap.TryGetValue(lane.m_Index, out var info) || !m_NetLaneDataLookup.TryGetComponent(lane.m_Lane, out var laneData))
                    {
                        continue;
                    }

                    bool selected = m_SelectedLaneIndexSet.Contains(lane.m_Index);
                    if (info.m_IsSlave)
                    {
                        foreach (var groupLane in m_LaneCompositionInfoMap)
                        {
                            if (!groupLane.Value.m_IsSlave && groupLane.Value.m_Group == info.m_Group)
                            {
                                selected |= m_SelectedLaneIndexSet.Contains(groupLane.Key);
                                break;
                            }
                        }
                    }
                    else
                    {
                        int? firstLaneIndex = null;
                        bool hasSlaves = false;
                        foreach (var groupLane in m_LaneCompositionInfoMap)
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

                    m_OverlayBuffer.DrawLine(color, color, 0, 0, new Line3.Segment(startLeft.a, startRight.a), lineWidth, float2.zero);
                    m_OverlayBuffer.DrawCurve(color, color, 0, 0, startLeft, lineWidth, 1);
                    m_OverlayBuffer.DrawCurve(color, color, 0, 0, endLeft, lineWidth, 1);
                    m_OverlayBuffer.DrawCurve(color, color, 0, 0, startRight, lineWidth, 1);
                    m_OverlayBuffer.DrawCurve(color, color, 0, 0, endRight, lineWidth, 1);
                    m_OverlayBuffer.DrawLine(color, color, 0, 0, new Line3.Segment(endLeft.d, endRight.d), lineWidth, float2.zero);
                }
            }
        }

        private JobHandle ScheduleDrawSelectedLaneJob(
            in JobHandle dependsOn,
            List<Entity> choosedEdges,
            EdgeUtils.EdgeCompositionInfo edgeCompositionInfo,
            HashSet<int> selectedLaneIndices,
            OverlayRenderSystem.Buffer overlayBuffer
        )
        {
            JobHandle deps = dependsOn;
            NativeArray<Entity> choosedEdgeArray = new NativeArray<Entity>(choosedEdges.ToArray(), Allocator.TempJob);
            NativeHashMap<int, EdgeUtils.LaneCompositionInfo> laneCompositionInfoMap = new NativeHashMap<int, EdgeUtils.LaneCompositionInfo>(
                edgeCompositionInfo.m_LaneMap.Count,
                Allocator.TempJob
            );
            NativeHashSet<int> selectedLaneIndexSet = new NativeHashSet<int>(selectedLaneIndices.Count, Allocator.TempJob);
            foreach (var kvp in edgeCompositionInfo.m_LaneMap)
            {
                laneCompositionInfoMap.TryAdd(kvp.Key, kvp.Value);
            }
            foreach (var index in selectedLaneIndices)
            {
                selectedLaneIndexSet.Add(index);
            }
            deps = new DrawSelectedLaneJob
            {
                m_EdgeGeometryLookup = SystemAPI.GetComponentLookup<EdgeGeometry>(true),
                m_CompositionLookup = SystemAPI.GetComponentLookup<Composition>(true),
                m_NetCompositionDataLookup = SystemAPI.GetComponentLookup<NetCompositionData>(true),
                m_NetLaneDataLookup = SystemAPI.GetComponentLookup<NetLaneData>(true),
                m_NetCompositionLaneLookup = SystemAPI.GetBufferLookup<NetCompositionLane>(true),
                m_ChoosedEdgeArray = choosedEdgeArray,
                m_LaneCompositionInfoMap = laneCompositionInfoMap,
                m_SelectedLaneIndexSet = selectedLaneIndexSet,
                m_OverlayBuffer = overlayBuffer,
            }.Schedule(choosedEdgeArray.Length, JobHandle.CombineDependencies(deps, Dependency));
            deps = selectedLaneIndexSet.Dispose(deps);
            deps = laneCompositionInfoMap.Dispose(deps);
            deps = choosedEdgeArray.Dispose(deps);
            return deps;
        }
    }
}
