// Screw Club - automatic solver used by the level checker, the "stuck" check and (later) hints.
// Solve tries every possible move (and, Phase 4, every loosening of a rusty screw: a move written [hole, hole]), breadth first, using the real rules in PuzzleState,
// so the first win it finds uses the fewest possible moves. The "stuck" check (CanStillWin) only needs to know
// whether any win is left, so it searches depth first, which is much cheaper. Boosters are never used.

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
        public List<int[]> Path = new List<int[]>(); // moves as [fromHole, toHole]; [h, h] = loosen the rusty screw in h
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

                List<int[]> actions = s.Actions();
                int legalHere = actions.Count;
                foreach (int[] a in actions)
                {
                    int sc = a[0], h = a[1];
                    PuzzleState c = s.Clone();
                    int from = c.ScrewHole[sc];
                    c.ApplyAction(sc, h);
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
            int explored;
            return CanStillWin(s, maxStates, out explored);
        }

        /// <summary>
        /// Same question, answered depth first: it only has to find *a* win, not the shortest, so it usually stops after a few
        /// hundred positions and keeps only their keys. (The breadth-first <see cref="Solve"/> kept up to the whole budget of
        /// full positions: on level 12 a single check made tens of MB of garbage, and on a slow phone the garbage collection
        /// froze the game for 1.7 s – test round 4.) When no win exists, both explore the same positions, so "stuck" answers
        /// are the same as before.
        /// </summary>
        public static bool CanStillWin(PuzzleState s, int maxStates, out int explored)
        {
            explored = 1;
            if (s.IsWon) return true;
            var seen = new HashSet<string>();
            var stack = new Stack<PuzzleState>();
            PuzzleState root = s.Clone();
            seen.Add(root.Key());
            stack.Push(root);
            while (stack.Count > 0)
            {
                if (seen.Count >= maxStates) { explored = seen.Count; return true; } // unsure: never call the player stuck
                PuzzleState cur = stack.Pop();
                foreach (int[] a in cur.Actions())
                {
                    PuzzleState c = cur.Clone();
                    c.ApplyAction(a[0], a[1]);
                    if (c.IsWon) { explored = seen.Count + 1; return true; }
                    if (seen.Add(c.Key())) stack.Push(c);
                }
            }
            explored = seen.Count;
            return false; // every reachable position was explored and none wins
        }

        /// <summary>
        /// First move of *some* winning line (not always the shortest), found depth first: cheap even on big levels, where
        /// the breadth-first search for the shortest line can need hundreds of thousands of positions (Phase 4 hints).
        /// Null if no win was found within maxStates positions.
        /// </summary>
        public static int[] FirstMoveOfAnyWin(PuzzleState s, int maxStates)
        {
            if (s.IsWon) return null;
            var seen = new HashSet<string>();
            var stack = new Stack<KeyValuePair<PuzzleState, int[]>>();
            PuzzleState root = s.Clone();
            seen.Add(root.Key());
            stack.Push(new KeyValuePair<PuzzleState, int[]>(root, null));
            while (stack.Count > 0 && seen.Count < maxStates)
            {
                KeyValuePair<PuzzleState, int[]> cur = stack.Pop();
                foreach (int[] a in cur.Key.Actions())
                {
                    PuzzleState c = cur.Key.Clone();
                    int from = c.ScrewHole[a[0]];
                    c.ApplyAction(a[0], a[1]);
                    int[] first = cur.Value ?? new[] { from, a[1] };
                    if (c.IsWon) return first;
                    if (seen.Add(c.Key())) stack.Push(new KeyValuePair<PuzzleState, int[]>(c, first));
                }
            }
            return null;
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
