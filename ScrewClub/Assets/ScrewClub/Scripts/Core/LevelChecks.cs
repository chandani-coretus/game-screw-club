// Screw Club - level validation, difficulty rating and star rules.

using System;
using System.Collections.Generic;

namespace ScrewClub.Core
{
    public static class LevelValidator
    {
        public const long MaxCoordinate = 24 * FixedMath.Unit;

        /// <summary>Returns a list of problems with the level layout. Empty list = layout is fine.</summary>
        public static List<string> Validate(LevelDef L)
        {
            var errors = new List<string>();
            if (L.Holes == null || L.Holes.Length == 0) { errors.Add("Level has no holes"); return errors; }
            if (L.Planks == null || L.Planks.Length == 0) { errors.Add("Level has no planks"); return errors; }
            if (L.Screws == null || L.Screws.Length == 0) { errors.Add("Level has no screws"); return errors; }

            for (int i = 0; i < L.Holes.Length; i++)
            {
                Pt h = L.Holes[i];
                if (h.X < -MaxCoordinate || h.X > MaxCoordinate || h.Y < -MaxCoordinate || h.Y > MaxCoordinate)
                    errors.Add("Hole " + i + " is too far from the centre");
                for (int j = i + 1; j < L.Holes.Length; j++)
                    if (h.Near(L.Holes[j], 700)) errors.Add("Holes " + i + " and " + j + " are too close together");
            }

            var used = new HashSet<int>();
            for (int i = 0; i < L.Screws.Length; i++)
            {
                int h = L.Screws[i].Hole;
                if (h < 0 || h >= L.Holes.Length) { errors.Add("Screw " + i + " is in hole " + h + " which does not exist"); continue; }
                if (!used.Add(h)) errors.Add("Two screws are in hole " + h);
                if (L.Screws[i].Kind != "normal") errors.Add("Screw " + i + " has kind '" + L.Screws[i].Kind + "' which is not supported yet");
            }
            if (L.Screws.Length >= L.Holes.Length) errors.Add("There must be at least one empty hole");

            for (int i = 0; i < L.Planks.Length; i++)
            {
                PlankDef p = L.Planks[i];
                if (p.Layer < 0 || p.Layer > 5) errors.Add("Plank " + i + " has layer " + p.Layer + " (allowed 0 to 5)");
                if (p.Tone < 0 || p.Tone > 5) errors.Add("Plank " + i + " has tone " + p.Tone + " (allowed 0 to 5)");
                foreach (Pt h in p.Holes)
                {
                    bool onPlank = false;
                    foreach (Seg s in p.Segments) if (Geometry.PointNearSegment(h, s, 60)) onPlank = true;
                    if (!onPlank) errors.Add("Plank " + i + " has a hole at " + h + " that is not on its centre line");
                }
                for (int j = i + 1; j < L.Planks.Length; j++)
                {
                    PlankDef q = L.Planks[j];
                    if (q.Layer != p.Layer) continue;
                    bool touch = false;
                    foreach (Seg a in p.Segments) foreach (Seg b in q.Segments) if (Geometry.SegmentsNear(a, b, Rules.PlankContact)) touch = true;
                    if (touch) errors.Add("Planks " + i + " and " + j + " overlap on layer " + p.Layer);
                }
            }
            if (errors.Count > 0) return errors;

            PuzzleState s0;
            try { s0 = PuzzleState.FromLevel(L); }
            catch (Exception e) { errors.Add(e.Message); return errors; }

            // A screw may only sit under planks that it actually holds.
            for (int sc = 0; sc < L.Screws.Length; sc++)
            {
                Pt p = L.Holes[L.Screws[sc].Hole];
                for (int i = 0; i < L.Planks.Length; i++)
                {
                    if (s0.PlankNear(i, p, Rules.BlockRadius) && !s0.PlankHasHoleAt(i, p))
                        errors.Add("Screw " + sc + " is under (or touching) plank " + i + " without going through a hole in it");
                }
            }

            // The start position must be at rest: no plank may fall or swing before the first move.
            for (int i = 0; i < L.Planks.Length; i++)
            {
                int only;
                if (s0.PinCount(i, out only) == 0) errors.Add("Plank " + i + " is not held by any screw");
            }
            if (errors.Count > 0) return errors;
            string before = s0.Key();
            var r = new MoveResult();
            s0.Settle(r);
            if (s0.Key() != before) errors.Add("A plank moves before the first move (planks with one screw must already hang at rest)");
            return errors;
        }
    }

