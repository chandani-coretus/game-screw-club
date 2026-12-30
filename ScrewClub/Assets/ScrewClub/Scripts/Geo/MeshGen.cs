// Screw Club - mesh data and shape builders (plain C#).
// Triangle winding follows Unity: for a front-facing triangle (a, b, c), cross(b - a, c - a) points
// out of the surface. Every builder orients its triangles against the intended normal, so they are
// always the right way round whatever transform is used.

using System;
using System.Collections.Generic;

namespace ScrewClub.Geo
{
    public sealed class MeshData
    {
        public readonly List<V3> P = new List<V3>();
        public readonly List<V3> N = new List<V3>();
        public readonly List<V2> UV = new List<V2>();
        public readonly List<int> T = new List<int>();

        public int VertexCount { get { return P.Count; } }
        public int TriangleCount { get { return T.Count / 3; } }

        public int Add(V3 p, V3 n, V2 uv)
        {
            P.Add(p); N.Add(n); UV.Add(uv);
            return P.Count - 1;
        }

        public void Tri(int a, int b, int c) { T.Add(a); T.Add(b); T.Add(c); }

        /// <summary>Adds a triangle, flipping it if needed so it faces 'want'.</summary>
        public void TriFacing(int a, int b, int c, V3 want)
        {
            V3 n = V3.Cross(P[b] - P[a], P[c] - P[a]);
            if (V3.Dot(n, want) < 0) { int t = b; b = c; c = t; }
            T.Add(a); T.Add(b); T.Add(c);
        }

        /// <summary>Adds a triangle facing the average of its vertex normals.</summary>
        public void TriAuto(int a, int b, int c)
        {
            TriFacing(a, b, c, N[a] + N[b] + N[c]);
        }

        public void Append(MeshData m, Mat xf)
        {
            int o = P.Count;
            bool flip = xf.Mirrors;
            for (int i = 0; i < m.P.Count; i++)
            {
                P.Add(xf.Point(m.P[i]));
                N.Add(xf.Normal(m.N[i]));
                UV.Add(m.UV[i]);
            }
            for (int i = 0; i < m.T.Count; i += 3)
            {
                if (flip) { T.Add(o + m.T[i]); T.Add(o + m.T[i + 2]); T.Add(o + m.T[i + 1]); }
                else { T.Add(o + m.T[i]); T.Add(o + m.T[i + 1]); T.Add(o + m.T[i + 2]); }
            }
        }

        public void Append(MeshData m) { Append(m, Mat.Identity); }

        public void Bounds(out V3 min, out V3 max)
        {
            min = new V3(float.MaxValue, float.MaxValue, float.MaxValue);
            max = new V3(float.MinValue, float.MinValue, float.MinValue);
            foreach (V3 p in P)
            {
                if (p.X < min.X) min.X = p.X; if (p.Y < min.Y) min.Y = p.Y; if (p.Z < min.Z) min.Z = p.Z;
                if (p.X > max.X) max.X = p.X; if (p.Y > max.Y) max.Y = p.Y; if (p.Z > max.Z) max.Z = p.Z;
            }
        }
    }

    /// <summary>Which way a flat shape built in 2D faces.</summary>
    public enum Facing
    {
        /// <summary>Board pieces: the 2D shape lies in x/y and its top faces the camera (towards -z).</summary>
        TowardsCamera,
        /// <summary>World pieces: the 2D shape lies on the ground (x/z) and its top faces up (+y). 2D y becomes z.</summary>
        Up
    }

    public static class MeshGen
    {
        // ------------------------------------------------------------------ slab (2D shape with thickness and rounded top edge)

        static V3 Map(Facing f, float x, float y, float h)
        {
            return f == Facing.TowardsCamera ? new V3(x, y, -h) : new V3(x, h, y);
        }

