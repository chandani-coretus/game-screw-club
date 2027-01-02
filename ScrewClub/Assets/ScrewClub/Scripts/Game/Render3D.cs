// Screw Club - turns the code-built 3D shapes (ScrewClub.Geo) into Unity meshes and materials,
// sets up the sun light, soft shadows, sky light and shiny-metal reflections, and the
// High / Low graphics quality.

using System.Collections.Generic;
using System.Reflection;
using ScrewClub.Geo;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScrewClub.Game
{
    public static class MeshBridge
    {
        public static Mesh ToMesh(MeshData d, string name)
        {
            var m = new Mesh();
            m.name = name;
            int n = d.P.Count;
            if (n > 65000) m.indexFormat = IndexFormat.UInt32;
            var v = new Vector3[n];
            var nr = new Vector3[n];
            var uv = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                V3 p = d.P[i], q = d.N[i];
                v[i] = new Vector3(p.X, p.Y, p.Z);
                nr[i] = new Vector3(q.X, q.Y, q.Z);
                uv[i] = new Vector2(d.UV[i].X, d.UV[i].Y);
            }
            m.vertices = v;
            m.normals = nr;
            m.uv = uv;
            m.triangles = d.T.ToArray();
            m.RecalculateBounds();
            return m;
        }

        public static Vector3 U(V3 v) { return new Vector3(v.X, v.Y, v.Z); }
        public static Color U(Col c) { return new Color(c.R, c.G, c.B, 1); }
    }

    /// <summary>Materials for the 3D pieces, made once per look and shared.</summary>
    public static class Mats
    {
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Texture2D> Textures = new Dictionary<string, Texture2D>();
        private static Material _lit, _litEmissive, _unlit;

        public static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

        private static Material Base(string resource, string shader)
        {
            Material m = Resources.Load<Material>("Materials/" + resource);
            if (m != null) return m;
            Shader sh = Shader.Find(shader);
            if (sh == null) sh = Shader.Find("Universal Render Pipeline/Lit");
            if (sh == null) sh = Shader.Find("Standard");
            return new Material(sh);
        }

        private static Material Lit { get { if (_lit == null) _lit = Base("Lit3D", "Universal Render Pipeline/Lit"); return _lit; } }
        private static Material LitEmissive { get { if (_litEmissive == null) _litEmissive = Base("Lit3DEmissive", "Universal Render Pipeline/Lit"); return _litEmissive; } }
        private static Material Unlit { get { if (_unlit == null) _unlit = Base("Unlit3D", "Universal Render Pipeline/Unlit"); return _unlit; } }

        public static Texture2D Texture(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Texture2D t;
            if (Textures.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Textures/" + name);
            if (t == null) Debug.LogWarning("Screw Club: missing texture Resources/Textures/" + name + ".png");
            Textures[name] = t;
            return t;
        }

        public static Material Get(MatDesc d)
        {
            Material m;
            if (Cache.TryGetValue(d.Key, out m)) return m;
            bool glow = d.Emission.R + d.Emission.G + d.Emission.B > 0.001f;
            m = new Material(d.Unlit ? Unlit : (glow ? LitEmissive : Lit));
            m.name = d.Key;
            Color c = MeshBridge.U(d.Color);
            m.SetColor(BaseColor, c);
            m.color = c;
            Texture2D tex = Texture(d.Texture);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            if (!d.Unlit)
            {
                m.SetFloat("_Smoothness", d.Smooth);
                m.SetFloat("_Metallic", d.Metal);
                if (glow)
                {
                    m.EnableKeyword("_EMISSION");
                    m.SetColor(EmissionColor, MeshBridge.U(d.Emission));
                    if (tex != null) m.SetTexture("_EmissionMap", tex);  // the glow keeps the texture's dark details
                    m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                }
            }
            Cache[d.Key] = m;
            return m;
        }

        /// <summary>
        /// Changes the colour of a shared material (skins, Phase 3): every piece using it changes at once, and pieces made
        /// later use the new colour too.
        /// </summary>
        public static void Tint(string key, Col color)
        {
            MatDesc d;
            if (MatDesc.All.TryGetValue(key, out d)) d.Color = color;
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null)
            {
                Color c = MeshBridge.U(color);
                m.SetColor(BaseColor, c);
                m.color = c;
            }
        }

        /// <summary>Changes how shiny a shared material is (coloured screw skins, Phase 3).</summary>
        public static void Surface(string key, float smooth, float metal)
        {
            MatDesc d;
            if (MatDesc.All.TryGetValue(key, out d)) { d.Smooth = smooth; d.Metal = metal; }
            Material m;
            if (Cache.TryGetValue(key, out m) && m != null)
            {
                m.SetFloat("_Smoothness", smooth);
                m.SetFloat("_Metallic", metal);
            }
        }

        /// <summary>Gives a shared lit material a faint glow of its own (coloured screw skins, Phase 3), or removes it
        /// (black). The emissive Lit variant is already in the build: Lit3DEmissive and "screw_lifted" use it.</summary>
        public static void SetGlow(string key, Color emission)
        {
            MatDesc d;
            if (MatDesc.All.TryGetValue(key, out d)) d.Emission = new Col(emission.r, emission.g, emission.b, 1);
            Material m;
            if (!Cache.TryGetValue(key, out m) || m == null) return;
            bool on = emission.r + emission.g + emission.b > 0.001f;
            if (on)
            {
                // through the texture, so the screw's dark cross slot stays dark (r30: a flat glow washed it out)
                Texture2D tex = d != null ? Texture(d.Texture) : null;
                if (tex != null) m.SetTexture("_EmissionMap", tex);
                m.EnableKeyword("_EMISSION");
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else m.DisableKeyword("_EMISSION");
            m.SetColor(EmissionColor, emission);
        }

        /// <summary>Test builds: the colour a shared material has now (checks skins).</summary>
        public static string Describe(string key)
        {
            Material m;
            MatDesc d;
            string desc = MatDesc.All.TryGetValue(key, out d) ? MeshBridge.U(d.Color).ToString() : "no desc";
            string mat = Cache.TryGetValue(key, out m) && m != null ? m.GetColor(BaseColor).ToString() + " shader " + m.shader.name : "not made yet";
            return key + " desc " + desc + " material " + mat;
        }

        /// <summary>A coloured glow (unlit), e.g. the green ring round usable holes.</summary>
        public static Material Glow(string key, Color c)
        {
            Material m;
            if (Cache.TryGetValue("glow:" + key, out m)) return m;
            m = new Material(Unlit);
            m.name = "glow:" + key;
            m.SetColor(BaseColor, c);
            m.color = c;
            Cache["glow:" + key] = m;
            return m;
        }

        /// <summary>Lit material with a strong colour glow (the lifted screw).</summary>
        public static Material Emissive(string key, Color baseColor, Color emission, float smooth, float metal, string texture)
        {
            Material m;
            if (Cache.TryGetValue("em:" + key, out m)) return m;
            m = new Material(LitEmissive);
            m.name = "em:" + key;
            m.SetColor(BaseColor, baseColor);
            m.color = baseColor;
            Texture2D tex = Texture(texture);
            if (tex != null) { m.SetTexture("_BaseMap", tex); m.mainTexture = tex; }
            m.SetFloat("_Smoothness", smooth);
            m.SetFloat("_Metallic", metal);
            m.EnableKeyword("_EMISSION");
            m.SetColor(EmissionColor, emission);
            Cache["em:" + key] = m;
            return m;
        }

        /// <summary>Unlit picture (sky backdrop), drawn behind everything.</summary>
        public static Material Picture(string key, Texture tex)
        {
            Material m;
            if (Cache.TryGetValue("pic:" + key, out m)) return m;
            m = new Material(Unlit);
            m.name = "pic:" + key;
            m.SetColor(BaseColor, Color.white);
            m.SetTexture("_BaseMap", tex);
            m.mainTexture = tex;
            Cache["pic:" + key] = m;
            return m;
        }
    }

    /// <summary>Instantiates a code-built scene description (SceneDesc) as GameObjects.</summary>
    public static class SceneBuilder
    {
        private static readonly Dictionary<MeshData, Mesh> Meshes = new Dictionary<MeshData, Mesh>();

        public static Mesh MeshFor(MeshData d, string name)
        {
            Mesh m;
            if (Meshes.TryGetValue(d, out m) && m != null) return m;
            m = MeshBridge.ToMesh(d, name);
            Meshes[d] = m;
            return m;
        }

        /// <summary>Creates one GameObject per part (pivots have no mesh). Returns part -> transform.</summary>
        public static Dictionary<Part, Transform> Build(SceneDesc s, Transform root, bool shadows)
        {
            var map = new Dictionary<Part, Transform>();
            foreach (Part p in s.Parts)
            {
                var go = new GameObject(p.Name);
                Transform parent = p.Parent != null && map.ContainsKey(p.Parent) ? map[p.Parent] : root;
                go.transform.SetParent(parent, false);
                go.transform.localPosition = MeshBridge.U(p.Pos);
                go.transform.localRotation = Quaternion.Euler(p.Euler.X, p.Euler.Y, p.Euler.Z);
                go.transform.localScale = MeshBridge.U(p.Scale);
                if (p.Mesh != null)
                {
                    go.AddComponent<MeshFilter>().sharedMesh = MeshFor(p.Mesh, p.MeshKey ?? p.Name);
                    var mr = go.AddComponent<MeshRenderer>();
                    mr.sharedMaterial = Mats.Get(p.Material);
                    mr.shadowCastingMode = shadows && p.CastShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    mr.receiveShadows = true;
                }
                map[p] = go.transform;
            }
            return map;
        }
    }

    /// <summary>Sun, sky light and reflections. One per game.</summary>
    public sealed class Lighting3D : MonoBehaviour
    {
        public Light Sun { get; private set; }
        private Cubemap _reflection;
        private Color _sky, _equator, _ground;

        public void Init()
        {
            var go = new GameObject("Sun");
            go.transform.SetParent(transform, false);
            Sun = go.AddComponent<Light>();
            Sun.type = LightType.Directional;
            Sun.shadows = LightShadows.Soft;
            Sun.shadowStrength = 0.62f;
            Sun.shadowBias = 0.03f;
            Sun.shadowNormalBias = 0.25f;
            RenderSettings.sun = Sun;
            BuildReflection();
            SetBoardLook();
        }

        /// <summary>Gameplay: warm light from the upper left, slightly from the front.</summary>
        public void SetBoardLook()
        {
            Sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.35f, -0.55f, 0.75f));
            Sun.color = new Color(1f, 0.96f, 0.88f);
            Sun.intensity = 1.25f;
            SetAmbient(new Color(0.62f, 0.68f, 0.74f), new Color(0.52f, 0.52f, 0.5f), new Color(0.36f, 0.3f, 0.26f));
        }

        /// <summary>Home: sun direction, colour and sky light follow the time of day (0..24).</summary>
        public void SetHomeLook(float hour)
        {
            float day = DayAmount(hour);
            float sunset = Mathf.Clamp01(1 - Mathf.Abs(hour - 18.5f) / 2f) + Mathf.Clamp01(1 - Mathf.Abs(hour - 6.5f) / 1.6f);
            float az = Mathf.Lerp(-60, 60, Mathf.InverseLerp(6, 20, hour));
            float el = Mathf.Lerp(18, 50, day);
            Sun.transform.rotation = Quaternion.Euler(el, az + 20, 0);
            Color noon = new Color(1f, 0.96f, 0.88f), dusk = new Color(1f, 0.66f, 0.42f), night = new Color(0.55f, 0.62f, 0.95f);
            Color c = Color.Lerp(night, Color.Lerp(noon, dusk, Mathf.Clamp01(sunset)), day);
            Sun.color = c;
            Sun.intensity = Mathf.Lerp(0.45f, 1.3f, day);
            Color sky = Color.Lerp(new Color(0.2f, 0.25f, 0.45f), new Color(0.6f, 0.68f, 0.8f), day);
            Color eq = Color.Lerp(new Color(0.18f, 0.2f, 0.32f), new Color(0.55f, 0.55f, 0.52f), day);
            Color gr = Color.Lerp(new Color(0.12f, 0.12f, 0.18f), new Color(0.36f, 0.32f, 0.26f), day);
            SetAmbient(sky, eq, gr);
        }

        /// <summary>0 at night, 1 during the day, smooth at dawn and dusk.</summary>
        public static float DayAmount(float hour)
        {
            float up = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(5.5f, 8f, hour));
            float down = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(18.5f, 21f, hour));
            return Mathf.Min(up, down);
        }

        private void SetAmbient(Color sky, Color equator, Color ground)
        {
            _sky = sky; _equator = equator; _ground = ground;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = sky;
            RenderSettings.ambientEquatorColor = equator;
            RenderSettings.ambientGroundColor = ground;
            // URP reads the light probe form of the sky light: build it from the three colours as well
            var sh = new SphericalHarmonicsL2();
            sh.AddAmbientLight(equator * 0.75f);
            sh.AddDirectionalLight(Vector3.up, sky, 0.55f);
            sh.AddDirectionalLight(Vector3.down, ground, 0.4f);
            RenderSettings.ambientProbe = sh;
            RenderSettings.ambientIntensity = 1;
        }

        /// <summary>A small sky picture all round, reflected by metal and glossy wood so screws look like chrome.</summary>
        private void BuildReflection()
        {
            const int size = 32;
            _reflection = new Cubemap(size, TextureFormat.RGBA32, true);
            CubemapFace[] faces = { CubemapFace.PositiveX, CubemapFace.NegativeX, CubemapFace.PositiveY, CubemapFace.NegativeY, CubemapFace.PositiveZ, CubemapFace.NegativeZ };
            var px = new Color[size * size];
            foreach (CubemapFace f in faces)
            {
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        float u = (x + 0.5f) / size * 2 - 1, v = (y + 0.5f) / size * 2 - 1;
                        Vector3 d = FaceDir(f, u, -v).normalized;
                        px[y * size + x] = EnvColor(d);
                    }
                _reflection.SetPixels(px, f);
            }
            _reflection.Apply(true, false);
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = _reflection;
            RenderSettings.reflectionIntensity = 1;
        }

        private static Vector3 FaceDir(CubemapFace f, float u, float v)
        {
            switch (f)
            {
                case CubemapFace.PositiveX: return new Vector3(1, v, -u);
                case CubemapFace.NegativeX: return new Vector3(-1, v, u);
                case CubemapFace.PositiveY: return new Vector3(u, 1, -v);
                case CubemapFace.NegativeY: return new Vector3(u, -1, v);
                case CubemapFace.PositiveZ: return new Vector3(u, v, 1);
                default: return new Vector3(-u, v, -1);
            }
        }

        /// <summary>Bright sky with a soft "window" highlight up high, warm darker floor.</summary>
        private static Color EnvColor(Vector3 d)
        {
            Color c;
            if (d.y > 0) c = Color.Lerp(new Color(0.86f, 0.9f, 0.95f), new Color(0.5f, 0.64f, 0.86f), Mathf.Pow(d.y, 0.6f));
            else c = Color.Lerp(new Color(0.55f, 0.5f, 0.46f), new Color(0.22f, 0.19f, 0.17f), Mathf.Pow(-d.y, 0.5f));
            // two soft highlights, so curved metal shows a white glint
            float h1 = Mathf.Clamp01(Vector3.Dot(d, new Vector3(-0.4f, 0.7f, -0.6f).normalized));
            float h2 = Mathf.Clamp01(Vector3.Dot(d, new Vector3(0.6f, 0.3f, -0.75f).normalized));
            c += Color.white * (Mathf.Pow(h1, 24) * 1.6f + Mathf.Pow(h2, 40) * 0.8f);
            c.a = 1;
            return c;
        }
    }

    /// <summary>High = soft shadows, smooth edges, finer shapes. Low = for older phones.</summary>
    public static class Quality3D
    {
        public static bool High { get; private set; }
        private static float _origRenderScale = -1;
        private static int _origMsaa = -1;

        /// <summary>Mesh detail: smaller cells = smoother plank outlines.</summary>
        public static float Cell { get { return High ? 0.045f : 0.08f; } }
        public static int ScrewSegments { get { return High ? 28 : 16; } }
        public static int Detail { get { return High ? 1 : 0; } }

        /// <summary>Picks the quality the first time (from the phone's memory), or uses the saved choice (0 low, 1 high).</summary>
        public static void Apply(int saved, Light sun, Camera cam)
        {
            bool high = saved == 1 || (saved < 0 && Suggest());
            High = high;
            if (sun != null) sun.shadows = high ? LightShadows.Soft : LightShadows.None;
            if (cam != null) cam.allowMSAA = high;
            RenderPipelineAsset rp = GraphicsSettings.defaultRenderPipeline;
            if (rp != null)
            {
                PropertyInfo p = rp.GetType().GetProperty("renderScale", BindingFlags.Public | BindingFlags.Instance);
                if (p != null && p.CanWrite)
                {
                    if (_origRenderScale < 0) _origRenderScale = (float)p.GetValue(rp, null);
                    p.SetValue(rp, high ? _origRenderScale : Mathf.Min(_origRenderScale, 0.8f), null);
                }
                // 2x anti-aliasing on High (4x cost a mid-range phone about half its frame rate in the Phase 1 test)
                PropertyInfo msaa = rp.GetType().GetProperty("msaaSampleCount", BindingFlags.Public | BindingFlags.Instance);
                if (msaa != null && msaa.CanWrite)
                {
                    if (_origMsaa < 0) _origMsaa = (int)msaa.GetValue(rp, null);
                    msaa.SetValue(rp, high ? Mathf.Min(_origMsaa, 2) : 1, null);
                }
            }
        }

        /// <summary>Puts the render pipeline setting back (only matters in the editor, where assets keep changes).</summary>
        public static void Restore()
        {
            if (_origRenderScale < 0) return;
            RenderPipelineAsset rp = GraphicsSettings.defaultRenderPipeline;
            if (rp == null) return;
            PropertyInfo p = rp.GetType().GetProperty("renderScale", BindingFlags.Public | BindingFlags.Instance);
            if (p != null && p.CanWrite) p.SetValue(rp, _origRenderScale, null);
            PropertyInfo msaa = rp.GetType().GetProperty("msaaSampleCount", BindingFlags.Public | BindingFlags.Instance);
            if (msaa != null && msaa.CanWrite && _origMsaa > 0) msaa.SetValue(rp, _origMsaa, null);
        }

        public static bool Suggest()
        {
            // Phase 1 phone test: a 3.6 GB / 8-core phone ran High at about 28 FPS, so High needs a stronger phone.
            // GameRoot also drops an automatic High to Low if it does not run smoothly.
            return SystemInfo.systemMemorySize >= 5500 && SystemInfo.processorCount >= 6;
        }
    }
}
