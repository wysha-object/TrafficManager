using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game.Net;
using Game.Vehicles;
using TrafficManager.Components;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Simulation
{
    public partial class CarTrackSystem
    {
        private struct StartTrackingJob : IJobChunk
        {
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public BufferTypeHandle<SubLane> m_SubLaneType;

            [ReadOnly]
            public ComponentLookup<CarCurrentLane> m_CarCurrentLaneLookup;

            [ReadOnly]
            public BufferLookup<LaneObject> m_LaneObjectLookup;

            private void Tick(int unfilteredChunkIndex, Entity entity, DynamicBuffer<SubLane> subLaneBuffer)
            {
                foreach (var subLane in subLaneBuffer)
                {
                    if (m_LaneObjectLookup.TryGetBuffer(subLane.m_SubLane, out var laneObjectBuffer))
                    {
                        foreach (var laneObject in laneObjectBuffer)
                        {
                            var carEntity = laneObject.m_LaneObject;
                            if (m_CarCurrentLaneLookup.HasComponent(carEntity))
                            {
                                m_CommandBuffer.AddComponent(unfilteredChunkIndex, carEntity, new TrackedCar { m_TrafficLightMember = entity, m_SubLane = subLane.m_SubLane });
                            }
                        }
                    }
                }
            }

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                BufferAccessor<SubLane> subLaneAccessor = chunk.GetBufferAccessor(ref m_SubLaneType);
                for (int i = 0; i < entityArray.Length; i++)
                {
                    Tick(unfilteredChunkIndex, entityArray[i], subLaneAccessor[i]);
                }
            }
        }

        private JobHandle ScheduleStartTrackingJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer)
        {
            JobHandle deps = dependsOn;
            deps = new StartTrackingJob
            {
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_SubLaneType = SystemAPI.GetBufferTypeHandle<SubLane>(true),
                m_CarCurrentLaneLookup = SystemAPI.GetComponentLookup<CarCurrentLane>(true),
                m_LaneObjectLookup = SystemAPI.GetBufferLookup<LaneObject>(true),
            }.ScheduleParallel(m_CustomTrafficLightsQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
