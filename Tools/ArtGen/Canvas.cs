// Screw Club - art generator toolkit.
// A small software painter: shapes are described as signed distance functions (SDF),
// which gives clean anti-aliased edges and lets us light them like 3D objects
// (bevels, glossy highlights, soft shadows). Only used to create the PNG files.

using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace ScrewClub.ArtGen
{
    public delegate float Sdf(float x, float y);
    public delegate C3 ColorAt(float x, float y);

    public struct C3
    {
        public float R, G, B;
        public C3(float r, float g, float b) { R = r; G = g; B = b; }
        public static C3 Rgb(int r, int g, int b) { return new C3(r / 255f, g / 255f, b / 255f); }
        public static C3 operator *(C3 c, float k) { return new C3(c.R * k, c.G * k, c.B * k); }
        public static C3 operator +(C3 a, C3 b) { return new C3(a.R + b.R, a.G + b.G, a.B + b.B); }
        public static C3 Lerp(C3 a, C3 b, float t) { return new C3(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t); }
    }

    public sealed class Shading
    {
        public float Bevel = 10;         // width of the rounded edge in pixels
        public float Depth = 1.6f;       // how strongly the bevel tilts the surface
        public float Ambient = 0.62f;
        public float Diffuse = 0.48f;
        public float Specular = 0.35f;   // gloss strength
        public float Shininess = 28;
        public float OutlineWidth = 0;
        public C3 Outline = C3.Rgb(52, 32, 20);
        public bool Dome = false;        // height rises all the way to the centre (screws, coins)
        public float DomeRadius = 0;
    }

    public sealed class Canvas
    {
        public readonly int W, H;
        public readonly float[] R, G, B, A;

        public Canvas(int w, int h)
        {
            W = w; H = h;
            R = new float[w * h]; G = new float[w * h]; B = new float[w * h]; A = new float[w * h];
        }

        public void Blend(int x, int y, C3 c, float a)
        {
            if (x < 0 || y < 0 || x >= W || y >= H || a <= 0) return;
            if (a > 1) a = 1;
            int i = y * W + x;
            float da = A[i];
            float oa = a + da * (1 - a);
            if (oa <= 0) return;
            R[i] = (c.R * a + R[i] * da * (1 - a)) / oa;
            G[i] = (c.G * a + G[i] * da * (1 - a)) / oa;
            B[i] = (c.B * a + B[i] * da * (1 - a)) / oa;
            A[i] = oa;
        }

        public void Fill(ColorAt color, float alpha)
        {
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) Blend(x, y, color(x + 0.5f, y + 0.5f), alpha);
        }

        /// <summary>Flat fill of a shape with anti-aliased edge.</summary>
        public void FillShape(Sdf sdf, ColorAt color, float alpha)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = sdf(x + 0.5f, y + 0.5f);
                    float cov = Clamp01(0.5f - d);
                    if (cov <= 0) continue;
                    Blend(x, y, color(x + 0.5f, y + 0.5f), cov * alpha);
                }
        }

        /// <summary>Soft shadow of a shape (blur in pixels).</summary>
        public void Shadow(Sdf sdf, float dx, float dy, float blur, float opacity, C3 color)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float d = sdf(x + 0.5f - dx, y + 0.5f - dy);
                    float t = Clamp01((blur - d) / (2 * blur));
                    t = t * t * (3 - 2 * t);
                    if (t > 0) Blend(x, y, color, t * opacity);
                }
        }

        /// <summary>Paints a shape lit like a raised 3D object with a rounded bevel and gloss.</summary>
        public void Shaded(Sdf sdf, ColorAt color, Shading s)
        {
            float lx = -0.45f, ly = -0.65f, lz = 0.62f; // light from the top-left, in front
            float ll = (float)Math.Sqrt(lx * lx + ly * ly + lz * lz); lx /= ll; ly /= ll; lz /= ll;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d = sdf(px, py);
                    if (s.OutlineWidth > 0)
                    {
                        float co = Clamp01(0.5f - (d - s.OutlineWidth));
                        if (co <= 0) continue;
                        if (d > -0.5f) Blend(x, y, s.Outline, co);
                    }
                    float cov = Clamp01(0.5f - d);
                    if (cov <= 0) continue;
                    float h0 = Height(d, s);
                    float hx = Height(sdf(px + 1, py), s) - Height(sdf(px - 1, py), s);
                    float hy = Height(sdf(px, py + 1), s) - Height(sdf(px, py - 1), s);
                    float nx = -hx * s.Depth, ny = -hy * s.Depth, nz = 1;
                    float nl = (float)Math.Sqrt(nx * nx + ny * ny + nz * nz); nx /= nl; ny /= nl; nz /= nl;
                    float diff = Math.Max(0, nx * lx + ny * ly + nz * lz);
                    // Blinn-Phong highlight (viewer straight in front)
                    float hxv = lx, hyv = ly, hzv = lz + 1; float hl = (float)Math.Sqrt(hxv * hxv + hyv * hyv + hzv * hzv);
                    float spec = (float)Math.Pow(Math.Max(0, (nx * hxv + ny * hyv + nz * hzv) / hl), s.Shininess) * s.Specular;
                    C3 baseC = color(px, py);
                    float k = s.Ambient + s.Diffuse * diff;
                    // edges slightly darker (ambient occlusion feeling)
                    k *= 0.86f + 0.14f * h0;
                    C3 c = baseC * k + new C3(spec, spec, spec);
                    Blend(x, y, Sat(c), cov);
                }
        }

        private static float Height(float d, Shading s)
        {
            if (d >= 0) return 0;
            float w = s.Dome ? s.DomeRadius : s.Bevel;
            float t = Clamp01(-d / w);
            return (float)Math.Sqrt(1 - (1 - t) * (1 - t));
        }

        /// <summary>Adds a soft glossy band (like light on varnish) inside a shape.</summary>
        public void Gloss(Sdf sdf, Sdf band, float strength)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    if (sdf(px, py) > -1) continue;
                    float b = band(px, py);
                    float t = Clamp01(0.5f - b / 6f);
                    if (t > 0) Blend(x, y, new C3(1, 1, 1), t * strength);
                }
        }

        public void BoxBlur(int radius)
        {
            BlurPass(radius, true); BlurPass(radius, false);
        }

        private void BlurPass(int r, bool horiz)
        {
            var nr = new float[R.Length]; var ng = new float[R.Length]; var nb = new float[R.Length]; var na = new float[R.Length];
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float sr = 0, sg = 0, sb = 0, sa = 0; int n = 0;
                    for (int k = -r; k <= r; k++)
                    {
                        int xx = horiz ? x + k : x, yy = horiz ? y : y + k;
                        if (xx < 0 || yy < 0 || xx >= W || yy >= H) continue;
                        int j = yy * W + xx;
                        float a = A[j];
                        sr += R[j] * a; sg += G[j] * a; sb += B[j] * a; sa += a; n++;
                    }
                    int i = y * W + x;
                    na[i] = sa / n;
                    if (sa > 0) { nr[i] = sr / sa; ng[i] = sg / sa; nb[i] = sb / sa; }
                }
            Array.Copy(nr, R, R.Length); Array.Copy(ng, G, G.Length); Array.Copy(nb, B, B.Length); Array.Copy(na, A, A.Length);
        }

        public Bitmap ToBitmap()
        {
            var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var bytes = new byte[W * H * 4];
            for (int i = 0; i < W * H; i++)
            {
                bytes[i * 4 + 0] = To8(B[i]);
                bytes[i * 4 + 1] = To8(G[i]);
                bytes[i * 4 + 2] = To8(R[i]);
                bytes[i * 4 + 3] = To8(A[i]);
            }
            for (int y = 0; y < H; y++) Marshal.Copy(bytes, y * W * 4, data.Scan0 + y * data.Stride, W * 4);
            bmp.UnlockBits(data);
            return bmp;
        }

        /// <summary>Draws a bitmap (e.g. text rendered with GDI+) on top of this canvas.</summary>
        public void DrawBitmap(Bitmap bmp, int ox, int oy)
        {
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var bytes = new byte[bmp.Width * bmp.Height * 4];
            for (int y = 0; y < bmp.Height; y++) Marshal.Copy(data.Scan0 + y * data.Stride, bytes, y * bmp.Width * 4, bmp.Width * 4);
            bmp.UnlockBits(data);
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                {
                    int j = (y * bmp.Width + x) * 4;
                    float a = bytes[j + 3] / 255f;
                    if (a <= 0) continue;
                    Blend(x + ox, y + oy, new C3(bytes[j + 2] / 255f, bytes[j + 1] / 255f, bytes[j] / 255f), a);
                }
        }

        public static byte To8(float v)
        {
            int i = (int)Math.Round(v * 255);
            return (byte)(i < 0 ? 0 : (i > 255 ? 255 : i));
        }

        public static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static C3 Sat(C3 c) { return new C3(Clamp01(c.R), Clamp01(c.G), Clamp01(c.B)); }

        public void Save(string file)
        {
            using (Bitmap b = ToBitmap()) b.Save(file, ImageFormat.Png);
        }
    }

    public static class Shapes
    {
        public static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Math.Abs(x - cx) - (hw - r), qy = Math.Abs(y - cy) - (hh - r);
            float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        public static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float h = Canvas.Clamp01((pax * bax + pay * bay) / Math.Max(1e-6f, bax * bax + bay * bay));
            float dx = pax - bax * h, dy = pay - bay * h;
            return (float)Math.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            // approximate SDF, good enough for art
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float k = (float)Math.Sqrt(dx * dx + dy * dy);
            return (k - 1) * Math.Min(rx, ry);
        }

        /// <summary>Signed distance to a polygon (points in order).</summary>
        public static float Polygon(float x, float y, float[] px, float[] py)
        {
            int n = px.Length;
            float d = float.MaxValue;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                float ex = px[i] - px[j], ey = py[i] - py[j];
                float wx = x - px[j], wy = y - py[j];
                float t = Canvas.Clamp01((wx * ex + wy * ey) / Math.Max(1e-6f, ex * ex + ey * ey));
                float bx = wx - ex * t, by = wy - ey * t;
                d = Math.Min(d, bx * bx + by * by);
                if (((py[i] > y) != (py[j] > y)) && (x < (px[j] - px[i]) * (y - py[i]) / (py[j] - py[i]) + px[i])) inside = !inside;
            }
            float r = (float)Math.Sqrt(d);
            return inside ? -r : r;
        }

        public static void Star(float cx, float cy, float rOuter, float rInner, int points, float rotDeg, out float[] xs, out float[] ys)
        {
            xs = new float[points * 2]; ys = new float[points * 2];
            for (int i = 0; i < points * 2; i++)
            {
                double a = (rotDeg - 90 + i * 180.0 / points) * Math.PI / 180;
                float r = i % 2 == 0 ? rOuter : rInner;
                xs[i] = cx + (float)Math.Cos(a) * r;
                ys[i] = cy + (float)Math.Sin(a) * r;
            }
        }

        public static float Union(float a, float b) { return Math.Min(a, b); }
        public static float Subtract(float a, float b) { return Math.Max(a, -b); }
        public static float Intersect(float a, float b) { return Math.Max(a, b); }
        public static float SmoothUnion(float a, float b, float k)
        {
            float h = Canvas.Clamp01(0.5f + 0.5f * (b - a) / k);
            return b + (a - b) * h - k * h * (1 - h);
        }
    }

    public static class Noise
    {
        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        public static float Value(float x, float y, int seed)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
            return (a + (b - a) * sx) + ((c + (d - c) * sx) - (a + (b - a) * sx)) * sy;
        }

        public static float Fbm(float x, float y, int seed, int octaves)
        {
            float sum = 0, amp = 0.5f, f = 1, norm = 0;
            for (int i = 0; i < octaves; i++)
            {
                sum += Value(x * f, y * f, seed + i * 17) * amp;
                norm += amp; amp *= 0.5f; f *= 2.03f;
            }
            return sum / norm;
        }
    }

    /// <summary>Wood grain colour. 'u' runs along the grain, 'v' across it.</summary>
    public static class Wood
    {
        public static C3 Grain(float u, float v, C3 light, C3 dark, int seed, float ringScale)
        {
            float warp = Noise.Fbm(u * 0.006f, v * 0.03f, seed, 4) * 9f;
            float rings = (float)Math.Sin((v * ringScale + warp) * 1.0);
            float t = 0.5f + 0.5f * rings;
            t = (float)Math.Pow(t, 2.2);
            float fibre = Noise.Fbm(u * 0.02f, v * 0.9f, seed + 5, 3);
            float blotch = Noise.Fbm(u * 0.004f, v * 0.012f, seed + 9, 3);
            C3 c = C3.Lerp(light, dark, Canvas.Clamp01(t * 0.55f + (fibre - 0.5f) * 0.35f + (blotch - 0.5f) * 0.3f));
            return c;
        }
    }
}
