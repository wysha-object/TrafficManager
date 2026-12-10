using Colossal.Serialization.Entities;
using TrafficManager.Models;

namespace TrafficManager.Extensions
{
    public static class SerializableExtensions
    {
        public static void Read<T>(this IReader reader, out SignValues<T> value)
            where T : unmanaged, ISerializable
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out value.m_Car);
            reader.Read(out value.m_Track);
            reader.Read(out value.m_Pedestrian);
        }

        public static void Write<T>(this IWriter writer, SignValues<T> value)
            where T : unmanaged, ISerializable
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(value.m_Car);
            writer.Write(value.m_Track);
            writer.Write(value.m_Pedestrian);
        }

        public static void Read(this IReader reader, out SignValues<ushort> value)
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out value.m_Car);
            reader.Read(out value.m_Track);
            reader.Read(out value.m_Pedestrian);
        }

        public static void Write(this IWriter writer, SignValues<ushort> value)
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(value.m_Car);
            writer.Write(value.m_Track);
            writer.Write(value.m_Pedestrian);
        }

        public static void Read<T>(this IReader reader, out SignValues<T>.TurnMasks value)
            where T : unmanaged, ISerializable
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out value.m_Straight);
            reader.Read(out value.m_Left);
            reader.Read(out value.m_Right);
            reader.Read(out value.m_UTurnLeft);
            reader.Read(out value.m_UTurnRight);
        }

        public static void Write<T>(this IWriter writer, SignValues<T>.TurnMasks value)
            where T : unmanaged, ISerializable
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(value.m_Straight);
            writer.Write(value.m_Left);
            writer.Write(value.m_Right);
            writer.Write(value.m_UTurnLeft);
            writer.Write(value.m_UTurnRight);
        }

        public static void Read(this IReader reader, out SignValues<ushort>.TurnMasks value)
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out value.m_Straight);
            reader.Read(out value.m_Left);
            reader.Read(out value.m_Right);
            reader.Read(out value.m_UTurnLeft);
            reader.Read(out value.m_UTurnRight);
        }

        public static void Write(this IWriter writer, SignValues<ushort>.TurnMasks value)
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(value.m_Straight);
            writer.Write(value.m_Left);
            writer.Write(value.m_Right);
            writer.Write(value.m_UTurnLeft);
            writer.Write(value.m_UTurnRight);
        }

        public static void Read<T>(this IReader reader, out VehicleValues<T> value)
            where T : unmanaged, ISerializable
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out value.m_PersonalCar);
            reader.Read(out value.m_Taxi);
            reader.Read(out value.m_PublicTransport);
            reader.Read(out value.m_DeliveryTruck);
            reader.Read(out value.m_Maintenance);
            reader.Read(out value.m_Ambulance);
            reader.Read(out value.m_Hearse);
            reader.Read(out value.m_GarbageTruck);
            reader.Read(out value.m_FireTruck);
            reader.Read(out value.m_Police);
            reader.Read(out value.m_PostVan);
            reader.Read(out value.m_Bicycle);
        }

        public static void Write<T>(this IWriter writer, VehicleValues<T> value)
            where T : unmanaged, ISerializable
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(value.m_PersonalCar);
            writer.Write(value.m_Taxi);
            writer.Write(value.m_PublicTransport);
            writer.Write(value.m_DeliveryTruck);
            writer.Write(value.m_Maintenance);
            writer.Write(value.m_Ambulance);
            writer.Write(value.m_Hearse);
            writer.Write(value.m_GarbageTruck);
            writer.Write(value.m_FireTruck);
            writer.Write(value.m_Police);
            writer.Write(value.m_PostVan);
            writer.Write(value.m_Bicycle);
        }
    }
}
