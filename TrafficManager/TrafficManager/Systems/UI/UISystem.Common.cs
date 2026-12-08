using Colossal.UI.Binding;
using Game.Rendering;
using TrafficManager.Models.UI;
using Unity.Mathematics;

namespace TrafficManager.Systems.UI
{
    public partial class UISystem
    {
        private CameraUpdateSystem m_CameraUpdateSystem;

        private void AddCommonBindings()
        {
            m_CameraUpdateSystem = World.GetOrCreateSystemManaged<CameraUpdateSystem>();

            AddUpdateBinding(
                new GetterValueBinding<UITypes.Camera?>(nameof(TrafficManager), "GetCamera", GetCamera, new NullableStructWriter<UITypes.Camera>(new ValueWriter<UITypes.Camera>()))
            );

            AddBinding(new TriggerBinding<float3, float>(nameof(TrafficManager), "LookAt", LookAt));
            AddBinding(new TriggerBinding(nameof(TrafficManager), "RerunPathfinding", RerunPathfinding));
            AddBinding(new TriggerBinding<string, string>(nameof(TrafficManager), "SetStorage", SetStorage));

            AddBinding(new CallBinding<string, string>(nameof(TrafficManager), "GetStorage", GetStorage));
        }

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

        private void RerunPathfinding()
        {
            m_ReprocessMarkSystem.Reprocess = true;
        }

        private void SetStorage(string key, string value)
        {
            Mod.s_Settings.SetStorage(key, value);
        }

        private string GetStorage(string inputValue)
        {
            return Mod.s_Settings.GetStorage(inputValue);
        }
    }
}
