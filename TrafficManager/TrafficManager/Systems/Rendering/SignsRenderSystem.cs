using System;
using System.Collections.Generic;
using System.IO;
using Game;
using Game.Rendering;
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
        }

        public sealed class SignBatch
        {
            public readonly List<(Vector3 anchor, int row, Sign sign)> items = new();
            public Bounds bounds;
            public int maxRow;
        }

        private const float SignHeight = 3f;
        private const float RowStep = 3.5f;
        private RenderingSystem m_Rendering;
        public readonly List<SignBatch> Batches = new();
        private readonly Plane[] m_Planes = new Plane[6];
        private Material[] m_Materials;
        private Texture2D[] m_Textures;
        private List<Vector3>[] m_Centers;
        private Mesh[] m_Meshes;
        private Rect[][] m_Silhouettes;
        private int m_ForwardPass;
        private CustomPassVolume m_Volume;
        private readonly List<Vector3> m_Vertices = new();
        private readonly List<Vector2> m_UVs = new();
        private readonly List<int> m_Triangles = new();

        protected override void OnCreate()
        {
            base.OnCreate();
            m_Rendering = World.GetOrCreateSystemManaged<RenderingSystem>();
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
            if (m_Volume != null)
                m_Volume.enabled = Batches.Count != 0 && !m_Rendering.hideOverlay;
            if (Batches.Count != 0 && m_Materials == null)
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
                m_Silhouettes = new Rect[signs.Length][];
                m_Centers = new List<Vector3>[signs.Length];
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
                    // Cache covered texels as vertically merged runs. A transparent corner
                    // has no triangles and cannot produce a black fragment in any shader pass.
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
                    m_Silhouettes[index] = strips
                        .ConvertAll(r => new Rect((float)r.x / texture.width, (float)r.y / texture.height, (float)r.width / texture.width, (float)r.height / texture.height))
                        .ToArray();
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

        private void Render(CustomPassContext ctx)
        {
            if (!Enabled || m_Materials == null || Batches.Count == 0 || m_Rendering.hideOverlay)
                return;
            var camera = ctx.hdCamera.camera;
            if (camera.cameraType is not (CameraType.Game or CameraType.SceneView))
                return;
            GeometryUtility.CalculateFrustumPlanes(camera, m_Planes);
            var up = camera.transform.up;
            var step = up * RowStep;
            var halfUp = up * (SignHeight * 0.5f);
            var halfRight = camera.transform.right * (SignHeight * 0.5f);
            foreach (var centers in m_Centers)
                centers.Clear();
            foreach (var batch in Batches)
            {
                var bounds = batch.bounds;
                bounds.Expand(2f * (batch.maxRow * RowStep + SignHeight));
                if (!GeometryUtility.TestPlanesAABB(m_Planes, bounds))
                    continue;
                foreach (var (anchor, row, sign) in batch.items)
                    m_Centers[(int)sign].Add(anchor + row * step);
            }
            for (int i = 0; i < m_Meshes.Length; i++)
            {
                if (m_Centers[i].Count == 0 || m_Materials[i] == null)
                    continue;
                var mesh = m_Meshes[i];
                if (mesh == null)
                {
                    mesh = m_Meshes[i] = new Mesh { name = ((Sign)i).ToString(), indexFormat = IndexFormat.UInt32 };
                    mesh.MarkDynamic();
                }
                m_Vertices.Clear();
                m_UVs.Clear();
                m_Triangles.Clear();
                foreach (var center in m_Centers[i])
                foreach (var r in m_Silhouettes[i])
                {
                    int v = m_Vertices.Count;
                    var left = center + (2 * r.xMin - 1) * halfRight;
                    var right = center + (2 * r.xMax - 1) * halfRight;
                    var bottom = (2 * r.yMin - 1) * halfUp;
                    var top = (2 * r.yMax - 1) * halfUp;
                    m_Vertices.Add(left + bottom);
                    m_Vertices.Add(left + top);
                    m_Vertices.Add(right + top);
                    m_Vertices.Add(right + bottom);
                    m_UVs.Add(r.min);
                    m_UVs.Add(new(r.xMin, r.yMax));
                    m_UVs.Add(r.max);
                    m_UVs.Add(new(r.xMax, r.yMin));
                    m_Triangles.Add(v);
                    m_Triangles.Add(v + 1);
                    m_Triangles.Add(v + 2);
                    m_Triangles.Add(v + 2);
                    m_Triangles.Add(v + 3);
                    m_Triangles.Add(v);
                }
                mesh.Clear();
                mesh.SetVertices(m_Vertices);
                mesh.SetUVs(0, m_UVs);
                mesh.SetTriangles(m_Triangles, 0, calculateBounds: true);
                ctx.cmd.DrawMesh(mesh, Matrix4x4.identity, m_Materials[i], 0, m_ForwardPass);
            }
        }

        protected override void OnDestroy()
        {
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
