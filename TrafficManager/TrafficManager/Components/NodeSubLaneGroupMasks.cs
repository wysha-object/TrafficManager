using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using TrafficManager.Models;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Components
{
    public struct NodeSubLaneGroupMasks : IBufferElementData, ISerializable
    {
        public Entity m_Edge;

        public Entity m_SubLane;

        public GroupMasks m_GroupMasks;

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_Edge);
            writer.Write(m_SubLane);
            writer.Write(m_GroupMasks);
        }

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_Edge);
            reader.Read(out m_SubLane);
            reader.Read(out m_GroupMasks);
        }
    }
}
