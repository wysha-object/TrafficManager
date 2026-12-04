using Colossal.Serialization.Entities;

namespace TrafficManager.Models
{
    public struct GroupMasks : ISerializable
    {
        public struct TurnMasks : ISerializable
        {
            public ushort m_Straight;

            public ushort m_Left;

            public ushort m_Right;

            public ushort m_UTurnLeft;

            public ushort m_UTurnRight;

            public void Deserialize<TReader>(TReader reader)
                where TReader : IReader
            {
                reader.Read(out ushort schemaVersion);

                reader.Read(out m_Straight);
                reader.Read(out m_Left);
                reader.Read(out m_Right);
                reader.Read(out m_UTurnLeft);
                reader.Read(out m_UTurnRight);
            }

            public void Serialize<TWriter>(TWriter writer)
                where TWriter : IWriter
            {
                ushort schemaVersion = 1;
                writer.Write(schemaVersion);

                writer.Write(m_Straight);
                writer.Write(m_Left);
                writer.Write(m_Right);
                writer.Write(m_UTurnLeft);
                writer.Write(m_UTurnRight);
            }
        }

        public TurnMasks m_Car;

        public TurnMasks m_Track;

        public ushort m_Pedestrian;

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_Car);
            reader.Read(out m_Track);
            reader.Read(out m_Pedestrian);
        }

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_Car);
            writer.Write(m_Track);
            writer.Write(m_Pedestrian);
        }
    }
}
