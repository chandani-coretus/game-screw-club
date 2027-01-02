// Screw Club - 3D meshes of the puzzle pieces: planks (any shape, holes cut through), the board tray,
// screws and the glowing ring that marks a usable hole. All sizes are in grid units (1 = distance
// between neighbouring holes), matching the rules in ScrewClub.Core.

using System;
using ScrewClub.Core;

namespace ScrewClub.Geo
{
    public static class PieceSizes
    {
        public const float PlankHalfWidth = Rules.PlankHalfWidth / 1000f;   // 0.4
        public const float PlankThickness = 0.2f;
        public const float PlankBevel = 0.075f;
        public const float PlankHoleRadius = 0.16f;
        public const float LayerGap = 0.25f;                 // distance between layers (thickness + air)
        public const float BoardThickness = 0.22f;           // the board's front surface is at z = -BoardThickness
        public const float BoardHoleRadius = 0.17f;
        public const float RimWidth = 0.42f;
        public const float RimHeight = 0.5f;
        public const float ScrewHeadRadius = 0.27f;
        public const float ScrewHeadHeight = 0.11f;
        public const float ScrewShaftRadius = 0.085f;
        public const float ScrewShaftLength = 0.62f;

        /// <summary>z of the back of a plank on this layer (towards the camera is negative).</summary>
        public static float PlankBackZ(int layer) { return -(BoardThickness + 0.015f + layer * LayerGap); }

        /// <summary>z of the top surface of a plank on this layer.</summary>
        public static float PlankTopZ(int layer) { return PlankBackZ(layer) - PlankThickness; }
    }

    public static class PieceMeshes
    {
        /// <summary>
        /// A plank in its level start coordinates (the view moves and turns it). 'cell' sets the detail:
        /// 0.045 on good phones, 0.08 in low quality mode.
        /// </summary>
        public static MeshData Plank(PlankDef def, float cell, out float grainDeg)
        {
            int n = def.Segments.Length;
            var ax = new float[n]; var ay = new float[n]; var bx = new float[n]; var by = new float[n];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            float longest = -1; grainDeg = 0;
            for (int i = 0; i < n; i++)
            {
                ax[i] = def.Segments[i].A.X / 1000f; ay[i] = def.Segments[i].A.Y / 1000f;
                bx[i] = def.Segments[i].B.X / 1000f; by[i] = def.Segments[i].B.Y / 1000f;
                minX = Math.Min(minX, Math.Min(ax[i], bx[i])); maxX = Math.Max(maxX, Math.Max(ax[i], bx[i]));
                minY = Math.Min(minY, Math.Min(ay[i], by[i])); maxY = Math.Max(maxY, Math.Max(ay[i], by[i]));
                float dx = bx[i] - ax[i], dy = by[i] - ay[i];
                float len = dx * dx + dy * dy;
                if (len > longest) { longest = len; grainDeg = len > 1e-6f ? (float)(Math.Atan2(dy, dx) * 180 / Math.PI) : 0; }
            }
            int hn = def.Holes.Length;
            var hx = new float[hn]; var hy = new float[hn];
            for (int i = 0; i < hn; i++) { hx[i] = def.Holes[i].X / 1000f; hy[i] = def.Holes[i].Y / 1000f; }
            float hw = PieceSizes.PlankHalfWidth, hr = PieceSizes.PlankHoleRadius;
            // shapes: "triangle" (closed path, filled in), "ring" (closed path drawn as a smooth round ring),
            // anything else is the path's bars. The rules use the same bars, so what you see is what blocks.
            bool filled = def.Closed && def.Kind == "triangle";
            bool ring = def.Closed && def.Kind == "ring";
            float rcx = 0, rcy = 0, rr = 0;
            if (ring)
            {
                foreach (Pt p in def.Path) { rcx += p.X / 1000f; rcy += p.Y / 1000f; }
                rcx /= def.Path.Length; rcy /= def.Path.Length;
                foreach (Pt p in def.Path) rr += (float)Math.Sqrt((p.X / 1000f - rcx) * (p.X / 1000f - rcx) + (p.Y / 1000f - rcy) * (p.Y / 1000f - rcy));
                rr /= def.Path.Length;
            }
            Sdf2 sdf = delegate (float x, float y)
            {
                float d = float.MaxValue;
                if (ring)
                {
                    float dx = x - rcx, dy = y - rcy;
                    d = Math.Abs((float)Math.Sqrt(dx * dx + dy * dy) - rr) - hw;
                }
                else
                {
                    for (int i = 0; i < n; i++) d = Math.Min(d, Sdf.Capsule(x, y, ax[i], ay[i], bx[i], by[i], hw));
                    if (filled && Inside(x, y, ax, ay, n)) d = Math.Min(d, -hw);
                }
                for (int i = 0; i < hn; i++) d = Math.Max(d, -Sdf.Circle(x, y, hx[i], hy[i], hr));
                return d;
            };
            float pad = hw + 0.05f;
            MeshData m = MeshGen.Slab(sdf, minX - pad, minY - pad, maxX + pad, maxY + pad, cell, PieceSizes.PlankThickness,
                                      PieceSizes.PlankBevel, true, 0.5f, grainDeg, Facing.TowardsCamera);
            return m;
        }

