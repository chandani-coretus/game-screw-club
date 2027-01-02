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
                ScrewDef sd = L.Screws[i];
                if (sd.Kind != "normal" && sd.Kind != "locked" && sd.Kind != "rusty")
                    errors.Add("Screw " + i + " has kind '" + sd.Kind + "' (allowed: normal, locked, rusty)");
                if (sd.IsLocked && (sd.KeyPlank < 0 || sd.KeyPlank >= L.Planks.Length))
                    errors.Add("Locked screw " + i + " needs \"key\": the number of the plank that carries its key");
                if (!sd.IsLocked && sd.KeyPlank >= 0) errors.Add("Screw " + i + " has a key but is not locked");
            }
            // Phase 4 keys: at most one key per plank (the key is drawn on the plank), and a locked screw may not hold the
            // plank that carries its own key (that plank could then never fall without a booster).
            var keyPlanks = new HashSet<int>();
            for (int i = 0; i < L.Screws.Length; i++)
            {
                ScrewDef sd = L.Screws[i];
                if (!sd.IsLocked || sd.KeyPlank < 0 || sd.KeyPlank >= L.Planks.Length) continue;
                if (!keyPlanks.Add(sd.KeyPlank)) errors.Add("Plank " + sd.KeyPlank + " carries more than one key");
                if (sd.Hole >= 0 && sd.Hole < L.Holes.Length)
                    foreach (Pt h in L.Planks[sd.KeyPlank].Holes)
                        if (h.Near(L.Holes[sd.Hole], Rules.AlignTolerance)) errors.Add("Locked screw " + i + " holds the plank that carries its own key");
            }
            // Phase 4 chains: two different planks, each pair once, a plank in at most one chain (one chain per plank keeps
            // the board readable).
            var chained = new HashSet<int>();
            foreach (int[] c in L.Chains)
            {
                if (c == null || c.Length != 2 || c[0] == c[1] || c[0] < 0 || c[1] < 0 || c[0] >= L.Planks.Length || c[1] >= L.Planks.Length)
                {
                    errors.Add("A chain must join two different planks that exist");
                    continue;
                }
                if (!chained.Add(c[0]) || !chained.Add(c[1])) errors.Add("A plank may be in one chain only (chain " + c[0] + "-" + c[1] + ")");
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

        /// <summary>Hard levels (every 10th) pay 2.5 times the coins and logs (draft economy, Phase 1 review page).</summary>
        public static int HardBonus(int amount) { return (amount * 5 + 1) / 2; }

        /// <summary>10 / 15 / 20 coins for 1 / 2 / 3 stars; hard levels 25 / 38 / 50. A replay pays a quarter, at least 2.</summary>
        public static int CoinsFor(LevelDef L, int stars, bool firstClear)
        {
            int c = 5 + 5 * stars;
            if (L.Hard) c = HardBonus(c);
            if (!firstClear) c = Math.Max(2, c / 4);
            return c;
        }

        /// <summary>Logs: 8 + 2 per chapter + 2 per star (chapter 1, 3 stars: 16); hard levels 2.5 times. A replay pays a quarter, at least 2.</summary>
        public static int WoodFor(LevelDef L, int stars, bool firstClear)
        {
            int w = 8 + 2 * L.Chapter + 2 * stars;
            if (L.Hard) w = HardBonus(w);
            if (!firstClear) w = Math.Max(2, w / 4);
            return w;
        }

        /// <summary>
        /// Win streak bonus in coins: +5 for the 2nd new level won in a row, +10 from the 3rd on.
        /// Only first wins of a level count (a replay neither adds to the streak nor pays it, so it cannot be farmed);
        /// restarting a level not yet won (also from the No Moves Left window) or leaving it ends the streak.
        /// </summary>
        public static int StreakBonus(int streak)
        {
            if (streak >= 3) return 10;
            if (streak == 2) return 5;
            return 0;
        }
    }

    /// <summary>
    /// Colour-blind check of plank colours (Phase 2, from test round 4's R4-3). Tones: 0 natural, 1 red, 2 blue, 3 green, 4 purple, 5 yellow.
    /// Blue/purple and natural/green look alike to many colour-blind players. Because planks swing and end up touching
    /// planks they started away from, a level never uses both tones of such a pair, and planks that lie on each other
    /// never share a tone.
    /// </summary>
    public static class PlankColours
    {
        public static bool LookAlike(int a, int b)
        {
            if (a == b) return true;
            int lo = Math.Min(a, b), hi = Math.Max(a, b);
            return (lo == 2 && hi == 4) || (lo == 0 && hi == 3);
        }

        /// <summary>The other tone of a look-alike pair, or -1 (red and yellow have none).</summary>
        public static int Twin(int tone)
        {
            switch (tone) { case 0: return 3; case 3: return 0; case 2: return 4; case 4: return 2; default: return -1; }
        }

        /// <summary>Do the two planks overlap (their bodies cover each other) where the level starts?</summary>
        public static bool Overlap(PlankDef p, PlankDef q)
        {
            foreach (Seg a in p.Segments) foreach (Seg b in q.Segments) if (Geometry.SegmentsNear(a, b, Rules.PlankContact)) return true;
            return false;
        }

        /// <summary>Problems in the level's colours. Empty list = every plank is easy to tell from the planks it can touch.</summary>
        public static List<string> Problems(LevelDef L)
        {
            var errors = new List<string>();
            for (int i = 0; i < L.Planks.Length; i++)
                for (int j = i + 1; j < L.Planks.Length; j++)
                {
                    PlankDef p = L.Planks[i], q = L.Planks[j];
                    if (Twin(p.Tone) == q.Tone)
                    {
                        errors.Add("planks " + i + " and " + j + " use look-alike colours (tones " + p.Tone + " and " + q.Tone + ")");
                        continue;
                    }
                    if (p.Layer == q.Layer || p.Tone != q.Tone || !Overlap(p, q)) continue;
                    errors.Add("planks " + i + " and " + j + " lie on each other with the same colour (tone " + p.Tone + ")");
                }
            return errors;
        }

        /// <summary>
        /// Changes as few plank colours as possible so that Problems(L) is empty (colours are look only: the puzzle stays
        /// the same); among those, the one with the most different colours. Returns the number of planks changed, or -1
        /// if no colouring was found.
        /// </summary>
        public static int Fix(LevelDef L)
        {
            if (Problems(L).Count == 0) return 0;
            int n = L.Planks.Length;
            int[] old = new int[n];
            for (int i = 0; i < n; i++) old[i] = L.Planks[i].Tone;
            int bestScore = int.MaxValue;
            int[] bestTones = null, cur = new int[n];
            Search(L, 0, cur, old, 0, ref bestScore, ref bestTones); // levels have at most 8 planks: a full search is quick
            if (bestTones == null) return -1;
            int changed = 0;
            for (int i = 0; i < n; i++) { if (bestTones[i] != old[i]) changed++; L.Planks[i].Tone = bestTones[i]; }
            return changed;
        }

        // score = 100 per changed plank + 1 per repeated colour
        private static void Search(LevelDef L, int i, int[] cur, int[] old, int changes, ref int bestScore, ref int[] bestTones)
        {
            if (changes * 100 >= bestScore) return;
            int n = L.Planks.Length;
            if (i == n)
            {
                var used = new HashSet<int>(cur);
                int score = changes * 100 + (n - used.Count);
                if (score < bestScore) { bestScore = score; bestTones = (int[])cur.Clone(); }
                return;
            }
            for (int k = 0; k < 6; k++)
            {
                int tone = k == 0 ? old[i] : (k <= old[i] ? k - 1 : k); // the plank's own tone first
                bool ok = true;
                for (int j = 0; j < i && ok; j++)
                {
                    if (Twin(tone) == cur[j]) ok = false;
                    else if (tone == cur[j] && L.Planks[i].Layer != L.Planks[j].Layer && Overlap(L.Planks[i], L.Planks[j])) ok = false;
                }
                if (!ok) continue;
                cur[i] = tone;
                Search(L, i + 1, cur, old, changes + (tone == old[i] ? 0 : 1), ref bestScore, ref bestTones);
            }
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

        /// <summary>
        /// The level the Play button and the Level Map should treat as current: <paramref name="nextLevel"/>, moved on past
        /// levels that are already won. Needed when new levels arrive: on the last level the Play button stays on it, so a
        /// Phase 1 player who won level 20 (of 20) still has next level 20, and with levels 21-30 it must become 21.
        /// Never moves back and never past the last level.
        /// </summary>
        public static int CatchUp(int nextLevel, int[] stars, int levelCount)
        {
            int n = Math.Max(1, nextLevel);
            if (stars == null) return n;
            while (n < levelCount && n - 1 < stars.Length && stars[n - 1] > 0) n++;
            return n;
        }
    }
}
