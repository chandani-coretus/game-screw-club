// Screw Club - rule tests in plain C#.
// Run outside Unity with "LevelChecker selftest", and inside Unity from
// "Screw Club > Run Rule Tests" (or the Test Runner, which calls the same code).

using System;
using System.Collections.Generic;

namespace ScrewClub.Core
{
    public static class RuleTests
    {
        private static int _passed, _failed;
        private static List<string> _log;

        public static List<string> LastLog { get { return _log; } }

        public static bool RunAll()
        {
            _passed = 0; _failed = 0; _log = new List<string>();
            Run("A plank on two screws stays still", TwoScrewsStayStill);
            Run("A plank on one screw swings down and hangs straight", OneScrewSwingsDown);
            Run("A plank with no screws falls and the level is won", NoScrewsFalls);
            Run("Covered hole without a matching plank hole is blocked", CoveredHoleBlocked);
            Run("Covered hole with a matching plank hole is usable and holds the plank", AlignedHoleUsable);
            Run("Hole touched by a plank edge is blocked", EdgeBlocksHole);
            Run("Planks on the same layer stop each other", SameLayerCollides);
            Run("Planks on different layers slide over each other", DifferentLayerPasses);
            Run("A screw stops a swinging plank", ScrewStopsSwing);
            Run("Illegal moves are refused", IllegalMoves);
            Run("Plank balanced on its screw does not turn", BalancedDoesNotTurn);
            Run("A plank resting on another swings on when the other falls", ChainSwing);
            Run("Same moves give identical results (determinism)", Determinism);
            Run("Level file round trip keeps everything", JsonRoundTrip);
            Run("Validator finds overlapping planks", ValidatorOverlap);
            Run("Solver finds the shortest solution", SolverShortest);
            Run("Fixed maths is exact", FixedMathChecks);
            Run("Stars and rewards", StarsAndRewards);
            Run("Phase 4: a locked screw opens when the plank with its key falls", LockedScrewOpens);
            Run("Phase 4: a rusty screw is loosened first, which costs a move", RustyScrewLoosens);
            Run("Phase 4: chained planks fall together", ChainedPlanksFallTogether);
            Run("Phase 4: special pieces survive the level file round trip", SpecialPiecesRoundTrip);
            string summary = "Rule tests: " + _passed + " passed, " + _failed + " failed.";
            _log.Add(summary);
            foreach (string l in _log) Console.WriteLine(l);
            return _failed == 0;
        }

        private static void Run(string name, Action test)
        {
            try { test(); _passed++; _log.Add("  ok    " + name); }
            catch (Exception e) { _failed++; _log.Add("  FAIL  " + name + ": " + e.Message); }
        }

        private static void Assert(bool c, string msg) { if (!c) throw new Exception(msg); }

        // ------------------------------------------------------------------ helpers

        // Builds a level quickly. holes: "x,y x,y ..." ; planks: "layer:x1,y1>x2,y2:holeX,holeY;holeX,holeY"
        private static LevelDef Make(string holes, string[] planks, int[] screws)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("{\"id\":1,\"chapter\":1,\"holes\":[");
            string[] hs = holes.Split(' ');
            for (int i = 0; i < hs.Length; i++) { if (i > 0) sb.Append(','); sb.Append('[').Append(hs[i]).Append(']'); }
            sb.Append("],\"planks\":[");
            for (int i = 0; i < planks.Length; i++)
            {
                string[] parts = planks[i].Split(':');
                if (i > 0) sb.Append(',');
                sb.Append("{\"layer\":").Append(parts[0]).Append(",\"path\":[");
                string[] pts = parts[1].Split('>');
                for (int j = 0; j < pts.Length; j++) { if (j > 0) sb.Append(','); sb.Append('[').Append(pts[j]).Append(']'); }
                sb.Append("],\"holes\":[");
                string[] ph = parts[2].Split(';');
                for (int j = 0; j < ph.Length; j++) { if (j > 0) sb.Append(','); sb.Append('[').Append(ph[j]).Append(']'); }
                sb.Append("]}");
            }
            sb.Append("],\"screws\":[");
            for (int i = 0; i < screws.Length; i++) { if (i > 0) sb.Append(','); sb.Append(screws[i]); }
            sb.Append("]}");
            return LevelDef.FromJson(sb.ToString());
        }