    public static class Difficulty
    {
        /// <summary>
        /// 1 (very easy) to 10 (very hard). Combines the fewest moves needed, how many positions
        /// are dead ends, how few good first moves there are, and plank/layer counts.
        /// </summary>
        public static double Rate(LevelDef L, SolveResult r)
        {
            if (!r.Solvable) return 10;
            double moves = r.Path.Count;
            double dead = r.Exhaustive ? r.DeadEndShare : 0.5;
            double goodFirst = r.FirstMoveChoices > 0 && r.GoodFirstMoves >= 0 ? r.GoodFirstMoves / (double)r.FirstMoveChoices : 1;
            double d = 1 + 0.45 * Math.Max(0, moves - 2) + 4.0 * dead + 1.5 * (1 - goodFirst) + 0.25 * L.MaxLayer;
            if (d < 1) d = 1;
            if (d > 10) d = 10;
            return d;
        }
    }

    public static class Scoring
    {
        /// <summary>Default star limits from the fewest moves needed (generous: this is a relaxing game).</summary>
        public static void DefaultStarLimits(int optimalMoves, out int three, out int two)
        {
            three = optimalMoves + 1 + optimalMoves / 4;
            two = optimalMoves * 2 + 2;
        }

        public static int StarsForMoves(LevelDef L, int movesUsed)
        {
            int three = L.ThreeStarMoves, two = L.TwoStarMoves;
            if (three <= 0 || two <= 0)
            {
                int opt = L.Solution != null ? L.Solution.Moves : movesUsed;
                DefaultStarLimits(opt, out three, out two);
            }
            if (movesUsed <= three) return 3;
            if (movesUsed <= two) return 2;
            return 1;
        }

        /// <summary>Challenge levels: stars from the time left.</summary>
        public static int StarsForTime(double secondsLeft, double limit)
        {
            if (limit <= 0) return 3;
            double f = secondsLeft / limit;
            if (f >= 0.45) return 3;
            if (f >= 0.2) return 2;
            return 1;
        }

        public static int CoinsFor(LevelDef L, int stars, bool firstClear)
        {
            int c = 5 + 5 * stars;
            if (L.Challenge) c += 15;
            if (!firstClear) c = Math.Max(2, c / 4);
            return c;
        }

        public static int WoodFor(LevelDef L, int stars, bool firstClear)
        {
            int w = 8 + 2 * L.Chapter + 2 * stars;
            if (L.Challenge) w += 10;
            if (!firstClear) w = Math.Max(2, w / 4);
            return w;
        }

        /// <summary>Time limit for a Challenge level: generous thinking time per move.</summary>
        public static int DefaultTimeLimit(int optimalMoves, int planks)
        {
            int t = 25 + optimalMoves * 6 + planks * 3;
            return ((t + 4) / 5) * 5;
        }
    }

    public static class Progress
    {
        /// <summary>The level the Level Complete window's "Next" opens after winning <paramref name="wonId"/>: the one after it,
        /// or 0 after the last level (go Home). Not the furthest unlocked level: after replaying level 3 the player goes on
        /// to level 4 (test round 4: a replay of level 1 jumped to level 20). Winning a level always unlocks the next one.</summary>
        public static int NextAfterWin(int wonId, int levelCount)
        {
            if (levelCount <= 0 || wonId >= levelCount) return 0;
            return Math.Max(1, wonId + 1);
        }
    }
}
