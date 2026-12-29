// Screw Club - gameplay sprites: planks, holes, screws, board, shadows, particles.

using System;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class ArtWorld
    {
        // Wood tones (light, dark). Neighbouring layers use clearly different tones.
        public static readonly C3[][] Tones =
        {
            new[] { C3.Rgb(246, 214, 160), C3.Rgb(214, 172, 112) }, // 0 birch
            new[] { C3.Rgb(234, 168, 92),  C3.Rgb(190, 118, 56) },  // 1 honey oak
            new[] { C3.Rgb(206, 112, 74),  C3.Rgb(156, 72, 46) },   // 2 cherry
            new[] { C3.Rgb(242, 194, 108), C3.Rgb(204, 148, 70) },  // 3 golden maple
            new[] { C3.Rgb(160, 106, 70),  C3.Rgb(108, 68, 42) },   // 4 walnut
            new[] { C3.Rgb(214, 140, 96),  C3.Rgb(162, 92, 58) },   // 5 teak
        };

        public static void Generate(string dir)
        {
            for (int t = 0; t < Tones.Length; t++) Plank(Path.Combine(dir, "plank_" + t + ".png"), t);
            PlankShadow(Path.Combine(dir, "plank_shadow.png"));
            PlankHole(Path.Combine(dir, "plank_hole.png"));
            BoardHole(Path.Combine(dir, "board_hole.png"));
            HoleGlow(Path.Combine(dir, "hole_glow.png"));
            ScrewHead(Path.Combine(dir, "screw_head.png"));
            ScrewShadow(Path.Combine(dir, "screw_shadow.png"));
            ScrewThread(Path.Combine(dir, "screw_thread.png"));
            Board(Path.Combine(dir, "board.png"));
            Particle(Path.Combine(dir, "fx_spark.png"), 32, 0.9f);
            Dust(Path.Combine(dir, "fx_dust.png"));
            Confetti(Path.Combine(dir, "fx_confetti.png"));
            Glow(Path.Combine(dir, "fx_glow.png"));
        }

        /// <summary>
        /// Plank bar 384x96 with round ends (radius 48). Used as a 9-sliced sprite
        /// (left/right border 48 px) so one image fits every plank length.
        /// </summary>
        public static void Plank(string file, int tone)
        {
            int w = 384, h = 96;
            var c = new Canvas(w, h);
            float r = 46;
            Sdf shape = delegate (float x, float y) { return Shapes.Capsule(x, y, 48, 48, w - 48, 48, r); };
            C3 light = Tones[tone][0], dark = Tones[tone][1];
            int seed = 100 + tone * 31;
            ColorAt col = delegate (float x, float y) { return Wood.Grain(x, y, light, dark, seed, 0.55f); };
            var s = new Shading { Bevel = 13, Depth = 2.2f, Specular = 0.28f, Shininess = 22, OutlineWidth = 2.5f, Outline = C3.Lerp(dark, C3.Rgb(40, 22, 12), 0.6f) };
            c.Shaded(shape, col, s);
            // Varnish gloss: soft band along the upper part.
            Sdf band = delegate (float x, float y) { return Shapes.Capsule(x, y, 56, 30, w - 56, 30, 7); };
            c.Gloss(shape, band, 0.22f);
            c.Save(file);
        }

        public static void PlankShadow(string file)
        {
            int w = 384, h = 128;
            var c = new Canvas(w, h);
            Sdf shape = delegate (float x, float y) { return Shapes.Capsule(x, y, 64, 64, w - 64, 64, 40); };
            c.Shadow(shape, 0, 0, 18, 0.55f, new C3(0.08f, 0.04f, 0.02f));
            c.Save(file);
        }

        /// <summary>Hole drilled through a plank (seen from the front).</summary>
        public static void PlankHole(string file)
        {
            int s = 64; var c = new Canvas(s, s);
            Sdf rim = delegate (float x, float y) { return Shapes.Circle(x, y, 32, 32, 22); };
            Sdf hole = delegate (float x, float y) { return Shapes.Circle(x, y, 32, 32, 16); };
            // countersink rim: darker wood ring lit from top-left (concave: light from bottom-right)
            ColorAt ring = delegate (float x, float y)
            {
                float k = Canvas.Clamp01(0.5f + ((x - 32) + (y - 32)) / 50f);
                return C3.Lerp(C3.Rgb(70, 42, 24), C3.Rgb(150, 104, 66), k);
            };
            c.FillShape(rim, ring, 0.75f);
            ColorAt inner = delegate (float x, float y)
            {
                float k = Canvas.Clamp01(((y - 16) / 32f));
                return C3.Lerp(C3.Rgb(14, 8, 4), C3.Rgb(46, 28, 16), k);
            };
            c.FillShape(hole, inner, 1f);
            c.Save(file);
        }

        /// <summary>Empty hole in the board.</summary>
        public static void BoardHole(string file)
        {
            int s = 64; var c = new Canvas(s, s);
            Sdf outer = delegate (float x, float y) { return Shapes.Circle(x, y, 32, 32, 23); };
            Sdf hole = delegate (float x, float y) { return Shapes.Circle(x, y, 32, 32, 17); };
            ColorAt ring = delegate (float x, float y)
            {
                float k = Canvas.Clamp01(0.5f + ((x - 32) + (y - 32)) / 46f);
                return C3.Lerp(C3.Rgb(40, 26, 18), C3.Rgb(140, 104, 76), k);
            };
            c.FillShape(outer, ring, 0.9f);
            ColorAt inner = delegate (float x, float y)
            {
                float d = (float)Math.Sqrt((x - 32) * (x - 32) + (y - 36) * (y - 36));
                return C3.Lerp(C3.Rgb(4, 2, 2), C3.Rgb(30, 20, 14), Canvas.Clamp01(d / 30f));
            };
            c.FillShape(hole, inner, 1f);
            c.Save(file);
        }

        public static void HoleGlow(string file)
        {
            int s = 96; var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = (float)Math.Sqrt((x + 0.5f - 48) * (x + 0.5f - 48) + (y + 0.5f - 48) * (y + 0.5f - 48));
                    float ring = (float)Math.Exp(-Math.Pow((d - 26) / 6.5, 2));
                    float inner = Canvas.Clamp01(1 - d / 26f) * 0.25f;
                    c.Blend(x, y, new C3(1, 1, 1), Canvas.Clamp01(ring + inner));
                }
            c.Save(file);
        }

        /// <summary>Shiny metal screw head with a cross slot, 128x128.</summary>
        public static void ScrewHead(string file)
        {
            int s = 128; var c = new Canvas(s, s);
            float cx = 64, cy = 64, R = 54;
            Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, cx, cy, R); };
            ColorAt metal = delegate (float x, float y)
            {
                // brushed steel: concentric fine rings + soft anisotropic streak
                float dx = x - cx, dy = y - cy;
                float d = (float)Math.Sqrt(dx * dx + dy * dy);
                float ang = (float)Math.Atan2(dy, dx);
                float rings = Noise.Value(d * 0.9f, 3, 7) * 0.08f;
                float streak = (float)Math.Pow(Math.Abs(Math.Cos(ang + 0.8)), 6) * 0.18f;
                float b = 0.70f + rings + streak;
                return new C3(b * 0.93f, b * 0.96f, b * 1.0f);
            };
            var sh = new Shading { Dome = true, DomeRadius = 40, Depth = 3.2f, Ambient = 0.55f, Diffuse = 0.55f, Specular = 0.85f, Shininess = 40, OutlineWidth = 2.5f, Outline = C3.Rgb(46, 48, 56) };
            c.Shaded(head, metal, sh);
            // Cross slot (Phillips)
            Sdf slot = delegate (float x, float y)
            {
                float a = Shapes.RoundRect(x, y, cx, cy, 30, 7.5f, 4);
                float b = Shapes.RoundRect(x, y, cx, cy, 7.5f, 30, 4);
                return Shapes.Union(a, b);
            };
            ColorAt slotCol = delegate (float x, float y)
            {
                // inside the recess: dark at the top edge (in shadow), lighter at the bottom edge
                float k = Canvas.Clamp01((y - (cy - 30)) / 60f);
                float k2 = Canvas.Clamp01((x - (cx - 30)) / 60f);
                return C3.Lerp(C3.Rgb(30, 32, 38), C3.Rgb(120, 124, 134), k * 0.6f + k2 * 0.4f);
            };
            c.FillShape(slot, slotCol, 1f);
            // thin highlight on the lower-right lip of the slot
            Sdf lip = delegate (float x, float y) { return Math.Abs(slot(x - 1.5f, y - 1.5f)) - 0.8f; };
            Sdf lipMask = delegate (float x, float y) { return Shapes.Intersect(lip(x, y), -slot(x, y)); };
            c.FillShape(lipMask, delegate (float x, float y) { return new C3(0.95f, 0.97f, 1f); }, 0.55f);
            // specular glint
            Sdf glint = delegate (float x, float y) { return Shapes.Ellipse(x, y, cx - 22, cy - 26, 12, 7); };
            c.FillShape(glint, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.35f);
            c.Save(file);
        }

        public static void ScrewShadow(string file)
        {
            int s = 128; var c = new Canvas(s, s);
            Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, 64, 64, 46); };
            c.Shadow(head, 0, 0, 14, 0.65f, new C3(0.05f, 0.03f, 0.02f));
            c.Save(file);
        }

        /// <summary>Threaded shaft shown under a lifted screw, 48x128 (top = under the head).</summary>
        public static void ScrewThread(string file)
        {
            int w = 48, h = 128; var c = new Canvas(w, h);
            Sdf shaft = delegate (float x, float y)
            {
                float taper = y > 100 ? (y - 100) / 28f * 10 : 0;
                return Shapes.RoundRect(x, y, 24, 64, 13 - taper, 62, 4);
            };
            ColorAt col = delegate (float x, float y)
            {
                float across = (x - 24) / 13f;
                float cyl = 0.55f + 0.45f * (float)Math.Cos(across * 1.4 + 0.5);
                float thread = 0.5f + 0.5f * (float)Math.Sin((y + x * 0.35f) * 0.75f);
                float b = cyl * (0.75f + 0.25f * thread);
                return new C3(b * 0.9f, b * 0.93f, b);
            };
            c.FillShape(shaft, col, 1f);
            c.Save(file);
        }

        /// <summary>Board the planks are screwed to: dark wood panel with a raised frame. 9-slice, 256x256, border 72.</summary>
        public static void Board(string file)
        {
            int s = 256; var c = new Canvas(s, s);
            Sdf outer = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 128, 124, 124, 44); };
            Sdf inner = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, 128, 96, 96, 22); };
            C3 l = C3.Rgb(132, 92, 62), d = C3.Rgb(96, 64, 44);
            ColorAt frame = delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(176, 120, 76), C3.Rgb(128, 82, 50), 77, 0.4f); };
            c.Shaded(outer, frame, new Shading { Bevel = 16, Depth = 2f, Specular = 0.2f, OutlineWidth = 3, Outline = C3.Rgb(44, 26, 16) });
            // recessed centre panel (lit from the opposite side = sunk in)
            ColorAt panel = delegate (float x, float y) { return Wood.Grain(y, x, l, d, 91, 0.25f); };
            c.FillShape(inner, panel, 1f);
            // inner shadow along top/left of the recess
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dd = inner(x + 0.5f, y + 0.5f);
                    if (dd > 0) continue;
                    float sh = Canvas.Clamp01(1 + dd / 14f) * 0.45f;
                    float dir = Canvas.Clamp01(0.5f - ((x - 128) + (y - 128)) / 220f);
                    c.Blend(x, y, new C3(0.05f, 0.03f, 0.02f), sh * (0.4f + 0.6f * dir));
                }
            c.Save(file);
        }

        public static void Particle(string file, int s, float hard)
        {
            var c = new Canvas(s, s);
            float m = s / 2f;
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - m) / m, dy = (y + 0.5f - m) / m;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float core = Canvas.Clamp01(1 - d / 0.35f);
                    float glow = (float)Math.Exp(-d * d * 6) * 0.8f;
                    float cross = (float)(Math.Exp(-dx * dx * 140) + Math.Exp(-dy * dy * 140)) * Canvas.Clamp01(1 - d) * 0.6f;
                    c.Blend(x, y, new C3(1, 1, 1), Canvas.Clamp01(core + glow + cross * hard));
                }
            c.Save(file);
        }

        public static void Dust(string file)
        {
            int s = 64; var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - 32) / 32f, dy = (y + 0.5f - 32) / 32f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float n = Noise.Fbm(x * 0.12f, y * 0.12f, 5, 3);
                    float a = Canvas.Clamp01(1 - d) * (0.5f + n * 0.7f);
                    c.Blend(x, y, new C3(1, 1, 1), Canvas.Clamp01(a * a * 1.4f));
                }
            c.Save(file);
        }

        public static void Confetti(string file)
        {
            var c = new Canvas(24, 36);
            Sdf r = delegate (float x, float y) { return Shapes.RoundRect(x, y, 12, 18, 9, 15, 3); };
            c.Shaded(r, delegate (float x, float y) { return new C3(0.95f, 0.95f, 0.95f); }, new Shading { Bevel = 4, Specular = 0.4f });
            c.Save(file);
        }

        public static void Glow(string file)
        {
            int s = 128; var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - 64) / 64f, dy = (y + 0.5f - 64) / 64f;
                    float d = dx * dx + dy * dy;
                    c.Blend(x, y, new C3(1, 1, 1), (float)Math.Exp(-d * 4.5) * Canvas.Clamp01(1 - d));
                }
            c.Save(file);
        }
    }
}