        private static int Find(PuzzleState s, int x, int y)
        {
            for (int h = 0; h < s.Holes.Length; h++) if (s.Holes[h].X == x * 1000L && s.Holes[h].Y == y * 1000L) return h;
            throw new Exception("no hole at " + x + "," + y);
        }

        // ------------------------------------------------------------------ tests

        private static void TwoScrewsStayStill()
        {
            var L = Make("0,5 4,5 0,0 8,8", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            var r = new MoveResult();
            s.Settle(r);
            Assert(r.Falls.Count == 0 && r.Swings.Count == 0, "nothing should move");
            Assert(LevelValidator.Validate(L).Count == 0, "level should be valid: " + string.Join(",", LevelValidator.Validate(L).ToArray()));
        }

        private static void OneScrewSwingsDown()
        {
            // Plank from (0,5) to (4,5); take the left screw away -> hangs from (4,5) straight down.
            var L = Make("0,5 4,5 8,8", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            MoveResult r = s.ApplyMove(0, 2);
            Assert(r != null, "move should be legal");
            Assert(r.Swings.Count == 1, "plank should swing");
            Assert(r.Swings[0].Delta == 90, "plank should turn 90 degrees counter-clockwise, turned " + r.Swings[0].Delta);
            PlankState p = s.Planks[0];
            Assert(p.WorldHoles[1].X == 4000 && p.WorldHoles[1].Y == 5000, "pivot hole must stay on the screw");
            Assert(p.WorldHoles[0].X == 4000 && p.WorldHoles[0].Y == 1000, "far end should hang at (4,1), is " + p.WorldHoles[0]);
            Assert(r.Swings[0].Overswing == Rules.MaxOverswing, "free swing should have overswing room");
        }

        private static void NoScrewsFalls()
        {
            var L = Make("0,5 4,5 8,8 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            s.ApplyMove(0, 2);
            MoveResult r = s.ApplyMove(1, 3);
            Assert(r != null && r.Falls.Count == 1, "plank should fall");
            Assert(r.Won && s.IsWon, "level should be won");
            Assert(s.Moves == 2, "two moves counted");
        }

        private static void CoveredHoleBlocked()
        {
            // Hole (2,5) is under the plank, but the plank has no hole there.
            var L = Make("0,5 4,5 2,5", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            Assert(!s.IsHoleUsable(2), "covered hole must be blocked");
            Assert(s.ApplyMove(0, 2) == null, "move into blocked hole must be refused");
        }

        private static void AlignedHoleUsable()
        {
            var L = Make("0,5 4,5 2,5", new[] { "0:0,5>4,5:0,5;2,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            Assert(s.IsHoleUsable(2), "lined-up hole must be usable");
            MoveResult r = s.ApplyMove(0, 2);
            Assert(r != null, "move should be legal");
            Assert(r.Swings.Count == 0 && r.Falls.Count == 0, "plank is still held by two screws");
        }

        private static void EdgeBlocksHole()
        {
            // Hole at (2,5.5): 0.5 from the plank centre line - under the plank edge.
            var L = LevelDef.FromJson("{\"holes\":[[0,5],[4,5],[2,5.5],[7,7]],\"planks\":[{\"path\":[[0,5],[4,5]],\"holes\":[[0,5],[4,5]]}],\"screws\":[0,1]}");
            var s = PuzzleState.FromLevel(L);
            Assert(!s.IsHoleUsable(2), "hole under the plank edge must be blocked");
            Assert(s.IsHoleUsable(3), "open hole must be usable");
        }

        private static void SameLayerCollides()
        {
            // Plank A hangs from (4,5) once its left screw goes; plank B (same layer) stands in the way.
            var L = Make("0,5 4,5 2,0 2,3 9,9",
                new[] { "0:0,5>4,5:0,5;4,5", "0:2,0>2,3:2,0;2,3" }, new[] { 0, 1, 2, 3 });
            var s = PuzzleState.FromLevel(L);
            Assert(LevelValidator.Validate(L).Count == 0, "valid: " + string.Join(",", LevelValidator.Validate(L).ToArray()));
            MoveResult r = s.ApplyMove(0, 4);
            Assert(r.Swings.Count == 1, "plank A should start to swing");
            Assert(r.Swings[0].HitSomething, "plank A should stop against plank B");
            Assert(r.Swings[0].Delta > 0 && r.Swings[0].Delta < 90, "plank A should stop part way, turned " + r.Swings[0].Delta);
            Assert(r.Swings[0].Overswing == 0, "no overswing when resting on something");
        }

        private static void DifferentLayerPasses()
        {
            // Plank B lies on layer 1 right across plank A's swing path; its screws are out of the way.
            var L = Make("0,5 4,5 -1,1 7,1 9,9",
                new[] { "0:0,5>4,5:0,5;4,5", "1:-1,1>7,1:-1,1;7,1" }, new[] { 0, 1, 2, 3 });
            Assert(LevelValidator.Validate(L).Count == 0, "valid: " + string.Join(",", LevelValidator.Validate(L).ToArray()));
            var s = PuzzleState.FromLevel(L);
            MoveResult r = s.ApplyMove(0, 4);
            Assert(r.Swings.Count == 1 && r.Swings[0].Delta == 90 && !r.Swings[0].HitSomething, "plank A should swing freely past plank B");
            // The same layout with B on layer 0 must stop A.
            var L0 = Make("0,5 4,5 -1,1 7,1 9,9",
                new[] { "0:0,5>4,5:0,5;4,5", "0:-1,1>7,1:-1,1;7,1" }, new[] { 0, 1, 2, 3 });
            var s0 = PuzzleState.FromLevel(L0);
            MoveResult r0 = s0.ApplyMove(0, 4);
            Assert(r0.Swings.Count == 1 && r0.Swings[0].HitSomething, "same layer must collide");
        }

        private static void ScrewStopsSwing()
        {
            // An empty hole at (2,2) gets a screw; the plank swinging from (4,5) hits it.
            var L = Make("0,5 4,5 2,2 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            MoveResult r = s.ApplyMove(0, 2);
            Assert(r.Swings.Count == 1 && r.Swings[0].HitSomething, "screw at (2,2) should stop the plank");
            Assert(s.IsHoleUsable(3), "far hole still usable");
        }

        private static void IllegalMoves()
        {
            var L = Make("0,5 4,5 8,8", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            var s = PuzzleState.FromLevel(L);
            Assert(s.ApplyMove(0, 0) == null, "own hole");
            Assert(s.ApplyMove(0, 1) == null, "occupied hole");
            Assert(s.ApplyMove(0, 99) == null, "missing hole");
            Assert(s.ApplyMove(5, 2) == null, "missing screw");
            Assert(s.Moves == 0, "refused moves are not counted");
        }

        private static void BalancedDoesNotTurn()
        {
            var L = Make("0,5 2,5 4,5 9,9", new[] { "0:0,5>4,5:0,5;2,5;4,5" }, new[] { 0, 1, 2 });
            var s = PuzzleState.FromLevel(L);
            s.ApplyMove(0, 3);
            MoveResult r = s.ApplyMove(2, 0);
            Assert(r != null, "legal (left hole now free)");
            Assert(r.Swings.Count == 0, "plank held in its middle is balanced");
        }

        private static void ChainSwing()
        {
            // Same as SameLayerCollides, then remove plank B: plank A swings on to hang straight.
            var L = Make("0,5 4,5 2,0 2,3 9,9 9,8",
                new[] { "0:0,5>4,5:0,5;4,5", "0:2,0>2,3:2,0;2,3" }, new[] { 0, 1, 2, 3 });
            var s = PuzzleState.FromLevel(L);
            s.ApplyMove(0, 4);
            int screwB1 = s.ScrewAt(2), screwB2 = s.ScrewAt(3);
            s.ApplyMove(screwB1, 5);                 // B now hangs from (2,3) only (already at rest)
            Assert(!s.Planks[1].Fallen, "B still held at the top");
            MoveResult r = s.ApplyMove(screwB2, 0);  // last screw of B goes to the free hole (0,5)
            Assert(r != null, "legal");
            bool bFell = s.Planks[1].Fallen;
            Assert(bFell, "plank B should have fallen");
            Assert(s.Planks[0].Angle == 90, "plank A should now hang straight, angle " + s.Planks[0].Angle);
        }

        private static void Determinism()
        {
            var L = Make("0,5 4,5 2,0 2,3 9,9 9,8 7,2",
                new[] { "0:0,5>4,5:0,5;4,5", "0:2,0>2,3:2,0;2,3", "1:5,1>7,2:5,1;7,2" }, new[] { 0, 1, 2, 3 });
            string a = null;
            for (int run = 0; run < 3; run++)
            {
                var s = PuzzleState.FromLevel(L);
                s.ApplyMove(0, 4);
                s.ApplyMove(s.ScrewAt(2), 5);
                string k = s.Key();
                if (a == null) a = k; else Assert(a == k, "runs differ");
            }
        }

        private static void JsonRoundTrip()
        {
            var L = Make("0,5 4,5 2,0 2,3 9,9", new[] { "0:0,5>4,5:0,5;4,5", "1:2,0>2,3:2,0;2,3" }, new[] { 0, 1, 2, 3 });
            L.Id = 7; L.Hard = true;
            string j = L.ToJson();
            var L2 = LevelDef.FromJson(j);
            Assert(L2.ToJson() == j, "second write differs");
            Assert(L2.Planks[1].Layer == 1 && L2.Holes.Length == 5 && L2.Hard, "fields lost");
            // old files: a Challenge level (with a timer) is read as a hard level, the timer is dropped
            var old = LevelDef.FromJson(j.Replace("\"hard\": true", "\"challenge\": true, \"timeLimit\": 60"));
            Assert(old.Hard && !old.ToJson().Contains("timeLimit"), "old Challenge level not read as hard");
        }

        // ------------------------------------------------------------------ Phase 4: locks, rust, chains

        // Plank A (0,5)-(4,5) carries the key; plank B (7,0)-(7,3) is held by a normal screw and a locked one.
        private static LevelDef LockLevel()
        {
            var L = Make("0,5 4,5 7,0 7,3 9,9 9,8", new[] { "0:0,5>4,5:0,5;4,5", "0:7,0>7,3:7,0;7,3" }, new[] { 0, 1, 2, 3 });
            L.Screws[3].Kind = "locked";
            L.Screws[3].KeyPlank = 0;
            return L;
        }

        private static void LockedScrewOpens()
        {
            LevelDef L = LockLevel();
            Assert(LevelValidator.Validate(L).Count == 0, "valid: " + string.Join(",", LevelValidator.Validate(L).ToArray()));
            var s = PuzzleState.FromLevel(L);
            Assert(s.IsLocked(3) && !s.CanLift(3), "locked screw cannot be lifted");
            foreach (int[] a in s.Actions()) Assert(a[0] != 3, "no action for the locked screw");
            Assert(s.ApplyMove(3, 4) == null, "moving a locked screw is refused");
            string lockedKey = s.Key();
            s.ApplyMove(0, 4);                      // A swings down on (4,5)
            MoveResult r = s.ApplyMove(1, 5);       // A falls with the key
            Assert(r != null && r.Falls.Count == 1, "key plank falls");
            Assert(r.Unlocked.Count == 1 && r.Unlocked[0] == 3, "the lock opens with that move");
            Assert(!s.IsLocked(3) && s.CanLift(3), "the screw can now be lifted");
            Assert(lockedKey.Contains("a"), "a locked screw shows in the solver key");
            // Hammer on the key plank opens the lock too
            var h = PuzzleState.FromLevel(L);
            MoveResult hr = h.RemovePlank(0);
            Assert(hr.Unlocked.Contains(3) && h.CanLift(3), "smashing the key plank opens the lock");
            // Remove Screw works on a locked screw
            var rs = PuzzleState.FromLevel(L);
            Assert(rs.RemoveScrew(3) != null, "Remove Screw takes a locked screw");
            // the solver wins it: drop A first, then B
            SolveResult sol = Solver.Solve(PuzzleState.FromLevel(L), 50000, false);
            Assert(sol.Solvable, "lock level solvable");
            // a locked screw may not hold the plank with its own key
            var bad = Make("0,5 4,5 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            bad.Screws[1].Kind = "locked"; bad.Screws[1].KeyPlank = 0;
            Assert(LevelValidator.Validate(bad).Count > 0, "own-key lock must be reported");
        }

        private static void RustyScrewLoosens()
        {
            var L = Make("0,5 4,5 8,8 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            L.Screws[0].Kind = "rusty";
            Assert(LevelValidator.Validate(L).Count == 0, "valid");
            var s = PuzzleState.FromLevel(L);
            Assert(!s.CanLift(0) && s.CanLoosen(0), "tight rusty screw: loosen only");
            Assert(s.ApplyMove(0, 2) == null, "cannot move before loosening");
            bool found = false;
            foreach (int[] a in s.Actions()) if (a[0] == 0 && a[1] == 0) found = true;
            Assert(found, "loosening is an action [screw, own hole]");
            string before = s.Key();
            MoveResult r = s.ApplyAction(0, 0);
            Assert(r != null && r.Loosened && r.Falls.Count == 0 && r.Swings.Count == 0, "loosen moves nothing");
            Assert(s.Moves == 1 && s.Loose[0] && s.CanLift(0) && !s.CanLoosen(0), "loosened: one move, now liftable");
            Assert(s.Key() != before, "loosening changes the solver key");
            Assert(s.Clone().Loose[0], "clones keep it loose");
            SolveResult sol = Solver.Solve(PuzzleState.FromLevel(L), 50000, false);
            Assert(sol.Solvable && sol.Path.Count == 3, "shortest win: loosen + 2 moves, got " + sol.Path.Count);
            bool loosenStep = false;
            foreach (int[] m in sol.Path) if (m[0] == m[1]) loosenStep = true;
            Assert(loosenStep, "the solution contains the loosening step [h, h]");
        }

        private static void ChainedPlanksFallTogether()
        {
            var L = Make("0,5 4,5 7,0 7,3 9,9 9,8 9,6 9,5", new[] { "0:0,5>4,5:0,5;4,5", "0:7,0>7,3:7,0;7,3" }, new[] { 0, 1, 2, 3 });
            L.Chains.Add(new[] { 0, 1 });
            Assert(LevelValidator.Validate(L).Count == 0, "valid: " + string.Join(",", LevelValidator.Validate(L).ToArray()));
            var s = PuzzleState.FromLevel(L);
            s.ApplyMove(0, 4);                       // A swings on its last screw
            MoveResult r = s.ApplyMove(1, 5);        // A has no screw left, but B (chained) still has two
            Assert(r.Falls.Count == 0 && !s.Planks[0].Fallen, "a chained plank waits for its partner");
            s.ApplyMove(2, 6);
            MoveResult r2 = s.ApplyMove(3, 7);       // B's last screw: both fall
            Assert(r2.Falls.Count == 2 && r2.Won, "both chained planks fall together");
            // Hammer on one plank breaks the chain: the other, with no screw, then falls
            var h = PuzzleState.FromLevel(L);
            h.ApplyMove(0, 4); h.ApplyMove(1, 5);
            MoveResult hr = h.RemovePlank(1);
            Assert(hr.Falls.Count == 2 && h.IsWon, "smashing the partner drops the chain-held plank");
            var two = Make("0,5 4,5 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            two.Chains.Add(new[] { 0, 0 });
            Assert(LevelValidator.Validate(two).Count > 0, "a plank chained to itself must be reported");
        }

        private static void SpecialPiecesRoundTrip()
        {
            LevelDef L = LockLevel();
            L.Screws[0].Kind = "rusty";
            L.Chains.Add(new[] { 0, 1 });
            string j = L.ToJson();
            var L2 = LevelDef.FromJson(j);
            Assert(L2.ToJson() == j, "second write differs");
            Assert(L2.Screws[3].IsLocked && L2.Screws[3].KeyPlank == 0 && L2.Screws[0].IsRusty, "screw kinds lost");
            Assert(L2.Chains.Count == 1 && L2.Chains[0][0] == 0 && L2.Chains[0][1] == 1, "chains lost");
        }

        private static void ValidatorOverlap()
        {
            // Two planks crossing each other on the same layer.
            var L = Make("0,5 4,5 2,3 2,7 9,9", new[] { "0:0,5>4,5:0,5;4,5", "0:2,3>2,7:2,3;2,7" }, new[] { 0, 1, 2, 3 });
            List<string> e = LevelValidator.Validate(L);
            Assert(e.Count > 0, "overlap not found");
            // Parallel planks one unit apart do not touch.
            var ok = Make("0,5 4,5 0,4 4,4 9,9", new[] { "0:0,5>4,5:0,5;4,5", "0:0,4>4,4:0,4;4,4" }, new[] { 0, 1, 2, 3 });
            Assert(LevelValidator.Validate(ok).Count == 0, "parallel planks wrongly reported: " + string.Join(",", LevelValidator.Validate(ok).ToArray()));
        }

        private static void SolverShortest()
        {
            var L = Make("0,5 4,5 8,8 9,9", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            SolveResult r = Solver.Solve(PuzzleState.FromLevel(L), 10000, true);
            Assert(r.Solvable && r.Path.Count == 2, "should need 2 moves, found " + r.Path.Count);
            Assert(r.Exhaustive, "small level should be fully explored");
            Assert(r.DeadEndStates == 0, "no dead ends expected");
        }

        private static void FixedMathChecks()
        {
            long x, y;
            FixedMath.Rotate(3000, 0, 90, out x, out y);
            Assert(x == 0 && y == 3000, "90 degrees");
            FixedMath.Rotate(3000, -2000, 180, out x, out y);
            Assert(x == -3000 && y == 2000, "180 degrees");
            FixedMath.Rotate(-1000, 4000, 270, out x, out y);
            Assert(x == 4000 && y == 1000, "270 degrees");
            Assert(FixedMath.ISqrt(1000000) == 1000 && FixedMath.ISqrt(999999) == 999, "isqrt");
            Assert(FixedMath.NormalizeAngle(-1) == 359 && FixedMath.NormalizeAngle(725) == 5, "angles");
        }

        private static void StarsAndRewards()
        {
            var L = Make("0,5 4,5 8,8", new[] { "0:0,5>4,5:0,5;4,5" }, new[] { 0, 1 });
            L.Solution = new SolutionInfo(); L.Solution.Moves = 4;
            Assert(Scoring.StarsForMoves(L, 4) == 3, "optimal = 3 stars");
            Assert(Scoring.StarsForMoves(L, 6) == 3, "close = 3 stars");
            Assert(Scoring.StarsForMoves(L, 9) == 2, "ok = 2 stars");
            Assert(Scoring.StarsForMoves(L, 30) == 1, "always at least 1 star");
            L.Hard = true;
            Assert(Scoring.CoinsFor(L, 3, true) == 50 && Scoring.WoodFor(L, 3, true) == 40, "hard level pays 2.5 times");
            L.Hard = false;
            Assert(Scoring.StreakBonus(1) == 0 && Scoring.StreakBonus(2) == 5 && Scoring.StreakBonus(3) == 10 && Scoring.StreakBonus(9) == 10, "streak bonus");
            Assert(PlankColours.LookAlike(2, 4) && PlankColours.LookAlike(3, 0) && PlankColours.LookAlike(1, 1) && !PlankColours.LookAlike(5, 2), "look-alike colours");
            Assert(PlankColours.Twin(2) == 4 && PlankColours.Twin(0) == 3 && PlankColours.Twin(1) == -1 && PlankColours.Twin(5) == -1, "look-alike twins");
            {
                // two crossing bars: same tone fails, a look-alike pair fails even far apart, Fix changes one plank
                LevelDef c = LevelDef.FromJson("{\"id\":4,\"holes\":[[0,0],[2,0],[1,-1],[1,1],[6,0],[8,0]]," +
                    "\"planks\":[{\"kind\":\"bar\",\"layer\":0,\"tone\":2,\"path\":[[0,0],[2,0]],\"holes\":[[0,0],[2,0]]}," +
                    "{\"kind\":\"bar\",\"layer\":1,\"tone\":2,\"path\":[[1,-1],[1,1]],\"holes\":[[1,-1],[1,1]]}," +
                    "{\"kind\":\"bar\",\"layer\":0,\"tone\":4,\"path\":[[6,0],[8,0]],\"holes\":[[6,0],[8,0]]}],\"screws\":[0,1,2,3,4]}");
                Assert(PlankColours.Problems(c).Count == 3, "colour problems found: " + PlankColours.Problems(c).Count);
                int fixedCount = PlankColours.Fix(c);
                Assert(PlankColours.Problems(c).Count == 0 && fixedCount == 2, "colour fix (" + fixedCount + " changed)");
            }
            Assert(Scoring.CoinsFor(L, 3, true) > Scoring.CoinsFor(L, 3, false), "replay gives fewer coins");
        }
    }
}
