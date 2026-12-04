using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using TrafficManager.Models;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Components
{
    public struct NodeEdgeGroupMasks() : IBufferElementData, ISerializable
    {
        public enum Options : byte
        {
            PerLane = 1 << 0,
        }

        public Options m_Options;
        public Entity m_Edge;
        public GroupMasks m_GroupMasks;

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write((byte)m_Options);
            writer.Write(m_Edge);
            writer.Write(m_GroupMasks);
        }

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out byte options);
            m_Options = (Options)options;
            reader.Read(out m_Edge);
            reader.Read(out m_GroupMasks);
        }
    }
}
