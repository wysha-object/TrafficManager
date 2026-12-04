using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Colossal.UI.Binding;
using TrafficManager.Utils;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Models.UI
{
    public static partial class UITypes
    {
        public struct TrafficLightEdge : IJsonReadable, IJsonWritable, IEquatable<TrafficLightEdge>
        {
            public bool perLane;
            public Entity memberEntity;
            public Entity edgeEntity;
            public SignalMasks signals;
            public float3 position;
            public float width;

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
            public Entity memberEntity;
            public Entity edgeEntity;
            public Entity subLaneEntity;
            public SignalMasks signals;
            public float3 position;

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

        public struct SignalMasks : IJsonReadable, IJsonWritable, IEquatable<SignalMasks>
        {
            public TurnSignalMasks car;

            public TurnSignalMasks track;

            public SignalMask pedestrian;

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(car));
                reader.Read(out car);
                reader.ReadProperty(nameof(track));
                reader.Read(out track);
                reader.ReadProperty(nameof(pedestrian));
                reader.Read(out pedestrian);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(car));
                writer.Write(car);
                writer.PropertyName(nameof(track));
                writer.Write(track);
                writer.PropertyName(nameof(pedestrian));
                writer.Write(pedestrian);
                writer.TypeEnd();
            }

            public bool Equals(SignalMasks other)
            {
                return car.Equals(other.car) && track.Equals(other.track) && pedestrian.Equals(other.pedestrian);
            }

            public override bool Equals(object obj)
            {
                return obj is SignalMasks signals && Equals(signals);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(car, track, pedestrian);
            }

            public static implicit operator GroupMasks(SignalMasks signalMasks)
            {
                return new GroupMasks
                {
                    m_Car = signalMasks.car,
                    m_Track = signalMasks.track,
                    m_Pedestrian = GroupMaskUtils.ToUshort(signalMasks.pedestrian.signals),
                };
            }

            public static implicit operator SignalMasks(GroupMasks groupMasks)
            {
                return new SignalMasks
                {
                    car = groupMasks.m_Car,
                    track = groupMasks.m_Track,
                    pedestrian = new SignalMask { signals = GroupMaskUtils.ToArray(groupMasks.m_Pedestrian) },
                };
            }

            public static bool operator ==(SignalMasks left, SignalMasks right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(SignalMasks left, SignalMasks right)
            {
                return !(left == right);
            }
        }

        public struct TurnSignalMasks : IJsonReadable, IJsonWritable, IEquatable<TurnSignalMasks>
        {
            public SignalMask straight;

            public SignalMask left;

            public SignalMask right;

            public SignalMask uTurnLeft;

            public SignalMask uTurnRight;

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(straight));
                reader.Read(out straight);
                reader.ReadProperty(nameof(left));
                reader.Read(out left);
                reader.ReadProperty(nameof(right));
                reader.Read(out right);
                reader.ReadProperty(nameof(uTurnLeft));
                reader.Read(out uTurnLeft);
                reader.ReadProperty(nameof(uTurnRight));
                reader.Read(out uTurnRight);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(straight));
                writer.Write(straight);
                writer.PropertyName(nameof(left));
                writer.Write(left);
                writer.PropertyName(nameof(right));
                writer.Write(right);
                writer.PropertyName(nameof(uTurnLeft));
                writer.Write(uTurnLeft);
                writer.PropertyName(nameof(uTurnRight));
                writer.Write(uTurnRight);
                writer.TypeEnd();
            }

            public bool Equals(TurnSignalMasks other)
            {
                return straight.Equals(other.straight)
                    && left.Equals(other.left)
                    && right.Equals(other.right)
                    && uTurnLeft.Equals(other.uTurnLeft)
                    && uTurnRight.Equals(other.uTurnRight);
            }

            public override bool Equals(object obj)
            {
                return obj is TurnSignalMasks signals && Equals(signals);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(straight, left, right, uTurnLeft, uTurnRight);
            }

            public static implicit operator GroupMasks.TurnMasks(TurnSignalMasks turnSignalMasks)
            {
                return new GroupMasks.TurnMasks
                {
                    m_Straight = GroupMaskUtils.ToUshort(turnSignalMasks.straight.signals),
                    m_Left = GroupMaskUtils.ToUshort(turnSignalMasks.left.signals),
                    m_Right = GroupMaskUtils.ToUshort(turnSignalMasks.right.signals),
                    m_UTurnLeft = GroupMaskUtils.ToUshort(turnSignalMasks.uTurnLeft.signals),
                    m_UTurnRight = GroupMaskUtils.ToUshort(turnSignalMasks.uTurnRight.signals),
                };
            }

            public static implicit operator TurnSignalMasks(GroupMasks.TurnMasks turnMasks)
            {
                return new TurnSignalMasks
                {
                    straight = new SignalMask { signals = GroupMaskUtils.ToArray(turnMasks.m_Straight) },
                    left = new SignalMask { signals = GroupMaskUtils.ToArray(turnMasks.m_Left) },
                    right = new SignalMask { signals = GroupMaskUtils.ToArray(turnMasks.m_Right) },
                    uTurnLeft = new SignalMask { signals = GroupMaskUtils.ToArray(turnMasks.m_UTurnLeft) },
                    uTurnRight = new SignalMask { signals = GroupMaskUtils.ToArray(turnMasks.m_UTurnRight) },
                };
            }

            public static bool operator ==(TurnSignalMasks left, TurnSignalMasks right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(TurnSignalMasks left, TurnSignalMasks right)
            {
                return !(left == right);
            }
        }

        public struct SignalMask : IJsonReadable, IJsonWritable, IEquatable<SignalMask>
        {
            public int count;
            public bool[] signals;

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
            public Entity entity;
            public string name;
            public int currentPhaseIndex;
            public int manualPhaseIndex;
            public int timer;
            public int targetDuration;
            public float passedCarCount;
            public bool endPhasePrematurely;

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
            public uint turnsSinceLastRun;
            public uint carLaneOccupied;
            public uint trackLaneOccupied;
            public uint pedestrianLaneOccupied;
            public float weightedWaiting;
            public int priority;

            // 配置
            public bool linkedWithNextPhase;
            public bool bindWithTemplate;
            public uint minimumDuration;
            public uint maximumDuration;
            public float targetDurationMultiplier;
            public float turnsSinceLastRunExponent;
            public float carLaneOccupiedMultiplier;
            public float trackLaneOccupiedMultiplier;
            public float pedestrianLaneOccupiedMultiplier;
            public float weightedWaitingMultiplier;
            public string name;
            public string bindTemplate;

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

            public static implicit operator Components.CustomPhase(CustomPhase customPhase)
            {
                return new Components.CustomPhase
                {
                    m_TurnsSinceLastRun = (ushort)customPhase.turnsSinceLastRun,
                    m_CarLaneOccupied = (ushort)customPhase.carLaneOccupied,
                    m_TrackLaneOccupied = (ushort)customPhase.trackLaneOccupied,
                    m_PedestrianLaneOccupied = (ushort)customPhase.pedestrianLaneOccupied,
                    m_WeightedWaiting = customPhase.weightedWaiting,
                    m_Priority = customPhase.priority,
                    m_Options =
                        (customPhase.linkedWithNextPhase ? Components.CustomPhase.Options.LinkedWithNextPhase : 0)
                        | (customPhase.bindWithTemplate ? Components.CustomPhase.Options.BindWithTemplate : 0),
                    m_MinimumDuration = (ushort)customPhase.minimumDuration,
                    m_MaximumDuration = (ushort)customPhase.maximumDuration,
                    m_TargetDurationMultiplier = customPhase.targetDurationMultiplier,
                    m_TurnsSinceLastRunExponent = customPhase.turnsSinceLastRunExponent,
                    m_CarLaneOccupiedMultiplier = customPhase.carLaneOccupiedMultiplier,
                    m_TrackLaneOccupiedMultiplier = customPhase.trackLaneOccupiedMultiplier,
                    m_PedestrianLaneOccupiedMultiplier = customPhase.pedestrianLaneOccupiedMultiplier,
                    m_WeightedWaitingMultiplier = customPhase.weightedWaitingMultiplier,
                    m_Name = new FixedString64Bytes(customPhase.name),
                    m_BindTemplate = new FixedString64Bytes(customPhase.bindTemplate),
                };
            }

            public static implicit operator CustomPhase(Components.CustomPhase customPhase)
            {
                return new CustomPhase
                {
                    turnsSinceLastRun = customPhase.m_TurnsSinceLastRun,
                    carLaneOccupied = customPhase.m_CarLaneOccupied,
                    trackLaneOccupied = customPhase.m_TrackLaneOccupied,
                    pedestrianLaneOccupied = customPhase.m_PedestrianLaneOccupied,
                    weightedWaiting = customPhase.m_WeightedWaiting,
                    priority = customPhase.m_Priority,
                    linkedWithNextPhase = (customPhase.m_Options & Components.CustomPhase.Options.LinkedWithNextPhase) != 0,
                    bindWithTemplate = (customPhase.m_Options & Components.CustomPhase.Options.BindWithTemplate) != 0,
                    minimumDuration = customPhase.m_MinimumDuration,
                    maximumDuration = customPhase.m_MaximumDuration,
                    targetDurationMultiplier = customPhase.m_TargetDurationMultiplier,
                    turnsSinceLastRunExponent = customPhase.m_TurnsSinceLastRunExponent,
                    carLaneOccupiedMultiplier = customPhase.m_CarLaneOccupiedMultiplier,
                    trackLaneOccupiedMultiplier = customPhase.m_TrackLaneOccupiedMultiplier,
                    pedestrianLaneOccupiedMultiplier = customPhase.m_PedestrianLaneOccupiedMultiplier,
                    weightedWaitingMultiplier = customPhase.m_WeightedWaitingMultiplier,
                    name = customPhase.m_Name.ToString(),
                    bindTemplate = customPhase.m_BindTemplate.ToString(),
                };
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
