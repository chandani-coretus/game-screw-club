// Screw Club - automatic solver used by the level checker, the "stuck" check and (later) hints.
// It tries every possible move, breadth first, using the real rules in PuzzleState,
// so the first win it finds uses the fewest possible moves. Boosters are never used.

using System;
using System.Collections.Generic;

namespace ScrewClub.Core
{
    public sealed class SolveResult
    {
        public bool Solvable;
        public bool Exhaustive;          // every reachable position was explored
        public bool HitLimit;            // stopped early because of maxStates
        public int States;               // positions explored
        public List<int[]> Path = new List<int[]>(); // moves as [fromHole, toHole]
        public int DeadEndStates = -1;   // positions from which winning is impossible (only if Exhaustive and analysed)
        public double DeadEndShare;      // DeadEndStates / States
        public int FirstMoveChoices;     // legal moves in the start position
        public int GoodFirstMoves;       // first moves that still allow a win (only if analysed)
        public long MinX, MinY, MaxX, MaxY; // area used by every explored position (milli)
    }

    public static class Solver
    {
        /// <summary>Find the shortest solution from a position.</summary>
        /// <param name="analyse">Also count dead ends (needs the whole position graph; slower).</param>
        public static SolveResult Solve(PuzzleState start, int maxStates, bool analyse)
        {
            var res = new SolveResult();
            res.MinX = long.MaxValue; res.MinY = long.MaxValue; res.MaxX = long.MinValue; res.MaxY = long.MinValue;

            var index = new Dictionary<string, int>();
            var states = new List<PuzzleState>();
            var parent = new List<int>();
            var moveFrom = new List<int>();
            var moveTo = new List<int>();
            var won = new List<bool>();
            List<List<int>> children = analyse ? new List<List<int>>() : null;

            Func<PuzzleState, int, int, int, int> add = delegate (PuzzleState s, int par, int from, int to)
            {
                int id = states.Count;
                states.Add(s);
                parent.Add(par);
                moveFrom.Add(from);
                moveTo.Add(to);
                won.Add(s.IsWon);
                if (children != null) children.Add(new List<int>());
                s.ExpandBounds(ref res.MinX, ref res.MinY, ref res.MaxX, ref res.MaxY);
                return id;
            };

            PuzzleState root = start.Clone();
            index[root.Key()] = add(root, -1, -1, -1);
            int firstWin = root.IsWon ? 0 : -1;

            int head = 0;
            while (head < states.Count)
            {
                if (firstWin >= 0 && !analyse) break;
                if (states.Count >= maxStates) { res.HitLimit = true; break; }

                int cur = head++;
                PuzzleState s = states[cur];
                if (won[cur]) continue;

                List<int> usable = s.UsableHoles();
                int legalHere = 0;
                for (int sc = 0; sc < s.ScrewHole.Length; sc++)
                {
                    if (!s.CanLift(sc)) continue;
                    foreach (int h in usable)
                    {
                        if (h == s.ScrewHole[sc]) continue;
                        legalHere++;
                        PuzzleState c = s.Clone();
                        int from = c.ScrewHole[sc];
                        c.ApplyMove(sc, h);
                        string key = c.Key();
                        int existing;
                        if (index.TryGetValue(key, out existing))
                        {
                            if (children != null && !children[cur].Contains(existing)) children[cur].Add(existing);
                            continue;
                        }
                        int id = add(c, cur, from, h);
                        index[key] = id;
                        if (children != null) children[cur].Add(id);
                        if (c.IsWon && firstWin < 0) firstWin = id;
                    }
                }
                if (cur == 0) res.FirstMoveChoices = legalHere;
            }

            res.States = states.Count;
            res.Exhaustive = head >= states.Count && !res.HitLimit;
            res.Solvable = firstWin >= 0;
            if (res.Solvable)
            {
                var path = new List<int[]>();
                for (int n = firstWin; parent[n] >= 0; n = parent[n]) path.Add(new int[] { moveFrom[n], moveTo[n] });
                path.Reverse();
                res.Path = path;
            }

            if (analyse && res.Exhaustive)
            {
                // Walk backwards from every winning position to find which positions can still win.
                int n = states.Count;
                var parents = new List<int>[n];
                for (int i = 0; i < n; i++) parents[i] = new List<int>();
                for (int i = 0; i < n; i++) foreach (int c in children[i]) parents[c].Add(i);
                var canWin = new bool[n];
                var queue = new Queue<int>();
                for (int i = 0; i < n; i++) if (won[i]) { canWin[i] = true; queue.Enqueue(i); }
                while (queue.Count > 0)
                {
                    int c = queue.Dequeue();
                    foreach (int p in parents[c]) if (!canWin[p]) { canWin[p] = true; queue.Enqueue(p); }
                }
                int dead = 0;
                for (int i = 0; i < n; i++) if (!canWin[i]) dead++;
                res.DeadEndStates = dead;
                res.DeadEndShare = n > 0 ? dead / (double)n : 0;
                int good = 0;
                foreach (int c in children[0]) if (canWin[c]) good++;
                res.GoodFirstMoves = good;
            }
            return res;
        }

        /// <summary>
        /// Quick check used during play: can the player still win from here?
        /// Returns true when unsure (search budget used up), so the game never wrongly says "stuck".
        /// </summary>
        public static bool CanStillWin(PuzzleState s, int maxStates)
        {
            if (s.IsWon) return true;
            SolveResult r = Solve(s, maxStates, false);
            if (r.Solvable) return true;
            return !r.Exhaustive;
        }

        /// <summary>Next move of a shortest solution from this position, or null if none was found.</summary>
        public static int[] NextMove(PuzzleState s, int maxStates)
        {
            SolveResult r = Solve(s, maxStates, false);
            if (!r.Solvable || r.Path.Count == 0) return null;
            return r.Path[0];
        }
    }
}
