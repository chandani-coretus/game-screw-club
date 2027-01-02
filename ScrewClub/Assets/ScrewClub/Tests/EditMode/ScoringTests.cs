// Screw Club - scoring and reward rules (stars, replay rewards, hard levels, win streak).
// Boundary values and equivalence classes for the Stage 1 checklist items D, F and G.

using System.IO;
using NUnit.Framework;
using ScrewClub.Core;

namespace ScrewClub.Tests
{
    public sealed class ScoringTests
    {
        private const string LevelDir = "Assets/ScrewClub/Resources/Levels";

        private static LevelDef Load(int id)
        {
            return LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, "level_" + id.ToString("000") + ".json")));
        }

        [Test]
        public void StarsDropExactlyAtTheLimits()
        {
            for (int id = 1; id <= LevelCount(); id++)
            {
                LevelDef L = Load(id);
                int three, two;
                if (L.ThreeStarMoves > 0 && L.TwoStarMoves > 0) { three = L.ThreeStarMoves; two = L.TwoStarMoves; }
                else Scoring.DefaultStarLimits(L.Solution.Moves, out three, out two);
                Assert.Less(three, two, "level " + id + ": 3-star limit must be below the 2-star limit");
                Assert.AreEqual(3, Scoring.StarsForMoves(L, L.Solution.Moves), "level " + id + ": the best solution gets 3 stars");
                Assert.AreEqual(3, Scoring.StarsForMoves(L, three), "level " + id);
                Assert.AreEqual(2, Scoring.StarsForMoves(L, three + 1), "level " + id);
                Assert.AreEqual(2, Scoring.StarsForMoves(L, two), "level " + id);
                Assert.AreEqual(1, Scoring.StarsForMoves(L, two + 1), "level " + id);
                Assert.AreEqual(1, Scoring.StarsForMoves(L, 9999), "level " + id + ": never fewer than 1 star");
            }
        }

        [Test]
        public void Level12StarLimitsMatchPhoneTest()
        {
            // seen on the phone: 3 stars at 13 moves, 2 at 14 and 22, 1 at 23
            LevelDef L = Load(12);
            Assert.AreEqual(3, Scoring.StarsForMoves(L, 13));
            Assert.AreEqual(2, Scoring.StarsForMoves(L, 14));
            Assert.AreEqual(2, Scoring.StarsForMoves(L, 22));
            Assert.AreEqual(1, Scoring.StarsForMoves(L, 23));
        }

        private static int LevelCount()
        {
            return Directory.GetFiles(LevelDir, "level_*.json").Length;
        }

        [Test]
        public void ReplayGivesAQuarterAndNeverLessThanTwo()
        {
            for (int id = 1; id <= LevelCount(); id++)
            {
                LevelDef L = Load(id);
                for (int s = 1; s <= 3; s++)
                {
                    int c = Scoring.CoinsFor(L, s, true), cr = Scoring.CoinsFor(L, s, false);
                    int w = Scoring.WoodFor(L, s, true), wr = Scoring.WoodFor(L, s, false);
                    Assert.AreEqual(System.Math.Max(2, c / 4), cr, "level " + id + " coins");
                    Assert.AreEqual(System.Math.Max(2, w / 4), wr, "level " + id + " wood");
                    Assert.Less(cr, c); Assert.Less(wr, w);
                    if (s > 1) Assert.Greater(c, Scoring.CoinsFor(L, s - 1, true), "more stars, more coins");
                }
            }
        }

        [Test]
        public void HardLevelsPayTwoAndAHalfTimes()
        {
            // every 10th level: 2.5 x the coins and logs of a normal level (rounded half up), no timer
            foreach (int id in new[] { 10, 20, 30 })
            {
                LevelDef normal = Load(id - 1), hard = Load(id);
                Assert.IsTrue(hard.Hard, "level " + id + " is a hard level");
                Assert.IsFalse(normal.Hard);
                Assert.IsFalse(hard.ToJson().Contains("timeLimit"), "hard levels have no timer");
                for (int s = 1; s <= 3; s++)
                {
                    Assert.AreEqual((Scoring.CoinsFor(normal, s, true) * 5 + 1) / 2, Scoring.CoinsFor(hard, s, true), "level " + id + " coins, " + s + " stars");
                    Assert.AreEqual((Scoring.WoodFor(normal, s, true) * 5 + 1) / 2, Scoring.WoodFor(hard, s, true), "level " + id + " logs, " + s + " stars");
                }
            }
            Assert.AreEqual(50, Scoring.CoinsFor(Load(10), 3, true));
            Assert.AreEqual(40, Scoring.WoodFor(Load(10), 3, true));
        }

        [Test]
        public void WinStreakBonus()
        {
            // +5 coins for the 2nd new level won in a row, +10 from the 3rd on; nothing for the first
            Assert.AreEqual(0, Scoring.StreakBonus(0));
            Assert.AreEqual(0, Scoring.StreakBonus(1));
            Assert.AreEqual(5, Scoring.StreakBonus(2));
            Assert.AreEqual(10, Scoring.StreakBonus(3));
            Assert.AreEqual(10, Scoring.StreakBonus(25));
        }

        [Test]
        public void NextAfterAWinIsTheFollowingLevel()
        {
            // first clears and replays both go on in order; the last level goes Home (0)
            Assert.AreEqual(2, Progress.NextAfterWin(1, 20));
            Assert.AreEqual(4, Progress.NextAfterWin(3, 20), "a replay of level 3 goes on to 4, not to the furthest level");
            Assert.AreEqual(20, Progress.NextAfterWin(19, 20));
            Assert.AreEqual(0, Progress.NextAfterWin(20, 20));
            Assert.AreEqual(0, Progress.NextAfterWin(5, 0), "no levels: go Home");
            for (int id = 1; id < 20; id++) Assert.AreEqual(id + 1, Progress.NextAfterWin(id, 20));
        }

        [Test]
        public void NewLevelsMoveThePlayButtonOn()
        {
            // a Phase 1 player who won all 20 levels kept next level 20 (the Play button stays on the last level);
            // with levels 21-30 the Play button and the Level Map must go on to 21, not offer a replay of 20
            var stars = new int[300];
            for (int i = 0; i < 20; i++) stars[i] = 3;
            Assert.AreEqual(20, Progress.CatchUp(20, stars, 20), "only 20 levels: stays on the last one");
            Assert.AreEqual(21, Progress.CatchUp(20, stars, 30), "levels 21-30 arrived: go on to 21");
            Assert.AreEqual(21, Progress.CatchUp(21, stars, 30), "already right: unchanged");
            Assert.AreEqual(1, Progress.CatchUp(1, new int[300], 30), "fresh save: level 1");
            Assert.AreEqual(1, Progress.CatchUp(0, new int[300], 30), "a broken value becomes level 1");
            stars[21] = 2; // a tester jumped ahead and won level 22 first
            Assert.AreEqual(21, Progress.CatchUp(21, stars, 30), "level 21 is not won yet: stays");
            stars[20] = 1;
            Assert.AreEqual(23, Progress.CatchUp(21, stars, 30), "21 and 22 won: on to 23");
            for (int i = 0; i < 30; i++) stars[i] = 3;
            Assert.AreEqual(30, Progress.CatchUp(20, stars, 30), "everything won: stays on the last level, never past it");
            Assert.AreEqual(35, Progress.CatchUp(35, stars, 30), "never moves back (a cloud copy from a build with more levels)");
        }

        [Test]
        public void BrokenLevelFilesAreRejected()
        {
            // negative tests: bad input must not crash the game silently
            Assert.Catch(delegate { LevelDef.FromJson("{ not json"); });
            Assert.Catch(delegate { LevelDef.FromJson(""); });
        }
    }
}
