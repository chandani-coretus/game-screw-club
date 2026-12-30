// Screw Club - logo concept generator (Phase 1).
//   LogoGen.exe <outDir> <fontDir>
// Draws three original logo concepts as chunky 3D lettering with a metal screw built in,
// plus a readability sheet that shows every concept at large, medium and small size.
// Everything is drawn at 2x and scaled down, so edges stay smooth.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using System.Runtime.InteropServices;
using ScrewClub.ArtGen;

namespace ScrewClub.LogoGen
{
    // A signed distance grid: negative inside the shape, in pixels.
    public sealed class Field
    {
        public readonly int W, H;
        public readonly float[] D;
        public Field(int w, int h) { W = w; H = h; D = new float[w * h]; }

        public float At(int x, int y)
        {
            if (x < 0) x = 0; else if (x >= W) x = W - 1;
            if (y < 0) y = 0; else if (y >= H) y = H - 1;
            return D[y * W + x];
        }

        public static Field FromFunc(int w, int h, Func<float, float, float> sdf)
        {
            var f = new Field(w, h);
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) f.D[y * w + x] = sdf(x + 0.5f, y + 0.5f);
            return f;
        }

        public static Field Union(Field a, Field b)
        {
            var f = new Field(a.W, a.H);
            for (int i = 0; i < f.D.Length; i++) f.D[i] = Math.Min(a.D[i], b.D[i]);
            return f;
        }

