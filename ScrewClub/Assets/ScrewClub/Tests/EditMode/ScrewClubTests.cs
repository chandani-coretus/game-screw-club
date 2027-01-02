// Screw Club - automatic tests for Unity's Test Runner (Window > General > Test Runner > EditMode > Run All).
// They run the same rule tests as "LevelChecker selftest" and check every level file.

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ScrewClub.Core;

namespace ScrewClub.Tests
{
    public sealed class ScrewClubTests
    {
        private const string LevelDir = "Assets/ScrewClub/Resources/Levels";

        [Test]
        public void RuleTestsPass()
        {
            bool ok = RuleTests.RunAll();
            Assert.IsTrue(ok, string.Join("\n", RuleTests.LastLog.ToArray()));
        }

        public static IEnumerable<string> LevelFiles()
        {
            if (!Directory.Exists(LevelDir)) yield break;
            string[] files = Directory.GetFiles(LevelDir, "level_*.json");
            System.Array.Sort(files);
            foreach (string f in files) yield return Path.GetFileName(f);
        }

        [TestCaseSource("LevelFiles")]
        public void LevelIsValidAndSolvable(string file)
        {
            LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, file)));
            List<string> problems = LevelValidator.Validate(L);
            Assert.IsEmpty(problems, file + ": " + string.Join("; ", problems.ToArray()));
            Assert.IsNotNull(L.Solution, file + " has no saved solution (run the level checker with --write)");

            // the saved solution must win, and must give the same result twice (determinism)
            string first = Play(L), second = Play(L);
            Assert.AreEqual("won", first, file + ": saved solution does not win");
            Assert.AreEqual(first, second);

            SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), 600000, false);
            Assert.IsTrue(r.Solvable, file + " cannot be solved");
            Assert.AreEqual(L.Solution.Moves, r.Path.Count, file + ": saved move count is out of date");
        }

        private static string Play(LevelDef L)
        {
            PuzzleState s = PuzzleState.FromLevel(L);
            foreach (int[] m in L.Solution.Path)
            {
                int screw = s.HoleScrew[m[0]];
                if (screw < 0 || s.ApplyAction(screw, m[1]) == null) return "illegal move " + m[0] + "->" + m[1];
            }
            return s.IsWon ? "won" : "not won: " + s.Key();
        }

        [Test]
        public void HardEveryTenthLevel()
        {
            foreach (string f in LevelFiles())
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, f)));
                Assert.AreEqual(L.Id % 10 == 0, L.Hard, f + ": every 10th level (and only those) is a hard level");
            }
        }

        [Test]
        public void ThreeHundredLevelsInTenChapters()
        {
            int n = 0;
            var names = new HashSet<string>();
            foreach (string f in LevelFiles())
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, f)));
                n++;
                Assert.AreEqual(n, L.Id, f + ": levels are numbered 1, 2, 3, ... without gaps");
                Assert.AreEqual((L.Id - 1) / 30 + 1, L.Chapter, f + ": 30 levels per chapter");
                Assert.IsFalse(string.IsNullOrEmpty(L.Name), f + ": every level has a name");
                Assert.IsTrue(names.Add(L.Name), f + ": the name '" + L.Name + "' is already used");
            }
            Assert.AreEqual(300, n, "Phase 4 ships levels 1-300");
        }

        [Test]
        public void ColourBlindSafePlankColours()
        {
            // a level never uses both colours of a colour-blind look-alike pair (blue/purple, natural/green), because planks
            // swing into planks they started away from; planks lying on each other never share a colour
            foreach (string f in LevelFiles())
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, f)));
                List<string> problems = PlankColours.Problems(L);
                Assert.AreEqual(0, problems.Count, f + ": " + string.Join("; ", problems.ToArray()));
            }
        }

        [Test]
        public void HardLevelIsHarderThanTheLevelsAroundIt()
        {
            // the new brief: every 10th level is a hard level, and the level after it is easier
            var levels = new Dictionary<int, LevelDef>();
            foreach (string f in LevelFiles()) { LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, f))); levels[L.Id] = L; }
            for (int id = 10; id <= 300; id += 10)
            {
                if (!levels.ContainsKey(id)) continue;
                Assert.Greater(levels[id].Difficulty, levels[id - 1].Difficulty, "level " + id + " is harder than " + (id - 1));
                if (levels.ContainsKey(id + 1)) Assert.Less(levels[id + 1].Difficulty, levels[id].Difficulty, "level " + (id + 1) + " is easier than " + id);
            }
        }
    }
}
