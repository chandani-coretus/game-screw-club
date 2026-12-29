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
            Console.WriteLine("LevelChecker generate <levelsDir> <fromId> <toId> [--seed N]");
            Console.WriteLine("LevelChecker preview <levelFile> <outPng>");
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
            public int Id, Chapter, Planks, Screws, Holes, Layers, Moves, States, TimeLimit;
            public double Difficulty, Dead;
            public bool Challenge, Pass;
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
                row.Holes = L.Holes.Length; row.Layers = L.MaxLayer + 1; row.Challenge = L.Challenge;

                string expectedName = "level_" + L.Id.ToString("000") + ".json";
                if (row.File != expectedName) notes.Add("file name should be " + expectedName);
                int expectedChapter = (L.Id - 1) / 30 + 1;
                if (L.Chapter != expectedChapter) notes.Add("chapter should be " + expectedChapter);
                bool shouldBeChallenge = L.Id % 10 == 0;
                if (L.Challenge != shouldBeChallenge) notes.Add(shouldBeChallenge ? "every 10th level must be a Challenge level" : "only every 10th level is a Challenge level");

                List<string> errors = LevelValidator.Validate(L);
                notes.AddRange(errors);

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
                            if (L.Challenge) L.TimeLimitSeconds = Scoring.DefaultTimeLimit(si.Moves, L.Planks.Length);
                            long m = 500;
                            L.Frame = new long[] { r.MinX - m, r.MinY - m, r.MaxX + m, r.MaxY + m };
                            File.WriteAllText(file, L.ToJson().Replace("\r\n", "\n"));
                        }
                        row.TimeLimit = L.Challenge ? L.TimeLimitSeconds : 0;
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

        public static string Replay(LevelDef L, List<int[]> path)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            var sb = new StringBuilder();
            foreach (int[] m in path)
            {
                int screw = s.ScrewAt(m[0]);
                if (screw < 0) return null;
                if (s.ApplyMove(screw, m[1]) == null) return null;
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
            var screwHoles = new HashSet<int>();
            foreach (ScrewDef s in L.Screws) screwHoles.Add(s.Hole);
            for (int i = 0; i < L.Holes.Length; i++) holes.Add(P(L.Holes[i]) + (screwHoles.Contains(i) ? "s" : ""));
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
            return string.Join(";", holes.ToArray()) + "#" + string.Join(";", planks.ToArray());
        }

        private static void WriteReport(List<Row> rows, string docsDir)
        {
            Directory.CreateDirectory(docsDir);
            var csv = new StringBuilder();
            csv.Append("level,chapter,type,planks,screws,holes,layers,moves,difficulty,dead_end_share,states,time_limit,result,notes\n");
            var md = new StringBuilder();
            md.Append("# Screw Club - Level Report\n\n");
            md.Append("Made by the automatic level checker (`Tools/LevelChecker`), which uses the same rule code as the game.\n");
            md.Append("Every level is solved by trying all possible moves, without boosters. **Moves** is the fewest moves needed.\n\n");
            md.Append("Generated: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
            int pass = 0;
            foreach (Row r in rows) if (r.Pass) pass++;
            md.Append("**Result: " + pass + " of " + rows.Count + " levels pass.**\n\n");
            md.Append("Difficulty is 1 (very easy) to 10 (very hard). \"Dead ends\" is the share of reachable positions from which the level can no longer be won (the player would need to restart or undo).\n\n");
            md.Append("| Level | Chapter | Type | Planks | Screws | Layers | Moves | Difficulty | Dead ends | Time limit | Result | Notes |\n");
            md.Append("|---:|---:|---|---:|---:|---:|---:|---:|---:|---:|---|---|\n");
            foreach (Row r in rows)
            {
                string type = r.Challenge ? "Challenge" : (r.Id <= 3 ? "Tutorial" : "Normal");
                csv.Append(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4},{5},{6},{7},{8:0.0},{9:0.000},{10},{11},{12},\"{13}\"\n",
                    r.Id, r.Chapter, type, r.Planks, r.Screws, r.Holes, r.Layers, r.Moves, r.Difficulty, r.Dead, r.States, r.TimeLimit, r.Pass ? "PASS" : "FAIL", r.Notes.Replace("\"", "'")));
                md.Append(string.Format(CultureInfo.InvariantCulture, "| {0} | {1} | {2} | {3} | {4} | {5} | {6} | {7:0.0} | {8:0%} | {9} | {10} | {11} |\n",
                    r.Id, r.Chapter, type, r.Planks, r.Screws, r.Layers, r.Moves, r.Difficulty, r.Dead,
                    r.Challenge ? r.TimeLimit + " s" : "-", r.Pass ? "PASS" : "**FAIL**", r.Notes));
            }
            File.WriteAllText(Path.Combine(docsDir, "LevelReport.csv"), csv.ToString());
            File.WriteAllText(Path.Combine(docsDir, "LevelReport.md"), md.ToString());
        }
    }
}
