using System.Collections.Generic;
using Game.Common;
using Game.Tools;
using Unity.Entities;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem
    {
        private readonly HashSet<Entity> m_HighlightedEdges = new HashSet<Entity>();

        private void DrawHighlightedEdges()
        {
            m_HighlightedEdges.RemoveWhere(edge =>
            {
                if (m_DragPath.Contains(edge))
                {
                    return false;
                }
                if (EntityManager.HasComponent<Highlighted>(edge))
                {
                    EntityManager.RemoveComponent<Highlighted>(edge);
                    EntityManager.AddComponent<BatchesUpdated>(edge);
                }
                return true;
            });
            foreach (var edge in m_DragPath)
            {
                if (!EntityManager.HasComponent<Highlighted>(edge))
                {
                    m_HighlightedEdges.Add(edge);
                    EntityManager.AddComponent<Highlighted>(edge);
                    EntityManager.AddComponent<BatchesUpdated>(edge);
                }
            }
        }
    }
}
