using System;
using System.Collections.Generic;
using Game.Net;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Utils
{
    public static class NodeUtils
    {
        public struct LaneConnectionInfo : IEquatable<LaneConnectionInfo>
        {
            public Entity m_SourceSubLane;

            public Entity m_SourceEdge;

            public Entity m_DestSubLane;

            public Entity m_DestEdge;

            public override bool Equals(object obj)
            {
                return obj is LaneConnectionInfo info && Equals(info);
            }

            public bool Equals(LaneConnectionInfo other)
            {
                return m_SourceSubLane.Equals(other.m_SourceSubLane)
                    && m_SourceEdge.Equals(other.m_SourceEdge)
                    && m_DestSubLane.Equals(other.m_DestSubLane)
                    && m_DestEdge.Equals(other.m_DestEdge);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(m_SourceSubLane, m_SourceEdge, m_DestSubLane, m_DestEdge);
            }

            public static bool operator ==(LaneConnectionInfo left, LaneConnectionInfo right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(LaneConnectionInfo left, LaneConnectionInfo right)
            {
                return !(left == right);
            }
        }

        public struct EdgeInfo
        {
            public struct AngleComparer : IComparer<EdgeInfo>
            {
                public int Compare(EdgeInfo x, EdgeInfo y)
                {
                    return x.m_Angle.CompareTo(y.m_Angle);
                }
            }

            public Entity m_Edge;
            public float3 m_Position;
            public float m_Angle;
        }

        public static NativeHashMap<Entity, LaneConnectionInfo> GetLaneConnectionMap(
            Allocator allocator,
            DynamicBuffer<SubLane> nodeSubLaneBuffer,
            DynamicBuffer<ConnectedEdge> connectedEdgeBuffer,
            ComponentLookup<Lane> laneLookup,
            BufferLookup<SubLane> subLaneLookup
        )
        {
            NativeHashMap<Entity, LaneConnectionInfo> laneConnectionMap = new NativeHashMap<Entity, LaneConnectionInfo>(16, allocator);
            foreach (SubLane nodeSubLane in nodeSubLaneBuffer)
            {
                LaneConnectionInfo laneConnection = new LaneConnectionInfo();
                if (laneLookup.TryGetComponent(nodeSubLane.m_SubLane, out Lane nodeLane))
                {
                    foreach (ConnectedEdge connectedEdge in connectedEdgeBuffer)
                    {
                        subLaneLookup.TryGetBuffer(connectedEdge.m_Edge, out DynamicBuffer<SubLane> edgeSubLaneBuffer);
                        foreach (SubLane edgeSubLane in edgeSubLaneBuffer)
                        {
                            if (laneLookup.TryGetComponent(edgeSubLane.m_SubLane, out Lane edgeLane))
                            {
                                if (nodeLane.m_StartNode.Equals(edgeLane.m_EndNode))
                                {
                                    laneConnection.m_SourceEdge = connectedEdge.m_Edge;
                                    laneConnection.m_SourceSubLane = edgeSubLane.m_SubLane;
                                }
                                else if (nodeLane.m_StartNode.Equals(edgeLane.m_StartNode))
                                {
                                    laneConnection.m_SourceEdge = connectedEdge.m_Edge;
                                    laneConnection.m_SourceSubLane = edgeSubLane.m_SubLane;
                                }
                                if (nodeLane.m_EndNode.Equals(edgeLane.m_StartNode))
                                {
                                    laneConnection.m_DestEdge = connectedEdge.m_Edge;
                                    laneConnection.m_DestSubLane = edgeSubLane.m_SubLane;
                                }
                                else if (nodeLane.m_EndNode.Equals(edgeLane.m_EndNode))
                                {
                                    laneConnection.m_DestEdge = connectedEdge.m_Edge;
                                    laneConnection.m_DestSubLane = edgeSubLane.m_SubLane;
                                }
                            }
                        }
                    }
                    foreach (SubLane nodeSubLane2 in nodeSubLaneBuffer)
                    {
                        if (laneConnection.m_SourceSubLane != Entity.Null && laneConnection.m_DestSubLane != Entity.Null)
                        {
                            break;
                        }
                        if (nodeSubLane2.m_SubLane == nodeSubLane.m_SubLane)
                        {
                            continue;
                        }
                        if (laneLookup.TryGetComponent(nodeSubLane2.m_SubLane, out Lane nodeLane2))
                        {
                            if (nodeLane.m_StartNode.Equals(nodeLane2.m_EndNode) && laneConnection.m_SourceSubLane == Entity.Null)
                            {
                                laneConnection.m_SourceSubLane = nodeSubLane2.m_SubLane;
                            }
                            if (nodeLane.m_EndNode.Equals(nodeLane2.m_StartNode) && laneConnection.m_DestSubLane == Entity.Null)
                            {
                                laneConnection.m_DestSubLane = nodeSubLane2.m_SubLane;
                            }
                        }
                    }
                }
                laneConnectionMap[nodeSubLane.m_SubLane] = laneConnection;
            }
            return laneConnectionMap;
        }

        public static NativeArray<EdgeInfo> GetNodeEdgeArray(
            Allocator allocator,
            Entity node,
            DynamicBuffer<ConnectedEdge> connectedEdgeBuffer,
            ComponentLookup<Edge> edgeLookup,
            ComponentLookup<EdgeGeometry> edgeGeometryLookup
        )
        {
            float3 nodeCenter = float3.zero;
            NativeArray<EdgeInfo> nodeEdgeArray = new NativeArray<EdgeInfo>(connectedEdgeBuffer.Length, allocator);
            for (int i = 0; i < connectedEdgeBuffer.Length; i++)
            {
                Entity item = connectedEdgeBuffer[i].m_Edge;
                if (edgeLookup.TryGetComponent(item, out Edge edge) && edgeGeometryLookup.TryGetComponent(item, out EdgeGeometry edgeGeometry))
                {
                    float3 position;
                    if (edge.m_Start.Equals(node))
                    {
                        position = (edgeGeometry.m_Start.m_Left.a + edgeGeometry.m_Start.m_Right.a) / 2;
                    }
                    else
                    {
                        position = (edgeGeometry.m_End.m_Left.d + edgeGeometry.m_End.m_Right.d) / 2;
                    }
                    nodeCenter += position;
                    nodeEdgeArray[i] = new EdgeInfo { m_Edge = item, m_Position = position };
                }
            }
            nodeCenter /= connectedEdgeBuffer.Length;
            for (int i = 0; i < nodeEdgeArray.Length; i++)
            {
                float3 relative = nodeEdgeArray[i].m_Position - nodeCenter;
                float angle = math.atan2(relative.x, relative.z);
                nodeEdgeArray[i] = new EdgeInfo
                {
                    m_Edge = nodeEdgeArray[i].m_Edge,
                    m_Position = nodeEdgeArray[i].m_Position,
                    m_Angle = angle,
                };
            }
            nodeEdgeArray.Sort(new EdgeInfo.AngleComparer());
            return nodeEdgeArray;
        }

        public static LaneConnectionInfo GetFullLaneConnection(Entity nodeSubLaneEntity, NativeHashMap<Entity, LaneConnectionInfo> laneConnectionMap)
        {
            if (nodeSubLaneEntity == Entity.Null || !laneConnectionMap.ContainsKey(nodeSubLaneEntity))
            {
                return new LaneConnectionInfo();
            }
            LaneConnectionInfo laneConnection = laneConnectionMap[nodeSubLaneEntity];
            if (laneConnection.m_SourceSubLane != Entity.Null)
            {
                int depth = 0;
                while (laneConnection.m_SourceEdge == Entity.Null)
                {
                    var nextLaneConnection = laneConnectionMap[laneConnection.m_SourceSubLane];
                    if (nextLaneConnection.m_SourceSubLane != Entity.Null)
                    {
                        laneConnection.m_SourceEdge = nextLaneConnection.m_SourceEdge;
                        laneConnection.m_SourceSubLane = nextLaneConnection.m_SourceSubLane;
                    }
                    else
                    {
                        break;
                    }
                    if (depth++ > 64)
                    {
                        break;
                    }
                }
            }
            if (laneConnection.m_DestSubLane != Entity.Null)
            {
                int depth = 0;
                while (laneConnection.m_DestEdge == Entity.Null)
                {
                    var nextLaneConnection = laneConnectionMap[laneConnection.m_DestSubLane];
                    if (nextLaneConnection.m_DestSubLane != Entity.Null)
                    {
                        laneConnection.m_DestEdge = nextLaneConnection.m_DestEdge;
                        laneConnection.m_DestSubLane = nextLaneConnection.m_DestSubLane;
                    }
                    else
                    {
                        break;
                    }
                    if (depth++ > 64)
                    {
                        break;
                    }
                }
            }
            return laneConnection;
        }
    }
}