        /// <summary>Box-blurred copy (smooths pixel steps before working out the bevel lighting).</summary>
        public Field Blur(int r, int passes)
        {
            var a = new float[D.Length]; Array.Copy(D, a, D.Length);
            var b = new float[D.Length];
            for (int p = 0; p < passes; p++)
            {
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float s = 0; int n = 0;
                        for (int k = -r; k <= r; k++) { int xx = x + k; if (xx < 0 || xx >= W) continue; s += a[y * W + xx]; n++; }
                        b[y * W + x] = s / n;
                    }
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        float s = 0; int n = 0;
                        for (int k = -r; k <= r; k++) { int yy = y + k; if (yy < 0 || yy >= H) continue; s += b[yy * W + x]; n++; }
                        a[y * W + x] = s / n;
                    }
            }
            var f = new Field(W, H); Array.Copy(a, f.D, a.Length);
            return f;
        }

        public Field Offset(float by)
        {
            var f = new Field(W, H);
            for (int i = 0; i < D.Length; i++) f.D[i] = D[i] - by;
            return f;
        }

        /// <summary>Exact distance field of a filled path (Felzenszwalb distance transform).</summary>
        public static Field FromPath(GraphicsPath path, int w, int h)
        {
            var inside = new bool[w * h];
            using (var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.None;
                    g.Clear(Color.Transparent);
                    g.FillPath(Brushes.White, path);
                }
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var bytes = new byte[w * 4];
                for (int y = 0; y < h; y++)
                {
                    Marshal.Copy(data.Scan0 + y * data.Stride, bytes, 0, w * 4);
                    for (int x = 0; x < w; x++) inside[y * w + x] = bytes[x * 4 + 3] > 127;
                }
                bmp.UnlockBits(data);
            }
            float[] dOut = Edt(inside, w, h, true);
            float[] dIn = Edt(inside, w, h, false);
            var f = new Field(w, h);
            for (int i = 0; i < f.D.Length; i++)
                f.D[i] = inside[i] ? -((float)Math.Sqrt(dIn[i]) - 0.5f) : (float)Math.Sqrt(dOut[i]) - 0.5f;
            return f;
        }

        // squared distance to the nearest pixel whose inside-flag equals 'target'
        private static float[] Edt(bool[] inside, int w, int h, bool target)
        {
            const float INF = 1e20f;
            var g = new float[w * h];
            for (int i = 0; i < g.Length; i++) g[i] = inside[i] == target ? 0 : INF;
            int n = Math.Max(w, h);
            var f = new float[n]; var d = new float[n]; var z = new float[n + 1]; var v = new int[n];
            for (int x = 0; x < w; x++)
            {
                for (int y = 0; y < h; y++) f[y] = g[y * w + x];
                Edt1(f, h, d, v, z);
                for (int y = 0; y < h; y++) g[y * w + x] = d[y];
            }
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++) f[x] = g[y * w + x];
                Edt1(f, w, d, v, z);
                for (int x = 0; x < w; x++) g[y * w + x] = d[x];
            }
            return g;
        }

        private static void Edt1(float[] f, int n, float[] d, int[] v, float[] z)
        {
            int k = 0;
            v[0] = 0; z[0] = float.MinValue; z[1] = float.MaxValue;
            for (int q = 1; q < n; q++)
            {
                float s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2f * q - 2f * v[k]);
                while (s <= z[k])
                {
                    k--;
                    s = ((f[q] + q * q) - (f[v[k]] + v[k] * v[k])) / (2f * q - 2f * v[k]);
                }
                k++;
                v[k] = q; z[k] = s; z[k + 1] = float.MaxValue;
            }
            k = 0;
            for (int q = 0; q < n; q++)
            {
                while (z[k + 1] < q) k++;
                float dq = q - v[k];
                d[q] = dq * dq + f[v[k]];
            }
        }
    }

    // One part of the logo (a word, a screw, a plank) with its own face look and thickness.
    public sealed class Layer
    {
        public Field Face;
        public int Depth = 30;                     // 3D thickness in pixels (downwards)
        public C3 SideTop = C3.Rgb(150, 72, 26), SideBottom = C3.Rgb(96, 44, 18);
        public float Bevel = 16;
        public bool HardEdgeLine = true;           // thin dark line between face and side
        // colour of the face at (x, y), given the bevel normal
        public Func<float, float, float, float, float, float, C3> Shade;
    }

    public static class Logo
    {
        public const int SS = 2;                   // supersampling
        public static PrivateFontCollection Fonts;
        public static FontFamily Lilita;
        public static readonly C3 Ink = C3.Rgb(62, 30, 14);       // outline (dark chocolate)

        // ------------------------------------------------------------------ text layout

        /// <summary>A word built letter by letter with tight spacing, optional per-letter tilt and bounce.</summary>
        public static GraphicsPath Word(string text, float em, float tracking, float[] tilt, float[] lift, out RectangleF bounds)
        {
            var all = new GraphicsPath();
            float pen = 0;
            var fmt = StringFormat.GenericTypographic;
            for (int i = 0; i < text.Length; i++)
            {
                var p = new GraphicsPath();
                p.AddString(text[i].ToString(), Lilita, 0, em, PointF.Empty, fmt);
                RectangleF b = p.GetBounds();
                var m = new Matrix();
                float t = tilt != null && i < tilt.Length ? tilt[i] : 0;
                float l = lift != null && i < lift.Length ? lift[i] : 0;
                m.Translate(pen - b.Left, -l);
                m.RotateAt(t, new PointF(b.Left + b.Width / 2, b.Top + b.Height / 2));
                p.Transform(m);
                all.AddPath(p, false);
                pen += b.Width + tracking;
            }
            bounds = all.GetBounds();
            return all;
        }

        public static void Place(GraphicsPath p, RectangleF b, float cx, float cy)
        {
            var m = new Matrix();
            m.Translate(cx - (b.Left + b.Width / 2), cy - (b.Top + b.Height / 2));
            p.Transform(m);
        }

        // ------------------------------------------------------------------ shading helpers

        static float Sm(float e0, float e1, float x)
        {
            float t = Canvas.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3 - 2 * t);
        }

        static void Norm(ref float x, ref float y, ref float z)
        {
            float l = (float)Math.Sqrt(x * x + y * y + z * z);
            if (l < 1e-6f) { x = 0; y = 0; z = 1; return; }
            x /= l; y /= l; z /= l;
        }

        // light from the upper left, a little in front
        static readonly float Lx = -0.42f, Ly = -0.78f, Lz = 0.62f;

        /// <summary>Glossy candy/plastic face with a vertical colour gradient (top..bottom in pixels).</summary>
        public static Func<float, float, float, float, float, float, C3> Glossy(C3 top, C3 bottom, float y0, float y1, float bevel)
        {
            return delegate (float x, float y, float sd, float nx, float ny, float nz)
            {
                float t = Canvas.Clamp01((y - y0) / (y1 - y0));
                C3 baseC = C3.Lerp(top, bottom, t);
                float dif = Math.Max(0, nx * Lx + ny * Ly + nz * Lz);
                float hx = Lx, hy = Ly, hz = Lz + 1; Norm(ref hx, ref hy, ref hz);
                float spec = (float)Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 36) * 0.55f;
                C3 c = baseC * (0.58f + 0.5f * dif);
                float gloss = Sm(0.46f, 0.12f, t) * Sm(-bevel * 0.5f, -bevel * 1.5f, sd) * 0.2f;
                c = c + new C3(1, 1, 1) * (spec + gloss);
                return Canvas.Sat(c);
            };
        }

        /// <summary>Polished wood face: real grain, warm varnish shine.</summary>
        public static Func<float, float, float, float, float, float, C3> Varnished(C3 light, C3 dark, int seed, float y0, float y1, float bevel)
        {
            return delegate (float x, float y, float sd, float nx, float ny, float nz)
            {
                float t = Canvas.Clamp01((y - y0) / (y1 - y0));
                C3 grain = Wood.Grain(x * 0.6f, y * 0.6f, light, dark, seed, 0.05f);
                grain = grain * (1.08f - 0.2f * t);
                float dif = Math.Max(0, nx * Lx + ny * Ly + nz * Lz);
                float hx = Lx, hy = Ly, hz = Lz + 1; Norm(ref hx, ref hy, ref hz);
                float spec = (float)Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 30) * 0.45f;
                float gloss = Sm(0.42f, 0.1f, t) * Sm(-bevel * 0.5f, -bevel * 1.5f, sd) * 0.16f;
                return Canvas.Sat(grain * (0.6f + 0.48f * dif) + new C3(1, 0.95f, 0.85f) * (spec + gloss));
            };
        }

        /// <summary>Chrome: reflects a bright sky above the horizon and a dark floor below it.</summary>
        public static C3 Chrome(float nx, float ny, float nz, float warm)
        {
            Norm(ref nx, ref ny, ref nz);
            float ry = 2 * nz * ny;                       // reflected view ray (image y down)
            float up = -ry;
            C3 c;
            if (up > 0.02f)
                c = C3.Lerp(C3.Rgb(236, 242, 250), C3.Rgb(150, 172, 205), (float)Math.Pow(Canvas.Clamp01(up), 0.7));
            else if (up > -0.06f)
                c = C3.Lerp(C3.Rgb(150, 154, 166), C3.Rgb(236, 242, 250), Sm(-0.06f, 0.02f, up));
            else
                c = C3.Lerp(C3.Rgb(150, 154, 166), C3.Rgb(92, 96, 108), (float)Math.Pow(Canvas.Clamp01(-up), 0.6));
            float hx = Lx, hy = Ly, hz = Lz + 1; Norm(ref hx, ref hy, ref hz);
            float spec = (float)Math.Pow(Math.Max(0, nx * hx + ny * hy + nz * hz), 80) * 0.9f;
            if (warm > 0) c = C3.Lerp(c, new C3(c.R * 1.05f, c.G * 0.86f, c.B * 0.5f), warm);
            return Canvas.Sat(c + new C3(1, 1, 1) * spec);
        }

        // ------------------------------------------------------------------ screw pieces

        static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            return Shapes.Capsule(x, y, ax, ay, bx, by, r);
        }

        /// <summary>Phillips cross slot (distance field) for a head at (cx, cy) radius R.</summary>
        public static float Slot(float x, float y, float cx, float cy, float R, float angDeg)
        {
            float a = angDeg * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            float L = R * 0.6f, wd = R * 0.15f;
            float d1 = Capsule(x, y, cx - c * L, cy - s * L, cx + c * L, cy + s * L, wd);
            float d2 = Capsule(x, y, cx + s * L, cy - c * L, cx - s * L, cy + c * L, wd);
            return Math.Min(d1, d2);
        }

        /// <summary>Shiny screw head face: domed chrome with a dark cross slot.</summary>
        public static Func<float, float, float, float, float, float, C3> ScrewHeadShade(float cx, float cy, float R, float ang, float warm)
        {
            return delegate (float x, float y, float sd, float nx, float ny, float nz)
            {
                float px = (x - cx) / R, py = (y - cy) / R;
                float r2 = Math.Min(1, px * px + py * py);
                float hx = px * 0.75f, hy = py * 0.75f, hz = (float)Math.Sqrt(Math.Max(0.02, 1 - r2 * 0.56));
                C3 c = Chrome(hx, hy, hz, warm);
                float slot = Slot(x, y, cx, cy, R, ang);
                if (slot < 1.5f)
                {
                    // inside the slot: dark, with the far (lower-right) wall catching light
                    float wall = Slot(x - R * 0.06f, y - R * 0.08f, cx, cy, R, ang);
                    C3 dark = warm > 0 ? C3.Rgb(60, 40, 12) : C3.Rgb(30, 32, 40);
                    C3 lit = warm > 0 ? C3.Rgb(170, 120, 40) : C3.Rgb(120, 126, 140);
                    C3 sc = wall > 0 ? lit : dark;
                    float a = Canvas.Clamp01(0.5f - slot);
                    c = C3.Lerp(c, sc, a);
                }
                // darker rim
                float rim = Sm(0.84f, 1.0f, (float)Math.Sqrt(r2));
                c = C3.Lerp(c, c * 0.55f, rim * 0.6f);
                return c;
            };
        }

        /// <summary>Threaded shaft running from (cx, top) down to (cx, bottom), pointed tip.</summary>
        public static float ShaftSdf(float x, float y, float cx, float top, float bottom, float hw)
        {
            float tip = hw * 1.5f;
            float body = Shapes.RoundRect(x, y, cx, (top + bottom - tip) / 2, hw, (bottom - tip - top) / 2, hw * 0.2f);
            float[] px = { cx - hw, cx + hw, cx };
            float[] py = { bottom - tip - 1, bottom - tip - 1, bottom };
            float t = Shapes.Polygon(x, y, px, py);
            return Math.Min(body, t);
        }

        public static Func<float, float, float, float, float, float, C3> ShaftShade(float cx, float hw, float pitch, float warm)
        {
            return delegate (float x, float y, float sd, float nx, float ny, float nz)
            {
                float u = Math.Max(-1, Math.Min(1, (x - cx) / hw));
                float phase = (y + (x - cx) * 0.45f) / pitch;
                float fr = phase - (float)Math.Floor(phase);
                float ridge = fr < 0.5f ? fr * 2 : 2 - fr * 2;         // triangle wave 0..1..0
                float tx = u, ty = (ridge - 0.5f) * 1.5f, tz = (float)Math.Sqrt(Math.Max(0.05, 1 - u * u));
                C3 c = Chrome(tx, ty, tz, warm);
                float groove = Sm(0.25f, 0.0f, ridge);
                return C3.Lerp(c, c * 0.45f, groove * 0.7f);
            };
        }

        // ------------------------------------------------------------------ compositing

        /// <summary>Extrudes a field downwards: inside if any point up to 'depth' pixels above is inside.
        /// k receives how far down from the face each extruded pixel is.</summary>
        static Field Extrude(Field f, int depth, out float[] k)
        {
            var e = new Field(f.W, f.H);
            k = new float[f.D.Length];
            for (int x = 0; x < f.W; x++)
                for (int y = 0; y < f.H; y++)
                {
                    float best = f.D[y * f.W + x];
                    int bk = 0;
                    for (int s = 1; s <= depth && y - s >= 0; s++)
                    {
                        float v = f.D[(y - s) * f.W + x];
                        if (v < best) { best = v; bk = s; }
                        if (best < -2) break;
                    }
                    e.D[y * f.W + x] = best;
                    k[y * f.W + x] = bk;
                }
            return e;
        }

        static float Cov(float sd) { return Canvas.Clamp01(0.5f - sd); }

        /// <summary>Draws the layers as one logo: soft shadow, one shared outline, then each layer's side and face.</summary>
        public static void Compose(Canvas c, List<Layer> layers, float outline, float shadowDy, float shadowBlur, float shadowOpacity)
        {
            int W = c.W, H = c.H;
            var ext = new List<Field>();
            var ks = new List<float[]>();
            Field union = null;
            foreach (Layer L in layers)
            {
                float[] k;
                Field e = Extrude(L.Face, L.Depth, out k);
                ext.Add(e); ks.Add(k);
                union = union == null ? e : Field.Union(union, e);
            }
            Field ol = union.Offset(outline);
            // soft shadow under everything
            int sdy = (int)shadowDy;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = ol.At(x, y - sdy);
                    float a = Sm(shadowBlur, -shadowBlur, d) * shadowOpacity;
                    if (a > 0.003f) c.Blend(x, y, C3.Rgb(40, 22, 10), a);
                }
            for (int i = 0; i < W * H; i++)
            {
                float a = Cov(ol.D[i]);
                if (a > 0) c.Blend(i % W, i / W, Ink, a);
            }
            for (int li = 0; li < layers.Count; li++)
            {
                Layer L = layers[li];
                Field e = ext[li]; float[] k = ks[li];
                Field f = L.Face;
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float ae = Cov(e.D[i]);
                        if (ae <= 0) continue;
                        float tk = L.Depth > 0 ? k[i] / L.Depth : 0;
                        C3 side = C3.Lerp(L.SideTop, L.SideBottom, tk);
                        // slight shading across: darker towards the outline
                        side = side * (0.85f + 0.15f * Sm(0, -10, e.D[i]));
                        c.Blend(x, y, side, ae);
                        if (L.HardEdgeLine)
                        {
                            float al = Cov(f.D[i] - 2.5f * SS) * ae;
                            if (al > 0) c.Blend(x, y, L.SideBottom * 0.75f, al);
                        }
                    }
                float bev = L.Bevel;
                Field fb = f.Blur(2 * SS, 2);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        int i = y * W + x;
                        float af = Cov(f.D[i]);
                        if (af <= 0) continue;
                        float gx = Prof(fb.At(x + 1, y), bev) - Prof(fb.At(x - 1, y), bev);
                        float gy = Prof(fb.At(x, y + 1), bev) - Prof(fb.At(x, y - 1), bev);
                        float nx = -gx * 0.5f * bev * 0.9f, ny = -gy * 0.5f * bev * 0.9f, nz = 1;
                        Norm(ref nx, ref ny, ref nz);
                        C3 col = L.Shade(x + 0.5f, y + 0.5f, f.D[i], nx, ny, nz);
                        c.Blend(x, y, col, af);
                    }
            }
        }

        // rounded bevel profile 0 (edge) .. 1 (flat top)
        static float Prof(float sd, float bevel)
        {
            float h = Canvas.Clamp01(-sd / bevel);
            float u = 1 - h;
            return (float)Math.Sqrt(Math.Max(0, 1 - u * u));
        }

        public static Canvas Downsample(Canvas big, int k)
        {
            var c = new Canvas(big.W / k, big.H / k);
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float r = 0, g = 0, b = 0, a = 0;
                    for (int j = 0; j < k; j++)
                        for (int i = 0; i < k; i++)
                        {
                            int s = (y * k + j) * big.W + (x * k + i);
                            float sa = big.A[s];
                            r += big.R[s] * sa; g += big.G[s] * sa; b += big.B[s] * sa; a += sa;
                        }
                    int d = y * c.W + x;
                    if (a > 0) { c.R[d] = r / a; c.G[d] = g / a; c.B[d] = b / a; }
                    c.A[d] = a / (k * k);
                }
            return c;
        }
    }

    public static partial class Program
    {
        const int W = 1024 * Logo.SS, H = 640 * Logo.SS;

        public static int Main(string[] args)
        {
            if (args.Length < 2) { Console.WriteLine("LogoGen <outDir> <fontDir>"); return 2; }
            string dir = args[0];
            Directory.CreateDirectory(dir);
            Logo.Fonts = new PrivateFontCollection();
            foreach (string f in Directory.GetFiles(args[1], "*.ttf")) Logo.Fonts.AddFontFile(f);
            foreach (FontFamily fam in Logo.Fonts.Families) if (fam.Name.StartsWith("Lilita")) Logo.Lilita = fam;
            if (Logo.Lilita == null) { Console.WriteLine("Lilita One font not found in " + args[1]); return 3; }

            if (args.Length > 3 && args[2] == "final") return Final(args[0], args[3]);
            var files = new List<string>();
            files.Add(Save(ConceptA(), Path.Combine(dir, "logo_concept_A.png")));
            files.Add(Save(ConceptB(), Path.Combine(dir, "logo_concept_B.png")));
            files.Add(Save(ConceptC(), Path.Combine(dir, "logo_concept_C.png")));
            ReadabilitySheet(files, Path.Combine(dir, "logo_concepts_readability.png"));
            Console.WriteLine("Logo concepts written to " + dir);
            return 0;
        }

        static string Save(Canvas big, string file)
        {
            Canvas c = Logo.Downsample(big, Logo.SS);
            c.Save(file);
            Console.WriteLine("  " + file);
            return file;
        }

        static float S(float v) { return v * Logo.SS; }

        // ------------------------------------------------------------------ Concept A: the L is a screw

        // "SCREW" in glossy orange over "CLUB" in cream; the stem of the L is a real chrome screw
        // driven into the letter's foot. Strong, warm, closest to the target screens.
        static Canvas ConceptA()
        {
            var c = new Canvas(W, H);
            var layers = new List<Layer>();

            RectangleF b1;
            GraphicsPath top = Logo.Word("SCREW", S(250), S(-6), new float[] { -5, -2, 1, 3, 6 }, new float[] { 0, S(10), S(14), S(10), 0 }, out b1);
            Logo.Place(top, b1, W / 2f, S(170));
            b1 = top.GetBounds();
            var lTop = new Layer();
            lTop.Face = Field.FromPath(top, W, H).Offset(S(3));
            lTop.Depth = (int)S(20); lTop.Bevel = S(9);
            lTop.SideTop = C3.Rgb(196, 92, 22); lTop.SideBottom = C3.Rgb(128, 52, 14);
            lTop.Shade = Logo.Glossy(C3.Rgb(255, 205, 92), C3.Rgb(244, 132, 30), b1.Top, b1.Bottom, lTop.Bevel);
            layers.Add(lTop);

            // second line: C [screw-L] U B
            float em = S(240), baseY = S(430);
            RectangleF bc, bub;
            GraphicsPath pc = Logo.Word("C", em, 0, new float[] { -4 }, null, out bc);
            GraphicsPath pub = Logo.Word("UB", em, S(-6), new float[] { 2, 5 }, null, out bub);
            float lWidth = S(150), gap = S(8);
            float total = bc.Width + gap + lWidth + gap + bub.Width;
            float x0 = W / 2f - total / 2f;
            Logo.Place(pc, bc, x0 + bc.Width / 2, baseY);
            Logo.Place(pub, bub, x0 + bc.Width + gap + lWidth + gap + bub.Width / 2, baseY);
            bc = pc.GetBounds();
            float lx = x0 + bc.Width + gap;              // left edge of the L
            float capTop = bc.Top + S(4), capBot = bc.Bottom - S(4);

            // L foot: a cream block the screw goes into
            float footH = S(62);
            Func<float, float, float> footSdf = delegate (float x, float y)
            { return Shapes.RoundRect(x, y, lx + lWidth * 0.55f, capBot - footH / 2, lWidth * 0.55f, footH / 2, S(14)); };
            GraphicsPath words2 = new GraphicsPath();
            words2.AddPath(pc, false); words2.AddPath(pub, false);
            RectangleF b2 = words2.GetBounds();
            Field f2 = Field.Union(Field.FromPath(words2, W, H).Offset(S(3)), Field.FromFunc(W, H, footSdf));
            var lBot = new Layer();
            lBot.Face = f2; lBot.Depth = (int)S(20); lBot.Bevel = S(9);
            lBot.SideTop = C3.Rgb(214, 150, 80); lBot.SideBottom = C3.Rgb(150, 90, 40);
            lBot.Shade = Logo.Glossy(C3.Rgb(255, 250, 232), C3.Rgb(244, 218, 168), b2.Top, b2.Bottom, lBot.Bevel);
            layers.Add(lBot);

            // the screw: head at cap height, threaded shaft down into the foot
            float scx = lx + S(40), headR = S(44), headY = capTop + headR * 0.7f;
            float shaftHw = S(19);
            var shaft = new Layer();
            shaft.Face = Field.FromFunc(W, H, delegate (float x, float y) { return Logo.ShaftSdf(x, y, scx, headY, capBot - footH * 0.35f, shaftHw); });
            shaft.Depth = (int)S(6); shaft.Bevel = S(4); shaft.HardEdgeLine = false;
            shaft.SideTop = C3.Rgb(90, 92, 104); shaft.SideBottom = C3.Rgb(60, 62, 72);
            shaft.Shade = Logo.ShaftShade(scx, shaftHw, S(15), 0);
            layers.Add(shaft);
            var head = new Layer();
            head.Face = Field.FromFunc(W, H, delegate (float x, float y) { return Shapes.Circle(x, y, scx, headY, headR); });
            head.Depth = (int)S(12); head.Bevel = S(8); head.HardEdgeLine = false;
            head.SideTop = C3.Rgb(120, 124, 136); head.SideBottom = C3.Rgb(70, 72, 84);
            head.Shade = Logo.ScrewHeadShade(scx, headY, headR, 22, 0);
            layers.Add(head);

            Logo.Compose(c, layers, S(11), S(14), S(16), 0.35f);
            return c;
        }

        // ------------------------------------------------------------------ Concept B: plank banner

        // "SCREW" in polished honey wood with real grain, sitting on a chunky red plank that carries
        // "CLUB" and is fixed with two chrome screws. Feels like a workshop sign.
        static Canvas ConceptB() { return ConceptB(true); }

        static Canvas ConceptB(bool screws)
        {
            var c = new Canvas(W, H);
            var layers = new List<Layer>();

            // plank (behind CLUB), slightly tilted
            float pcx = W / 2f, pcy = S(440), phw = S(330), phh = S(92), ang = -3f;
            float ca = (float)Math.Cos(ang * Math.PI / 180), sa = (float)Math.Sin(ang * Math.PI / 180);
            Func<float, float, float> plankSdf = delegate (float x, float y)
            {
                float dx = x - pcx, dy = y - pcy;
                float rx = dx * ca + dy * sa, ry = -dx * sa + dy * ca;
                return Shapes.RoundRect(rx, ry, 0, 0, phw, phh, S(44));
            };
            var plank = new Layer();
            plank.Face = Field.FromFunc(W, H, plankSdf);
            plank.Depth = (int)S(22); plank.Bevel = S(12);
            plank.SideTop = C3.Rgb(150, 36, 30); plank.SideBottom = C3.Rgb(100, 22, 20);
            plank.Shade = Logo.Varnished(C3.Rgb(236, 84, 66), C3.Rgb(190, 50, 42), 7, pcy - phh, pcy + phh, plank.Bevel);
            layers.Add(plank);

            RectangleF b1;
            GraphicsPath top = Logo.Word("SCREW", S(262), S(-4), new float[] { -3, -1, 0, 1, 3 }, new float[] { 0, S(8), S(11), S(8), 0 }, out b1);
            Logo.Place(top, b1, W / 2f, S(180));
            b1 = top.GetBounds();
            var lTop = new Layer();
            lTop.Face = Field.FromPath(top, W, H).Offset(S(3));
            lTop.Depth = (int)S(24); lTop.Bevel = S(10);
            lTop.SideTop = C3.Rgb(150, 86, 34); lTop.SideBottom = C3.Rgb(98, 52, 20);
            lTop.Shade = Logo.Varnished(C3.Rgb(255, 214, 140), C3.Rgb(214, 140, 62), 3, b1.Top, b1.Bottom, lTop.Bevel);
            layers.Add(lTop);

            RectangleF b2;
            GraphicsPath club = Logo.Word("CLUB", S(170), S(4), new float[] { -3, -3, -3, -3 }, null, out b2);
            Logo.Place(club, b2, pcx, pcy - S(4));
            b2 = club.GetBounds();
            var lClub = new Layer();
            lClub.Face = Field.FromPath(club, W, H).Offset(S(2));
            lClub.Depth = (int)S(10); lClub.Bevel = S(7);
            lClub.SideTop = C3.Rgb(210, 170, 120); lClub.SideBottom = C3.Rgb(160, 120, 80);
            lClub.Shade = Logo.Glossy(C3.Rgb(255, 252, 238), C3.Rgb(246, 226, 186), b2.Top, b2.Bottom, lClub.Bevel);
            layers.Add(lClub);

            // two screws through the plank ends
            foreach (float side in (screws ? new float[] { -1, 1 } : new float[0]))
            {
                float sx = pcx + side * (phw - S(52)) * ca, sy = pcy + side * (phw - S(52)) * sa;
                float R = S(36);
                var hd = new Layer();
                hd.Face = Field.FromFunc(W, H, delegate (float x, float y) { return Shapes.Circle(x, y, sx, sy, R); });
                hd.Depth = (int)S(8); hd.Bevel = S(7); hd.HardEdgeLine = false;
                hd.SideTop = C3.Rgb(110, 114, 126); hd.SideBottom = C3.Rgb(70, 72, 84);
                hd.Shade = Logo.ScrewHeadShade(sx, sy, R, side < 0 ? 18 : 62, 0);
                layers.Add(hd);
            }

            Logo.Compose(c, layers, S(11), S(14), S(16), 0.35f);
            return c;
        }

        // ------------------------------------------------------------------ Concept C: screw-head badge

        // A giant chrome screw head in a wooden washer; bright yellow "SCREW CLUB" across it.
        // The round badge doubles as the app icon shape, so logo and icon are one family.
        static Canvas ConceptC()
        {
            var c = new Canvas(W, H);
            var layers = new List<Layer>();
            float cx = W / 2f, cy = S(312), R = S(236);

            var ring = new Layer();
            ring.Face = Field.FromFunc(W, H, delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R + S(40)); });
            ring.Depth = (int)S(20); ring.Bevel = S(14);
            ring.SideTop = C3.Rgb(140, 80, 34); ring.SideBottom = C3.Rgb(92, 50, 20);
            ring.Shade = Logo.Varnished(C3.Rgb(240, 182, 104), C3.Rgb(196, 124, 56), 11, cy - R, cy + R, ring.Bevel);
            layers.Add(ring);

            var head = new Layer();
            head.Face = Field.FromFunc(W, H, delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R); });
            head.Depth = (int)S(6); head.Bevel = S(18); head.HardEdgeLine = false;
            head.SideTop = C3.Rgb(90, 92, 104); head.SideBottom = C3.Rgb(60, 62, 72);
            head.Shade = Logo.ScrewHeadShade(cx, cy, R, 0, 0);
            layers.Add(head);

            RectangleF b1, b2;
            GraphicsPath w1 = Logo.Word("SCREW", S(196), S(-6), new float[] { -6, -3, 0, 3, 6 }, new float[] { 0, S(12), S(16), S(12), 0 }, out b1);
            Logo.Place(w1, b1, cx, cy - S(84));
            GraphicsPath w2 = Logo.Word("CLUB", S(196), S(-4), new float[] { 4, 2, -2, -4 }, new float[] { 0, S(-10), S(-10), 0 }, out b2);
            Logo.Place(w2, b2, cx, cy + S(96));
            var words = new GraphicsPath();
            words.AddPath(w1, false); words.AddPath(w2, false);
            RectangleF bw = words.GetBounds();
            var lw = new Layer();
            lw.Face = Field.FromPath(words, W, H).Offset(S(3));
            lw.Depth = (int)S(22); lw.Bevel = S(9);
            lw.SideTop = C3.Rgb(214, 110, 20); lw.SideBottom = C3.Rgb(150, 66, 12);
            lw.Shade = Logo.Glossy(C3.Rgb(255, 236, 110), C3.Rgb(255, 172, 30), bw.Top, bw.Bottom, lw.Bevel);
            layers.Add(lw);

            Logo.Compose(c, layers, S(11), S(14), S(16), 0.35f);
            return c;
        }

        // ------------------------------------------------------------------ readability sheet

        static void ReadabilitySheet(List<string> files, string outFile)
        {
            int rowH = 380, w = 1700;
            using (var sheet = new Bitmap(w, rowH * files.Count + 70))
            using (Graphics g = Graphics.FromImage(sheet))
            using (var title = new Font("Segoe UI", 20, FontStyle.Bold))
            using (var small = new Font("Segoe UI", 11))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.FromArgb(250, 246, 238));
                g.DrawString("Screw Club - logo concepts at large, medium and small size (sky and dark backgrounds)", title, Brushes.Black, 20, 16);
                string[] names = { "A  Screw L", "B  Plank Sign", "C  Screw-Head Badge" };
                for (int i = 0; i < files.Count; i++)
                {
                    int y0 = 70 + i * rowH;
                    using (var img = Image.FromFile(files[i]))
                    {
                        Rectangle sky = new Rectangle(20, y0, 1100, rowH - 20);
                        using (var br = new LinearGradientBrush(sky, Color.FromArgb(60, 150, 235), Color.FromArgb(170, 220, 250), 90f)) g.FillRectangle(br, sky);
                        g.DrawImage(img, 30, y0 + 10, 540, 338);
                        g.DrawImage(img, 600, y0 + 90, 280, 175);
                        g.DrawImage(img, 900, y0 + 140, 130, 81);
                        g.DrawImage(img, 1045, y0 + 160, 64, 40);
                        Rectangle dark = new Rectangle(1140, y0, 540, rowH - 20);
                        using (var br = new SolidBrush(Color.FromArgb(52, 36, 26))) g.FillRectangle(br, dark);
                        g.DrawImage(img, 1150, y0 + 60, 360, 225);
                        g.DrawImage(img, 1530, y0 + 140, 130, 81);
                        g.DrawString(names[i], title, Brushes.White, 30, y0 + rowH - 62);
                        g.DrawString("540 px      280 px      130 px      64 px", small, Brushes.White, 600, y0 + rowH - 50);
                    }
                }
                sheet.Save(outFile, ImageFormat.Png);
            }
        }
    }
}
