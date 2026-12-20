using Colossal.Mathematics;
using Game.Common;
using Game.Net;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Systems.Rendering;
using Unity.Burst;
using Unity.Burst.Intrinsics;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Sign = TrafficManager.Systems.Rendering.SignsRenderSystem.Sign;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem
    {
        private SignsRenderSystem m_SignsRenderSystem;

        [BurstCompile]
        public partial struct DrawRuleSignJob : IJobChunk
        {
            [ReadOnly]
            public ComponentTypeHandle<Curve> m_Curves;

            [ReadOnly]
            public ComponentTypeHandle<LaneRules> m_Lanes;

            [ReadOnly]
            public ComponentTypeHandle<MasterLaneRules> m_MasterLanes;

            [ReadOnly]
            public ComponentTypeHandle<SlaveLaneRules> m_SlaveLanes;

            public ToolState m_Mode;
            public SignsRenderSystem.Buffer m_SignBuffer;

            public void Execute(in ArchetypeChunk chunk, int unfilteredChunkIndex, bool useEnabledMask, in v128 chunkEnabledMask)
            {
                uint version = m_SignBuffer.CacheVersion;
                bool changed =
                    !m_SignBuffer.HasBatch(chunk.SequenceNumber)
                    || chunk.DidOrderChange(version)
                    || chunk.DidChange(ref m_Curves, version)
                    || chunk.DidChange(ref m_Lanes, version)
                    || chunk.DidChange(ref m_MasterLanes, version)
                    || chunk.DidChange(ref m_SlaveLanes, version);
                if (!changed)
                {
                    m_SignBuffer.ReuseBatch(unfilteredChunkIndex, chunk.SequenceNumber);
                    return;
                }

                m_SignBuffer.BeginBatch(unfilteredChunkIndex, chunk.SequenceNumber);
                var curveData = chunk.GetNativeArray(ref m_Curves);
                var laneData = chunk.GetNativeArray(ref m_Lanes);
                var masterData = chunk.GetNativeArray(ref m_MasterLanes);
                var slaveData = chunk.GetNativeArray(ref m_SlaveLanes);
                var lanes = new ChunkEntityEnumerator(useEnabledMask, chunkEnabledMask, chunk.Count);
                while (lanes.NextEntityIndex(out int lane))
                {
                    FixedList32Bytes<Sign> signs = default;
                    if (laneData.Length != 0)
                    {
                        signs.Add(
                            (laneData[lane].m_SpeedLimit * 1.8f) switch
                            {
                                <= 35f => Sign.InfoSignSpeedLimit30,
                                <= 45f => Sign.InfoSignSpeedLimit40,
                                <= 55f => Sign.InfoSignSpeedLimit50,
                                <= 70f => Sign.InfoSignSpeedLimit60,
                                <= 90f => Sign.InfoSignSpeedLimit80,
                                <= 110f => Sign.InfoSignSpeedLimit100,
                                <= 160f => Sign.InfoSignSpeedLimit120,
                                _ => Sign.InfoSignSpeedLimit200,
                            }
                        );
                    }

                    int emergency = 0,
                        service = 0,
                        publicTransport = 0,
                        privateTransport = 0,
                        bicycle = 0;
                    if (m_Mode == ToolState.EditLaneGroup && masterData.Length != 0)
                    {
                        var r = masterData[lane].m_VehicleRules;
                        emergency = MergeVehicleRuleOptions((int)r.m_Ambulance.m_Option, MergeVehicleRuleOptions((int)r.m_FireTruck.m_Option, (int)r.m_Police.m_Option));
                        service = MergeVehicleRuleOptions(MergeVehicleRuleOptions((int)r.m_GarbageTruck.m_Option, (int)r.m_Hearse.m_Option), MergeVehicleRuleOptions((int)r.m_Maintenance.m_Option, (int)r.m_PostVan.m_Option));
                        publicTransport = MergeVehicleRuleOptions((int)r.m_PublicTransport.m_Option, (int)r.m_Taxi.m_Option);
                        privateTransport = MergeVehicleRuleOptions((int)r.m_PersonalCar.m_Option, (int)r.m_DeliveryTruck.m_Option);
                        bicycle = (int)r.m_Bicycle.m_Option;
                    }
                    else if (m_Mode == ToolState.EditLane && slaveData.Length != 0)
                    {
                        var rules = slaveData[lane];
                        if ((rules.m_Options & SlaveLaneRules.Options.KeepInLane) != 0)
                        {
                            signs.Add(Sign.InfoSignKeepInLane);
                        }
                        var r = rules.m_VehicleRules;
                        emergency = MergeVehicleRuleOptions((int)r.m_Ambulance.m_Option, MergeVehicleRuleOptions((int)r.m_FireTruck.m_Option, (int)r.m_Police.m_Option));
                        service = MergeVehicleRuleOptions(MergeVehicleRuleOptions((int)r.m_GarbageTruck.m_Option, (int)r.m_Hearse.m_Option), MergeVehicleRuleOptions((int)r.m_Maintenance.m_Option, (int)r.m_PostVan.m_Option));
                        publicTransport = MergeVehicleRuleOptions((int)r.m_PublicTransport.m_Option, (int)r.m_Taxi.m_Option);
                        privateTransport = MergeVehicleRuleOptions((int)r.m_PersonalCar.m_Option, (int)r.m_DeliveryTruck.m_Option);
                        bicycle = (int)r.m_Bicycle.m_Option;
                    }
                    AddVehicleRuleSign(ref signs, emergency, Sign.InfoSignEmergencyPrefer, Sign.InfoSignEmergencyForbidden, Sign.InfoSignEmergencyDisallow, Sign.InfoSignEmergencyUnknown);
                    AddVehicleRuleSign(ref signs, service, Sign.InfoSignServicePrefer, Sign.InfoSignServiceForbidden, Sign.InfoSignServiceDisallow, Sign.InfoSignServiceUnknown);
                    AddVehicleRuleSign(ref signs, publicTransport, Sign.InfoSignPublicPrefer, Sign.InfoSignPublicForbidden, Sign.InfoSignPublicDisallow, Sign.InfoSignPublicUnknown);
                    AddVehicleRuleSign(ref signs, privateTransport, Sign.InfoSignPrivatePrefer, Sign.InfoSignPrivateForbidden, Sign.InfoSignPrivateDisallow, Sign.InfoSignPrivateUnknown);
                    AddVehicleRuleSign(ref signs, bicycle, Sign.InfoSignBicyclePrefer, Sign.InfoSignBicycleForbidden, Sign.InfoSignBicycleDisallow, Sign.InfoSignBicycleUnknown);
                    if (signs.Length != 0)
                    {
                        float3 anchor = MathUtils.Position(curveData[lane].m_Bezier, 0.5f) + new float3(0f, 1.5f, 0f);
                        m_SignBuffer.DrawSigns(anchor, signs);
                    }
                }
                m_SignBuffer.EndBatch();
            }

            private static int MergeVehicleRuleOptions(int first, int second)
            {
                return first == second ? first : -1;
            }

            private void AddVehicleRuleSign(ref FixedList32Bytes<Sign> signs, int option, Sign prefer, Sign forbidden, Sign disallow, Sign unknown)
            {
                if (option == -1)
                {
                    signs.Add(unknown);
                    return;
                }

                if (m_Mode == ToolState.EditLaneGroup)
                {
                    switch ((MasterLaneRules.Rule.Option)option)
                    {
                        case MasterLaneRules.Rule.Option.Prefer:
                            signs.Add(prefer);
                            break;
                        case MasterLaneRules.Rule.Option.Forbidden:
                            signs.Add(forbidden);
                            break;
                        case MasterLaneRules.Rule.Option.Disallow:
                            signs.Add(disallow);
                            break;
                    }
                }
                else if (m_Mode == ToolState.EditLane)
                {
                    switch ((SlaveLaneRules.Rule.Option)option)
                    {
                        case SlaveLaneRules.Rule.Option.Prefer:
                            signs.Add(prefer);
                            break;
                        case SlaveLaneRules.Rule.Option.Forbidden:
                            signs.Add(forbidden);
                            break;
                        case SlaveLaneRules.Rule.Option.Disallow:
                            signs.Add(disallow);
                            break;
                    }
                }
            }
        }

        private JobHandle ScheduleDrawRuleSignJob(in JobHandle dependsOn)
        {
            JobHandle deps = dependsOn;
            if (!m_SignsRenderSystem.Enabled)
                return deps;
            var query =
                State == ToolState.EditLane
                    ? SystemAPI.QueryBuilder().WithAll<Curve, SlaveLane>().WithAny<LaneRules, SlaveLaneRules>().WithNone<Deleted, Temp>().Build()
                    : SystemAPI.QueryBuilder().WithAll<Curve>().WithAny<LaneRules, MasterLaneRules>().WithNone<SlaveLane, Deleted, Temp>().Build();
            int chunkCount = query.CalculateChunkCountWithoutFiltering();
            if (chunkCount == 0)
            {
                m_SignsRenderSystem.ClearBuffer(SystemHandle);
                return deps;
            }

            var buffer = m_SignsRenderSystem.GetBuffer(SystemHandle, chunkCount, (int)State, GlobalSystemVersion, out var bufferDeps);
            deps = new DrawRuleSignJob
            {
                m_Curves = SystemAPI.GetComponentTypeHandle<Curve>(true),
                m_Lanes = SystemAPI.GetComponentTypeHandle<LaneRules>(true),
                m_MasterLanes = SystemAPI.GetComponentTypeHandle<MasterLaneRules>(true),
                m_SlaveLanes = SystemAPI.GetComponentTypeHandle<SlaveLaneRules>(true),
                m_Mode = State,
                m_SignBuffer = buffer,
            }.ScheduleParallel(query, JobHandle.CombineDependencies(deps, Dependency, bufferDeps));
            m_SignsRenderSystem.AddBufferWriter(deps);
            return deps;
        }
    }
}
