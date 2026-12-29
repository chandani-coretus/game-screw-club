// Screw Club - level generator (development tool only; the game never generates levels).
// Builds many random candidate boards, keeps only valid, solvable, non-repetitive ones,
// and picks the candidate closest to the planned difficulty for each level number.
// The chosen levels are then reviewed by hand (previews) and checked by "LevelChecker check".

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
            public int Candidates = 900;
            public int SecondsBudget = 120;
        }

        public sealed class Candidate
        {
            public LevelDef Level;
            public SolveResult Result;
            public double Difficulty;
            public double Score;
            public string Sig, Mirror;
        }

        // Planned difficulty for chapter 1 (levels 4-20). Every harder level is followed by an easier one.
        private static readonly Dictionary<int, double> Plan = new Dictionary<int, double>
        {
            { 4, 1.8 }, { 5, 2.2 }, { 6, 2.7 }, { 7, 2.3 }, { 8, 3.1 }, { 9, 3.5 }, { 10, 3.0 },
            { 11, 2.7 }, { 12, 3.6 }, { 13, 4.0 }, { 14, 3.2 }, { 15, 4.3 }, { 16, 3.6 }, { 17, 4.6 },
            { 18, 5.0 }, { 19, 4.0 }, { 20, 4.4 }
        };

        public static Spec SpecFor(int id)
        {
            var s = new Spec();
            s.Id = id;
            double t;
            s.TargetDifficulty = Plan.TryGetValue(id, out t) ? t : 3;
            if (id <= 6) { s.MinPlanks = id == 4 ? 2 : 3; s.MaxPlanks = 3; s.Layers = 2; s.GridW = 5; s.GridH = 6; s.MinMoves = 3; s.MaxMoves = 7; s.ExtraHolesMin = 1; s.ExtraHolesMax = 2; }
            else if (id <= 10) { s.MinPlanks = 3; s.MaxPlanks = 4; s.Layers = 3; s.GridW = 5; s.GridH = 7; s.MinMoves = 4; s.MaxMoves = 9; s.ExtraHolesMin = 1; s.ExtraHolesMax = 2; }
            else if (id <= 15) { s.MinPlanks = 4; s.MaxPlanks = 5; s.Layers = 3; s.GridW = 6; s.GridH = 7; s.MinMoves = 5; s.MaxMoves = 11; s.ExtraHolesMin = 1; s.ExtraHolesMax = 2; }
            else { s.MinPlanks = 5; s.MaxPlanks = 6; s.Layers = 3; s.GridW = 6; s.GridH = 8; s.MinMoves = 6; s.MaxMoves = 13; s.ExtraHolesMin = 1; s.ExtraHolesMax = 2; }
            return s;
        }

        public static int Run(string[] args)
        {
            string dir = args[1];
            int from = int.Parse(args[2]), to = int.Parse(args[3]);
            int seed = 1234;
            for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--seed") seed = int.Parse(args[i + 1]);

            // Existing layouts (handmade levels and others already in the folder) must not be repeated.
            var taken = new HashSet<string>();
            foreach (string f in Directory.GetFiles(dir, "level_*.json"))
            {
                try
                {
                    LevelDef e = LevelDef.FromJson(File.ReadAllText(f));
                    if (e.Id >= from && e.Id <= to) continue;
                    taken.Add(Program.Signature(e, false));
                    taken.Add(Program.Signature(e, true));
                }
                catch (Exception) { }
            }

            // Search all levels in parallel; each keeps its best few candidates.
            int count = to - from + 1;
            var found = new List<Candidate>[count];
            var stats = new string[count];
            System.Threading.Tasks.Parallel.For(0, count, delegate (int n)
            {
                int id = from + n;
                found[n] = Search(SpecFor(id), new Random(seed * 7919 + id * 104729), taken, out stats[n]);
            });

            // Pick in order, never reusing a layout.
            for (int n = 0; n < count; n++)
            {
                int id = from + n;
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
                best.Source = "generated (seed " + seed + "), reviewed";
                string file = Path.Combine(dir, "level_" + id.ToString("000") + ".json");
                File.WriteAllText(file, best.ToJson().Replace("\r\n", "\n"));
                Console.WriteLine(string.Format("level {0}: planks={1} layers={2} moves={3} states={4} dead={5:0%} goodFirst={6}/{7} diff={8:0.0} (target {9:0.0}) {10}",
                    id, best.Planks.Length, best.MaxLayer + 1, pick.Result.Path.Count, pick.Result.States, pick.Result.DeadEndShare,
                    pick.Result.GoodFirstMoves, pick.Result.FirstMoveChoices, pick.Difficulty, SpecFor(id).TargetDifficulty, stats[n]));
            }
            return 0;
        }

        private static List<Candidate> Search(Spec spec, Random rng, HashSet<string> taken, out string stats)
        {
            var list = new List<Candidate>();
            var started = DateTime.UtcNow;
            int built = 0, valid = 0, quick = 0, analysed = 0, capped = 0, tooShort = 0, tooLong = 0;
            for (int c = 0; c < spec.Candidates; c++)
            {
                if ((DateTime.UtcNow - started).TotalSeconds > spec.SecondsBudget) break;
                LevelDef L = Build(spec, rng);
                if (L == null) continue;
                built++;
                if (LevelValidator.Validate(L).Count > 0) continue;
                valid++;
                string sig = Program.Signature(L, false), mir = Program.Signature(L, true);
                lock (taken) { if (taken.Contains(sig) || taken.Contains(mir)) continue; }

                // Cheap first pass: shortest solution only, small search budget.
                SolveResult q = Solver.Solve(PuzzleState.FromLevel(L), 6000, false);
                if (!q.Solvable) { if (q.HitLimit) capped++; continue; }
                int moves = q.Path.Count;
                if (moves < spec.MinMoves || moves > spec.MaxMoves) { if (moves < spec.MinMoves) tooShort++; else tooLong++; continue; }
                quick++;

                // Full analysis (dead ends, good first moves) for the promising ones.
                SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), 60000, true);
                if (!r.Solvable || !r.Exhaustive) continue;
                analysed++;
                if (IsWeak(L, r)) continue;
                var cand = new Candidate();
                cand.Level = L; cand.Result = r; cand.Sig = sig; cand.Mirror = mir;
                cand.Difficulty = Difficulty.Rate(L, r);
                cand.Score = Math.Abs(cand.Difficulty - spec.TargetDifficulty) - 0.15 * Variety(L);
                list.Add(cand);
            }
            list.Sort(delegate (Candidate a, Candidate b) { return a.Score.CompareTo(b.Score); });
            if (list.Count > 8) list.RemoveRange(8, list.Count - 8);
            stats = "(built " + built + ", valid " + valid + ", too big " + capped + ", too short " + tooShort + ", too long " + tooLong + ", in move range " + quick + ", analysed " + analysed + ", kept " + list.Count + ")";
            return list;
        }

        /// <summary>0..3: rewards a mix of plank directions, lengths and layers.</summary>
        private static double Variety(LevelDef L)
        {
            var dirs = new HashSet<string>();
            var lens = new HashSet<long>();
            foreach (PlankDef p in L.Planks)
            {
                long dx = p.Path[1].X - p.Path[0].X, dy = p.Path[1].Y - p.Path[0].Y;
                dirs.Add((dx == 0 ? "v" : dy == 0 ? "h" : "d"));
                lens.Add(Math.Max(Math.Abs(dx), Math.Abs(dy)));
            }
            return Math.Min(3.0, (dirs.Count - 1) * 0.8 + (lens.Count - 1) * 0.4 + L.MaxLayer * 0.3);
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

        private static LevelDef Build(Spec spec, Random rng)
        {
            int nPlanks = rng.Next(spec.MinPlanks, spec.MaxPlanks + 1);
            var planks = new List<PlankDef>();
            int tries = 0;
            while (planks.Count < nPlanks && tries++ < 200)
            {
                int[] d = Dirs[rng.Next(Dirs.Length)];
                bool diag = d[0] != 0 && d[1] != 0;
                int len = diag ? rng.Next(2, 4) : rng.Next(2, 5);
                int x0 = rng.Next(0, spec.GridW), y0 = rng.Next(0, spec.GridH);
                int x1 = x0 + d[0] * len, y1 = y0 + d[1] * len;
                if (x1 < 0 || x1 >= spec.GridW || y1 < 0 || y1 >= spec.GridH) continue;
                var p = new PlankDef();
                p.Index = planks.Count;
                p.Layer = rng.Next(0, Math.Min(spec.Layers, nPlanks));
                p.Kind = "bar";
                p.Material = "wood";
                p.Path = new[] { G(x0, y0), G(x1, y1) };
                var holes = new List<Pt> { G(x0, y0) };
                for (int k = 1; k < len; k++) if (rng.NextDouble() < 0.28) holes.Add(G(x0 + d[0] * k, y0 + d[1] * k));
                holes.Add(G(x1, y1));
                p.Holes = holes.ToArray();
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

            // Wood tones: neighbouring layers get clearly different tones.
            int toneShift = rng.Next(6);
            for (int i = 0; i < planks.Count; i++) planks[i].Tone = (toneShift + planks[i].Layer * 2 + i) % 6;

            // Board holes: every plank hole position, plus some extra empty holes.
            var holeList = new List<Pt>();
            Func<Pt, int> holeIndex = delegate (Pt pt)
            {
                for (int i = 0; i < holeList.Count; i++) if (holeList[i].X == pt.X && holeList[i].Y == pt.Y) return i;
                holeList.Add(pt);
                return holeList.Count - 1;
            };
            foreach (PlankDef p in planks) foreach (Pt h in p.Holes) holeIndex(h);
            int extra = rng.Next(spec.ExtraHolesMin, spec.ExtraHolesMax + 1);
            for (int e = 0, t = 0; e < extra && t < 50; t++)
            {
                Pt pt = G(rng.Next(0, spec.GridW), rng.Next(0, spec.GridH));
                bool exists = false;
                foreach (Pt h in holeList) if (h.X == pt.X && h.Y == pt.Y) exists = true;
                if (exists) continue;
                holeList.Add(pt);
                e++;
            }

            // Screws: each plank gets two screws at spots where every plank there lines up.
            var screwHoles = new HashSet<int>();
            var tmp = new LevelDef();
            tmp.Holes = holeList.ToArray();
            tmp.Planks = planks.ToArray();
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
                // Shuffle options, prefer the ends.
                for (int k = options.Count - 1; k > 0; k--) { int j = rng.Next(k + 1); int sw = options[k]; options[k] = options[j]; options[j] = sw; }
                int want = 2;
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
            L.Challenge = spec.Id % 10 == 0;
            L.Holes = holeList.ToArray();
            L.Planks = planks.ToArray();
            var screws = new List<int>(screwHoles);
            screws.Sort();
            L.Screws = new ScrewDef[screws.Count];
            for (int i = 0; i < screws.Count; i++) { L.Screws[i] = new ScrewDef(); L.Screws[i].Hole = screws[i]; }
            if (L.Screws.Length >= L.Holes.Length) return null;
            if (L.Holes.Length - L.Screws.Length > 3) return null; // too many free holes = too easy and too many positions
            Recentre(L);
            return L;
        }

        private static Pt G(int x, int y) { return new Pt(x * 1000L, y * 1000L); }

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
