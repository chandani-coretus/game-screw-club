// Screw Club - large pictures: backgrounds, logo, mascot, clubhouse, app icon.
// Mascot, clubhouse and app icon are clean PLACEHOLDERS (see Docs/ArtAndAudioNeeds.md).

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class ArtScenes
    {
        static readonly C3 Ink = C3.Rgb(58, 34, 20);
        static PrivateFontCollection _fonts;

        public static void Generate(string dir)
        {
            _fonts = new PrivateFontCollection();
            foreach (string f in Directory.GetFiles(Program.FontDir, "*.ttf")) _fonts.AddFontFile(f);
            BackgroundWorkshop(Path.Combine(dir, "bg_workshop.png"));
            BackgroundHome(Path.Combine(dir, "bg_home.png"));
            Logo(Path.Combine(dir, "logo.png"));
            Mascot(Path.Combine(dir, "mascot_maple.png"));
            Clubhouse(Path.Combine(dir, "clubhouse.png"));
            AppIcon(Path.Combine(dir, "app_icon.png"));
        }

        static FontFamily Family(string name)
        {
            foreach (FontFamily f in _fonts.Families) if (f.Name.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0) return f;
            return _fonts.Families[0];
        }

        static FontStyle StyleFor(FontFamily f)
        {
            if (f.IsStyleAvailable(FontStyle.Bold)) return FontStyle.Bold;
            return FontStyle.Regular;
        }

        // ------------------------------------------------------------------ backgrounds

        /// <summary>Warm forest workshop wall behind the puzzle board, 1080x1920 (portrait).</summary>
        static void BackgroundWorkshop(string file)
        {
            int w = 1080, h = 1920;
            var c = new Canvas(w, h);
            // vertical wall planks
            int pw = 135;
            C3[] l = { C3.Rgb(150, 96, 58), C3.Rgb(138, 88, 52), C3.Rgb(158, 104, 64), C3.Rgb(144, 92, 56) };
            C3[] d = { C3.Rgb(112, 68, 40), C3.Rgb(102, 62, 36), C3.Rgb(118, 74, 44), C3.Rgb(108, 66, 38) };
            c.Fill(delegate (float x, float y)
            {
                int i = (int)(x / pw);
                float lx = x - i * pw;
                C3 g = Wood.Grain(y + i * 900, lx, l[i % 4], d[i % 4], 300 + i, 0.18f);
                float edge = Math.Min(lx, pw - lx);
                if (edge < 4) g = g * (0.35f + 0.15f * edge);
                else if (edge < 12) g = g * (0.85f + 0.0125f * edge);
                return g;
            }, 1);
            // horizontal beams
            DrawBeam(c, 720, 46);
            DrawBeam(c, 1690, 60);
            // nails
            for (int i = 0; i < 8; i++)
                foreach (float ny in new float[] { 700, 742, 1666, 1716 })
                {
                    float nx = i * pw + pw / 2f;
                    Sdf nail = delegate (float x, float y) { return Shapes.Circle(x, y, nx, ny, 6); };
                    c.Shaded(nail, delegate (float x, float y) { return C3.Rgb(120, 116, 112); }, new Shading { Dome = true, DomeRadius = 6, Specular = 0.6f });
                }
            // window at the top with forest view
            Window(c, 540, 380, 300, 250);
            // hanging tool silhouettes on the sides (low contrast so they never distract)
            ToolSilhouettes(c);
            // workbench top at the bottom
            Sdf bench = delegate (float x, float y) { return y < 1780 ? 1780 - y : -1; };
            c.FillShape(bench, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(196, 140, 86), C3.Rgb(150, 100, 58), 55, 0.3f); }, 1);
            Sdf benchEdge = delegate (float x, float y) { return Math.Abs(y - 1792) - 12; };
            c.FillShape(benchEdge, delegate (float x, float y) { return C3.Rgb(222, 170, 110); }, 0.8f);
            // soft light from the window
            c.Fill(delegate (float x, float y) { return C3.Rgb(255, 220, 150); }, 0);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = (x - 540) / 700f, dy = (y - 420) / 1200f;
                    float glow = (float)Math.Exp(-(dx * dx + dy * dy) * 3) * 0.16f;
                    c.Blend(x, y, C3.Rgb(255, 214, 140), glow);
                }
            c.BoxBlur(1);
            Vignette(c, 0.55f);
            c.Save(file);
        }

        static void DrawBeam(Canvas c, float cy, float half)
        {
            Sdf beam = delegate (float x, float y) { return Math.Abs(y - cy) - half; };
            c.Shadow(beam, 0, 10, 12, 0.45f, new C3(0, 0, 0));
            c.Shaded(beam, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(176, 116, 70), C3.Rgb(126, 80, 46), (int)cy, 0.3f); },
                new Shading { Bevel = 10, Depth = 1.5f, Specular = 0.12f });
        }

        static void Window(Canvas c, float cx, float cy, float hw, float hh)
        {
            Sdf outer = delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, cy, hw + 34, hh + 34, 60); };
            Sdf glass = delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, cy, hw, hh, 36); };
            c.Shadow(outer, 0, 12, 18, 0.5f, new C3(0, 0, 0));
            c.Shaded(outer, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(200, 140, 84), C3.Rgb(150, 96, 54), 21, 0.4f); },
                new Shading { Bevel = 16, Depth = 1.8f, Specular = 0.2f, OutlineWidth = 4, Outline = Ink });
            // forest view
            float top = cy - hh, bottom = cy + hh;
            ColorAt view = delegate (float x, float y)
            {
                float t = Canvas.Clamp01((y - top) / (bottom - top));
                C3 sky = C3.Lerp(C3.Rgb(150, 206, 226), C3.Rgb(255, 226, 168), t);
                float sun = (float)Math.Exp(-(((x - cx - 90) * (x - cx - 90)) + (y - top - 150) * (y - top - 150)) / 5000f);
                sky = sky + new C3(0.3f, 0.25f, 0.1f) * sun;
                // three layers of hills/trees
                for (int layer = 0; layer < 3; layer++)
                {
                    float baseY = top + (0.48f + layer * 0.16f) * (bottom - top);
                    float n = Noise.Fbm(x * 0.012f + layer * 7, layer * 3.1f, 60 + layer, 4);
                    float spikes = (float)Math.Abs(Math.Sin(x * (0.05f + layer * 0.02f) + layer)) * (18 + layer * 6);
                    float ridge = baseY - n * 90 - spikes;
                    if (y > ridge)
                    {
                        C3 col = layer == 0 ? C3.Rgb(120, 170, 150) : (layer == 1 ? C3.Rgb(78, 136, 92) : C3.Rgb(50, 104, 62));
                        sky = C3.Lerp(sky, col, 0.92f);
                    }
                }
                return Canvas.Sat(sky);
            };
            c.FillShape(glass, view, 1);
            // light rays
            for (int y = (int)top; y < bottom; y++)
                for (int x = (int)(cx - hw); x < cx + hw; x++)
                {
                    if (glass(x + 0.5f, y + 0.5f) > 0) continue;
                    float ray = (float)Math.Max(0, Math.Sin((x - y * 0.45f) * 0.03f)) * 0.12f;
                    c.Blend(x, y, C3.Rgb(255, 244, 210), ray);
                }
            // mullions
            Sdf bars = delegate (float x, float y)
            { return Shapes.Intersect(Shapes.Union(Math.Abs(x - cx) - 11, Math.Abs(y - cy) - 11), glass(x, y)); };
            c.Shaded(bars, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(190, 132, 80), C3.Rgb(140, 90, 50), 23, 0.4f); },
                new Shading { Bevel = 6, Specular = 0.15f, OutlineWidth = 3, Outline = Ink });
            // glass shine
            Sdf shine = delegate (float x, float y) { return Shapes.Intersect(Math.Abs((x - cx) + (y - cy) * 0.8f + 120) - 26, glass(x, y)); };
            c.FillShape(shine, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.12f);
        }

        static void ToolSilhouettes(Canvas c)
        {
            C3 sil = C3.Rgb(70, 42, 24);
            // saw on the left
            Sdf saw = delegate (float x, float y)
            {
                float blade = Shapes.Polygon(x, y, new float[] { 40, 150, 150, 40 }, new float[] { 1000, 940, 1010, 1140 });
                float handle = Shapes.Subtract(Shapes.RoundRect(x, y, 175, 975, 32, 48, 18), Shapes.RoundRect(x, y, 180, 975, 14, 26, 10));
                return Shapes.Union(blade, handle);
            };
            c.FillShape(saw, delegate (float x, float y) { return sil; }, 0.35f);
            // hammer on the right
            Sdf hammer = delegate (float x, float y)
            {
                float handleS = Shapes.Capsule(x, y, 960, 960, 960, 1180, 12);
                float head = Shapes.RoundRect(x, y, 960, 950, 52, 20, 6);
                return Shapes.Union(handleS, head);
            };
            c.FillShape(hammer, delegate (float x, float y) { return sil; }, 0.35f);
            // pegs
            foreach (float px in new float[] { 120, 960 })
            {
                float ppx = px;
                Sdf peg = delegate (float x, float y) { return Shapes.Circle(x, y, ppx, 920, 9); };
                c.Shaded(peg, delegate (float x, float y) { return C3.Rgb(170, 116, 70); }, new Shading { Dome = true, DomeRadius = 9, Specular = 0.3f });
            }
        }

        static void Vignette(Canvas c, float strength)
        {
            for (int y = 0; y < c.H; y++)
                for (int x = 0; x < c.W; x++)
                {
                    float dx = (x - c.W / 2f) / (c.W / 2f), dy = (y - c.H / 2f) / (c.H / 2f);
                    float d = (float)Math.Sqrt(dx * dx * 0.9f + dy * dy * 0.6f);
                    c.Blend(x, y, new C3(0.08f, 0.04f, 0.02f), Canvas.Clamp01((d - 0.6f) / 0.7f) * strength);
                }
        }

        /// <summary>Home screen sky and forest clearing, 1080x1920.</summary>
        static void BackgroundHome(string file)
        {
            int w = 1080, h = 1920;
            var c = new Canvas(w, h);
            c.Fill(delegate (float x, float y)
            {
                float t = Canvas.Clamp01(y / 1300f);
                C3 sky = C3.Lerp(C3.Rgb(112, 196, 236), C3.Rgb(255, 232, 178), t);
                float sun = (float)Math.Exp(-(((x - 780) * (x - 780)) + (y - 360) * (y - 360)) / 30000f);
                return Canvas.Sat(sky + new C3(0.35f, 0.3f, 0.15f) * sun);
            }, 1);
            // soft clouds
            for (int i = 0; i < 5; i++)
            {
                float cx = 120 + i * 230, cy = 200 + (i % 2) * 140;
                Sdf cloud = delegate (float x, float y)
                {
                    float a = Shapes.Ellipse(x, y, cx, cy, 110, 40);
                    float b = Shapes.Circle(x, y, cx - 40, cy - 20, 44);
                    float d2 = Shapes.Circle(x, y, cx + 30, cy - 30, 54);
                    return Shapes.SmoothUnion(Shapes.SmoothUnion(a, b, 20), d2, 20);
                };
                c.FillShape(cloud, delegate (float x, float y) { return C3.Lerp(C3.Rgb(255, 255, 255), C3.Rgb(236, 230, 240), Canvas.Clamp01((y - cy + 50) / 100f)); }, 0.85f);
            }
            // forest layers
            C3[] cols = { C3.Rgb(130, 186, 168), C3.Rgb(92, 158, 112), C3.Rgb(62, 128, 78), C3.Rgb(44, 102, 60) };
            for (int layer = 0; layer < 4; layer++)
            {
                int L = layer;
                float baseY = 820 + layer * 150;
                Sdf ridge = delegate (float x, float y)
                {
                    float n = Noise.Fbm(x * 0.004f + L * 5, L * 2.3f, 80 + L, 4);
                    float trees = 0;
                    float period = 70 - L * 8;
                    float local = ((x + L * 37) % period) / period;
                    trees = (1 - Math.Abs(local * 2 - 1)) * (60 + L * 20);
                    return (baseY - n * 160 - trees) - y;
                };
                C3 col = cols[layer];
                c.FillShape(ridge, delegate (float x, float y) { return C3.Lerp(col, col * 0.8f, Canvas.Clamp01((y - baseY) / 400f)); }, 1);
            }
            // grass clearing
            Sdf ground = delegate (float x, float y) { return Shapes.Ellipse(x, y, 540, 1900, 900, 520); };
            c.Shaded(ground, delegate (float x, float y)
            {
                float n = Noise.Fbm(x * 0.03f, y * 0.03f, 9, 3);
                return C3.Lerp(C3.Rgb(140, 204, 92), C3.Rgb(96, 168, 64), n);
            }, new Shading { Bevel = 60, Depth = 1, Specular = 0.05f, Ambient = 0.8f, Diffuse = 0.3f });
            Vignette(c, 0.35f);
            c.Save(file);
        }

        // ------------------------------------------------------------------ logo

        static GraphicsPath TextPath(string text, FontFamily fam, float size, float cx, float cy)
        {
            var p = new GraphicsPath();
            var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            p.AddString(text, fam, (int)StyleFor(fam), size, new PointF(cx, cy), fmt);
            return p;
        }

        /// <summary>Logo 1024x600: "Screw Club" carved into a wooden sign, metal screw in the design, "Wood Puzzle" below.</summary>
        static void Logo(string file)
        {
            int w = 1024, h = 600;
            var c = new Canvas(w, h);
            float sx = 512, sy = 232;
            Sdf sign = delegate (float x, float y) { return Shapes.RoundRect(x, y, sx, sy, 440, 160, 70); };
            Sdf small = delegate (float x, float y) { return Shapes.RoundRect(x, y, 512, 482, 270, 66, 44); };
            // ropes holding the small plank
            foreach (float rx in new float[] { 330, 694 })
            {
                float rrx = rx;
                Sdf rope = delegate (float x, float y) { return Shapes.Capsule(x, y, rrx, 370, rrx, 440, 9); };
                c.Shaded(rope, delegate (float x, float y) { return C3.Lerp(C3.Rgb(222, 190, 130), C3.Rgb(176, 140, 86), 0.5f + 0.5f * (float)Math.Sin((y + x) * 0.6f)); },
                    new Shading { Bevel = 9, Specular = 0.1f, OutlineWidth = 3, Outline = Ink });
            }
            c.Shadow(small, 0, 12, 14, 0.45f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return small(x, y) - 6; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(small, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(176, 104, 62), C3.Rgb(126, 70, 40), 7, 0.45f); },
                new Shading { Bevel = 16, Depth = 2f, Specular = 0.3f });
            c.Shadow(sign, 0, 16, 20, 0.5f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return sign(x, y) - 8; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(sign, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(250, 202, 122), C3.Rgb(214, 152, 80), 5, 0.42f); },
                new Shading { Bevel = 26, Depth = 2.2f, Specular = 0.32f, Shininess = 20 });
            Sdf band = delegate (float x, float y) { return Shapes.RoundRect(x, y, sx, sy - 112, 360, 12, 12); };
            c.Gloss(sign, band, 0.25f);

            // carved title + raised subtitle (GDI+ paths)
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                FontFamily fam = Family("Fredoka");
                using (GraphicsPath title = TextPath("Screw Club", fam, 150, sx + 26, sy + 8))
                {
                    // light lip under the carving
                    using (var m = new Matrix()) { m.Translate(0, 4); using (GraphicsPath lip = (GraphicsPath)title.Clone()) { lip.Transform(m); g.FillPath(new SolidBrush(Color.FromArgb(160, 255, 236, 190)), lip); } }
                    g.FillPath(new SolidBrush(Color.FromArgb(255, 74, 38, 16)), title);           // deep shadow (top wall)
                    g.SetClip(title);
                    using (var m = new Matrix()) { m.Translate(0, 9); using (GraphicsPath floor = (GraphicsPath)title.Clone()) { floor.Transform(m); g.FillPath(new SolidBrush(Color.FromArgb(255, 124, 70, 30)), floor); } }
                    g.ResetClip();
                }
                using (GraphicsPath sub = TextPath("Wood Puzzle", fam, 84, 512, 484))
                {
                    using (var pen = new Pen(Color.FromArgb(255, 58, 34, 20), 14) { LineJoin = LineJoin.Round })
                    {
                        using (var m = new Matrix()) { m.Translate(0, 6); using (GraphicsPath sh = (GraphicsPath)sub.Clone()) { sh.Transform(m); g.DrawPath(pen, sh); g.FillPath(new SolidBrush(Color.FromArgb(255, 58, 34, 20)), sh); } }
                        g.DrawPath(pen, sub);
                    }
                    using (var lg = new LinearGradientBrush(new RectangleF(0, 440, 1, 90), Color.FromArgb(255, 255, 250, 232), Color.FromArgb(255, 255, 214, 140), 90f))
                        g.FillPath(lg, sub);
                }
                c.DrawBitmap(bmp, 0, 0);
            }

            // the big metal screw in the top-left corner of the sign, plus small screws
            BigScrew(c, 118, 112, 70, 28);
            SmallScrew(c, 938, 112, 22);
            SmallScrew(c, 112, 356, 20);
            SmallScrew(c, 938, 356, 20);
            // leaves
            Leaf(c, 880, 372, 46, 20, -20);
            Leaf(c, 966, 330, 40, 17, 40);
            Leaf(c, 70, 420, 38, 16, 200);
            c.Save(file);
        }

        static void BigScrew(Canvas c, float cx, float cy, float R, float rotDeg)
        {
            Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R); };
            c.Shadow(head, 6, 12, 12, 0.55f, new C3(0, 0, 0));
            ColorAt metal = delegate (float x, float y)
            {
                float a = (float)Math.Atan2(y - cy, x - cx);
                float streak = (float)Math.Pow(Math.Abs(Math.Cos(a + 0.8)), 6) * 0.2f;
                float b = 0.7f + streak;
                return new C3(b * 0.93f, b * 0.96f, b);
            };
            c.Shaded(head, metal, new Shading { Dome = true, DomeRadius = R * 0.8f, Depth = 3.2f, Ambient = 0.55f, Diffuse = 0.55f, Specular = 0.9f, Shininess = 40, OutlineWidth = 5, Outline = Ink });
            double ang = rotDeg * Math.PI / 180;
            float cs = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
            Sdf slot = delegate (float x, float y)
            {
                float lx = (x - cx) * cs + (y - cy) * sn, ly = -(x - cx) * sn + (y - cy) * cs;
                return Shapes.Union(Shapes.RoundRect(lx, ly, 0, 0, R * 0.58f, R * 0.14f, 4), Shapes.RoundRect(lx, ly, 0, 0, R * 0.14f, R * 0.58f, 4));
            };
            c.FillShape(slot, delegate (float x, float y) { return C3.Lerp(C3.Rgb(32, 34, 40), C3.Rgb(124, 128, 138), Canvas.Clamp01((y - cy + R * 0.6f) / (R * 1.2f))); }, 1);
            Sdf glint = delegate (float x, float y) { return Shapes.Ellipse(x, y, cx - R * 0.38f, cy - R * 0.42f, R * 0.22f, R * 0.12f); };
            c.FillShape(glint, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.45f);
        }

        static void SmallScrew(Canvas c, float cx, float cy, float r)
        {
            BigScrew(c, cx, cy, r, 10);
        }

        static void Leaf(Canvas c, float cx, float cy, float len, float wid, float rotDeg)
        {
            double a = rotDeg * Math.PI / 180;
            float cs = (float)Math.Cos(a), sn = (float)Math.Sin(a);
            Sdf leaf = delegate (float x, float y)
            {
                float lx = (x - cx) * cs + (y - cy) * sn, ly = -(x - cx) * sn + (y - cy) * cs;
                float t = Canvas.Clamp01((lx + len) / (2 * len));
                float halfW = wid * (float)Math.Sin(t * Math.PI);
                return Math.Max(Math.Abs(ly) - halfW, Math.Abs(lx) - len);
            };
            c.FillShape(delegate (float x, float y) { return leaf(x, y) - 4; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(leaf, delegate (float x, float y) { return C3.Rgb(110, 186, 72); }, new Shading { Bevel = 8, Specular = 0.3f });
            Sdf vein = delegate (float x, float y)
            {
                float lx = (x - cx) * cs + (y - cy) * sn, ly = -(x - cx) * sn + (y - cy) * cs;
                return Math.Max(Math.Abs(ly) - 1.5f, Math.Abs(lx) - len * 0.8f);
            };
            c.FillShape(vein, delegate (float x, float y) { return C3.Rgb(70, 140, 50); }, 0.8f);
        }

        // ------------------------------------------------------------------ mascot (placeholder)

        /// <summary>"Maple" the beaver, club founder - celebration placeholder, 512x640.</summary>
        static void Mascot(string file)
        {
            int w = 512, h = 640;
            var c = new Canvas(w, h);
            C3 fur = C3.Rgb(176, 108, 60), furD = C3.Rgb(130, 76, 40), belly = C3.Rgb(240, 200, 150);
            var furSh = new Shading { Bevel = 40, Depth = 1.4f, Specular = 0.12f, OutlineWidth = 6, Outline = Ink };
            // tail
            Sdf tail = delegate (float x, float y) { return Shapes.Ellipse(x, y, 380, 520, 90, 50); };
            c.Shaded(tail, delegate (float x, float y)
            {
                bool hatch = ((int)((x + y) / 18) + (int)((x - y + 1000) / 18)) % 2 == 0;
                return hatch ? C3.Rgb(96, 64, 46) : C3.Rgb(80, 52, 38);
            }, new Shading { Bevel = 20, Specular = 0.2f, OutlineWidth = 6, Outline = Ink });
            // feet
            foreach (float fx in new float[] { 196, 316 })
            {
                float ffx = fx;
                Sdf foot = delegate (float x, float y) { return Shapes.Ellipse(x, y, ffx, 596, 52, 26); };
                c.Shaded(foot, delegate (float x, float y) { return furD; }, new Shading { Bevel = 14, OutlineWidth = 6, Outline = Ink });
            }
            // body
            Sdf body = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256, 452, 122, 142); };
            c.Shaded(body, delegate (float x, float y) { return fur; }, furSh);
            Sdf bellyS = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256, 470, 80, 104); };
            c.Shaded(bellyS, delegate (float x, float y) { return belly; }, new Shading { Bevel = 30, Specular = 0.08f });
            // arms raised in celebration
            foreach (int side in new[] { -1, 1 })
            {
                int sd = side;
                Sdf arm = delegate (float x, float y) { return Shapes.Capsule(x, y, 256 + sd * 96, 392, 256 + sd * 176, 262, 26); };
                c.Shaded(arm, delegate (float x, float y) { return fur; }, new Shading { Bevel = 20, Specular = 0.1f, OutlineWidth = 6, Outline = Ink });
                Sdf paw = delegate (float x, float y) { return Shapes.Circle(x, y, 256 + sd * 182, 250, 30); };
                c.Shaded(paw, delegate (float x, float y) { return furD; }, new Shading { Bevel = 18, Specular = 0.1f, OutlineWidth = 6, Outline = Ink });
            }
            // ears
            foreach (int side in new[] { -1, 1 })
            {
                int sd = side;
                Sdf ear = delegate (float x, float y) { return Shapes.Circle(x, y, 256 + sd * 92, 168, 30); };
                c.Shaded(ear, delegate (float x, float y) { return furD; }, new Shading { Bevel = 14, OutlineWidth = 6, Outline = Ink });
            }
            // head
            Sdf head = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256, 262, 120, 110); };
            c.Shaded(head, delegate (float x, float y) { return fur; }, furSh);
            Sdf muzzle = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256, 310, 74, 52); };
            c.Shaded(muzzle, delegate (float x, float y) { return belly; }, new Shading { Bevel = 24, Specular = 0.1f });
            // teeth
            Sdf teeth = delegate (float x, float y) { return Shapes.Union(Shapes.RoundRect(x, y, 244, 344, 11, 16, 4), Shapes.RoundRect(x, y, 268, 344, 11, 16, 4)); };
            c.FillShape(delegate (float x, float y) { return teeth(x, y) - 4; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(teeth, delegate (float x, float y) { return C3.Rgb(255, 252, 240); }, new Shading { Bevel = 4, Specular = 0.4f });
            // smile
            Sdf smile = delegate (float x, float y) { return Shapes.Intersect(Math.Abs(Shapes.Circle(x, y, 256, 300, 30)) - 3.5f, 306 - y); };
            c.FillShape(smile, delegate (float x, float y) { return Ink; }, 1);
            // nose
            Sdf nose = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256, 290, 24, 16); };
            c.Shaded(nose, delegate (float x, float y) { return C3.Rgb(60, 36, 30); }, new Shading { Bevel = 10, Specular = 0.6f, Shininess = 30 });
            // happy eyes (closed arcs) with rosy cheeks
            foreach (int side in new[] { -1, 1 })
            {
                int sd = side;
                Sdf eye = delegate (float x, float y) { return Shapes.Intersect(Math.Abs(Shapes.Circle(x, y, 256 + sd * 46, 246, 20)) - 5, y - 244); };
                c.FillShape(eye, delegate (float x, float y) { return Ink; }, 1);
                Sdf cheek = delegate (float x, float y) { return Shapes.Ellipse(x, y, 256 + sd * 78, 292, 20, 12); };
                c.FillShape(cheek, delegate (float x, float y) { return C3.Rgb(240, 120, 110); }, 0.45f);
            }
            // yellow hard hat
            Sdf dome = delegate (float x, float y) { return Shapes.Intersect(Shapes.Ellipse(x, y, 256, 178, 112, 80), y - 182); };
            Sdf brim = delegate (float x, float y) { return Shapes.RoundRect(x, y, 256, 184, 138, 14, 12); };
            Sdf hat = delegate (float x, float y) { return Shapes.Union(dome(x, y), brim(x, y)); };
            c.FillShape(delegate (float x, float y) { return hat(x, y) - 6; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(dome, delegate (float x, float y) { return C3.Rgb(255, 204, 40); }, new Shading { Bevel = 30, Depth = 1.8f, Specular = 0.6f, Shininess = 20 });
            c.Shaded(brim, delegate (float x, float y) { return C3.Rgb(240, 176, 20); }, new Shading { Bevel = 8, Specular = 0.4f });
            Sdf ridge = delegate (float x, float y) { return Shapes.Intersect(Math.Abs(x - 256) - 10, dome(x, y)); };
            c.FillShape(ridge, delegate (float x, float y) { return C3.Rgb(255, 230, 120); }, 0.8f);
            c.Save(file);
        }

        // ------------------------------------------------------------------ clubhouse (placeholder)

        static void Clubhouse(string file)
        {
            int w = 1024, h = 800;
            var c = new Canvas(w, h);
            // trees behind
            Pine(c, 150, 560, 110, 360);
            Pine(c, 880, 580, 120, 400);
            Pine(c, 790, 600, 80, 260);
            // ground mound
            Sdf mound = delegate (float x, float y) { return Shapes.Ellipse(x, y, 512, 760, 470, 110); };
            c.Shaded(mound, delegate (float x, float y) { return C3.Rgb(118, 190, 78); }, new Shading { Bevel = 40, Specular = 0.05f, OutlineWidth = 5, Outline = C3.Rgb(46, 90, 30) });
            // chimney
            Sdf chimney = delegate (float x, float y) { return Shapes.RoundRect(x, y, 680, 280, 34, 70, 6); };
            c.Shaded(chimney, delegate (float x, float y) { return C3.Rgb(170, 110, 90); }, new Shading { Bevel = 8, OutlineWidth = 5, Outline = Ink });
            for (int i = 0; i < 3; i++)
            {
                float px = 690 + i * 18, py = 190 - i * 46, r = 22 + i * 8;
                Sdf puff = delegate (float x, float y) { return Shapes.Circle(x, y, px, py, r); };
                c.FillShape(puff, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.75f - i * 0.15f);
            }
            // log walls
            float left = 272, right = 752, top = 400;
            for (int i = 0; i < 6; i++)
            {
                float y0 = top + 25 + i * 50;
                float yy = y0;
                Sdf log = delegate (float x, float y) { return Shapes.Capsule(x, y, left, yy, right, yy, 25); };
                c.Shaded(log, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(196, 130, 74), C3.Rgb(150, 94, 50), 400 + i, 0.5f); },
                    new Shading { Bevel = 22, Depth = 1.6f, Specular = 0.15f, OutlineWidth = 4, Outline = Ink });
                foreach (float ex in new float[] { left, right })
                {
                    float eex = ex;
                    Sdf end = delegate (float x, float y) { return Shapes.Circle(x, y, eex, yy, 21); };
                    c.Shaded(end, delegate (float x, float y)
                    {
                        float d = (float)Math.Sqrt((x - eex) * (x - eex) + (y - yy) * (y - yy));
                        return C3.Lerp(C3.Rgb(244, 204, 140), C3.Rgb(210, 156, 92), 0.5f + 0.5f * (float)Math.Sin(d * 1.1f));
                    }, new Shading { Bevel = 4, OutlineWidth = 3, Outline = Ink });
                }
            }
            // roof
            Sdf roof = delegate (float x, float y) { return Shapes.Polygon(x, y, new float[] { 512, 820, 204 }, new float[] { 150, 420, 420 }) - 14; };
            c.Shadow(roof, 0, 14, 12, 0.4f, new C3(0, 0, 0));
            c.Shaded(roof, delegate (float x, float y)
            {
                bool row = ((int)(y / 34)) % 2 == 0;
                float off = row ? 0 : 30;
                bool seam = ((x + off) % 60) < 4 || (y % 34) < 3;
                C3 baseC = C3.Lerp(C3.Rgb(204, 84, 60), C3.Rgb(160, 56, 44), Canvas.Clamp01((y - 150) / 270f));
                return seam ? baseC * 0.7f : baseC;
            }, new Shading { Bevel = 16, Depth = 1.6f, Specular = 0.2f, OutlineWidth = 6, Outline = Ink });
            // door and windows with warm light
            Sdf door = delegate (float x, float y) { return Shapes.Union(Shapes.RoundRect(x, y, 512, 630, 56, 72, 10), Shapes.Circle(x, y, 512, 560, 56)); };
            c.Shaded(door, delegate (float x, float y) { return Wood.Grain(y, x, C3.Rgb(140, 84, 44), C3.Rgb(104, 60, 30), 61, 0.6f); },
                new Shading { Bevel = 10, Specular = 0.15f, OutlineWidth = 5, Outline = Ink });
            Sdf knob = delegate (float x, float y) { return Shapes.Circle(x, y, 544, 636, 8); };
            c.Shaded(knob, delegate (float x, float y) { return C3.Rgb(250, 200, 60); }, new Shading { Dome = true, DomeRadius = 8, Specular = 0.8f });
            foreach (float wx in new float[] { 362, 662 })
            {
                float wwx = wx;
                Sdf win = delegate (float x, float y) { return Shapes.RoundRect(x, y, wwx, 540, 52, 52, 10); };
                c.FillShape(delegate (float x, float y) { return win(x, y) - 14; }, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(226, 170, 104), C3.Rgb(180, 124, 70), 71, 0.5f); }, 1);
                c.FillShape(delegate (float x, float y) { return win(x, y) - 18; }, delegate (float x, float y) { return Ink; }, 0);
                c.FillShape(win, delegate (float x, float y) { return C3.Lerp(C3.Rgb(255, 236, 150), C3.Rgb(255, 196, 90), Canvas.Clamp01((y - 488) / 104f)); }, 1);
                Sdf cross = delegate (float x, float y) { return Shapes.Intersect(Shapes.Union(Math.Abs(x - wwx) - 5, Math.Abs(y - 540) - 5), win(x, y)); };
                c.FillShape(cross, delegate (float x, float y) { return C3.Rgb(150, 96, 52); }, 1);
            }
            // sign
            Sdf sign = delegate (float x, float y) { return Shapes.RoundRect(x, y, 512, 418, 120, 36, 14); };
            c.Shaded(sign, delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(250, 206, 130), C3.Rgb(214, 156, 86), 81, 0.5f); },
                new Shading { Bevel = 10, Specular = 0.3f, OutlineWidth = 5, Outline = Ink });
            using (Bitmap bmp = new Bitmap(w, h))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (GraphicsPath t = TextPath("CLUB", Family("Fredoka"), 50, 512, 420))
                    g.FillPath(new SolidBrush(Color.FromArgb(255, 96, 52, 22)), t);
                c.DrawBitmap(bmp, 0, 0);
            }
            // bushes in front
            Bush(c, 250, 700, 70);
            Bush(c, 790, 705, 80);
            c.Save(file);
        }

        static void Pine(Canvas c, float cx, float baseY, float halfW, float height)
        {
            Sdf trunk = delegate (float x, float y) { return Shapes.RoundRect(x, y, cx, baseY + 20, 16, 40, 4); };
            c.Shaded(trunk, delegate (float x, float y) { return C3.Rgb(120, 76, 44); }, new Shading { Bevel = 6, OutlineWidth = 4, Outline = Ink });
            for (int i = 0; i < 3; i++)
            {
                float t0 = baseY - height * (0.1f + i * 0.28f);
                float hw = halfW * (1 - i * 0.22f);
                float tt = t0, hhw = hw;
                Sdf tier = delegate (float x, float y) { return Shapes.Polygon(x, y, new float[] { cx, cx + hhw, cx - hhw }, new float[] { tt - height * 0.42f, tt, tt }) - 8; };
                c.Shaded(tier, delegate (float x, float y) { return C3.Lerp(C3.Rgb(70, 150, 80), C3.Rgb(44, 110, 58), Canvas.Clamp01((y - tt + height * 0.4f) / (height * 0.4f))); },
                    new Shading { Bevel = 18, Specular = 0.1f, OutlineWidth = 4, Outline = C3.Rgb(28, 64, 34) });
            }
        }

        static void Bush(Canvas c, float cx, float cy, float r)
        {
            Sdf b = delegate (float x, float y)
            {
                float a = Shapes.Circle(x, y, cx, cy, r);
                float l = Shapes.Circle(x, y, cx - r * 0.8f, cy + r * 0.2f, r * 0.7f);
                float rr = Shapes.Circle(x, y, cx + r * 0.8f, cy + r * 0.25f, r * 0.65f);
                return Shapes.SmoothUnion(Shapes.SmoothUnion(a, l, 10), rr, 10);
            };
            c.Shaded(b, delegate (float x, float y) { return C3.Rgb(96, 172, 70); }, new Shading { Bevel = 30, Specular = 0.12f, OutlineWidth = 5, Outline = C3.Rgb(36, 80, 30) });
        }

        // ------------------------------------------------------------------ app icon (placeholder)

        static void AppIcon(string file)
        {
            int s = 1024; var c = new Canvas(s, s);
            c.Fill(delegate (float x, float y)
            {
                float d = (float)Math.Sqrt((x - 512) * (x - 512) + (y - 440) * (y - 440)) / 720f;
                return C3.Lerp(C3.Rgb(120, 214, 170), C3.Rgb(30, 120, 110), Canvas.Clamp01(d));
            }, 1);
            // diagonal plank
            Sdf plank = delegate (float x, float y) { return Shapes.Capsule(x, y, 220, 760, 800, 300, 120); };
            c.Shadow(plank, 16, 30, 30, 0.45f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return plank(x, y) - 12; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(plank, delegate (float x, float y)
            {
                float u = (x - 220) * 0.78f - (y - 760) * 0.62f, v = (x - 220) * 0.62f + (y - 760) * 0.78f;
                return Wood.Grain(u, v, C3.Rgb(246, 186, 104), C3.Rgb(200, 132, 62), 3, 0.32f);
            }, new Shading { Bevel = 40, Depth = 2.2f, Specular = 0.35f });
            BigScrew(c, 690, 388, 120, 22);
            Sdf hole = delegate (float x, float y) { return Shapes.Circle(x, y, 330, 672, 52); };
            c.FillShape(hole, delegate (float x, float y) { return C3.Rgb(70, 40, 20); }, 1);
            Sdf hole2 = delegate (float x, float y) { return Shapes.Circle(x, y, 330, 676, 38); };
            c.FillShape(hole2, delegate (float x, float y) { return C3.Rgb(20, 12, 8); }, 1);
            c.Save(file);
        }
    }
}
