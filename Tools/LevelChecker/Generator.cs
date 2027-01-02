// Screw Club - level generator (development tool only; the game never generates levels).
// Builds many random candidate boards, keeps only valid, solvable, non-repetitive ones,
// and picks the candidate closest to the planned difficulty for each level number.
// The chosen levels are then reviewed by hand (previews) and checked by "LevelChecker check".
//
//   LevelChecker generate <levelsDir> <fromId> <toId> [--seed N] [--keep 1,2,3,12] [--threads 4] [--seconds S]
//
// --keep: level numbers in the range that are hand-made and must not be replaced (tutorial, showcase).
// --threads: how many levels are searched at the same time (each search can use a few hundred MB).
// --seconds: search time per level instead of the planned one (for quick trials).

using System;
using System.Collections.Generic;
using System.IO;
using ScrewClub.Core;

namespace ScrewClub.Tools
{
    public static class Generator
    {
        public sealed class Spec
        {
            public int Id;
            public double TargetDifficulty;
            public int MinPlanks, MaxPlanks;
            public int Layers;
            public int GridW, GridH;
            public int MinMoves, MaxMoves;
            public int ExtraHolesMin, ExtraHolesMax;
            public int MaxFreeHoles = 3;        // empty holes at the start (fewer = harder and far fewer positions to search)
            public double PThreeScrews;         // chance that a plank is held by 3 screws instead of 2 (more moves, same planks)
            public double MinDeadEnds;          // hard levels must have some positions that can no longer be won
            public double PL, PTriangle, PRing; // chance of each non-straight plank shape
            public int QuickStates = 8000;      // search budget of the first (shortest solution) pass
            public int FullStates = 120000;     // search budget of the full analysis (dead ends, good first moves)
            public int Candidates = 1500;
            public int SecondsBudget = 150;
            // Phase 4 pieces (how many of each in a level)
            public int LocksMin, LocksMax, RustyMin, RustyMax, ChainsMin, ChainsMax;
            public int MinKinds;                // chapter 10: at least this many different kinds of special piece
            public string Tip = "";             // shown when the level starts (the first level of each new piece)
        }

        public sealed class Candidate
        {
            public LevelDef Level;
            public SolveResult Result;
            public double Difficulty;
            public double Score;
            public string Sig, Mirror;
        }

        // Planned difficulty for chapter 1 (Phase 2): harder from level 3 on, every 10th level is a hard level
        // and the level after it is easier. Levels 1-3 (tutorial) and 12 (showcase) are hand-made.
        private static readonly Dictionary<int, double> Plan = new Dictionary<int, double>
        {
            { 4, 2.8 }, { 5, 3.1 }, { 6, 3.5 }, { 7, 3.3 }, { 8, 3.9 }, { 9, 4.3 }, { 10, 5.6 },
            { 11, 3.6 }, { 12, 5.1 }, { 13, 4.6 }, { 14, 4.3 }, { 15, 5.0 }, { 16, 5.3 }, { 17, 4.9 }, { 18, 5.6 }, { 19, 5.9 }, { 20, 6.9 },
            { 21, 4.8 }, { 22, 5.6 }, { 23, 6.0 }, { 24, 5.5 }, { 25, 6.2 }, { 26, 6.5 }, { 27, 6.0 }, { 28, 6.8 }, { 29, 7.2 }, { 30, 8.0 }
        };

        /// <summary>
        /// Phase 4 plan for levels 31-300 (chapters 2-10). Each chapter slowly gets harder, with a hard level every 10th and
        /// an easier level after it; later chapters start a little harder. The first two levels of a chapter that brings a new
        /// piece are easy, so the player meets the piece on a small board.
        /// Chapter 2 Pine Hollow: more L, triangle and ring planks. 3 Lock and Key: locked screws. 4 Sawmill Steps: more
        /// layers and round/triangle planks (an odd lock). 5 Rusty Ridge: rusty screws. 6 Chain Bridge: chained planks.
        /// 7 Maple Grove: locks + rust. 8 Timber Falls: locks + chains. 9 Knot Garden: rust + chains. 10 Master Bench: all.
        /// </summary>
        public static double Phase4Target(int id)
        {
            int c = (id - 1) / 30 + 1, i = (id - 1) % 30 + 1;
            double t = 4.6 + 0.2 * (c - 2) + 0.075 * (i - 1);
            if (i % 10 == 0) t += 1.3;
            else if (i % 10 == 1 && i > 1) t -= 0.9;
            bool newPiece = c == 3 || c == 5 || c == 6;
            if (newPiece && i <= 3) t = Math.Min(t, 3.4 + 0.4 * (i - 1));
            return Math.Min(8.6, t);
        }

