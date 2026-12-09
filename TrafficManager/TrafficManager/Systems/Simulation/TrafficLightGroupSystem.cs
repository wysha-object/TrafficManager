using Game;
using Game.Common;
using Game.Tools;
using TrafficManager.Components;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightGroupSystem : GameSystemBase
    {
        private EntityQuery m_TrafficLightGroupQuery;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 4 * 16;
        }

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            deps = ScheduleUpdateTrafficLightGroupJob(Dependency);
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_TrafficLightGroupQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadWrite<TrafficLightGroup>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );
            RequireForUpdate(m_TrafficLightGroupQuery);
            switch (Mod.s_Settings.TrafficLightGroupSystemSystemMode)
            {
                case TrafficManager.Settings.SystemMode.Disabled:
                    Enabled = false;
                    return;
                case TrafficManager.Settings.SystemMode.Normal:
                default:
                    break;
            }
        }
    }
}
