// Screw Club - stand-alone level checker.
// Compiles with the C# compiler that ships with Windows (see Tools/build_tools.ps1) and uses the
// SAME rule files as the game (ScrewClub/Assets/ScrewClub/Scripts/Core).
//
//   LevelChecker.exe check   <levelsDir> <docsDir> [--write] [--previews]
//   LevelChecker.exe selftest
//   LevelChecker.exe generate <levelsDir> <fromId> <toId> [--seed N]

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using ScrewClub.Core;

namespace ScrewClub.Tools
{
    public static class Program
    {
        public static int Main(string[] args)
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            if (args.Length == 0) { Usage(); return 2; }
            try
            {
                switch (args[0])
                {
                    case "check": return Check(args);
                    case "selftest": return RuleTests.RunAll() ? 0 : 1;
                    case "generate": return Generator.Run(args);
                    case "preview": return PreviewOne(args);
                    case "frames": return Frames(args);
                    case "recolour": return Recolour(args);
                    default: Usage(); return 2;
                }
            }
            catch (Exception e)
            {
                Console.WriteLine("ERROR: " + e);
                return 3;
            }
        }

        private static void Usage()
        {
            Console.WriteLine("LevelChecker check <levelsDir> <docsDir> [--write] [--previews]");
            Console.WriteLine("LevelChecker selftest");
            Console.WriteLine("LevelChecker generate <levelsDir> <fromId> <toId> [--seed N] [--keep 1,2,3,12] [--threads 4] [--seconds S]");
            Console.WriteLine("LevelChecker preview <levelFile> <outPng>");
            Console.WriteLine("LevelChecker frames <levelsDir> <outDir>   (solution positions as JSON, for previews drawn without System.Drawing)");
            Console.WriteLine("LevelChecker recolour <levelsDir>   (fewest colour changes that pass the colour-blind rule)");
        }

        private static bool Has(string[] args, string flag)
        {
            foreach (string a in args) if (a == flag) return true;
            return false;
        }