        private static Spec Phase4Spec(int id)
        {
            var s = new Spec();
            s.Id = id;
            int c = (id - 1) / 30 + 1, i = (id - 1) % 30 + 1;
            bool hard = id % 10 == 0;
            s.TargetDifficulty = Phase4Target(id);
            double center = (s.TargetDifficulty - 3) / 0.45 + 2;
            s.MinMoves = Math.Max(4, (int)Math.Floor(center - 4));
            s.MaxMoves = (int)Math.Ceiling(center + 4);
            s.MinPlanks = 4; s.MaxPlanks = 6; s.Layers = 3; s.GridW = 6; s.GridH = 8;
            s.PL = 0.2; s.PTriangle = 0.07; s.PRing = 0.07; s.PThreeScrews = 0.25;
            s.MaxFreeHoles = 2; s.ExtraHolesMin = 0; s.ExtraHolesMax = 1;
            s.QuickStates = 12000; s.FullStates = 150000; s.Candidates = 6000; s.SecondsBudget = 80;
            if (s.TargetDifficulty >= 6.5) { s.MinPlanks = 5; s.MaxPlanks = 7; }
            if (s.TargetDifficulty < 4.5) { s.MinPlanks = 3; s.MaxPlanks = 5; s.GridW = 5; s.GridH = 7; }
            if (hard) { s.GridW = 7; s.GridH = 9; s.MinDeadEnds = 0.04; s.PThreeScrews = 0.4; s.QuickStates = 40000; s.FullStates = 250000; s.Candidates = 40000; s.SecondsBudget = 300; }
            switch (c)
            {
                case 2: s.PL = 0.32; s.PTriangle = 0.12; s.PRing = 0.1; break;
                case 3: s.LocksMin = 1; s.LocksMax = i <= 10 ? 1 : 2; break;
                case 4: s.Layers = 4; s.PTriangle = 0.15; s.PRing = 0.13; s.LocksMax = i % 3 == 0 ? 1 : 0; break;
                case 5: s.RustyMin = 1; s.RustyMax = i <= 10 ? 1 : i <= 20 ? 2 : 3; break;
                case 6: s.ChainsMin = 1; s.ChainsMax = i <= 15 ? 1 : 2; break;
                case 7: s.LocksMin = 1; s.LocksMax = 1; s.RustyMin = 1; s.RustyMax = 2; break;
                case 8: s.LocksMin = 1; s.LocksMax = 1; s.ChainsMin = 1; s.ChainsMax = i <= 15 ? 1 : 2; break;
                case 9: s.RustyMin = 1; s.RustyMax = 2; s.ChainsMin = 1; s.ChainsMax = 1; break;
                default: s.Layers = 4; s.LocksMax = 2; s.RustyMax = 2; s.ChainsMax = 2; s.MinKinds = i <= 10 ? 2 : 3; break;
            }
            if (c >= 3 && i <= 3 && (c == 3 || c == 5 || c == 6))
            {
                s.LocksMax = Math.Min(s.LocksMax, s.LocksMin); s.RustyMax = Math.Min(s.RustyMax, s.RustyMin); s.ChainsMax = Math.Min(s.ChainsMax, s.ChainsMin);
            }
            if (id == 61) s.Tip = "Locked screw! Drop the plank with the key to open it";
            if (id == 121) s.Tip = "Rusty screw! Tap it once to loosen it, then move it";
            if (id == 151) s.Tip = "Chained planks fall together: free both of them";
            return s;
        }

        public static Spec SpecFor(int id)
        {
            if (id > 30) return Phase4Spec(id);
            var s = new Spec();
            s.Id = id;
            double t;
            s.TargetDifficulty = Plan.TryGetValue(id, out t) ? t : 3;
            s.ExtraHolesMin = 1; s.ExtraHolesMax = 2;
            if (id <= 6) { s.MinPlanks = 3; s.MaxPlanks = 4; s.Layers = 2; s.GridW = 5; s.GridH = 6; s.MinMoves = 4; s.MaxMoves = 8; }
            else if (id <= 9) { s.MinPlanks = 4; s.MaxPlanks = 5; s.Layers = 3; s.GridW = 5; s.GridH = 7; s.MinMoves = 5; s.MaxMoves = 10; }
            else if (id == 10) { s.MinPlanks = 4; s.MaxPlanks = 6; s.Layers = 3; s.GridW = 6; s.GridH = 7; s.MinMoves = 8; s.MaxMoves = 13; s.MinDeadEnds = 0.05; s.PL = 0.15; s.PThreeScrews = 0.2; }
            else if (id == 11) { s.MinPlanks = 4; s.MaxPlanks = 5; s.Layers = 3; s.GridW = 5; s.GridH = 7; s.MinMoves = 5; s.MaxMoves = 9; }
            else if (id <= 19) { s.MinPlanks = 4; s.MaxPlanks = 6; s.Layers = 3; s.GridW = 6; s.GridH = 8; s.MinMoves = 7; s.MaxMoves = 12; s.PL = 0.2; s.PTriangle = id >= 16 ? 0.06 : 0; s.PThreeScrews = 0.15; }
            else if (id == 20) { s.MinPlanks = 5; s.MaxPlanks = 7; s.Layers = 3; s.GridW = 6; s.GridH = 8; s.MinMoves = 9; s.MaxMoves = 14; s.MinDeadEnds = 0.06; s.PL = 0.2; s.PTriangle = 0.08; s.PThreeScrews = 0.25; }
            else if (id == 21) { s.MinPlanks = 4; s.MaxPlanks = 6; s.Layers = 3; s.GridW = 6; s.GridH = 8; s.MinMoves = 6; s.MaxMoves = 10; s.PL = 0.2; s.PRing = 0.1; }
            else if (id <= 29) { s.MinPlanks = 5; s.MaxPlanks = 7; s.Layers = id >= 25 ? 4 : 3; s.GridW = 6; s.GridH = 8; s.MinMoves = 8; s.MaxMoves = 14; s.PL = 0.2; s.PTriangle = 0.07; s.PRing = 0.07; s.PThreeScrews = 0.25; }
            else { s.MinPlanks = 5; s.MaxPlanks = 7; s.Layers = 4; s.GridW = 7; s.GridH = 9; s.MinMoves = 12; s.MaxMoves = 18; s.MinDeadEnds = 0.04; s.PL = 0.2; s.PTriangle = 0.07; s.PRing = 0.07; s.PThreeScrews = 0.45; }
            if (id >= 13) { s.MaxFreeHoles = 2; s.ExtraHolesMin = 0; s.ExtraHolesMax = 1; }
            if (id >= 10) { s.QuickStates = 12000; s.FullStates = 150000; s.Candidates = 6000; s.SecondsBudget = 300; }
            if (id % 10 == 0) { s.QuickStates = 25000; s.FullStates = 250000; s.SecondsBudget = 600; s.Candidates = 20000; }
            if (id == 30) { s.QuickStates = 35000; s.FullStates = 300000; } // the chapter's final and hardest level
            return s;
        }

