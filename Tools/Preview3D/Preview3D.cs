// Screw Club - preview renderer for the 3D meshes, WITHOUT Unity.
// Draws the exact meshes the game builds (ScrewClub.Geo) with a simple software renderer:
// perspective camera like Unity's, sun light with soft shadows, sky/ground ambient, gloss, metal,
// emission and textures. Used to check the shapes and to make preview pictures.
// It is an approximation of Unity's lighting, not a Unity screenshot.
//
//   Preview3D.exe home <out.png> <texDir> [w h]
//   Preview3D.exe board <level.json> <out.png> <texDir> [w h]

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using ScrewClub.Core;
using ScrewClub.Geo;

namespace ScrewClub.Preview
{
    public sealed class Tex
    {
        public int W, H; public float[] R, G, B;
        public static Tex Load(string file)
        {
            if (!File.Exists(file)) return null;
            using (var bmp = new Bitmap(file))
            {
                var t = new Tex { W = bmp.Width, H = bmp.Height };
                t.R = new float[t.W * t.H]; t.G = new float[t.W * t.H]; t.B = new float[t.W * t.H];
                var data = bmp.LockBits(new Rectangle(0, 0, t.W, t.H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var row = new byte[t.W * 4];
                for (int y = 0; y < t.H; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, row, 0, t.W * 4);
                    for (int x = 0; x < t.W; x++)
                    {
                        // texture v = 0 is the bottom row, like Unity
                        int i = (t.H - 1 - y) * t.W + x;
                        t.B[i] = SrgbToLin(row[x * 4] / 255f); t.G[i] = SrgbToLin(row[x * 4 + 1] / 255f); t.R[i] = SrgbToLin(row[x * 4 + 2] / 255f);
                    }
                }
                bmp.UnlockBits(data);
                return t;
            }
        }

        public static float SrgbToLin(float c) { return (float)Math.Pow(c, 2.2); }

        public V3 Sample(float u, float v)
        {
            float x = (u - (float)Math.Floor(u)) * W - 0.5f, y = (v - (float)Math.Floor(v)) * H - 0.5f;
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            V3 a = At(x0, y0), b = At(x0 + 1, y0), c = At(x0, y0 + 1), d = At(x0 + 1, y0 + 1);
            return V3.Lerp(V3.Lerp(a, b, fx), V3.Lerp(c, d, fx), fy);
        }

        V3 At(int x, int y)
        {
            x = ((x % W) + W) % W; y = ((y % H) + H) % H;
            int i = y * W + x;
            return new V3(R[i], G[i], B[i]);
        }
    }

    public sealed class Item
    {
        public MeshData Mesh; public Mat World; public MatDesc Mat; public bool Shadow = true; public V3 Tint = V3.One;
    }

    public sealed class Renderer
    {
        public int W, H;
        public float[] Cr, Cg, Cb, Z;
        public V3 CamPos, CamEuler; public float Fov = 30;
        public V3 SunDir = new V3(0.45f, -0.75f, 0.5f).Normalized;  // direction the light travels
        public V3 SunColor = new V3(1.0f, 0.96f, 0.88f) * 1.25f;
        public V3 SkyAmb = new V3(0.55f, 0.62f, 0.75f), GroundAmb = new V3(0.36f, 0.32f, 0.28f);
        public string TexDir;
        readonly Dictionary<string, Tex> _tex = new Dictionary<string, Tex>();
        public readonly List<Item> Items = new List<Item>();

        // shadow map
        float[] _sm; int _smSize = 2048; V3 _lx, _ly, _lz; float _lMinX, _lMinY, _lMinZ, _lScale;

        public Renderer(int w, int h) { W = w; H = h; Cr = new float[w * h]; Cg = new float[w * h]; Cb = new float[w * h]; Z = new float[w * h]; }

