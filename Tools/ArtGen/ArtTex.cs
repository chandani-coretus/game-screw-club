// Screw Club - textures for the 3D pieces (Resources/Textures): tileable wood grain, board wood,
// teal plank wall, screw head with cross slot, log end rings and the CLUB sign.
//   ArtGen.exe <texDir> <fontDir> tex

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class ArtTex
    {
        public static void Generate(string dir)
        {
            Directory.CreateDirectory(dir);
            WoodGrain(Path.Combine(dir, "wood_grain.png"), 512);
            BoardWood(Path.Combine(dir, "board_wood.png"), 512);
            WallTeal(Path.Combine(dir, "wall_teal.png"), 512);
            ScrewHead(Path.Combine(dir, "screw_head.png"), 256);
            LogEnd(Path.Combine(dir, "log_end.png"), 256);
            ClubSign(Path.Combine(dir, "club_sign.png"));
        }

        // ------------------------------------------------------------------ tileable noise

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        /// <summary>Value noise that repeats every 'px' by 'py' lattice cells.</summary>
        static float PNoise(float x, float y, int px, int py, int seed)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            int ax = ((x0 % px) + px) % px, bx = (((x0 + 1) % px) + px) % px;
            int ay = ((y0 % py) + py) % py, by = (((y0 + 1) % py) + py) % py;
            float a = Hash(ax, ay, seed), b = Hash(bx, ay, seed), c = Hash(ax, by, seed), d = Hash(bx, by, seed);
            float top = a + (b - a) * sx, bot = c + (d - c) * sx;
            return top + (bot - top) * sy;
        }

        static float PFbm(float u, float v, int px, int py, int seed, int oct)
        {
            float sum = 0, amp = 0.5f, norm = 0;
            int f = 1;
            for (int i = 0; i < oct; i++)
            {
                sum += PNoise(u * px * f, v * py * f, px * f, py * f, seed + i * 31) * amp;
                norm += amp; amp *= 0.5f; f *= 2;
            }
            return sum / norm;
        }

        /// <summary>Grain value 0 (light) .. 1 (dark line) for tileable u, v in 0..1. Grain runs along u.</summary>
        static float Grain(float u, float v, int seed, int rings)
        {
            float warp = PFbm(u, v, 2, 3, seed, 4) * 2.2f;
            float r = (float)Math.Sin((v * rings + warp) * 2 * Math.PI);
            float t = (float)Math.Pow(0.5 + 0.5 * r, 6);
            float fibre = PFbm(u, v, 3, 48, seed + 7, 3);
            float blotch = PFbm(u, v, 2, 2, seed + 11, 3);
            return Canvas.Clamp01(t * 0.75f + (fibre - 0.5f) * 0.5f + (blotch - 0.5f) * 0.35f + 0.1f);
        }

        // ------------------------------------------------------------------ textures

        /// <summary>Light, nearly white wood with soft grain, so a material colour can tint it (planks, logs, trim).</summary>
        static void WoodGrain(string file, int s)
        {
            var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float g = Grain(x / (float)s, y / (float)s, 21, 22);
                    float k = 1.0f - 0.2f * g;
                    c.Blend(x, y, new C3(k, k * 0.985f, k * 0.96f), 1);
                }
            c.Save(file);
        }

        /// <summary>The board's wood: warm brown with grain running up and down.</summary>
        static void BoardWood(string file, int s)
        {
            var c = new Canvas(s, s);
            C3 light = C3.Rgb(176, 112, 66), dark = C3.Rgb(120, 70, 38);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float g = Grain(y / (float)s, x / (float)s, 33, 18);
                    c.Blend(x, y, C3.Lerp(light, dark, g * 0.6f), 1);
                }
            c.Save(file);
        }

        /// <summary>Teal painted wall: 4 vertical boards per tile with dark gaps and soft grain.</summary>
        static void WallTeal(string file, int s)
        {
            var c = new Canvas(s, s);
            C3 a = C3.Rgb(62, 158, 156), b = C3.Rgb(44, 128, 130);
            int boards = 4;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float u = x / (float)s * boards;
                    int bi = (int)Math.Floor(u);
                    float fu = u - bi;
                    float g = Grain(y / (float)s, (x / (float)s), 50 + bi, 5);
                    float tone = 0.94f + 0.1f * Hash(bi, 1, 5);
                    C3 col = C3.Lerp(a, b, g * 0.7f) * tone;
                    // gap between boards and a soft shade beside it
                    float gap = Math.Min(fu, 1 - fu) * s / boards;
                    if (gap < 2.2f) col = C3.Rgb(22, 70, 72);
                    else if (gap < 9) col = col * (0.82f + 0.18f * (gap - 2.2f) / 6.8f);
                    c.Blend(x, y, col, 1);
                }
            c.Save(file);
        }

        /// <summary>Screw head seen from above: bright metal with a Phillips cross slot. The corner stays plain (used by the shaft).</summary>
        static void ScrewHead(string file, int s)
        {
            var c = new Canvas(s, s);
            float cx = s / 2f, cy = s / 2f, R = s / 2f;
            c.Fill(delegate (float x, float y) { return C3.Rgb(236, 238, 242); }, 1);
            Sdf slot = delegate (float x, float y)
            {
                float L = R * 0.6f, w = R * 0.13f;
                float d1 = Shapes.Capsule(x, y, cx - L, cy, cx + L, cy, w);
                float d2 = Shapes.Capsule(x, y, cx, cy - L, cx, cy + L, w);
                return Math.Min(d1, d2);
            };
            // slot: dark centre, lit lower-right wall, dark upper-left wall
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float d = slot(px, py);
                    if (d > 2) continue;
                    float cov = Canvas.Clamp01(0.5f - d);
                    float wallA = slot(px - 3, py - 3), wallB = slot(px + 3, py + 3);
                    C3 col = C3.Rgb(46, 48, 56);
                    if (wallA > 0) col = C3.Rgb(150, 154, 164);
                    else if (wallB > 0) col = C3.Rgb(70, 72, 82);
                    c.Blend(x, y, col, cov);
                    // soft dark rim around the slot
                    if (d > 0 && d < 2) c.Blend(x, y, C3.Rgb(120, 122, 130), (2 - d) / 2 * 0.5f);
                }
            // fine circular machining marks
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x - cx, dy = y - cy, r = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (r > R * 0.97f || slot(x + 0.5f, y + 0.5f) < 2) continue;
                    float ring = 0.5f + 0.5f * (float)Math.Sin(r * 1.7f);
                    c.Blend(x, y, new C3(1, 1, 1), ring * 0.05f);
                }
            c.Save(file);
        }

        /// <summary>Log end: cream rings with a brown bark edge (mapped flat onto discs, radius = half the texture).</summary>
        static void LogEnd(string file, int s)
        {
            var c = new Canvas(s, s);
            float cx = s / 2f, cy = s / 2f, R = s / 2f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = x + 0.5f - cx, dy = y + 0.5f - cy;
                    float a = (float)Math.Atan2(dy, dx);
                    float r = (float)Math.Sqrt(dx * dx + dy * dy) / R;
                    float wob = 0.025f * (float)Math.Sin(a * 5 + 1) + 0.02f * (float)Math.Sin(a * 9);
                    float rr = r + wob;
                    C3 col;
                    if (rr > 0.86f) col = C3.Rgb(126, 76, 40);                   // bark
                    else if (rr > 0.8f) col = C3.Rgb(206, 150, 92);
                    else
                    {
                        float ring = 0.5f + 0.5f * (float)Math.Cos(rr * 34);
                        col = C3.Lerp(C3.Rgb(250, 226, 178), C3.Rgb(222, 176, 118), (float)Math.Pow(ring, 3));
                        if (rr < 0.06f) col = C3.Rgb(214, 160, 100);
                    }
                    c.Blend(x, y, col, 1);
                }
            c.Save(file);
        }

        /// <summary>Wooden sign with "CLUB" in chunky dark letters and a screw at each end (512 x 192).</summary>
        static void ClubSign(string file)
        {
            int w = 512, h = 192;
            var c = new Canvas(w, h);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float g = Grain(x / (float)w, y / (float)h, 71, 4);
                    c.Blend(x, y, C3.Lerp(C3.Rgb(244, 200, 126), C3.Rgb(214, 160, 92), g), 1);
                }
            // soft darker border
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float e = Math.Min(Math.Min(x, w - 1 - x), Math.Min(y, h - 1 - y));
                    if (e < 14) c.Blend(x, y, C3.Rgb(150, 96, 50), (14 - e) / 14f * 0.6f);
                }
            var fonts = new PrivateFontCollection();
            foreach (string f in Directory.GetFiles(Program.FontDir, "*.ttf")) fonts.AddFontFile(f);
            FontFamily fam = fonts.Families[0];
            foreach (FontFamily ff in fonts.Families) if (ff.Name.StartsWith("Lilita")) fam = ff;
            using (var bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                var path = new GraphicsPath();
                var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                path.AddString("CLUB", fam, 0, 132, new PointF(w / 2f, h / 2f + 6), fmt);
                using (var shade = new SolidBrush(Color.FromArgb(120, 255, 236, 190)))
                {
                    var m = new Matrix(); m.Translate(0, 4);
                    var p2 = (GraphicsPath)path.Clone(); p2.Transform(m);
                    g.FillPath(shade, p2);
                }
                using (var br = new SolidBrush(Color.FromArgb(255, 92, 48, 22))) g.FillPath(br, path);
                c.DrawBitmap(bmp, 0, 0);
            }
            foreach (float sx in new float[] { 34, w - 34 })
            {
                float sy = h / 2f;
                Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, sx, sy, 16); };
                c.Shaded(head, delegate (float x, float y) { return C3.Rgb(200, 204, 214); }, new Shading { Dome = true, DomeRadius = 16, Depth = 3, Specular = 0.8f, Shininess = 30, OutlineWidth = 2, Outline = C3.Rgb(70, 60, 50) });
                Sdf slot = delegate (float x, float y) { return Math.Min(Shapes.RoundRect(x, y, sx, sy, 10, 2.5f, 1), Shapes.RoundRect(x, y, sx, sy, 2.5f, 10, 1)); };
                c.FillShape(slot, delegate (float x, float y) { return C3.Rgb(60, 62, 70); }, 1);
            }
            c.Save(file);
        }
    }
}
