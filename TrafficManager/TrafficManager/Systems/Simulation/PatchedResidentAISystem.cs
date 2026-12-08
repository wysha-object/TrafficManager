using System.Threading;
using Colossal.Collections;
using Colossal.Entities;
using Colossal.Mathematics;
using Game;
using Game.Agents;
using Game.Areas;
using Game.Buildings;
using Game.Citizens;
using Game.City;
using Game.Common;
using Game.Companies;
using Game.Creatures;
using Game.Debug;
using Game.Economy;
using Game.Events;
using Game.Net;
using Game.Objects;
using Game.Pathfind;
using Game.Prefabs;
using Game.Reflection;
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
using Unity.Entities.Internal;
using Unity.Jobs;
using Unity.Mathematics;
using UnityEngine;
using UnityEngine.Scripting;

namespace TrafficManager.Systems.Simulation;

public partial class PatchedResidentAISystem : GameSystemBase
{
    private enum DeletedResidentType
    {
        StuckLoop,
        NoPathToHome,
        NoPathToHome_AlreadyOutside,
        WaitingHome_AlreadyOutside,
        NoPath_AlreadyMovingAway,
        InvalidVehicleTarget,
        Dead,
        Count,
    }

    public enum DivertDebugCounter
    {
        ActivityStarted,
        ActivitySucceeded,
        ActivityFull,
        ActivityPathFailed,
        Count,
    }

    private struct DivertNeeds
    {
        public ActivityMask m_ActionMask;
        public HouseholdNeed m_HouseholdNeed;
        public ActivityMask m_LeisureMask;

        public bool HasAny => m_ActionMask.m_Mask != 0 || m_HouseholdNeed.m_Resource != Resource.NoResource || m_LeisureMask.m_Mask != 0;
    }

    public const uint kActivityDivertStartedFlag = 1073741824u;
    public const uint kActivityDivertStartFrameMask = 1048575u;
    public const uint kActivityDivertDataMask = 1072693248u;

    private EndFrameBarrier m_EndFrameBarrier;

    private SimulationSystem m_SimulationSystem;

    private PathfindSetupSystem m_PathfindSetupSystem;

    private TimeSystem m_TimeSystem;

    private CityConfigurationSystem m_CityConfigurationSystem;

    private ResidentAISystem.Actions m_Actions;

    private LocationVisitorSystem m_LocationVisitorSystem;

    private PersonalCarSelectData m_PersonalCarSelectData;

    private EntityQuery m_CreatureQuery;

    private EntityQuery m_GroupCreatureQuery;

    private EntityQuery m_CarPrefabQuery;

    private EntityArchetype m_ResetTripArchetype;

    private ComponentTypeSet m_ParkedToMovingCarRemoveTypes;

    private ComponentTypeSet m_ParkedToMovingCarAddTypes;

    private ComponentTypeSet m_ParkedToMovingTrailerAddTypes;

    [EnumArray(typeof(DeletedResidentType))]
    [DebugWatchValue]
    private NativeArray<int> m_DeletedResidents;

    [EnumArray(typeof(DivertDebugCounter))]
    [DebugWatchValue]
    private NativeArray<int> m_DivertDebugCounters;

    [DebugWatchValue]
    public float ActivityDivertSuccessPercentage => m_DivertDebugCounters[0] != 0 ? 100f * m_DivertDebugCounters[1] / m_DivertDebugCounters[0] : 0f;

    public void ResetDivertDebugCounters()
    {
        CompleteDependency();
        for (int i = 0; i < m_DivertDebugCounters.Length; i++)
        {
            m_DivertDebugCounters[i] = 0;
        }
    }

    protected override void OnUpdate()
    {
        uint index = m_SimulationSystem.frameIndex % 16;
        m_CreatureQuery.SetSharedComponentFilter(new UpdateFrame(index));
        m_GroupCreatureQuery.SetSharedComponentFilter(new UpdateFrame(index));
        m_Actions.m_BoardingQueue = new NativeQueue<ResidentAISystem.Boarding>(Allocator.TempJob);
        m_Actions.m_ActionQueue = new NativeQueue<ResidentAISystem.ResidentAction>(Allocator.TempJob);
        m_PersonalCarSelectData.PreUpdate(this, m_CityConfigurationSystem, m_CarPrefabQuery, Allocator.TempJob, out var jobHandle);
        JobHandle jobHandle2 = ScheduleResidentTickJob(jobHandle);

        m_PersonalCarSelectData.PostUpdate(jobHandle2);
        m_PathfindSetupSystem.AddQueueWriter(jobHandle2);
        m_EndFrameBarrier.AddJobHandleForProducer(jobHandle2);
        m_LocationVisitorSystem.AddJobHandleForProducer(jobHandle2);
        m_Actions.m_Dependency = jobHandle2;
        Dependency = jobHandle2;
    }

