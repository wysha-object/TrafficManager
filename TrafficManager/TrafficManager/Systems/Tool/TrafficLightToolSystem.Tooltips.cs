using Game.UI.Localization;
using Game.UI.Tooltip;
using TrafficManager.Components;
using TrafficManager.Systems.Tooltip;
using Unity.Entities;

namespace TrafficManager.Systems.Tool
{
    public partial class TrafficLightToolSystem
    {
        private StringTooltip m_ConfigureTooltip;

        private StringTooltip m_CreateGroupTooltip;

        private StringTooltip m_AddMemberTooltip;

        private StringTooltip m_RemoveMemberTooltip;

        private TooltipSystem m_TooltipSystem;

        private void CreateTooltips()
        {
            m_TooltipSystem = World.GetOrCreateSystemManaged<TooltipSystem>();

            m_ConfigureTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(TrafficLightToolSystem)}.Configure",
                icon = "Media/Mouse/LMB.svg",
                value = LocalizedString.Id("Shared.TrafficLightTool.Tooltips.Configure"),
            };
            m_CreateGroupTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(TrafficLightToolSystem)}.CreateGroup",
                icon = "Media/Mouse/LMB.svg",
                value = LocalizedString.Id("Shared.TrafficLightTool.Tooltips.CreateGroup"),
            };
            m_AddMemberTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.{nameof(TrafficLightToolSystem)}.AddMember",
                icon = "Media/Mouse/LMB.svg",
                value = LocalizedString.Id("Shared.TrafficLightTool.Tooltips.AddMember"),
            };
            m_RemoveMemberTooltip = new StringTooltip
            {
                path = $"{nameof(TrafficManager)}.TrafficLight.RemoveMember",
                icon = "Media/Mouse/RMB.svg",
                value = LocalizedString.Id("Shared.TrafficLightTool.Tooltips.RemoveMember"),
            };
        }

        private void UpdateTooltips(Entity entity)
        {
            if (IsValidEntity(entity))
            {
                switch (State)
                {
                    case ToolState.ChooseGroup:
                        if (EntityManager.HasComponent<TrafficLightMember>(entity))
                        {
                            m_TooltipSystem.ShowTooltip(m_ConfigureTooltip);
                        }
                        else
                        {
                            m_TooltipSystem.ShowTooltip(m_CreateGroupTooltip);
                        }
                        break;
                    case ToolState.AddMember:
                        m_TooltipSystem.ShowTooltip(m_AddMemberTooltip);
                        break;
                    case ToolState.RemoveMember:
                        m_TooltipSystem.ShowTooltip(m_RemoveMemberTooltip);
                        break;
                }
            }
        }
    }
}