        /// <summary>Is the point inside the closed outline made by the bars (even-odd rule)?</summary>
        static bool Inside(float x, float y, float[] ax, float[] ay, int n)
        {
            bool inside = false;
            for (int i = 0; i < n; i++)
            {
                float x0 = ax[i], y0 = ay[i];
                float x1 = ax[(i + 1) % n], y1 = ay[(i + 1) % n];
                if ((y0 > y) != (y1 > y) && x < x0 + (y - y0) / (y1 - y0) * (x1 - x0)) inside = !inside;
            }
            return inside;
        }

        /// <summary>The flat part of the board, with holes, from z = 0 (back) to z = -BoardThickness.</summary>
        public static MeshData BoardBase(float x0, float y0, float x1, float y1, float corner, float[] holeX, float[] holeY, float cell)
        {
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hw = (x1 - x0) / 2, hh = (y1 - y0) / 2;
            float r = PieceSizes.BoardHoleRadius;
            Sdf2 sdf = delegate (float x, float y)
            {
                float d = Sdf.RoundRect(x, y, cx, cy, hw, hh, corner);
                for (int i = 0; i < holeX.Length; i++)
                {
                    float dx = x - holeX[i], dy = y - holeY[i];
                    if (dx * dx + dy * dy < 0.36f) d = Math.Max(d, -Sdf.Circle(x, y, holeX[i], holeY[i], r));
                }
                return d;
            };
            return MeshGen.Slab(sdf, x0, y0, x1, y1, cell, PieceSizes.BoardThickness, 0.05f, false, 0.25f, 0, Facing.TowardsCamera);
        }

        /// <summary>The raised frame around the board (a rounded ring), sitting on top of the base.</summary>
        public static MeshData BoardRim(float x0, float y0, float x1, float y1, float corner, float cell)
        {
            float cx = (x0 + x1) / 2, cy = (y0 + y1) / 2, hw = (x1 - x0) / 2, hh = (y1 - y0) / 2;
            float w = PieceSizes.RimWidth;
            Sdf2 sdf = delegate (float x, float y)
            {
                float outer = Sdf.RoundRect(x, y, cx, cy, hw, hh, corner);
                float inner = Sdf.RoundRect(x, y, cx, cy, hw - w, hh - w, Math.Max(0.05f, corner - w));
                return Math.Max(outer, -inner);
            };
            // coarser grid is fine along the straight frame; the rounded top edge is wide
            return MeshGen.Slab(sdf, x0, y0, x1, y1, Math.Max(cell, 0.06f), PieceSizes.BoardThickness + PieceSizes.RimHeight, 0.2f,
                                false, 0.35f, 0, Facing.TowardsCamera);
        }

