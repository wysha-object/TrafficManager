using System.Linq;
using Colossal.Entities;
using Game.Common;
using Game.Net;
using Game.Notifications;
using Game.Prefabs;
using Game.Rendering;
using Game.Tools;
using Game.UI;
using TrafficManager.Components;
using TrafficManager.Systems.Rendering;
using TrafficManager.Systems.UI;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using UnityEngine;

namespace TrafficManager.Systems.Tool
{
    public partial class TrafficLightToolSystem : ToolBaseSystem
    {
        public enum ToolState
        {
            Disabled = 0,
            ChooseGroup = 1,
            AddMember = 2,
            RemoveMember = 3,
            Editing = 4,
        }

        private OverlayRenderSystem m_OverlayRenderSystem;
        private IconRenderSystem m_IconRenderSystem;
        private NameSystem m_NameSystem;
        private UISystem m_UISystem;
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
                field = value;
            }
        }

        public Entity SelectedGroupEntity { get; private set; }

        public int SelectedPhaseIndex { get; set; } = -1;

        public override string toolID => "TrafficLight Tool";

        public override bool allowUnderground => true;

        private void AddTrafficLightMember(Entity entity)
        {
            if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(SelectedGroupEntity, false, out var trafficLightsMemberRefs))
            {
                trafficLightsMemberRefs.Add(new TrafficLightMemberRef { m_TrafficLightMember = entity });
                EntityManager.AddComponentData(entity, new TrafficLightMember { m_TrafficLightGroup = SelectedGroupEntity });
                EntityManager.AddComponentData(entity, new Updated());
                State = ToolState.ChooseGroup;
                m_UISystem.GetTrafficLightToolEdgesBinding.Update();
                m_UISystem.GetTrafficLightToolLanesBinding.Update();
            }
        }

        private void RemoveTrafficLightMember(Entity entity)
        {
            if (EntityManager.TryGetComponent<TrafficLightMember>(entity, out var trafficLightMember))
            {
                if (EntityManager.TryGetBuffer<TrafficLightMemberRef>(trafficLightMember.m_TrafficLightGroup, false, out var trafficLightsMemberRefs))
                {
                    for (int i = 0; i < trafficLightsMemberRefs.Length; i++)
                    {
                        var item = trafficLightsMemberRefs[i];
                        if (item.m_TrafficLightMember == entity)
                        {
                            trafficLightsMemberRefs.RemoveAt(i);
                            break;
                        }
                    }
                    if (trafficLightsMemberRefs.Length == 0)
                    {
                        SelectedGroupEntity = Entity.Null;
                        SelectedPhaseIndex = -1;
                        EntityManager.DestroyEntity(trafficLightMember.m_TrafficLightGroup);
                    }
                }
                EntityManager.RemoveComponent<TrafficLightMember>(entity);
                State = ToolState.ChooseGroup;
            }
            EntityManager.AddComponentData(entity, new Updated());
            m_UISystem.GetTrafficLightToolEdgesBinding.Update();
            m_UISystem.GetTrafficLightToolLanesBinding.Update();
        }

        private void ChooseTrafficLightGroupEntity(Entity entity)
        {
            Entity groupEntity = Entity.Null;
            if (entity != Entity.Null)
            {
                if (EntityManager.TryGetComponent(entity, out TrafficLightMember trafficLightMember) && trafficLightMember.m_TrafficLightGroup != Entity.Null)
                {
                    groupEntity = trafficLightMember.m_TrafficLightGroup;
                }
                else
                {
                    groupEntity = EntityManager.CreateEntity();
                    EntityManager.AddComponentData(groupEntity, new TrafficLightGroup());
                    DynamicBuffer<TrafficLightMemberRef> memberRefs = EntityManager.AddBuffer<TrafficLightMemberRef>(groupEntity);
                    memberRefs.Add(new TrafficLightMemberRef { m_TrafficLightMember = entity });
                    EntityManager.AddComponentData(entity, new TrafficLightMember { m_TrafficLightGroup = groupEntity });
                    EntityManager.AddComponent<Updated>(entity);
                }
            }

            if (
                SelectedGroupEntity != Entity.Null
                && EntityManager.TryGetComponent(SelectedGroupEntity, out TrafficLightGroup trafficLightGroup)
                && trafficLightGroup.m_ManualSignalGroup != 0
            )
            {
                trafficLightGroup.m_ManualSignalGroup = 0;
                EntityManager.SetComponentData(SelectedGroupEntity, trafficLightGroup);
            }

            if (groupEntity == Entity.Null || SelectedGroupEntity != groupEntity)
            {
                SelectedPhaseIndex = -1;
            }

            SelectedGroupEntity = groupEntity;
            m_UISystem.GetTrafficLightToolEdgesBinding?.Update();
            m_UISystem.GetTrafficLightToolLanesBinding?.Update();
        }

        private bool IsValidEntity(Entity entity)
        {
            if (new[] { ToolState.Editing, ToolState.Disabled }.Contains(State))
            {
                return false;
            }

            if (entity == Entity.Null)
            {
                return false;
            }

            if (EntityManager.TryGetComponent<TrafficLights>(entity, out var trafficLights))
            {
                if ((trafficLights.m_Flags & TrafficLightFlags.MoveableBridge) != 0)
                {
                    return false;
                }
            }
            else
            {
                return false;
            }

            switch (State)
            {
                case ToolState.ChooseGroup:
                    return true;
                case ToolState.AddMember:
                    if (EntityManager.HasComponent<TrafficLightMember>(entity))
                    {
                        return false;
                    }
                    return true;
                case ToolState.RemoveMember:
                    if (EntityManager.TryGetComponent<TrafficLightMember>(entity, out var trafficLightMember))
                    {
                        if (trafficLightMember.m_TrafficLightGroup != SelectedGroupEntity)
                        {
                            return false;
                        }
                    }
                    else
                    {
                        return false;
                    }
                    return true;
                case ToolState.Editing:
                case ToolState.Disabled:
                    return false;
            }
            return false;
        }

        private void ToolChanged(ToolBaseSystem system)
        {
            if (system == this)
            {
                if (State == ToolState.Disabled)
                {
                    State = ToolState.ChooseGroup;
                }
            }
            else
            {
                State = ToolState.Disabled;
            }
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
            ChooseTrafficLightGroupEntity(Entity.Null);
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

            applyAction.shouldBeEnabled = State != ToolState.Editing;
            secondaryApplyAction.shouldBeEnabled = State != ToolState.Editing;
            bool raycastFlag = GetRaycastResult(out Entity entity, out RaycastHit hit);
            if (State != ToolState.Editing)
            {
                if (secondaryApplyAction.WasReleasedThisFrame())
                {
                    if (IsValidEntity(entity))
                    {
                        if (State == ToolState.RemoveMember)
                        {
                            RemoveTrafficLightMember(entity);
                        }
                    }
                }
                else if (applyAction.WasReleasedThisFrame())
                {
                    if (IsValidEntity(entity))
                    {
                        switch (State)
                        {
                            case ToolState.AddMember:
                                AddTrafficLightMember(entity);
                                break;
                            case ToolState.ChooseGroup:
                                ChooseTrafficLightGroupEntity(entity);
                                break;
                        }
                    }
                }

                if (IsValidEntity(entity))
                {
                    if (
                        State == ToolState.ChooseGroup
                        && EntityManager.TryGetComponent<TrafficLightMember>(entity, out var trafficLightMember)
                        && EntityManager.TryGetBuffer<TrafficLightMemberRef>(trafficLightMember.m_TrafficLightGroup, true, out var trafficLightsMemberRefBuffer)
                    )
                    {
                        foreach (var item in trafficLightsMemberRefBuffer)
                        {
                            DrawNodeOutline(item.m_TrafficLightMember, Color.white, 1.0f, 0.0f);
                        }
                    }
                    else
                    {
                        DrawNodeOutline(entity, Color.white, 1.0f, 0.0f);
                    }
                }
            }
            DrawIcons();
            DrawGizmo();
            DrawNames();
            UpdateTooltips(entity);
            return deps;
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_OverlayRenderSystem = World.GetOrCreateSystemManaged<OverlayRenderSystem>();
            m_IconRenderSystem = World.GetOrCreateSystemManaged<IconRenderSystem>();
            m_NameSystem = World.GetOrCreateSystemManaged<NameSystem>();
            m_UISystem = World.GetOrCreateSystemManaged<UISystem>();
            m_ToolSystem.EventToolChanged += ToolChanged;
            CreateTooltips();
        }
    }
}
