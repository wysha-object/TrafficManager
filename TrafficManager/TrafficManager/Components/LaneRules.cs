using System;
using Colossal.Serialization.Entities;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct LaneRules : IComponentData, ISerializable
    {
        [Flags]
        public enum Options : byte
        {
            ResetToDefault = 1 << 0,
        }

        public Options m_Options;
        public float m_SpeedLimit;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out byte options);
            m_Options = (Options)options;
            reader.Read(out m_SpeedLimit);
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write((byte)m_Options);
            writer.Write(m_SpeedLimit);
        }
    }
}