        /// <summary>
        /// A flat piece cut from a 2D distance shape (holes included), 'thickness' tall, with a rounded top
        /// edge of radius 'bevel'. Made with marching squares on a grid of 'cell' size, so any shape works:
        /// straight, L, T, rings, triangles and boards with holes. 'uvScale' and 'grainDeg' map the texture.
        /// </summary>
        public static MeshData Slab(Sdf2 sdf, float x0, float y0, float x1, float y1, float cell, float thickness, float bevel,
                                    bool back, float uvScale, float grainDeg, Facing facing)
        {
            var m = new MeshData();
            bevel = Math.Min(bevel, thickness);
            float edgeH = thickness - bevel;
            x0 -= cell; y0 -= cell; x1 += cell; y1 += cell;
            int nx = Math.Max(1, (int)Math.Ceiling((x1 - x0) / cell)), ny = Math.Max(1, (int)Math.Ceiling((y1 - y0) / cell));
            float ga = grainDeg * (float)Math.PI / 180f, gc = (float)Math.Cos(ga), gs = (float)Math.Sin(ga);
            V3 up = Map(facing, 0, 0, 1) - Map(facing, 0, 0, 0);

            var d = new float[(nx + 1) * (ny + 1)];
            for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nx; i++)
                    d[j * (nx + 1) + i] = sdf(x0 + i * cell, y0 + j * cell);

            var gridV = new int[(nx + 1) * (ny + 1)];
            var hV = new int[nx * (ny + 1)];
            var vV = new int[(nx + 1) * ny];
            for (int k = 0; k < gridV.Length; k++) gridV[k] = -1;
            for (int k = 0; k < hV.Length; k++) hV[k] = -1;
            for (int k = 0; k < vV.Length; k++) vV[k] = -1;
            var backGrid = back ? new int[gridV.Length] : null;
            var backH = back ? new int[hV.Length] : null;
            var backVv = back ? new int[vV.Length] : null;
            if (back)
            {
                for (int k = 0; k < backGrid.Length; k++) backGrid[k] = -1;
                for (int k = 0; k < backH.Length; k++) backH[k] = -1;
                for (int k = 0; k < backVv.Length; k++) backVv[k] = -1;
            }
            float eps = cell * 0.3f;

            // per cell polygon: up to 6 points; each point = (x, y, isEdge, cacheKind, cacheIndex)
            var px = new float[8]; var py = new float[8]; var pe = new bool[8]; var pk = new int[8]; var pi = new int[8];
            var segA = new List<V2>(); var segB = new List<V2>();

