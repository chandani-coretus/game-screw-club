// Screw Club - preview pictures of the game screens, drawn WITHOUT Unity.
// Uses the real game art, the real font and real level data (placed with the puzzle rules), with the
// same sizes and positions as the Unity scripts (Board.cs, PieceViews.cs, CameraRig.cs, Screens.cs,
// Popups.cs, ScrewClubImport.cs). It is a faithful mock-up, not a screenshot from Unity.
//
//   ScreenMock.exe <ScrewClub/Assets/ScrewClub folder> <output folder> [level]

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.IO;
using ScrewClub.Core;

namespace ScrewClub.Tools
{
    public static class ScreenMock
    {
        const int W = 1080, H = 1920;
        static string _art;
        static readonly Dictionary<string, Bitmap> Cache = new Dictionary<string, Bitmap>();
        static FontFamily _font;
        static readonly Color Cream = Color.FromArgb(255, 247, 228), Ink = Color.FromArgb(92, 58, 34), Outline = Color.FromArgb(58, 34, 20);

        public static int Main(string[] args)
        {
            if (args.Length < 2) { Console.WriteLine("ScreenMock <assetsFolder> <outFolder> [level]"); return 2; }
            _art = Path.Combine(args[0], "Resources", "Art");
            string outDir = args[1];
            int level = args.Length > 2 ? int.Parse(args[2]) : 16;
            Directory.CreateDirectory(outDir);
            var pfc = new PrivateFontCollection();
            pfc.AddFontFile(Path.Combine(args[0], "Resources", "Fonts", "Fredoka-Bold.ttf"));
            _font = pfc.Families[0];

            LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(args[0], "Resources", "Levels", "level_" + level.ToString("000") + ".json")));
            LevelDef T = LevelDef.FromJson(File.ReadAllText(Path.Combine(args[0], "Resources", "Levels", "level_001.json")));

