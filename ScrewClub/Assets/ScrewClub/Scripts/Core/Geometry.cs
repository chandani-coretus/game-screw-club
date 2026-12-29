// Screw Club - whole-number geometry for planks, holes and screws.
// A plank is a set of straight "bars" (segments) with a fixed half width, so
// straight, L, T, triangle-frame and ring planks all use the same tests.

namespace ScrewClub.Core
{
    public struct Pt
    {
        public long X;
        public long Y;

        public Pt(long x, long y) { X = x; Y = y; }

        public static Pt operator +(Pt a, Pt b) { return new Pt(a.X + b.X, a.Y + b.Y); }
        public static Pt operator -(Pt a, Pt b) { return new Pt(a.X - b.X, a.Y - b.Y); }

        public bool Near(Pt o, long tol)
        {
            return FixedMath.Abs(X - o.X) <= tol && FixedMath.Abs(Y - o.Y) <= tol;
        }

        public override string ToString()
        {
            return "(" + FixedMath.ToGrid(X).ToString(System.Globalization.CultureInfo.InvariantCulture) + ", " +
                   FixedMath.ToGrid(Y).ToString(System.Globalization.CultureInfo.InvariantCulture) + ")";
        }
    }

    public struct Seg
    {
        public Pt A;
        public Pt B;

        public Seg(Pt a, Pt b) { A = a; B = b; }

        public long MinX { get { return A.X < B.X ? A.X : B.X; } }
        public long MaxX { get { return A.X > B.X ? A.X : B.X; } }
        public long MinY { get { return A.Y < B.Y ? A.Y : B.Y; } }
        public long MaxY { get { return A.Y > B.Y ? A.Y : B.Y; } }
    }

    public static class Geometry
    {
        /// <summary>True if point p is closer than r to segment s (strictly).</summary>
        public static bool PointNearSegment(Pt p, Seg s, long r)
        {
            // Quick rejection with the segment's box grown by r. This also keeps every
            // number below small enough that the products further down cannot overflow.
            if (p.X <= s.MinX - r || p.X >= s.MaxX + r || p.Y <= s.MinY - r || p.Y >= s.MaxY + r) return false;

            long abx = s.B.X - s.A.X, aby = s.B.Y - s.A.Y;
            long apx = p.X - s.A.X, apy = p.Y - s.A.Y;
            long rr = r * r;
            long lenSq = abx * abx + aby * aby;
            long dot = apx * abx + apy * aby;
            if (lenSq == 0 || dot <= 0) return apx * apx + apy * apy < rr;
            if (dot >= lenSq)
            {
                long bpx = p.X - s.B.X, bpy = p.Y - s.B.Y;
                return bpx * bpx + bpy * bpy < rr;
            }
            long cross = abx * apy - aby * apx;
            // distance^2 = cross^2 / lenSq  <  r^2   <=>   cross^2 < r^2 * lenSq
            // Compare using division-free but overflow-safe steps.
            long ac = FixedMath.Abs(cross);
            long lim = rr * lenSq;
            if (ac > 3037000499L) return false; // ac*ac would overflow; distance is huge anyway
            return ac * ac < lim;
        }

        /// <summary>Squared distance from p to segment s, as a double (only used for display helpers).</summary>
        public static double PointSegmentDistance(Pt p, Seg s)
        {
            double abx = s.B.X - s.A.X, aby = s.B.Y - s.A.Y;
            double apx = p.X - s.A.X, apy = p.Y - s.A.Y;
            double lenSq = abx * abx + aby * aby;
            double t = lenSq == 0 ? 0 : (apx * abx + apy * aby) / lenSq;
            if (t < 0) t = 0; else if (t > 1) t = 1;
            double dx = apx - abx * t, dy = apy - aby * t;
            return System.Math.Sqrt(dx * dx + dy * dy);
        }

        private static int Orient(Pt a, Pt b, Pt c)
        {
            long v = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            return v > 0 ? 1 : (v < 0 ? -1 : 0);
        }

        private static bool OnSegment(Pt a, Pt b, Pt p)
        {
            return p.X >= (a.X < b.X ? a.X : b.X) && p.X <= (a.X > b.X ? a.X : b.X) &&
                   p.Y >= (a.Y < b.Y ? a.Y : b.Y) && p.Y <= (a.Y > b.Y ? a.Y : b.Y);
        }

        public static bool SegmentsIntersect(Seg s1, Seg s2)
        {
            int o1 = Orient(s1.A, s1.B, s2.A);
            int o2 = Orient(s1.A, s1.B, s2.B);
            int o3 = Orient(s2.A, s2.B, s1.A);
            int o4 = Orient(s2.A, s2.B, s1.B);
            if (o1 != o2 && o3 != o4) return true;
            if (o1 == 0 && OnSegment(s1.A, s1.B, s2.A)) return true;
            if (o2 == 0 && OnSegment(s1.A, s1.B, s2.B)) return true;
            if (o3 == 0 && OnSegment(s2.A, s2.B, s1.A)) return true;
            if (o4 == 0 && OnSegment(s2.A, s2.B, s1.B)) return true;
            return false;
        }

        /// <summary>True if two segments come closer than r to each other (strictly).</summary>
        public static bool SegmentsNear(Seg s1, Seg s2, long r)
        {
            if (s1.MaxX <= s2.MinX - r || s2.MaxX <= s1.MinX - r) return false;
            if (s1.MaxY <= s2.MinY - r || s2.MaxY <= s1.MinY - r) return false;
            if (SegmentsIntersect(s1, s2)) return true;
            return PointNearSegment(s1.A, s2, r) || PointNearSegment(s1.B, s2, r) ||
                   PointNearSegment(s2.A, s1, r) || PointNearSegment(s2.B, s1, r);
        }
    }
}
