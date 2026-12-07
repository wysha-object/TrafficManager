using System;
using System.Collections.Generic;
using Colossal.UI.Binding;
using TrafficManager.Extensions;
using TrafficManager.Utils;
using UnityEngine;

namespace TrafficManager.Models.UI
{
    public static partial class UITypes
    {
        public delegate void ReadFrom<T, S>(ref T value, S source);
        public delegate void ApplyTo<T, S>(T value, ref S target);

        public enum FieldState
        {
            Applied = 0,
            PartiallyApplied = 1,
        }

        public struct FieldValue<T> : IJsonReadable, IJsonWritable, IEquatable<FieldValue<T>>
        {
            public FieldState state;
            public T value;

            public void ReadFrom<S>(S source, ReadFrom<T, S> readFrom)
            {
                readFrom(ref value, source);
            }

            public void ApplyTo<S>(ref S target, ApplyTo<T, S> applyTo)
            {
                if (state == FieldState.Applied)
                {
                    applyTo(value, ref target);
                }
            }

            public void Merge(FieldValue<T> other)
            {
                if (state == FieldState.Applied && other.state == FieldState.Applied && Equals(other))
                {
                    return;
                }

                state = FieldState.PartiallyApplied;
                value = default;
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(this.state));
                reader.Read(out int state);
                this.state = (FieldState)state;
                reader.ReadProperty(nameof(this.value));
                reader.TryRead(out value);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(state));
                writer.Write((int)state);
                writer.PropertyName(nameof(value));
                writer.TryWrite(value);
                writer.TypeEnd();
            }

            public bool Equals(FieldValue<T> other)
            {
                return state == other.state && EqualityComparer<T>.Default.Equals(value, other.value);
            }

            public override bool Equals(object obj)
            {
                return obj is FieldValue<T> value && Equals(value);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(state, value);
            }

            public static bool operator ==(FieldValue<T> left, FieldValue<T> right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(FieldValue<T> left, FieldValue<T> right)
            {
                return !(left == right);
            }
        }

        public struct SignValues<T> : IJsonReadable, IJsonWritable, IEquatable<SignValues<T>>
        {
            public TurnMasks<T> car;

            public TurnMasks<T> track;

            public T pedestrian;

            public void ReadFrom<S>(Models.SignValues<S> source, ReadFrom<T, S> readFrom)
            {
                car.ReadFrom(source.m_Car, readFrom);
                track.ReadFrom(source.m_Track, readFrom);
                readFrom(ref pedestrian, source.m_Pedestrian);
            }

            public void ApplyTo<S>(ref Models.SignValues<S> target, ApplyTo<T, S> applyTo)
            {
                car.ApplyTo(ref target.m_Car, applyTo);
                track.ApplyTo(ref target.m_Track, applyTo);
                applyTo(pedestrian, ref target.m_Pedestrian);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(car));
                reader.Read(out car);
                reader.ReadProperty(nameof(track));
                reader.Read(out track);
                reader.ReadProperty(nameof(pedestrian));
                reader.TryRead(out pedestrian);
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
                writer.TryWrite(pedestrian);
                writer.TypeEnd();
            }

            public bool Equals(SignValues<T> other)
            {
                return car.Equals(other.car) && track.Equals(other.track) && EqualityComparer<T>.Default.Equals(pedestrian, other.pedestrian);
            }

            public override bool Equals(object obj)
            {
                return obj is SignValues<T> values && Equals(values);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(car, track, pedestrian);
            }

            public static bool operator ==(SignValues<T> left, SignValues<T> right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(SignValues<T> left, SignValues<T> right)
            {
                return !(left == right);
            }
        }

        public struct TurnMasks<T> : IJsonReadable, IJsonWritable, IEquatable<TurnMasks<T>>
        {
            public T straight;

            public T left;

            public T right;

            public T uTurnLeft;

            public T uTurnRight;

            public void ReadFrom<S>(Models.SignValues<S>.TurnMasks source, ReadFrom<T, S> readFrom)
            {
                readFrom(ref straight, source.m_Straight);
                readFrom(ref left, source.m_Left);
                readFrom(ref right, source.m_Right);
                readFrom(ref uTurnLeft, source.m_UTurnLeft);
                readFrom(ref uTurnRight, source.m_UTurnRight);
            }

