using Colossal.Serialization.Entities;

namespace TrafficManager.Models
{
    public struct GroupMask : ISerializable
    {
        public ushort m_GroupMask;

        public int m_Count;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_GroupMask);
            reader.Read(out m_Count);
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_GroupMask);
            writer.Write(m_Count);
        }
    }
}