        public void Background(Func<float, float, V3> f)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) { V3 c = f(x / (float)W, y / (float)H); int i = y * W + x; Cr[i] = c.X; Cg[i] = c.Y; Cb[i] = c.Z; Z[i] = float.MaxValue; }
        }

        Tex GetTex(string name)
        {
            if (name == null) return null;
            Tex t;
            if (!_tex.TryGetValue(name, out t)) { t = TexDir != null ? Tex.Load(Path.Combine(TexDir, name + ".png")) : null; _tex[name] = t; }
            return t;
        }

        Mat CamInv()
        {
            // inverse of rotation (Ry*Rx*Rz) then translation
            Mat r = Mat.RotY(CamEuler.Y) * Mat.RotX(CamEuler.X) * Mat.RotZ(CamEuler.Z);
            var inv = new Mat();
            inv.M00 = r.M00; inv.M01 = r.M10; inv.M02 = r.M20;
            inv.M10 = r.M01; inv.M11 = r.M11; inv.M12 = r.M21;
            inv.M20 = r.M02; inv.M21 = r.M12; inv.M22 = r.M22;
            V3 t = inv.Vector(CamPos);
            inv.M03 = -t.X; inv.M13 = -t.Y; inv.M23 = -t.Z;
            return inv;
        }

        public void Render()
        {
            BuildShadowMap();
            Mat view = CamInv();
            float tanF = (float)Math.Tan(Fov * Math.PI / 360), aspect = W / (float)H;
            foreach (Item it in Items)
            {
                MeshData m = it.Mesh;
                int n = m.P.Count;
                var wp = new V3[n]; var wn = new V3[n]; var sx = new float[n]; var sy = new float[n]; var sz = new float[n];
                for (int i = 0; i < n; i++)
                {
                    wp[i] = it.World.Point(m.P[i]); wn[i] = it.World.Normal(m.N[i]);
                    V3 c = view.Point(wp[i]);
                    sz[i] = c.Z;
                    float iz = c.Z > 0.01f ? 1 / c.Z : 100;
                    sx[i] = (c.X * iz / (tanF * aspect) + 1) * 0.5f * W;
                    sy[i] = (1 - c.Y * iz / tanF) * 0.5f * H;
                }
                bool flip = it.World.Mirrors;
                Tex tex = GetTex(it.Mat.Texture);
                for (int t = 0; t < m.T.Count; t += 3)
                {
                    int a = m.T[t], b = m.T[t + 1], c = m.T[t + 2];
                    if (flip) { int tmp = b; b = c; c = tmp; }
                    if (sz[a] < 0.05f || sz[b] < 0.05f || sz[c] < 0.05f) continue;
                    // Unity front faces are clockwise on screen (y up) = counter-clockwise in image rows (y down)
                    float area = (sx[b] - sx[a]) * (sy[c] - sy[a]) - (sx[c] - sx[a]) * (sy[b] - sy[a]);
                    if (area <= 0) continue;
                    RasterTri(it, tex, a, b, c, wp, wn, sx, sy, sz, m);
                }
            }
        }