        /// <summary>
        /// A screw standing on +y: pan head from y = 0 up, threaded shaft below y = 0. The head's texture is
        /// mapped flat from above (cross slot in the middle of the texture); the shaft uses the texture's corner.
        /// </summary>
        public static MeshData Screw(int segments, bool threads)
        {
            float R = PieceSizes.ScrewHeadRadius, H = PieceSizes.ScrewHeadHeight;
            var head = MeshGen.Lathe(
                new float[] { 0, R * 0.9f, R, R, R * 0.93f, R * 0.72f, R * 0.4f, 0 },
                new float[] { 0, 0, 0.012f, 0.035f, H * 0.62f, H * 0.9f, H * 0.99f, H },
                segments, true, R);
            var m = new MeshData();
            m.Append(head);
            // shaft: ridges make the thread; texture coordinates point at a plain metal corner
            float sr = PieceSizes.ScrewShaftRadius, L = PieceSizes.ScrewShaftLength;
            var rs = new System.Collections.Generic.List<float>();
            var ys = new System.Collections.Generic.List<float>();
            rs.Add(0); ys.Add(-L - 0.12f);           // tip
            int ridges = threads ? 9 : 0;
            rs.Add(sr * 0.55f); ys.Add(-L - 0.04f);
            for (int i = 0; i < ridges; i++)
            {
                float yy = -L + i * (L / ridges);
                rs.Add(sr * 0.72f); ys.Add(yy);
                rs.Add(sr * 1.12f); ys.Add(yy + L / ridges * 0.5f);
            }
            rs.Add(sr * 0.75f); ys.Add(-0.02f);
            rs.Add(sr * 0.75f); ys.Add(0.01f);
            rs.Add(0); ys.Add(0.01f);
            MeshData shaft = MeshGen.Lathe(rs.ToArray(), ys.ToArray(), Math.Max(8, segments / 2), false, 1);
            for (int i = 0; i < shaft.UV.Count; i++) shaft.UV[i] = new V2(0.06f, 0.06f + shaft.UV[i].Y * 0.02f);
            m.Append(shaft);
            return m;
        }

        /// <summary>The screw turned to point into the board: head towards the camera (-z), shaft along +z.
        /// Turning the screw around its own axis is then simply a rotation around z.</summary>
        public static MeshData ScrewIntoBoard(int segments, bool threads)
        {
            var m = new MeshData();
            m.Append(Screw(segments, threads), Mat.RotX(-90));
            return m;
        }

        // ------------------------------------------------------------------ Phase 4 pieces (made in code, no art files)

        /// <summary>Padlock body facing the camera (-z), centred on the origin: a brass block with rounded corners.</summary>
        public static MeshData PadlockBody()
        {
            return MeshGen.RoundBox(0.34f, 0.27f, 0.12f, 0.045f, 0.02f);
        }

        /// <summary>Padlock shackle: a steel loop standing on the body's top edge, in the x/y plane (y = 0 is the body's middle).</summary>
        public static MeshData PadlockShackle()
        {
            var m = new MeshData();
            m.Append(MeshGen.Torus(0.095f, 0.028f, 20, 8), Mat.TRS(new V3(0, 0.12f, 0), new V3(-90, 0, 0), V3.One));
            return m;
        }

        /// <summary>The keyhole: a small dark disc on the front of the padlock body.</summary>
        public static MeshData Keyhole()
        {
            var m = new MeshData();
            m.Append(MeshGen.Cylinder(0.035f, 0, 0.01f, 12, 0), Mat.TRS(new V3(0, 0.02f, -0.061f), new V3(-90, 0, 0), V3.One));
            m.Append(MeshGen.Box(0.024f, 0.06f, 0.01f, 1), Mat.TRS(new V3(0, -0.02f, -0.066f), V3.Zero, V3.One));
            return m;
        }

        /// <summary>A key lying flat, facing the camera, pointing along +x: round bow, shaft and two teeth. About 0.42 long.</summary>
        public static MeshData Key()
        {
            var m = new MeshData();
            m.Append(MeshGen.Torus(0.075f, 0.028f, 18, 8), Mat.TRS(new V3(-0.13f, 0, 0), new V3(-90, 0, 0), V3.One));
            m.Append(MeshGen.Box(0.25f, 0.045f, 0.04f, 1), Mat.TRS(new V3(0.045f, 0, 0), V3.Zero, V3.One));
            m.Append(MeshGen.Box(0.035f, 0.07f, 0.04f, 1), Mat.TRS(new V3(0.13f, -0.045f, 0), V3.Zero, V3.One));
            m.Append(MeshGen.Box(0.035f, 0.05f, 0.04f, 1), Mat.TRS(new V3(0.075f, -0.035f, 0), V3.Zero, V3.One));
            return m;
        }

