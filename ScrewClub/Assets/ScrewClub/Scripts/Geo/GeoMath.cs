// Screw Club - small maths types for building 3D meshes in plain C# (no Unity), so the same code
// makes the meshes inside Unity and in the preview tool on a computer without Unity.
// Axes follow Unity: x right, y up, z forward (away from the camera). Rotations use Unity's
// Euler order (Z first, then X, then Y), so a Part's numbers mean the same thing in both places.

using System;

namespace ScrewClub.Geo
{
    public struct V2
    {
        public float X, Y;
        public V2(float x, float y) { X = x; Y = y; }
        public static V2 operator +(V2 a, V2 b) { return new V2(a.X + b.X, a.Y + b.Y); }
        public static V2 operator -(V2 a, V2 b) { return new V2(a.X - b.X, a.Y - b.Y); }
        public static V2 operator *(V2 a, float k) { return new V2(a.X * k, a.Y * k); }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y); } }
        public static float Dot(V2 a, V2 b) { return a.X * b.X + a.Y * b.Y; }
    }

    public struct V3
    {
        public float X, Y, Z;
        public V3(float x, float y, float z) { X = x; Y = y; Z = z; }
        public static readonly V3 Zero = new V3(0, 0, 0);
        public static readonly V3 One = new V3(1, 1, 1);
        public static V3 operator +(V3 a, V3 b) { return new V3(a.X + b.X, a.Y + b.Y, a.Z + b.Z); }
        public static V3 operator -(V3 a, V3 b) { return new V3(a.X - b.X, a.Y - b.Y, a.Z - b.Z); }
        public static V3 operator -(V3 a) { return new V3(-a.X, -a.Y, -a.Z); }
        public static V3 operator *(V3 a, float k) { return new V3(a.X * k, a.Y * k, a.Z * k); }
        public static V3 Mul(V3 a, V3 b) { return new V3(a.X * b.X, a.Y * b.Y, a.Z * b.Z); }
        public static float Dot(V3 a, V3 b) { return a.X * b.X + a.Y * b.Y + a.Z * b.Z; }
        public static V3 Cross(V3 a, V3 b) { return new V3(a.Y * b.Z - a.Z * b.Y, a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X); }
        public float Length { get { return (float)Math.Sqrt(X * X + Y * Y + Z * Z); } }
        public V3 Normalized
        {
            get
            {
                float l = Length;
                return l > 1e-8f ? new V3(X / l, Y / l, Z / l) : new V3(0, 1, 0);
            }
        }
        public static V3 Lerp(V3 a, V3 b, float t) { return a + (b - a) * t; }
        public override string ToString() { return "(" + X.ToString("0.###") + ", " + Y.ToString("0.###") + ", " + Z.ToString("0.###") + ")"; }
    }

    /// <summary>Colour, 0..1 per channel.</summary>
    public struct Col
    {
        public float R, G, B, A;
        public Col(float r, float g, float b, float a) { R = r; G = g; B = b; A = a; }
        public static Col Rgb(int r, int g, int b) { return new Col(r / 255f, g / 255f, b / 255f, 1); }
        public static Col Lerp(Col a, Col b, float t) { return new Col(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t, a.A + (b.A - a.A) * t); }
        public Col Scaled(float k) { return new Col(R * k, G * k, B * k, A); }
        public string Key { get { return ((int)(R * 255)) + "_" + ((int)(G * 255)) + "_" + ((int)(B * 255)) + "_" + ((int)(A * 255)); } }
        public static readonly Col White = new Col(1, 1, 1, 1);
        public static readonly Col Black = new Col(0, 0, 0, 1);
    }

    /// <summary>Affine 3D transform (3x4 matrix, column vectors).</summary>
    public struct Mat
    {
        public float M00, M01, M02, M03, M10, M11, M12, M13, M20, M21, M22, M23;

        public static Mat Identity
        {
            get { var m = new Mat(); m.M00 = 1; m.M11 = 1; m.M22 = 1; return m; }
        }

        /// <summary>Unity order: scale, then rotate Z, then X, then Y, then move.</summary>
        public static Mat TRS(V3 pos, V3 eulerDeg, V3 scale)
        {
            Mat r = RotY(eulerDeg.Y) * RotX(eulerDeg.X) * RotZ(eulerDeg.Z);
            Mat m = r;
            m.M00 *= scale.X; m.M10 *= scale.X; m.M20 *= scale.X;
            m.M01 *= scale.Y; m.M11 *= scale.Y; m.M21 *= scale.Y;
            m.M02 *= scale.Z; m.M12 *= scale.Z; m.M22 *= scale.Z;
            m.M03 = pos.X; m.M13 = pos.Y; m.M23 = pos.Z;
            return m;
        }

        public static Mat RotX(float deg)
        {
            float a = deg * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            Mat m = Identity; m.M11 = c; m.M12 = -s; m.M21 = s; m.M22 = c; return m;
        }

        public static Mat RotY(float deg)
        {
            float a = deg * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            Mat m = Identity; m.M00 = c; m.M02 = s; m.M20 = -s; m.M22 = c; return m;
        }

        public static Mat RotZ(float deg)
        {
            float a = deg * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            Mat m = Identity; m.M00 = c; m.M01 = -s; m.M10 = s; m.M11 = c; return m;
        }

        public static Mat operator *(Mat a, Mat b)
        {
            var m = new Mat();
            m.M00 = a.M00 * b.M00 + a.M01 * b.M10 + a.M02 * b.M20;
            m.M01 = a.M00 * b.M01 + a.M01 * b.M11 + a.M02 * b.M21;
            m.M02 = a.M00 * b.M02 + a.M01 * b.M12 + a.M02 * b.M22;
            m.M03 = a.M00 * b.M03 + a.M01 * b.M13 + a.M02 * b.M23 + a.M03;
            m.M10 = a.M10 * b.M00 + a.M11 * b.M10 + a.M12 * b.M20;
            m.M11 = a.M10 * b.M01 + a.M11 * b.M11 + a.M12 * b.M21;
            m.M12 = a.M10 * b.M02 + a.M11 * b.M12 + a.M12 * b.M22;
            m.M13 = a.M10 * b.M03 + a.M11 * b.M13 + a.M12 * b.M23 + a.M13;
            m.M20 = a.M20 * b.M00 + a.M21 * b.M10 + a.M22 * b.M20;
            m.M21 = a.M20 * b.M01 + a.M21 * b.M11 + a.M22 * b.M21;
            m.M22 = a.M20 * b.M02 + a.M21 * b.M12 + a.M22 * b.M22;
            m.M23 = a.M20 * b.M03 + a.M21 * b.M13 + a.M22 * b.M23 + a.M23;
            return m;
        }

        public V3 Point(V3 p)
        {
            return new V3(M00 * p.X + M01 * p.Y + M02 * p.Z + M03, M10 * p.X + M11 * p.Y + M12 * p.Z + M13, M20 * p.X + M21 * p.Y + M22 * p.Z + M23);
        }

        public V3 Vector(V3 v)
        {
            return new V3(M00 * v.X + M01 * v.Y + M02 * v.Z, M10 * v.X + M11 * v.Y + M12 * v.Z, M20 * v.X + M21 * v.Y + M22 * v.Z);
        }

        /// <summary>Transforms a surface normal correctly even with uneven scaling (inverse transpose).</summary>
        public V3 Normal(V3 n)
        {
            float a = M00, b = M01, c = M02, d = M10, e = M11, f = M12, g = M20, h = M21, i = M22;
            // cofactor matrix = inverse transpose * determinant (the determinant only changes the length)
            float c00 = e * i - f * h, c01 = -(d * i - f * g), c02 = d * h - e * g;
            float c10 = -(b * i - c * h), c11 = a * i - c * g, c12 = -(a * h - b * g);
            float c20 = b * f - c * e, c21 = -(a * f - c * d), c22 = a * e - b * d;
            float det = a * c00 + b * c01 + c * c02;
            var r = new V3(c00 * n.X + c10 * n.Y + c20 * n.Z, c01 * n.X + c11 * n.Y + c21 * n.Z, c02 * n.X + c12 * n.Y + c22 * n.Z);
            if (det < 0) r = -r;
            return r.Normalized;
        }

        public bool Mirrors
        {
            get
            {
                float det = M00 * (M11 * M22 - M12 * M21) - M01 * (M10 * M22 - M12 * M20) + M02 * (M10 * M21 - M11 * M20);
                return det < 0;
            }
        }
    }

    public static class GMath
    {
        public static float Clamp01(float v) { return v < 0 ? 0 : (v > 1 ? 1 : v); }
        public static float Clamp(float v, float a, float b) { return v < a ? a : (v > b ? b : v); }
        public static float Lerp(float a, float b, float t) { return a + (b - a) * t; }
        public static float Smooth(float e0, float e1, float x)
        {
            float t = Clamp01((x - e0) / (e1 - e0));
            return t * t * (3 - 2 * t);
        }

        /// <summary>Repeatable hash noise 0..1.</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 982451653;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        public static float Noise(float x, float y, int seed)
        {
            int x0 = (int)Math.Floor(x), y0 = (int)Math.Floor(y);
            float fx = x - x0, fy = y - y0;
            float sx = fx * fx * (3 - 2 * fx), sy = fy * fy * (3 - 2 * fy);
            float a = Hash(x0, y0, seed), b = Hash(x0 + 1, y0, seed), c = Hash(x0, y0 + 1, seed), d = Hash(x0 + 1, y0 + 1, seed);
            float top = a + (b - a) * sx, bot = c + (d - c) * sx;
            return top + (bot - top) * sy;
        }
    }

    /// <summary>2D distance functions (negative inside), in the units of the mesh.</summary>
    public delegate float Sdf2(float x, float y);

    public static class Sdf
    {
        public static float Circle(float x, float y, float cx, float cy, float r)
        {
            float dx = x - cx, dy = y - cy;
            return (float)Math.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float Capsule(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float pax = x - ax, pay = y - ay, bax = bx - ax, bay = by - ay;
            float len = bax * bax + bay * bay;
            float h = len > 1e-9f ? GMath.Clamp01((pax * bax + pay * bay) / len) : 0;
            float dx = pax - bax * h, dy = pay - bay * h;
            return (float)Math.Sqrt(dx * dx + dy * dy) - r;
        }

        public static float RoundRect(float x, float y, float cx, float cy, float hw, float hh, float r)
        {
            float qx = Math.Abs(x - cx) - hw + r, qy = Math.Abs(y - cy) - hh + r;
            float ox = Math.Max(qx, 0), oy = Math.Max(qy, 0);
            return (float)Math.Sqrt(ox * ox + oy * oy) + Math.Min(Math.Max(qx, qy), 0) - r;
        }

        public static float Ellipse(float x, float y, float cx, float cy, float rx, float ry)
        {
            // good-enough approximation for gentle ellipses
            float dx = (x - cx) / rx, dy = (y - cy) / ry;
            float k = (float)Math.Sqrt(dx * dx + dy * dy);
            return (k - 1) * Math.Min(rx, ry);
        }
    }
}
