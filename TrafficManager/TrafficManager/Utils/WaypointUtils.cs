using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game.Routes;
using TrafficManager.Components;
using Unity.Entities;

namespace TrafficManager.Utils
{
    public static class WaypointUtils
    {
        public static int SelectNextWaypoint(
            Unity.Mathematics.Random random,
            DynamicBuffer<RouteWaypoint> routeWaypointBuffer,
            int currentIndex,
            ComponentLookup<CustomWaypoint> customWaypointLookup
        )
        {
            int leaderIndex = GetLeaderIndex(routeWaypointBuffer, currentIndex, out int linkedCount, customWaypointLookup);
            if (linkedCount == routeWaypointBuffer.Length)
            {
                return (currentIndex + 1) % routeWaypointBuffer.Length;
            }

            int nextLeaderIndex = GetLeaderIndex(routeWaypointBuffer, (leaderIndex + linkedCount) % routeWaypointBuffer.Length, out int nextLinkedCount, customWaypointLookup);
            Entity nextLeaderWaypointEntity = routeWaypointBuffer[nextLeaderIndex].m_Waypoint;
            int nextIndex = (nextLeaderIndex + random.NextInt(nextLinkedCount)) % routeWaypointBuffer.Length;
            return nextIndex;
        }

        public static int GetLeaderIndex(DynamicBuffer<RouteWaypoint> routeWaypointBuffer, int index, out int linkedCount, ComponentLookup<CustomWaypoint> customWaypointLookup)
        {
            var leaderIndex = index;
            linkedCount = 1;

            int i = index;
            while (true)
            {
                i = (routeWaypointBuffer.Length + i - 1) % routeWaypointBuffer.Length;
                if (i == index)
                {
                    break;
                }
                var routeWaypoint = routeWaypointBuffer[i].m_Waypoint;
                if (customWaypointLookup.TryGetComponent(routeWaypoint, out var customWaypoint) && (customWaypoint.m_Options & CustomWaypoint.Options.Linked) != 0)
                {
                    leaderIndex = i;
                    linkedCount++;
                }
                else
                {
                    break;
                }
            }

            int j = index;
            while (true)
            {
                var routeWaypoint = routeWaypointBuffer[j].m_Waypoint;
                if (customWaypointLookup.TryGetComponent(routeWaypoint, out var customWaypoint) && (customWaypoint.m_Options & CustomWaypoint.Options.Linked) != 0)
                {
                    linkedCount++;
                }
                else
                {
                    break;
                }
                j = (j + 1) % routeWaypointBuffer.Length;
                if (j == (routeWaypointBuffer.Length + index - 1) % routeWaypointBuffer.Length)
                {
                    break;
                }
            }

            if (linkedCount >= routeWaypointBuffer.Length)
            {
                linkedCount = routeWaypointBuffer.Length;
                return 0;
            }

            return leaderIndex;
        }
    }
}
