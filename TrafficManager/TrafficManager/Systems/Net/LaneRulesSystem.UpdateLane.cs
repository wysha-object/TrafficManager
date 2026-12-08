using Game;
using Game.Areas;
using Game.Common;
using Game.Net;
using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;

namespace TrafficManager.Systems.Net
{
    public partial class LaneRulesSystem : GameSystemBase
    {
        [BurstCompile]
        public struct UpdateLaneJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<LaneRules> m_LaneRulesType;

            public ComponentTypeHandle<CarLane> m_CarLaneType;

            [ReadOnly]
            public ComponentLookup<Owner> m_OwnerLookup;

            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            public void Execute(in int unfilteredChunkIndex, in Entity entity, in LaneRules laneRules, ref CarLane carLane)
            {
                if ((laneRules.m_Options & LaneRules.Options.ResetToDefault) != 0)
                {
                    m_CommandBuffer.RemoveComponent<LaneRules>(unfilteredChunkIndex, entity);
                    if (m_OwnerLookup.TryGetComponent(entity, out var owner))
                    {
                        m_CommandBuffer.AddComponent<Updated>(unfilteredChunkIndex, owner.m_Owner);
                        m_CommandBuffer.AddComponent<ChangedDistrict>(unfilteredChunkIndex, owner.m_Owner);
                    }
                    return;
                }
                float speedLimit = laneRules.m_SpeedLimit;
                float defaultSpeedLimit = math.clamp(laneRules.m_SpeedLimit, 0f, 120f);
                if (carLane.m_SpeedLimit != speedLimit)
                {
                    carLane.m_SpeedLimit = speedLimit;
                }
                if (carLane.m_DefaultSpeedLimit != defaultSpeedLimit)
                {
                    carLane.m_DefaultSpeedLimit = defaultSpeedLimit;
                    if (m_OwnerLookup.TryGetComponent(entity, out var owner))
                    {
                        m_CommandBuffer.AddComponent<ChangedDistrict>(unfilteredChunkIndex, owner.m_Owner);
                    }
                }
            }

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                var entityArray = chunk.GetNativeArray(m_EntityType);
                var laneRulesArray = chunk.GetNativeArray(ref m_LaneRulesType);
                var carLaneArray = chunk.GetNativeArray(ref m_CarLaneType);
                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entityArray[i];
                    var laneRules = laneRulesArray[i];
                    var carLane = carLaneArray[i];
                    Execute(in unfilteredChunkIndex, in entity, in laneRules, ref carLane);
                    carLaneArray[i] = carLane;
                }
            }
        }

        private JobHandle ScheduleUpdateLaneJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer)
        {
            JobHandle deps = dependsOn;
            deps = new UpdateLaneJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_LaneRulesType = SystemAPI.GetComponentTypeHandle<LaneRules>(true),
                m_CarLaneType = SystemAPI.GetComponentTypeHandle<CarLane>(),
                m_OwnerLookup = SystemAPI.GetComponentLookup<Owner>(true),
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
            }.ScheduleParallel(m_UpdatedLaneRulesQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
