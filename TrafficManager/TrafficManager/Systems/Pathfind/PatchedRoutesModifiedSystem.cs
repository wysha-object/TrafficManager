using System.Collections.Generic;
using Colossal.Entities;
using Colossal.Mathematics;
using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Objects;
using Game.Pathfind;
using Game.Prefabs;
using Game.Routes;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Utils;
using Unity.Burst;
using Unity.Collections;
using Unity.Entities;
using Unity.Entities.Internal;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Pathfind
{
    public partial class PatchedRoutesModifiedSystem : GameSystemBase
    {
        private PathfindQueueSystem m_PathfindQueueSystem;

        private EntityQuery m_CreatedSubElementQuery;

        private EntityQuery m_UpdatedSubElementQuery;

        private EntityQuery m_DeletedSubElementQuery;

        private EntityQuery m_AllSubElementQuery;

        private EntityQuery m_NeedExtraSegmentRefBufferQuery;

        private bool m_Loaded;

        private ModificationEndBarrier m_ModificationEndBarrier;

        private void CreateExtraSegmentEntities(EntityQuery entityQuery, Allocator allocator, out NativeHashSet<Entity> created, out NativeHashSet<Entity> destroyed)
        {
            ComponentLookup<Owner> ownerLookup = SystemAPI.GetComponentLookup<Owner>(true);
            ComponentLookup<Game.Routes.Segment> segmentLookup = SystemAPI.GetComponentLookup<Game.Routes.Segment>(true);
            ComponentLookup<CustomWaypoint> customWaypointLookup = SystemAPI.GetComponentLookup<CustomWaypoint>(true);
            BufferLookup<ExtraSegmentRef> extraSegmentLookup = SystemAPI.GetBufferLookup<ExtraSegmentRef>(false);
            BufferLookup<RouteWaypoint> routeWaypointLookup = SystemAPI.GetBufferLookup<RouteWaypoint>(true);
            BufferLookup<RouteSegment> routeSegmentLookup = SystemAPI.GetBufferLookup<RouteSegment>(true);
            CompleteDependency();
            EntityCommandBuffer entityCommandBuffer = new EntityCommandBuffer(Allocator.Temp);
            NativeArray<Entity> entityArray = entityQuery.ToEntityArray(Allocator.Temp);
            created = new NativeHashSet<Entity>(0, allocator);
            destroyed = new NativeHashSet<Entity>(0, allocator);
            var createdIndexDictionary = new Dictionary<int, HashSet<int>>();
            for (int i = 0; i < entityArray.Length; i++)
            {
                Entity entity = entityArray[i];
                if (
                    ownerLookup.TryGetComponent(entity, out var owner)
                    && segmentLookup.TryGetComponent(entity, out var segment)
                    && routeWaypointLookup.TryGetBuffer(owner.m_Owner, out var routeWaypointBuffer)
                    && routeSegmentLookup.TryGetBuffer(owner.m_Owner, out var routeSegmentBuffer)
                    && extraSegmentLookup.TryGetBuffer(entity, out var extraSegmentBuffer)
                )
                {
                    int leaderIndex = WaypointUtils.GetLeaderIndex(routeWaypointBuffer, segment.m_Index, out int linkedCount, customWaypointLookup);
                    int groupLastIndex = math.select((leaderIndex + linkedCount - 1) % routeWaypointBuffer.Length, segment.m_Index, linkedCount >= routeWaypointBuffer.Length);
                    int nextLeaderIndex;
                    int nextLinkedCount;
                    if (linkedCount >= routeWaypointBuffer.Length)
                    {
                        nextLeaderIndex = (segment.m_Index + 1) % routeWaypointBuffer.Length;
                        nextLinkedCount = 1;
                    }
                    else
                    {
                        nextLeaderIndex = WaypointUtils.GetLeaderIndex(
                            routeWaypointBuffer,
                            (leaderIndex + linkedCount) % routeWaypointBuffer.Length,
                            out nextLinkedCount,
                            customWaypointLookup
                        );
                    }
                    for (int j = 1; j < nextLinkedCount; j++)
                    {
                        int extraIndex = j - 1;
                        if (extraIndex >= extraSegmentBuffer.Length)
                        {
                            Entity extraSegmentEntity = entityCommandBuffer.CreateEntity();
                            entityCommandBuffer.AddComponent<ExtraSegment>(extraSegmentEntity, new ExtraSegment());
                            entityCommandBuffer.AppendToBuffer(entity, new ExtraSegmentRef { m_CustomSegment = extraSegmentEntity });
                            if (!createdIndexDictionary.ContainsKey(i))
                            {
                                createdIndexDictionary[i] = new HashSet<int>();
                            }
                            createdIndexDictionary[i].Add(extraIndex);
                        }
                    }
                    for (int j = nextLinkedCount - 1; j < extraSegmentBuffer.Length; j++)
                    {
                        destroyed.Add(extraSegmentBuffer[j].m_CustomSegment);
                        entityCommandBuffer.DestroyEntity(extraSegmentBuffer[j].m_CustomSegment);
                    }
                    int needRemoveCount = extraSegmentBuffer.Length - (nextLinkedCount - 1);
                    if (needRemoveCount > 0)
                    {
                        extraSegmentBuffer.RemoveRange(nextLinkedCount - 1, needRemoveCount);
                    }
                }
            }
            entityCommandBuffer.Playback(EntityManager);
            extraSegmentLookup = SystemAPI.GetBufferLookup<ExtraSegmentRef>(false);
            foreach (var kvp in createdIndexDictionary)
            {
                foreach (var index in kvp.Value)
                {
                    created.Add(extraSegmentLookup[entityArray[kvp.Key]][index].m_CustomSegment);
                }
            }
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            m_Loaded = true;
        }

        private bool GetLoaded()
        {
            if (m_Loaded)
            {
                m_Loaded = false;
                return true;
            }
            return false;
        }

        protected override void OnUpdate()
        {
            if (m_NeedExtraSegmentRefBufferQuery.CalculateEntityCount() > 0)
            {
                EntityManager.AddComponent(m_NeedExtraSegmentRefBufferQuery, ComponentType.ReadOnly<ExtraSegmentRef>());
            }
            EntityQuery entityQuery;
            int num;
            if (GetLoaded())
            {
                entityQuery = m_AllSubElementQuery;
                num = 0;
            }
            else
            {
                entityQuery = m_CreatedSubElementQuery;
                num = m_UpdatedSubElementQuery.CalculateEntityCount();
            }
            int num2 = entityQuery.CalculateEntityCount();
            int num3 = m_DeletedSubElementQuery.CalculateEntityCount();
            if (num2 != 0 || num != 0 || num3 != 0)
            {
                NativeList<CreateActionData> createActionDataList = new NativeList<CreateActionData>(Allocator.Persistent);
                NativeList<UpdateActionData> updateActionDataList = new NativeList<UpdateActionData>(Allocator.Persistent);
                NativeList<DeleteActionData> deleteActionDataList = new NativeList<DeleteActionData>(Allocator.Persistent);
                JobHandle jobHandle = base.Dependency;
                if (num2 != 0)
                {
                    CreateExtraSegmentEntities(entityQuery, Allocator.TempJob, out var createdExtraSegmentEntities, out var destroyedExtraSegmentEntities);
                    foreach (var entity in destroyedExtraSegmentEntities)
                    {
                        DeleteActionData value = new DeleteActionData { m_Owner = entity };
                        deleteActionDataList.Add(value);
                        if (EntityManager.TryGetBuffer<ExtraSegmentRef>(entity, true, out var extraSegmentBuffer))
                        {
                            for (int k = 0; k < extraSegmentBuffer.Length; k++)
                            {
                                DeleteActionData value2 = new DeleteActionData { m_Owner = extraSegmentBuffer[k].m_CustomSegment };
                                deleteActionDataList.Add(value2);
                            }
                        }
                    }

                    NativeList<ArchetypeChunk> chunks = entityQuery.ToArchetypeChunkListAsync(Allocator.TempJob, out var outJobHandle);
                    ScheduleAddPathEdgeJob(outJobHandle, chunks, createActionDataList).Complete();
                    chunks.Dispose();
                    createdExtraSegmentEntities.Dispose();
                    destroyedExtraSegmentEntities.Dispose();
                }
                if (num != 0)
                {
                    CreateExtraSegmentEntities(m_UpdatedSubElementQuery, Allocator.TempJob, out var createdExtraSegmentEntities, out var destroyedExtraSegmentEntities);
                    foreach (var entity in destroyedExtraSegmentEntities)
                    {
                        DeleteActionData value = new DeleteActionData { m_Owner = entity };
                        deleteActionDataList.Add(value);
                        if (EntityManager.TryGetBuffer<ExtraSegmentRef>(entity, true, out var extraSegmentBuffer))
                        {
                            for (int k = 0; k < extraSegmentBuffer.Length; k++)
                            {
                                DeleteActionData value2 = new DeleteActionData { m_Owner = extraSegmentBuffer[k].m_CustomSegment };
                                deleteActionDataList.Add(value2);
                            }
                        }
                    }

                    NativeList<ArchetypeChunk> chunks2 = m_UpdatedSubElementQuery.ToArchetypeChunkListAsync(Allocator.TempJob, out var outJobHandle2);
                    ScheduleUpdatePathEdgeJob(outJobHandle2, chunks2, createdExtraSegmentEntities, createActionDataList, updateActionDataList, deleteActionDataList).Complete();

                    chunks2.Dispose();
                    createdExtraSegmentEntities.Dispose();
                    destroyedExtraSegmentEntities.Dispose();
                }
                if (num3 != 0)
                {
                    NativeList<ArchetypeChunk> chunks3 = m_DeletedSubElementQuery.ToArchetypeChunkListAsync(Allocator.TempJob, out var outJobHandle3);
                    ScheduleRemovePathEdgeJob(outJobHandle3, chunks3, deleteActionDataList, m_ModificationEndBarrier.CreateCommandBuffer()).Complete();
                    chunks3.Dispose();
                }

                if (createActionDataList.Length > 0)
                {
                    m_PathfindQueueSystem.Enqueue(new CreateAction { m_CreateData = createActionDataList.AsArray() }, new JobHandle());
                }
                else
                {
                    createActionDataList.Dispose();
                }
                if (updateActionDataList.Length > 0)
                {
                    m_PathfindQueueSystem.Enqueue(new UpdateAction { m_UpdateData = updateActionDataList.AsArray() }, new JobHandle());
                }
                else
                {
                    updateActionDataList.Dispose();
                }
                if (deleteActionDataList.Length > 0)
                {
                    m_PathfindQueueSystem.Enqueue(new DeleteAction { m_DeleteData = deleteActionDataList.AsArray() }, new JobHandle());
                }
                else
                {
                    deleteActionDataList.Dispose();
                }

                base.Dependency = jobHandle;
                m_ModificationEndBarrier.AddJobHandleForProducer(Dependency);
            }
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_PathfindQueueSystem = base.World.GetOrCreateSystemManaged<PathfindQueueSystem>();
            m_CreatedSubElementQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<Created>()],
                    Any =
                    [
                        ComponentType.ReadOnly<AccessLane>(),
                        ComponentType.ReadOnly<RouteLane>(),
                        ComponentType.ReadOnly<Game.Routes.Segment>(),
                        ComponentType.ReadOnly<Game.Objects.SpawnLocation>(),
                    ],
                    None =
                    [
                        ComponentType.ReadOnly<Game.Routes.MailBox>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                        ComponentType.ReadOnly<Temp>(),
                    ],
                }
            );
            m_UpdatedSubElementQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<Updated>()],
                    Any =
                    [
                        ComponentType.ReadOnly<AccessLane>(),
                        ComponentType.ReadOnly<RouteLane>(),
                        ComponentType.ReadOnly<Game.Routes.Segment>(),
                        ComponentType.ReadOnly<Game.Objects.SpawnLocation>(),
                    ],
                    None =
                    [
                        ComponentType.ReadOnly<Created>(),
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<Game.Routes.MailBox>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                        ComponentType.ReadOnly<Temp>(),
                    ],
                },
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<PathfindUpdated>()],
                    Any =
                    [
                        ComponentType.ReadOnly<AccessLane>(),
                        ComponentType.ReadOnly<RouteLane>(),
                        ComponentType.ReadOnly<Game.Routes.Segment>(),
                        ComponentType.ReadOnly<Game.Objects.SpawnLocation>(),
                    ],
                    None =
                    [
                        ComponentType.ReadOnly<Updated>(),
                        ComponentType.ReadOnly<Deleted>(),
                        ComponentType.ReadOnly<Game.Routes.MailBox>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                        ComponentType.ReadOnly<Temp>(),
                    ],
                }
            );
            m_DeletedSubElementQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<Deleted>()],
                    Any =
                    [
                        ComponentType.ReadOnly<AccessLane>(),
                        ComponentType.ReadOnly<RouteLane>(),
                        ComponentType.ReadOnly<Game.Routes.Segment>(),
                        ComponentType.ReadOnly<Game.Objects.SpawnLocation>(),
                    ],
                    None =
                    [
                        ComponentType.ReadOnly<Game.Routes.MailBox>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                        ComponentType.ReadOnly<Temp>(),
                    ],
                }
            );
            m_AllSubElementQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    Any =
                    [
                        ComponentType.ReadOnly<AccessLane>(),
                        ComponentType.ReadOnly<RouteLane>(),
                        ComponentType.ReadOnly<Game.Routes.Segment>(),
                        ComponentType.ReadOnly<Game.Objects.SpawnLocation>(),
                    ],
                    None =
                    [
                        ComponentType.ReadOnly<Game.Routes.MailBox>(),
                        ComponentType.ReadOnly<LivePath>(),
                        ComponentType.ReadOnly<VerifiedPath>(),
                        ComponentType.ReadOnly<Temp>(),
                        ComponentType.ReadOnly<Deleted>(),
                    ],
                }
            );
            m_NeedExtraSegmentRefBufferQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadOnly<Game.Routes.Segment>()], None = [ComponentType.ReadOnly<ExtraSegmentRef>()] }
            );
            m_ModificationEndBarrier = World.GetOrCreateSystemManaged<ModificationEndBarrier>();
            switch (Mod.s_Settings.PatchedRoutesModifiedSystemMode)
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
