using Game;
using Game.Achievements;
using Game.Buildings;
using Game.City;
using Game.Common;
using Game.Companies;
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
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Simulation
{
    public partial class PatchedTransportTrainAISystem : GameSystemBase
    {
        private EndFrameBarrier m_EndFrameBarrier;

        private SimulationSystem m_SimulationSystem;

        private PathfindSetupSystem m_PathfindSetupSystem;

        private CityStatisticsSystem m_CityStatisticsSystem;

        private TransportUsageTrackSystem m_TransportUsageTrackSystem;

        private AchievementTriggerSystem m_AchievementTriggerSystem;

        private CityConfigurationSystem m_CityConfigurationSystem;

        private EntityQuery m_VehicleQuery;

        private EntityQuery m_CarriagePrefabQuery;

        private EntityArchetype m_TransportVehicleRequestArchetype;

        private EntityArchetype m_HandleRequestArchetype;

        private ComponentTypeSet m_MovingToParkedTrainRemoveTypes;

        private ComponentTypeSet m_MovingToParkedTrainAddTypes;

        private TransportTrainCarriageSelectData m_TransportTrainCarriageSelectData;

        private TransportBoardingHelpers.BoardingLookupData m_BoardingLookupData;

        public override int GetUpdateInterval(SystemUpdatePhase phase)
        {
            return 16;
        }

        public override int GetUpdateOffset(SystemUpdatePhase phase)
        {
            return 3;
        }

        protected override void OnUpdate()
        {
            TransportBoardingHelpers.BoardingData boardingData = new TransportBoardingHelpers.BoardingData(Allocator.TempJob);
            m_TransportTrainCarriageSelectData.PreUpdate(this, m_CityConfigurationSystem, m_CarriagePrefabQuery, Allocator.TempJob, out var jobHandle);
            m_BoardingLookupData.Update(this);
            JobHandle jobHandle2 = ScheduleTransportTrainTickJob(jobHandle, boardingData);
            JobHandle jobHandle3 = boardingData.ScheduleBoarding(
                this,
                m_CityStatisticsSystem,
                m_TransportUsageTrackSystem,
                m_AchievementTriggerSystem,
                m_BoardingLookupData,
                m_SimulationSystem.frameIndex,
                jobHandle2
            );
            m_TransportTrainCarriageSelectData.PostUpdate(jobHandle2);
            boardingData.Dispose(jobHandle3);
            m_PathfindSetupSystem.AddQueueWriter(jobHandle2);
            m_EndFrameBarrier.AddJobHandleForProducer(jobHandle2);
            Dependency = jobHandle3;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_EndFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
            m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
            m_PathfindSetupSystem = World.GetOrCreateSystemManaged<PathfindSetupSystem>();
            m_CityStatisticsSystem = World.GetOrCreateSystemManaged<CityStatisticsSystem>();
            m_TransportUsageTrackSystem = World.GetOrCreateSystemManaged<TransportUsageTrackSystem>();
            m_AchievementTriggerSystem = World.GetOrCreateSystemManaged<AchievementTriggerSystem>();
            m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
            m_TransportTrainCarriageSelectData = new TransportTrainCarriageSelectData(this);
            m_BoardingLookupData = new TransportBoardingHelpers.BoardingLookupData(this);
            m_VehicleQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = new ComponentType[5]
                    {
                        ComponentType.ReadWrite<TrainCurrentLane>(),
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
            m_TransportVehicleRequestArchetype = EntityManager.CreateArchetype(
                ComponentType.ReadWrite<ServiceRequest>(),
                ComponentType.ReadWrite<TransportVehicleRequest>(),
                ComponentType.ReadWrite<RequestGroup>()
            );
            m_HandleRequestArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<HandleRequest>(), ComponentType.ReadWrite<Event>());
            m_MovingToParkedTrainRemoveTypes = new ComponentTypeSet(
                new ComponentType[13]
                {
                    ComponentType.ReadWrite<Moving>(),
                    ComponentType.ReadWrite<TransformFrame>(),
                    ComponentType.ReadWrite<InterpolatedTransform>(),
                    ComponentType.ReadWrite<TrainNavigation>(),
                    ComponentType.ReadWrite<TrainNavigationLane>(),
                    ComponentType.ReadWrite<TrainCurrentLane>(),
                    ComponentType.ReadWrite<TrainBogieFrame>(),
                    ComponentType.ReadWrite<PathOwner>(),
                    ComponentType.ReadWrite<Target>(),
                    ComponentType.ReadWrite<Blocker>(),
                    ComponentType.ReadWrite<PathElement>(),
                    ComponentType.ReadWrite<PathInformation>(),
                    ComponentType.ReadWrite<ServiceDispatch>(),
                }
            );
            m_MovingToParkedTrainAddTypes = new ComponentTypeSet(ComponentType.ReadWrite<ParkedTrain>(), ComponentType.ReadWrite<Stopped>(), ComponentType.ReadWrite<Updated>());
            m_CarriagePrefabQuery = GetEntityQuery(TransportTrainCarriageSelectData.GetEntityQueryDesc());
            RequireForUpdate(m_VehicleQuery);
            switch (Mod.s_Settings.PatchedTransportTrainAISystemMode)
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