        void RasterTri(Item it, Tex tex, int a, int b, int c, V3[] wp, V3[] wn, float[] sx, float[] sy, float[] sz, MeshData m)
        {
            int minX = Math.Max(0, (int)Math.Floor(Math.Min(sx[a], Math.Min(sx[b], sx[c]))));
            int maxX = Math.Min(W - 1, (int)Math.Ceiling(Math.Max(sx[a], Math.Max(sx[b], sx[c]))));
            int minY = Math.Max(0, (int)Math.Floor(Math.Min(sy[a], Math.Min(sy[b], sy[c]))));
            int maxY = Math.Min(H - 1, (int)Math.Ceiling(Math.Max(sy[a], Math.Max(sy[b], sy[c]))));
            float area = (sx[b] - sx[a]) * (sy[c] - sy[a]) - (sx[c] - sx[a]) * (sy[b] - sy[a]);
            if (Math.Abs(area) < 1e-9f) return;
            float iza = 1 / sz[a], izb = 1 / sz[b], izc = 1 / sz[c];
            for (int y = minY; y <= maxY; y++)
                for (int x = minX; x <= maxX; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((sx[b] - px) * (sy[c] - py) - (sx[c] - px) * (sy[b] - py)) / area;
                    float w1 = ((sx[c] - px) * (sy[a] - py) - (sx[a] - px) * (sy[c] - py)) / area;
                    float w2 = 1 - w0 - w1;
                    if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                    float iz = w0 * iza + w1 * izb + w2 * izc;
                    float z = 1 / iz;
                    int i = y * W + x;
                    if (z >= Z[i]) continue;
                    Z[i] = z;
                    float p0 = w0 * iza * z, p1 = w1 * izb * z, p2 = w2 * izc * z;
                    V3 pos = wp[a] * p0 + wp[b] * p1 + wp[c] * p2;
                    V3 nrm = (wn[a] * p0 + wn[b] * p1 + wn[c] * p2).Normalized;
                    V2 uv = new V2(m.UV[a].X * p0 + m.UV[b].X * p1 + m.UV[c].X * p2, m.UV[a].Y * p0 + m.UV[b].Y * p1 + m.UV[c].Y * p2);
                    V3 col = Shade(it, tex, pos, nrm, uv);
                    Cr[i] = col.X; Cg[i] = col.Y; Cb[i] = col.Z;
                }
        }

        V3 Shade(Item it, Tex tex, V3 pos, V3 n, V2 uv)
        {
            MatDesc md = it.Mat;
            V3 albedo = new V3(Tex.SrgbToLin(md.Color.R), Tex.SrgbToLin(md.Color.G), Tex.SrgbToLin(md.Color.B));
            albedo = V3.Mul(albedo, it.Tint);
            if (tex != null) albedo = V3.Mul(albedo, tex.Sample(uv.X, uv.Y));
            V3 emis = new V3(Tex.SrgbToLin(md.Emission.R), Tex.SrgbToLin(md.Emission.G), Tex.SrgbToLin(md.Emission.B));
            if (md.Unlit) return albedo;
            V3 v = (CamPos - pos).Normalized;
            if (V3.Dot(n, v) < 0) n = -n * 1;   // seen from behind (thin pieces)
            V3 l = -SunDir;
            float ndl = Math.Max(0, V3.Dot(n, l));
            float sh = ndl > 0 ? ShadowAt(pos, n) : 0;
            float up = n.Y * 0.5f + 0.5f;
            V3 amb = V3.Lerp(GroundAmb, SkyAmb, up);
            float metal = md.Metal;
            V3 diffuseC = albedo * (1 - metal);
            V3 col = V3.Mul(diffuseC, amb + SunColor * (ndl * sh));
            // gloss highlight
            V3 h = (l + v).Normalized;
            float power = 4 + md.Smooth * md.Smooth * 300;
            float spec = (float)Math.Pow(Math.Max(0, V3.Dot(n, h)), power) * (0.04f + 0.9f * md.Smooth * md.Smooth) * (power + 8) / 40f;
            V3 specC = V3.Lerp(new V3(1, 1, 1), albedo, metal);
            col = col + V3.Mul(specC, SunColor) * (spec * sh);
            // reflections of sky and ground for metal and gloss
            V3 r = n * (2 * V3.Dot(n, v)) - v;
            float t = r.Y;
            V3 env = t > 0 ? V3.Lerp(new V3(0.85f, 0.88f, 0.92f), new V3(0.45f, 0.58f, 0.8f), (float)Math.Pow(t, 0.6)) : V3.Lerp(new V3(0.5f, 0.48f, 0.46f), new V3(0.2f, 0.19f, 0.18f), (float)Math.Pow(-t, 0.5));
            float fres = 0.04f + 0.6f * (float)Math.Pow(1 - Math.Max(0, V3.Dot(n, v)), 5);
            float envK = metal > 0 ? metal * (0.25f + 0.75f * md.Smooth) : fres * md.Smooth;
            col = col + V3.Mul(env, V3.Lerp(new V3(1, 1, 1), albedo, metal)) * envK;
            return col + emis;
        }

