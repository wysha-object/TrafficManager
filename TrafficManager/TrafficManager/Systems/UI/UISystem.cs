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
            UpdateBoardingTool();
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_ReprocessMarkSystem = World.GetOrCreateSystemManaged<ReprocessMarkSystem>();

            AddCommonBindings();
            AddTrafficLightToolBindings();
            AddRoadRuleToolBindings();
            AddBoardingToolBindings();
        }
    }
}
