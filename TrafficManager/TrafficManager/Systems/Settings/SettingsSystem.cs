using Game;
using Game.Common;
using Unity.Entities;

namespace TrafficManager.Systems.Settings
{
    public partial class SettingsSystem : GameSystemBase
    {
        protected override void OnUpdate()
        {
            var settings = Mod.s_Settings;
            bool modified = false;
            if (settings.ForceNodeUpdate)
            {
                EntityQuery entityQuery = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Game.Net.TrafficLights>());
                EntityManager.AddComponent<Updated>(entityQuery);
                settings.ForceNodeUpdate = false;
                modified = true;
            }
            if (modified)
            {
                settings.Apply();
            }
        }
    }
}