            for (int j = 0; j < ny; j++)
                for (int i = 0; i < nx; i++)
                {
                    int g0 = j * (nx + 1) + i, g1 = g0 + 1, g2 = g0 + 1 + (nx + 1), g3 = g0 + (nx + 1);
                    float d0 = d[g0], d1 = d[g1], d2 = d[g2], d3 = d[g3];
                    bool i0 = d0 < 0, i1 = d1 < 0, i2 = d2 < 0, i3 = d3 < 0;
                    if (!i0 && !i1 && !i2 && !i3) continue;
                    float cx0 = x0 + i * cell, cy0 = y0 + j * cell;
                    float[] cxs = { cx0, cx0 + cell, cx0 + cell, cx0 };
                    float[] cys = { cy0, cy0, cy0 + cell, cy0 + cell };
                    float[] ds = { d0, d1, d2, d3 };
                    bool[] ins = { i0, i1, i2, i3 };
                    int[] gs2 = { g0, g1, g2, g3 };
                    // edges: 0 bottom (h, j), 1 right (v, i+1), 2 top (h, j+1), 3 left (v, i)
                    int[] ek = { 1, 2, 1, 2 };
                    int[] ei = { j * nx + i, j * (nx + 1) + i + 1, (j + 1) * nx + i, j * (nx + 1) + i };
                    int n = 0;
                    for (int c = 0; c < 4; c++)
                    {
                        int c2 = (c + 1) & 3;
                        if (ins[c]) { px[n] = cxs[c]; py[n] = cys[c]; pe[n] = false; pk[n] = 0; pi[n] = gs2[c]; n++; }
                        if (ins[c] != ins[c2])
                        {
                            float t = ds[c] / (ds[c] - ds[c2]);
                            px[n] = cxs[c] + (cxs[c2] - cxs[c]) * t; py[n] = cys[c] + (cys[c2] - cys[c]) * t;
                            pe[n] = true; pk[n] = ek[c]; pi[n] = ei[c]; n++;
                        }
                    }
                    bool saddle = n == 6 && ((i0 && i2 && !i1 && !i3) || (i1 && i3 && !i0 && !i2));
                    bool split = saddle && sdf(cx0 + cell * 0.5f, cy0 + cell * 0.5f) >= 0;

                    // top vertices
                    var idx = new int[8];
                    for (int k = 0; k < n; k++) idx[k] = TopVertex(m, sdf, facing, pk[k], pi[k], px[k], py[k], pe[k], edgeH, bevel, eps, uvScale, gc, gs, gridV, hV, vV);
                    if (!split)
                    {
                        for (int k = 1; k + 1 < n; k++) m.TriFacing(idx[0], idx[k], idx[k + 1], up);
                        for (int k = 0; k < n; k++)
                        {
                            int k2 = (k + 1) % n;
                            if (pe[k] && pe[k2]) { segA.Add(new V2(px[k], py[k])); segB.Add(new V2(px[k2], py[k2])); }
                        }
                    }
                    else
                    {
                        // two separate corners: polygon order is corner, edge, edge, corner, edge, edge
                        int s = pe[0] ? 1 : 0; // index of the first corner
                        int a0 = s, a1 = (s + 1) % 6, a2 = (s + 5) % 6;
                        int b0 = (s + 3) % 6, b1 = (s + 4) % 6, b2 = (s + 2) % 6;
                        m.TriFacing(idx[a0], idx[a1], idx[a2], up);
                        m.TriFacing(idx[b0], idx[b1], idx[b2], up);
                        segA.Add(new V2(px[a1], py[a1])); segB.Add(new V2(px[a2], py[a2]));
                        segA.Add(new V2(px[b1], py[b1])); segB.Add(new V2(px[b2], py[b2]));
                    }

                    if (back)
                    {
                        var bidx = new int[8];
                        for (int k = 0; k < n; k++) bidx[k] = BackVertex(m, facing, pk[k], pi[k], px[k], py[k], uvScale, gc, gs, backGrid, backH, backVv, up);
                        if (!split) for (int k = 1; k + 1 < n; k++) m.TriFacing(bidx[0], bidx[k], bidx[k + 1], -up);
                        else
                        {
                            int s = pe[0] ? 1 : 0;
                            m.TriFacing(bidx[s], bidx[(s + 1) % 6], bidx[(s + 5) % 6], -up);
                            m.TriFacing(bidx[(s + 3) % 6], bidx[(s + 4) % 6], bidx[(s + 2) % 6], -up);
                        }
                    }
                }

            // side walls along the outline (outer edge and the inside of every hole)
            for (int s = 0; s < segA.Count; s++)
            {
                V2 a = segA[s], b = segB[s];
                V3 na = Outward(sdf, a.X, a.Y, eps, facing), nb = Outward(sdf, b.X, b.Y, eps, facing);
                float ua = (a.X * gc + a.Y * gs) * uvScale, ub = (b.X * gc + b.Y * gs) * uvScale;
                float va = (-a.X * gs + a.Y * gc) * uvScale, vb = (-b.X * gs + b.Y * gc) * uvScale;
                int t0 = m.Add(Map(facing, a.X, a.Y, edgeH), na, new V2(ua, va + edgeH * uvScale));
                int t1 = m.Add(Map(facing, b.X, b.Y, edgeH), nb, new V2(ub, vb + edgeH * uvScale));
                int b0 = m.Add(Map(facing, a.X, a.Y, 0), na, new V2(ua, va));
                int b1 = m.Add(Map(facing, b.X, b.Y, 0), nb, new V2(ub, vb));
                V3 want = na + nb;
                m.TriFacing(t0, t1, b1, want);
                m.TriFacing(t0, b1, b0, want);
            }
            return m;
        }

        static V3 Outward(Sdf2 sdf, float x, float y, float eps, Facing f)
        {
            float gx = sdf(x + eps, y) - sdf(x - eps, y), gy = sdf(x, y + eps) - sdf(x, y - eps);
            return (Map(f, gx, gy, 0) - Map(f, 0, 0, 0)).Normalized;
        }

