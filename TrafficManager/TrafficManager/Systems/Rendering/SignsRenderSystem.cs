using System;
using System.Collections.Generic;
using System.IO;
using Game;
using Game.Rendering;
using Unity.Collections;
using Unity.Entities;
using Unity.Jobs;
using Unity.Mathematics;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.HighDefinition;
using HDMaterial = UnityEngine.Rendering.HighDefinition.HDMaterial;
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
            InfoSignEmergencyPrefer,
            InfoSignEmergencyForbidden,
            InfoSignEmergencyDisallow,
            InfoSignEmergencyFixed,
            InfoSignServicePrefer,
            InfoSignServiceForbidden,
            InfoSignServiceDisallow,
            InfoSignServiceFixed,
            InfoSignPublicPrefer,
            InfoSignPublicForbidden,
            InfoSignPublicDisallow,
            InfoSignPublicFixed,
            InfoSignPrivatePrefer,
            InfoSignPrivateForbidden,
            InfoSignPrivateDisallow,
            InfoSignPrivateFixed,
            InfoSignBicyclePrefer,
            InfoSignBicycleForbidden,
            InfoSignBicycleDisallow,
            InfoSignBicycleFixed,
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
        private static readonly ProfilerMarker s_WaitForSignJobs = new("TrafficManager.Signs.WaitForJobs");
        private static readonly ProfilerMarker s_ReadSignBuffers = new("TrafficManager.Signs.ReadBuffers");
        private static readonly ProfilerMarker s_RenderSigns = new("TrafficManager.Signs.Render");
        private static readonly ProfilerMarker s_UpdateSignMesh = new("TrafficManager.Signs.UpdateMesh");
        private RenderingSystem m_Rendering;
        private readonly Dictionary<SystemHandle, BufferData> m_Buffers = new();
        private JobHandle m_BufferWriters;
        private bool m_HasBatches;
        private readonly Plane[] m_Planes = new Plane[6];
        private Material[] m_Materials;
        private Texture2D[] m_Textures;
        private List<Vector3>[] m_Centers;
        private Vector2[][] m_Contours;
        private Mesh[] m_Meshes;
        private int[] m_MeshSignCounts;
        private int m_ForwardPass;
        private CustomPassVolume m_Volume;
        private readonly List<Vector3> m_ContourOffsets = new();
        private readonly List<Vector3> m_Vertices = new();
        private readonly List<Vector2> m_UVs = new();
        private readonly List<int> m_Indices = new();

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Rendering = World.GetOrCreateSystemManaged<RenderingSystem>();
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

        [Serializable]
        private sealed class SignsPass : CustomPass
        {
            [NonSerialized]
            public SignsRenderSystem renderer;

            protected override void Execute(CustomPassContext ctx) => renderer.Render(ctx);
        }

        protected override void OnUpdate()
        {
            ReadBuffers();
            if (m_Volume != null)
                m_Volume.enabled = m_HasBatches && !m_Rendering.hideOverlay;
            if (m_HasBatches && m_Materials == null)
            {
                var shader = Shader.Find("HDRP/Unlit");
                if (shader == null || !shader.isSupported)
                {
                    Mod.s_Log.Error("Cannot render Road Rule signs: HDRP/Unlit is unavailable.");
                    Enabled = false;
                    return;
                }
                var signs = (Sign[])Enum.GetValues(typeof(Sign));
                m_Materials = new Material[signs.Length];
                m_Textures = new Texture2D[signs.Length];
                m_Meshes = new Mesh[signs.Length];
                m_Centers = new List<Vector3>[signs.Length];
                m_Contours = new Vector2[signs.Length][];
                m_MeshSignCounts = new int[signs.Length];
                foreach (var sign in signs)
                {
                    int index = (int)sign;
                    m_Centers[index] = new();
                    string resource = $"TrafficManager.Resources.Textures.Icons.{sign}.png";
                    using var stream = typeof(SignsRenderSystem).Assembly.GetManifestResourceStream(resource);
                    if (stream == null)
                    {
                        Mod.s_Log.Error($"Missing Road Rule sign texture: {resource}");
                        continue;
                    }
                    using var bytes = new BinaryReader(stream);
                    var texture = m_Textures[index] = new Texture2D(128, 128, TextureFormat.RGBA32, true) { name = sign.ToString(), wrapMode = TextureWrapMode.Clamp };
                    if (!ImageConversion.LoadImage(texture, bytes.ReadBytes((int)stream.Length), false))
                    {
                        Mod.s_Log.Error($"Invalid Road Rule sign texture: {resource}");
                        continue;
                    }
                    // Only covered texels generate geometry, so transparent corners never write depth.
                    var pixels = texture.GetPixels32();
                    var strips = new List<RectInt>();
                    for (int y = 0; y < texture.height; y++)
                    for (int x = 0; x < texture.width; )
                    {
                        if (pixels[y * texture.width + x].a < 128)
                        {
                            x++;
                            continue;
                        }
                        int start = x++;
                        while (x < texture.width && pixels[y * texture.width + x].a >= 128)
                            x++;
                        int last = strips.Count - 1;
                        if (last >= 0 && strips[last].xMin == start && strips[last].xMax == x && strips[last].yMax == y)
                        {
                            var strip = strips[last];
                            strip.height++;
                            strips[last] = strip;
                        }
                        else
                            strips.Add(new RectInt(start, y, x - start, 1));
                    }
                    m_Contours[index] = CreateSignContour(texture.width, texture.height, strips);
                    texture.Apply(false, true);
                    var material = m_Materials[index] = new Material(shader) { name = sign.ToString() };
                    material.SetTexture("_UnlitColorMap", texture);
                    material.SetColor("_UnlitColor", Color.white);
                    // The mesh already masks the background; covered pixels must replace both color and depth.
                    HDMaterial.SetSurfaceType(material, transparent: false);
                    // We draw ForwardOnly directly, without HDRP's opaque depth prepass.
                    material.SetInt("_ZTestDepthEqualForOpaque", (int)CompareFunction.LessEqual);
                    m_ForwardPass = material.FindPass("ForwardOnly");
                    if (m_ForwardPass < 0)
                    {
                        Mod.s_Log.Error("Road Rule signs: HDRP/Unlit ForwardOnly pass is unavailable.");
                        Enabled = false;
                        return;
                    }
                }
                var owner = new GameObject("Road Rule signs");
                Object.DontDestroyOnLoad(owner);
                m_Volume = owner.AddComponent<CustomPassVolume>();
                m_Volume.isGlobal = true;
                m_Volume.injectionPoint = CustomPassInjectionPoint.AfterPostProcess;
                // HDRP executes volumes in descending priority; run after OutlinesWorldUIPass.
                m_Volume.priority = float.MinValue;
                m_Volume.customPasses.Add(
                    new SignsPass
                    {
                        name = owner.name,
                        renderer = this,
                        targetColorBuffer = CustomPass.TargetBuffer.Camera,
                        // Only signs occlude each other. The scene depth predates post-processing.
                        targetDepthBuffer = CustomPass.TargetBuffer.Custom,
                        clearFlags = ClearFlag.Depth,
                    }
                );
            }
        }

        private static Vector2[] CreateSignContour(int width, int height, List<RectInt> strips)
        {
            var contour = new Vector2[strips.Count * 4];
            for (int i = 0; i < strips.Count; i++)
            {
                var strip = strips[i];
                int v = i * 4;
                float uMin = (float)strip.xMin / width;
                float uMax = (float)strip.xMax / width;
                float vMin = (float)strip.yMin / height;
                float vMax = (float)strip.yMax / height;
                contour[v] = new Vector2(uMin, vMin);
                contour[v + 1] = new Vector2(uMin, vMax);
                contour[v + 2] = new Vector2(uMax, vMax);
                contour[v + 3] = new Vector2(uMax, vMin);
            }
            return contour;
        }

        private void UpdateSignMesh(int index, List<Vector3> centers, Vector3 right, Vector3 up)
        {
            using var sample = s_UpdateSignMesh.Auto();
            var mesh = m_Meshes[index];
            if (mesh == null)
            {
                mesh = m_Meshes[index] = new Mesh { name = ((Sign)index).ToString(), indexFormat = IndexFormat.UInt32 };
                mesh.MarkDynamic();
            }
            var contour = m_Contours[index];
            m_ContourOffsets.Clear();
            foreach (var uv in contour)
            {
                m_ContourOffsets.Add((uv.x - 0.5f) * right + (uv.y - 0.5f) * up);
            }
            m_Vertices.Clear();
            var min = centers[0];
            var max = min;
            foreach (var center in centers)
            {
                min = Vector3.Min(min, center);
                max = Vector3.Max(max, center);
                foreach (var offset in m_ContourOffsets)
                {
                    m_Vertices.Add(center + offset);
                }
            }
            bool topologyChanged = centers.Count != m_MeshSignCounts[index];
            if (topologyChanged)
                mesh.Clear();
            mesh.SetVertices(m_Vertices, 0, m_Vertices.Count, MeshUpdateFlags.DontRecalculateBounds);
            if (topologyChanged)
            {
                m_UVs.Clear();
                m_Indices.Clear();
                for (int i = 0; i < centers.Count; i++)
                {
                    m_UVs.AddRange(contour);
                }
                for (int v = 0; v < m_Vertices.Count; v += 4)
                {
                    m_Indices.Add(v);
                    m_Indices.Add(v + 1);
                    m_Indices.Add(v + 2);
                    m_Indices.Add(v + 2);
                    m_Indices.Add(v + 3);
                    m_Indices.Add(v);
                }
                mesh.SetUVs(0, m_UVs);
                mesh.SetTriangles(m_Indices, 0, calculateBounds: false);
                m_MeshSignCounts[index] = centers.Count;
            }
            var extent = (new Vector3(Mathf.Abs(right.x), Mathf.Abs(right.y), Mathf.Abs(right.z)) + new Vector3(Mathf.Abs(up.x), Mathf.Abs(up.y), Mathf.Abs(up.z))) * 0.5f;
            Bounds bounds = default;
            bounds.SetMinMax(min - extent, max + extent);
            mesh.bounds = bounds;
        }

        private void Render(CustomPassContext ctx)
        {
            if (!Enabled || m_Materials == null || !m_HasBatches || m_Rendering.hideOverlay)
                return;
            var camera = ctx.hdCamera.camera;
            if (camera.cameraType is not (CameraType.Game or CameraType.SceneView))
                return;
            using var sample = s_RenderSigns.Auto();
            GeometryUtility.CalculateFrustumPlanes(camera, m_Planes);
            var transform = camera.transform;
            var up = transform.up;
            var step = up * RowStep;
            var meshRight = transform.right * SignHeight;
            var meshUp = up * SignHeight;
            foreach (var centers in m_Centers)
                centers.Clear();
            foreach (var data in m_Buffers.Values)
            foreach (var batch in data.m_VisibleBatches)
            {
                var bounds = batch.m_Bounds;
                bounds.Expand(2f * (batch.m_MaxRow * RowStep + SignHeight));
                if (!GeometryUtility.TestPlanesAABB(m_Planes, bounds))
                    continue;
                foreach (var item in batch.m_Items)
                    m_Centers[(int)item.m_Sign].Add((Vector3)item.m_Anchor + item.m_Row * step);
            }
            for (int i = 0; i < m_Meshes.Length; i++)
            {
                var centers = m_Centers[i];
                var material = m_Materials[i];
                if (centers.Count == 0 || material == null)
                    continue;
                UpdateSignMesh(i, centers, meshRight, meshUp);
                ctx.cmd.DrawMesh(m_Meshes[i], Matrix4x4.identity, material, 0, m_ForwardPass);
            }
        }

        protected override void OnDestroy()
        {
            m_BufferWriters.Complete();
            foreach (var data in m_Buffers.Values)
            {
                if (data.m_Pending.IsCreated)
                    data.m_Pending.Dispose();
                data.m_CachedBatches.Dispose();
            }
            m_Buffers.Clear();
            if (m_Volume != null)
            {
                m_Volume.enabled = false;
                Object.Destroy(m_Volume.gameObject);
            }
            if (m_Materials != null)
                foreach (var material in m_Materials)
                    Object.Destroy(material);
            if (m_Textures != null)
                foreach (var texture in m_Textures)
                    Object.Destroy(texture);
            if (m_Meshes != null)
                foreach (var mesh in m_Meshes)
                    Object.Destroy(mesh);
            base.OnDestroy();
        }
    }
}
