using System;
using System.Collections.Generic;
using System.Linq;
using Game.Common;
using Game.Net;
using Game.Prefabs;
using Game.Tools;
using Unity.Entities;
using CarLane = Game.Net.CarLane;
using SubLane = Game.Net.SubLane;

namespace TrafficManager.Utils
{
    public static class EdgeUtils
    {
        public struct EdgeCompositionInfo() : IEquatable<EdgeCompositionInfo>
        {
            public Dictionary<int, LaneCompositionInfo> m_LaneMap = new Dictionary<int, LaneCompositionInfo>();

            public float m_DefaultSpeedLimit;

            public bool Equals(EdgeCompositionInfo other)
            {
                return m_LaneMap.Count == other.m_LaneMap.Count
                    && m_LaneMap.All(kvp => other.m_LaneMap.TryGetValue(kvp.Key, out var otherValue) && kvp.Value.Equals(otherValue))
                    && m_DefaultSpeedLimit == other.m_DefaultSpeedLimit;
            }

            public override bool Equals(object obj)
            {
                return obj is EdgeCompositionInfo info && Equals(info);
            }

            public override int GetHashCode()
            {
                var rs = new HashCode();
                foreach (var kvp in m_LaneMap)
                {
                    rs.Add(kvp.Key);
                    rs.Add(kvp.Value);
                }
                rs.Add(m_DefaultSpeedLimit);
                return rs.ToHashCode();
            }

            public static bool operator ==(EdgeCompositionInfo left, EdgeCompositionInfo right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(EdgeCompositionInfo left, EdgeCompositionInfo right)
            {
                return !(left == right);
            }
        }

        public struct LaneCompositionInfo : IEquatable<LaneCompositionInfo>
        {
            public bool m_IsInvert;

            public bool m_IsSlave;

            public bool m_IsMaster;

            public ushort m_Group;

            public bool Equals(LaneCompositionInfo other)
            {
                return m_IsInvert == other.m_IsInvert && m_IsSlave == other.m_IsSlave && m_IsMaster == other.m_IsMaster && m_Group == other.m_Group;
            }

            public override bool Equals(object obj)
            {
                return obj is LaneCompositionInfo info && Equals(info);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(m_IsInvert, m_IsSlave, m_IsMaster, m_Group);
            }

            public static bool operator ==(LaneCompositionInfo left, LaneCompositionInfo right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(LaneCompositionInfo left, LaneCompositionInfo right)
            {
                return !(left == right);
            }
        }

        public static EdgeCompositionInfo GetEdgeCompositionInfo(RoadComposition roadComposition, DynamicBuffer<NetCompositionLane> netCompositionLaneBuffer)
        {
            var rs = new EdgeCompositionInfo();
            foreach (var netCompositionLane in netCompositionLaneBuffer)
            {
                if ((netCompositionLane.m_Flags & (LaneFlags.Road | LaneFlags.Master)) != 0)
                {
                    rs.m_LaneMap.Add(
                        netCompositionLane.m_Index,
                        new LaneCompositionInfo
                        {
                            m_IsInvert = (netCompositionLane.m_Flags & LaneFlags.Invert) != 0,
                            m_IsMaster = (netCompositionLane.m_Flags & LaneFlags.Master) != 0,
                            m_IsSlave = (netCompositionLane.m_Flags & LaneFlags.Slave) != 0,
                            m_Group = netCompositionLane.m_Group,
                        }
                    );
                }
            }

            rs.m_DefaultSpeedLimit = roadComposition.m_SpeedLimit;

            return rs;
        }
    }
}
