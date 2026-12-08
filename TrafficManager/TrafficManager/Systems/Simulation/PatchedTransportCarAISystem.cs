using System;
using Colossal.IO.AssetDatabase;
using Colossal.Mathematics;
using Game;
using Game.Achievements;
using Game.Buildings;
using Game.Common;
using Game.Creatures;
using Game.Economy;
using Game.Net;
using Game.Objects;
using Game.Pathfind;
using Game.Prefabs;
using Game.Rendering;
using Game.Routes;
using Game.Simulation;
using Game.Tools;
using Game.Vehicles;
using TrafficManager.Components;
using TrafficManager.Helpers;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Simulation
{
    public partial class PatchedTransportCarAISystem : GameSystemBase
    {
        private EndFrameBarrier m_EndFrameBarrier;

        private SimulationSystem m_SimulationSystem;

        private PathfindSetupSystem m_PathfindSetupSystem;

        private CityStatisticsSystem m_CityStatisticsSystem;

        private TransportUsageTrackSystem m_TransportUsageTrackSystem;

        private AchievementTriggerSystem m_AchievementTriggerSystem;

        private EntityQuery m_VehicleQuery;

        private EntityQuery m_MissingExtraBoardingVehicleQuery;

        private EntityArchetype m_TransportVehicleRequestArchetype;

        private EntityArchetype m_EvacuationRequestArchetype;

        private EntityArchetype m_PrisonerTransportRequestArchetype;

        private EntityArchetype m_HandleRequestArchetype;

        private ComponentTypeSet m_MovingToParkedCarRemoveTypes;

        private ComponentTypeSet m_MovingToParkedAddTypes;

        private PatchedTransportBoardingHelpers.BoardingLookupData m_BoardingLookupData;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 16;
        }

        public override int GetUpdateOffset(SystemUpdatePhase phase)
        {
            return 1;
        }

        protected override void OnUpdate()
        {
            if (!m_MissingExtraBoardingVehicleQuery.IsEmptyIgnoreFilter)
            {
                EntityManager.AddComponent<ExtraBoardingVehicle>(m_MissingExtraBoardingVehicleQuery);
            }
            PatchedTransportBoardingHelpers.BoardingData boardingData = new PatchedTransportBoardingHelpers.BoardingData(Allocator.TempJob);
            m_BoardingLookupData.Update(this);
            JobHandle jobHandle = ScheduleTransportCarTickJob(new JobHandle(), boardingData);
            JobHandle jobHandle2 = boardingData.ScheduleBoarding(
                this,
                m_CityStatisticsSystem,
                m_TransportUsageTrackSystem,
                m_AchievementTriggerSystem,
                m_BoardingLookupData,
                m_SimulationSystem.frameIndex,
                jobHandle
            );
            boardingData.Dispose(jobHandle2);
            m_PathfindSetupSystem.AddQueueWriter(jobHandle);
            m_EndFrameBarrier.AddJobHandleForProducer(jobHandle2);
            base.Dependency = jobHandle2;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_EndFrameBarrier = base.World.GetOrCreateSystemManaged<EndFrameBarrier>();
            m_SimulationSystem = base.World.GetOrCreateSystemManaged<SimulationSystem>();
            m_PathfindSetupSystem = base.World.GetOrCreateSystemManaged<PathfindSetupSystem>();
            m_CityStatisticsSystem = base.World.GetOrCreateSystemManaged<CityStatisticsSystem>();
            m_TransportUsageTrackSystem = base.World.GetOrCreateSystemManaged<TransportUsageTrackSystem>();
            m_AchievementTriggerSystem = base.World.GetOrCreateSystemManaged<AchievementTriggerSystem>();
            m_BoardingLookupData = new PatchedTransportBoardingHelpers.BoardingLookupData(this);
            m_MissingExtraBoardingVehicleQuery = GetEntityQuery(ComponentType.ReadOnly<BoardingVehicle>(), ComponentType.Exclude<ExtraBoardingVehicle>());
            m_VehicleQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = new ComponentType[5]
                    {
                        ComponentType.ReadWrite<CarCurrentLane>(),
                        ComponentType.ReadOnly<Owner>(),
                        ComponentType.ReadOnly<PrefabRef>(),
                        ComponentType.ReadWrite<PathOwner>(),
                        ComponentType.ReadWrite<Target>(),
                    },
                    Any = new ComponentType[2] { ComponentType.ReadWrite<Game.Vehicles.CargoTransport>(), ComponentType.ReadWrite<Game.Vehicles.PublicTransport>() },
                    None = new ComponentType[4]
                    {
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<TripSource>(),
                        ComponentType.ReadOnly<OutOfControl>(),
                    },
                }
            );
            m_TransportVehicleRequestArchetype = base.EntityManager.CreateArchetype(
                ComponentType.ReadWrite<ServiceRequest>(),
                ComponentType.ReadWrite<TransportVehicleRequest>(),
                ComponentType.ReadWrite<RequestGroup>()
            );
            m_EvacuationRequestArchetype = base.EntityManager.CreateArchetype(
                ComponentType.ReadWrite<ServiceRequest>(),
                ComponentType.ReadWrite<EvacuationRequest>(),
                ComponentType.ReadWrite<RequestGroup>()
            );
            m_PrisonerTransportRequestArchetype = base.EntityManager.CreateArchetype(
                ComponentType.ReadWrite<ServiceRequest>(),
                ComponentType.ReadWrite<PrisonerTransportRequest>(),
                ComponentType.ReadWrite<RequestGroup>()
            );
            m_HandleRequestArchetype = base.EntityManager.CreateArchetype(ComponentType.ReadWrite<HandleRequest>(), ComponentType.ReadWrite<Event>());
            m_MovingToParkedCarRemoveTypes = new ComponentTypeSet(
                new ComponentType[13]
                {
                    ComponentType.ReadWrite<Moving>(),
                    ComponentType.ReadWrite<TransformFrame>(),
                    ComponentType.ReadWrite<InterpolatedTransform>(),
                    ComponentType.ReadWrite<Swaying>(),
                    ComponentType.ReadWrite<CarNavigation>(),
                    ComponentType.ReadWrite<CarNavigationLane>(),
                    ComponentType.ReadWrite<CarCurrentLane>(),
                    ComponentType.ReadWrite<PathOwner>(),
                    ComponentType.ReadWrite<Target>(),
                    ComponentType.ReadWrite<Blocker>(),
                    ComponentType.ReadWrite<PathElement>(),
                    ComponentType.ReadWrite<PathInformation>(),
                    ComponentType.ReadWrite<ServiceDispatch>(),
                }
            );
            m_MovingToParkedAddTypes = new ComponentTypeSet(ComponentType.ReadWrite<ParkedCar>(), ComponentType.ReadWrite<Stopped>(), ComponentType.ReadWrite<Updated>());
            RequireForUpdate(m_VehicleQuery);
            switch (Mod.s_Settings.PatchedTransportCarAISystemMode)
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
