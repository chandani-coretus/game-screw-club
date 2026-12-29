// Screw Club - draws level previews (start position + position after every solution move).
// Used only for reviewing levels outside Unity.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using ScrewClub.Core;

namespace ScrewClub.Tools
{
    public static class Preview
    {
        private static readonly Color[] Tones =
        {
            Color.FromArgb(232, 190, 120), Color.FromArgb(196, 128, 72), Color.FromArgb(150, 92, 56),
            Color.FromArgb(214, 160, 96), Color.FromArgb(176, 106, 82), Color.FromArgb(120, 78, 50)
        };

        public static void RenderSolution(LevelDef L, List<int[]> path, string file)
        {
            var frames = new List<PuzzleState>();
            var labels = new List<string>();
            var moves = new List<int[]>();
            PuzzleState s = PuzzleState.FromLevel(L);
            frames.Add(s.Clone()); labels.Add("Start"); moves.Add(null);
            int n = 0;
            foreach (int[] m in path)
            {
                n++;
                int screw = s.ScrewAt(m[0]);
                if (screw < 0 || s.ApplyMove(screw, m[1]) == null) break;
                frames.Add(s.Clone());
                labels.Add("Move " + n + ": " + m[0] + " > " + m[1]);
                moves.Add(m);
                if (frames.Count >= 16) break;
            }

            long minX = long.MaxValue, minY = long.MaxValue, maxX = long.MinValue, maxY = long.MinValue;
            foreach (PuzzleState f in frames) f.ExpandBounds(ref minX, ref minY, ref maxX, ref maxY);
            double pad = 0.9;
            double x0 = minX / 1000.0 - pad, y0 = minY / 1000.0 - pad, x1 = maxX / 1000.0 + pad, y1 = maxY / 1000.0 + pad;
            int scale = 46;
            int pw = (int)((x1 - x0) * scale), ph = (int)((y1 - y0) * scale) + 22;
            int cols = Math.Min(4, frames.Count);
            int rows = (frames.Count + cols - 1) / cols;

            using (var bmp = new Bitmap(cols * pw + (cols + 1) * 8, rows * ph + (rows + 1) * 8 + 26))
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                g.Clear(Color.FromArgb(40, 34, 30));
                using (var titleFont = new Font("Segoe UI", 11, FontStyle.Bold))
                {
                    string t = "Level " + L.Id + (L.Challenge ? " (Challenge)" : "") + " - " + path.Count + " moves";
                    g.DrawString(t, titleFont, Brushes.White, 8, 4);
                }
                for (int i = 0; i < frames.Count; i++)
                {
                    int cx = 8 + (i % cols) * (pw + 8);
                    int cy = 30 + (i / cols) * (ph + 8);
                    DrawPanel(g, L, frames[i], moves[i], labels[i], cx, cy, pw, ph, x0, y1, scale);
                }
                bmp.Save(file, ImageFormat.Png);
            }
        }

        private static void DrawPanel(Graphics g, LevelDef L, PuzzleState s, int[] move, string label, int ox, int oy, int pw, int ph, double x0, double y1, int scale)
        {
            Func<long, float> X = delegate (long mx) { return (float)(ox + (mx / 1000.0 - x0) * scale); };
            Func<long, float> Y = delegate (long my) { return (float)(oy + 22 + (y1 - my / 1000.0) * scale); };

            using (var bg = new SolidBrush(Color.FromArgb(92, 62, 42))) g.FillRectangle(bg, ox, oy, pw, ph);
            using (var f = new Font("Segoe UI", 8)) g.DrawString(label, f, Brushes.White, ox + 3, oy + 3);

            // board holes
            using (var hole = new SolidBrush(Color.FromArgb(30, 20, 14)))
            using (var num = new Font("Segoe UI", 6))
            {
                for (int h = 0; h < s.Holes.Length; h++)
                {
                    float hx = X(s.Holes[h].X), hy = Y(s.Holes[h].Y);
                    g.FillEllipse(hole, hx - 6, hy - 6, 12, 12);
                    g.DrawString(h.ToString(), num, Brushes.Khaki, hx + 5, hy + 3);
                }
            }

            // planks by layer
            int maxLayer = L.MaxLayer;
            for (int layer = 0; layer <= maxLayer; layer++)
            {
                for (int i = 0; i < s.Planks.Length; i++)
                {
                    PlankState p = s.Planks[i];
                    if (p.Fallen || L.Planks[i].Layer != layer) continue;
                    Color c = Tones[L.Planks[i].Tone % Tones.Length];
                    float w = (float)(Rules.PlankHalfWidth * 2 / 1000.0 * scale);
                    using (var shadow = new Pen(Color.FromArgb(90, 0, 0, 0), w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var outline = new Pen(Color.FromArgb(70, 40, 20), w + 2) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    using (var pen = new Pen(Color.FromArgb(200, c), w) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                    {
                        foreach (Seg sg in p.WorldSegs) g.DrawLine(shadow, X(sg.A.X) + 3, Y(sg.A.Y) + 3, X(sg.B.X) + 3, Y(sg.B.Y) + 3);
                        foreach (Seg sg in p.WorldSegs) g.DrawLine(outline, X(sg.A.X), Y(sg.A.Y), X(sg.B.X), Y(sg.B.Y));
                        foreach (Seg sg in p.WorldSegs) g.DrawLine(pen, X(sg.A.X), Y(sg.A.Y), X(sg.B.X), Y(sg.B.Y));
                    }
                    using (var ph2 = new SolidBrush(Color.FromArgb(60, 35, 20)))
                        foreach (Pt h in p.WorldHoles) g.FillEllipse(ph2, X(h.X) - 4, Y(h.Y) - 4, 8, 8);
                    using (var lf = new Font("Segoe UI", 7, FontStyle.Bold))
                    {
                        Seg s0 = p.WorldSegs[0];
                        g.DrawString("P" + i + "/L" + layer, lf, Brushes.Black, (X(s0.A.X) + X(s0.B.X)) / 2 - 12, (Y(s0.A.Y) + Y(s0.B.Y)) / 2 - 6);
                    }
                }
            }

            // screws
            for (int sc = 0; sc < s.ScrewHole.Length; sc++)
            {
                Pt p = s.Holes[s.ScrewHole[sc]];
                float r = (float)(Rules.ScrewRadius / 1000.0 * scale);
                bool moved = move != null && s.ScrewHole[sc] == move[1];
                using (var b = new SolidBrush(moved ? Color.FromArgb(120, 220, 255) : Color.FromArgb(215, 220, 228)))
                    g.FillEllipse(b, X(p.X) - r, Y(p.Y) - r, 2 * r, 2 * r);
                using (var pen = new Pen(Color.FromArgb(60, 60, 70), 1.5f))
                {
                    g.DrawEllipse(pen, X(p.X) - r, Y(p.Y) - r, 2 * r, 2 * r);
                    g.DrawLine(pen, X(p.X) - r * 0.6f, Y(p.Y), X(p.X) + r * 0.6f, Y(p.Y));
                    g.DrawLine(pen, X(p.X), Y(p.Y) - r * 0.6f, X(p.X), Y(p.Y) + r * 0.6f);
                }
            }
            if (move != null)
            {
                Pt a = s.Holes[move[0]];
                using (var pen = new Pen(Color.FromArgb(200, 120, 220, 255), 2f) { DashStyle = DashStyle.Dash })
                    g.DrawEllipse(pen, X(a.X) - 9, Y(a.Y) - 9, 18, 18);
            }
        }
    }
}
