using Unity.Collections;

namespace TrafficManager.Models
{
    public struct CustomPhaseTemplate
    {
        public ushort m_MinimumDuration;
        public ushort m_MaximumDuration;
        public float m_TargetDurationMultiplier;
        public float m_TurnsSinceLastRunExponent;
        public float m_CarLaneOccupiedMultiplier;
        public float m_TrackLaneOccupiedMultiplier;
        public float m_PedestrianLaneOccupiedMultiplier;
        public float m_WeightedWaitingMultiplier;
        public FixedString64Bytes m_Name;
        public static CustomPhaseTemplate Default = new CustomPhaseTemplate()
        {
            m_MinimumDuration = 3,
            m_MaximumDuration = 255,
            m_TargetDurationMultiplier = 1f,
            m_TurnsSinceLastRunExponent = 1f,
            m_CarLaneOccupiedMultiplier = 1f,
            m_TrackLaneOccupiedMultiplier = 1f,
            m_PedestrianLaneOccupiedMultiplier = 1f,
            m_WeightedWaitingMultiplier = 1f,
            m_Name = "Default",
        };
    }
}
