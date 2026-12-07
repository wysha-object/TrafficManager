using System.Collections.Generic;
using Colossal.Collections;
using Colossal.Entities;
using Game.Common;
using Game.Net;
using Game.Notifications;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using TrafficManager.Components;
using TrafficManager.Systems.Rendering;
using TrafficManager.Systems.UI;
using TrafficManager.Utils;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;

namespace TrafficManager.Systems.Tool
{
    public partial class RoadRuleToolSystem : ToolBaseSystem
    {
        public enum ToolState
        {
            Disabled = 0,
            EditLaneGroup = 1,
            EditLane = 2,
        }

        private UISystem m_UISystem;

        private OverlayRenderSystem m_OverlayRenderSystem;

        private bool m_Draging;

        private bool m_RemoveDrag;

        private Entity m_DragStartEdge;

        private readonly List<Entity> m_DragPath = new List<Entity>();

        private bool m_Underground;

        public ToolState State
        {
            get { return field; }
            set
            {
                if (value == field)
                {
                    return;
                }
                if (value is ToolState.Disabled)
                {
                    if (m_ToolSystem.activeTool == this)
                    {
                        m_ToolSystem.activeTool = m_DefaultToolSystem;
                    }
                }
                else
                {
                    m_ToolSystem.activeTool = this;
                }
                SelectedLaneIndices.Clear();
                field = value;
            }
        }

        public EdgeUtils.EdgeCompositionInfo? ChoosedEdgeCompositionInfo { get; private set; }

        public List<Entity> ChoosedEdgeList { get; } = new List<Entity>();

        public HashSet<int> SelectedLaneIndices { get; } = new HashSet<int>();

        public override string toolID => "RoadRule Tool";

        public override bool allowUnderground => true;

        private void UpdateDragPath(Entity end)
        {
            m_DragPath.Clear();
            if (!IsValidEntity(m_DragStartEdge))
            {
                return;
            }
            if (m_Draging)
            {
                if (!IsValidEntity(end))
                {
                    return;
                }
                if (m_RemoveDrag && !ChoosedEdgeList.Contains(end))
                {
                    return;
                }
                if (m_DragStartEdge == end)
                {
                    m_DragPath.Add(m_DragStartEdge);
                    return;
                }
            }
            else
            {
                m_DragPath.Add(m_DragStartEdge);
                return;
            }

            var startEdge = EntityManager.GetComponentData<Edge>(m_DragStartEdge);
            using var open = new NativeMinHeap<NetToolSystem.PathItem>(100, Allocator.Temp);
            open.Insert(new NetToolSystem.PathItem { m_Node = startEdge.m_Start, m_Edge = m_DragStartEdge });
            open.Insert(new NetToolSystem.PathItem { m_Node = startEdge.m_End, m_Edge = m_DragStartEdge });
            var previous = new Dictionary<(Entity node, Entity edge), ((Entity node, Entity edge) from, float cost)>
            {
                [(startEdge.m_Start, m_DragStartEdge)] = (default, 0f),
                [(startEdge.m_End, m_DragStartEdge)] = (default, 0f),
            };
            var compatibleCache = new Dictionary<Entity, bool> { [m_DragStartEdge] = true, [end] = true };

            while (open.Length != 0)
            {
                var current = open.Extract();
                var key = (node: current.m_Node, edge: current.m_Edge);
                if (key.edge == end)
                {
                    while (key.edge != m_DragStartEdge)
                    {
                        m_DragPath.Add(key.edge);
                        key = previous[key].from;
                    }
                    m_DragPath.Add(m_DragStartEdge);
                    m_DragPath.Reverse();
                    return;
                }
                if (!EntityManager.TryGetBuffer<ConnectedEdge>(key.node, true, out var connectedEdges))
                {
                    continue;
                }
                foreach (var connectedEdge in connectedEdges)
                {
                    if (
                        connectedEdge.m_Edge == key.edge
                        || !EntityManager.TryGetComponent<Edge>(connectedEdge.m_Edge, out var edge)
                        || !EntityManager.TryGetComponent<Curve>(connectedEdge.m_Edge, out var curve)
                    )
                    {
                        continue;
                    }
                    if (!compatibleCache.TryGetValue(connectedEdge.m_Edge, out bool allow))
                    {
                        allow = m_RemoveDrag ? ChoosedEdgeList.Contains(connectedEdge.m_Edge) : IsValidEntity(connectedEdge.m_Edge);
                        compatibleCache.Add(connectedEdge.m_Edge, allow);
                    }
                    if (!allow)
                    {
                        continue;
                    }

                    float cost = current.m_Cost + curve.m_Length + (connectedEdges.Length > 2 ? 10f : 0f);
                    var next = (node: edge.m_Start == key.node ? edge.m_End : edge.m_Start, connectedEdge.m_Edge);
                    if (previous.TryGetValue(next, out var existing) && cost >= existing.cost)
                    {
                        continue;
                    }

                    previous[next] = (key, cost);
                    open.Insert(
                        new NetToolSystem.PathItem
                        {
                            m_Node = next.node,
                            m_Edge = connectedEdge.m_Edge,
                            m_Cost = cost,
                        }
                    );
                }
            }
        }

