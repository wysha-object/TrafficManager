using Game.UI;
using TrafficManager.Systems.Pathfind;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem : UISystemBase
    {
        private ReprocessMarkSystem m_ReprocessMarkSystem;

        protected override void OnUpdate()
        {
            base.OnUpdate();

            UpdateTrafficLightTool();
            UpdateRoadRuleTool();
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ReprocessMarkSystem = World.GetOrCreateSystemManaged<ReprocessMarkSystem>();

            AddCommonBindings();
            AddTrafficLightBindings();
            AddRoadRuleBindings();
        }
    }
}
