using System;
using System.Collections.Generic;
using Colossal.UI.Binding;
using Game;
using Game.Rendering;
using Game.UI;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem : UISystemBase
    {
        protected override void OnCreate()
        {
            base.OnCreate();

            AddCommonBindings();
            AddTrafficLightBindings();
        }

        protected override void OnUpdate()
        {
            base.OnUpdate();

            UpdateTrafficLightTool();
        }
    }
}
