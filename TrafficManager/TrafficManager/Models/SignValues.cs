using System;
using Colossal.Serialization.Entities;

namespace TrafficManager.Models
{
    public struct SignValues<T>
    {
        public struct TurnMasks
        {
            public T m_Straight;

            public T m_Left;

            public T m_Right;

            public T m_UTurnLeft;

            public T m_UTurnRight;
        }

        public TurnMasks m_Car;

        public TurnMasks m_Track;

        public T m_Pedestrian;

        public void ForEach(Func<T, T> action)
        {
            m_Car.m_Straight = action(m_Car.m_Straight);
            m_Car.m_Left = action(m_Car.m_Left);
            m_Car.m_Right = action(m_Car.m_Right);
            m_Car.m_UTurnLeft = action(m_Car.m_UTurnLeft);
            m_Car.m_UTurnRight = action(m_Car.m_UTurnRight);

            m_Track.m_Straight = action(m_Track.m_Straight);
            m_Track.m_Left = action(m_Track.m_Left);
            m_Track.m_Right = action(m_Track.m_Right);
            m_Track.m_UTurnLeft = action(m_Track.m_UTurnLeft);
            m_Track.m_UTurnRight = action(m_Track.m_UTurnRight);

            m_Pedestrian = action(m_Pedestrian);
        }
    }
}
