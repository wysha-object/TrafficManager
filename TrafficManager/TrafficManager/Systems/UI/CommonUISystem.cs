using Colossal.UI.Binding;
using Game.Common;
using Game.Rendering;
using Game.UI;
using Game.Vehicles;
using TrafficManager.Models.UI;
using TrafficManager.Systems.Pathfind;
using Unity.Entities;
using Unity.Mathematics;

namespace TrafficManager.Systems.UI
{
    public partial class CommonUISystem : BaseModUISystem
    {
        private CameraUpdateSystem m_CameraUpdateSystem;
        private ReprocessMarkSystem m_ReprocessMarkSystem;

        private UITypes.Camera? GetCamera()
        {
            var output = new UITypes.Camera();
            output.ReadFrom(m_CameraUpdateSystem.activeCamera);
            return output;
        }

        private void LookAt(float3 pivot, float distance)
        {
            var controller = m_CameraUpdateSystem.activeCameraController;
            if (controller == null)
                return;

            controller.pivot = pivot;
            controller.zoom = distance;
        }

        private void ForceUpdateTrafficLights()
        {
            EntityQuery entityQuery = EntityManager.CreateEntityQuery(ComponentType.ReadOnly<Game.Net.TrafficLights>());
            EntityManager.AddComponent<Updated>(entityQuery);
        }

        private void RerunPathfinding()
        {
            m_ReprocessMarkSystem.Reprocess = true;
        }

        private void RemoveResidentsAndVehicles()
        {
            EntityQuery entityQuery = SystemAPI.QueryBuilder().WithAll<Game.Creatures.Resident>().Build();
            EntityManager.AddComponent<Deleted>(entityQuery);
            EntityQuery entityQuery2 = SystemAPI.QueryBuilder().WithAll<Vehicle>().Build();
            EntityManager.AddComponent<Deleted>(entityQuery2);
        }

        private void SetStorage(string key, string value)
        {
            Mod.s_Settings.SetStorage(key, value);
        }

        private string GetStorage(string inputValue)
        {
            return Mod.s_Settings.GetStorage(inputValue);
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_CameraUpdateSystem = World.GetOrCreateSystemManaged<CameraUpdateSystem>();
            m_ReprocessMarkSystem = World.GetOrCreateSystemManaged<ReprocessMarkSystem>();

            AddConditionalUpdateGetterValueBinding("GetCamera", GetCamera, () => true, new NullableStructWriter<UITypes.Camera>(new ValueWriter<UITypes.Camera>()), interval: 1);

            AddTriggerBinding<float3, float>("LookAt", LookAt);
            AddTriggerBinding("ForceUpdateTrafficLights", ForceUpdateTrafficLights);
            AddTriggerBinding("RerunPathfinding", RerunPathfinding);
            AddTriggerBinding("RemoveResidentsAndVehicles", RemoveResidentsAndVehicles);
            AddTriggerBinding<string, string>("SetStorage", SetStorage);

            AddCallBinding<string, string>("GetStorage", GetStorage);
        }
    }
}