    protected override void OnCreate()
    {
        base.OnCreate();
        m_EndFrameBarrier = World.GetOrCreateSystemManaged<EndFrameBarrier>();
        m_SimulationSystem = World.GetOrCreateSystemManaged<SimulationSystem>();
        m_PathfindSetupSystem = World.GetOrCreateSystemManaged<PathfindSetupSystem>();
        m_TimeSystem = World.GetOrCreateSystemManaged<TimeSystem>();
        m_CityConfigurationSystem = World.GetOrCreateSystemManaged<CityConfigurationSystem>();
        m_Actions = World.GetOrCreateSystemManaged<ResidentAISystem.Actions>();
        m_LocationVisitorSystem = World.GetOrCreateSystemManaged<LocationVisitorSystem>();
        m_PersonalCarSelectData = new PersonalCarSelectData(this);
        m_CreatureQuery = GetEntityQuery(
            ComponentType.ReadWrite<Game.Creatures.Resident>(),
            ComponentType.ReadOnly<UpdateFrame>(),
            ComponentType.Exclude<GroupMember>(),
            ComponentType.Exclude<Deleted>(),
            ComponentType.Exclude<Temp>(),
            ComponentType.Exclude<Stumbling>()
        );
        m_GroupCreatureQuery = GetEntityQuery(
            ComponentType.ReadWrite<Game.Creatures.Resident>(),
            ComponentType.ReadOnly<GroupMember>(),
            ComponentType.ReadOnly<UpdateFrame>(),
            ComponentType.Exclude<Deleted>(),
            ComponentType.Exclude<Temp>(),
            ComponentType.Exclude<Stumbling>()
        );
        m_CarPrefabQuery = GetEntityQuery(PersonalCarSelectData.GetEntityQueryDesc());
        m_ResetTripArchetype = EntityManager.CreateArchetype(ComponentType.ReadWrite<Game.Common.Event>(), ComponentType.ReadWrite<ResetTrip>());
        m_ParkedToMovingCarRemoveTypes = new ComponentTypeSet(ComponentType.ReadWrite<ParkedCar>(), ComponentType.ReadWrite<Stopped>());
        m_ParkedToMovingCarAddTypes = new ComponentTypeSet(
            new ComponentType[12]
            {
                ComponentType.ReadWrite<Moving>(),
                ComponentType.ReadWrite<TransformFrame>(),
                ComponentType.ReadWrite<InterpolatedTransform>(),
                ComponentType.ReadWrite<CarNavigation>(),
                ComponentType.ReadWrite<CarNavigationLane>(),
                ComponentType.ReadWrite<CarCurrentLane>(),
                ComponentType.ReadWrite<PathOwner>(),
                ComponentType.ReadWrite<Target>(),
                ComponentType.ReadWrite<Blocker>(),
                ComponentType.ReadWrite<PathElement>(),
                ComponentType.ReadWrite<Swaying>(),
                ComponentType.ReadWrite<Updated>(),
            }
        );
        m_ParkedToMovingTrailerAddTypes = new ComponentTypeSet(
            new ComponentType[6]
            {
                ComponentType.ReadWrite<Moving>(),
                ComponentType.ReadWrite<TransformFrame>(),
                ComponentType.ReadWrite<InterpolatedTransform>(),
                ComponentType.ReadWrite<CarTrailerLane>(),
                ComponentType.ReadWrite<Swaying>(),
                ComponentType.ReadWrite<Updated>(),
            }
        );
        m_DeletedResidents = new NativeArray<int>(7, Allocator.Persistent);
        m_DivertDebugCounters = new NativeArray<int>(4, Allocator.Persistent);
        switch (Mod.s_Settings.PatchedResidentAISystemMode)
        {
            case TrafficManager.Settings.SystemMode.Disabled:
                Enabled = false;
                return;
            case TrafficManager.Settings.SystemMode.Normal:
            default:
                break;
        }
    }

    protected override void OnDestroy()
    {
        m_DeletedResidents.Dispose();
        m_DivertDebugCounters.Dispose();
        base.OnDestroy();
    }
}
