using System;
using Colossal.Serialization.Entities;

namespace TrafficManager.Models
{
    public struct SignValues<T>
    {
        public delegate void Action(ref T value);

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

        public void ForEach(Action action)
        {
            action(ref m_Car.m_Straight);
            action(ref m_Car.m_Left);
            action(ref m_Car.m_Right);
            action(ref m_Car.m_UTurnLeft);
            action(ref m_Car.m_UTurnRight);

            action(ref m_Track.m_Straight);
            action(ref m_Track.m_Left);
            action(ref m_Track.m_Right);
            action(ref m_Track.m_UTurnLeft);
            action(ref m_Track.m_UTurnRight);

            action(ref m_Pedestrian);
        }
    }
}
