using Colossal.Serialization.Entities;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct LaneRules : IComponentData, ISerializable
    {
        public float m_SpeedLimit;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_SpeedLimit);
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_SpeedLimit);
        }
    }
}