        // ---------------------------------------------------------------- shadows

        void BuildShadowMap()
        {
            _lz = SunDir;
            _lx = V3.Cross(new V3(0, 1, 0), _lz).Normalized;
            if (_lx.Length < 0.5f) _lx = new V3(1, 0, 0);
            _ly = V3.Cross(_lz, _lx).Normalized;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, minZ = float.MaxValue;
            var cache = new List<V3[]>();
            foreach (Item it in Items)
            {
                var pts = new V3[it.Mesh.P.Count];
                for (int i = 0; i < pts.Length; i++)
                {
                    V3 w = it.World.Point(it.Mesh.P[i]);
                    pts[i] = new V3(V3.Dot(w, _lx), V3.Dot(w, _ly), V3.Dot(w, _lz));
                    minX = Math.Min(minX, pts[i].X); maxX = Math.Max(maxX, pts[i].X);
                    minY = Math.Min(minY, pts[i].Y); maxY = Math.Max(maxY, pts[i].Y);
                    minZ = Math.Min(minZ, pts[i].Z);
                }
                cache.Add(pts);
            }
            _lMinX = minX; _lMinY = minY; _lMinZ = minZ;
            _lScale = (_smSize - 2) / Math.Max(maxX - minX, maxY - minY);
            _sm = new float[_smSize * _smSize];
            for (int i = 0; i < _sm.Length; i++) _sm[i] = float.MaxValue;
            for (int k = 0; k < Items.Count; k++)
            {
                Item it = Items[k];
                if (!it.Shadow) continue;
                V3[] p = cache[k];
                MeshData m = it.Mesh;
                for (int t = 0; t < m.T.Count; t += 3)
                {
                    V3 a = SmP(p[m.T[t]]), b = SmP(p[m.T[t + 1]]), c = SmP(p[m.T[t + 2]]);
                    int x0 = Math.Max(0, (int)Math.Min(a.X, Math.Min(b.X, c.X))), x1 = Math.Min(_smSize - 1, (int)Math.Ceiling(Math.Max(a.X, Math.Max(b.X, c.X))));
                    int y0 = Math.Max(0, (int)Math.Min(a.Y, Math.Min(b.Y, c.Y))), y1 = Math.Min(_smSize - 1, (int)Math.Ceiling(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
                    float area = (b.X - a.X) * (c.Y - a.Y) - (c.X - a.X) * (b.Y - a.Y);
                    if (Math.Abs(area) < 1e-9f) continue;
                    for (int y = y0; y <= y1; y++)
                        for (int x = x0; x <= x1; x++)
                        {
                            float px = x + 0.5f, py = y + 0.5f;
                            float w0 = ((b.X - px) * (c.Y - py) - (c.X - px) * (b.Y - py)) / area;
                            float w1 = ((c.X - px) * (a.Y - py) - (a.X - px) * (c.Y - py)) / area;
                            float w2 = 1 - w0 - w1;
                            if (w0 < 0 || w1 < 0 || w2 < 0) continue;
                            float z = w0 * a.Z + w1 * b.Z + w2 * c.Z;
                            int i = y * _smSize + x;
                            if (z < _sm[i]) _sm[i] = z;
                        }
                }
            }
        }

        V3 SmP(V3 l) { return new V3((l.X - _lMinX) * _lScale + 1, (l.Y - _lMinY) * _lScale + 1, l.Z); }

        float ShadowAt(V3 w, V3 n)
        {
            V3 p = w + n * 0.03f;
            V3 l = SmP(new V3(V3.Dot(p, _lx), V3.Dot(p, _ly), V3.Dot(p, _lz)));
            float lit = 0; int cnt = 0;
            for (int dy = -2; dy <= 2; dy++)
                for (int dx = -2; dx <= 2; dx++)
                {
                    int x = (int)l.X + dx * 2, y = (int)l.Y + dy * 2;
                    cnt++;
                    if (x < 0 || y < 0 || x >= _smSize || y >= _smSize) { lit++; continue; }
                    if (l.Z - 0.04f <= _sm[y * _smSize + x]) lit++;
                }
            return lit / cnt;
        }

        public void Save(string file)
        {
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                var row = new byte[W * 4];
                for (int y = 0; y < H; y++)
                {
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        row[x * 4] = To8(Cb[i]); row[x * 4 + 1] = To8(Cg[i]); row[x * 4 + 2] = To8(Cr[i]); row[x * 4 + 3] = 255;
                    }
                    Marshal.Copy(row, 0, data.Scan0 + y * data.Stride, W * 4);
                }
                bmp.UnlockBits(data);
                bmp.Save(file, ImageFormat.Png);
            }
        }

