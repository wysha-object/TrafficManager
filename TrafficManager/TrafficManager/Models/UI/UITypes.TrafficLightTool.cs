using System;
using System.Linq;
using cohtml.Net;
using Colossal.UI.Binding;
using TrafficManager.Components;
using TrafficManager.Extensions;
using TrafficManager.Utils;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Models.UI
{
    public partial class UITypes
    {
        public struct TrafficLightEdge : IJsonReadable, IJsonWritable, IEquatable<TrafficLightEdge>
        {
            private bool perLane;
            private Entity memberEntity;
            private Entity edgeEntity;
            private SignValues<SignalMask> signals;
            private float3 position;
            private float width;

            public Entity Member => memberEntity;
            public Entity Edge => edgeEntity;

            public void ReadFrom(NodeEdgeGroupMasks nodeEdgeGroupMasks, Entity memberEntity, float3 position, float width)
            {
                this.perLane = nodeEdgeGroupMasks.m_Options.HasFlag(NodeEdgeGroupMasks.Options.PerLane);
                this.memberEntity = memberEntity;
                this.edgeEntity = nodeEdgeGroupMasks.m_Edge;
                this.signals.ReadFrom(nodeEdgeGroupMasks.m_GroupMasks, (ref value, source) => value.ReadFromGroupMask(source));
                this.position = position;
                this.width = width;
            }

            public void ReadFrom(Models.SignValues<int> count)
            {
                this.signals.ReadFrom(count, (ref value, source) => value.ReadFromCount(source));
            }

            public void ApplyTo(ref NodeEdgeGroupMasks target)
            {
                target.m_Options = perLane ? (target.m_Options | NodeEdgeGroupMasks.Options.PerLane) : (target.m_Options & ~NodeEdgeGroupMasks.Options.PerLane);
                signals.ApplyTo(ref target.m_GroupMasks, (value, ref target) => value.ApplyTo(ref target));
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(perLane));
                reader.Read(out perLane);
                reader.ReadProperty(nameof(memberEntity));
                reader.Read(out memberEntity);
                reader.ReadProperty(nameof(edgeEntity));
                reader.Read(out edgeEntity);
                reader.ReadProperty(nameof(signals));
                reader.Read(out signals);
                reader.ReadProperty(nameof(position));
                reader.Read(out position);
                reader.ReadProperty(nameof(width));
                reader.Read(out width);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(perLane));
                writer.Write(perLane);
                writer.PropertyName(nameof(memberEntity));
                writer.Write(memberEntity);
                writer.PropertyName(nameof(edgeEntity));
                writer.Write(edgeEntity);
                writer.PropertyName(nameof(signals));
                writer.Write(signals);
                writer.PropertyName(nameof(position));
                writer.Write(position);
                writer.PropertyName(nameof(width));
                writer.Write(width);
                writer.TypeEnd();
            }

            public bool Equals(TrafficLightEdge other)
            {
                return perLane == other.perLane
                    && memberEntity.Equals(other.memberEntity)
                    && edgeEntity.Equals(other.edgeEntity)
                    && signals.Equals(other.signals)
                    && position.Equals(other.position)
                    && width.Equals(other.width);
            }

            public override bool Equals(object obj)
            {
                return obj is TrafficLightEdge edge && Equals(edge);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(perLane, memberEntity, edgeEntity, signals, position, width);
            }

            public static bool operator ==(TrafficLightEdge left, TrafficLightEdge right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(TrafficLightEdge left, TrafficLightEdge right)
            {
                return !(left == right);
            }
        }

        public struct TrafficLightLane : IJsonReadable, IJsonWritable, IEquatable<TrafficLightLane>
        {
            private Entity memberEntity;
            private Entity edgeEntity;
            private Entity subLaneEntity;
            private SignValues<SignalMask> signals;
            private float3 position;

            public Entity Member => memberEntity;
            public Entity Edge => edgeEntity;
            public Entity SubLane => subLaneEntity;

            public void ReadFrom(NodeSubLaneGroupMasks nodeSubLaneGroupMasks, Entity memberEntity, float3 position)
            {
                this.memberEntity = memberEntity;
                this.edgeEntity = nodeSubLaneGroupMasks.m_Edge;
                this.subLaneEntity = nodeSubLaneGroupMasks.m_SubLane;
                this.signals.ReadFrom(nodeSubLaneGroupMasks.m_GroupMasks, (ref value, source) => value.ReadFromGroupMask(source));
                this.position = position;
            }

            public void ReadFrom(Models.SignValues<int> count)
            {
                this.signals.ReadFrom(count, (ref value, source) => value.ReadFromCount(source));
            }

            public void ApplyTo(ref NodeSubLaneGroupMasks target)
            {
                signals.ApplyTo(ref target.m_GroupMasks, (value, ref target) => value.ApplyTo(ref target));
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(memberEntity));
                reader.Read(out memberEntity);
                reader.ReadProperty(nameof(edgeEntity));
                reader.Read(out edgeEntity);
                reader.ReadProperty(nameof(subLaneEntity));
                reader.Read(out subLaneEntity);
                reader.ReadProperty(nameof(signals));
                reader.Read(out signals);
                reader.ReadProperty(nameof(position));
                reader.Read(out position);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(memberEntity));
                writer.Write(memberEntity);
                writer.PropertyName(nameof(edgeEntity));
                writer.Write(edgeEntity);
                writer.PropertyName(nameof(subLaneEntity));
                writer.Write(subLaneEntity);
                writer.PropertyName(nameof(signals));
                writer.Write(signals);
                writer.PropertyName(nameof(position));
                writer.Write(position);
                writer.TypeEnd();
            }

            public bool Equals(TrafficLightLane other)
            {
                return memberEntity.Equals(other.memberEntity)
                    && edgeEntity.Equals(other.edgeEntity)
                    && subLaneEntity.Equals(other.subLaneEntity)
                    && signals.Equals(other.signals)
                    && position.Equals(other.position);
            }

            public override bool Equals(object obj)
            {
                return obj is TrafficLightLane lane && Equals(lane);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(memberEntity, edgeEntity, subLaneEntity, signals, position);
            }

            public static bool operator ==(TrafficLightLane left, TrafficLightLane right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(TrafficLightLane left, TrafficLightLane right)
            {
                return !(left == right);
            }
        }

        public struct SignalMask : IJsonReadable, IJsonWritable, IEquatable<SignalMask>
        {
            private int count;
            private bool[] signals;

            public void ReadFromGroupMask(ushort groupMask)
            {
                signals = MaskUtils.ToArray(groupMask);
            }

            public void ReadFromCount(int count)
            {
                this.count = count;
            }

            public void ApplyTo(ref ushort groupMask)
            {
                groupMask = MaskUtils.ToUshort(signals);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(count));
                reader.Read(out count);
                reader.ReadProperty(nameof(signals));
                reader.Read(out signals);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(count));
                writer.Write(count);
                writer.PropertyName(nameof(signals));
                writer.Write(signals);
                writer.TypeEnd();
            }

            public bool Equals(SignalMask other)
            {
                return count == other.count && Enumerable.SequenceEqual(signals, other.signals);
            }

            public override bool Equals(object obj)
            {
                return obj is SignalMask signals && Equals(signals);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(count, signals);
            }

            public static bool operator ==(SignalMask left, SignalMask right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(SignalMask left, SignalMask right)
            {
                return !(left == right);
            }
        }

        public struct TrafficLightGroup : IJsonReadable, IJsonWritable, IEquatable<TrafficLightGroup>
        {
            private Entity entity;
            private string name;
            private int currentPhaseIndex;
            private int manualPhaseIndex;
            private int timer;
            private int targetDuration;
            private float passedCarCount;
            private bool endPhasePrematurely;

            public string Name => name;

            public void ReadFrom(Entity entity, string name, Components.TrafficLightGroup source)
            {
                this.entity = entity;
                this.name = name;
                currentPhaseIndex = source.m_CurrentSignalGroup - 1;
                manualPhaseIndex = source.m_ManualSignalGroup - 1;
                timer = source.m_Timer;
                targetDuration = source.m_TargetDuration;
                passedCarCount = math.csum(source.m_PassedCarCount) / 4;
                endPhasePrematurely = source.m_Options.HasFlag(Components.TrafficLightGroup.Options.EndPhasePrematurely);
            }

            public void ApplyTo(ref Components.TrafficLightGroup target)
            {
                target.m_ManualSignalGroup = (byte)(manualPhaseIndex + 1);
                target.m_Options = endPhasePrematurely
                    ? (target.m_Options | Components.TrafficLightGroup.Options.EndPhasePrematurely)
                    : (target.m_Options & ~Components.TrafficLightGroup.Options.EndPhasePrematurely);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(entity));
                reader.Read(out entity);
                reader.ReadProperty(nameof(name));
                reader.Read(out name);
                reader.ReadProperty(nameof(currentPhaseIndex));
                reader.Read(out currentPhaseIndex);
                reader.ReadProperty(nameof(manualPhaseIndex));
                reader.Read(out manualPhaseIndex);
                reader.ReadProperty(nameof(timer));
                reader.Read(out timer);
                reader.ReadProperty(nameof(targetDuration));
                reader.Read(out targetDuration);
                reader.ReadProperty(nameof(passedCarCount));
                reader.Read(out passedCarCount);
                reader.ReadProperty(nameof(endPhasePrematurely));
                reader.Read(out endPhasePrematurely);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(entity));
                writer.Write(entity);
                writer.PropertyName(nameof(name));
                writer.Write(name);
                writer.PropertyName(nameof(currentPhaseIndex));
                writer.Write(currentPhaseIndex);
                writer.PropertyName(nameof(manualPhaseIndex));
                writer.Write(manualPhaseIndex);
                writer.PropertyName(nameof(timer));
                writer.Write(timer);
                writer.PropertyName(nameof(targetDuration));
                writer.Write(targetDuration);
                writer.PropertyName(nameof(passedCarCount));
                writer.Write(passedCarCount);
                writer.PropertyName(nameof(endPhasePrematurely));
                writer.Write(endPhasePrematurely);
                writer.TypeEnd();
            }

            public bool Equals(TrafficLightGroup other)
            {
                return entity.Equals(other.entity)
                    && name == other.name
                    && currentPhaseIndex == other.currentPhaseIndex
                    && manualPhaseIndex == other.manualPhaseIndex
                    && timer == other.timer
                    && targetDuration == other.targetDuration
                    && passedCarCount.Equals(other.passedCarCount)
                    && endPhasePrematurely == other.endPhasePrematurely;
            }

            public override bool Equals(object obj) => obj is TrafficLightGroup other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(entity, name, currentPhaseIndex, manualPhaseIndex, timer, targetDuration, passedCarCount, endPhasePrematurely);
        }

        public struct TrafficLightMember : IJsonWritable, IEquatable<TrafficLightMember>
        {
            public Entity entity;
            public float3 position;

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(entity));
                writer.Write(entity);
                writer.PropertyName(nameof(position));
                writer.Write(position);
                writer.TypeEnd();
            }

            public bool Equals(TrafficLightMember other) => entity.Equals(other.entity) && position.Equals(other.position);

            public override bool Equals(object obj) => obj is TrafficLightMember other && Equals(other);

            public override int GetHashCode() => HashCode.Combine(entity, position);
        }

        public struct CustomPhase : IJsonReadable, IJsonWritable, IEquatable<CustomPhase>
        {
            // 模拟数据
            private int turnsSinceLastRun;
            private int carLaneOccupied;
            private int trackLaneOccupied;
            private int pedestrianLaneOccupied;
            private float weightedWaiting;
            private int priority;

            // 配置
            private bool linkedWithNextPhase;
            private bool bindWithTemplate;
            private int minimumDuration;
            private int maximumDuration;
            private float targetDurationMultiplier;
            private float turnsSinceLastRunExponent;
            private float carLaneOccupiedMultiplier;
            private float trackLaneOccupiedMultiplier;
            private float pedestrianLaneOccupiedMultiplier;
            private float weightedWaitingMultiplier;
            private string name;
            private string bindTemplate;

            public void ReadFrom(Components.CustomPhase source)
            {
                turnsSinceLastRun = source.m_TurnsSinceLastRun;
                carLaneOccupied = source.m_CarLaneOccupied;
                trackLaneOccupied = source.m_TrackLaneOccupied;
                pedestrianLaneOccupied = source.m_PedestrianLaneOccupied;
                weightedWaiting = source.m_WeightedWaiting;
                priority = source.m_Priority;
                linkedWithNextPhase = source.m_Options.HasFlag(Components.CustomPhase.Options.LinkedWithNextPhase);
                bindWithTemplate = source.m_Options.HasFlag(Components.CustomPhase.Options.BindWithTemplate);
                minimumDuration = source.m_MinimumDuration;
                maximumDuration = source.m_MaximumDuration;
                targetDurationMultiplier = source.m_TargetDurationMultiplier;
                turnsSinceLastRunExponent = source.m_TurnsSinceLastRunExponent;
                carLaneOccupiedMultiplier = source.m_CarLaneOccupiedMultiplier;
                trackLaneOccupiedMultiplier = source.m_TrackLaneOccupiedMultiplier;
                pedestrianLaneOccupiedMultiplier = source.m_PedestrianLaneOccupiedMultiplier;
                weightedWaitingMultiplier = source.m_WeightedWaitingMultiplier;
                name = source.m_Name.ToString();
                bindTemplate = source.m_BindTemplate.ToString();
            }

            public void ReadFrom(CustomPhaseTemplate source)
            {
                name = source.m_Name.ToString();
                minimumDuration = source.m_MinimumDuration;
                maximumDuration = source.m_MaximumDuration;
                targetDurationMultiplier = source.m_TargetDurationMultiplier;
                turnsSinceLastRunExponent = source.m_TurnsSinceLastRunExponent;
                carLaneOccupiedMultiplier = source.m_CarLaneOccupiedMultiplier;
                trackLaneOccupiedMultiplier = source.m_TrackLaneOccupiedMultiplier;
                pedestrianLaneOccupiedMultiplier = source.m_PedestrianLaneOccupiedMultiplier;
                weightedWaitingMultiplier = source.m_WeightedWaitingMultiplier;
            }

            public void ApplyTo(ref Components.CustomPhase target)
            {
                target.m_Options = linkedWithNextPhase
                    ? (target.m_Options | Components.CustomPhase.Options.LinkedWithNextPhase)
                    : (target.m_Options & ~Components.CustomPhase.Options.LinkedWithNextPhase);
                target.m_Options = bindWithTemplate
                    ? (target.m_Options | Components.CustomPhase.Options.BindWithTemplate)
                    : (target.m_Options & ~Components.CustomPhase.Options.BindWithTemplate);
                target.m_MinimumDuration = (ushort)math.clamp(minimumDuration, 0, ushort.MaxValue);
                target.m_MaximumDuration = (ushort)math.clamp(maximumDuration, 0, ushort.MaxValue);
                target.m_TargetDurationMultiplier = targetDurationMultiplier;
                target.m_TurnsSinceLastRunExponent = turnsSinceLastRunExponent;
                target.m_CarLaneOccupiedMultiplier = carLaneOccupiedMultiplier;
                target.m_TrackLaneOccupiedMultiplier = trackLaneOccupiedMultiplier;
                target.m_PedestrianLaneOccupiedMultiplier = pedestrianLaneOccupiedMultiplier;
                target.m_WeightedWaitingMultiplier = weightedWaitingMultiplier;
                target.m_Name = name;
                target.m_BindTemplate = bindTemplate;
            }

            public void ApplyTo(ref CustomPhaseTemplate target)
            {
                target.m_MinimumDuration = (ushort)math.clamp(minimumDuration, 0, ushort.MaxValue);
                target.m_MaximumDuration = (ushort)math.clamp(maximumDuration, 0, ushort.MaxValue);
                target.m_TargetDurationMultiplier = targetDurationMultiplier;
                target.m_TurnsSinceLastRunExponent = turnsSinceLastRunExponent;
                target.m_CarLaneOccupiedMultiplier = carLaneOccupiedMultiplier;
                target.m_TrackLaneOccupiedMultiplier = trackLaneOccupiedMultiplier;
                target.m_PedestrianLaneOccupiedMultiplier = pedestrianLaneOccupiedMultiplier;
                target.m_WeightedWaitingMultiplier = weightedWaitingMultiplier;
                target.m_Name = bindTemplate;
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(turnsSinceLastRun));
                reader.Read(out turnsSinceLastRun);
                reader.ReadProperty(nameof(carLaneOccupied));
                reader.Read(out carLaneOccupied);
                reader.ReadProperty(nameof(trackLaneOccupied));
                reader.Read(out trackLaneOccupied);
                reader.ReadProperty(nameof(pedestrianLaneOccupied));
                reader.Read(out pedestrianLaneOccupied);
                reader.ReadProperty(nameof(weightedWaiting));
                reader.Read(out weightedWaiting);
                reader.ReadProperty(nameof(priority));
                reader.Read(out priority);
                reader.ReadProperty(nameof(linkedWithNextPhase));
                reader.Read(out linkedWithNextPhase);
                reader.ReadProperty(nameof(bindWithTemplate));
                reader.Read(out bindWithTemplate);
                reader.ReadProperty(nameof(minimumDuration));
                reader.Read(out minimumDuration);
                reader.ReadProperty(nameof(maximumDuration));
                reader.Read(out maximumDuration);
                reader.ReadProperty(nameof(targetDurationMultiplier));
                reader.Read(out targetDurationMultiplier);
                reader.ReadProperty(nameof(turnsSinceLastRunExponent));
                reader.Read(out turnsSinceLastRunExponent);
                reader.ReadProperty(nameof(carLaneOccupiedMultiplier));
                reader.Read(out carLaneOccupiedMultiplier);
                reader.ReadProperty(nameof(trackLaneOccupiedMultiplier));
                reader.Read(out trackLaneOccupiedMultiplier);
                reader.ReadProperty(nameof(pedestrianLaneOccupiedMultiplier));
                reader.Read(out pedestrianLaneOccupiedMultiplier);
                reader.ReadProperty(nameof(weightedWaitingMultiplier));
                reader.Read(out weightedWaitingMultiplier);
                reader.ReadProperty(nameof(name));
                reader.Read(out name);
                reader.ReadProperty(nameof(bindTemplate));
                reader.Read(out bindTemplate);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(turnsSinceLastRun));
                writer.Write(turnsSinceLastRun);
                writer.PropertyName(nameof(carLaneOccupied));
                writer.Write(carLaneOccupied);
                writer.PropertyName(nameof(trackLaneOccupied));
                writer.Write(trackLaneOccupied);
                writer.PropertyName(nameof(pedestrianLaneOccupied));
                writer.Write(pedestrianLaneOccupied);
                writer.PropertyName(nameof(weightedWaiting));
                writer.Write(weightedWaiting);
                writer.PropertyName(nameof(priority));
                writer.Write(priority);
                writer.PropertyName(nameof(linkedWithNextPhase));
                writer.Write(linkedWithNextPhase);
                writer.PropertyName(nameof(bindWithTemplate));
                writer.Write(bindWithTemplate);
                writer.PropertyName(nameof(minimumDuration));
                writer.Write(minimumDuration);
                writer.PropertyName(nameof(maximumDuration));
                writer.Write(maximumDuration);
                writer.PropertyName(nameof(targetDurationMultiplier));
                writer.Write(targetDurationMultiplier);
                writer.PropertyName(nameof(turnsSinceLastRunExponent));
                writer.Write(turnsSinceLastRunExponent);
                writer.PropertyName(nameof(carLaneOccupiedMultiplier));
                writer.Write(carLaneOccupiedMultiplier);
                writer.PropertyName(nameof(trackLaneOccupiedMultiplier));
                writer.Write(trackLaneOccupiedMultiplier);
                writer.PropertyName(nameof(pedestrianLaneOccupiedMultiplier));
                writer.Write(pedestrianLaneOccupiedMultiplier);
                writer.PropertyName(nameof(weightedWaitingMultiplier));
                writer.Write(weightedWaitingMultiplier);
                writer.PropertyName(nameof(name));
                writer.Write(name);
                writer.PropertyName(nameof(bindTemplate));
                writer.Write(bindTemplate);
                writer.TypeEnd();
            }

            public bool Equals(CustomPhase other)
            {
                return turnsSinceLastRun == other.turnsSinceLastRun
                    && carLaneOccupied == other.carLaneOccupied
                    && trackLaneOccupied == other.trackLaneOccupied
                    && pedestrianLaneOccupied == other.pedestrianLaneOccupied
                    && weightedWaiting == other.weightedWaiting
                    && priority == other.priority
                    && linkedWithNextPhase == other.linkedWithNextPhase
                    && bindWithTemplate == other.bindWithTemplate
                    && minimumDuration == other.minimumDuration
                    && maximumDuration == other.maximumDuration
                    && targetDurationMultiplier == other.targetDurationMultiplier
                    && turnsSinceLastRunExponent == other.turnsSinceLastRunExponent
                    && carLaneOccupiedMultiplier == other.carLaneOccupiedMultiplier
                    && trackLaneOccupiedMultiplier == other.trackLaneOccupiedMultiplier
                    && pedestrianLaneOccupiedMultiplier == other.pedestrianLaneOccupiedMultiplier
                    && weightedWaitingMultiplier == other.weightedWaitingMultiplier
                    && name == other.name
                    && bindTemplate == other.bindTemplate;
            }

            public override bool Equals(object obj)
            {
                return obj is CustomPhase phase && Equals(phase);
            }

            public override int GetHashCode()
            {
                HashCode hash = new HashCode();
                hash.Add(turnsSinceLastRun);
                hash.Add(carLaneOccupied);
                hash.Add(trackLaneOccupied);
                hash.Add(pedestrianLaneOccupied);
                hash.Add(weightedWaiting);
                hash.Add(priority);
                hash.Add(linkedWithNextPhase);
                hash.Add(bindWithTemplate);
                hash.Add(minimumDuration);
                hash.Add(maximumDuration);
                hash.Add(targetDurationMultiplier);
                hash.Add(turnsSinceLastRunExponent);
                hash.Add(carLaneOccupiedMultiplier);
                hash.Add(trackLaneOccupiedMultiplier);
                hash.Add(pedestrianLaneOccupiedMultiplier);
                hash.Add(weightedWaitingMultiplier);
                hash.Add(name);
                hash.Add(bindTemplate);
                return hash.ToHashCode();
            }

            public static bool operator ==(CustomPhase left, CustomPhase right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(CustomPhase left, CustomPhase right)
            {
                return !(left == right);
            }
        }
    }
}
