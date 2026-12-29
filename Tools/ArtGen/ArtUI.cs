// Screw Club - interface sprites: chunky buttons, wooden panels, ribbon, counters, icons.

using System;
using System.IO;

namespace ScrewClub.ArtGen
{
    public static class ArtUI
    {
        static readonly C3 Ink = C3.Rgb(58, 34, 20);        // dark brown outline used everywhere
        static readonly C3 Cream = C3.Rgb(255, 247, 228);

        public static void Generate(string dir)
        {
            Button(dir, "green", C3.Rgb(132, 214, 72), C3.Rgb(66, 158, 40), C3.Rgb(40, 104, 28));
            Button(dir, "orange", C3.Rgb(255, 186, 72), C3.Rgb(236, 122, 30), C3.Rgb(168, 78, 18));
            Button(dir, "blue", C3.Rgb(96, 194, 246), C3.Rgb(40, 130, 214), C3.Rgb(26, 84, 152));
            Button(dir, "red", C3.Rgb(248, 108, 92), C3.Rgb(206, 52, 46), C3.Rgb(140, 30, 30));
            Button(dir, "wood", C3.Rgb(226, 166, 98), C3.Rgb(176, 112, 60), C3.Rgb(112, 66, 34));
            RoundButton(dir, "green", C3.Rgb(132, 214, 72), C3.Rgb(66, 158, 40), C3.Rgb(40, 104, 28));
            RoundButton(dir, "wood", C3.Rgb(226, 166, 98), C3.Rgb(176, 112, 60), C3.Rgb(112, 66, 34));
            RoundButton(dir, "blue", C3.Rgb(96, 194, 246), C3.Rgb(40, 130, 214), C3.Rgb(26, 84, 152));
            RoundButton(dir, "red", C3.Rgb(248, 108, 92), C3.Rgb(206, 52, 46), C3.Rgb(140, 30, 30));
            PanelWood(Path.Combine(dir, "panel_wood.png"));
            PanelPaper(Path.Combine(dir, "panel_paper.png"));
            Ribbon(Path.Combine(dir, "ribbon.png"));
            CounterPill(Path.Combine(dir, "counter_pill.png"));
            White(Path.Combine(dir, "white.png"));
            Vignette(Path.Combine(dir, "vignette.png"));
            Coin(Path.Combine(dir, "icon_coin.png"), 128);
            Star(Path.Combine(dir, "icon_star.png"), 128, true);
            Star(Path.Combine(dir, "star_big_full.png"), 256, true);
            Star(Path.Combine(dir, "star_big_empty.png"), 256, false);
            WoodIcon(Path.Combine(dir, "icon_wood.png"), 128);
            Icons(dir);
        }

        // ------------------------------------------------------------------ buttons

