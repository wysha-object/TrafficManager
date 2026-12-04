using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game.Net;
using Game.Vehicles;
using TrafficManager.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Simulation
{
    public partial class CarTrackSystem
    {
        private struct CarTrackJob : IJobChunk
        {
            public EntityCommandBuffer.ParallelWriter m_CommandBuffer;

            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<TrackedCar> m_TrackedCarType;

            [ReadOnly]
            public ComponentTypeHandle<CarCurrentLane> m_CarCurrentLaneType;

            public NativeList<Entity>.ParallelWriter m_NeedIncrementList;

            private void Tick(int unfilteredChunkIndex, Entity entity, TrackedCar trackedCar, CarCurrentLane carCurrentLane)
            {
                if (carCurrentLane.m_Lane == trackedCar.m_SubLane)
                {
                    return;
                }

                m_NeedIncrementList.AddNoResize(trackedCar.m_TrafficLightMember);
                m_CommandBuffer.RemoveComponent<TrackedCar>(unfilteredChunkIndex, entity);
            }

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in Unity.Burst.Intrinsics.v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<TrackedCar> trackedCarArray = chunk.GetNativeArray(ref m_TrackedCarType);
                NativeArray<CarCurrentLane> carCurrentLaneArray = chunk.GetNativeArray(ref m_CarCurrentLaneType);
                for (int i = 0; i < entityArray.Length; i++)
                {
                    Tick(unfilteredChunkIndex, entityArray[i], trackedCarArray[i], carCurrentLaneArray[i]);
                }
            }
        }

        private JobHandle ScheduleCarTrackJob(in JobHandle dependsOn, EntityCommandBuffer commandBuffer, NativeList<Entity> needIncrementList)
        {
            JobHandle deps = dependsOn;
            deps = new CarTrackJob
            {
                m_CommandBuffer = commandBuffer.AsParallelWriter(),
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_TrackedCarType = SystemAPI.GetComponentTypeHandle<TrackedCar>(true),
                m_CarCurrentLaneType = SystemAPI.GetComponentTypeHandle<CarCurrentLane>(true),
                m_NeedIncrementList = needIncrementList.AsParallelWriter(),
            }.ScheduleParallel(m_TrackedCarQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
