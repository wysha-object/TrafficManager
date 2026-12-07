using Game.UI;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem : UISystemBase
    {
        protected override void OnUpdate()
        {
            base.OnUpdate();

            UpdateTrafficLightTool();
            UpdateRoadRuleTool();
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            AddCommonBindings();
            AddTrafficLightBindings();
            AddRoadRuleBindings();
        }
    }
}
