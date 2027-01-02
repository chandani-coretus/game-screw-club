// Screw Club - Phase 3 rules: daily calendar, missions, lucky spin, star chest, skins, shop catalogue, and the boosters'
// effect on the puzzle (Remove Screw, Hammer, Extra Hole, Hint). Plain rules only (ScrewClub.Core).

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ScrewClub.Core;

namespace ScrewClub.Tests
{
    public sealed class Phase3Tests
    {
        private const string LevelDir = "Assets/ScrewClub/Resources/Levels";

        private static LevelDef Load(int id)
        {
            return LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, "level_" + id.ToString("000") + ".json")));
        }

        private static int LevelCount() { return Directory.GetFiles(LevelDir, "level_*.json").Length; }

        // ------------------------------------------------------------------ daily calendar

        [Test]
        public void DailyClaimOncePerDayAndMissingDaysNeverReset()
        {
            Assert.IsTrue(DailyCalendar.CanClaim("", "2027-01-01"), "first ever claim");
            Assert.IsFalse(DailyCalendar.CanClaim("2027-01-01", "2027-01-01"), "same day");
            Assert.IsTrue(DailyCalendar.CanClaim("2027-01-01", "2027-01-02"), "next day");
            Assert.IsTrue(DailyCalendar.CanClaim("2027-01-01", "2027-01-09"), "days missed: still claimable");
            Assert.IsFalse(DailyCalendar.CanClaim("2027-01-05", "2027-01-03"), "clock set back");
            Assert.AreEqual(1, DailyCalendar.Next(0));
            Assert.AreEqual(0, DailyCalendar.Next(6), "after day 7 the calendar starts again");
            Assert.AreEqual(0, DailyCalendar.Clamp(-3));
            Assert.AreEqual(0, DailyCalendar.Clamp(7));
        }

        [Test]
        public void DaySevenGivesTheRareSkinOnceThenCoins()
        {
            Reward first = DailyCalendar.RewardFor(6, false);
            Assert.AreEqual(DailyCalendar.RareSkin, first.Skin);
            Assert.AreEqual(1, first.Boosters[(int)Booster.Hammer]);
            Reward again = DailyCalendar.RewardFor(6, true);
            Assert.IsNull(again.Skin);
            Assert.AreEqual(first.Coins + DailyCalendar.SkinOwnedCoins, again.Coins);
            for (int d = 0; d < DailyCalendar.Length; d++) Assert.IsFalse(DailyCalendar.RewardFor(d, false).IsEmpty, "day " + (d + 1));
        }

        [Test]
        public void DaysBetweenHandlesMonthAndYearEnds()
        {
            Assert.AreEqual(1, Days.Between("2026-12-31", "2027-01-01"));
            Assert.AreEqual(1, Days.Between("2028-02-28", "2028-02-29"));
            Assert.AreEqual(-2, Days.Between("2027-01-03", "2027-01-01"));
        }

        // ------------------------------------------------------------------ missions

        [Test]
        public void MissionsAreStablePerDayAndDifferent()
        {
            var seen = new HashSet<string>();
            for (int d = 1; d <= 28; d++)
            {
                string day = "2027-02-" + d.ToString("00");
                MissionDef[] a = Missions.ForDay(day), b = Missions.ForDay(day);
                Assert.AreEqual(Missions.PerDay, a.Length);
                for (int i = 0; i < a.Length; i++)
                {
                    Assert.AreEqual(a[i].Kind, b[i].Kind, day + ": same missions all day");
                    Assert.AreEqual(a[i].Target, b[i].Target);
                    Assert.Greater(a[i].Target, 0);
                    Assert.That(a[i].Coins, Is.InRange(20, 40));
                    Assert.IsFalse(string.IsNullOrEmpty(a[i].Text));
                    for (int j = 0; j < i; j++) Assert.AreNotEqual(a[i].Kind, a[j].Kind, day + ": three different missions");
                }
                seen.Add(a[0].Kind + "/" + a[1].Kind + "/" + a[2].Kind);
            }
            Assert.Greater(seen.Count, 5, "missions change from day to day");
        }

        // ------------------------------------------------------------------ lucky spin

        [Test]
        public void SpinPicksEveryPrizeByWeight()
        {
            int total = LuckySpin.TotalWeight;
            Assert.AreEqual(100, total, "weights read as percentages");
            var counts = new int[LuckySpin.Prizes.Length];
            int n = 10000;
            for (int i = 0; i < n; i++) counts[LuckySpin.Pick((i + 0.5) / n)]++;
            for (int i = 0; i < counts.Length; i++)
                Assert.AreEqual(LuckySpin.Prizes[i].Weight * n / total, counts[i], 1, "prize " + i);
            Assert.AreEqual(0, LuckySpin.Pick(0));
            Assert.AreEqual(LuckySpin.Prizes.Length - 1, LuckySpin.Pick(0.99999));
            Assert.AreEqual(LuckySpin.Prizes.Length - 1, LuckySpin.Pick(1.0), "a roll of exactly 1 stays in range");
            Assert.IsTrue(LuckySpin.FreeSpinReady("", "2027-01-01"));
            Assert.IsFalse(LuckySpin.FreeSpinReady("2027-01-01", "2027-01-01"));
        }

        // ------------------------------------------------------------------ star chest

        [Test]
        public void StarChestEveryFifteenStars()
        {
            Assert.AreEqual(0, StarChest.Ready(14, 0));
            Assert.AreEqual(1, StarChest.Ready(15, 0));
            Assert.AreEqual(2, StarChest.Ready(30, 0));
            Assert.AreEqual(0, StarChest.Ready(30, 2));
            Assert.AreEqual(0, StarChest.Ready(10, 3), "never negative");
            Assert.AreEqual(14, StarChest.Progress(14, 0));
            Assert.AreEqual(1, StarChest.Progress(31, 2));
            var boosters = new HashSet<int>();
            for (int c = 0; c < 5; c++)
            {
                Reward r = StarChest.RewardFor(c);
                Assert.Greater(r.Coins, 0);
                for (int b = 0; b < Boosters.Count; b++) if (r.Boosters[b] > 0) boosters.Add(b);
            }
            Assert.AreEqual(Boosters.Count, boosters.Count, "five chests in a row give every booster");
        }

        // ------------------------------------------------------------------ skins and shop

        [Test]
        public void SkinsHaveOneDefaultPerKindAndUniqueIds()
        {
            var ids = new HashSet<string>();
            foreach (SkinDef s in Skins.All) Assert.IsTrue(ids.Add(s.Id), "duplicate skin " + s.Id);
            foreach (SkinKind k in new[] { SkinKind.Screw, SkinKind.Wood, SkinKind.Board, SkinKind.Outfit })
            {
                int defaults = 0;
                foreach (SkinDef s in Skins.OfKind(k)) if (s.Default) defaults++;
                Assert.AreEqual(1, defaults, k + ": exactly one starting look");
                Assert.IsTrue(Skins.DefaultOf(k).Default);
            }
            Assert.IsNotNull(Skins.Find(DailyCalendar.RareSkin));
            Assert.IsFalse(Skins.ForSale(Skins.Find(DailyCalendar.RareSkin)), "the rare skin only comes from the chest");
            Assert.IsFalse(Skins.ForSale(Skins.Find("screw_golden")), "the golden skin only comes with the Starter Pack");
            Assert.IsTrue(Skins.ForSale(Skins.Find("screw_brass")));
        }

        [Test]
        public void ShopProductsMatchDecisionSeven()
        {
            string[] ids = { "starter_pack", "coins_600", "coins_1800", "coins_4000", "coins_9000", "coins_20000", "remove_ads", "handy_kit", "pro_toolbox" };
            Assert.AreEqual(ids.Length, ShopCatalog.Products.Length);
            foreach (string id in ids)
            {
                ShopProduct p = ShopCatalog.Find(id);
                Assert.IsNotNull(p, id);
                Assert.IsFalse(p.Reward.IsEmpty, id);
            }
            Assert.IsFalse(ShopCatalog.Find("starter_pack").Consumable);
            Assert.IsFalse(ShopCatalog.Find("remove_ads").Consumable);
            Assert.IsTrue(ShopCatalog.Find("remove_ads").Reward.RemoveAds);
            Assert.AreEqual("screw_golden", ShopCatalog.Find("starter_pack").Reward.Skin);
            Assert.IsNull(ShopCatalog.Find("nope"));
            Assert.AreEqual(Boosters.Count, Boosters.Prices.Length);
            Assert.AreEqual(150, Boosters.Prices[(int)Booster.Hammer], "the strongest booster costs the most");
        }

        // ------------------------------------------------------------------ boosters on the puzzle

        [Test]
        public void RemoveScrewTakesItOffAndPlanksReact()
        {
            for (int id = 1; id <= LevelCount(); id++)
            {
                PuzzleState s = PuzzleState.FromLevel(Load(id));
                int screw = -1;
                for (int i = 0; i < s.ScrewHole.Length; i++) if (s.ScrewHole[i] >= 0) { screw = i; break; }
                int hole = s.ScrewHole[screw];
                MoveResult r = s.RemoveScrew(screw);
                Assert.IsNotNull(r, "level " + id);
                Assert.IsTrue(s.IsScrewRemoved(screw), "level " + id);
                Assert.AreEqual(-1, s.HoleScrew[hole], "level " + id + ": its hole is empty");
                Assert.IsFalse(s.CanLift(screw), "level " + id + ": a removed screw cannot be moved");
                Assert.IsNull(s.RemoveScrew(screw), "level " + id + ": not twice");
                PuzzleState c = s.Clone();
                Assert.IsTrue(c.IsScrewRemoved(screw), "level " + id + ": undo copies keep it removed");
            }
        }

        [Test]
        public void HammerDropsThePlankAndLevelsStayWinnable()
        {
            for (int id = 1; id <= LevelCount(); id++)
            {
                PuzzleState s = PuzzleState.FromLevel(Load(id));
                int top = 0;
                for (int i = 1; i < s.Planks.Length; i++) if (s.Level.Planks[i].Layer > s.Level.Planks[top].Layer) top = i;
                MoveResult r = s.RemovePlank(top);
                Assert.IsNotNull(r, "level " + id);
                Assert.IsTrue(s.Planks[top].Fallen, "level " + id);
                Assert.IsNull(s.RemovePlank(top), "level " + id + ": a fallen plank cannot be hit");
                if (s.IsWon) continue;
                Assert.IsTrue(Solver.CanStillWin(s, 400000), "level " + id + ": still winnable after the Hammer on the top plank");
            }
        }

        [Test]
        public void ExtraHoleFindsAFreeSpotInEveryLevel()
        {
            for (int id = 1; id <= LevelCount(); id++)
            {
                LevelDef L = Load(id);
                PuzzleState s = PuzzleState.FromLevel(L);
                long minX, minY, maxX, maxY;
                if (L.Frame != null && L.Frame.Length == 4) { minX = L.Frame[0]; minY = L.Frame[1]; maxX = L.Frame[2]; maxY = L.Frame[3]; }
                else { minX = minY = long.MaxValue; maxX = maxY = long.MinValue; s.ExpandBounds(ref minX, ref minY, ref maxX, ref maxY); }
                Pt spot;
                Assert.IsTrue(s.FindExtraHoleSpot(minX, minY, maxX, maxY, out spot), "level " + id + ": room for an extra hole");
                int before = s.Holes.Length;
                int h = s.AddHole(spot);
                Assert.AreEqual(before, h);
                Assert.AreEqual(before + 1, s.Holes.Length);
                Assert.AreEqual(-1, s.HoleScrew[h], "level " + id + ": the new hole is empty");
                Assert.AreEqual(before, PuzzleState.FromLevel(L).Holes.Length, "level " + id + ": the level itself is unchanged");
                // the new hole is clear of the other holes
                for (int i = 0; i < before; i++)
                {
                    long dx = s.Holes[i].X - spot.X, dy = s.Holes[i].Y - spot.Y;
                    Assert.GreaterOrEqual(dx * dx + dy * dy, 900L * 900L, "level " + id + ": hole " + i + " too close");
                }
            }
        }

        [Test]
        public void HintIsTheFirstMoveOfAWinningLine()
        {
            foreach (int id in new[] { 1, 5, 12, 20, 30, 61, 121, 151, 209 }) // 61, 121, 151: lock, rust, chain; 209: locks + rust
            {
                if (id > LevelCount()) continue;
                PuzzleState s = PuzzleState.FromLevel(Load(id));
                int steps = 0;
                while (!s.IsWon && steps < 80)
                {
                    int[] m = Solver.NextMove(s, 400000);
                    Assert.IsNotNull(m, "level " + id + " step " + steps);
                    int screw = s.HoleScrew[m[0]];
                    Assert.GreaterOrEqual(screw, 0, "level " + id + ": the hint starts at a screw");
                    Assert.IsNotNull(s.ApplyAction(screw, m[1]), "level " + id + ": the hinted move is legal");
                    steps++;
                }
                Assert.IsTrue(s.IsWon, "level " + id + ": following hints wins");
            }
        }
    }
}