        public static int Run(string[] args)
        {
            string dir = args[1];
            int from = int.Parse(args[2]), to = int.Parse(args[3]);
            int seed = 1234, threads = 4, seconds = 0;
            var keep = new HashSet<int>();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == "--seed") seed = int.Parse(args[i + 1]);
                if (args[i] == "--threads") threads = Math.Max(1, int.Parse(args[i + 1]));
                if (args[i] == "--seconds") seconds = int.Parse(args[i + 1]);
                if (args[i] == "--keep") foreach (string k in args[i + 1].Split(',')) keep.Add(int.Parse(k));
            }

            // Existing layouts (handmade levels and others already in the folder) must not be repeated, nor their names.
            var taken = new HashSet<string>();
            var takenNames = new HashSet<string>();
            foreach (string f in Directory.GetFiles(dir, "level_*.json"))
            {
                try
                {
                    LevelDef e = LevelDef.FromJson(File.ReadAllText(f));
                    if (e.Id >= from && e.Id <= to && !keep.Contains(e.Id)) continue;
                    takenNames.Add(e.Name);
                    taken.Add(Program.Signature(e, false));
                    taken.Add(Program.Signature(e, true));
                }
                catch (Exception) { }
            }

            // Search the levels in parallel; each keeps its best few candidates.
            var ids = new List<int>();
            for (int id = from; id <= to; id++) if (!keep.Contains(id)) ids.Add(id);
            var found = new List<Candidate>[ids.Count];
            var stats = new string[ids.Count];
            var po = new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = threads };
            System.Threading.Tasks.Parallel.For(0, ids.Count, po, delegate (int n)
            {
                int id = ids[n];
                Spec spec = SpecFor(id);
                if (seconds > 0) spec.SecondsBudget = seconds;
                found[n] = Search(spec, new Random(seed * 7919 + id * 104729), taken, out stats[n]);
                Console.WriteLine("searched level " + id + " " + stats[n]);
            });

            // Pick in order, never reusing a layout.
            for (int n = 0; n < ids.Count; n++)
            {
                int id = ids[n];
                Candidate pick = null;
                foreach (Candidate c in found[n])
                {
                    if (taken.Contains(c.Sig) || taken.Contains(c.Mirror)) continue;
                    pick = c;
                    break;
                }
                if (pick == null) { Console.WriteLine("level " + id + ": no candidate found " + stats[n]); continue; }
                taken.Add(pick.Sig);
                taken.Add(pick.Mirror);
                LevelDef best = pick.Level;
                best.Source = id > 30 ? "generated (seed " + seed + "), Phase 4" : "generated (seed " + seed + "), reviewed";
                if (id > 30)
                {
                    best.Name = NameFor(id, takenNames);
                    best.Tip = SpecFor(id).Tip;
                }
                string file = Path.Combine(dir, "level_" + id.ToString("000") + ".json");
                File.WriteAllText(file, best.ToJson().Replace("\r\n", "\n"));
                Console.WriteLine(string.Format("level {0}: planks={1} ({11}) layers={2} moves={3} states={4} dead={5:0%} goodFirst={6}/{7} diff={8:0.0} (target {9:0.0}) {10}",
                    id, best.Planks.Length, best.MaxLayer + 1, pick.Result.Path.Count, pick.Result.States, pick.Result.DeadEndShare,
                    pick.Result.GoodFirstMoves, pick.Result.FirstMoveChoices, pick.Difficulty, SpecFor(id).TargetDifficulty, stats[n], Program.ShapeList(best)));
            }
            return 0;
        }

        private static List<Candidate> Search(Spec spec, Random rng, HashSet<string> taken, out string stats)
        {
            var list = new List<Candidate>();
            var started = DateTime.UtcNow;
            int built = 0, valid = 0, quick = 0, analysed = 0, capped = 0, tooShort = 0, tooLong = 0, weak = 0;
            for (int c = 0; c < spec.Candidates; c++)
            {
                if ((DateTime.UtcNow - started).TotalSeconds > spec.SecondsBudget) break;
                LevelDef L = Build(spec, rng);
                if (L == null) continue;
                if (!Decorate(L, spec, rng)) continue;
                built++;
                if (LevelValidator.Validate(L).Count > 0 || PlankColours.Problems(L).Count > 0) continue;
                valid++;
                string sig = Program.Signature(L, false), mir = Program.Signature(L, true);
                lock (taken) { if (taken.Contains(sig) || taken.Contains(mir)) continue; }

                // Cheap first pass: shortest solution only, small search budget.
                SolveResult q = Solver.Solve(PuzzleState.FromLevel(L), spec.QuickStates, false);
                if (!q.Solvable) { if (q.HitLimit) capped++; continue; }
                int moves = q.Path.Count;
                if (moves < spec.MinMoves || moves > spec.MaxMoves) { if (moves < spec.MinMoves) tooShort++; else tooLong++; continue; }
                quick++;

                // Full analysis (dead ends, good first moves) for the promising ones.
                SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), spec.FullStates, true);
                if (!r.Solvable || !r.Exhaustive) continue;
                analysed++;
                if (IsWeak(L, r) || r.DeadEndShare < spec.MinDeadEnds || !SpecialsMatter(L, r.Path)) { weak++; continue; }
                var cand = new Candidate();
                cand.Level = L; cand.Result = r; cand.Sig = sig; cand.Mirror = mir;
                cand.Difficulty = Difficulty.Rate(L, r);
                cand.Score = Math.Abs(cand.Difficulty - spec.TargetDifficulty) - 0.15 * Variety(L);
                list.Add(cand);
                // plenty of good candidates: stop early to save time
                if (list.Count >= 40)
                {
                    int close = 0;
                    foreach (Candidate k in list) if (Math.Abs(k.Difficulty - spec.TargetDifficulty) < 0.25) close++;
                    if (close >= 6) break;
                }
            }
            list.Sort(delegate (Candidate a, Candidate b) { return a.Score.CompareTo(b.Score); });
            if (list.Count > 8) list.RemoveRange(8, list.Count - 8);
            stats = "(built " + built + ", valid " + valid + ", too big " + capped + ", too short " + tooShort + ", too long " + tooLong +
                    ", in move range " + quick + ", analysed " + analysed + ", weak " + weak + ", kept " + list.Count +
                    ", " + (int)(DateTime.UtcNow - started).TotalSeconds + " s)";
            return list;
        }

        /// <summary>0..3.5: rewards a mix of plank directions, lengths, shapes and layers.</summary>
        private static double Variety(LevelDef L)
        {
            var dirs = new HashSet<string>();
            var lens = new HashSet<long>();
            var kinds = new HashSet<string>();
            foreach (PlankDef p in L.Planks)
            {
                kinds.Add(p.Kind);
                long dx = p.Path[1].X - p.Path[0].X, dy = p.Path[1].Y - p.Path[0].Y;
                dirs.Add((dx == 0 ? "v" : dy == 0 ? "h" : "d"));
                lens.Add(Math.Max(Math.Abs(dx), Math.Abs(dy)));
            }
            return Math.Min(3.5, (dirs.Count - 1) * 0.8 + (lens.Count - 1) * 0.4 + L.MaxLayer * 0.3 + (kinds.Count - 1) * 0.5);
        }

        /// <summary>Rejects boring results: planks that can be removed one after the other without any thought.</summary>
        private static bool IsWeak(LevelDef L, SolveResult r)
        {
            if (r.FirstMoveChoices <= 1) return true;                       // only one thing to do
            if (r.GoodFirstMoves == r.FirstMoveChoices && r.DeadEndShare < 0.02 && L.Planks.Length >= 4) return true; // no wrong moves at all
            // Some planks must interact: at least one hole must start covered by a plank, or one screw must hold two planks.
            PuzzleState s = PuzzleState.FromLevel(L);
            int blocked = 0;
            for (int h = 0; h < s.Holes.Length; h++) if (s.ScrewAt(h) < 0 && !s.IsHoleUsable(h)) blocked++;
            bool stacked = false;
            for (int sc = 0; sc < s.ScrewHole.Length; sc++)
            {
                int n = 0;
                for (int p = 0; p < L.Planks.Length; p++) if (s.IsPinnedBy(p, s.ScrewHole[sc])) n++;
                if (n >= 2) stacked = true;
            }
            return blocked == 0 && !stacked;
        }

        private static readonly int[][] Dirs =
        {
            new[] { 1, 0 }, new[] { 0, 1 }, new[] { 1, 1 }, new[] { 1, -1 }
        };

        private static readonly int[][] Axis = { new[] { 1, 0 }, new[] { 0, 1 }, new[] { -1, 0 }, new[] { 0, -1 } };

        /// <summary>One random plank: a straight bar, an L (two straight arms), a filled triangle with sides of about
        /// 2 (every point inside is close enough to an edge that a hole there counts as covered, just as it looks) or a
        /// round ring of radius 1 with 3 holes on its compass points.</summary>
        private static PlankDef RandomPlank(Spec spec, Random rng)
        {
            var p = new PlankDef();
            p.Material = "wood";
            double roll = rng.NextDouble();
            var holes = new List<Pt>();
            if (roll < spec.PRing)
            {
                int cx = rng.Next(1, spec.GridW - 1), cy = rng.Next(1, spec.GridH - 1);
                p.Kind = "ring"; p.Closed = true;
                var path = new Pt[12];
                for (int k = 0; k < 12; k++)
                {
                    double a = k * Math.PI / 6;
                    path[k] = new Pt(cx * 1000L + (long)Math.Round(Math.Cos(a) * 1000), cy * 1000L + (long)Math.Round(Math.Sin(a) * 1000));
                }
                p.Path = path;
                int skip = rng.Next(4);
                for (int k = 0; k < 4; k++) if (k != skip) holes.Add(path[k * 3]);
            }
            else if (roll < spec.PRing + spec.PTriangle)
            {
                int x = rng.Next(0, spec.GridW), y = rng.Next(0, spec.GridH);
                int[] a = Axis[rng.Next(4)];           // direction of the base
                int[] up = new[] { -a[1], a[0] };      // towards the apex
                Pt b0 = G(x, y), b1 = G(x + 2 * a[0], y + 2 * a[1]), apex = G(x + a[0] + 2 * up[0], y + a[1] + 2 * up[1]);
                p.Kind = "triangle"; p.Closed = true;
                p.Path = new[] { b0, b1, apex };
                holes.Add(b0); holes.Add(b1); holes.Add(apex);
            }
            else if (roll < spec.PRing + spec.PTriangle + spec.PL)
            {
                int x = rng.Next(0, spec.GridW), y = rng.Next(0, spec.GridH);
                int[] a1 = Axis[rng.Next(4)];
                int[] a2 = rng.Next(2) == 0 ? new[] { -a1[1], a1[0] } : new[] { a1[1], -a1[0] };
                int l1 = rng.Next(2, 4), l2 = rng.Next(1, 3);
                Pt end1 = G(x + a1[0] * l1, y + a1[1] * l1), corner = G(x, y), end2 = G(x + a2[0] * l2, y + a2[1] * l2);
                p.Kind = "L";
                p.Path = new[] { end1, corner, end2 };
                holes.Add(end1);
                for (int k = l1 - 1; k >= 1; k--) if (rng.NextDouble() < 0.25) holes.Add(G(x + a1[0] * k, y + a1[1] * k));
                if (rng.NextDouble() < 0.7) holes.Add(corner);
                for (int k = 1; k < l2; k++) if (rng.NextDouble() < 0.25) holes.Add(G(x + a2[0] * k, y + a2[1] * k));
                holes.Add(end2);
            }
            else
            {
                int[] d = Dirs[rng.Next(Dirs.Length)];
                bool diag = d[0] != 0 && d[1] != 0;
                int len = diag ? rng.Next(2, 4) : rng.Next(2, 5);
                int x0 = rng.Next(0, spec.GridW), y0 = rng.Next(0, spec.GridH);
                int x1 = x0 + d[0] * len, y1 = y0 + d[1] * len;
                p.Kind = "bar";
                p.Path = new[] { G(x0, y0), G(x1, y1) };
                holes.Add(G(x0, y0));
                for (int k = 1; k < len; k++) if (rng.NextDouble() < 0.28) holes.Add(G(x0 + d[0] * k, y0 + d[1] * k));
                holes.Add(G(x1, y1));
            }
            // everything must stay on the grid area
            foreach (Pt q in p.Path)
                if (q.X < -1000 || q.X > (spec.GridW - 1) * 1000L + 1000 || q.Y < -1000 || q.Y > (spec.GridH - 1) * 1000L + 1000) return null;
            foreach (Pt q in holes)
                if (q.X < 0 || q.X > (spec.GridW - 1) * 1000L || q.Y < 0 || q.Y > (spec.GridH - 1) * 1000L) return null;
            p.Holes = holes.ToArray();
            return p;
        }

        private static LevelDef Build(Spec spec, Random rng)
        {
            int nPlanks = rng.Next(spec.MinPlanks, spec.MaxPlanks + 1);
            var planks = new List<PlankDef>();
            int tries = 0;
            while (planks.Count < nPlanks && tries++ < 300)
            {
                PlankDef p = RandomPlank(spec, rng);
                if (p == null) continue;
                p.Index = planks.Count;
                p.Layer = rng.Next(0, Math.Min(spec.Layers, nPlanks));
                p.Build();
                bool clash = false;
                foreach (PlankDef q in planks)
                {
                    if (q.Layer != p.Layer) continue;
                    foreach (Seg a in p.Segments) foreach (Seg b in q.Segments) if (Geometry.SegmentsNear(a, b, Rules.PlankContact)) clash = true;
                }
                if (clash) continue;
                planks.Add(p);
            }
            if (planks.Count < spec.MinPlanks) return null;

            // Wood tones: planks that lie on each other get clearly different tones, also for colour-blind players.
            if (!AssignTones(planks, rng)) return null;

            // Board holes: every plank hole position, plus some extra empty holes.
            var holeList = new List<Pt>();
            Func<Pt, int> holeIndex = delegate (Pt pt)
            {
                for (int i = 0; i < holeList.Count; i++) if (holeList[i].Near(pt, Rules.AlignTolerance)) return i;
                holeList.Add(pt);
                return holeList.Count - 1;
            };
            foreach (PlankDef p in planks) foreach (Pt h in p.Holes) holeIndex(h);
            int extra = rng.Next(spec.ExtraHolesMin, spec.ExtraHolesMax + 1);
            for (int e = 0, t = 0; e < extra && t < 50; t++)
            {
                Pt pt = G(rng.Next(0, spec.GridW), rng.Next(0, spec.GridH));
                bool exists = false;
                foreach (Pt h in holeList) if (h.Near(pt, 700)) exists = true;
                if (exists) continue;
                holeList.Add(pt);
                e++;
            }

            // Screws: each plank gets two screws at spots where every plank there lines up.
            var screwHoles = new HashSet<int>();
            for (int i = 0; i < planks.Count; i++)
            {
                PlankDef p = planks[i];
                var options = new List<int>();
                foreach (Pt h in p.Holes)
                {
                    bool ok = true;
                    foreach (PlankDef q in planks)
                    {
                        bool near = false, aligned = false;
                        foreach (Seg s in q.Segments) if (Geometry.PointNearSegment(h, s, Rules.BlockRadius)) near = true;
                        foreach (Pt qh in q.Holes) if (qh.Near(h, Rules.AlignTolerance)) aligned = true;
                        if (near && !aligned) ok = false;
                    }
                    if (ok) options.Add(holeIndex(h));
                }
                int already = 0;
                foreach (int o in options) if (screwHoles.Contains(o)) already++;
                for (int k = options.Count - 1; k > 0; k--) { int j = rng.Next(k + 1); int sw = options[k]; options[k] = options[j]; options[j] = sw; }
                int want = rng.NextDouble() < spec.PThreeScrews ? 3 : 2;
                foreach (int o in options)
                {
                    if (already >= want) break;
                    if (screwHoles.Add(o)) already++;
                }
                if (already < 2) return null;
            }

            var L = new LevelDef();
            L.Id = spec.Id;
            L.Chapter = (spec.Id - 1) / 30 + 1;
            L.Hard = spec.Id % 10 == 0;
            L.Holes = holeList.ToArray();
            L.Planks = planks.ToArray();
            var screws = new List<int>(screwHoles);
            screws.Sort();
            L.Screws = new ScrewDef[screws.Count];
            for (int i = 0; i < screws.Count; i++) { L.Screws[i] = new ScrewDef(); L.Screws[i].Hole = screws[i]; }
            if (L.Screws.Length >= L.Holes.Length) return null;
            if (L.Holes.Length - L.Screws.Length > spec.MaxFreeHoles) return null; // too many free holes = too easy and too many positions
            Recentre(L);
            return L;
        }

        /// <summary>Gives each plank a tone by the colour-blind rule (PlankColours): never both tones of a look-alike pair
        /// (blue/purple, natural/green) in one level, never the same tone on planks lying on each other. Tries a random order
        /// of tones for each plank. False if no colouring was found.</summary>
        private static bool AssignTones(List<PlankDef> planks, Random rng)
        {
            var used = new int[6];
            for (int i = 0; i < planks.Count; i++)
            {
                var order = new List<int> { 0, 1, 2, 3, 4, 5 };
                for (int k = order.Count - 1; k > 0; k--) { int j = rng.Next(k + 1); int sw = order[k]; order[k] = order[j]; order[j] = sw; }
                order.Sort(delegate (int a, int b) { return used[a].CompareTo(used[b]); }); // least used tones first (stable enough)
                int pick = -1;
                foreach (int tone in order)
                {
                    bool ok = true;
                    for (int j = 0; j < i && ok; j++)
                        if (PlankColours.Twin(tone) == planks[j].Tone ||
                            (tone == planks[j].Tone && planks[j].Layer != planks[i].Layer && PlankColours.Overlap(planks[i], planks[j]))) ok = false;
                    if (ok) { pick = tone; break; }
                }
                if (pick < 0) return false;
                planks[i].Tone = pick;
                used[pick]++;
            }
            return true;
        }

        private static Pt G(int x, int y) { return new Pt(x * 1000L, y * 1000L); }

        // ------------------------------------------------------------------ Phase 4 pieces

        /// <summary>Adds the spec's locks, rusty screws and chains at random. False if they do not fit this board.</summary>
        private static bool Decorate(LevelDef L, Spec spec, Random rng)
        {
            int locks = rng.Next(spec.LocksMin, spec.LocksMax + 1);
            int rusty = rng.Next(spec.RustyMin, spec.RustyMax + 1);
            int chains = rng.Next(spec.ChainsMin, spec.ChainsMax + 1);
            if (spec.MinKinds > 0)
            {
                // chapter 10: make sure enough different pieces appear
                for (int guard = 0; guard < 10 && (locks > 0 ? 1 : 0) + (rusty > 0 ? 1 : 0) + (chains > 0 ? 1 : 0) < spec.MinKinds; guard++)
                {
                    int k = rng.Next(3);
                    if (k == 0 && locks == 0) locks = 1; else if (k == 1 && rusty == 0) rusty = 1; else if (k == 2 && chains == 0) chains = 1;
                }
            }
            if (locks + rusty > L.Screws.Length - 1) return false;
            var order = new List<int>();
            for (int i = 0; i < L.Screws.Length; i++) order.Add(i);
            Shuffle(order, rng);
            var keyPlanks = new HashSet<int>();
            int placed = 0;
            foreach (int sc in order)
            {
                if (placed >= locks) break;
                Pt at = L.Holes[L.Screws[sc].Hole];
                var options = new List<int>();
                for (int p = 0; p < L.Planks.Length; p++)
                {
                    if (keyPlanks.Contains(p)) continue;
                    bool holds = false;
                    foreach (Pt h in L.Planks[p].Holes) if (h.Near(at, Rules.AlignTolerance)) holds = true;
                    if (!holds) options.Add(p);
                }
                if (options.Count == 0) continue;
                int kp = options[rng.Next(options.Count)];
                L.Screws[sc].Kind = "locked";
                L.Screws[sc].KeyPlank = kp;
                keyPlanks.Add(kp);
                placed++;
            }
            if (placed < locks) return false;
            int r = 0;
            foreach (int sc in order)
            {
                if (r >= rusty) break;
                if (L.Screws[sc].Kind != "normal") continue;
                L.Screws[sc].Kind = "rusty";
                r++;
            }
            if (r < rusty) return false;
            // chains join planks that lie close together (so the chain is short), each plank in one chain at most
            var pairs = new List<int[]>();
            for (int a = 0; a < L.Planks.Length; a++)
                for (int b = a + 1; b < L.Planks.Length; b++)
                    if (Gap(L.Planks[a], L.Planks[b]) <= 2600) pairs.Add(new[] { a, b });
            Shuffle(pairs, rng);
            var used = new HashSet<int>();
            foreach (int[] pr in pairs)
            {
                if (L.Chains.Count >= chains) break;
                if (used.Contains(pr[0]) || used.Contains(pr[1])) continue;
                L.Chains.Add(pr);
                used.Add(pr[0]); used.Add(pr[1]);
            }
            return L.Chains.Count >= chains;
        }

        /// <summary>Shortest distance between two planks' centre lines (milli).</summary>
        private static long Gap(PlankDef a, PlankDef b)
        {
            long best = long.MaxValue;
            foreach (Seg x in a.Segments)
                foreach (Seg y in b.Segments)
                {
                    long lo = 0, hi = 20000;
                    if (Geometry.SegmentsNear(x, y, 0)) return 0;
                    while (hi - lo > 100) { long mid = (lo + hi) / 2; if (Geometry.SegmentsNear(x, y, mid)) hi = mid; else lo = mid; }
                    if (hi < best) best = hi;
                }
            return best;
        }

        private static void Shuffle<T>(List<T> l, Random rng)
        {
            for (int k = l.Count - 1; k > 0; k--) { int j = rng.Next(k + 1); T t = l[k]; l[k] = l[j]; l[j] = t; }
        }

        /// <summary>
        /// The pieces must matter in the best solution, not just decorate the board: every locked screw is moved (so its key
        /// had to fall first), at least one rusty screw is loosened, and every chain holds a plank that has lost its last
        /// screw at some point (so the player sees the planks wait for each other).
        /// </summary>
        public static bool SpecialsMatter(LevelDef L, List<int[]> path)
        {
            bool anyRusty = false, anyLoosened = false;
            var lockedMoved = new Dictionary<int, bool>();
            for (int i = 0; i < L.Screws.Length; i++) { if (L.Screws[i].IsLocked) lockedMoved[i] = false; if (L.Screws[i].IsRusty) anyRusty = true; }
            var chainHeld = new bool[L.Chains.Count];
            PuzzleState s = PuzzleState.FromLevel(L);
            foreach (int[] m in path)
            {
                int sc = s.ScrewAt(m[0]);
                if (sc < 0) return false;
                if (m[0] == m[1]) anyLoosened = true;
                else if (lockedMoved.ContainsKey(sc)) lockedMoved[sc] = true;
                if (s.ApplyAction(sc, m[1]) == null) return false;
                for (int c = 0; c < L.Chains.Count; c++)
                    foreach (int p in L.Chains[c])
                    {
                        int only;
                        if (!s.Planks[p].Fallen && s.PinCount(p, out only) == 0) chainHeld[c] = true;
                    }
            }
            foreach (bool v in lockedMoved.Values) if (!v) return false;
            if (anyRusty && !anyLoosened) return false;
            foreach (bool v in chainHeld) if (!v) return false;
            return true;
        }

        private static readonly string[][] NameWords =
        {
            null, null,
            new[] { "Pine", "Needle", "Hollow", "Cone", "Bark", "Resin", "Sap", "Evergreen", "Fern", "Moss", "Thicket", "Clearing" },   // 2
            new[] { "Padlock", "Key", "Latch", "Bolt", "Keyhole", "Bunch", "Skeleton Key", "Tumbler", "Hasp", "Vault", "Keyring", "Catch" }, // 3
            new[] { "Sawmill", "Step", "Blade", "Log", "Stack", "Plank", "Sawdust", "Ladder", "Stair", "Lumber", "Chute", "Belt" },    // 4
            new[] { "Rust", "Ridge", "Crust", "Flake", "Iron", "Copper", "Squeak", "Crank", "Hinge", "Nail", "Oil Can", "Patina" },    // 5
            new[] { "Chain", "Link", "Bridge", "Shackle", "Rope", "Anchor", "Swing", "Pulley", "Hook", "Tether", "Span", "Winch" },    // 6
            new[] { "Maple", "Grove", "Leaf", "Syrup", "Acorn", "Canopy", "Sapling", "Twig", "Burl", "Stump", "Branch", "Root" },      // 7
            new[] { "Timber", "Falls", "Cascade", "Flume", "Rapids", "Spray", "Torrent", "Mill Pond", "Weir", "Sluice", "Drop", "Brook" }, // 8
            new[] { "Knot", "Garden", "Tangle", "Twine", "Hedge", "Trellis", "Vine", "Bow", "Loop", "Braid", "Arbor", "Bramble" },     // 9
            new[] { "Master", "Bench", "Vise", "Chisel", "Mallet", "Plane", "Lathe", "Jig", "Dovetail", "Mortise", "Tenon", "Clamp" }  // 10
        };

        private static readonly string[] NameShapes =
        {
            "{0} Puzzle", "{0} Trouble", "Little {0}", "Big {0}", "{0} Corner", "{0} Twist", "{0} Shuffle", "{0} and {1}",
            "Over the {0}", "Tricky {0}", "{0} Tumble", "Wobbly {0}", "{0} Drop", "Round the {0}", "{0} Mix", "Old {0}",
            "{0} Knock", "Under the {0}", "{0} Rattle", "Loose {0}"
        };

        /// <summary>A short, unique name that fits the chapter, e.g. "Tricky Padlock" in chapter 3.</summary>
        private static string NameFor(int id, HashSet<string> taken)
        {
            int c = (id - 1) / 30 + 1;
            string[] words = NameWords[Math.Min(c, NameWords.Length - 1)];
            var rng = new Random(id * 7717 + 31);
            for (int t = 0; t < 400; t++)
            {
                string a = words[rng.Next(words.Length)], b = words[rng.Next(words.Length)];
                if (a == b) continue;
                string name = string.Format(NameShapes[rng.Next(NameShapes.Length)], a, b);
                if (id % 10 == 0 && t < 200) name = (rng.Next(2) == 0 ? "The Great " : "Grand ") + a;
                lock (taken) { if (taken.Add(name)) return name; }
            }
            return "Level " + id;
        }

        /// <summary>Moves the layout so its holes start at (0,0) (keeps files tidy).</summary>
        private static void Recentre(LevelDef L)
        {
            long minX = long.MaxValue, minY = long.MaxValue;
            foreach (Pt h in L.Holes) { if (h.X < minX) minX = h.X; if (h.Y < minY) minY = h.Y; }
            var off = new Pt(-minX, -minY);
            for (int i = 0; i < L.Holes.Length; i++) L.Holes[i] = L.Holes[i] + off;
            foreach (PlankDef p in L.Planks)
            {
                for (int i = 0; i < p.Path.Length; i++) p.Path[i] = p.Path[i] + off;
                for (int i = 0; i < p.Holes.Length; i++) p.Holes[i] = p.Holes[i] + off;
                p.Build();
            }
        }
    }
}