            using (Bitmap home = Home()) Save(home, Path.Combine(outDir, "1_Home.png"));
            using (Bitmap tut = Gameplay(T, 0, true)) Save(tut, Path.Combine(outDir, "2_Tutorial_Level1.png"));
            using (Bitmap game = Gameplay(L, 2, false)) Save(game, Path.Combine(outDir, "3_Gameplay_Level" + level + ".png"));
            using (Bitmap win = LevelComplete(L)) Save(win, Path.Combine(outDir, "4_LevelComplete.png"));
            Overview(outDir, level);
            Console.WriteLine("Previews written to " + outDir);
            return 0;
        }

        static void Save(Bitmap b, string path) { b.Save(path, ImageFormat.Png); }

        // ------------------------------------------------------------------ drawing helpers

        static Bitmap Img(string name)
        {
            Bitmap b;
            if (!Cache.TryGetValue(name, out b)) { b = new Bitmap(Path.Combine(_art, name + ".png")); Cache[name] = b; }
            return b;
        }

        static Graphics G(Bitmap b)
        {
            Graphics g = Graphics.FromImage(b);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.CompositingQuality = CompositingQuality.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            return g;
        }

        static ImageAttributes Attr(float alpha, float r, float gg, float b)
        {
            var cm = new ColorMatrix(new[]
            {
                new float[] { r, 0, 0, 0, 0 }, new float[] { 0, gg, 0, 0, 0 }, new float[] { 0, 0, b, 0, 0 },
                new float[] { 0, 0, 0, alpha, 0 }, new float[] { 0, 0, 0, 0, 1 }
            });
            var a = new ImageAttributes();
            a.SetColorMatrix(cm);
            a.SetWrapMode(WrapMode.TileFlipXY);
            return a;
        }

        static void Draw(Graphics g, string name, float cx, float cy, float w, float h, float alpha = 1, float rot = 0, bool keepAspect = false)
        {
            Bitmap b = Img(name);
            if (keepAspect)
            {
                float k = Math.Min(w / b.Width, h / b.Height);
                w = b.Width * k; h = b.Height * k;
            }
            GraphicsState s = g.Save();
            g.TranslateTransform(cx, cy);
            if (rot != 0) g.RotateTransform(rot);
            using (ImageAttributes a = Attr(alpha, 1, 1, 1))
                g.DrawImage(b, new Rectangle((int)Math.Round(-w / 2), (int)Math.Round(-h / 2), (int)Math.Round(w), (int)Math.Round(h)), 0, 0, b.Width, b.Height, GraphicsUnit.Pixel, a);
            g.Restore(s);
        }

        static void Tinted(Graphics g, string name, float cx, float cy, float w, float h, float alpha, float r, float gg, float b)
        {
            Bitmap bm = Img(name);
            using (ImageAttributes a = Attr(alpha, r, gg, b))
                g.DrawImage(bm, new Rectangle((int)(cx - w / 2), (int)(cy - h / 2), (int)w, (int)h), 0, 0, bm.Width, bm.Height, GraphicsUnit.Pixel, a);
        }

        /// <summary>9-slice draw centred at (cx,cy). Borders in source pixels (l,b,r,t), k = screen px per source px.</summary>
        static void Sliced(Graphics g, string name, float cx, float cy, float w, float h, float l, float bo, float r, float t, float k, float rot = 0, float alpha = 1)
        {
            Bitmap bm = Img(name);
            GraphicsState s = g.Save();
            g.TranslateTransform(cx, cy);
            if (rot != 0) g.RotateTransform(rot);
            float x0 = -w / 2, y0 = -h / 2;
            float dl = l * k, dr = r * k, dt = t * k, db = bo * k;
            float sw = bm.Width, sh = bm.Height;
            float[] sx = { 0, l, sw - r, sw }, sy = { 0, t, sh - bo, sh };
            float[] dx = { x0, x0 + dl, x0 + w - dr, x0 + w }, dy = { y0, y0 + dt, y0 + h - db, y0 + h };
            using (ImageAttributes a = Attr(alpha, 1, 1, 1))
                for (int i = 0; i < 3; i++)
                    for (int j = 0; j < 3; j++)
                    {
                        float sW = sx[i + 1] - sx[i], sH = sy[j + 1] - sy[j], dW = dx[i + 1] - dx[i], dH = dy[j + 1] - dy[j];
                        if (sW <= 0 || sH <= 0 || dW <= 0.01f || dH <= 0.01f) continue;
                        g.DrawImage(bm, new[] { new PointF(dx[i], dy[j]), new PointF(dx[i] + dW + 0.5f, dy[j]), new PointF(dx[i], dy[j] + dH + 0.5f) },
                            new RectangleF(sx[i], sy[j], sW, sH), GraphicsUnit.Pixel, a);
                    }
            g.Restore(s);
        }

        // UI sliced sprites (100 ppu, 1 source px = 1 reference px)
        static void Panel(Graphics g, string name, float cx, float cy, float w, float h)
        {
            switch (name)
            {
                case "panel_wood": Sliced(g, name, cx, cy, w, h, 96, 96, 96, 96, 1); break;
                case "panel_paper": Sliced(g, name, cx, cy, w, h, 56, 56, 56, 56, 1); break;
                case "ribbon": Sliced(g, name, cx, cy, w, h, 150, 0, 150, 0, 1); break;
                case "counter_pill": Sliced(g, name, cx, cy, w, h, 48, 48, 48, 48, 1); break;
                default: Sliced(g, name, cx, cy, w, h, 60, 72, 60, 56, 1); break;
            }
        }

        enum Style { Title, Body, Plain }

        static void Text(Graphics g, string s, float cx, float cy, float size, Style st, Color fill, float maxW = 0)
        {
            using (var path = new GraphicsPath())
            using (var fmt = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                path.AddString(s, _font, (int)FontStyle.Regular, size, new PointF(0, 0), fmt);
                RectangleF bounds = path.GetBounds();
                float k = maxW > 0 && bounds.Width > maxW ? maxW / bounds.Width : 1;
                using (var m = new Matrix())
                {
                    m.Translate(cx, cy + size * 0.06f);
                    m.Scale(k, k);
                    path.Transform(m);
                }
                if (st == Style.Title)
                {
                    using (var shadow = (GraphicsPath)path.Clone())
                    using (var m = new Matrix())
                    {
                        m.Translate(0, size * 0.09f);
                        shadow.Transform(m);
                        using (var p = new Pen(Color.FromArgb(190, 34, 18, 8), size * 0.2f) { LineJoin = LineJoin.Round })
                            g.DrawPath(p, shadow);
                    }
                }
                if (st != Style.Plain)
                    using (var p = new Pen(Outline, size * (st == Style.Title ? 0.16f : 0.1f)) { LineJoin = LineJoin.Round })
                        g.DrawPath(p, path);
                using (var br = new SolidBrush(fill)) g.FillPath(br, path);
            }
        }

        static void Button(Graphics g, string color, string label, string icon, float cx, float cy, float w, float h)
        {
            bool round = color.StartsWith("round");
            if (round) Draw(g, "btn_" + color, cx, cy, w, h, 1, 0, true);
            else Sliced(g, "btn_" + color, cx, cy, w, h, 60, 72, 60, 56, 1);
            float contentH = h * 0.86f, contentCy = cy - h * 0.035f;
            float labelLeft = cx - w / 2;
            if (icon != null)
            {
                float s = label == null ? contentH * 0.62f : contentH * 0.5f;
                float x = label == null ? 0 : -w * 0.5f + s * 0.5f + w * 0.12f;
                Draw(g, "icon_" + icon, cx + x, contentCy, s, s, 1, 0, true);
                if (label != null) labelLeft += contentH * 0.55f;
            }
            if (label != null)
            {
                float left = labelLeft + w * 0.08f, right = cx + w / 2 - w * 0.08f;
                Text(g, label, (left + right) / 2, contentCy, contentH * 0.42f, Style.Title, Color.White, right - left);
            }
        }

        static void Pill(Graphics g, string icon, string value, float cx, float cy, float w, float h, float iconSize, float valueSize)
        {
            Panel(g, "counter_pill", cx, cy, w, h);
            float left = cx - w / 2;
            Draw(g, icon, left + 20 * (w / 230f) + 4, cy - 4, iconSize, iconSize, 1, 0, true);
            Text(g, value, (left + 72 + cx + w / 2 - 14) / 2, cy - 2, valueSize, Style.Body, Color.White);
        }

        // ------------------------------------------------------------------ the board (same maths as Board.cs + CameraRig.cs)

        sealed class View
        {
            public float Upp, FrameCx, FrameCy, AvailCx, AvailCy;
            public PointF P(double x, double y) { return new PointF((float)(AvailCx + (x - FrameCx) / Upp), (float)(AvailCy - (y - FrameCy) / Upp)); }
            public float S(double worldLen) { return (float)(worldLen / Upp); }
        }

        static void DrawBoard(Graphics g, PuzzleState s, int liftedScrew, bool showPlanks)
        {
            LevelDef L = s.Level;
            double minX = 1e9, minY = 1e9, maxX = -1e9, maxY = -1e9;
            foreach (Pt h in s.Holes) Grow(h.X / 1000.0, h.Y / 1000.0, 0, ref minX, ref minY, ref maxX, ref maxY);
            foreach (PlankDef p in L.Planks) foreach (Pt q in p.Path) Grow(q.X / 1000.0, q.Y / 1000.0, 0.4, ref minX, ref minY, ref maxX, ref maxY);
            double bx0 = minX - 0.95, by0 = minY - 0.95, bx1 = maxX + 0.95, by1 = maxY + 0.95;
            double fx0 = Math.Min(L.Frame[0] / 1000.0 - 0.3, bx0), fy0 = Math.Min(L.Frame[1] / 1000.0 - 0.3, by0), fx1 = Math.Max(L.Frame[2] / 1000.0 + 0.3, bx1), fy1 = Math.Max(L.Frame[3] / 1000.0 + 0.3, by1);
            bx0 = fx0; by0 = fy0; bx1 = fx1; by1 = fy1; // the board covers the whole play area (Board.cs)

            float pad = W * 0.035f;
            float availL = pad, availR = W - pad, availTop = 250, availBottom = H - 290;
            var v = new View();
            v.Upp = (float)Math.Max((fx1 - fx0) / (availR - availL), (fy1 - fy0) / (availBottom - availTop));
            v.FrameCx = (float)((fx0 + fx1) / 2); v.FrameCy = (float)((fy0 + fy1) / 2);
            v.AvailCx = (availL + availR) / 2; v.AvailCy = (availTop + availBottom) / 2;

            float k120 = v.S(1 / 120.0); // screen px per source px for 120-ppu sprites
            PointF bc = v.P((bx0 + bx1) / 2, (by0 + by1) / 2);
            PointF bsc = v.P((bx0 + bx1) / 2 + 0.12, (by0 + by1) / 2 - 0.22);
            Sliced(g, "plank_shadow", bsc.X, bsc.Y, v.S(bx1 - bx0 + 0.6), v.S(by1 - by0 + 0.6), 64, 0, 64, 0, k120, 0, 0.8f);
            Sliced(g, "board", bc.X, bc.Y, v.S(bx1 - bx0), v.S(by1 - by0), 72, 72, 72, 72, k120);

            foreach (Pt h in s.Holes) { PointF p = v.P(h.X / 1000.0, h.Y / 1000.0); Draw(g, "board_hole", p.X, p.Y, v.S(0.8), v.S(0.8)); }

            if (showPlanks)
            {
                var order = new List<int>();
                for (int i = 0; i < L.Planks.Length; i++) order.Add(i);
                order.Sort(delegate (int a, int b) { int c = L.Planks[a].Layer.CompareTo(L.Planks[b].Layer); return c != 0 ? c : a.CompareTo(b); });
                foreach (int i in order)
                {
                    PlankState ps = s.Planks[i];
                    if (ps.Fallen) continue;
                    PlankDef d = L.Planks[i];
                    double ang = ps.Angle, rad = ang * Math.PI / 180, c = Math.Cos(rad), sn = Math.Sin(rad);
                    double tx = ps.Tx / 1000.0, ty = ps.Ty / 1000.0;
                    Func<Pt, double[]> world = delegate (Pt q) { double x = q.X / 1000.0, y = q.Y / 1000.0; return new[] { c * x - sn * y + tx, sn * x + c * y + ty }; };
                    double shx = 0.06 + 0.05 * d.Layer, shy = -(0.10 + 0.07 * d.Layer);
                    foreach (Seg sg in d.Segments)
                    {
                        double[] a = world(sg.A), b = world(sg.B);
                        double len = Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]));
                        float rot = -(float)(Math.Atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI);
                        PointF m = v.P((a[0] + b[0]) / 2 + shx, (a[1] + b[1]) / 2 + shy);
                        Sliced(g, "plank_shadow", m.X, m.Y, v.S(len + 1.07), v.S(1.07), 64, 0, 64, 0, k120, rot, 0.6f);
                    }
                    foreach (Seg sg in d.Segments)
                    {
                        double[] a = world(sg.A), b = world(sg.B);
                        double len = Math.Sqrt((b[0] - a[0]) * (b[0] - a[0]) + (b[1] - a[1]) * (b[1] - a[1]));
                        float rot = -(float)(Math.Atan2(b[1] - a[1], b[0] - a[0]) * 180 / Math.PI);
                        PointF m = v.P((a[0] + b[0]) / 2, (a[1] + b[1]) / 2);
                        Sliced(g, "plank_" + Math.Min(5, Math.Max(0, d.Tone)), m.X, m.Y, v.S(len + 0.8), v.S(0.8), 48, 0, 48, 0, k120, rot);
                    }
                    foreach (Pt hq in d.Holes)
                    {
                        double[] w = world(hq);
                        PointF p = v.P(w[0], w[1]);
                        Draw(g, "plank_hole", p.X, p.Y, v.S(0.8), v.S(0.8));
                    }
                }
            }

            if (liftedScrew >= 0)
                foreach (int h in s.UsableHoles())
                {
                    PointF p = v.P(s.Holes[h].X / 1000.0, s.Holes[h].Y / 1000.0);
                    float sz = v.S(96 / 72.0 * 1.05);
                    Tinted(g, "hole_glow", p.X, p.Y, sz, sz, 0.9f, 0.55f, 1f, 0.45f);
                }

            for (int i = 0; i < s.ScrewHole.Length; i++)
            {
                Pt h = s.Holes[s.ScrewHole[i]];
                bool lifted = i == liftedScrew;
                float lift = lifted ? 1 : 0;
                double sx = h.X / 1000.0, sy = h.Y / 1000.0;
                PointF sp = v.P(sx + 0.05 + 0.2 * lift, sy - 0.07 - 0.28 * lift);
                float ss = v.S(128 / 175.0) * (1 + 0.3f * lift);
                Draw(g, "screw_shadow", sp.X, sp.Y, ss, ss, 0.7f - 0.3f * lift);
                if (lifted)
                {
                    PointF tp = v.P(sx, sy + 0.19);
                    Draw(g, "screw_thread", tp.X, tp.Y, v.S(0.24 * 0.9), v.S(0.46));
                }
                PointF hp = v.P(sx, sy + 0.38 * lift);
                float hs = v.S(128 / 175.0) * (1 + 0.12f * lift);
                Draw(g, "screw_head", hp.X, hp.Y, hs, hs, 1, -((i * 37) % 90));
            }
        }

        static void Grow(double x, double y, double r, ref double minX, ref double minY, ref double maxX, ref double maxY)
        {
            minX = Math.Min(minX, x - r); minY = Math.Min(minY, y - r); maxX = Math.Max(maxX, x + r); maxY = Math.Max(maxY, y + r);
        }

        static void Background(Graphics g, string name)
        {
            Bitmap b = Img(name);
            float k = Math.Max(W / (float)b.Width, H / (float)b.Height) * 1.04f;
            Draw(g, name, W / 2f, H / 2f, b.Width * k, b.Height * k);
        }

        static void Hud(Graphics g, LevelDef L, int moves)
        {
            Button(g, "round_wood", null, "pause", 100, 100, 150, 156);
            Text(g, "Level " + L.Id, 540, 78, 76, Style.Title, Color.White);
            Text(g, L.Name, 540, 152, 40, Style.Body, Cream);
            Panel(g, "counter_pill", W - 150, 78, 240, 96);
            Text(g, "Moves " + moves, W - 150, 76, 40, Style.Body, Color.White);
            int stars = Scoring.StarsForMoves(L, moves);
            for (int i = 0; i < 3; i++)
            {
                float x = W - 214 + i * 64;
                if (i < stars) Draw(g, "icon_star", x, 172, 62, 62);
                else Tinted(g, "icon_star", x, 172, 62, 62, 0.75f, 0.25f, 0.18f, 0.12f);
            }
        }

        // ------------------------------------------------------------------ screens

        static Bitmap Home()
        {
            var bmp = new Bitmap(W, H);
            using (Graphics g = G(bmp))
            {
                Background(g, "bg_home");
                Pill(g, "icon_coin", "50", 150, 70, 230, 92, 96, 50);
                Pill(g, "icon_wood", "0", 400, 70, 230, 92, 96, 50);
                Pill(g, "icon_star", "0", 650, 70, 230, 92, 96, 50);
                Button(g, "round_wood", null, "settings", W - 100, 82, 150, 156);
                Draw(g, "logo", 540, 420, 900, 528, 1, 0, true);
                Draw(g, "clubhouse", 540, 1040, 820, 640, 1, 0, true);
                Draw(g, "mascot_maple", 175, H - 470, 330, 330, 1, 0, true);
                Text(g, "Chapter 1", 630, H - 440, 46, Style.Body, Cream);
                Button(g, "green", "Level 1", "play", 630, H - 300, 600, 210);
            }
            return bmp;
        }

        static Bitmap Gameplay(LevelDef L, int movesDone, bool tutorial)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            for (int i = 0; i < movesDone; i++)
            {
                int[] m = L.Solution.Path[i];
                s.ApplyAction(s.HoleScrew[m[0]], m[1]);
            }
            int[] next = L.Solution.Path[movesDone];
            int lifted = s.HoleScrew[next[0]];
            var bmp = new Bitmap(W, H);
            using (Graphics g = G(bmp))
            {
                Background(g, "bg_workshop");
                DrawBoard(g, s, lifted, true);
                Hud(g, L, s.Moves);
                if (tutorial)
                {
                    // hand pointing at the target hole, hint box at the bottom
                    PuzzleState probe = s;
                    PointF target = HolePixel(probe, next[1]);
                    Draw(g, "icon_hand", target.X + 8 - 170 * 0.42f + 85, target.Y + 6 + 170 * 0.95f - 85, 170, 170);
                    Panel(g, "panel_paper", 540, H - 150, 920, 150);
                    Text(g, "Now tap the glowing hole", 540, H - 150, 46, Style.Plain, Ink);
                }
            }
            return bmp;
        }

        static PointF HolePixel(PuzzleState s, int hole)
        {
            // same fit maths as DrawBoard (kept short: re-run the fit)
            LevelDef L = s.Level;
            double minX = 1e9, minY = 1e9, maxX = -1e9, maxY = -1e9;
            foreach (Pt h in s.Holes) Grow(h.X / 1000.0, h.Y / 1000.0, 0, ref minX, ref minY, ref maxX, ref maxY);
            foreach (PlankDef p in L.Planks) foreach (Pt q in p.Path) Grow(q.X / 1000.0, q.Y / 1000.0, 0.4, ref minX, ref minY, ref maxX, ref maxY);
            double bx0 = minX - 0.95, by0 = minY - 0.95, bx1 = maxX + 0.95, by1 = maxY + 0.95;
            double fx0 = Math.Min(L.Frame[0] / 1000.0 - 0.3, bx0), fy0 = Math.Min(L.Frame[1] / 1000.0 - 0.3, by0), fx1 = Math.Max(L.Frame[2] / 1000.0 + 0.3, bx1), fy1 = Math.Max(L.Frame[3] / 1000.0 + 0.3, by1);
            float pad = W * 0.035f;
            var v = new View();
            v.Upp = (float)Math.Max((fx1 - fx0) / (W - 2 * pad), (fy1 - fy0) / (H - 290 - 250.0));
            v.FrameCx = (float)((fx0 + fx1) / 2); v.FrameCy = (float)((fy0 + fy1) / 2);
            v.AvailCx = W / 2f; v.AvailCy = (250 + H - 290) / 2f;
            return v.P(s.Holes[hole].X / 1000.0, s.Holes[hole].Y / 1000.0);
        }

        static Bitmap LevelComplete(LevelDef L)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            foreach (int[] m in L.Solution.Path) s.ApplyAction(s.HoleScrew[m[0]], m[1]);
            var bmp = new Bitmap(W, H);
            using (Graphics g = G(bmp))
            {
                Background(g, "bg_workshop");
                DrawBoard(g, s, -1, false);
                using (var dim = new SolidBrush(Color.FromArgb(158, 20, 10, 5))) g.FillRectangle(dim, 0, 0, W, H);

                float top = H / 2f - 580, bottom = H / 2f + 580;
                Panel(g, "panel_wood", 540, H / 2f, 900, 1160);
                Panel(g, "panel_paper", 540, (top + 96 + bottom - 50) / 2, 900 - 92, 1160 - 146);
                Panel(g, "ribbon", 540, top + 18, 900, 176);
                Text(g, "Level Complete!", 540, top + 18 - 10, 64, Style.Title, Color.White, 660);

                float[] sx = { -230, 0, 230 }, sy = { 250, 215, 250 }, rot = { -10, 0, 10 };
                for (int i = 0; i < 3; i++)
                {
                    float size = i == 1 ? 250 : 210;
                    Draw(g, "star_big_full", 540 + sx[i], top + sy[i], size, size, 1, rot[i]);
                }
                int stars = Scoring.StarsForMoves(L, s.Moves);
                Text(g, "Solved in " + s.Moves + " moves", 540, top + 420, 46, Style.Plain, Ink);
                int coins = Scoring.CoinsFor(L, stars, true), wood = Scoring.WoodFor(L, stars, true);
                Pill(g, "icon_coin", "+" + coins, 540 - 150, top + 590, 260, 104, 108, 52);
                Pill(g, "icon_wood", "+" + wood, 540 + 150, top + 590, 260, 104, 108, 52);
                Button(g, "green", "Next", "next", 540, bottom - 275, 560, 180);
                Button(g, "round_wood", null, "restart", 540 - 150, bottom - 100, 140, 146);
                Button(g, "round_wood", null, "home", 540 + 150, bottom - 100, 140, 146);
                Draw(g, "mascot_maple", 90 - 10, bottom - 150, 280, 280, 1, -6, true);

                // totals at the top (coins and wood fly up to them) and confetti
                Pill(g, "icon_coin", (50 + coins).ToString(), 540 - 240, 80, 250, 96, 98, 50);
                Pill(g, "icon_wood", wood.ToString(), 540 + 240, 80, 250, 96, 98, 50);
                var rnd = new Random(7);
                float[][] cols = { new[] { 1f, .44f, .36f }, new[] { 1f, .84f, .36f }, new[] { .55f, .86f, .35f }, new[] { .36f, .7f, 1f }, new[] { 1f, .59f, .82f }, new[] { 1f, .63f, .27f } };
                for (int i = 0; i < 46; i++)
                {
                    float[] c = cols[i % cols.Length];
                    float x = (float)rnd.NextDouble() * W, y = (float)rnd.NextDouble() * H * 0.75f;
                    GraphicsState st = g.Save();
                    g.TranslateTransform(x, y);
                    g.RotateTransform((float)rnd.NextDouble() * 360);
                    Bitmap cb = Img("fx_confetti");
                    using (ImageAttributes a = Attr(1, c[0], c[1], c[2]))
                        g.DrawImage(cb, new Rectangle(-15, -22, (int)(30 * (0.4 + 0.6 * rnd.NextDouble())), 44), 0, 0, cb.Width, cb.Height, GraphicsUnit.Pixel, a);
                    g.Restore(st);
                }
                // sparkles around the middle star
                for (int i = 0; i < 8; i++)
                {
                    double a = i * Math.PI / 4;
                    Tinted(g, "fx_spark", 540 + (float)Math.Cos(a) * 170, top + 215 + (float)Math.Sin(a) * 150, 70, 70, 0.8f, 1f, 0.92f, 0.5f);
                }
            }
            return bmp;
        }

        static void Overview(string dir, int level)
        {
            string[] files = { "1_Home.png", "2_Tutorial_Level1.png", "3_Gameplay_Level" + level + ".png", "4_LevelComplete.png" };
            int w = W / 2, h = H / 2, gap = 30;
            using (var all = new Bitmap(files.Length * w + (files.Length + 1) * gap, h + 2 * gap))
            using (Graphics g = G(all))
            {
                g.Clear(Color.FromArgb(46, 30, 20));
                for (int i = 0; i < files.Length; i++)
                    using (var b = new Bitmap(Path.Combine(dir, files[i])))
                        g.DrawImage(b, gap + i * (w + gap), gap, w, h);
                all.Save(Path.Combine(dir, "0_Overview.png"), ImageFormat.Png);
            }
        }
    }
}
