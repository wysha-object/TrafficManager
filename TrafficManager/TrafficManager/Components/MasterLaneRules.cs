using Colossal.Serialization.Entities;
using TrafficManager.Extensions;
using TrafficManager.Models;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct MasterLaneRules : IComponentData, ISerializable
    {
        public struct Rule : ISerializable
        {
            public enum Option : byte
            {
                None = 0,

                Forbidden = 1,

                Disallow = 2,

                FixedCost = 3,
            }

            public Option m_Option;
            public ushort m_FixedCost;

            public void Deserialize<TReader>(TReader reader)
                where TReader : IReader
            {
                reader.Read(out ushort schemaVersion);

                reader.Read(out byte options);
                m_Option = (Option)options;
                reader.Read(out m_FixedCost);
            }

            public void Serialize<TWriter>(TWriter writer)
                where TWriter : IWriter
            {
                ushort schemaVersion = 1;
                writer.Write(schemaVersion);

                writer.Write((byte)m_Option);
                writer.Write(m_FixedCost);
            }
        }

        public VehicleValues<Rule> m_VehicleRules;

        void ISerializable.Deserialize<TReader>(TReader reader)
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_VehicleRules);
        }

        void ISerializable.Serialize<TWriter>(TWriter writer)
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_VehicleRules);
        }
    }
}