        /// <summary>Wide chunky button 256x176, face on top of a darker base. 9-slice border L/R 60, top 56, bottom 72.</summary>
        static void Button(string dir, string name, C3 top, C3 bottom, C3 lip)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                int w = 256, h = 176;
                var c = new Canvas(w, h);
                float faceY = pressed == 1 ? 86 : 76, lipOff = pressed == 1 ? 6 : 16;
                Sdf face = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, faceY, 118, 64, 42); };
                Sdf baseS = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, faceY + lipOff, 118, 64, 42); };
                Sdf all = delegate (float x, float y) { return Shapes.Union(face(x, y), baseS(x, y)); };
                c.Shadow(all, 0, 6, 8, 0.35f, new C3(0, 0, 0));
                c.FillShape(delegate (float x, float y) { return all(x, y) - 4; }, delegate (float x, float y) { return Ink; }, 1);
                c.Shaded(baseS, delegate (float x, float y) { return lip; }, new Shading { Bevel = 8, Specular = 0.1f });
                bool wood = name == "wood";
                ColorAt faceCol = delegate (float x, float y)
                {
                    float t = Canvas.Clamp01((y - (faceY - 64)) / 128f);
                    C3 g = C3.Lerp(top, bottom, t);
                    if (wood) g = C3.Lerp(g, Wood.Grain(x, y, top, bottom, 12, 0.5f), 0.6f);
                    return g;
                };
                c.Shaded(face, faceCol, new Shading { Bevel = 14, Depth = 1.8f, Specular = 0.3f, Shininess = 20, Ambient = 0.7f, Diffuse = 0.4f });
                Sdf band = delegate (float x, float y) { return Shapes.RoundRect(x, y, 128, faceY - 34, 92, 14, 14); };
                c.Gloss(face, band, 0.32f);
                c.Save(Path.Combine(dir, "btn_" + name + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        /// <summary>Round icon button 176x184.</summary>
        static void RoundButton(string dir, string name, C3 top, C3 bottom, C3 lip)
        {
            for (int pressed = 0; pressed < 2; pressed++)
            {
                int w = 176, h = 184;
                var c = new Canvas(w, h);
                float faceY = pressed == 1 ? 92 : 82, lipOff = pressed == 1 ? 5 : 14;
                Sdf face = delegate (float x, float y) { return Shapes.Circle(x, y, 88, faceY, 72); };
                Sdf baseS = delegate (float x, float y) { return Shapes.Circle(x, y, 88, faceY + lipOff, 72); };
                Sdf all = delegate (float x, float y) { return Shapes.Union(face(x, y), baseS(x, y)); };
                c.Shadow(all, 0, 6, 8, 0.35f, new C3(0, 0, 0));
                c.FillShape(delegate (float x, float y) { return all(x, y) - 4; }, delegate (float x, float y) { return Ink; }, 1);
                c.Shaded(baseS, delegate (float x, float y) { return lip; }, new Shading { Bevel = 8, Specular = 0.1f });
                bool wood = name == "wood";
                ColorAt faceCol = delegate (float x, float y)
                {
                    float t = Canvas.Clamp01((y - (faceY - 72)) / 144f);
                    C3 g = C3.Lerp(top, bottom, t);
                    if (wood) g = C3.Lerp(g, Wood.Grain(x, y, top, bottom, 13, 0.5f), 0.6f);
                    return g;
                };
                c.Shaded(face, faceCol, new Shading { Bevel = 16, Depth = 1.8f, Specular = 0.3f, Ambient = 0.7f, Diffuse = 0.4f });
                Sdf band = delegate (float x, float y) { return Shapes.Ellipse(x, y, 88, faceY - 40, 44, 14); };
                c.Gloss(face, band, 0.3f);
                c.Save(Path.Combine(dir, "btn_round_" + name + (pressed == 1 ? "_pressed" : "") + ".png"));
            }
        }

        // ------------------------------------------------------------------ panels

        /// <summary>Wooden popup frame 320x320, 9-slice border 96.</summary>
        static void PanelWood(string file)
        {
            int s = 320; var c = new Canvas(s, s);
            Sdf outer = delegate (float x, float y) { return Shapes.RoundRect(x, y, 160, 160, 150, 150, 56); };
            Sdf inner = delegate (float x, float y) { return Shapes.RoundRect(x, y, 160, 160, 118, 118, 30); };
            c.Shadow(outer, 0, 10, 14, 0.45f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return outer(x, y) - 5; }, delegate (float x, float y) { return Ink; }, 1);
            ColorAt frame = delegate (float x, float y) { return Wood.Grain(x, y, C3.Rgb(214, 150, 86), C3.Rgb(162, 100, 52), 41, 0.45f); };
            c.Shaded(outer, frame, new Shading { Bevel = 20, Depth = 2f, Specular = 0.25f });
            ColorAt innerCol = delegate (float x, float y) { return Wood.Grain(y, x, C3.Rgb(176, 116, 70), C3.Rgb(140, 88, 50), 43, 0.3f); };
            c.FillShape(inner, innerCol, 1);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = inner(x + 0.5f, y + 0.5f);
                    if (d > 0) continue;
                    float sh = Canvas.Clamp01(1 + d / 16f) * 0.5f;
                    float dir = Canvas.Clamp01(0.55f - (y - 160) / 300f);
                    c.Blend(x, y, new C3(0.1f, 0.05f, 0.02f), sh * dir);
                }
            // corner screws
            float[] cx = { 40, 280, 40, 280 }, cy = { 40, 40, 280, 280 };
            for (int i = 0; i < 4; i++) MiniScrew(c, cx[i], cy[i], 11);
            c.Save(file);
        }

        static void MiniScrew(Canvas c, float x0, float y0, float r)
        {
            Sdf head = delegate (float x, float y) { return Shapes.Circle(x, y, x0, y0, r); };
            c.Shadow(head, 1.5f, 2.5f, 3, 0.45f, new C3(0, 0, 0));
            c.Shaded(head, delegate (float x, float y) { return C3.Rgb(196, 200, 210); },
                new Shading { Dome = true, DomeRadius = r, Depth = 3, Specular = 0.8f, Shininess = 30, OutlineWidth = 1.5f, Outline = C3.Rgb(50, 50, 58) });
            Sdf slot = delegate (float x, float y) { return Shapes.Union(Shapes.RoundRect(x, y, x0, y0, r * 0.62f, r * 0.16f, 1), Shapes.RoundRect(x, y, x0, y0, r * 0.16f, r * 0.62f, 1)); };
            c.FillShape(slot, delegate (float x, float y) { return C3.Rgb(60, 62, 70); }, 1);
        }

        /// <summary>Cream content panel 192x192, 9-slice border 56.</summary>
        static void PanelPaper(string file)
        {
            int s = 192; var c = new Canvas(s, s);
            Sdf box = delegate (float x, float y) { return Shapes.RoundRect(x, y, 96, 96, 92, 92, 36); };
            c.FillShape(delegate (float x, float y) { return box(x, y) - 3; }, delegate (float x, float y) { return C3.Rgb(120, 76, 44); }, 1);
            ColorAt paper = delegate (float x, float y)
            {
                float n = Noise.Fbm(x * 0.05f, y * 0.05f, 3, 3);
                return C3.Lerp(C3.Rgb(255, 244, 218), C3.Rgb(244, 224, 186), n * 0.6f);
            };
            c.FillShape(box, paper, 1);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float d = box(x + 0.5f, y + 0.5f);
                    if (d > 0) continue;
                    float sh = Canvas.Clamp01(1 + d / 10f) * 0.22f;
                    float dir = Canvas.Clamp01(0.7f - (y - 96) / 140f);
                    c.Blend(x, y, new C3(0.35f, 0.2f, 0.08f), sh * dir);
                }
            c.Save(file);
        }

        /// <summary>Red title ribbon 640x176, 9-slice border L/R 150.</summary>
        static void Ribbon(string file)
        {
            int w = 640, h = 176; var c = new Canvas(w, h);
            C3 red = C3.Rgb(226, 72, 58), redD = C3.Rgb(150, 36, 32);
            // tails
            Sdf tailL = delegate (float x, float y) { return Shapes.Polygon(x, y, new float[] { 20, 120, 120, 20, 56 }, new float[] { 60, 60, 150, 150, 105 }); };
            Sdf tailR = delegate (float x, float y) { return Shapes.Polygon(x, y, new float[] { w - 20, w - 120, w - 120, w - 20, w - 56 }, new float[] { 60, 60, 150, 150, 105 }); };
            Sdf tails = delegate (float x, float y) { return Shapes.Union(tailL(x, y), tailR(x, y)); };
            Sdf body = delegate (float x, float y) { return Shapes.RoundRect(x, y, w / 2f, 82, w / 2f - 70, 58, 14); };
            Sdf all = delegate (float x, float y) { return Shapes.Union(tails(x, y), body(x, y)); };
            c.Shadow(all, 0, 8, 10, 0.4f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return all(x, y) - 4; }, delegate (float x, float y) { return Ink; }, 1);
            c.Shaded(tails, delegate (float x, float y) { return redD; }, new Shading { Bevel = 6, Specular = 0.1f });
            ColorAt bc = delegate (float x, float y) { return C3.Lerp(C3.Rgb(244, 98, 80), red, Canvas.Clamp01((y - 24) / 116f)); };
            c.Shaded(body, bc, new Shading { Bevel = 12, Depth = 1.6f, Specular = 0.25f });
            Sdf band = delegate (float x, float y) { return Shapes.RoundRect(x, y, w / 2f, 46, w / 2f - 100, 8, 8); };
            c.Gloss(body, band, 0.3f);
            // stitched edges
            for (int x = 90; x < w - 90; x += 18)
            {
                float xx = x;
                Sdf st = delegate (float px, float py) { return Shapes.Union(Shapes.RoundRect(px, py, xx, 36, 5, 1.6f, 1.5f), Shapes.RoundRect(px, py, xx, 128, 5, 1.6f, 1.5f)); };
                c.FillShape(st, delegate (float px, float py) { return C3.Rgb(255, 214, 200); }, 0.7f);
            }
            c.Save(file);
        }

        /// <summary>Dark pill behind the coin/star/wood counters, 240x96, 9-slice border 48.</summary>
        static void CounterPill(string file)
        {
            int w = 240, h = 96; var c = new Canvas(w, h);
            Sdf pill = delegate (float x, float y) { return Shapes.RoundRect(x, y, 120, 48, 114, 40, 40); };
            c.FillShape(delegate (float x, float y) { return pill(x, y) - 3; }, delegate (float x, float y) { return C3.Rgb(255, 226, 170); }, 0.55f);
            c.FillShape(pill, delegate (float x, float y) { return C3.Lerp(C3.Rgb(70, 40, 24), C3.Rgb(92, 56, 34), Canvas.Clamp01((y - 8) / 80f)); }, 0.92f);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float d = pill(x + 0.5f, y + 0.5f);
                    if (d > 0) continue;
                    float sh = Canvas.Clamp01(1 + d / 8f) * 0.4f * Canvas.Clamp01(0.8f - (y - 48) / 60f);
                    c.Blend(x, y, new C3(0, 0, 0), sh);
                }
            c.Save(file);
        }

        static void White(string file)
        {
            var c = new Canvas(8, 8);
            c.Fill(delegate (float x, float y) { return new C3(1, 1, 1); }, 1);
            c.Save(file);
        }

        static void Vignette(string file)
        {
            int s = 256; var c = new Canvas(s, s);
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f - 128) / 128f, dy = (y + 0.5f - 128) / 128f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    c.Blend(x, y, new C3(0.06f, 0.03f, 0.01f), Canvas.Clamp01((d - 0.55f) / 0.6f) * 0.85f);
                }
            c.Save(file);
        }

        // ------------------------------------------------------------------ currency icons

        public static void Coin(string file, int s)
        {
            var c = new Canvas(s, s);
            float m = s / 2f, R = s * 0.42f;
            Sdf disc = delegate (float x, float y) { return Shapes.Circle(x, y, m, m, R); };
            c.Shadow(disc, s * 0.02f, s * 0.04f, s * 0.04f, 0.4f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return disc(x, y) - s * 0.03f; }, delegate (float x, float y) { return C3.Rgb(110, 62, 10); }, 1);
            c.Shaded(disc, delegate (float x, float y) { return C3.Rgb(255, 196, 48); }, new Shading { Bevel = s * 0.09f, Depth = 2.4f, Specular = 0.7f, Shininess = 24 });
            Sdf ring = delegate (float x, float y) { return Math.Abs(Shapes.Circle(x, y, m, m, R * 0.72f)) - s * 0.018f; };
            c.FillShape(ring, delegate (float x, float y) { return C3.Rgb(214, 140, 20); }, 0.9f);
            // embossed screw cross in the middle
            Sdf cross = delegate (float x, float y) { return Shapes.Union(Shapes.RoundRect(x, y, m, m, R * 0.42f, R * 0.12f, s * 0.02f), Shapes.RoundRect(x, y, m, m, R * 0.12f, R * 0.42f, s * 0.02f)); };
            c.Shaded(cross, delegate (float x, float y) { return C3.Rgb(255, 222, 110); }, new Shading { Bevel = s * 0.03f, Depth = 2f, Specular = 0.6f });
            Sdf glint = delegate (float x, float y) { return Shapes.Ellipse(x, y, m - R * 0.38f, m - R * 0.45f, R * 0.22f, R * 0.12f); };
            c.FillShape(glint, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.5f);
            c.Save(file);
        }

        public static void Star(string file, int s, bool full)
        {
            var c = new Canvas(s, s);
            float m = s / 2f;
            float[] xs, ys;
            Shapes.Star(m, m * 1.06f, s * 0.46f, s * 0.22f, 5, 0, out xs, out ys);
            float round = s * 0.045f;
            Sdf star = delegate (float x, float y) { return Shapes.Polygon(x, y, xs, ys) - round; };
            Sdf starIn = delegate (float x, float y) { return Shapes.Polygon(x, y, xs, ys); };
            if (full)
            {
                c.Shadow(starIn, s * 0.02f, s * 0.04f, s * 0.04f, 0.4f, new C3(0, 0, 0));
                c.FillShape(delegate (float x, float y) { return star(x, y) - s * 0.025f; }, delegate (float x, float y) { return C3.Rgb(120, 60, 8); }, 1);
                ColorAt gold = delegate (float x, float y) { return C3.Lerp(C3.Rgb(255, 230, 90), C3.Rgb(255, 160, 20), Canvas.Clamp01(y / s)); };
                c.Shaded(star, gold, new Shading { Bevel = s * 0.1f, Depth = 2.6f, Specular = 0.6f, Shininess = 20 });
                Sdf glint = delegate (float x, float y) { return Shapes.Ellipse(x, y, m - s * 0.08f, m - s * 0.12f, s * 0.07f, s * 0.04f); };
                c.FillShape(glint, delegate (float x, float y) { return new C3(1, 1, 1); }, 0.55f);
            }
            else
            {
                c.FillShape(delegate (float x, float y) { return star(x, y) - s * 0.02f; }, delegate (float x, float y) { return C3.Rgb(255, 236, 200); }, 0.35f);
                c.FillShape(star, delegate (float x, float y) { return C3.Rgb(92, 58, 36); }, 0.95f);
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float d = star(x + 0.5f, y + 0.5f);
                        if (d > 0) continue;
                        float sh = Canvas.Clamp01(1 + d / (s * 0.06f)) * 0.55f * Canvas.Clamp01(0.7f - (y - m) / s);
                        c.Blend(x, y, new C3(0, 0, 0), sh);
                    }
            }
            c.Save(file);
        }

        public static void WoodIcon(string file, int s)
        {
            var c = new Canvas(s, s);
            float k = s / 128f;
            // two logs, the front one lower
            DrawLog(c, 22 * k, 52 * k, 92 * k, 36 * k, 15 * k);
            DrawLog(c, 30 * k, 86 * k, 106 * k, 66 * k, 16 * k);
            c.Save(file);
        }

        static void DrawLog(Canvas c, float ax, float ay, float bx, float by, float r)
        {
            Sdf log = delegate (float x, float y) { return Shapes.Capsule(x, y, ax, ay, bx, by, r); };
            c.Shadow(log, 2, 4, 4, 0.4f, new C3(0, 0, 0));
            c.FillShape(delegate (float x, float y) { return log(x, y) - 3; }, delegate (float x, float y) { return C3.Rgb(52, 28, 14); }, 1);
            ColorAt bark = delegate (float x, float y)
            {
                float n = Noise.Fbm(x * 0.15f, y * 0.6f, 2, 3);
                return C3.Lerp(C3.Rgb(150, 92, 50), C3.Rgb(96, 56, 28), n);
            };
            c.Shaded(log, bark, new Shading { Bevel = r, Depth = 2f, Specular = 0.15f });
            // cut end with rings
            Sdf end = delegate (float x, float y) { return Shapes.Circle(x, y, bx, by, r * 0.92f); };
            ColorAt rings = delegate (float x, float y)
            {
                float d = (float)Math.Sqrt((x - bx) * (x - bx) + (y - by) * (y - by));
                float t = 0.5f + 0.5f * (float)Math.Sin(d * 1.3f);
                return C3.Lerp(C3.Rgb(246, 206, 140), C3.Rgb(214, 160, 96), t);
            };
            c.Shaded(end, rings, new Shading { Bevel = 3, Specular = 0.15f, OutlineWidth = 1.5f, Outline = C3.Rgb(120, 70, 36) });
        }

        // ------------------------------------------------------------------ glyph icons

        static void Glyph(string file, Sdf shape)
        {
            int s = 128; var c = new Canvas(s, s);
            c.Shadow(shape, 0, 5, 3, 0.45f, new C3(0.1f, 0.05f, 0.02f));
            c.FillShape(delegate (float x, float y) { return shape(x, y) - 6; }, delegate (float x, float y) { return Ink; }, 1);
            ColorAt col = delegate (float x, float y) { return C3.Lerp(Cream, C3.Rgb(244, 222, 186), Canvas.Clamp01(y / 128f)); };
            c.Shaded(shape, col, new Shading { Bevel = 5, Depth = 1.4f, Specular = 0.25f, Ambient = 0.8f, Diffuse = 0.28f });
            c.Save(file);
        }

        static float Ring(float x, float y, float cx, float cy, float r, float t) { return Math.Abs(Shapes.Circle(x, y, cx, cy, r)) - t; }

        static void Icons(string dir)
        {
            Glyph(Path.Combine(dir, "icon_pause.png"), delegate (float x, float y)
            { return Shapes.Union(Shapes.RoundRect(x, y, 46, 64, 13, 36, 8), Shapes.RoundRect(x, y, 82, 64, 13, 36, 8)); });

            Glyph(Path.Combine(dir, "icon_play.png"), delegate (float x, float y)
            { return Shapes.Polygon(x, y, new float[] { 44, 96, 44 }, new float[] { 30, 64, 98 }) - 8; });

            Glyph(Path.Combine(dir, "icon_next.png"), delegate (float x, float y)
            { return Shapes.Polygon(x, y, new float[] { 30, 66, 66, 98, 66, 66, 30 }, new float[] { 54, 54, 32, 64, 96, 74, 74 }) - 5; });

            Glyph(Path.Combine(dir, "icon_back.png"), delegate (float x, float y)
            { return Shapes.Polygon(x, y, new float[] { 98, 62, 62, 30, 62, 62, 98 }, new float[] { 54, 54, 32, 64, 96, 74, 74 }) - 5; });

            Glyph(Path.Combine(dir, "icon_home.png"), delegate (float x, float y)
            {
                float roof = Shapes.Polygon(x, y, new float[] { 64, 106, 22 }, new float[] { 22, 60, 60 }) - 5;
                float body = Shapes.RoundRect(x, y, 64, 78, 30, 24, 4);
                float door = Shapes.RoundRect(x, y, 64, 88, 9, 16, 4);
                float chimney = Shapes.RoundRect(x, y, 88, 34, 7, 14, 2);
                return Shapes.Subtract(Shapes.Union(Shapes.Union(roof, body), chimney), door);
            });

            Glyph(Path.Combine(dir, "icon_restart.png"), delegate (float x, float y)
            {
                // circular arrow: ring open between 12 and 2 o'clock, arrow head at 12 pointing clockwise
                float ring = Ring(x, y, 64, 70, 32, 9);
                float gap = Shapes.Polygon(x, y, new float[] { 64, 64, 128, 128 }, new float[] { 70, 0, 0, 52 });
                float arrow = Shapes.Polygon(x, y, new float[] { 58, 92, 58 }, new float[] { 16, 38, 60 }) - 3;
                return Shapes.Union(Shapes.Subtract(ring, gap), arrow);
            });

            Glyph(Path.Combine(dir, "icon_close.png"), delegate (float x, float y)
            { return Shapes.Union(Shapes.Capsule(x, y, 38, 38, 90, 90, 12), Shapes.Capsule(x, y, 90, 38, 38, 90, 12)); });

            Glyph(Path.Combine(dir, "icon_check.png"), delegate (float x, float y)
            { return Shapes.Union(Shapes.Capsule(x, y, 32, 66, 54, 88, 12), Shapes.Capsule(x, y, 54, 88, 98, 40, 12)); });

            Sdf speaker = delegate (float x, float y)
            { return Shapes.Polygon(x, y, new float[] { 22, 40, 64, 64, 40, 22 }, new float[] { 50, 50, 28, 100, 78, 78 }) - 4; };
            Glyph(Path.Combine(dir, "icon_sound_on.png"), delegate (float x, float y)
            {
                float waves = Shapes.Union(Ring(x, y, 62, 64, 20, 5), Ring(x, y, 62, 64, 36, 5));
                float wedge = Shapes.Polygon(x, y, new float[] { 62, 120, 120 }, new float[] { 64, 10, 118 });
                return Shapes.Union(speaker(x, y), Shapes.Intersect(waves, wedge));
            });
            Glyph(Path.Combine(dir, "icon_sound_off.png"), delegate (float x, float y)
            {
                float cross = Shapes.Union(Shapes.Capsule(x, y, 78, 50, 104, 78, 7), Shapes.Capsule(x, y, 104, 50, 78, 78, 7));
                return Shapes.Union(speaker(x, y), cross);
            });

            Sdf note = delegate (float x, float y)
            {
                float head1 = Shapes.Ellipse(x, y, 42, 90, 15, 12);
                float head2 = Shapes.Ellipse(x, y, 86, 80, 15, 12);
                float stem1 = Shapes.RoundRect(x, y, 54, 60, 5, 30, 3);
                float stem2 = Shapes.RoundRect(x, y, 98, 50, 5, 30, 3);
                float beam = Shapes.Polygon(x, y, new float[] { 49, 103, 103, 49 }, new float[] { 30, 20, 34, 44 });
                return Shapes.Union(Shapes.Union(Shapes.Union(head1, head2), Shapes.Union(stem1, stem2)), beam);
            };
            Glyph(Path.Combine(dir, "icon_music_on.png"), note);
            Glyph(Path.Combine(dir, "icon_music_off.png"), delegate (float x, float y)
            { return Shapes.Union(note(x, y), Shapes.Capsule(x, y, 24, 24, 106, 106, 7)); });

            Glyph(Path.Combine(dir, "icon_vibrate.png"), delegate (float x, float y)
            {
                float phone = Shapes.Subtract(Shapes.RoundRect(x, y, 64, 64, 22, 38, 8), Shapes.RoundRect(x, y, 64, 60, 13, 25, 3));
                float l1 = Shapes.Capsule(x, y, 24, 48, 24, 80, 5), l2 = Shapes.Capsule(x, y, 104, 48, 104, 80, 5);
                return Shapes.Union(phone, Shapes.Union(l1, l2));
            });

            Glyph(Path.Combine(dir, "icon_settings.png"), delegate (float x, float y)
            {
                float dx = x - 64, dy = y - 64;
                float r = (float)Math.Sqrt(dx * dx + dy * dy);
                float a = (float)Math.Atan2(dy, dx);
                float teeth = (float)Math.Cos(a * 8);
                float rr = 38 + 9 * Canvas.Clamp01(teeth * 2.5f + 0.5f);
                return Shapes.Subtract(r - rr, Shapes.Circle(x, y, 64, 64, 14));
            });

            Glyph(Path.Combine(dir, "icon_clock.png"), delegate (float x, float y)
            {
                float ring = Ring(x, y, 64, 66, 36, 8);
                float h1 = Shapes.Capsule(x, y, 64, 66, 64, 44, 5), h2 = Shapes.Capsule(x, y, 64, 66, 80, 74, 5);
                return Shapes.Union(ring, Shapes.Union(h1, h2));
            });

            Glyph(Path.Combine(dir, "icon_lock.png"), delegate (float x, float y)
            {
                float shackle = Shapes.Intersect(Ring(x, y, 64, 52, 22, 7), y - 58);
                float legs = Shapes.Union(Shapes.RoundRect(x, y, 42, 60, 7, 8, 2), Shapes.RoundRect(x, y, 86, 60, 7, 8, 2));
                float body = Shapes.Subtract(Shapes.RoundRect(x, y, 64, 82, 34, 26, 8), Shapes.Circle(x, y, 64, 80, 6));
                return Shapes.Union(Shapes.Union(shackle, legs), body);
            });

            // Tutorial hand (pointing finger up-left, tap gesture)
            Glyph(Path.Combine(dir, "icon_hand.png"), delegate (float x, float y)
            {
                float finger = Shapes.Capsule(x, y, 52, 18, 54, 66, 12);
                float palm = Shapes.RoundRect(x, y, 70, 88, 28, 28, 16);
                float k1 = Shapes.Capsule(x, y, 74, 62, 76, 74, 11);
                float k2 = Shapes.Capsule(x, y, 92, 66, 94, 78, 10);
                float thumb = Shapes.Capsule(x, y, 34, 86, 46, 74, 10);
                float u = Shapes.SmoothUnion(Shapes.SmoothUnion(finger, palm, 6), Shapes.SmoothUnion(k1, k2, 4), 6);
                return Shapes.SmoothUnion(u, thumb, 6);
            });
        }
    }
}