        public bool IsValidEntity(Entity entity)
        {
            return EntityManager.HasComponent<Edge>(entity)
                && !EntityManager.HasComponent<Deleted>(entity)
                && !EntityManager.HasComponent<Temp>(entity)
                && EntityManager.TryGetComponent<Composition>(entity, out var composition)
                && EntityManager.TryGetComponent<RoadComposition>(composition.m_Edge, out var roadComposition)
                && EntityManager.TryGetBuffer<NetCompositionLane>(composition.m_Edge, true, out var netCompositionLanes)
                && (!ChoosedEdgeCompositionInfo.HasValue || ChoosedEdgeCompositionInfo.Value.Equals(EdgeUtils.GetEdgeCompositionInfo(roadComposition, netCompositionLanes)));
        }

        private void ToolChanged(ToolBaseSystem system)
        {
            if (system != this)
                State = ToolState.Disabled;
            else if (State == ToolState.Disabled)
                State = ToolState.EditLaneGroup;
        }

        protected override void OnStartRunning()
        {
            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
            requireUnderground = false;
        }

        protected override void OnStopRunning()
        {
            applyAction.shouldBeEnabled = false;
            secondaryApplyAction.shouldBeEnabled = false;
            cancelAction.shouldBeEnabled = false;
            m_Draging = false;
            m_SignsRenderSystem.ClearBuffer(SystemHandle);
            m_DragPath.Clear();
            ChoosedEdgeCompositionInfo = null;
            SelectedLaneIndices.Clear();
            ChoosedEdgeList.Clear();
            m_UISystem.GetRoadRuleToolEdgesBinding.Update();
            m_UISystem.GetRoadRuleToolLanesBinding.Update();
            m_UISystem.GetRoadRuleToolMasterLanesBinding.Update();
            m_UISystem.GetRoadRuleToolSlaveLanesBinding.Update();
            DrawHighlightedEdges();
        }

        public override PrefabBase GetPrefab()
        {
            return null;
        }

        public override bool TrySetPrefab(PrefabBase prefab)
        {
            return false;
        }

        public override void InitializeRaycast()
        {
            if (m_Underground)
            {
                m_ToolRaycastSystem.collisionMask = CollisionMask.Underground;
            }
            else
            {
                m_ToolRaycastSystem.collisionMask = CollisionMask.OnGround | CollisionMask.Overground;
            }
            m_ToolRaycastSystem.typeMask = TypeMask.Net;
            m_ToolRaycastSystem.raycastFlags = RaycastFlags.SubElements | RaycastFlags.Cargo | RaycastFlags.Passenger | RaycastFlags.EditorContainers;
            m_ToolRaycastSystem.netLayerMask = Layer.Road | Layer.TrainTrack | Layer.TramTrack | Layer.SubwayTrack | Layer.PublicTransportRoad | Layer.Pathway;
            m_ToolRaycastSystem.iconLayerMask = IconLayerMask.None;
            m_ToolRaycastSystem.utilityTypeMask = UtilityTypes.None;
        }

        public override void SetUnderground(bool isUnderground)
        {
            m_Underground = isUnderground;
        }

        public override void ElevationUp()
        {
            m_Underground = false;
        }

