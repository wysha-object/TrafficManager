using System;
using cohtml.Net;
using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game.Net;
using TrafficManager.Components;
using TrafficManager.Extensions;
using TrafficManager.Utils;
using Unity.Entities;
using Unity.Entities.UniversalDelegates;
using Unity.Mathematics;

namespace TrafficManager.Models.UI
{
    public partial class UITypes
    {
        public struct RoadRuleEdge : IJsonReadable, IJsonWritable, IEquatable<RoadRuleEdge>
        {
            private Entity edgeEntity;
            private float3 position;

            public void ReadFrom(Entity edgeEntity, EdgeGeometry edgeGeometry)
            {
                this.edgeEntity = edgeEntity;
                this.position = (edgeGeometry.m_Bounds.min + edgeGeometry.m_Bounds.max) * 0.5f;
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(edgeEntity));
                reader.Read(out edgeEntity);
                reader.ReadProperty(nameof(position));
                reader.Read(out position);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(edgeEntity));
                writer.Write(edgeEntity);
                writer.PropertyName(nameof(position));
                writer.Write(position);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleEdge other)
            {
                return edgeEntity.Equals(other.edgeEntity) && position.Equals(other.position);
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleEdge edge && Equals(edge);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(edgeEntity, position);
            }

            public static bool operator ==(RoadRuleEdge left, RoadRuleEdge right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleEdge left, RoadRuleEdge right)
            {
                return !(left == right);
            }
        }

        public struct RoadRuleLane : IJsonReadable, IJsonWritable, IEquatable<RoadRuleLane>
        {
            private FieldValue<bool> resetToDefault;
            private int laneIndex;
            private float defaultSpeedLimit;
            private FieldValue<float> speedLimit;

            public int LaneIndex => laneIndex;

            public void ReadFrom(int laneIndex, EdgeUtils.EdgeCompositionInfo edgeCompositionInfo)
            {
                this.laneIndex = laneIndex;
                defaultSpeedLimit = edgeCompositionInfo.m_DefaultSpeedLimit * 1.8f;
            }

            public void ReadFrom(LaneRules laneRules)
            {
                resetToDefault.ReadFrom(laneRules.m_Options, (ref value, source) => value = source.HasFlag(LaneRules.Options.ResetToDefault));
                speedLimit.ReadFrom(laneRules.m_SpeedLimit, (ref value, source) => value = source * 1.8f);
            }

            public void ReadFrom(EdgeUtils.EdgeCompositionInfo edgeCompositionInfo)
            {
                resetToDefault.ReadFrom(true, (ref value, source) => value = source);
                speedLimit.ReadFrom(edgeCompositionInfo.m_DefaultSpeedLimit, (ref value, source) => value = source * 1.8f);
            }

            public void ApplyTo(ref LaneRules laneRules)
            {
                resetToDefault.ApplyTo(
                    ref laneRules.m_Options,
                    (value, ref target) => target = value ? (target | LaneRules.Options.ResetToDefault) : (target & ~LaneRules.Options.ResetToDefault)
                );
                speedLimit.ApplyTo(ref laneRules.m_SpeedLimit, (value, ref target) => target = value / 1.8f);
            }

            public void Merge(RoadRuleLane other)
            {
                resetToDefault.Merge(other.resetToDefault);
                speedLimit.Merge(other.speedLimit);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(resetToDefault));
                reader.Read(out resetToDefault);
                reader.ReadProperty(nameof(laneIndex));
                reader.Read(out laneIndex);
                reader.ReadProperty(nameof(defaultSpeedLimit));
                reader.Read(out defaultSpeedLimit);
                reader.ReadProperty(nameof(speedLimit));
                reader.Read(out speedLimit);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(resetToDefault));
                writer.Write(resetToDefault);
                writer.PropertyName(nameof(laneIndex));
                writer.Write(laneIndex);
                writer.PropertyName(nameof(defaultSpeedLimit));
                writer.Write(defaultSpeedLimit);
                writer.PropertyName(nameof(speedLimit));
                writer.Write(speedLimit);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleLane other)
            {
                return resetToDefault.Equals(other.resetToDefault)
                    && laneIndex == other.laneIndex
                    && defaultSpeedLimit.Equals(other.defaultSpeedLimit)
                    && speedLimit.Equals(other.speedLimit);
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleLane lane && Equals(lane);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(resetToDefault, laneIndex, defaultSpeedLimit, speedLimit);
            }

            public static bool operator ==(RoadRuleLane left, RoadRuleLane right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleLane left, RoadRuleLane right)
            {
                return !(left == right);
            }
        }

        public struct RoadRuleMasterLane : IJsonReadable, IJsonWritable, IEquatable<RoadRuleMasterLane>
        {
            private int laneIndex;
            private VehicleValues<RoadRuleMasterLaneRule> vehicleRules;

            public int LaneIndex => laneIndex;

            public void ReadFrom(int laneIndex)
            {
                this.laneIndex = laneIndex;
            }

            public void ReadFrom(MasterLaneRules masterLaneRules)
            {
                vehicleRules.ReadFrom(masterLaneRules.m_VehicleRules, (ref value, source) => value.ReadFrom(source));
            }

            public void ApplyTo(ref MasterLaneRules target)
            {
                vehicleRules.ApplyTo(ref target.m_VehicleRules, (value, ref target) => value.ApplyTo(ref target));
            }

            public void Merge(RoadRuleMasterLane other)
            {
                vehicleRules.Merge(other.vehicleRules);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(laneIndex));
                reader.Read(out laneIndex);
                reader.ReadProperty(nameof(vehicleRules));
                reader.Read(out vehicleRules);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(laneIndex));
                writer.Write(laneIndex);
                writer.PropertyName(nameof(vehicleRules));
                writer.Write(vehicleRules);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleMasterLane other)
            {
                return laneIndex == other.laneIndex && vehicleRules.Equals(other.vehicleRules);
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleMasterLane lane && Equals(lane);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(laneIndex, vehicleRules);
            }

            public static bool operator ==(RoadRuleMasterLane left, RoadRuleMasterLane right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleMasterLane left, RoadRuleMasterLane right)
            {
                return !(left == right);
            }
        }

        public struct RoadRuleMasterLaneRule : IJsonReadable, IJsonWritable, IEquatable<RoadRuleMasterLaneRule>
        {
            private MasterLaneRules.Rule.Option option;
            private int fixedCost;

            public void ReadFrom(MasterLaneRules.Rule source)
            {
                option = source.m_Option;
                fixedCost = source.m_FixedCost;
            }

            public void ApplyTo(ref MasterLaneRules.Rule target)
            {
                target.m_Option = option;
                target.m_FixedCost = (ushort)math.clamp(fixedCost, 0, ushort.MaxValue);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(option));
                reader.Read(out int value);
                option = (MasterLaneRules.Rule.Option)value;
                reader.ReadProperty(nameof(fixedCost));
                reader.Read(out fixedCost);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(option));
                writer.Write((int)option);
                writer.PropertyName(nameof(fixedCost));
                writer.Write(fixedCost);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleMasterLaneRule other)
            {
                return option == other.option && fixedCost == other.fixedCost;
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleMasterLaneRule rule && Equals(rule);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(option, fixedCost);
            }

            public static bool operator ==(RoadRuleMasterLaneRule left, RoadRuleMasterLaneRule right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleMasterLaneRule left, RoadRuleMasterLaneRule right)
            {
                return !(left == right);
            }
        }

        public struct RoadRuleSlaveLane : IJsonReadable, IJsonWritable, IEquatable<RoadRuleSlaveLane>
        {
            private int laneIndex;
            private VehicleValues<RoadRuleSlaveLaneRule> vehicleRules;
            private FieldValue<bool> keepInLane;

            public int LaneIndex => laneIndex;

            public void ReadFrom(int laneIndex)
            {
                this.laneIndex = laneIndex;
            }

            public void ReadFrom(SlaveLaneRules source)
            {
                vehicleRules.ReadFrom(source.m_VehicleRules, (ref value, source) => value.ReadFrom(source));
                keepInLane.ReadFrom(source.m_Options, (ref value, source) => value = source.HasFlag(SlaveLaneRules.Options.KeepInLane));
            }

            public void ApplyTo(ref SlaveLaneRules target)
            {
                vehicleRules.ApplyTo(ref target.m_VehicleRules, (value, ref target) => value.ApplyTo(ref target));
                keepInLane.ApplyTo(ref target.m_Options, (value, ref options) =>
                    options = value ? (options | SlaveLaneRules.Options.KeepInLane) : (options & ~SlaveLaneRules.Options.KeepInLane)
                );
            }

            public void Merge(RoadRuleSlaveLane other)
            {
                vehicleRules.Merge(other.vehicleRules);
                keepInLane.Merge(other.keepInLane);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(laneIndex));
                reader.Read(out laneIndex);
                reader.ReadProperty(nameof(vehicleRules));
                reader.Read(out vehicleRules);
                reader.ReadProperty(nameof(keepInLane));
                reader.Read(out keepInLane);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(laneIndex));
                writer.Write(laneIndex);
                writer.PropertyName(nameof(vehicleRules));
                writer.Write(vehicleRules);
                writer.PropertyName(nameof(keepInLane));
                writer.Write(keepInLane);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleSlaveLane other)
            {
                return laneIndex == other.laneIndex && vehicleRules.Equals(other.vehicleRules) && keepInLane == other.keepInLane;
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleSlaveLane lane && Equals(lane);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(laneIndex, vehicleRules, keepInLane);
            }

            public static bool operator ==(RoadRuleSlaveLane left, RoadRuleSlaveLane right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleSlaveLane left, RoadRuleSlaveLane right)
            {
                return !(left == right);
            }
        }

        public struct RoadRuleSlaveLaneRule : IJsonReadable, IJsonWritable, IEquatable<RoadRuleSlaveLaneRule>
        {
            private SlaveLaneRules.Rule.Option option;

            public void ReadFrom(SlaveLaneRules.Rule source)
            {
                option = source.m_Option;
            }

            public void ApplyTo(ref SlaveLaneRules.Rule target)
            {
                target.m_Option = option;
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(option));
                reader.Read(out int value);
                option = (SlaveLaneRules.Rule.Option)value;
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(option));
                writer.Write((int)option);
                writer.TypeEnd();
            }

            public bool Equals(RoadRuleSlaveLaneRule other)
            {
                return option == other.option;
            }

            public override bool Equals(object obj)
            {
                return obj is RoadRuleSlaveLaneRule rule && Equals(rule);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(option);
            }

            public static bool operator ==(RoadRuleSlaveLaneRule left, RoadRuleSlaveLaneRule right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(RoadRuleSlaveLaneRule left, RoadRuleSlaveLaneRule right)
            {
                return !(left == right);
            }
        }
    }
}