        static int TopVertex(MeshData m, Sdf2 sdf, Facing f, int kind, int index, float x, float y, bool edge, float edgeH, float bevel, float eps,
                             float uvScale, float gc, float gs, int[] gridV, int[] hV, int[] vV)
        {
            int[] cache = kind == 0 ? gridV : (kind == 1 ? hV : vV);
            if (cache[index] >= 0) return cache[index];
            float dd = edge ? 0 : sdf(x, y);
            float t = bevel > 1e-5f ? GMath.Clamp01(-dd / bevel) : 1;
            float u1 = 1 - t;
            float prof = (float)Math.Sqrt(Math.Max(0, 1 - u1 * u1));
            float h = edgeH + bevel * prof;
            float slope = t >= 1 ? 0 : Math.Min(6f, u1 / Math.Max(0.16f, prof));
            float gx = sdf(x + eps, y) - sdf(x - eps, y), gy = sdf(x, y + eps) - sdf(x, y - eps);
            float gl = (float)Math.Sqrt(gx * gx + gy * gy);
            if (gl > 1e-6f) { gx /= gl; gy /= gl; } else { gx = 0; gy = 0; }
            V3 n = (Map(f, gx * slope, gy * slope, 1) - Map(f, 0, 0, 0)).Normalized;
            float u = (x * gc + y * gs) * uvScale, v = (-x * gs + y * gc) * uvScale;
            int id = m.Add(Map(f, x, y, h), n, new V2(u, v));
            cache[index] = id;
            return id;
        }

        static int BackVertex(MeshData m, Facing f, int kind, int index, float x, float y, float uvScale, float gc, float gs,
                              int[] gridV, int[] hV, int[] vV, V3 up)
        {
            int[] cache = kind == 0 ? gridV : (kind == 1 ? hV : vV);
            if (cache[index] >= 0) return cache[index];
            float u = (x * gc + y * gs) * uvScale, v = (-x * gs + y * gc) * uvScale;
            int id = m.Add(Map(f, x, y, 0), -up, new V2(u, v));
            cache[index] = id;
            return id;
        }

        // ------------------------------------------------------------------ lathe (shapes turned around the y axis)

        /// <summary>
        /// Surface of revolution around +y. Profile points (radius, height) from the bottom outside to the top
        /// centre; repeat a point to make a sharp crease there. 'planarTop' maps the texture flat from above
        /// (used for the cross on screw heads), otherwise it wraps around.
        /// </summary>
        public static MeshData Lathe(float[] r, float[] y, int segments, bool planarTop, float planarRadius)
        {
            var m = new MeshData();
            int n = r.Length;
            var nr = new float[n]; var ny = new float[n];
            var len = new float[n];
            for (int k = 0; k < n; k++)
            {
                // one-sided tangents across repeated points give sharp creases
                bool samePrev = k > 0 && r[k - 1] == r[k] && y[k - 1] == y[k];
                bool sameNext = k + 1 < n && r[k + 1] == r[k] && y[k + 1] == y[k];
                int a = samePrev ? k : Math.Max(0, k - 1);
                int b = sameNext ? k : Math.Min(n - 1, k + 1);
                float tr = r[b] - r[a], ty = y[b] - y[a];
                float l = (float)Math.Sqrt(tr * tr + ty * ty);
                if (l < 1e-7f) { nr[k] = 1; ny[k] = 0; }
                else { nr[k] = ty / l; ny[k] = -tr / l; }
                if (k > 0)
                {
                    float dr = r[k] - r[k - 1], dy = y[k] - y[k - 1];
                    len[k] = len[k - 1] + (float)Math.Sqrt(dr * dr + dy * dy);
                }
            }
            float total = Math.Max(1e-5f, len[n - 1]);
            for (int s = 0; s <= segments; s++)
            {
                float ang = s * 2f * (float)Math.PI / segments;
                float c = (float)Math.Cos(ang), sn = (float)Math.Sin(ang);
                for (int k = 0; k < n; k++)
                {
                    var p = new V3(r[k] * c, y[k], r[k] * sn);
                    var nn = new V3(nr[k] * c, ny[k], nr[k] * sn);
                    V2 uv = planarTop ? new V2(0.5f + p.X / (2 * planarRadius), 0.5f + p.Z / (2 * planarRadius)) : new V2(s / (float)segments, len[k] / total);
                    m.Add(p, nn, uv);
                }
            }
            for (int s = 0; s < segments; s++)
                for (int k = 0; k + 1 < n; k++)
                {
                    int a = s * n + k, b = a + 1, c2 = a + n, d2 = c2 + 1;
                    if (r[k] < 1e-6f && r[k + 1] < 1e-6f) continue;
                    if ((r[k] == r[k + 1] && y[k] == y[k + 1])) continue;
                    V3 want = m.N[a] + m.N[b] + m.N[c2] + m.N[d2];
                    if (r[k] > 1e-6f) m.TriFacing(a, b, c2, want);
                    if (r[k + 1] > 1e-6f) m.TriFacing(b, d2, c2, want);
                }
            return m;
        }