        static byte To8(float lin)
        {
            // gentle tone curve, then back to sRGB
            float c = lin / (1 + lin * 0.12f);
            c = (float)Math.Pow(Math.Max(0, c), 1 / 2.2);
            int v = (int)Math.Round(c * 255);
            return (byte)(v < 0 ? 0 : (v > 255 ? 255 : v));
        }

        public int BuiltUpgrades;

        bool HiddenOnFreshSave(Part p)
        {
            for (Part q = p; q != null; q = q.Parent)
            {
                if (q.Tag == null) continue;
                if (q.Tag == "never") return true;
                foreach (string t in q.Tag.Split(';'))
                {
                    if (t.StartsWith("upgrade:") && int.Parse(t.Substring(8)) > BuiltUpgrades) return true;
                    if (t.StartsWith("before:") && int.Parse(t.Substring(7)) <= BuiltUpgrades) return true;
                }
            }
            return false;
        }

        public void AddScene(SceneDesc s)
        {
            foreach (Part p in s.Parts)
            {
                if (p.Mesh == null) continue;
                if (HiddenOnFreshSave(p)) continue;   // fresh save: no upgrades built yet
                Items.Add(new Item { Mesh = p.Mesh, World = p.World, Mat = p.Material, Shadow = p.CastShadow });
            }
        }
    }

        public static class Program
    {
        public static int Main(string[] args)
        {
            if (args.Length < 3) { Console.WriteLine("Preview3D home <out.png> <texDir> [w h] | board <level.json> <out.png> <texDir> [w h]"); return 2; }
            var t0 = DateTime.Now;
            if (args[0] == "home")
            {
                int w = args.Length > 4 ? int.Parse(args[3]) : 540, h = args.Length > 4 ? int.Parse(args[4]) : 960;
                var r = new Renderer(w, h) { TexDir = args[2] };
                r.Background(delegate (float x, float y) { return V3.Lerp(new V3(0.08f, 0.33f, 0.82f), new V3(0.45f, 0.75f, 0.95f), y); });
                SceneDesc s = HomeScene.Build(1);
                r.AddScene(s);
                r.CamEuler = new V3(14, 0, 0);
                r.CamPos = args.Length > 6 ? new V3(0, float.Parse(args[5], System.Globalization.CultureInfo.InvariantCulture), float.Parse(args[6], System.Globalization.CultureInfo.InvariantCulture)) : new V3(0, 5.6f, -21.5f);
                r.Fov = 30;
                r.Render();
                r.Save(args[1]);
                var stat = new Dictionary<string, int>();
                foreach (Part p in s.Parts) if (p.Mesh != null) { int v; stat.TryGetValue(p.MeshKey, out v); stat[p.MeshKey] = v + p.Mesh.TriangleCount; }
                var keys = new List<string>(stat.Keys); keys.Sort(delegate (string x, string y) { return stat[y].CompareTo(stat[x]); });
                for (int i = 0; i < Math.Min(14, keys.Count); i++) Console.WriteLine("  " + keys[i] + ": " + stat[keys[i]]);
                Console.WriteLine("home: " + s.Parts.Count + " parts, " + s.TriangleCount + " triangles, " + (DateTime.Now - t0).TotalSeconds.ToString("0.0") + " s");
                return 0;
            }
            if (args[0] == "board")
            {
                int w = args.Length > 5 ? int.Parse(args[4]) : 540, h = args.Length > 5 ? int.Parse(args[5]) : 960;
                LevelDef L = LevelDef.FromJson(File.ReadAllText(args[1]));
                if (args.Length > 7) { BoardScene.TopPx = float.Parse(args[6]); BoardScene.BottomPx = float.Parse(args[7]); }
                var r = new Renderer(w, h) { TexDir = args[3] };
                r.SunDir = new V3(0.35f, -0.55f, 0.75f).Normalized;
                r.Background(delegate (float x, float y) { return new V3(0.05f, 0.25f, 0.27f); });
                int tris = BoardScene.Add(r, L);
                r.Render();
                r.Save(args[2]);
                Console.WriteLine("board: " + tris + " triangles, " + (DateTime.Now - t0).TotalSeconds.ToString("0.0") + " s");
                return 0;
            }
            return 2;
        }
    }

    /// <summary>Lays out a level the way Board.cs does in Unity (kept in step by hand).</summary>
    public static class BoardScene
    {
        public static float TopPx, BottomPx; // screen pixels the interface covers at the top and bottom
        public static int Add(Renderer r, LevelDef L)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            long a = long.MaxValue, b = long.MaxValue, c = long.MinValue, d = long.MinValue;
            s.ExpandBounds(ref a, ref b, ref c, ref d);
            float x0 = a / 1000f - 0.9f, y0 = b / 1000f - 0.9f, x1 = c / 1000f + 0.9f, y1 = d / 1000f + 0.9f;
            if (L.Frame != null) { x0 = Math.Min(x0, L.Frame[0] / 1000f - 0.4f); y0 = Math.Min(y0, L.Frame[1] / 1000f - 0.4f); x1 = Math.Max(x1, L.Frame[2] / 1000f + 0.4f); y1 = Math.Max(y1, L.Frame[3] / 1000f + 0.4f); }
            int tris = 0;
            var hx = new float[s.Holes.Length]; var hy = new float[s.Holes.Length];
            for (int i = 0; i < hx.Length; i++) { hx[i] = s.Holes[i].X / 1000f; hy[i] = s.Holes[i].Y / 1000f; }
            MatDesc boardMat = PieceLooks.Board, rimMat = PieceLooks.Rim, wall = PieceLooks.Wall, metal = PieceLooks.Screw, backing = PieceLooks.HoleBack;
            float cell = 0.045f;
            MeshData bb = PieceMeshes.BoardBase(x0, y0, x1, y1, 0.55f, hx, hy, 0.08f);
            MeshData rim = PieceMeshes.BoardRim(x0 - 0.05f, y0 - 0.05f, x1 + 0.05f, y1 + 0.05f, 0.6f, cell);
            r.Items.Add(new Item { Mesh = bb, World = Mat.Identity, Mat = boardMat });
            r.Items.Add(new Item { Mesh = rim, World = Mat.Identity, Mat = rimMat });
            MeshData back = MeshGen.Quad(x1 - x0, y1 - y0);
            r.Items.Add(new Item { Mesh = back, World = Mat.TRS(new V3((x0 + x1) / 2, (y0 + y1) / 2, 0.01f), V3.Zero, V3.One), Mat = backing, Shadow = false });
            MeshData wallQ = MeshGen.Quad(1, 1);
            UV.Planar(wallQ, new V3(1, 0, 0), new V3(0, 1, 0), -0.5f, -0.5f, 0.125f, 0.125f);
            r.Items.Add(new Item { Mesh = wallQ, World = Mat.TRS(new V3((x0 + x1) / 2, (y0 + y1) / 2 + 2, 1.2f), V3.Zero, new V3(40, 60, 1)), Mat = wall });
            tris += bb.TriangleCount + rim.TriangleCount;
            for (int i = 0; i < L.Planks.Length; i++)
            {
                float g;
                MeshData pm = PieceMeshes.Plank(L.Planks[i], cell, out g);
                MatDesc mat = PieceLooks.Plank(L.Planks[i].Tone);
                r.Items.Add(new Item { Mesh = pm, World = Mat.TRS(new V3(0, 0, PieceSizes.PlankBackZ(L.Planks[i].Layer)), V3.Zero, V3.One), Mat = mat });
                tris += pm.TriangleCount;
            }
            MeshData screw = PieceMeshes.ScrewIntoBoard(28, true);
            // gold screws in the frame corners and Maple peeking over the top, as in Board.cs
            float rimTop = -(PieceSizes.BoardThickness + PieceSizes.RimHeight), ci = PieceSizes.RimWidth * 0.5f;
            float[] cxs = { x0 + ci, x1 - ci, x0 + ci, x1 - ci }, cys = { y0 + ci, y0 + ci, y1 - ci, y1 - ci };
            for (int i = 0; i < 4; i++)
                r.Items.Add(new Item { Mesh = screw, World = Mat.TRS(new V3(cxs[i], cys[i], rimTop + 0.02f), new V3(0, 0, 20 + i * 35), V3.One * 0.62f), Mat = PieceLooks.GoldScrew });
            var bd = new SceneDesc();
            BeaverModel.Build(bd, null, "Peek", new V3(x0 + 1.9f, y1 - 0.45f, 0.55f), 8, 1.05f, 1);
            foreach (Part p in bd.Parts) { if (p.Name == "Peek/ArmL") p.Euler = new V3(0, 0, -128); if (p.Name == "Peek/ArmR") p.Euler = new V3(0, 0, 128); } // arms up, as BeaverRig poses them
            r.AddScene(bd);
            for (int i = 0; i < s.ScrewHole.Length; i++)
            {
                Pt h = s.Holes[s.ScrewHole[i]];
                int top = -1;
                for (int p = 0; p < L.Planks.Length; p++)
                    if (s.PlankHasHoleAt(p, h) && L.Planks[p].Layer > top) top = L.Planks[p].Layer;
                float z = top >= 0 ? PieceSizes.PlankTopZ(top) : -PieceSizes.BoardThickness;
                r.Items.Add(new Item { Mesh = screw, World = Mat.TRS(new V3(h.X / 1000f, h.Y / 1000f, z), new V3(0, 0, i * 37), V3.One), Mat = metal });
                tris += screw.TriangleCount;
            }
            // camera: slightly below, looking a little up the board, like the game
            float cx = (x0 + x1) / 2, cy;
            // fit the frame (plus room for Maple) between the top bar and the booster tray
            float aspect = r.W / (float)r.H, free = 1 - (TopPx + BottomPx) / r.H;
            float fy1 = y1 + 1.2f;
            float size = Math.Max((x1 - x0 + 0.3f) / aspect, (fy1 - y0) / free) * 1.04f;
            cy = (y0 + fy1) / 2 + size * (TopPx - BottomPx) / (2 * r.H);
            float dist = size * 0.5f / (float)Math.Tan(30 * Math.PI / 360);
            float tilt = 8;
            r.Fov = 30;
            r.CamEuler = new V3(-tilt, 0, 0);
            float rad = tilt * (float)Math.PI / 180;
            r.CamPos = new V3(cx, cy - dist * (float)Math.Sin(rad), -dist * (float)Math.Cos(rad));
            return tris;
        }
    }
}
