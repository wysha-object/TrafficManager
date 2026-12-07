using System;
using Colossal.Serialization.Entities;
using TrafficManager.Extensions;
using TrafficManager.Models;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct SlaveLaneRules : IComponentData, ISerializable
    {
        [Flags]
        public enum Options : byte
        {
            None = 0,
            KeepInLane = 1 << 0,
        }

        public struct Rule : ISerializable
        {
            public enum Option : byte
            {
                None = 0,

                Prefer = 1,

                Forbidden = 2,

                Disallow = 3,
            }

            public Option m_Option;

            public void Deserialize<TReader>(TReader reader)
                where TReader : IReader
            {
                reader.Read(out ushort schemaVersion);

                reader.Read(out byte options);
                m_Option = (Option)options;
            }

            public void Serialize<TWriter>(TWriter writer)
                where TWriter : IWriter
            {
                ushort schemaVersion = 1;
                writer.Write(schemaVersion);

                writer.Write((byte)m_Option);
            }
        }

        public Options m_Options;

        public VehicleValues<Rule> m_VehicleRules;

        void ISerializable.Deserialize<TReader>(TReader reader)
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out byte options);
            m_Options = (Options)options;
            reader.Read(out m_VehicleRules);
        }

        void ISerializable.Serialize<TWriter>(TWriter writer)
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write((byte)m_Options);
            writer.Write(m_VehicleRules);
        }
    }
}
