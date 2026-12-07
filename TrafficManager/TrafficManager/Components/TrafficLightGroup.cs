using System;
using Colossal.Serialization.Entities;
using Game.Net;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Components
{
    public struct TrafficLightGroup : IComponentData, ISerializable
    {
        [Flags]
        public enum Options : uint
        {
            EndPhasePrematurely = 1 << 0,
        }

        public Options m_Options;
        public TrafficLightState m_State;
        public byte m_ManualSignalGroup;
        public byte m_CurrentSignalGroup;
        public byte m_NextSignalGroup;
        public byte m_Timer;
        public byte m_LowFlowTimer;
        public byte m_TargetDuration;
        public int4 m_PassedCarCount;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out byte options);
            m_Options = (Options)options;
            reader.Read(out byte state);
            m_State = (TrafficLightState)state;
            reader.Read(out m_ManualSignalGroup);
            reader.Read(out m_CurrentSignalGroup);
            reader.Read(out m_NextSignalGroup);
            reader.Read(out m_Timer);
            reader.Read(out m_LowFlowTimer);
            reader.Read(out m_TargetDuration);
            reader.Read(out m_PassedCarCount);
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write((byte)m_Options);
            writer.Write((byte)m_State);
            writer.Write(m_ManualSignalGroup);
            writer.Write(m_CurrentSignalGroup);
            writer.Write(m_NextSignalGroup);
            writer.Write(m_Timer);
            writer.Write(m_LowFlowTimer);
            writer.Write(m_TargetDuration);
            writer.Write(m_PassedCarCount);
        }
    }
}
