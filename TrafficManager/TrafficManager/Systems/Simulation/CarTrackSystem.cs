using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using Game.Vehicles;
using TrafficManager.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Simulation
{
    public partial class CarTrackSystem : GameSystemBase
    {
        private EndFrameBarrier m_EndFrameBarrier;
        private EntityQuery m_CustomTrafficLightsQuery;
        private EntityQuery m_TrackedCarQuery;

        protected override void OnCreate()
        {
            base.OnCreate();
            m_EndFrameBarrier = base.World.GetOrCreateSystemManaged<EndFrameBarrier>();
            m_CustomTrafficLightsQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadOnly<TrafficLightMember>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );
            m_TrackedCarQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<TrackedCar>(), ComponentType.ReadOnly<CarCurrentLane>()],
                    None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()],
                }
            );
        }

        protected override void OnUpdate()
        {
            JobHandle deps;

            JobHandle startTrackingDeps = ScheduleStartTrackingJob(new JobHandle(), m_EndFrameBarrier.CreateCommandBuffer());
            var needIncrementList = new NativeList<Entity>(m_TrackedCarQuery.CalculateEntityCount(), Allocator.TempJob);
            deps = ScheduleCarTrackJob(new JobHandle(), m_EndFrameBarrier.CreateCommandBuffer(), needIncrementList);
            deps = SchedulePassedCountIncrementJob(deps, needIncrementList);
            needIncrementList.Dispose(deps);

            deps = JobHandle.CombineDependencies(startTrackingDeps, deps);
            m_EndFrameBarrier.AddJobHandleForProducer(deps);
            Dependency = deps;
        }
    }
}
