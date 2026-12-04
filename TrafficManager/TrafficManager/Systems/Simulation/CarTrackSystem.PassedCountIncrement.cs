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
        private struct PassedCountIncrementJob : IJob
        {
            public NativeList<Entity> m_NeedIncrementList;

            [NativeDisableParallelForRestriction]
            public ComponentLookup<TrafficLightMember> m_TrafficLightMemberLookup;

            public void Execute()
            {
                for (int i = 0; i < m_NeedIncrementList.Length; i++)
                {
                    Entity entity = m_NeedIncrementList[i];
                    if (m_TrafficLightMemberLookup.TryGetComponent(entity, out var customTrafficLights))
                    {
                        customTrafficLights.m_NextPassedCarCount++;
                        m_TrafficLightMemberLookup[entity] = customTrafficLights;
                    }
                }
            }
        }

        private JobHandle SchedulePassedCountIncrementJob(in JobHandle dependsOn, NativeList<Entity> needIncrementList)
        {
            JobHandle deps = dependsOn;
            deps = new PassedCountIncrementJob
            {
                m_NeedIncrementList = needIncrementList,
                m_TrafficLightMemberLookup = SystemAPI.GetComponentLookup<TrafficLightMember>(),
            }.Schedule(JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
