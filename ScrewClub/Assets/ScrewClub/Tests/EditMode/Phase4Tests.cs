// Screw Club - Phase 4 tests: levels 31-300, locked screws and keys, rusty screws and chained planks.
// The rules of the new pieces are tested in RuleTests (run by ScrewClubTests.RuleTestsPass); these check the level files.

using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ScrewClub.Core;

namespace ScrewClub.Tests
{
    public sealed class Phase4Tests
    {
        private const string LevelDir = "Assets/ScrewClub/Resources/Levels";

        private static LevelDef Load(int id)
        {
            return LevelDef.FromJson(File.ReadAllText(Path.Combine(LevelDir, "level_" + id.ToString("000") + ".json")));
        }

        private static void Count(LevelDef L, out int locks, out int rusty, out int chains)
        {
            locks = 0; rusty = 0;
            foreach (ScrewDef s in L.Screws) { if (s.IsLocked) locks++; if (s.IsRusty) rusty++; }
            chains = L.Chains.Count;
        }

        [Test]
        public void EachChapterBringsItsPieces()
        {
            for (int id = 1; id <= 300; id++)
            {
                LevelDef L = Load(id);
                int c = (id - 1) / 30 + 1, locks, rusty, chains;
                Count(L, out locks, out rusty, out chains);
                string at = "level " + id + " (chapter " + c + ")";
                switch (c)
                {
                    case 1: case 2: Assert.AreEqual(0, locks + rusty + chains, at + ": no special pieces yet"); break;
                    case 3: Assert.GreaterOrEqual(locks, 1, at); Assert.AreEqual(0, rusty + chains, at); break;
                    case 4: Assert.AreEqual(0, rusty + chains, at); break;
                    case 5: Assert.GreaterOrEqual(rusty, 1, at); Assert.AreEqual(0, locks + chains, at); break;
                    case 6: Assert.GreaterOrEqual(chains, 1, at); Assert.AreEqual(0, locks + rusty, at); break;
                    case 7: Assert.GreaterOrEqual(locks, 1, at); Assert.GreaterOrEqual(rusty, 1, at); Assert.AreEqual(0, chains, at); break;
                    case 8: Assert.GreaterOrEqual(locks, 1, at); Assert.GreaterOrEqual(chains, 1, at); Assert.AreEqual(0, rusty, at); break;
                    case 9: Assert.GreaterOrEqual(rusty, 1, at); Assert.GreaterOrEqual(chains, 1, at); Assert.AreEqual(0, locks, at); break;
                    default:
                        int kinds = (locks > 0 ? 1 : 0) + (rusty > 0 ? 1 : 0) + (chains > 0 ? 1 : 0);
                        Assert.GreaterOrEqual(kinds, 2, at + ": the last chapter mixes the pieces");
                        break;
                }
            }
        }

        [Test]
        public void NewPiecesStartOnSmallEasyLevelsWithATip()
        {
            foreach (int id in new[] { 61, 121, 151 })
            {
                LevelDef L = Load(id);
                Assert.IsFalse(string.IsNullOrEmpty(L.Tip), "level " + id + " explains its new piece");
                int locks, rusty, chains;
                Count(L, out locks, out rusty, out chains);
                Assert.AreEqual(1, locks + rusty + chains, "level " + id + ": just one special piece to learn on");
                Assert.LessOrEqual(L.Difficulty, 4.5, "level " + id + " is an easy start");
            }
            for (int id = 1; id <= 300; id++)
                if (id != 61 && id != 121 && id != 151) Assert.IsTrue(string.IsNullOrEmpty(Load(id).Tip), "only the first level of a new piece has a tip (level " + id + ")");
        }

        [Test]
        public void SpecialPiecesMatterInTheSavedSolution()
        {
            // every locked screw is moved (so its key had to fall first), a rusty level loosens at least one screw, and
            // every chain holds a plank that lost its last screw at some point
            for (int id = 31; id <= 300; id++)
            {
                LevelDef L = Load(id);
                PuzzleState s = PuzzleState.FromLevel(L);
                var lockedMoved = new Dictionary<int, bool>();
                bool anyRusty = false, loosened = false;
                for (int i = 0; i < L.Screws.Length; i++) { if (L.Screws[i].IsLocked) lockedMoved[i] = false; if (L.Screws[i].IsRusty) anyRusty = true; }
                var held = new bool[L.Chains.Count];
                foreach (int[] m in L.Solution.Path)
                {
                    int sc = s.ScrewAt(m[0]);
                    Assert.GreaterOrEqual(sc, 0, "level " + id);
                    if (m[0] == m[1]) loosened = true; else if (lockedMoved.ContainsKey(sc)) lockedMoved[sc] = true;
                    Assert.IsNotNull(s.ApplyAction(sc, m[1]), "level " + id + ": saved move " + m[0] + "->" + m[1]);
                    for (int c = 0; c < L.Chains.Count; c++)
                        foreach (int p in L.Chains[c]) { int only; if (!s.Planks[p].Fallen && s.PinCount(p, out only) == 0) held[c] = true; }
                }
                Assert.IsTrue(s.IsWon, "level " + id + ": the saved solution wins");
                foreach (KeyValuePair<int, bool> kv in lockedMoved) Assert.IsTrue(kv.Value, "level " + id + ": locked screw " + kv.Key + " is used");
                if (anyRusty) Assert.IsTrue(loosened, "level " + id + ": a rusty screw must be loosened");
                for (int c = 0; c < held.Length; c++) Assert.IsTrue(held[c], "level " + id + ": chain " + c + " holds a plank at some point");
            }
        }

        [Test]
        public void EveryLockHasItsKeyOnAnotherPlank()
        {
            for (int id = 31; id <= 300; id++)
            {
                LevelDef L = Load(id);
                var keyPlanks = new HashSet<int>();
                foreach (ScrewDef s in L.Screws)
                {
                    if (!s.IsLocked) continue;
                    Assert.That(s.KeyPlank, Is.InRange(0, L.Planks.Length - 1), "level " + id);
                    Assert.IsTrue(keyPlanks.Add(s.KeyPlank), "level " + id + ": one key per plank");
                }
            }
        }

        [Test]
        public void LevelsGetHarderThroughEachChapter()
        {
            // the average difficulty of a chapter's last ten levels is above its first ten
            for (int c = 2; c <= 10; c++)
            {
                double first = 0, last = 0;
                for (int i = 1; i <= 10; i++) { first += Load((c - 1) * 30 + i).Difficulty; last += Load((c - 1) * 30 + 20 + i).Difficulty; }
                Assert.Greater(last, first, "chapter " + c + " gets harder");
            }
        }
    }
}