        /// <summary>One chain link along +x, in the x/y plane: an oval ring 0.15 long.</summary>
        public static MeshData ChainLink()
        {
            var m = new MeshData();
            m.Append(MeshGen.Torus(0.05f, 0.017f, 14, 6), Mat.TRS(V3.Zero, new V3(-90, 0, 0), new V3(1.5f, 1, 1)));
            return m;
        }

        /// <summary>Flat ring lying in x/y (facing the camera) used to highlight a usable hole.</summary>
        public static MeshData HoleRing(int segments)
        {
            MeshData t = MeshGen.Torus(0.25f, 0.05f, segments, 8);
            var m = new MeshData();
            m.Append(t, Mat.TRS(V3.Zero, new V3(-90, 0, 0), V3.One));
            return m;
        }
    }
}

namespace ScrewClub.Geo
{
    /// <summary>Colours and surfaces of the gameplay pieces (shared by the game and the preview tool).</summary>
    public static class PieceLooks
    {
        // Less mirror-like than pure chrome, so the dark cross slot still reads on small screws (Phase 1 test).
        public const float ScrewSmooth = 0.7f, ScrewMetal = 0.6f;

        /// <summary>Plank colours by "tone" in the level files: natural, red, blue, green, purple, yellow.</summary>
        public static readonly Col[] Tones =
        {
            Col.Rgb(240, 172, 96), Col.Rgb(232, 86, 80), Col.Rgb(80, 152, 232), Col.Rgb(108, 200, 84), Col.Rgb(164, 108, 226), Col.Rgb(255, 204, 72)
        };

        public static MatDesc Plank(int tone) { return MatDesc.Get("plank" + tone, Tones[((tone % Tones.Length) + Tones.Length) % Tones.Length], 0.55f, 0, "wood_grain"); }
        public static MatDesc Board { get { return MatDesc.Get("board", Col.Rgb(150, 92, 54), 0.35f, 0, "board_wood"); } }
        public static MatDesc Rim { get { return MatDesc.Get("rim", Col.Rgb(214, 140, 74), 0.45f, 0, "wood_grain"); } }
        public static MatDesc Wall { get { return MatDesc.Get("wall", Col.White, 0.2f, 0, "wall_teal"); } }
        public static MatDesc Screw { get { return MatDesc.Get("screw_metal", Col.Rgb(214, 218, 228), ScrewSmooth, ScrewMetal, "screw_head"); } }
        public static MatDesc GoldScrew { get { return MatDesc.Get("screw_gold", Col.Rgb(240, 196, 84), ScrewSmooth, ScrewMetal, "screw_head"); } }
        public static MatDesc HoleBack { get { return MatDesc.Get("hole_back", Col.Rgb(30, 18, 12), 0.1f); } }
        // Phase 4: a rusty screw (orange-brown, rough; the cross slot still shows through the head texture), the padlock's
        // brass and steel, the gold key and the dark chain
        public static MatDesc RustyScrew { get { return MatDesc.Get("screw_rust", Col.Rgb(176, 92, 44), 0.18f, 0.1f, "screw_head"); } }
        public static MatDesc LockBrass { get { return MatDesc.Get("lock_brass", Col.Rgb(222, 166, 60), 0.6f, 0.55f, null); } }
        public static MatDesc LockSteel { get { return MatDesc.Get("lock_steel", Col.Rgb(190, 196, 206), 0.65f, 0.6f, null); } }
        public static MatDesc KeyGold { get { return MatDesc.Get("key_gold", Col.Rgb(255, 206, 70), 0.6f, 0.5f, null); } }
        public static MatDesc ChainIron { get { return MatDesc.Get("chain_iron", Col.Rgb(92, 96, 108), 0.5f, 0.6f, null); } }
    }
}