            public void ApplyTo<S>(ref Models.SignValues<S>.TurnMasks target, ApplyTo<T, S> applyTo)
            {
                applyTo(straight, ref target.m_Straight);
                applyTo(left, ref target.m_Left);
                applyTo(right, ref target.m_Right);
                applyTo(uTurnLeft, ref target.m_UTurnLeft);
                applyTo(uTurnRight, ref target.m_UTurnRight);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(straight));
                reader.TryRead(out straight);
                reader.ReadProperty(nameof(left));
                reader.TryRead(out left);
                reader.ReadProperty(nameof(right));
                reader.TryRead(out right);
                reader.ReadProperty(nameof(uTurnLeft));
                reader.TryRead(out uTurnLeft);
                reader.ReadProperty(nameof(uTurnRight));
                reader.TryRead(out uTurnRight);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(straight));
                writer.TryWrite(straight);
                writer.PropertyName(nameof(left));
                writer.TryWrite(left);
                writer.PropertyName(nameof(right));
                writer.TryWrite(right);
                writer.PropertyName(nameof(uTurnLeft));
                writer.TryWrite(uTurnLeft);
                writer.PropertyName(nameof(uTurnRight));
                writer.TryWrite(uTurnRight);
                writer.TypeEnd();
            }

            public bool Equals(TurnMasks<T> other)
            {
                return EqualityComparer<T>.Default.Equals(straight, other.straight)
                    && EqualityComparer<T>.Default.Equals(left, other.left)
                    && EqualityComparer<T>.Default.Equals(right, other.right)
                    && EqualityComparer<T>.Default.Equals(uTurnLeft, other.uTurnLeft)
                    && EqualityComparer<T>.Default.Equals(uTurnRight, other.uTurnRight);
            }

            public override bool Equals(object obj)
            {
                return obj is TurnMasks<T> masks && Equals(masks);
            }

            public override int GetHashCode()
            {
                return HashCode.Combine(straight, left, right, uTurnLeft, uTurnRight);
            }

            public static bool operator ==(TurnMasks<T> left, TurnMasks<T> right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(TurnMasks<T> left, TurnMasks<T> right)
            {
                return !(left == right);
            }
        }

        public struct VehicleValues<T> : IJsonReadable, IJsonWritable, IEquatable<VehicleValues<T>>
        {
            private FieldValue<T> personalCar;
            private FieldValue<T> taxi;
            private FieldValue<T> publicTransport;
            private FieldValue<T> deliveryTruck;
            private FieldValue<T> maintenance;
            private FieldValue<T> ambulance;
            private FieldValue<T> hearse;
            private FieldValue<T> garbageTruck;
            private FieldValue<T> fireTruck;
            private FieldValue<T> police;
            private FieldValue<T> postVan;
            private FieldValue<T> bicycle;

            public void ReadFrom<S>(Models.VehicleValues<S> source, ReadFrom<T, S> readFrom)
            {
                personalCar.ReadFrom(source.m_PersonalCar, readFrom);
                taxi.ReadFrom(source.m_Taxi, readFrom);
                publicTransport.ReadFrom(source.m_PublicTransport, readFrom);
                deliveryTruck.ReadFrom(source.m_DeliveryTruck, readFrom);
                maintenance.ReadFrom(source.m_Maintenance, readFrom);
                ambulance.ReadFrom(source.m_Ambulance, readFrom);
                hearse.ReadFrom(source.m_Hearse, readFrom);
                garbageTruck.ReadFrom(source.m_GarbageTruck, readFrom);
                fireTruck.ReadFrom(source.m_FireTruck, readFrom);
                police.ReadFrom(source.m_Police, readFrom);
                postVan.ReadFrom(source.m_PostVan, readFrom);
                bicycle.ReadFrom(source.m_Bicycle, readFrom);
            }

            public void ApplyTo<S>(ref Models.VehicleValues<S> target, ApplyTo<T, S> applyTo)
            {
                personalCar.ApplyTo(ref target.m_PersonalCar, applyTo);
                taxi.ApplyTo(ref target.m_Taxi, applyTo);
                publicTransport.ApplyTo(ref target.m_PublicTransport, applyTo);
                deliveryTruck.ApplyTo(ref target.m_DeliveryTruck, applyTo);
                maintenance.ApplyTo(ref target.m_Maintenance, applyTo);
                ambulance.ApplyTo(ref target.m_Ambulance, applyTo);
                hearse.ApplyTo(ref target.m_Hearse, applyTo);
                garbageTruck.ApplyTo(ref target.m_GarbageTruck, applyTo);
                fireTruck.ApplyTo(ref target.m_FireTruck, applyTo);
                police.ApplyTo(ref target.m_Police, applyTo);
                postVan.ApplyTo(ref target.m_PostVan, applyTo);
                bicycle.ApplyTo(ref target.m_Bicycle, applyTo);
            }

            public void Merge(VehicleValues<T> other)
            {
                personalCar.Merge(other.personalCar);
                taxi.Merge(other.taxi);
                publicTransport.Merge(other.publicTransport);
                deliveryTruck.Merge(other.deliveryTruck);
                maintenance.Merge(other.maintenance);
                ambulance.Merge(other.ambulance);
                hearse.Merge(other.hearse);
                garbageTruck.Merge(other.garbageTruck);
                fireTruck.Merge(other.fireTruck);
                police.Merge(other.police);
                postVan.Merge(other.postVan);
                bicycle.Merge(other.bicycle);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(personalCar));
                reader.Read(out personalCar);
                reader.ReadProperty(nameof(taxi));
                reader.Read(out taxi);
                reader.ReadProperty(nameof(publicTransport));
                reader.Read(out publicTransport);
                reader.ReadProperty(nameof(deliveryTruck));
                reader.Read(out deliveryTruck);
                reader.ReadProperty(nameof(maintenance));
                reader.Read(out maintenance);
                reader.ReadProperty(nameof(ambulance));
                reader.Read(out ambulance);
                reader.ReadProperty(nameof(hearse));
                reader.Read(out hearse);
                reader.ReadProperty(nameof(garbageTruck));
                reader.Read(out garbageTruck);
                reader.ReadProperty(nameof(fireTruck));
                reader.Read(out fireTruck);
                reader.ReadProperty(nameof(police));
                reader.Read(out police);
                reader.ReadProperty(nameof(postVan));
                reader.Read(out postVan);
                reader.ReadProperty(nameof(bicycle));
                reader.Read(out bicycle);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(GetType().FullName);
                writer.PropertyName(nameof(personalCar));
                writer.Write(personalCar);
                writer.PropertyName(nameof(taxi));
                writer.Write(taxi);
                writer.PropertyName(nameof(publicTransport));
                writer.Write(publicTransport);
                writer.PropertyName(nameof(deliveryTruck));
                writer.Write(deliveryTruck);
                writer.PropertyName(nameof(maintenance));
                writer.Write(maintenance);
                writer.PropertyName(nameof(ambulance));
                writer.Write(ambulance);
                writer.PropertyName(nameof(hearse));
                writer.Write(hearse);
                writer.PropertyName(nameof(garbageTruck));
                writer.Write(garbageTruck);
                writer.PropertyName(nameof(fireTruck));
                writer.Write(fireTruck);
                writer.PropertyName(nameof(police));
                writer.Write(police);
                writer.PropertyName(nameof(postVan));
                writer.Write(postVan);
                writer.PropertyName(nameof(bicycle));
                writer.Write(bicycle);
                writer.TypeEnd();
            }

            public bool Equals(VehicleValues<T> other)
            {
                return personalCar.Equals(other.personalCar)
                    && taxi.Equals(other.taxi)
                    && publicTransport.Equals(other.publicTransport)
                    && deliveryTruck.Equals(other.deliveryTruck)
                    && maintenance.Equals(other.maintenance)
                    && ambulance.Equals(other.ambulance)
                    && hearse.Equals(other.hearse)
                    && garbageTruck.Equals(other.garbageTruck)
                    && fireTruck.Equals(other.fireTruck)
                    && police.Equals(other.police)
                    && postVan.Equals(other.postVan)
                    && bicycle.Equals(other.bicycle);
            }

            public override bool Equals(object obj)
            {
                return obj is VehicleValues<T> rules && Equals(rules);
            }

            public override int GetHashCode()
            {
                HashCode hash = new HashCode();
                hash.Add(personalCar);
                hash.Add(taxi);
                hash.Add(publicTransport);
                hash.Add(deliveryTruck);
                hash.Add(maintenance);
                hash.Add(ambulance);
                hash.Add(hearse);
                hash.Add(garbageTruck);
                hash.Add(fireTruck);
                hash.Add(police);
                hash.Add(postVan);
                hash.Add(bicycle);
                return hash.ToHashCode();
            }

            public static bool operator ==(VehicleValues<T> left, VehicleValues<T> right)
            {
                return left.Equals(right);
            }

            public static bool operator !=(VehicleValues<T> left, VehicleValues<T> right)
            {
                return !(left == right);
            }
        }
    }
}
