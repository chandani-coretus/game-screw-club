// Screw Club - scoring and reward rules (stars, replay rewards, Challenge time stars).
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
            for (int id = 1; id <= 20; id++)
            {
                LevelDef L = Load(id);
                if (L.Challenge) continue;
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

        [Test]
        public void ChallengeStarsFromTimeLeft()
        {
            Assert.AreEqual(3, Scoring.StarsForTime(100, 100));
            Assert.AreEqual(3, Scoring.StarsForTime(45, 100));
            Assert.AreEqual(2, Scoring.StarsForTime(44.9, 100));
            Assert.AreEqual(2, Scoring.StarsForTime(20, 100));
            Assert.AreEqual(1, Scoring.StarsForTime(19.9, 100));
            Assert.AreEqual(1, Scoring.StarsForTime(0, 100));
            Assert.AreEqual(3, Scoring.StarsForTime(0, 0), "no limit means full stars");
        }

        [Test]
        public void ReplayGivesAQuarterAndNeverLessThanTwo()
        {
            for (int id = 1; id <= 20; id++)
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
        public void ChallengeLevelsPayMore()
        {
            LevelDef normal = Load(9), challenge = Load(10);
            Assert.IsTrue(challenge.Challenge);
            Assert.AreEqual(Scoring.CoinsFor(normal, 3, true) + 15, Scoring.CoinsFor(challenge, 3, true));
        }

        [Test]
        public void TimeLimitsAreRoundAndGenerous()
        {
            for (int moves = 1; moves <= 40; moves++)
                for (int planks = 1; planks <= 12; planks++)
                {
                    int t = Scoring.DefaultTimeLimit(moves, planks);
                    Assert.AreEqual(0, t % 5);
                    Assert.GreaterOrEqual(t, 25 + moves * 6 + planks * 3);
                }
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
        public void BrokenLevelFilesAreRejected()
        {
            // negative tests: bad input must not crash the game silently
            Assert.Catch(delegate { LevelDef.FromJson("{ not json"); });
            Assert.Catch(delegate { LevelDef.FromJson(""); });
        }
    }
}