        /// <summary>Upright cylinder from y0 to y1 with flat caps and slightly rounded rims.</summary>
        public static MeshData Cylinder(float radius, float y0, float y1, int segments, float rim)
        {
            rim = Math.Min(rim, Math.Min(radius * 0.5f, (y1 - y0) * 0.5f));
            var r = new List<float>(); var y = new List<float>();
            r.Add(0); y.Add(y0); r.Add(radius - rim); y.Add(y0);
            if (rim > 0) { r.Add(radius); y.Add(y0 + rim); } else { r.Add(radius); y.Add(y0); r.Add(radius); y.Add(y0); }
            r.Add(radius); y.Add(y1 - rim);
            if (rim > 0) { r.Add(radius - rim); y.Add(y1); } else { r.Add(radius); y.Add(y1); r.Add(radius); y.Add(y1); }
            r.Add(0); y.Add(y1);
            return Lathe(r.ToArray(), y.ToArray(), segments, false, 1);
        }

        public static MeshData Cone(float radius, float y0, float y1, int segments)
        {
            return Lathe(new float[] { 0, radius, radius, 0 }, new float[] { y0, y0, y0, y1 }, segments, false, 1);
        }

        /// <summary>Ellipsoid with radii (rx, ry, rz) around the origin.</summary>
        public static MeshData Ellipsoid(float rx, float ry, float rz, int seg, int rings)
        {
            var m = new MeshData();
            for (int j = 0; j <= rings; j++)
            {
                float v = j / (float)rings, phi = v * (float)Math.PI;
                float sy = -(float)Math.Cos(phi), sr = (float)Math.Sin(phi);
                for (int i = 0; i <= seg; i++)
                {
                    float u = i / (float)seg, th = u * 2 * (float)Math.PI;
                    float sx = sr * (float)Math.Cos(th), sz = sr * (float)Math.Sin(th);
                    var p = new V3(sx * rx, sy * ry, sz * rz);
                    var n = new V3(sx / rx, sy / ry, sz / rz).Normalized;
                    m.Add(p, n, new V2(u, v));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int a = j * (seg + 1) + i, b = a + 1, c = a + seg + 1, d = c + 1;
                    if (j > 0) m.TriAuto(a, b, d);
                    if (j < rings - 1) m.TriAuto(a, d, c);
                }
            return m;
        }

        public static MeshData Torus(float R, float r, int segU, int segV)
        {
            var m = new MeshData();
            for (int i = 0; i <= segU; i++)
            {
                float u = i * 2 * (float)Math.PI / segU, cu = (float)Math.Cos(u), su = (float)Math.Sin(u);
                for (int j = 0; j <= segV; j++)
                {
                    float v = j * 2 * (float)Math.PI / segV, cv = (float)Math.Cos(v), sv = (float)Math.Sin(v);
                    var p = new V3((R + r * cv) * cu, r * sv, (R + r * cv) * su);
                    var n = new V3(cv * cu, sv, cv * su);
                    m.Add(p, n, new V2(i / (float)segU, j / (float)segV));
                }
            }
            for (int i = 0; i < segU; i++)
                for (int j = 0; j < segV; j++)
                {
                    int a = i * (segV + 1) + j, b = a + 1, c = a + segV + 1, d = c + 1;
                    m.TriAuto(a, b, d); m.TriAuto(a, d, c);
                }
            return m;
        }

        /// <summary>Box with rounded edges (radius 'round'), centred on the origin.</summary>
        public static MeshData RoundBox(float sx, float sy, float sz, float round, float cell)
        {
            // a rounded slab on the ground, mirrored for the underside
            round = Math.Min(round, Math.Min(sx, Math.Min(sy, sz)) * 0.5f);
            cell = Math.Max(cell, Math.Max(round * 0.9f, Math.Min(sx, sz) / 14f));
            float hx = sx * 0.5f, hz = sz * 0.5f, hy = sy * 0.5f;
            Sdf2 shape = delegate (float x, float y) { return Sdf.RoundRect(x, y, 0, 0, hx, hz, round); };
            MeshData top = Slab(shape, -hx, -hz, hx, hz, cell, hy, round, false, 1, 0, Facing.Up);
            var m = new MeshData();
            m.Append(top);
            m.Append(top, Mat.TRS(V3.Zero, V3.Zero, new V3(1, -1, 1)));
            return m;
        }

        /// <summary>Plain box with sharp edges, centred on the origin. UVs in world units times uvScale.</summary>
        public static MeshData Box(float sx, float sy, float sz, float uvScale)
        {
            var m = new MeshData();
            float hx = sx / 2, hy = sy / 2, hz = sz / 2;
            V3[] nrm = { new V3(1, 0, 0), new V3(-1, 0, 0), new V3(0, 1, 0), new V3(0, -1, 0), new V3(0, 0, 1), new V3(0, 0, -1) };
            foreach (V3 n in nrm)
            {
                V3 a = Math.Abs(n.Y) > 0.5f ? new V3(1, 0, 0) : new V3(0, 1, 0);
                V3 b = V3.Cross(n, a);
                V3 c = new V3(n.X * hx, n.Y * hy, n.Z * hz);
                V3 ea = new V3(a.X * hx, a.Y * hy, a.Z * hz), eb = new V3(b.X * hx, b.Y * hy, b.Z * hz);
                float la = (ea.Length * 2) * uvScale, lb = (eb.Length * 2) * uvScale;
                int i0 = m.Add(c - ea - eb, n, new V2(0, 0));
                int i1 = m.Add(c + ea - eb, n, new V2(la, 0));
                int i2 = m.Add(c + ea + eb, n, new V2(la, lb));
                int i3 = m.Add(c - ea + eb, n, new V2(0, lb));
                m.TriFacing(i0, i1, i2, n); m.TriFacing(i0, i2, i3, n);
            }
            return m;
        }

        /// <summary>Flat rectangle facing -z (towards the camera), centred on the origin, UV 0..1.</summary>
        public static MeshData Quad(float w, float h)
        {
            var m = new MeshData();
            var n = new V3(0, 0, -1);
            int a = m.Add(new V3(-w / 2, -h / 2, 0), n, new V2(0, 0));
            int b = m.Add(new V3(w / 2, -h / 2, 0), n, new V2(1, 0));
            int c = m.Add(new V3(w / 2, h / 2, 0), n, new V2(1, 1));
            int d = m.Add(new V3(-w / 2, h / 2, 0), n, new V2(0, 1));
            m.TriFacing(a, b, c, n); m.TriFacing(a, c, d, n);
            return m;
        }

        /// <summary>Moves each vertex along its normal by a smooth noise amount (lumpy rocks, bushes).</summary>
        public static void Lumpy(MeshData m, float amount, float freq, int seed)
        {
            for (int i = 0; i < m.P.Count; i++)
            {
                V3 p = m.P[i];
                float k = GMath.Noise(p.X * freq + p.Z * 0.7f * freq, p.Y * freq + p.Z * 0.3f * freq, seed) - 0.5f;
                m.P[i] = p + m.N[i] * (k * 2 * amount);
            }
        }
    }
}
