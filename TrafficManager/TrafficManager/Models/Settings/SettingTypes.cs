using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TrafficManager.Models.Settings
{
    public static class SettingTypes
    {
        public struct CustomPhaseTemplate
        {
            public ushort minimumDuration;
            public ushort maximumDuration;
            public float targetDurationMultiplier;
            public float turnsSinceLastRunExponent;
            public float carLaneOccupiedMultiplier;
            public float trackLaneOccupiedMultiplier;
            public float pedestrianLaneOccupiedMultiplier;
            public float weightedWaitingMultiplier;
            public string name;

            public static implicit operator Models.CustomPhaseTemplate(CustomPhaseTemplate template)
            {
                return new Models.CustomPhaseTemplate
                {
                    m_MinimumDuration = template.minimumDuration,
                    m_MaximumDuration = template.maximumDuration,
                    m_TargetDurationMultiplier = template.targetDurationMultiplier,
                    m_TurnsSinceLastRunExponent = template.turnsSinceLastRunExponent,
                    m_CarLaneOccupiedMultiplier = template.carLaneOccupiedMultiplier,
                    m_TrackLaneOccupiedMultiplier = template.trackLaneOccupiedMultiplier,
                    m_PedestrianLaneOccupiedMultiplier = template.pedestrianLaneOccupiedMultiplier,
                    m_WeightedWaitingMultiplier = template.weightedWaitingMultiplier,
                    m_Name = template.name,
                };
            }

            public static implicit operator CustomPhaseTemplate(Models.CustomPhaseTemplate template)
            {
                return new CustomPhaseTemplate
                {
                    minimumDuration = template.m_MinimumDuration,
                    maximumDuration = template.m_MaximumDuration,
                    targetDurationMultiplier = template.m_TargetDurationMultiplier,
                    turnsSinceLastRunExponent = template.m_TurnsSinceLastRunExponent,
                    carLaneOccupiedMultiplier = template.m_CarLaneOccupiedMultiplier,
                    trackLaneOccupiedMultiplier = template.m_TrackLaneOccupiedMultiplier,
                    pedestrianLaneOccupiedMultiplier = template.m_PedestrianLaneOccupiedMultiplier,
                    weightedWaitingMultiplier = template.m_WeightedWaitingMultiplier,
                    name = template.m_Name.ToString(),
                };
            }
        }
    }
}
