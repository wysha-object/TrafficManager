using Colossal.UI.Binding;
using TrafficManager.Components;
using Unity.Entities;

namespace TrafficManager.Models.UI
{
    public partial class UITypes
    {
        public struct Waypoint : IJsonReadable, IJsonWritable
        {
            private Entity customWaypointEntity;
            private bool isLinked;

            public Entity CustomWaypoint => customWaypointEntity;

            public void ReadFrom(Entity entity, CustomWaypoint customWaypoint)
            {
                this.customWaypointEntity = entity;
                isLinked = customWaypoint.m_Options.HasFlag(Components.CustomWaypoint.Options.Linked);
            }

            public void ApplyTo(ref CustomWaypoint customWaypoint)
            {
                customWaypoint.m_Options = isLinked
                    ? (customWaypoint.m_Options | Components.CustomWaypoint.Options.Linked)
                    : (customWaypoint.m_Options & ~Components.CustomWaypoint.Options.Linked);
            }

            public void Read(IJsonReader reader)
            {
                reader.ReadMapBegin();
                reader.ReadProperty(nameof(customWaypointEntity));
                reader.Read(out customWaypointEntity);
                reader.ReadProperty(nameof(isLinked));
                reader.Read(out isLinked);
                reader.ReadMapEnd();
            }

            public void Write(IJsonWriter writer)
            {
                writer.TypeBegin(typeof(Waypoint).FullName);
                writer.PropertyName(nameof(customWaypointEntity));
                writer.Write(customWaypointEntity);
                writer.PropertyName(nameof(isLinked));
                writer.Write(isLinked);
                writer.TypeEnd();
            }
        }
    }
}
