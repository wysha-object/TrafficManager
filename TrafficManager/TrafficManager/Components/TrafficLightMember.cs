using System.Linq;
using Colossal.Serialization.Entities;
using Game.Vehicles;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Components
{
    public struct TrafficLightMember : IComponentData, ISerializable
    {
        public Entity m_TrafficLightGroup;
        public int m_NextPassedCarCount;

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_TrafficLightGroup);
            writer.Write(m_NextPassedCarCount);
        }

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_TrafficLightGroup);
            reader.Read(out m_NextPassedCarCount);
        }
    }
}