        private static int PreviewOne(string[] args)
        {
            LevelDef L = LevelDef.FromJson(File.ReadAllText(args[1]));
            SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), 400000, false);
            Preview.RenderSolution(L, r.Solvable ? r.Path : new List<int[]>(), args[2]);
            Console.WriteLine("solvable=" + r.Solvable + " moves=" + r.Path.Count + " states=" + r.States);
            return 0;
        }

        public sealed class Row
        {
            public int Id, Chapter, Planks, Screws, Holes, Layers, Moves, States;
            public double Difficulty, Dead;
            public bool Hard, Pass;
            public string Shapes = "";
            public string Specials = "";
            public string Notes = "";
            public string File = "";
        }

        public static int Check(string[] args)
        {
            string levelsDir = args[1];
            string docsDir = args[2];
            bool write = Has(args, "--write");
            bool previews = Has(args, "--previews");
            string previewDir = Path.Combine(docsDir, "LevelPreviews");
            if (previews) Directory.CreateDirectory(previewDir);

            string[] files = Directory.GetFiles(levelsDir, "level_*.json");
            Array.Sort(files, StringComparer.Ordinal);
            var rows = new List<Row>();
            var signatures = new Dictionary<string, int>();
            int failures = 0;

            foreach (string file in files)
            {
                var row = new Row();
                row.File = Path.GetFileName(file);
                rows.Add(row);
                var notes = new List<string>();
                LevelDef L;
                try { L = LevelDef.FromJson(File.ReadAllText(file)); }
                catch (Exception e) { row.Notes = "Cannot read file: " + e.Message; failures++; Console.WriteLine(row.File + ": FAIL " + row.Notes); continue; }

                row.Id = L.Id; row.Chapter = L.Chapter; row.Planks = L.Planks.Length; row.Screws = L.Screws.Length;
                row.Holes = L.Holes.Length; row.Layers = L.MaxLayer + 1; row.Hard = L.Hard; row.Shapes = ShapeList(L); row.Specials = SpecialList(L);

                string expectedName = "level_" + L.Id.ToString("000") + ".json";
                if (row.File != expectedName) notes.Add("file name should be " + expectedName);
                int expectedChapter = (L.Id - 1) / 30 + 1;
                if (L.Chapter != expectedChapter) notes.Add("chapter should be " + expectedChapter);
                bool shouldBeHard = L.Id % 10 == 0;
                if (L.Hard != shouldBeHard) notes.Add(shouldBeHard ? "every 10th level must be a hard level" : "only every 10th level is a hard level");

                List<string> errors = LevelValidator.Validate(L);
                notes.AddRange(errors);
                notes.AddRange(PlankColours.Problems(L)); // colour-blind check (Phase 2)

                // Duplicate / mirror detection.
                string sig = Signature(L, false), mir = Signature(L, true);
                int other;
                if (signatures.TryGetValue(sig, out other)) notes.Add("same layout as level " + other);
                else if (signatures.TryGetValue(mir, out other)) notes.Add("mirror image of level " + other);
                else signatures[sig] = L.Id;

                SolveResult r = null;
                if (errors.Count == 0)
                {
                    r = Solver.Solve(PuzzleState.FromLevel(L), 600000, true);
                    row.States = r.States;
                    if (!r.Solvable) notes.Add(r.HitLimit ? "no solution found within the search limit" : "NOT SOLVABLE");
                    else
                    {
                        row.Moves = r.Path.Count;
                        row.Dead = r.DeadEndShare;
                        // Replay the solution twice from scratch: must win and give identical positions.
                        string k1 = Replay(L, r.Path), k2 = Replay(L, r.Path);
                        if (k1 == null) notes.Add("solution replay did not win");
                        else if (k1 != k2) notes.Add("replay gave different results (not deterministic)");
                        if (L.Solution != null && L.Solution.Path.Count > 0 && !write)
                        {
                            if (Replay(L, L.Solution.Path) == null) notes.Add("saved solution in the file does not win");
                            if (L.Solution.Moves != r.Path.Count) notes.Add("saved move count " + L.Solution.Moves + " differs from " + r.Path.Count);
                        }
                        double diff = Difficulty.Rate(L, r);
                        row.Difficulty = diff;

                        if (write)
                        {
                            var si = new SolutionInfo();
                            si.Moves = r.Path.Count;
                            si.Path = r.Path;
                            si.States = r.States;
                            si.Exhaustive = r.Exhaustive;
                            si.DeadEndShare = r.DeadEndShare;
                            L.Solution = si;
                            L.Difficulty = diff;
                            int three, two;
                            Scoring.DefaultStarLimits(si.Moves, out three, out two);
                            L.ThreeStarMoves = three; L.TwoStarMoves = two;
                            long m = 500;
                            L.Frame = new long[] { r.MinX - m, r.MinY - m, r.MaxX + m, r.MaxY + m };
                            File.WriteAllText(file, L.ToJson().Replace("\r\n", "\n"));
                        }
                        if (previews) Preview.RenderSolution(L, r.Path, Path.Combine(previewDir, "level_" + L.Id.ToString("000") + ".png"));
                    }
                }
                row.Pass = notes.Count == 0;
                row.Notes = string.Join("; ", notes.ToArray());
                if (!row.Pass) failures++;
                Console.WriteLine(string.Format("{0}: {1}  planks={2} moves={3} states={4} dead={5:0%} diff={6:0.0} {7}",
                    row.File, row.Pass ? "PASS" : "FAIL", row.Planks, row.Moves, row.States, row.Dead, row.Difficulty, row.Notes));
            }

            WriteReport(rows, docsDir);
            Console.WriteLine();
            Console.WriteLine(files.Length + " level(s) checked, " + failures + " failed.");
            return failures == 0 ? 0 : 1;
        }

        /// <summary>
        /// "frames &lt;levelsDir&gt; &lt;outDir&gt;": for every level, the position at the start and after each move of the saved
        /// solution as JSON (plank outlines in grid units, holes, screws), for drawing previews without System.Drawing.
        /// </summary>
        private static int Frames(string[] args)
        {
            string dir = args[1], outDir = args[2];
            Directory.CreateDirectory(outDir);
            var inv = CultureInfo.InvariantCulture;
            Func<long, string> N = delegate (long v) { return (v / 1000.0).ToString("0.###", inv); };
            foreach (string f in Directory.GetFiles(dir, "level_*.json"))
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(f));
                var sb = new StringBuilder();
                sb.Append("{\"id\":").Append(L.Id).Append(",\"hard\":").Append(L.Hard ? "true" : "false")
                  .Append(",\"name\":\"").Append(L.Name.Replace("\"", "'")).Append("\",\"difficulty\":").Append(L.Difficulty.ToString("0.0", inv))
                  .Append(",\"frames\":[");
                PuzzleState st = PuzzleState.FromLevel(L);
                List<int[]> path = L.Solution != null && L.Solution.Path != null ? L.Solution.Path : new List<int[]>();
                for (int n = 0; n <= path.Count; n++)
                {
                    int[] m = n == 0 ? null : path[n - 1];
                    if (m != null)
                    {
                        int screw = st.ScrewAt(m[0]);
                        if (screw < 0 || st.ApplyAction(screw, m[1]) == null) break;
                    }
                    if (n > 0) sb.Append(',');
                    sb.Append("{\"move\":").Append(m == null ? "null" : "[" + m[0] + "," + m[1] + "]").Append(",\"holes\":[");
                    for (int h = 0; h < st.Holes.Length; h++) sb.Append(h > 0 ? "," : "").Append('[').Append(N(st.Holes[h].X)).Append(',').Append(N(st.Holes[h].Y)).Append(']');
                    sb.Append("],\"screws\":[");
                    for (int k = 0; k < st.ScrewHole.Length; k++) sb.Append(k > 0 ? "," : "").Append(st.ScrewHole[k]);
                    // Phase 4: each screw's state now (n normal, L locked, R tight rusty), planks carrying a key, chains
                    sb.Append("],\"kinds\":\"");
                    for (int k = 0; k < st.ScrewHole.Length; k++) sb.Append(!st.OnBoard(k) ? 'x' : st.IsLocked(k) ? 'L' : st.IsTightRusty(k) ? 'R' : 'n');
                    sb.Append("\",\"keys\":[");
                    bool firstKey = true;
                    foreach (ScrewDef sd in L.Screws)
                        if (sd.IsLocked && sd.KeyPlank >= 0 && !st.Planks[sd.KeyPlank].Fallen) { sb.Append(firstKey ? "" : ",").Append(sd.KeyPlank); firstKey = false; }
                    sb.Append("],\"chains\":[");
                    for (int k = 0; k < L.Chains.Count; k++) sb.Append(k > 0 ? "," : "").Append('[').Append(L.Chains[k][0]).Append(',').Append(L.Chains[k][1]).Append(']');
                    sb.Append("],\"planks\":[");
                    bool first = true;
                    for (int i = 0; i < st.Planks.Length; i++)
                    {
                        PlankState ps = st.Planks[i];
                        if (ps.Fallen) continue;
                        sb.Append(first ? "" : ",");
                        first = false;
                        PlankDef pd = L.Planks[i];
                        sb.Append("{\"i\":").Append(i).Append(",\"kind\":\"").Append(pd.Kind).Append("\",\"layer\":").Append(pd.Layer).Append(",\"tone\":").Append(pd.Tone).Append(",\"segs\":[");
                        for (int k = 0; k < ps.WorldSegs.Length; k++)
                        {
                            Seg sg = ps.WorldSegs[k];
                            sb.Append(k > 0 ? "," : "").Append('[').Append(N(sg.A.X)).Append(',').Append(N(sg.A.Y)).Append(',').Append(N(sg.B.X)).Append(',').Append(N(sg.B.Y)).Append(']');
                        }
                        sb.Append("],\"holes\":[");
                        for (int k = 0; k < ps.WorldHoles.Length; k++)
                            sb.Append(k > 0 ? "," : "").Append('[').Append(N(ps.WorldHoles[k].X)).Append(',').Append(N(ps.WorldHoles[k].Y)).Append(']');
                        sb.Append("]}");
                    }
                    sb.Append("]}");
                }
                sb.Append("]}");
                File.WriteAllText(Path.Combine(outDir, Path.GetFileName(f)), sb.ToString());
            }
            return 0;
        }

        /// <summary>"recolour &lt;levelsDir&gt;": changes as few plank colours as needed to pass the colour-blind rule
        /// (PlankColours.Fix). Colours are look only, so solutions and star limits stay valid.</summary>
        private static int Recolour(string[] args)
        {
            int failed = 0;
            foreach (string f in Directory.GetFiles(args[1], "level_*.json"))
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(f));
                var before = new List<int>();
                foreach (PlankDef p in L.Planks) before.Add(p.Tone);
                int changed = PlankColours.Fix(L);
                if (changed == 0) continue;
                if (changed < 0) { Console.WriteLine(Path.GetFileName(f) + ": no colouring found"); failed++; continue; }
                File.WriteAllText(f, L.ToJson().Replace("\r\n", "\n"));
                var after = new List<string>();
                for (int i = 0; i < L.Planks.Length; i++) if (L.Planks[i].Tone != before[i]) after.Add("plank " + i + ": " + before[i] + " -> " + L.Planks[i].Tone);
                Console.WriteLine(Path.GetFileName(f) + ": " + string.Join(", ", after.ToArray()));
            }
            return failed == 0 ? 0 : 1;
        }

        /// <summary>Phase 4 pieces in the level, e.g. "1 lock, 2 rusty, 1 chain" (empty when there are none).</summary>
        public static string SpecialList(LevelDef L)
        {
            int locks = 0, rusty = 0;
            foreach (ScrewDef s in L.Screws) { if (s.IsLocked) locks++; if (s.IsRusty) rusty++; }
            var parts = new List<string>();
            if (locks > 0) parts.Add(locks + (locks == 1 ? " lock" : " locks"));
            if (rusty > 0) parts.Add(rusty + " rusty");
            if (L.Chains.Count > 0) parts.Add(L.Chains.Count + (L.Chains.Count == 1 ? " chain" : " chains"));
            return string.Join(", ", parts.ToArray());
        }

        /// <summary>Plank shapes in the level, e.g. "4 bar, 1 L, 1 triangle".</summary>
        public static string ShapeList(LevelDef L)
        {
            var order = new List<string> { "bar", "L", "triangle", "ring" };
            var counts = new Dictionary<string, int>();
            foreach (PlankDef p in L.Planks)
            {
                if (!order.Contains(p.Kind)) order.Add(p.Kind);
                int n; counts.TryGetValue(p.Kind, out n); counts[p.Kind] = n + 1;
            }
            var parts = new List<string>();
            foreach (string k in order) { int n; if (counts.TryGetValue(k, out n)) parts.Add(n + " " + k); }
            return string.Join(", ", parts.ToArray());
        }

        public static string Replay(LevelDef L, List<int[]> path)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            var sb = new StringBuilder();
            foreach (int[] m in path)
            {
                int screw = s.ScrewAt(m[0]);
                if (screw < 0) return null;
                if (s.ApplyAction(screw, m[1]) == null) return null;
                sb.Append(s.Key()).Append('/');
            }
            return s.IsWon ? sb.ToString() : null;
        }

        /// <summary>Layout fingerprint ignoring wood tones, optionally mirrored left-right.</summary>
        public static string Signature(LevelDef L, bool mirror)
        {
            long minX = long.MaxValue, maxX = long.MinValue, minY = long.MaxValue;
            foreach (Pt h in L.Holes) { if (h.X < minX) minX = h.X; if (h.X > maxX) maxX = h.X; if (h.Y < minY) minY = h.Y; }
            Func<Pt, string> P = delegate (Pt p)
            {
                long x = mirror ? (maxX - p.X) : (p.X - minX);
                return x + ":" + (p.Y - minY);
            };
            var holes = new List<string>();
            var screwAt = new Dictionary<int, ScrewDef>();
            foreach (ScrewDef s in L.Screws) screwAt[s.Hole] = s;
            for (int i = 0; i < L.Holes.Length; i++)
            {
                ScrewDef sd;
                string tag = "";
                if (screwAt.TryGetValue(i, out sd)) tag = sd.IsLocked ? "k" : sd.IsRusty ? "r" : "s";
                holes.Add(P(L.Holes[i]) + tag);
            }
            holes.Sort(StringComparer.Ordinal);
            var planks = new List<string>();
            foreach (PlankDef p in L.Planks)
            {
                var pts = new List<string>();
                foreach (Pt q in p.Path) pts.Add(P(q));
                pts.Sort(StringComparer.Ordinal);
                var hs = new List<string>();
                foreach (Pt q in p.Holes) hs.Add(P(q));
                hs.Sort(StringComparer.Ordinal);
                planks.Add(p.Kind + "/" + p.Layer + "/" + string.Join(",", pts.ToArray()) + "/" + string.Join(",", hs.ToArray()));
            }
            planks.Sort(StringComparer.Ordinal);
            // Phase 4: which planks carry keys and which are chained (as plank shapes, so the order in the file does not matter)
            var extra = new List<string>();
            foreach (ScrewDef s in L.Screws) if (s.IsLocked && s.KeyPlank >= 0 && s.KeyPlank < L.Planks.Length) extra.Add("key@" + PlankSig(L.Planks[s.KeyPlank], P));
            foreach (int[] c in L.Chains)
            {
                string a = PlankSig(L.Planks[c[0]], P), b = PlankSig(L.Planks[c[1]], P);
                extra.Add("chain@" + (string.CompareOrdinal(a, b) < 0 ? a + "+" + b : b + "+" + a));
            }
            extra.Sort(StringComparer.Ordinal);
            return string.Join(";", holes.ToArray()) + "#" + string.Join(";", planks.ToArray()) + (extra.Count > 0 ? "#" + string.Join(";", extra.ToArray()) : "");
        }

        private static string PlankSig(PlankDef p, Func<Pt, string> P)
        {
            var pts = new List<string>();
            foreach (Pt q in p.Path) pts.Add(P(q));
            pts.Sort(StringComparer.Ordinal);
            return p.Layer + "/" + string.Join(",", pts.ToArray());
        }

        private static void WriteReport(List<Row> rows, string docsDir)
        {
            Directory.CreateDirectory(docsDir);
            var csv = new StringBuilder();
            csv.Append("level,chapter,type,shapes,special,planks,screws,holes,layers,moves,difficulty,dead_end_share,states,result,notes\n");
            var md = new StringBuilder();
            md.Append("# Screw Club - Level Report\n\n");
            md.Append("Made by the automatic level checker (`Tools/LevelChecker`), which uses the same rule code as the game.\n");
            md.Append("Every level is solved by trying all possible moves, without boosters. **Moves** is the fewest moves needed.\n\n");
            md.Append("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
            int pass = 0;
            foreach (Row r in rows) if (r.Pass) pass++;
            md.Append("**Result: " + pass + " of " + rows.Count + " levels pass.**\n\n");
            md.Append("Difficulty is 1 (very easy) to 10 (very hard). \"Dead ends\" is the share of reachable positions from which the level can no longer be won (the player would need to restart or undo). ");
            md.Append("Every 10th level is a hard level (no timer, 2.5 times the coins and logs). No level uses both colours of a colour-blind look-alike pair (blue/purple, natural/green), and planks that lie on each other never share a colour.\n\n");
            md.Append("Phase 4 pieces: a **lock** opens when the plank carrying its key falls, a **rusty** screw must be loosened first (one move), **chained** planks fall together. Loosening counts in Moves.\n\n");
            md.Append("| Level | Chapter | Type | Shapes | Special | Planks | Screws | Layers | Moves | Difficulty | Dead ends | Result | Notes |\n");
            md.Append("|---:|---:|---|---|---|---:|---:|---:|---:|---:|---:|---|---|\n");
            foreach (Row r in rows)
            {
                string type = r.Hard ? "Hard" : (r.Id <= 3 ? "Tutorial" : "Normal");
                csv.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},\"{3}\",\"{14}\",{4},{5},{6},{7},{8},{9:0.0},{10:0.000},{11},{12},\"{13}\"\n",
                    r.Id, r.Chapter, type, r.Shapes, r.Planks, r.Screws, r.Holes, r.Layers, r.Moves, r.Difficulty, r.Dead, r.States, r.Pass ? "PASS" : "FAIL", r.Notes.Replace("\"", "'"), r.Specials));
                md.Append(string.Format(CultureInfo.InvariantCulture, "| {0} | {1} | {2} | {3} | {12} | {4} | {5} | {6} | {7} | {8:0.0} | {9:0%} | {10} | {11} |\n",
                    r.Id, r.Chapter, type, r.Shapes, r.Planks, r.Screws, r.Layers, r.Moves, r.Difficulty, r.Dead,
                    r.Pass ? "PASS" : "**FAIL**", r.Notes, r.Specials == "" ? "-" : r.Specials));
            }
            File.WriteAllText(Path.Combine(docsDir, "LevelReport.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(docsDir, "LevelReport.md"), md.ToString());
        }
    }
}
