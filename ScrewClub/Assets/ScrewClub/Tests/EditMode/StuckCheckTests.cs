// Screw Club - the "No Moves Left" check that runs in the background after every move.
// Test round 4 (Redmi soak): the old breadth-first check made tens of MB of garbage per move on level 12 and the
// garbage collection froze the game for 1.7 s. The check is now depth first; these tests prove it gives the same
// answers as the old one and stays cheap.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using NUnit.Framework;
using ScrewClub.Core;

namespace ScrewClub.Tests
{
    public sealed class StuckCheckTests
    {
        private const string LevelDir = "Assets/ScrewClub/Resources/Levels";
        private const int Budget = 150000; // GameController.StuckSearchLimit

        private static LevelDef Load(int id)
        {
            return LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, "level_" + id.ToString("000") + ".json")));
        }

        /// <summary>The answer the old breadth-first check gave.</summary>
        private static bool OldAnswer(PuzzleState s, out int states)
        {
            SolveResult r = Solver.Solve(s, Budget, false);
            states = r.States;
            return s.IsWon || r.Solvable || !r.Exhaustive;
        }

        private static List<int[]> LegalMoves(PuzzleState s)
        {
            var l = new List<int[]>();
            List<int> usable = s.UsableHoles();
            for (int sc = 0; sc < s.ScrewHole.Length; sc++)
                foreach (int h in usable) if (s.IsLegalMove(sc, h)) l.Add(new[] { sc, h });
            return l;
        }

        [Test]
        public void SameAnswersAsTheOldCheckInRandomPlay()
        {
            int compared = 0, stuck = 0;
            for (int id = 1; id <= 20; id++)
            {
                LevelDef L = Load(id);
                for (int seed = 1; seed <= 3; seed++)
                {
                    var rng = new Random(id * 100 + seed);
                    PuzzleState s = PuzzleState.FromLevel(L);
                    for (int step = 0; step < 25 && !s.IsWon; step++)
                    {
                        int oldStates, newStates;
                        bool expected = OldAnswer(s, out oldStates);
                        bool got = Solver.CanStillWin(s, Budget, out newStates);
                        Assert.AreEqual(expected, got, "level " + id + " seed " + seed + " step " + step + ": " + s.Key());
                        compared++;
                        if (!got) stuck++;
                        List<int[]> moves = LegalMoves(s);
                        if (moves.Count == 0) break;
                        int[] m = moves[rng.Next(moves.Count)];
                        s.ApplyMove(m[0], m[1]);
                    }
                }
            }
            TestContext.Out.WriteLine("positions compared: " + compared + ", of them stuck: " + stuck);
            Assert.Greater(stuck, 0, "random play should reach some dead ends, or this test proves little");
        }

        [Test]
        public void KnownDeadEndIsStillFound()
        {
            // the moves used in test round 2 to make "No Moves Left" appear on level 12
            LevelDef L = Load(12);
            PuzzleState s = PuzzleState.FromLevel(L);
            foreach (int[] m in new[] { new[] { 0, 10 }, new[] { 2, 11 }, new[] { 3, 12 }, new[] { 7, 3 } })
                Assert.IsNotNull(s.ApplyMove(s.HoleScrew[m[0]], m[1]), "move " + m[0] + "->" + m[1]);
            int n;
            Assert.IsFalse(Solver.CanStillWin(s, Budget, out n), "this position is a dead end");
        }

        [Test]
        public void CheapAlongEverySolution()
        {
            var report = new StringBuilder("level  max positions per check: old (breadth first) -> new (depth first)\n");
            int worstNew = 0;
            for (int id = 1; id <= 20; id++)
            {
                LevelDef L = Load(id);
                PuzzleState s = PuzzleState.FromLevel(L);
                int maxOld = 0, maxNew = 0;
                foreach (int[] m in L.Solution.Path)
                {
                    int o, n;
                    Assert.IsTrue(OldAnswer(s, out o));
                    Assert.IsTrue(Solver.CanStillWin(s, Budget, out n), "level " + id + ": still winnable on the solution path");
                    maxOld = Math.Max(maxOld, o); maxNew = Math.Max(maxNew, n);
                    s.ApplyAction(s.HoleScrew[m[0]], m[1]);
                }
                worstNew = Math.Max(worstNew, maxNew);
                report.AppendFormat("{0,5}  {1,8} -> {2,6}\n", id, maxOld, maxNew);
            }
            TestContext.Out.WriteLine(report.ToString());
            Assert.Less(worstNew, 20000, "the check should stay small on every level");
        }
    }
}
