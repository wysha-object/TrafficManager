using TrafficManager.Components;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class MasterLaneRulesModifiedSystem
    {
        [BurstCompile]
        private struct MasterLaneRulesMapGenerateJob : IJobChunk
        {
            [ReadOnly]
            public EntityTypeHandle m_EntityType;

            [ReadOnly]
            public ComponentTypeHandle<MasterLaneRules> m_MasterLaneRulesType;

            public NativeParallelHashMap<Entity, MasterLaneRules>.ParallelWriter m_MasterLaneRulesMap;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                NativeArray<Entity> entityArray = chunk.GetNativeArray(m_EntityType);
                NativeArray<MasterLaneRules> masterLaneRulesArray = chunk.GetNativeArray(ref m_MasterLaneRulesType);

                for (int i = 0; i < chunk.Count; i++)
                {
                    var entity = entityArray[i];
                    var laneRules = masterLaneRulesArray[i];
                    m_MasterLaneRulesMap.TryAdd(entity, laneRules);
                }
            }
        }

        private JobHandle ScheduleMasterLaneRulesMapGenerateJob(in JobHandle dependsOn, NativeParallelHashMap<Entity, MasterLaneRules> masterLaneRulesMap)
        {
            JobHandle deps = dependsOn;
            deps = new MasterLaneRulesMapGenerateJob
            {
                m_EntityType = SystemAPI.GetEntityTypeHandle(),
                m_MasterLaneRulesType = SystemAPI.GetComponentTypeHandle<MasterLaneRules>(true),
                m_MasterLaneRulesMap = masterLaneRulesMap.AsParallelWriter(),
            }.ScheduleParallel(m_MasterLaneRulesQuery, JobHandle.CombineDependencies(deps, Dependency));
            return deps;
        }
    }
}
