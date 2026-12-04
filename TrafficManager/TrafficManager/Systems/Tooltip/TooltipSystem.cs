using System.Collections.Generic;
using System.Linq;
using Game.Areas;
using Game.UI.Tooltip;

namespace TrafficManager.Systems.Tooltip
{
    public partial class TooltipSystem : TooltipSystemBase
    {
        private List<StringTooltip> m_TooltipList;

        public void ShowTooltip(StringTooltip tooltip)
        {
            if (m_TooltipList.Any(item => item.path == tooltip.path))
            {
                return;
            }
            m_TooltipList.Add(tooltip);
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_TooltipList = [];
        }

        protected override void OnUpdate()
        {
            foreach (var tooltip in m_TooltipList)
            {
                AddMouseTooltip(tooltip);
            }
            m_TooltipList.Clear();
        }
    }
}
