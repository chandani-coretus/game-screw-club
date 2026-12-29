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
                if (screw < 0 || s.ApplyMove(screw, m[1]) == null) return "illegal move " + m[0] + "->" + m[1];
            }
            return s.IsWon ? "won" : "not won: " + s.Key();
        }

        [Test]
        public void ChallengeEveryTenthLevel()
        {
            foreach (string f in LevelFiles())
            {
                LevelDef L = LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, f)));
                Assert.AreEqual(L.Id % 10 == 0, L.Challenge, f + ": every 10th level (and only those) is a Challenge level");
                if (L.Challenge) Assert.Greater(L.TimeLimitSeconds, 0, f + ": Challenge level needs a time limit");
            }
        }
    }
}
