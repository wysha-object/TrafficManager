using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading;
using Colossal.Collections;
using Game.Common;
using Game.Pathfind;
using Game.Prefabs;
using Game.Simulation;
using HarmonyLib;
using TrafficManager.Components;
using TrafficManager.Jobs;
using Unity.Burst;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Pathfind
{
    public static class PatchedPathfindQueueSystem
    {
        public static void PatchedScheduleWorkerJobs(
            ref object currentActions,
            ref PathfindQueueSystem __instance,
            NativeParallelHashMap<Entity, MasterLaneRules>.ReadOnly masterLaneRulesMap
        )
        {
            if (currentActions == null)
            {
                return;
            }
            var instanceT = Traverse.Create(__instance);
            var currentActionsT = Traverse.Create(currentActions);
            var threadDataList = instanceT.Field("m_ThreadData").GetValue<IList>();
            var threadDataType = AccessTools.Inner(typeof(PathfindQueueSystem), "ThreadData");
            var workerDataT = Traverse.Create(instanceT.Field("m_WorkerData").Method("get_Item", instanceT.Field("m_NextWorkerIndex").GetValue<int>()).GetValue());
            int num = math.min(
                currentActionsT.Field("m_Actions").GetValue<NativeList<PathfindQueueSystem.WorkerAction>>().Length,
                math.max(instanceT.Field("m_MaxThreadCount").GetValue<int>(), currentActionsT.Field("m_HighPriorityCount").GetValue<int>())
            );
            int num2 = instanceT.Field("m_MaxThreadCount").GetValue<int>() + currentActionsT.Field("m_HighPriorityCount").GetValue<int>();
            int count = threadDataList.Count;
            PatchedPathfindQueueSystem.PatchedPathfindWorkerJob jobData = new PatchedPathfindQueueSystem.PatchedPathfindWorkerJob
            {
                m_RandomSeed = RandomSeed.Next(),
                m_PathfindData = workerDataT.Field("m_PathfindData").GetValue<NativePathfindData>(),
                m_PathfindHeuristicData = instanceT.Field("m_NetInitializeSystem").GetValue<NetInitializeSystem>().GetHeuristicData(),
                m_Actions = currentActionsT.Field("m_Actions").GetValue<NativeList<PathfindQueueSystem.WorkerAction>>().AsArray(),
                m_ActionIndex = currentActionsT.Field("m_ActionIndex").GetValue<NativeReference<int>>(),
                m_MasterLaneRulesMap = masterLaneRulesMap,
            };
            instanceT
                .Field("m_TransportLineSystem")
                .GetValue<TransportLineSystem>()
                .GetMaxTransportSpeed(out jobData.m_MaxPassengerTransportSpeed, out jobData.m_MaxCargoTransportSpeed);
            for (int i = 0; i < num; i++)
            {
                JobHandle jobHandle = workerDataT.Field("m_WriteHandle").GetValue<JobHandle>();
                var threadDataT = Traverse.Create(Activator.CreateInstance(threadDataType));
                if (threadDataList.Count >= num2)
                {
                    if (instanceT.Field("m_DependencyIndex").GetValue<int>() >= count)
                    {
                        instanceT.Field("m_DependencyIndex").SetValue(0);
                    }
                    threadDataT = Traverse.Create(threadDataList[instanceT.Field("m_DependencyIndex").GetValue<int>()]);
                    jobHandle = JobHandle.CombineDependencies(jobHandle, threadDataT.Field("m_JobHandle").GetValue<JobHandle>());
                }
                else if (instanceT.Field("m_AllocatorPool").GetValue<List<AllocatorHelper<UnsafeLinearAllocator>>>().Count != 0)
                {
                    threadDataT
                        .Field("m_Allocator")
                        .SetValue(
                            instanceT.Field("m_AllocatorPool").GetValue<List<AllocatorHelper<UnsafeLinearAllocator>>>()[
                                instanceT.Field("m_AllocatorPool").GetValue<List<AllocatorHelper<UnsafeLinearAllocator>>>().Count - 1
                            ]
                        );
                    instanceT
                        .Field("m_AllocatorPool")
                        .GetValue<List<AllocatorHelper<UnsafeLinearAllocator>>>()
                        .RemoveAt(instanceT.Field("m_AllocatorPool").GetValue<List<AllocatorHelper<UnsafeLinearAllocator>>>().Count - 1);
                }
                else
                {
                    threadDataT.Field("m_Allocator").SetValue(new AllocatorHelper<UnsafeLinearAllocator>(Allocator.Persistent));
                    threadDataT.Field("m_Allocator").GetValue<AllocatorHelper<UnsafeLinearAllocator>>().Allocator.Initialize(1048576u);
                }
                jobData.m_Allocator = threadDataT.Field("m_Allocator").GetValue<AllocatorHelper<UnsafeLinearAllocator>>();
                threadDataT.Field("m_JobHandle").SetValue(IJobExtensions.Schedule(jobData, jobHandle));

                MasterLaneRulesModifiedSystem masterLaneRulesModifiedSystem = __instance.World.GetOrCreateSystemManaged<MasterLaneRulesModifiedSystem>();
                masterLaneRulesModifiedSystem.AddDependency(threadDataT.Field("m_JobHandle").GetValue<JobHandle>());

                currentActionsT
                    .Field("m_ReadHandle")
                    .SetValue(JobHandle.CombineDependencies(currentActionsT.Field("m_ReadHandle").GetValue<JobHandle>(), threadDataT.Field("m_JobHandle").GetValue<JobHandle>()));
                if (threadDataList.Count >= num2)
                {
                    int dependencyIndex = instanceT.Field("m_DependencyIndex").GetValue<int>();
                    instanceT.Field("m_DependencyIndex").SetValue(instanceT.Field("m_DependencyIndex").GetValue<int>() + 1);
                    threadDataList[dependencyIndex] = threadDataT.GetValue();
                }
                else
                {
                    threadDataList.Add(threadDataT.GetValue());
                }
            }
            workerDataT
                .Field("m_ReadHandle")
                .SetValue(JobHandle.CombineDependencies(workerDataT.Field("m_ReadHandle").GetValue<JobHandle>(), currentActionsT.Field("m_ReadHandle").GetValue<JobHandle>()));
            currentActions = null;
            instanceT.Field("m_LastWorkerIndex").SetValue(instanceT.Field("m_NextWorkerIndex").GetValue<int>());
        }

        [BurstCompile]
        public struct PatchedPathfindWorkerJob : IJob
        {
            [ReadOnly]
            public RandomSeed m_RandomSeed;

            [ReadOnly]
            public NativePathfindData m_PathfindData;

            [ReadOnly]
            public PathfindHeuristicData m_PathfindHeuristicData;

            [ReadOnly]
            public float m_MaxPassengerTransportSpeed;

            [ReadOnly]
            public float m_MaxCargoTransportSpeed;

            [ReadOnly]
            public NativeArray<PathfindQueueSystem.WorkerAction> m_Actions;

            [NativeDisableContainerSafetyRestriction]
            public NativeReference<int> m_ActionIndex;

            [NativeDisableUnsafePtrRestriction]
            public AllocatorHelper<UnsafeLinearAllocator> m_Allocator;

            public NativeParallelHashMap<Entity, MasterLaneRules>.ReadOnly m_MasterLaneRulesMap;

            public unsafe void Execute()
            {
                ref int location = ref m_ActionIndex.ValueAsRef();
                ref UnsafeLinearAllocator allocator = ref m_Allocator.Allocator;
                Allocator toAllocator = allocator.Handle.ToAllocator;
                while (true)
                {
                    int num = Interlocked.Increment(ref location) - 1;
                    if (num >= m_Actions.Length)
                    {
                        break;
                    }
                    PathfindQueueSystem.WorkerAction workerAction = m_Actions[num];
                    switch (workerAction.m_Type)
                    {
                        case PathfindQueueSystem.ActionType.Pathfind:
                            Execute(ref UnsafeUtility.AsRef<PathfindActionData>(workerAction.m_ActionData), num, toAllocator);
                            break;
                        case PathfindQueueSystem.ActionType.Coverage:
                            Execute(ref UnsafeUtility.AsRef<CoverageActionData>(workerAction.m_ActionData), toAllocator);
                            break;
                        case PathfindQueueSystem.ActionType.Availability:
                            Execute(ref UnsafeUtility.AsRef<AvailabilityActionData>(workerAction.m_ActionData), toAllocator);
                            break;
                    }
                    allocator.Rewind();
                }
                allocator.Rewind(updateSize: true);
            }

            private void Execute(ref PathfindActionData actionData, int index, Allocator allocator)
            {
                PatchedPathfindJobs.PatchedPathfindJob.Execute(
                    m_PathfindData,
                    allocator,
                    m_RandomSeed.GetRandom(index),
                    m_PathfindHeuristicData,
                    m_MaxPassengerTransportSpeed,
                    m_MaxCargoTransportSpeed,
                    ref actionData,
                    m_MasterLaneRulesMap
                );
                Interlocked.MemoryBarrier();
                actionData.m_State = PathfindActionState.Completed;
            }

            private void Execute(ref CoverageActionData actionData, Allocator allocator)
            {
                CoverageJobs.CoverageJob.Execute(m_PathfindData, allocator, ref actionData);
                Interlocked.MemoryBarrier();
                actionData.m_State = PathfindActionState.Completed;
            }

            private void Execute(ref AvailabilityActionData actionData, Allocator allocator)
            {
                AvailabilityJobs.AvailabilityJob.Execute(m_PathfindData, allocator, ref actionData);
                Interlocked.MemoryBarrier();
                actionData.m_State = PathfindActionState.Completed;
            }
        }
    }
}
