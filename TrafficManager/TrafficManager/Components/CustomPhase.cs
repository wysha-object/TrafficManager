using System;
using Colossal.Serialization.Entities;
using Unity.Collections;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct CustomPhase : IBufferElementData, ISerializable
    {
        [Flags]
        public enum Options : uint
        {
            LinkedWithNextPhase = 1 << 0,

            BindWithTemplate = 1 << 1,
        }

        // 模拟数据
        public ushort m_TurnsSinceLastRun;
        public ushort m_CarLaneOccupied;
        public ushort m_TrackLaneOccupied;
        public ushort m_PedestrianLaneOccupied;
        public float m_WeightedWaiting;
        public int m_Priority;

        // 配置
        public Options m_Options;
        public ushort m_MinimumDuration;
        public ushort m_MaximumDuration;
        public float m_TargetDurationMultiplier;
        public float m_TurnsSinceLastRunExponent;
        public float m_CarLaneOccupiedMultiplier;
        public float m_TrackLaneOccupiedMultiplier;
        public float m_PedestrianLaneOccupiedMultiplier;
        public float m_WeightedWaitingMultiplier;
        public FixedString64Bytes m_Name;
        public FixedString64Bytes m_BindTemplate;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_TurnsSinceLastRun);
            reader.Read(out m_CarLaneOccupied);
            reader.Read(out m_TrackLaneOccupied);
            reader.Read(out m_PedestrianLaneOccupied);
            reader.Read(out m_WeightedWaiting);
            reader.Read(out m_Priority);
            reader.Read(out uint options);
            m_Options = (Options)options;
            reader.Read(out m_MinimumDuration);
            reader.Read(out m_MaximumDuration);
            reader.Read(out m_TargetDurationMultiplier);
            reader.Read(out m_TurnsSinceLastRunExponent);
            reader.Read(out m_CarLaneOccupiedMultiplier);
            reader.Read(out m_TrackLaneOccupiedMultiplier);
            reader.Read(out m_PedestrianLaneOccupiedMultiplier);
            reader.Read(out m_WeightedWaitingMultiplier);
            reader.Read(out string name);
            m_Name = name;
            reader.Read(out string bindTemplate);
            m_BindTemplate = bindTemplate;
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_TurnsSinceLastRun);
            writer.Write(m_CarLaneOccupied);
            writer.Write(m_TrackLaneOccupied);
            writer.Write(m_PedestrianLaneOccupied);
            writer.Write(m_WeightedWaiting);
            writer.Write(m_Priority);
            writer.Write((uint)m_Options);
            writer.Write(m_MinimumDuration);
            writer.Write(m_MaximumDuration);
            writer.Write(m_TargetDurationMultiplier);
            writer.Write(m_TurnsSinceLastRunExponent);
            writer.Write(m_CarLaneOccupiedMultiplier);
            writer.Write(m_TrackLaneOccupiedMultiplier);
            writer.Write(m_PedestrianLaneOccupiedMultiplier);
            writer.Write(m_WeightedWaitingMultiplier);
            writer.Write(m_Name.ToString());
            writer.Write(m_BindTemplate.ToString());
        }
    }
}
