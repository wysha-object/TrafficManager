using System.Linq;
using Game.UI.Localization;
using Game.UI.Tooltip;
using TrafficManager.Systems.Tooltip;
using Unity.Entities;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem
    {
        private TooltipSystem m_TooltipSystem;

        private StringTooltip m_ChooseEdgeTooltip;

        private StringTooltip m_AddEdgeTooltip;

        private StringTooltip m_RemoveEdgeTooltip;

        private void CreateTooltips()
        {
            m_TooltipSystem = World.GetOrCreateSystemManaged<TooltipSystem>();

            m_ChooseEdgeTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(RoadRuleToolSystem)}.ChooseEdge",
                icon = "Media/Mouse/LMB.svg",
                value = LocalizedString.Id("Shared.RoadRuleTool.Tooltips.ChooseEdge"),
            };
            m_AddEdgeTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(RoadRuleToolSystem)}.AddEdge",
                icon = "Media/Mouse/LMB.svg",
                value = LocalizedString.Id("Shared.RoadRuleTool.Tooltips.AddEdge"),
            };
            m_RemoveEdgeTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(RoadRuleToolSystem)}.RemoveEdge",
                icon = "Media/Mouse/RMB.svg",
                value = LocalizedString.Id("Shared.RoadRuleTool.Tooltips.RemoveEdge"),
            };
        }

        private void UpdateTooltips(Entity entity)
        {
            if (IsValidEntity(entity))
            {
                if (m_ChoosedEdgeList.Count == 0)
                {
                    m_TooltipSystem.ShowTooltip(m_ChooseEdgeTooltip);
                }
                else if (m_Draging)
                {
                    if (m_RemoveDrag)
                    {
                        m_TooltipSystem.ShowTooltip(m_RemoveEdgeTooltip);
                    }
                    else
                    {
                        m_TooltipSystem.ShowTooltip(m_AddEdgeTooltip);
                    }
                }
                else
                {
                    m_TooltipSystem.ShowTooltip(m_AddEdgeTooltip);
                    if (m_ChoosedEdgeList.Contains(entity))
                    {
                        m_TooltipSystem.ShowTooltip(m_RemoveEdgeTooltip);
                    }
                }
            }
        }
    }
}
