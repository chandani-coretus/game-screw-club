// Screw Club - core puzzle rules (plain C#, no Unity code).
// Written in C# 5 style on purpose so the same files compile in Unity and in the
// stand-alone level checker (Tools/LevelChecker).
//
// All puzzle geometry uses whole numbers only ("milli-units": 1 grid unit = 1000),
// and rotations use a fixed sine table. This guarantees the same moves give exactly
// the same result on every phone, tablet and PC.

namespace ScrewClub.Core
{
    public static class FixedMath
    {
        /// <summary>1 grid unit in milli-units.</summary>
        public const int Unit = 1000;

        /// <summary>Number of rotation steps in a full turn (1 step = 1 degree).</summary>
        public const int AngleSteps = 360;

        /// <summary>Sine/cosine scale (Q14 fixed point).</summary>
        public const int TrigShift = 14;
        public const long TrigOne = 1L << TrigShift;

        // sin(k degrees) * 16384, rounded. Generated once and stored as literal values,
        // so no device ever computes its own (possibly slightly different) sine.
        private static readonly int[] SinTable =
        {
            0, 286, 572, 857, 1143, 1428, 1713, 1997, 2280, 2563, 2845, 3126, 3406, 3686, 3964,
            4240, 4516, 4790, 5063, 5334, 5604, 5872, 6138, 6402, 6664, 6924, 7182, 7438, 7692, 7943,
            8192, 8438, 8682, 8923, 9162, 9397, 9630, 9860, 10087, 10311, 10531, 10749, 10963, 11174, 11381,
            11585, 11786, 11982, 12176, 12365, 12551, 12733, 12911, 13085, 13255, 13421, 13583, 13741, 13894, 14044,
            14189, 14330, 14466, 14598, 14726, 14849, 14968, 15082, 15191, 15296, 15396, 15491, 15582, 15668, 15749,
            15826, 15897, 15964, 16026, 16083, 16135, 16182, 16225, 16262, 16294, 16322, 16344, 16362, 16374, 16382,
            16384, 16382, 16374, 16362, 16344, 16322, 16294, 16262, 16225, 16182, 16135, 16083, 16026, 15964, 15897,
            15826, 15749, 15668, 15582, 15491, 15396, 15296, 15191, 15082, 14968, 14849, 14726, 14598, 14466, 14330,
            14189, 14044, 13894, 13741, 13583, 13421, 13255, 13085, 12911, 12733, 12551, 12365, 12176, 11982, 11786,
            11585, 11381, 11174, 10963, 10749, 10531, 10311, 10087, 9860, 9630, 9397, 9162, 8923, 8682, 8438,
            8192, 7943, 7692, 7438, 7182, 6924, 6664, 6402, 6138, 5872, 5604, 5334, 5063, 4790, 4516,
            4240, 3964, 3686, 3406, 3126, 2845, 2563, 2280, 1997, 1713, 1428, 1143, 857, 572, 286,
            0, -286, -572, -857, -1143, -1428, -1713, -1997, -2280, -2563, -2845, -3126, -3406, -3686, -3964,
            -4240, -4516, -4790, -5063, -5334, -5604, -5872, -6138, -6402, -6664, -6924, -7182, -7438, -7692, -7943,
            -8192, -8438, -8682, -8923, -9162, -9397, -9630, -9860, -10087, -10311, -10531, -10749, -10963, -11174, -11381,
            -11585, -11786, -11982, -12176, -12365, -12551, -12733, -12911, -13085, -13255, -13421, -13583, -13741, -13894, -14044,
            -14189, -14330, -14466, -14598, -14726, -14849, -14968, -15082, -15191, -15296, -15396, -15491, -15582, -15668, -15749,
            -15826, -15897, -15964, -16026, -16083, -16135, -16182, -16225, -16262, -16294, -16322, -16344, -16362, -16374, -16382,
            -16384, -16382, -16374, -16362, -16344, -16322, -16294, -16262, -16225, -16182, -16135, -16083, -16026, -15964, -15897,
            -15826, -15749, -15668, -15582, -15491, -15396, -15296, -15191, -15082, -14968, -14849, -14726, -14598, -14466, -14330,
            -14189, -14044, -13894, -13741, -13583, -13421, -13255, -13085, -12911, -12733, -12551, -12365, -12176, -11982, -11786,
            -11585, -11381, -11174, -10963, -10749, -10531, -10311, -10087, -9860, -9630, -9397, -9162, -8923, -8682, -8438,
            -8192, -7943, -7692, -7438, -7182, -6924, -6664, -6402, -6138, -5872, -5604, -5334, -5063, -4790, -4516,
            -4240, -3964, -3686, -3406, -3126, -2845, -2563, -2280, -1997, -1713, -1428, -1143, -857, -572, -286
        };

        public static int NormalizeAngle(int k)
        {
            k %= AngleSteps;
            if (k < 0) k += AngleSteps;
            return k;
        }

        public static long Sin(int k) { return SinTable[NormalizeAngle(k)]; }
        public static long Cos(int k) { return SinTable[NormalizeAngle(k + 90)]; }

        /// <summary>Round a Q14 value to the nearest whole milli-unit (deterministic).</summary>
        public static long RoundQ(long q)
        {
            return (q + (1L << (TrigShift - 1))) >> TrigShift;
        }

        /// <summary>Rotate (x, y) counter-clockwise by k degrees and round to milli-units.</summary>
        public static void Rotate(long x, long y, int k, out long rx, out long ry)
        {
            long c = Cos(k), s = Sin(k);
            rx = RoundQ(c * x - s * y);
            ry = RoundQ(s * x + c * y);
        }

        /// <summary>Integer square root (floor).</summary>
        public static long ISqrt(long v)
        {
            if (v <= 0) return 0;
            long r = (long)System.Math.Sqrt((double)v);
            // Correct any floating point error so the result is exact on every device.
            while (r * r > v) r--;
            while ((r + 1) * (r + 1) <= v) r++;
            return r;
        }

        public static int Clamp(int v, int lo, int hi) { return v < lo ? lo : (v > hi ? hi : v); }
        public static long Abs(long v) { return v < 0 ? -v : v; }

        /// <summary>Convert a value written in grid units (e.g. 2.5) to milli-units.</summary>
        public static long FromGrid(double g)
        {
            return (long)System.Math.Round(g * Unit, System.MidpointRounding.AwayFromZero);
        }

        public static double ToGrid(long milli) { return milli / (double)Unit; }
    }
}
