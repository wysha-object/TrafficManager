using Colossal.Mathematics;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Prefabs;
using Game.Simulation;
using Game.Tools;
using HarmonyLib;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Rendering;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightMemberSystem : GameSystemBase
    {
        [BurstCompile]
        public struct UpdateTrafficLightMemberJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public BufferTypeHandle<Game.Net.SubLane> m_SubLaneType;

            [ReadOnly]
            public BufferTypeHandle<ConnectedEdge> m_ConnectedEdgeType;

            [ReadOnly]
            public BufferTypeHandle<Game.Objects.SubObject> m_SubObjectType;

            public ComponentTypeHandle<TrafficLights> m_TrafficLightsType;

            [ReadOnly]
            public ComponentLookup<Owner> m_OwnerData;

            [ReadOnly]
            public ComponentLookup<Node> m_NodeData;

            [ReadOnly]
            public ComponentLookup<Edge> m_EdgeData;

            [ReadOnly]
            public ComponentLookup<Curve> m_CurveData;

            [ReadOnly]
            public ComponentLookup<Lane> m_LaneData;

            [ReadOnly]
            public ComponentLookup<PrefabRef> m_PrefabRefData;

            [ReadOnly]
            public ComponentLookup<MoveableBridgeData> m_PrefabMoveableBridgeData;

            [ReadOnly]
            public ComponentLookup<ObjectGeometryData> m_PrefabObjectGeometryData;

            [ReadOnly]
            public BufferLookup<LaneObject> m_LaneObjects;

            [ReadOnly]
            public BufferLookup<Game.Net.SubNet> m_SubNets;

            [ReadOnly]
            public BufferLookup<Game.Net.SubLane> m_SubLanes;

            [ReadOnly]
            public BufferLookup<ConnectedEdge> m_ConnectedEdges;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<LaneSignal> m_LaneSignalData;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<TrafficLight> m_TrafficLightData;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<PointOfInterest> m_PointOfInterestData;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> nativeArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<TrafficLights> nativeArray2 = chunk.GetNativeArray(ref m_TrafficLightsType);
                BufferAccessor<Game.Net.SubLane> bufferAccessor = chunk.GetBufferAccessor(ref m_SubLaneType);
                BufferAccessor<ConnectedEdge> bufferAccessor2 = chunk.GetBufferAccessor(ref m_ConnectedEdgeType);
                BufferAccessor<Game.Objects.SubObject> bufferAccessor3 = chunk.GetBufferAccessor(ref m_SubObjectType);
                NativeList<Entity> laneSignals = new NativeList<Entity>(30, Allocator.Temp);

                for (int i = 0; i < nativeArray2.Length; i++)
                {
                    TrafficLights trafficLights = nativeArray2[i];
                    DynamicBuffer<Game.Net.SubLane> subLanes = bufferAccessor[i];
                    DynamicBuffer<Game.Objects.SubObject> subObjects = bufferAccessor3[i];
                    if ((trafficLights.m_Flags & TrafficLightFlags.IsSubNode) != 0)
                    {
                        continue;
                    }
                    FillLaneSignals(subLanes, laneSignals);
                    UpdateTrafficLightObjects(subObjects, trafficLights);
                    nativeArray2[i] = trafficLights;
                    laneSignals.Clear();
                }
                laneSignals.Dispose();
            }

            private void FillLaneSignals(DynamicBuffer<Game.Net.SubLane> subLanes, NativeList<Entity> laneSignals)
            {
                for (int i = 0; i < subLanes.Length; i++)
                {
                    Entity value = subLanes[i].m_SubLane;
                    if (m_LaneSignalData.HasComponent(value))
                    {
                        laneSignals.Add(in value);
                    }
                }
            }

            private void FillLaneSignals(Entity node, DynamicBuffer<ConnectedEdge> connectedEdges, NativeList<Entity> laneSignals)
            {
                for (int i = 0; i < connectedEdges.Length; i++)
                {
                    Entity edge = connectedEdges[i].m_Edge;
                    if (m_SubNets.TryGetBuffer(edge, out var bufferData))
                    {
                        FillLaneSignals(node, edge, bufferData, laneSignals);
                    }
                }
            }

            private void FillLaneSignals(Entity node, Entity edge, DynamicBuffer<Game.Net.SubNet> subNets, NativeList<Entity> laneSignals)
            {
                Node componentData = m_NodeData[node];
                Curve curve = m_CurveData[edge];
                float num = math.distancesq(componentData.m_Position, curve.m_Bezier.a);
                float num2 = math.distancesq(componentData.m_Position, curve.m_Bezier.d);
                bool flag = num <= num2;
                for (int i = 0; i < subNets.Length; i++)
                {
                    Entity subNet = subNets[i].m_SubNet;
                    if (m_NodeData.TryGetComponent(subNet, out componentData))
                    {
                        float num3 = math.distancesq(componentData.m_Position, curve.m_Bezier.a);
                        num2 = math.distancesq(componentData.m_Position, curve.m_Bezier.d);
                        bool flag2 = num3 <= num2;
                        if (flag == flag2 && m_SubLanes.TryGetBuffer(subNet, out var bufferData))
                        {
                            FillLaneSignals(bufferData, laneSignals);
                        }
                    }
                }
            }

            private bool FindMoveableBridge(DynamicBuffer<Game.Objects.SubObject> subObjects, out Entity entity, out MoveableBridgeData moveableBridgeData)
            {
                for (int i = 0; i < subObjects.Length; i++)
                {
                    Entity subObject = subObjects[i].m_SubObject;
                    if (m_PointOfInterestData.HasComponent(subObject))
                    {
                        PrefabRef prefabRef = m_PrefabRefData[subObject];
                        if (m_PrefabMoveableBridgeData.TryGetComponent(prefabRef.m_Prefab, out moveableBridgeData))
                        {
                            entity = subObject;
                            return true;
                        }
                    }
                }
                entity = default;
                moveableBridgeData = default;
                return false;
            }

            private void UpdateTrafficLightObjects(DynamicBuffer<Game.Objects.SubObject> subObjects, TrafficLights trafficLights)
            {
                for (int i = 0; i < subObjects.Length; i++)
                {
                    Entity subObject = subObjects[i].m_SubObject;
                    if (m_TrafficLightData.TryGetComponent(subObject, out var componentData))
                    {
                        TrafficLightSystem.UpdateTrafficLightState(trafficLights, ref componentData);
                        m_TrafficLightData[subObject] = componentData;
                    }
                }
            }

            private bool CheckNextLane(Entity prevOwner, Entity lane, float distance, int depth, out Entity blocker)
            {
                if (m_OwnerData.TryGetComponent(lane, out var componentData))
                {
                    Edge componentData2;
                    if (m_ConnectedEdges.TryGetBuffer(componentData.m_Owner, out var bufferData))
                    {
                        for (int i = 0; i < bufferData.Length; i++)
                        {
                            ConnectedEdge connectedEdge = bufferData[i];
                            if (!(connectedEdge.m_Edge == prevOwner) && CheckNextLane(componentData.m_Owner, connectedEdge.m_Edge, lane, distance, depth, out blocker))
                            {
                                return true;
                            }
                        }
                    }
                    else if (m_EdgeData.TryGetComponent(componentData.m_Owner, out componentData2) && (componentData2.m_Start == prevOwner || componentData2.m_End == prevOwner))
                    {
                        if (
                            CheckNextLane(
                                componentData.m_Owner,
                                (componentData2.m_End == prevOwner) ? componentData2.m_Start : componentData2.m_End,
                                lane,
                                distance,
                                depth,
                                out blocker
                            )
                        )
                        {
                            return true;
                        }
                        if (CheckNextLane(prevOwner, componentData.m_Owner, lane, distance, depth, out blocker))
                        {
                            return true;
                        }
                    }
                }
                blocker = Entity.Null;
                return false;
            }

            private bool CheckNextLane(Entity prevOwner, Entity nextOwner, Entity lane, float distance, int depth, out Entity blocker)
            {
                if (m_SubLanes.TryGetBuffer(nextOwner, out var bufferData) && m_LaneData.TryGetComponent(lane, out var componentData))
                {
                    for (int i = 0; i < bufferData.Length; i++)
                    {
                        Entity subLane = bufferData[i].m_SubLane;
                        if (
                            !m_LaneData.TryGetComponent(subLane, out var componentData2)
                            || !componentData.m_EndNode.Equals(componentData2.m_StartNode)
                            || !m_CurveData.TryGetComponent(subLane, out var componentData3)
                            || !m_LaneObjects.TryGetBuffer(subLane, out var bufferData2)
                        )
                        {
                            continue;
                        }
                        for (int j = 0; j < bufferData2.Length; j++)
                        {
                            LaneObject laneObject = bufferData2[j];
                            if (
                                m_PrefabRefData.TryGetComponent(laneObject.m_LaneObject, out var componentData4)
                                && m_PrefabObjectGeometryData.TryGetComponent(componentData4.m_Prefab, out var componentData5)
                            )
                            {
                                float3 x = MathUtils.Position(componentData3.m_Bezier, laneObject.m_CurvePosition.x);
                                float3 float5 = MathUtils.Size(componentData5.m_Bounds);
                                if (math.distance(x, componentData3.m_Bezier.a) + distance < float5.z - float5.x * 0.25f)
                                {
                                    blocker = laneObject.m_LaneObject;
                                    return true;
                                }
                            }
                        }
                        float num = distance + componentData3.m_Length;
                        if (num < 150f && depth < 3 && CheckNextLane(prevOwner, subLane, num, depth + 1, out blocker))
                        {
                            return true;
                        }
                    }
                }
                blocker = Entity.Null;
                return false;
            }

            void IJobChunk.Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                Execute(in chunk, unfilteredChunkIndex, useEnabledMask, in chunkEnabledMask);
            }
        }

        private JobHandle ScheduleUpdateTrafficLightMemberJob(in JobHandle dependsOn)
        {
            JobHandle deps = dependsOn;
            m_TrafficLightQuery.ResetFilter();
            m_TrafficLightQuery.SetSharedComponentFilter(
                new UpdateFrame(SimulationUtils.GetUpdateFrameWithInterval(m_SimulationSystem.frameIndex, (uint)GetUpdateInterval(SystemUpdatePhase.GameSimulation), 16))
            );
            deps = new UpdateTrafficLightMemberJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_SubLaneType = SystemAPI.GetBufferTypeHandle<Game.Net.SubLane>(isReadOnly: true),
                m_ConnectedEdgeType = SystemAPI.GetBufferTypeHandle<ConnectedEdge>(isReadOnly: true),
                m_SubObjectType = SystemAPI.GetBufferTypeHandle<Game.Objects.SubObject>(isReadOnly: true),
                m_TrafficLightsType = SystemAPI.GetComponentTypeHandle<TrafficLights>(isReadOnly: false),
                m_OwnerData = SystemAPI.GetComponentLookup<Owner>(isReadOnly: true),
                m_NodeData = SystemAPI.GetComponentLookup<Node>(isReadOnly: true),
                m_EdgeData = SystemAPI.GetComponentLookup<Edge>(isReadOnly: true),
                m_CurveData = SystemAPI.GetComponentLookup<Curve>(isReadOnly: true),
                m_LaneData = SystemAPI.GetComponentLookup<Lane>(isReadOnly: true),
                m_PrefabRefData = SystemAPI.GetComponentLookup<PrefabRef>(isReadOnly: true),
                m_PrefabMoveableBridgeData = SystemAPI.GetComponentLookup<MoveableBridgeData>(isReadOnly: true),
                m_PrefabObjectGeometryData = SystemAPI.GetComponentLookup<ObjectGeometryData>(isReadOnly: true),
                m_LaneObjects = SystemAPI.GetBufferLookup<LaneObject>(isReadOnly: true),
                m_SubNets = SystemAPI.GetBufferLookup<Game.Net.SubNet>(isReadOnly: true),
                m_SubLanes = SystemAPI.GetBufferLookup<Game.Net.SubLane>(isReadOnly: true),
                m_ConnectedEdges = SystemAPI.GetBufferLookup<ConnectedEdge>(isReadOnly: true),
                m_LaneSignalData = SystemAPI.GetComponentLookup<LaneSignal>(isReadOnly: false),
                m_TrafficLightData = SystemAPI.GetComponentLookup<TrafficLight>(isReadOnly: false),
                m_PointOfInterestData = SystemAPI.GetComponentLookup<PointOfInterest>(isReadOnly: false),
            }.ScheduleParallel(m_TrafficLightQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
