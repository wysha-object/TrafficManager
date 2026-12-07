using Colossal.Serialization.Entities;
using Game;
using Game.Common;
using Game.Net;
using Game.Tools;
using TrafficManager.Components;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Pathfind
{
    public partial class MasterLaneRulesModifiedSystem : GameSystemBase
    {
        public EntityQuery m_UpdatedCarLaneQuery;

        public EntityQuery m_MasterLaneRulesQuery;

        private JobHandle m_MasterLaneRulesMapReadDependency;

        private JobHandle m_MasterLaneRulesMapWriteDependency;

        private NativeParallelHashMap<Entity, MasterLaneRules> m_MasterLaneRulesMap;

        private bool m_Loaded;

        public NativeParallelHashMap<Entity, MasterLaneRules>.ReadOnly GetMasterLaneRulesMap()
        {
            m_MasterLaneRulesMapWriteDependency.Complete();
            return m_MasterLaneRulesMap.AsReadOnly();
        }

        public void AddDependency(JobHandle jobHandle)
        {
            m_MasterLaneRulesMapReadDependency = JobHandle.CombineDependencies(m_MasterLaneRulesMapReadDependency, jobHandle);
        }

        protected override void OnGameLoaded(Context serializationContext)
        {
            m_Loaded = true;
        }

        protected override void OnUpdate()
        {
            JobHandle deps = Dependency;
            if (m_Loaded || m_UpdatedCarLaneQuery.CalculateEntityCount() > 0)
            {
                m_Loaded = false;

                m_MasterLaneRulesMapReadDependency.Complete();
                m_MasterLaneRulesMapWriteDependency.Complete();
                m_MasterLaneRulesMap.Dispose();
                m_MasterLaneRulesMap = new NativeParallelHashMap<Entity, MasterLaneRules>(m_MasterLaneRulesQuery.CalculateEntityCount(), Allocator.Persistent);
                m_MasterLaneRulesMapWriteDependency = ScheduleMasterLaneRulesMapGenerateJob(new JobHandle(), m_MasterLaneRulesMap);
                deps = JobHandle.CombineDependencies(deps, m_MasterLaneRulesMapWriteDependency);
            }
            Dependency = deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_UpdatedCarLaneQuery = GetEntityQuery(
                new EntityQueryDesc
                {
                    All = [ComponentType.ReadOnly<CarLane>()],
                    Any = [ComponentType.ReadOnly<Created>(), ComponentType.ReadOnly<Updated>(), ComponentType.ReadOnly<Deleted>()],
                    None = [ComponentType.ReadOnly<Temp>()],
                }
            );
            m_MasterLaneRulesQuery = GetEntityQuery(
                new EntityQueryDesc { All = [ComponentType.ReadOnly<MasterLaneRules>()], None = [ComponentType.ReadOnly<Deleted>(), ComponentType.ReadOnly<Temp>()] }
            );

            m_MasterLaneRulesMap = new NativeParallelHashMap<Entity, MasterLaneRules>(0, Allocator.Persistent);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();

            m_MasterLaneRulesMapReadDependency.Complete();
            m_MasterLaneRulesMapWriteDependency.Complete();
            m_MasterLaneRulesMap.Dispose();
        }
    }
}
