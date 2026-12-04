using System.Collections.Generic;
using System.IO;
using Game;
using Game.Notifications;
using Game.Prefabs;
using Unity.Collections;
using Unity.Entities;
using UnityEngine;

namespace TrafficManager.Systems.Rendering
{
    public partial class IconRenderSystem : GameSystemBase
    {
        public enum Icon : uint
        {
            TrafficLight = 0,

            TrafficLightWrench = 1,

            TrafficLightLinked = 2,
        }

        private struct IconItem
        {
            public Entity m_Owner;
            public Icon m_Icon;
        }

        private struct IconInfo
        {
            public string m_URI;
            public string m_Name;
            public IconClusterLayer m_ClusterLayer;
        }

        public const int ICON_WIDTH = 128;

        public const int ICON_HIGHT = 128;

        private PrefabSystem m_PrefabSystem;

        private IconCommandSystem m_IconCommandSystem;

        private Dictionary<Icon, IconInfo> m_IconInfoMap;

        private Dictionary<Icon, NotificationIconPrefab> m_IconPrefabMap;

        private List<IconItem> m_IconItemList;

        private List<IconItem> m_prevIconItemList;

        public void DrawIcon(Entity owner, Icon icon)
        {
            m_IconItemList.Add(new IconItem { m_Owner = owner, m_Icon = icon });
        }

        private void CreateIcons()
        {
            foreach (var kvp in m_IconInfoMap)
            {
                var iconTexture = new Texture2D(ICON_WIDTH, ICON_HIGHT);
                using Stream imageStream = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(kvp.Value.m_URI);
                if (imageStream != null)
                {
                    byte[] image = new byte[imageStream.Length];
                    imageStream.Read(image, 0, image.Length);
                    ImageConversion.LoadImage(iconTexture, image);
                    iconTexture.Compress(highQuality: true);
                }
                else
                {
                    Mod.s_Log.Error($"{kvp.Value.m_URI} does not exist.");
                }
                var icon = ScriptableObject.CreateInstance<NotificationIconPrefab>();
                icon.name = kvp.Value.m_Name;
                icon.m_Icon = iconTexture;
                icon.m_EnabledByDefault = true;
                m_PrefabSystem.AddPrefab(icon);
                m_IconPrefabMap[kvp.Key] = icon;
            }
        }

        protected override void OnCreate()
        {
            base.OnCreate();

            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_IconCommandSystem = World.GetOrCreateSystemManaged<IconCommandSystem>();
            m_IconInfoMap = new Dictionary<Icon, IconInfo>();
            m_IconPrefabMap = new Dictionary<Icon, NotificationIconPrefab>();
            m_IconItemList = new List<IconItem>();
            m_prevIconItemList = new List<IconItem>();

            m_IconInfoMap[Icon.TrafficLight] = new IconInfo
            {
                m_URI = "TrafficManager.Resources.Textures.Icons.TrafficLight.png",
                m_Name = $"{nameof(TrafficManager)}.TrafficLight",
                m_ClusterLayer = IconClusterLayer.Marker,
            };
            m_IconInfoMap[Icon.TrafficLightWrench] = new IconInfo
            {
                m_URI = "TrafficManager.Resources.Textures.Icons.TrafficLightWrench.png",
                m_Name = $"{nameof(TrafficManager)}.TrafficLightWrench",
                m_ClusterLayer = IconClusterLayer.Marker,
            };
            m_IconInfoMap[Icon.TrafficLightLinked] = new IconInfo
            {
                m_URI = "TrafficManager.Resources.Textures.Icons.TrafficLightLinked.png",
                m_Name = $"{nameof(TrafficManager)}.TrafficLightLinked",
                m_ClusterLayer = IconClusterLayer.Marker,
            };

            CreateIcons();
        }

        protected override void OnUpdate()
        {
            var iconCommandBuffer = m_IconCommandSystem.CreateCommandBuffer();
            foreach (var iconItem in m_prevIconItemList)
            {
                if (m_IconPrefabMap.TryGetValue(iconItem.m_Icon, out var prefab) && m_PrefabSystem.TryGetEntity(prefab, out var prefabEntity) && !m_IconItemList.Contains(iconItem))
                {
                    iconCommandBuffer.Remove(iconItem.m_Owner, prefabEntity);
                }
            }
            foreach (var iconItem in m_IconItemList)
            {
                if (
                    m_IconPrefabMap.TryGetValue(iconItem.m_Icon, out var prefab)
                    && m_PrefabSystem.TryGetEntity(prefab, out var prefabEntity)
                    && m_IconInfoMap.TryGetValue(iconItem.m_Icon, out var iconInfo)
                )
                {
                    iconCommandBuffer.Add(iconItem.m_Owner, prefabEntity, clusterLayer: iconInfo.m_ClusterLayer);
                }
            }
            m_prevIconItemList.Clear();
            m_prevIconItemList.AddRange(m_IconItemList);
            m_IconItemList.Clear();
        }
    }
}
