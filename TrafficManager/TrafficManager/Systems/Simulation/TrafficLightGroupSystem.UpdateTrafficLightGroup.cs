using cohtml.Net;
using Game.Net;
using TrafficManager.Components;
using TrafficManager.Models;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Simulation
{
    public partial class TrafficLightGroupSystem
    {
        [BurstCompile]
        public struct UpdateTrafficLightGroupJob : IJobChunk
        {
            public EntityTypeHandle m_EntityType;

            public ComponentTypeHandle<TrafficLightGroup> m_TrafficLightGroupType;

            public BufferTypeHandle<TrafficLightMemberRef> m_TrafficLightMemberRefType;

            public BufferTypeHandle<CustomPhase> m_CustomPhaseType;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<TrafficLights> m_TrafficLightsLookup;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<TrafficLightMember> m_TrafficLightMemberLookup;

            [ReadOnly]
            public ComponentLookup<MasterLane> m_MasterLaneLookup;

            [ReadOnly]
            public ComponentLookup<CarLane> m_CarLaneLookup;

            [ReadOnly]
            public ComponentLookup<TrackLane> m_TrackLaneLookup;

            [ReadOnly]
            public ComponentLookup<PedestrianLane> m_PedestrianLaneLookup;

            public ComponentLookup<LaneSignal> m_LaneSignalLookup;

            [ReadOnly]
            public BufferLookup<SubLane> m_SubLaneBufferLookup;

            private void Tick(
                int unfilteredChunkIndex,
                Entity entity,
                ref TrafficLightGroup trafficLightGroup,
                DynamicBuffer<CustomPhase> customPhaseBuffer,
                DynamicBuffer<TrafficLightMemberRef> trafficLightMemberRefBuffer
            )
            {
                NativeList<Entity> allLaneSignalEntityList = new NativeList<Entity>(Allocator.Temp);
                foreach (var item in trafficLightMemberRefBuffer)
                {
                    DynamicBuffer<SubLane> itemSubLaneBuffer = m_SubLaneBufferLookup[item.m_TrafficLightMember];
                    foreach (var subLane in itemSubLaneBuffer)
                    {
                        if (m_LaneSignalLookup.HasComponent(subLane.m_SubLane))
                        {
                            allLaneSignalEntityList.Add(in subLane.m_SubLane);
                        }
                    }
                }

                CalculatePassedCarCount(ref trafficLightGroup, trafficLightMemberRefBuffer);
                CalculatePriority(allLaneSignalEntityList, customPhaseBuffer);
                UpdateTrafficLightState(ref trafficLightGroup, customPhaseBuffer);
                UpdateLaneSignals(allLaneSignalEntityList, trafficLightGroup);

                allLaneSignalEntityList.Dispose();

                foreach (var item in trafficLightMemberRefBuffer)
                {
                    TrafficLights trafficLights = m_TrafficLightsLookup[item.m_TrafficLightMember];
                    trafficLights.m_State = trafficLightGroup.m_State;
                    trafficLights.m_CurrentSignalGroup = trafficLightGroup.m_CurrentSignalGroup;
                    trafficLights.m_NextSignalGroup = trafficLightGroup.m_NextSignalGroup;
                    trafficLights.m_Timer = trafficLightGroup.m_Timer;
                    m_TrafficLightsLookup[item.m_TrafficLightMember] = trafficLights;
                }
            }

            private void CalculatePassedCarCount(ref TrafficLightGroup trafficLightGroup, DynamicBuffer<TrafficLightMemberRef> trafficLightMemberRefBuffer)
            {
                var nextPassedCarCount = 0;
                foreach (var item in trafficLightMemberRefBuffer)
                {
                    if (m_TrafficLightMemberLookup.TryGetComponent(item.m_TrafficLightMember, out var customTrafficLights))
                    {
                        nextPassedCarCount += customTrafficLights.m_NextPassedCarCount;
                        customTrafficLights.m_NextPassedCarCount = 0;
                        m_TrafficLightMemberLookup[item.m_TrafficLightMember] = customTrafficLights;
                    }
                }

                trafficLightGroup.m_PassedCarCount = new int4(
                    nextPassedCarCount,
                    trafficLightGroup.m_PassedCarCount.x,
                    trafficLightGroup.m_PassedCarCount.y,
                    trafficLightGroup.m_PassedCarCount.z
                );
            }

            public void CalculatePriority(NativeList<Entity> allLaneSignalEntityList, DynamicBuffer<CustomPhase> customPhaseBuffer)
            {
                for (int i = 0; i < customPhaseBuffer.Length; i++)
                {
                    CustomPhase customPhaseData = customPhaseBuffer[i];
                    customPhaseData.m_CarLaneOccupied = 0;
                    customPhaseData.m_TrackLaneOccupied = 0;
                    customPhaseData.m_PedestrianLaneOccupied = 0;
                    customPhaseData.m_Priority = 0;
                    customPhaseBuffer[i] = customPhaseData;
                }
                foreach (var laneSignalEntity in allLaneSignalEntityList)
                {
                    LaneSignal laneSignal = m_LaneSignalLookup[laneSignalEntity];

                    Entity lanePetitioner = laneSignal.m_Petitioner;
                    int lanePriority = laneSignal.m_Priority;

                    laneSignal.m_Petitioner = Entity.Null;
                    laneSignal.m_Priority = laneSignal.m_Default;
                    m_LaneSignalLookup[laneSignalEntity] = laneSignal;

                    if (m_MasterLaneLookup.HasComponent(laneSignalEntity))
                    {
                        continue;
                    }
                    if (lanePetitioner == Entity.Null)
                    {
                        continue;
                    }

                    for (int i = 0; i < customPhaseBuffer.Length; i++)
                    {
                        if ((laneSignal.m_GroupMask & (1 << i)) == 0)
                        {
                            continue;
                        }

                        CustomPhase customPhase = customPhaseBuffer[i];

                        if (m_CarLaneLookup.HasComponent(laneSignalEntity))
                        {
                            customPhase.m_CarLaneOccupied++;
                        }
                        if (m_TrackLaneLookup.HasComponent(laneSignalEntity))
                        {
                            customPhase.m_TrackLaneOccupied++;
                        }
                        if (m_PedestrianLaneLookup.TryGetComponent(laneSignalEntity, out var pedestrianLane))
                        {
                            if ((pedestrianLane.m_Flags & (PedestrianLaneFlags.Crosswalk | PedestrianLaneFlags.Unsafe)) == PedestrianLaneFlags.Crosswalk)
                            {
                                customPhase.m_PedestrianLaneOccupied++;
                            }
                        }

                        customPhase.m_Priority = math.max(customPhase.m_Priority, lanePriority);

                        customPhaseBuffer[i] = customPhase;
                    }
                }
            }

            public bool UpdateTrafficLightState(ref TrafficLightGroup trafficLightGroup, DynamicBuffer<CustomPhase> customPhaseBuffer)
            {
                int maxPriority = 0;
                foreach (var phase in customPhaseBuffer)
                {
                    maxPriority = math.max(maxPriority, phase.m_Priority);
                }

                if (
                    trafficLightGroup.m_State == Game.Net.TrafficLightState.None
                    || trafficLightGroup.m_State == Game.Net.TrafficLightState.Extending
                    || trafficLightGroup.m_State == Game.Net.TrafficLightState.Extended
                )
                {
                    trafficLightGroup.m_State = Game.Net.TrafficLightState.Beginning;
                    trafficLightGroup.m_CurrentSignalGroup = 0;
                    trafficLightGroup.m_NextSignalGroup = GetNextSignalGroup(trafficLightGroup.m_CurrentSignalGroup, customPhaseBuffer, trafficLightGroup, out _);
                    trafficLightGroup.m_Timer = 0;
                    return true;
                }
                else if (trafficLightGroup.m_State == Game.Net.TrafficLightState.Beginning)
                {
                    if (trafficLightGroup.m_NextSignalGroup <= 0)
                    {
                        trafficLightGroup.m_State = Game.Net.TrafficLightState.None; // roll a new group
                        return true;
                    }
                    trafficLightGroup.m_State = Game.Net.TrafficLightState.Ongoing;
                    trafficLightGroup.m_CurrentSignalGroup = trafficLightGroup.m_NextSignalGroup;
                    trafficLightGroup.m_NextSignalGroup = 0;
                    trafficLightGroup.m_Timer = 0;
                    trafficLightGroup.m_LowFlowTimer = 0;
                    for (int i = 0; i < customPhaseBuffer.Length; i++)
                    {
                        CustomPhase phase = customPhaseBuffer[i];
                        if (trafficLightGroup.m_CurrentSignalGroup == i + 1)
                        {
                            phase.m_TurnsSinceLastRun = 0;
                        }
                        else
                        {
                            phase.m_TurnsSinceLastRun++;
                        }
                        customPhaseBuffer[i] = phase;
                    }
                    return true;
                }
                else if (trafficLightGroup.m_State == Game.Net.TrafficLightState.Ongoing)
                {
                    int currentSignalIndex = trafficLightGroup.m_CurrentSignalGroup - 1;
                    if (currentSignalIndex < 0 || currentSignalIndex >= customPhaseBuffer.Length)
                    {
                        trafficLightGroup.m_State = Game.Net.TrafficLightState.None; // roll a new group
                        return true;
                    }
                    trafficLightGroup.m_Timer = (byte)math.min(trafficLightGroup.m_Timer + 1, byte.MaxValue);
                    CustomPhase phase = customPhaseBuffer[currentSignalIndex];
                    byte targetDuration = (byte)math.clamp(math.csum(trafficLightGroup.m_PassedCarCount) / 4f * phase.m_TargetDurationMultiplier, 0f, byte.MaxValue);
                    bool preferChange = false;
                    trafficLightGroup.m_TargetDuration = targetDuration;
                    if (trafficLightGroup.m_Timer < phase.m_MinimumDuration)
                    {
                        trafficLightGroup.m_LowFlowTimer = 0;
                    }
                    else
                    {
                        if (trafficLightGroup.m_Timer >= phase.m_MaximumDuration)
                        {
                            preferChange = true;
                        }
                        else if (trafficLightGroup.m_Timer <= targetDuration)
                        {
                            trafficLightGroup.m_LowFlowTimer = 0;
                        }
                        else if (trafficLightGroup.m_LowFlowTimer < 3)
                        {
                            trafficLightGroup.m_LowFlowTimer++;
                        }
                        else
                        {
                            preferChange = true;
                        }
                    }
                    if ((trafficLightGroup.m_Options & TrafficLightGroup.Options.EndPhasePrematurely) != 0)
                    {
                        preferChange = true;
                        trafficLightGroup.m_Options &= ~TrafficLightGroup.Options.EndPhasePrematurely;
                    }
                    if (trafficLightGroup.m_ManualSignalGroup > 0 && trafficLightGroup.m_ManualSignalGroup != trafficLightGroup.m_CurrentSignalGroup)
                    {
                        preferChange = true;
                    }
                    customPhaseBuffer[currentSignalIndex] = phase;
                    byte nextGroup = GetNextSignalGroup(trafficLightGroup.m_CurrentSignalGroup, customPhaseBuffer, trafficLightGroup, out var linked);
                    if (preferChange)
                    {
                        trafficLightGroup.m_State = Game.Net.TrafficLightState.Ending;
                        trafficLightGroup.m_NextSignalGroup = nextGroup;
                        if (linked)
                        {
                            for (
                                int i = trafficLightGroup.m_CurrentSignalGroup % customPhaseBuffer.Length;
                                i != trafficLightGroup.m_NextSignalGroup - 1;
                                i = (i + 1) % customPhaseBuffer.Length
                            )
                            {
                                CustomPhase nextPhase = customPhaseBuffer[i];
                                if (nextPhase.m_Priority <= 0)
                                {
                                    nextPhase.m_TurnsSinceLastRun = 0;
                                    customPhaseBuffer[i] = nextPhase;
                                }
                            }
                        }
                        return true;
                    }
                    return false;
                }
                else if (trafficLightGroup.m_State == Game.Net.TrafficLightState.Ending)
                {
                    trafficLightGroup.m_State = Game.Net.TrafficLightState.Changing;
                    return true;
                }
                else if (trafficLightGroup.m_State == Game.Net.TrafficLightState.Changing)
                {
                    trafficLightGroup.m_State = Game.Net.TrafficLightState.Beginning;
                    return true;
                }
                return false;
            }

            public byte GetNextSignalGroup(byte currentGroup, DynamicBuffer<CustomPhase> customPhaseBuffer, TrafficLightGroup trafficLightGroup, out bool linked)
            {
                linked = false;
                if (customPhaseBuffer.Length == 0)
                {
                    return 0;
                }

                byte nextGroup = 0;
                int maxPriority = -1;
                float maxWaiting = -1;
                if (trafficLightGroup.m_ManualSignalGroup > 0 && trafficLightGroup.m_ManualSignalGroup - 1 < customPhaseBuffer.Length)
                {
                    return trafficLightGroup.m_ManualSignalGroup;
                }
                for (int i = 0; i < customPhaseBuffer.Length; i++)
                {
                    CustomPhase phase = customPhaseBuffer[i];
                    float weightedOccupied =
                        phase.m_CarLaneOccupied * phase.m_CarLaneOccupiedMultiplier
                        + phase.m_TrackLaneOccupied * phase.m_TrackLaneOccupiedMultiplier
                        + phase.m_PedestrianLaneOccupied * phase.m_PedestrianLaneOccupiedMultiplier;
                    float weightedWaiting =
                        weightedOccupied == 0f || phase.m_WeightedWaitingMultiplier == 0f
                            ? 0f
                            : math.min(
                                weightedOccupied
                                    * (math.pow(phase.m_TurnsSinceLastRun, phase.m_TurnsSinceLastRunExponent) / customPhaseBuffer.Length)
                                    * phase.m_WeightedWaitingMultiplier,
                                float.MaxValue
                            );
                    phase.m_WeightedWaiting = weightedWaiting;
                    customPhaseBuffer[i] = phase;
                    if (phase.m_Priority > maxPriority)
                    {
                        nextGroup = (byte)(i + 1);
                        maxPriority = phase.m_Priority;
                        maxWaiting = weightedWaiting;
                    }
                    else if (phase.m_Priority == maxPriority && weightedWaiting > maxWaiting)
                    {
                        nextGroup = (byte)(i + 1);
                        maxWaiting = weightedWaiting;
                    }
                }

                if (currentGroup > 0)
                {
                    int currentIndex = currentGroup - 1;
                    if ((customPhaseBuffer[currentIndex].m_Options & CustomPhase.Options.LinkedWithNextPhase) != 0)
                    {
                        linked = true;
                        return (byte)(((currentIndex + 1) % customPhaseBuffer.Length) + 1);
                    }
                }

                int nextGroupIndex = nextGroup - 1;
                int index = nextGroupIndex;
                while (true)
                {
                    int prevIndex = (index + customPhaseBuffer.Length - 1) % customPhaseBuffer.Length;
                    if ((customPhaseBuffer[prevIndex].m_Options & CustomPhase.Options.LinkedWithNextPhase) == 0)
                    {
                        break;
                    }
                    index = prevIndex;
                    if (index == nextGroupIndex)
                    {
                        index = nextGroupIndex;
                        break;
                    }
                }
                return (byte)(index + 1);
            }

            private float Max(float4 f)
            {
                return math.max(f.w, math.max(f.x, math.max(f.y, f.z)));
            }

            private void UpdateLaneSignals(NativeList<Entity> laneSignals, TrafficLightGroup trafficLightGroup)
            {
                for (int i = 0; i < laneSignals.Length; i++)
                {
                    Entity entity = laneSignals[i];
                    LaneSignal laneSignal = m_LaneSignalLookup[entity];
                    UpdateLaneSignal(trafficLightGroup, ref laneSignal);
                    laneSignal.m_Petitioner = Entity.Null;
                    laneSignal.m_Priority = laneSignal.m_Default;
                    m_LaneSignalLookup[entity] = laneSignal;
                }
            }

            public void UpdateLaneSignal(TrafficLightGroup trafficLightGroup, ref LaneSignal laneSignal)
            {
                int num = 0;
                int num2 = 0;
                if (trafficLightGroup.m_CurrentSignalGroup > 0)
                {
                    num |= 1 << trafficLightGroup.m_CurrentSignalGroup - 1;
                }
                if (trafficLightGroup.m_NextSignalGroup > 0)
                {
                    num2 |= 1 << trafficLightGroup.m_NextSignalGroup - 1;
                }
                switch (trafficLightGroup.m_State)
                {
                    case Game.Net.TrafficLightState.Beginning:
                        if ((laneSignal.m_GroupMask & num2) != 0)
                        {
                            if (laneSignal.m_Signal != LaneSignalType.Go)
                            {
                                laneSignal.m_Signal = LaneSignalType.Yield;
                            }
                        }
                        else
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    case Game.Net.TrafficLightState.Ongoing:
                        if ((laneSignal.m_GroupMask & num) != 0)
                        {
                            laneSignal.m_Signal = LaneSignalType.Go;
                        }
                        else
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    case Game.Net.TrafficLightState.Extending:
                        if ((laneSignal.m_Flags & LaneSignalFlags.CanExtend) != 0)
                        {
                            if ((laneSignal.m_GroupMask & num) != 0)
                            {
                                laneSignal.m_Signal = LaneSignalType.Go;
                            }
                            else
                            {
                                laneSignal.m_Signal = LaneSignalType.Stop;
                            }
                        }
                        else if (laneSignal.m_Signal == LaneSignalType.Go)
                        {
                            if ((laneSignal.m_GroupMask & num2) == 0)
                            {
                                laneSignal.m_Signal = LaneSignalType.SafeStop;
                            }
                        }
                        else
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    case Game.Net.TrafficLightState.Extended:
                        if ((laneSignal.m_Flags & LaneSignalFlags.CanExtend) != 0 && (laneSignal.m_GroupMask & num) != 0)
                        {
                            laneSignal.m_Signal = LaneSignalType.Go;
                        }
                        else
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    case Game.Net.TrafficLightState.Ending:
                        if (laneSignal.m_Signal == LaneSignalType.Go)
                        {
                            if ((laneSignal.m_GroupMask & num2) == 0)
                            {
                                laneSignal.m_Signal = LaneSignalType.SafeStop;
                            }
                        }
                        else
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    case Game.Net.TrafficLightState.Changing:
                        if (laneSignal.m_Signal != LaneSignalType.Go || (laneSignal.m_GroupMask & num2) == 0)
                        {
                            laneSignal.m_Signal = LaneSignalType.Stop;
                        }
                        break;
                    default:
                        laneSignal.m_Signal = LaneSignalType.None;
                        break;
                }
            }

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<TrafficLightGroup> trafficLightGroupArray = chunk.GetNativeArray(ref m_TrafficLightGroupType);
                BufferAccessor<TrafficLightMemberRef> trafficLightMemberRefAccessor = chunk.GetBufferAccessor(ref m_TrafficLightMemberRefType);
                BufferAccessor<CustomPhase> customPhaseBufferAccessor = chunk.GetBufferAccessor(ref m_CustomPhaseType);
                NativeList<Entity> memberEntities = new NativeList<Entity>(Allocator.Temp);

                for (int i = 0; i < entityArray.Length; i++)
                {
                    Entity entity = entityArray[i];
                    TrafficLightGroup trafficLightGroup = trafficLightGroupArray[i];
                    DynamicBuffer<CustomPhase> customPhaseBuffer = customPhaseBufferAccessor[i];
                    DynamicBuffer<TrafficLightMemberRef> trafficLightMemberRefBuffer = trafficLightMemberRefAccessor[i];
                    Tick(unfilteredChunkIndex, entity, ref trafficLightGroup, customPhaseBuffer, trafficLightMemberRefBuffer);
                    trafficLightGroupArray[i] = trafficLightGroup;
                }
                memberEntities.Dispose();
            }
        }

        private JobHandle ScheduleUpdateTrafficLightGroupJob(in JobHandle dependsOn)
        {
            JobHandle deps = dependsOn;
            deps = new UpdateTrafficLightGroupJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_TrafficLightGroupType = SystemAPI.GetComponentTypeHandle<TrafficLightGroup>(isReadOnly: false),
                m_TrafficLightMemberRefType = SystemAPI.GetBufferTypeHandle<TrafficLightMemberRef>(isReadOnly: false),
                m_CustomPhaseType = SystemAPI.GetBufferTypeHandle<CustomPhase>(isReadOnly: false),
                m_TrafficLightsLookup = SystemAPI.GetComponentLookup<TrafficLights>(isReadOnly: false),
                m_TrafficLightMemberLookup = SystemAPI.GetComponentLookup<TrafficLightMember>(isReadOnly: false),
                m_MasterLaneLookup = SystemAPI.GetComponentLookup<MasterLane>(isReadOnly: true),
                m_CarLaneLookup = SystemAPI.GetComponentLookup<CarLane>(isReadOnly: true),
                m_TrackLaneLookup = SystemAPI.GetComponentLookup<TrackLane>(isReadOnly: true),
                m_PedestrianLaneLookup = SystemAPI.GetComponentLookup<PedestrianLane>(isReadOnly: true),
                m_LaneSignalLookup = SystemAPI.GetComponentLookup<LaneSignal>(isReadOnly: false),
                m_SubLaneBufferLookup = SystemAPI.GetBufferLookup<SubLane>(isReadOnly: true),
            }.ScheduleParallel(m_TrafficLightGroupQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
