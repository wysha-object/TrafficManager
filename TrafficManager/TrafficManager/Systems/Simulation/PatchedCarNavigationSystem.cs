// Game, Version=0.0.0.0, Culture=neutral, PublicKeyToken=null
// Game.Simulation.CarNavigationSystem
using Colossal.Entities;
using Game;
using Game.City;
using Game.Common;
using Game.Objects;
using Game.Prefabs;
using Game.Settings;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using TrafficManager.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Simulation
{
    public partial class PatchedCarNavigationSystem : GameSystemBase
    {
        private SimulationSystem m_SimulationSystem;

        private TerrainSystem m_TerrainSystem;

        private Game.Net.SearchSystem m_NetSearchSystem;

        private Game.Areas.SearchSystem m_AreaSearchSystem;

        private Game.Objects.SearchSystem m_ObjectSearchSystem;

        private CityConfigurationSystem m_CityConfigurationSystem;

        private CarNavigationSystem.Actions m_Actions;

        private EntityQuery m_VehicleQuery;

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            uint index = m_SimulationSystem.frameIndex % 16;
            m_VehicleQuery.ResetFilter();
            m_VehicleQuery.SetSharedComponentFilter(new UpdateFrame(index));
            m_Actions.m_LaneReservationQueue = new NativeQueue<CarNavigationHelpers.LaneReservation>(Allocator.TempJob);
            m_Actions.m_LaneEffectsQueue = new NativeQueue<CarNavigationHelpers.LaneEffects>(Allocator.TempJob);
            m_Actions.m_LaneSignalQueue = new NativeQueue<CarNavigationHelpers.LaneSignal>(Allocator.TempJob);
            m_Actions.m_TrafficAmbienceQueue = new NativeQueue<CarNavigationSystem.TrafficAmbienceEffect>(Allocator.TempJob);
            deps = ScheduleUpdateNavigationJob(new JobHandle());
            m_NetSearchSystem.AddNetSearchTreeReader(deps);
            m_AreaSearchSystem.AddSearchTreeReader(deps);
            m_ObjectSearchSystem.AddStaticSearchTreeReader(deps);
            m_ObjectSearchSystem.AddMovingSearchTreeReader(deps);
            m_TerrainSystem.AddCPUHeightReader(deps);
            m_Actions.m_Dependency = deps;
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_SimulationSystem = base.World.GetOrCreateSystemManaged<SimulationSystem>();
            m_TerrainSystem = base.World.GetOrCreateSystemManaged<TerrainSystem>();
            m_NetSearchSystem = base.World.GetOrCreateSystemManaged<Game.Net.SearchSystem>();
            m_AreaSearchSystem = base.World.GetOrCreateSystemManaged<Game.Areas.SearchSystem>();
            m_ObjectSearchSystem = base.World.GetOrCreateSystemManaged<Game.Objects.SearchSystem>();
            m_CityConfigurationSystem = base.World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            m_Actions = base.World.GetOrCreateSystemManaged<CarNavigationSystem.Actions>();
            m_VehicleQuery = GetEntityQuery(
                ComponentType.ReadOnly<Car>(),
                ComponentType.ReadOnly<UpdateFrame>(),
                ComponentType.ReadWrite<CarCurrentLane>(),
                ComponentType.Exclude<Deleted>(),
                ComponentType.Exclude<Temp>(),
                ComponentType.Exclude<TripSource>(),
                ComponentType.Exclude<ParkedCar>()
            );
            switch (Mod.s_Settings.PatchedCarNavigationSystemMode)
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