        public override void ElevationDown()
        {
            m_Underground = true;
        }

        public override void ElevationScroll()
        {
            m_Underground = !m_Underground;
        }

        protected override bool GetAllowApply()
        {
            return true;
        }

        protected override JobHandle OnUpdate(JobHandle inputDeps)
        {
            JobHandle deps = inputDeps;
            requireUnderground = m_Underground;

            applyAction.shouldBeEnabled = true;
            secondaryApplyAction.shouldBeEnabled = true;
            bool raycastFlag = GetRaycastResult(out Entity entity, out RaycastHit hit);
            if (m_Draging)
            {
                if (m_RemoveDrag ? secondaryApplyAction.WasReleasedThisFrame() : applyAction.WasReleasedThisFrame())
                {
                    m_Draging = false;
                    if (m_RemoveDrag)
                    {
                        foreach (var edge in m_DragPath)
                        {
                            ChoosedEdgeList.Remove(edge);
                        }
                    }
                    else
                    {
                        foreach (var edge in m_DragPath)
                        {
                            if (!ChoosedEdgeList.Contains(edge))
                            {
                                ChoosedEdgeList.Add(edge);
                            }
                        }
                    }
                    m_UISystem.GetRoadRuleToolEdgesBinding.Update();
                    m_UISystem.GetRoadRuleToolLanesBinding.Update();
                    m_UISystem.GetRoadRuleToolMasterLanesBinding.Update();
                    m_UISystem.GetRoadRuleToolSlaveLanesBinding.Update();
                }
            }
            else
            {
                m_DragStartEdge = entity;
                if (ChoosedEdgeList.Count == 0)
                {
                    ChoosedEdgeCompositionInfo = null;
                }
                if (IsValidEntity(entity))
                {
                    if (applyAction.WasPressedThisFrame())
                    {
                        m_Draging = true;
                        m_RemoveDrag = false;
                        if (
                            !ChoosedEdgeCompositionInfo.HasValue
                            && EntityManager.TryGetComponent<Composition>(entity, out var composition)
                            && EntityManager.TryGetComponent<RoadComposition>(composition.m_Edge, out var roadComposition)
                            && EntityManager.TryGetBuffer<NetCompositionLane>(composition.m_Edge, true, out var netCompositionLaneBuffer)
                        )
                        {
                            ChoosedEdgeCompositionInfo = EdgeUtils.GetEdgeCompositionInfo(roadComposition, netCompositionLaneBuffer);
                        }
                    }
                    else if (ChoosedEdgeList.Count > 0 && ChoosedEdgeList.Contains(entity) && secondaryApplyAction.WasPressedThisFrame())
                    {
                        m_Draging = true;
                        m_RemoveDrag = true;
                    }
                }
            }
            UpdateDragPath(entity);

            if (ChoosedEdgeList.Count == 0)
            {
                SelectedLaneIndices.Clear();
            }

            UpdateTooltips(entity);
            DrawHighlightedEdges();
            JobHandle drawRuleSignDeps = ScheduleDrawRuleSignJob(new JobHandle());
            JobHandle overlayBufferDeps = new JobHandle();
            if (ChoosedEdgeList.Count > 0 && (ChoosedEdgeCompositionInfo is EdgeUtils.EdgeCompositionInfo edgeCompositionInfo))
            {
                var overlayBuffer = m_OverlayRenderSystem.GetBuffer(out overlayBufferDeps);
                overlayBufferDeps = ScheduleDrawSelectedLaneJob(overlayBufferDeps, ChoosedEdgeList, edgeCompositionInfo, SelectedLaneIndices, overlayBuffer);
                m_OverlayRenderSystem.AddBufferWriter(overlayBufferDeps);
            }
            deps = JobHandle.CombineDependencies(deps, drawRuleSignDeps, overlayBufferDeps);
            return deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_SignsRenderSystem = World.GetOrCreateSystemManaged<SignsRenderSystem>();
            m_UISystem = World.GetOrCreateSystemManaged<UISystem>();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_ToolSystem.EventToolChanged += ToolChanged;
            CreateTooltips();
        }

        protected override void OnDestroy()
        {
            m_ToolSystem.EventToolChanged -= ToolChanged;
            base.OnDestroy();
        }
    }
}
