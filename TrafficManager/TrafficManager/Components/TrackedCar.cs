using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Colossal.Serialization.Entities;
using Unity.Entities;

namespace TrafficManager.Components
{
    public struct TrackedCar : IComponentData, ISerializable
    {
        public Entity m_TrafficLightMember;
        public Entity m_SubLane;

        public void Serialize<TWriter>(TWriter writer)
            where TWriter : IWriter
        {
            ushort schemaVersion = 1;
            writer.Write(schemaVersion);

            writer.Write(m_TrafficLightMember);
            writer.Write(m_SubLane);
        }

        public void Deserialize<TReader>(TReader reader)
            where TReader : IReader
        {
            reader.Read(out ushort schemaVersion);

            reader.Read(out m_TrafficLightMember);
            reader.Read(out m_SubLane);
        }
    }
}
