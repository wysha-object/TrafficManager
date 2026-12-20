using System;
using System.Collections.Generic;
using System.IO;
using Game;
using Game.Notifications;
using Game.Prefabs;
using Game.Rendering;
using Unity.Collections;
using Unity.Collections.LowLevel.Unsafe;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace TrafficManager.Systems.Rendering
{
    public partial class SignsRenderSystem : GameSystemBase
    {
        public enum Sign
        {
            InfoSignSpeedLimit30,
            InfoSignSpeedLimit40,
            InfoSignSpeedLimit50,
            InfoSignSpeedLimit60,
            InfoSignSpeedLimit80,
            InfoSignSpeedLimit100,
            InfoSignSpeedLimit120,
            InfoSignSpeedLimit200,
            InfoSignEmergencyPrefer,
            InfoSignEmergencyForbidden,
            InfoSignEmergencyDisallow,
            InfoSignEmergencyUnknown,
            InfoSignServicePrefer,
            InfoSignServiceForbidden,
            InfoSignServiceDisallow,
            InfoSignServiceUnknown,
            InfoSignPublicPrefer,
            InfoSignPublicForbidden,
            InfoSignPublicDisallow,
            InfoSignPublicUnknown,
            InfoSignPrivatePrefer,
            InfoSignPrivateForbidden,
            InfoSignPrivateDisallow,
            InfoSignPrivateUnknown,
            InfoSignBicyclePrefer,
            InfoSignBicycleForbidden,
            InfoSignBicycleDisallow,
            InfoSignBicycleUnknown,
            InfoSignKeepInLane,
        }

        private struct BatchHeader
        {
            public ulong m_Key;
            public bool m_Reuse;
        }

        private struct BatchBounds
        {
            public float3 m_Min;
            public float3 m_Max;
            public int m_MaxRow;
        }

        private struct SignItem
        {
            public float3 m_Anchor;
            public int m_Row;
            public Sign m_Sign;
        }

        public struct Buffer
        {
            private NativeStream.Writer m_Writer;
            private NativeParallelHashSet<ulong>.ReadOnly m_CachedBatches;
            private BatchBounds m_Bounds;
            private readonly bool m_CanReuse;
            public uint CacheVersion { get; }

            internal Buffer(NativeStream.Writer writer, NativeParallelHashSet<ulong>.ReadOnly cachedBatches, uint cacheVersion, bool canReuse)
            {
                m_Writer = writer;
                m_CachedBatches = cachedBatches;
                m_Bounds = default;
                m_CanReuse = canReuse;
                CacheVersion = cacheVersion;
            }

            public readonly bool HasBatch(ulong key) => m_CanReuse && m_CachedBatches.Contains(key);

            public void ReuseBatch(int index, ulong key)
            {
                m_Writer.BeginForEachIndex(index);
                m_Writer.Write(new BatchHeader { m_Key = key, m_Reuse = true });
                m_Writer.EndForEachIndex();
            }

            public void BeginBatch(int index, ulong key)
            {
                m_Writer.BeginForEachIndex(index);
                m_Writer.Write(new BatchHeader { m_Key = key });
                m_Bounds = new BatchBounds { m_MaxRow = -1 };
            }

            public void DrawSigns(float3 anchor, in FixedList32Bytes<Sign> signs)
            {
                int maxRow = signs.Length - 1;
                if (maxRow < 0)
                    return;
                if (m_Bounds.m_MaxRow < 0)
                {
                    m_Bounds.m_Min = anchor;
                    m_Bounds.m_Max = anchor;
                }
                else
                {
                    m_Bounds.m_Min = math.min(m_Bounds.m_Min, anchor);
                    m_Bounds.m_Max = math.max(m_Bounds.m_Max, anchor);
                }
                m_Bounds.m_MaxRow = math.max(m_Bounds.m_MaxRow, maxRow);
                for (int i = 0; i <= maxRow; i++)
                {
                    m_Writer.Write(
                        new SignItem
                        {
                            m_Anchor = anchor,
                            m_Row = maxRow - i,
                            m_Sign = signs[i],
                        }
                    );
                }
            }

            public void EndBatch()
            {
                m_Writer.Write(m_Bounds);
                m_Writer.EndForEachIndex();
            }
        }

        private sealed class SignBatch
        {
            public readonly List<SignItem> m_Items = new();
            public Bounds m_Bounds;
            public int m_MaxRow;
        }

        private sealed class BufferData
        {
            public Dictionary<ulong, SignBatch> m_Batches = new();
            public Dictionary<ulong, SignBatch> m_NextBatches = new();
            public readonly List<SignBatch> m_VisibleBatches = new();
            public NativeParallelHashSet<ulong> m_CachedBatches = new(0, Allocator.Persistent);
            public NativeStream m_Pending;
            public int m_CacheMode;
            public int m_PendingMode;
            public uint m_CacheVersion;
            public uint m_PendingVersion;
        }

        private const float SignHeight = 3f;
        private const float RowStep = 3.5f;
        private const int TextureSize = 128;
        private static readonly int s_InstanceBufferId = Shader.PropertyToID("instanceBuffer");
        private static readonly ProfilerMarker s_WaitForSignJobs = new("TrafficManager.Signs.WaitForJobs");
        private static readonly ProfilerMarker s_ReadSignBuffers = new("TrafficManager.Signs.ReadBuffers");
        private static readonly ProfilerMarker s_RenderSigns = new("TrafficManager.Signs.Render");
        private RenderingSystem m_Rendering;
        private PrefabSystem m_PrefabSystem;
        private EntityQuery m_IconConfiguration;
        private readonly Dictionary<SystemHandle, BufferData> m_Buffers = new();
        private JobHandle m_BufferWriters;
        private bool m_HasBatches;
        private readonly Plane[] m_Planes = new Plane[6];
        private Material m_Material;
        private Texture2DArray m_Textures;
        private Mesh m_Mesh;
        private bool[] m_LoadedSigns;
        private readonly List<NotificationIconBufferSystem.InstanceData> m_Instances = new();
        private readonly Dictionary<Camera, CameraBuffer> m_CameraBuffers = new();
        private readonly List<Camera> m_DestroyedCameras = new();

        private sealed class CameraBuffer
        {
            public ComputeBuffer m_Instances;
            public readonly ComputeBuffer m_Args = new(1, 5 * sizeof(uint), ComputeBufferType.IndirectArguments);
            public readonly uint[] m_DrawArgs = { 6, 0, 0, 0, 0 };
            public readonly MaterialPropertyBlock m_Properties = new();

            public void Dispose()
            {
                m_Instances?.Release();
                m_Args.Release();
            }
        }

        // Each submission replaces the source's previous one. Write each index at most once
        // and register the scheduled job with AddBufferWriter before requesting another buffer.
        public Buffer GetBuffer(SystemHandle source, int batchCount, int mode, uint version, out JobHandle dependencies)
        {
            if (!m_Buffers.TryGetValue(source, out var data))
            {
                data = new BufferData();
                m_Buffers.Add(source, data);
            }
            if (data.m_Pending.IsCreated)
            {
                m_BufferWriters = data.m_Pending.Dispose(m_BufferWriters);
            }
            data.m_Pending = new NativeStream(batchCount, Allocator.Persistent);
            data.m_PendingMode = mode;
            data.m_PendingVersion = version;
            dependencies = m_BufferWriters;
            // Only reuse batches that the renderer has already consumed.
            return new Buffer(data.m_Pending.AsWriter(), data.m_CachedBatches.AsReadOnly(), data.m_CacheVersion, mode == data.m_CacheMode);
        }

        public void AddBufferWriter(JobHandle handle)
        {
            m_BufferWriters = JobHandle.CombineDependencies(m_BufferWriters, handle);
        }

        public void ClearBuffer(SystemHandle source)
        {
            if (!m_Buffers.TryGetValue(source, out var data))
                return;
            if (data.m_Pending.IsCreated)
            {
                m_BufferWriters = data.m_Pending.Dispose(m_BufferWriters);
            }
            m_BufferWriters = data.m_CachedBatches.Dispose(m_BufferWriters);
            m_Buffers.Remove(source);
        }

        private void ReadBuffers()
        {
            using (s_WaitForSignJobs.Auto())
                m_BufferWriters.Complete();
            using var sample = s_ReadSignBuffers.Auto();
            m_BufferWriters = default;
            m_HasBatches = false;
            foreach (var data in m_Buffers.Values)
            {
                if (data.m_Pending.IsCreated)
                {
                    var reader = data.m_Pending.AsReader();
                    data.m_CachedBatches.Clear();
                    data.m_CachedBatches.Capacity = math.max(data.m_CachedBatches.Capacity, data.m_Pending.ForEachCount);
                    data.m_VisibleBatches.Clear();
                    for (int i = 0; i < data.m_Pending.ForEachCount; i++)
                    {
                        if (reader.BeginForEachIndex(i) > 0)
                        {
                            var header = reader.Read<BatchHeader>();
                            SignBatch batch;
                            if (header.m_Reuse)
                            {
                                batch = data.m_Batches[header.m_Key];
                            }
                            else
                            {
                                if (!data.m_Batches.TryGetValue(header.m_Key, out batch))
                                {
                                    batch = new SignBatch();
                                }
                                batch.m_Items.Clear();
                                // The last entry contains the bounds of the whole batch.
                                while (reader.RemainingItemCount > 1)
                                {
                                    batch.m_Items.Add(reader.Read<SignItem>());
                                }
                                var bounds = reader.Read<BatchBounds>();
                                batch.m_Bounds.SetMinMax(bounds.m_Min, bounds.m_Max);
                                batch.m_MaxRow = bounds.m_MaxRow;
                            }
                            data.m_NextBatches.Add(header.m_Key, batch);
                            data.m_CachedBatches.Add(header.m_Key);
                            if (batch.m_Items.Count != 0)
                            {
                                data.m_VisibleBatches.Add(batch);
                            }
                        }
                        reader.EndForEachIndex();
                    }
                    (data.m_Batches, data.m_NextBatches) = (data.m_NextBatches, data.m_Batches);
                    data.m_NextBatches.Clear();
                    data.m_CacheMode = data.m_PendingMode;
                    data.m_CacheVersion = data.m_PendingVersion;
                    data.m_Pending.Dispose();
                    data.m_Pending = default;
                }
                m_HasBatches |= data.m_VisibleBatches.Count != 0;
            }
        }

        private void Render(ScriptableRenderContext context, List<Camera> cameras)
        {
            foreach (var camera in m_CameraBuffers.Keys)
                if (camera == null)
                    m_DestroyedCameras.Add(camera);
            foreach (var camera in m_DestroyedCameras)
            {
                m_CameraBuffers[camera].Dispose();
                m_CameraBuffers.Remove(camera);
            }
            m_DestroyedCameras.Clear();

            if (!Enabled || m_Material == null || !m_HasBatches || m_Rendering.hideOverlay)
                return;
            foreach (var camera in cameras)
                if (camera.cameraType is CameraType.Game or CameraType.SceneView)
                    RenderSigns(camera);
        }

        private void RenderSigns(Camera camera)
        {
            using var sample = s_RenderSigns.Auto();
            GeometryUtility.CalculateFrustumPlanes(camera, m_Planes);
            var transform = camera.transform;
            float3 cameraPosition = transform.position;
            float3 rowOffset = transform.up * RowStep;
            float3 min = new(float.PositiveInfinity);
            float3 max = new(float.NegativeInfinity);
            m_Instances.Clear();
            foreach (var data in m_Buffers.Values)
            foreach (var batch in data.m_VisibleBatches)
            {
                var bounds = batch.m_Bounds;
                bounds.Expand(2f * (batch.m_MaxRow * RowStep + SignHeight));
                if (!GeometryUtility.TestPlanesAABB(m_Planes, bounds))
                    continue;
                foreach (var item in batch.m_Items)
                {
                    int index = (int)item.m_Sign;
                    if (!m_LoadedSigns[index])
                        continue;
                    float3 center = item.m_Anchor + item.m_Row * rowOffset;
                    float distance = math.distance(center, cameraPosition);
                    // Undo the native icon size curve to keep a fixed world-space sign size.
                    float displaySize = (SignHeight * 0.5f) / IconClusterSystem.IconCluster.CalculateRadius(1f, math.max(distance, 0.001f));
                    m_Instances.Add(
                        new NotificationIconBufferSystem.InstanceData
                        {
                            m_Position = center,
                            m_Params = new float4(displaySize, 0f, 1f, 1f),
                            m_Icon = index,
                            m_Distance = distance,
                        }
                    );
                    min = math.min(min, center);
                    max = math.max(max, center);
                }
            }
            int count = m_Instances.Count;
            if (count == 0)
                return;
            m_Instances.Sort();

            if (!m_CameraBuffers.TryGetValue(camera, out var buffer))
            {
                buffer = new CameraBuffer();
                m_CameraBuffers.Add(camera, buffer);
            }
            if (buffer.m_Instances == null || buffer.m_Instances.count < count)
            {
                buffer.m_Instances?.Release();
                buffer.m_Instances = new ComputeBuffer(math.max(64, math.ceilpow2(count)), UnsafeUtility.SizeOf<NotificationIconBufferSystem.InstanceData>());
                buffer.m_Properties.SetBuffer(s_InstanceBufferId, buffer.m_Instances);
            }
            buffer.m_Instances.SetData(m_Instances);
            buffer.m_DrawArgs[1] = (uint)count;
            buffer.m_Args.SetData(buffer.m_DrawArgs);

            float extent = SignHeight * math.sqrt(0.5f);
            Bounds drawBounds = default;
            drawBounds.SetMinMax(min - extent, max + extent);
            Graphics.DrawMeshInstancedIndirect(m_Mesh, 0, m_Material, drawBounds, buffer.m_Args, 0, buffer.m_Properties, ShadowCastingMode.Off, false, 0, camera);
        }

        protected override void OnUpdate()
        {
            ReadBuffers();
            if (m_HasBatches && m_Material == null && m_IconConfiguration.TryGetSingletonEntity<IconConfigurationData>(out var entity))
            {
                var prefab = m_PrefabSystem.GetPrefab<IconConfigurationPrefab>(entity);
                if (prefab.m_Material == null || !prefab.m_Material.shader.isSupported || !SystemInfo.supportsInstancing || !SystemInfo.supports2DArrayTextures)
                {
                    Mod.s_Log.Error("Cannot render Road Rule signs: the notification icon rendering path is unavailable.");
                    Enabled = false;
                    return;
                }
                var signs = (Sign[])Enum.GetValues(typeof(Sign));
                m_Textures = new Texture2DArray(TextureSize, TextureSize, signs.Length, TextureFormat.RGBA32, true) { wrapMode = TextureWrapMode.Clamp };
                m_LoadedSigns = new bool[signs.Length];
                var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, false);
                foreach (var sign in signs)
                {
                    int index = (int)sign;
                    string resource = $"TrafficManager.Resources.Textures.Icons.{sign}.png";
                    using var stream = typeof(SignsRenderSystem).Assembly.GetManifestResourceStream(resource);
                    if (stream == null)
                    {
                        Mod.s_Log.Error($"Missing Road Rule sign texture: {resource}");
                        continue;
                    }
                    using var bytes = new BinaryReader(stream);
                    if (!ImageConversion.LoadImage(texture, bytes.ReadBytes((int)stream.Length), false) || texture.width != TextureSize || texture.height != TextureSize)
                    {
                        Mod.s_Log.Error($"Invalid Road Rule sign texture: {resource}");
                        continue;
                    }
                    m_Textures.SetPixels32(texture.GetPixels32(), index);
                    m_LoadedSigns[index] = true;
                }
                Object.Destroy(texture);
                m_Textures.Apply(true, true);
                m_Material = new Material(prefab.m_Material) { name = "Road Rule signs", mainTexture = m_Textures };
                m_Mesh = new Mesh
                {
                    name = "Road Rule sign quad",
                    vertices = [new(-1f, -1f, 0f), new(-1f, 1f, 0f), new(1f, 1f, 0f), new(1f, -1f, 0f)],
                    uv = [new(0f, 0f), new(0f, 1f), new(1f, 1f), new(1f, 0f)],
                    triangles = [0, 1, 2, 2, 3, 0],
                };
            }
        }

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Rendering = World.GetOrCreateSystemManaged<RenderingSystem>();
            m_PrefabSystem = World.GetOrCreateSystemManaged<PrefabSystem>();
            m_IconConfiguration = GetEntityQuery(ComponentType.ReadOnly<IconConfigurationData>());
            RenderPipelineManager.beginContextRendering += Render;
        }

        protected override void OnDestroy()
        {
            RenderPipelineManager.beginContextRendering -= Render;
            m_BufferWriters.Complete();
            foreach (var data in m_Buffers.Values)
            {
                if (data.m_Pending.IsCreated)
                    data.m_Pending.Dispose();
                data.m_CachedBatches.Dispose();
            }
            m_Buffers.Clear();
            foreach (var buffer in m_CameraBuffers.Values)
                buffer.Dispose();
            m_CameraBuffers.Clear();
            Object.Destroy(m_Material);
            Object.Destroy(m_Textures);
            Object.Destroy(m_Mesh);
            base.OnDestroy();
        }
    }
}
