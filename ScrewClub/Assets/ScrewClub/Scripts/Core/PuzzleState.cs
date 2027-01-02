// Screw Club - the puzzle rules.
//
// A move = take one screw out of its hole and screw it into another usable hole.
// After each move the rules decide, using whole numbers only:
//   * planks held by no screw fall off,
//   * planks held by exactly one screw swing around it until they hang at rest
//     or touch something on their own layer (or a screw),
//   * planks held by two or more screws stay still.
// The Unity side only animates these results; it never decides where things end up.
//
// Phase 4 adds three special pieces:
//   * locked screws cannot be lifted while the plank carrying their key is on the board (the key drops with it);
//   * rusty screws are stuck: the first tap loosens one (that costs a move), then it is a normal screw;
//   * chained planks fall together: a chained plank with no screw left stays where it is while the plank it is
//     chained to is still on the board (it can still block holes). It does not swing: only screws make planks swing.

using System;
using System.Collections.Generic;
using System.Text;

namespace ScrewClub.Core
{
    public static class Rules
    {
        /// <summary>Half the width of a plank (0.4 grid units).</summary>
        public const long PlankHalfWidth = 400;
        /// <summary>Radius of a screw head (0.26 grid units).</summary>
        public const long ScrewRadius = 260;
        /// <summary>A plank this close to a hole blocks it, unless it has a hole lined up there.</summary>
        public const long BlockRadius = PlankHalfWidth + ScrewRadius;
        /// <summary>How close a plank hole must be to a board hole to count as lined up.</summary>
        public const long AlignTolerance = 60;
        /// <summary>Planks on the same layer may not come closer than this (centre line to centre line).</summary>
        public const long PlankContact = 2 * PlankHalfWidth;
        /// <summary>The furthest a plank may swing past its resting angle in the animation.</summary>
        public const int MaxOverswing = 14;
    }

    public sealed class PlankState
    {
        public bool Fallen;
        public int Angle;          // degrees, counter-clockwise, 0 = as placed in the level
        public long Tx, Ty;        // translation (milli)
        public Seg[] WorldSegs;    // shape in board coordinates (never changed in place)
        public Pt[] WorldHoles;    // holes in board coordinates (never changed in place)
        public int[] Aligned;      // per plank hole: the board hole it lines up with, or -1 (never changed in place)

        public PlankState Clone()
        {
            var c = new PlankState();
            c.Fallen = Fallen; c.Angle = Angle; c.Tx = Tx; c.Ty = Ty;
            c.WorldSegs = WorldSegs; c.WorldHoles = WorldHoles; c.Aligned = Aligned;
            return c;
        }
    }

    public sealed class PlankSwing
    {
        public int Plank;
        public int PivotScrew;
        public Pt Pivot;
        public int FromAngle;
        public int ToAngle;
        public int Delta;          // signed degrees actually turned (+ = counter-clockwise)
        public int Overswing;      // free degrees past the rest angle, for a natural looking swing (0 if it rests against something)
        public bool HitSomething;  // true if it stopped against a plank or screw
    }

    public sealed class PlankFall
    {
        public int Plank;
        public int Angle;
        public long Tx, Ty;
    }

    public sealed class MoveResult
    {
        public int Screw;
        public int FromHole;
        public int ToHole;
        public List<PlankFall> Falls = new List<PlankFall>();
        public List<PlankSwing> Swings = new List<PlankSwing>();
        public bool Won;
        /// <summary>Phase 4: the action only loosened a rusty screw (FromHole == ToHole, nothing else moved).</summary>
        public bool Loosened;
        /// <summary>Phase 4: locked screws whose key fell off the board with this action (their locks open).</summary>
        public List<int> Unlocked = new List<int>();
    }

    public sealed class PuzzleState
    {
        public LevelDef Level;
        public Pt[] Holes;          // board holes (a booster may add more later)
        public int[] ScrewHole;     // per screw: the hole it is in
        public int[] HoleScrew;     // per hole: the screw in it, or -1
        public PlankState[] Planks;
        public int Moves;
        public bool[] Loose;        // per screw: a rusty screw that has been loosened (Phase 4)
        private int[][] _chainPartners; // per plank: the planks chained to it (shared: never changed)

        private PuzzleState() { }

        public static PuzzleState FromLevel(LevelDef level)
        {
            var s = new PuzzleState();
            s.Level = level;
            s.Holes = (Pt[])level.Holes.Clone();
            s.ScrewHole = new int[level.Screws.Length];
            s.HoleScrew = new int[level.Holes.Length];
            for (int i = 0; i < s.HoleScrew.Length; i++) s.HoleScrew[i] = -1;
            for (int i = 0; i < level.Screws.Length; i++)
            {
                int h = level.Screws[i].Hole;
                if (h < 0 || h >= level.Holes.Length) throw new FormatException("Screw " + (i + 1) + " is in a hole that does not exist");
                if (s.HoleScrew[h] != -1) throw new FormatException("Two screws share hole " + h);
                s.ScrewHole[i] = h;
                s.HoleScrew[h] = i;
            }
            s.Planks = new PlankState[level.Planks.Length];
            for (int i = 0; i < level.Planks.Length; i++)
            {
                var p = new PlankState();
                s.Planks[i] = p;
                s.SetPose(i, 0, 0, 0);
            }
            s.Loose = new bool[level.Screws.Length];
            var partners = new List<int>[level.Planks.Length];
            for (int i = 0; i < partners.Length; i++) partners[i] = new List<int>();
            foreach (int[] c in level.Chains)
            {
                if (c == null || c.Length != 2 || c[0] == c[1]) throw new FormatException("A chain must join two different planks");
                if (c[0] < 0 || c[1] < 0 || c[0] >= partners.Length || c[1] >= partners.Length) throw new FormatException("A chain joins a plank that does not exist");
                if (!partners[c[0]].Contains(c[1])) partners[c[0]].Add(c[1]);
                if (!partners[c[1]].Contains(c[0])) partners[c[1]].Add(c[0]);
            }
            s._chainPartners = new int[partners.Length][];
            for (int i = 0; i < partners.Length; i++) s._chainPartners[i] = partners[i].ToArray();
            return s;
        }

        public PuzzleState Clone()
        {
            var c = new PuzzleState();
            c.Level = Level;
            c.Holes = Holes;                       // shared: never changed in place
            c.ScrewHole = (int[])ScrewHole.Clone();
            c.HoleScrew = (int[])HoleScrew.Clone();
            c.Planks = new PlankState[Planks.Length];
            for (int i = 0; i < Planks.Length; i++) c.Planks[i] = Planks[i].Clone();
            c.Moves = Moves;
            c.Loose = (bool[])Loose.Clone();
            c._chainPartners = _chainPartners;
            return c;
        }

        public bool IsWon
        {
            get
            {
                foreach (PlankState p in Planks) if (!p.Fallen) return false;
                return true;
            }
        }

        public int PlanksLeft
        {
            get
            {
                int n = 0;
                foreach (PlankState p in Planks) if (!p.Fallen) n++;
                return n;
            }
        }

        // ------------------------------------------------------------------ geometry

        private void SetPose(int plank, int angle, long tx, long ty)
        {
            PlankDef def = Level.Planks[plank];
            PlankState st = Planks[plank];
            st.Angle = FixedMath.NormalizeAngle(angle);
            st.Tx = tx; st.Ty = ty;
            st.WorldSegs = TransformSegs(def.Segments, st.Angle, tx, ty);
            st.WorldHoles = TransformPts(def.Holes, st.Angle, tx, ty);
            st.Aligned = AlignHoles(st.WorldHoles);
        }

        /// <summary>For each plank hole, the board hole it lines up with (or -1).</summary>
        private int[] AlignHoles(Pt[] worldHoles)
        {
            var r = new int[worldHoles.Length];
            for (int i = 0; i < worldHoles.Length; i++)
            {
                r[i] = -1;
                for (int h = 0; h < Holes.Length; h++)
                {
                    if (worldHoles[i].Near(Holes[h], Rules.AlignTolerance)) { r[i] = h; break; }
                }
            }
            return r;
        }

        /// <summary>Call after board holes were added (Extra Hole booster) so planks notice newly lined-up holes.</summary>
        public void RefreshAlignment()
        {
            foreach (PlankState p in Planks) p.Aligned = AlignHoles(p.WorldHoles);
        }

        private static Pt Transform(Pt p, int angle, long tx, long ty)
        {
            long rx, ry;
            FixedMath.Rotate(p.X, p.Y, angle, out rx, out ry);
            return new Pt(rx + tx, ry + ty);
        }

        private static Seg[] TransformSegs(Seg[] src, int angle, long tx, long ty)
        {
            var r = new Seg[src.Length];
            for (int i = 0; i < src.Length; i++) r[i] = new Seg(Transform(src[i].A, angle, tx, ty), Transform(src[i].B, angle, tx, ty));
            return r;
        }

        private static Pt[] TransformPts(Pt[] src, int angle, long tx, long ty)
        {
            var r = new Pt[src.Length];
            for (int i = 0; i < src.Length; i++) r[i] = Transform(src[i], angle, tx, ty);
            return r;
        }

        /// <summary>True if the plank (as it is now) comes within r of point p.</summary>
        public bool PlankNear(int plank, Pt p, long r)
        {
            foreach (Seg s in Planks[plank].WorldSegs) if (Geometry.PointNearSegment(p, s, r)) return true;
            return false;
        }

        /// <summary>True if the plank has one of its holes lined up with point p.</summary>
        public bool PlankHasHoleAt(int plank, Pt p)
        {
            foreach (Pt h in Planks[plank].WorldHoles) if (h.Near(p, Rules.AlignTolerance)) return true;
            return false;
        }

        /// <summary>Is this plank held by the screw in this hole?</summary>
        public bool IsPinnedBy(int plank, int hole)
        {
            if (Planks[plank].Fallen) return false;
            foreach (int a in Planks[plank].Aligned) if (a == hole) return true;
            return false;
        }

        /// <summary>Number of screws holding a plank; 'onlyScrew' is set when there is exactly one.</summary>
        public int PinCount(int plank, out int onlyScrew)
        {
            onlyScrew = -1;
            int n = 0;
            if (Planks[plank].Fallen) return 0;
            foreach (int a in Planks[plank].Aligned)
            {
                if (a < 0) continue;
                int s = HoleScrew[a];
                if (s >= 0) { n++; onlyScrew = s; }
            }
            if (n != 1) onlyScrew = -1;
            return n;
        }

        // ------------------------------------------------------------------ rules: holes

        /// <summary>
        /// A hole can take a screw if it is empty and every plank over it (or touching its
        /// edge) has its own hole lined up at that spot.
        /// </summary>
        public bool IsHoleUsable(int hole)
        {
            if (hole < 0 || hole >= Holes.Length) return false;
            if (HoleScrew[hole] != -1) return false;
            Pt p = Holes[hole];
            for (int i = 0; i < Planks.Length; i++)
            {
                if (Planks[i].Fallen) continue;
                if (!PlankNear(i, p, Rules.BlockRadius)) continue;
                if (!IsPinnedBy(i, hole)) return false;
            }
            return true;
        }

        public List<int> UsableHoles()
        {
            var l = new List<int>();
            for (int h = 0; h < Holes.Length; h++) if (IsHoleUsable(h)) l.Add(h);
            return l;
        }

        /// <summary>Is this screw still on the board?</summary>
        public bool OnBoard(int screw) { return screw >= 0 && screw < ScrewHole.Length && ScrewHole[screw] >= 0; }

        /// <summary>Phase 4: a locked screw whose key is still on the board (on its plank).</summary>
        public bool IsLocked(int screw)
        {
            ScrewDef d = Level.Screws[screw];
            return d.IsLocked && d.KeyPlank >= 0 && d.KeyPlank < Planks.Length && !Planks[d.KeyPlank].Fallen;
        }

        /// <summary>Phase 4: a rusty screw not loosened yet.</summary>
        public bool IsTightRusty(int screw) { return Level.Screws[screw].IsRusty && !Loose[screw]; }

        /// <summary>Can this screw be lifted? It must be on the board, not locked and not a tight rusty screw.</summary>
        public bool CanLift(int screw)
        {
            return OnBoard(screw) && !IsLocked(screw) && !IsTightRusty(screw);
        }

        /// <summary>Phase 4: can this rusty screw be loosened now (on the board, tight, not also locked)?</summary>
        public bool CanLoosen(int screw)
        {
            return OnBoard(screw) && IsTightRusty(screw) && !IsLocked(screw);
        }

        /// <summary>Planks chained to this plank (Phase 4).</summary>
        public int[] ChainPartners(int plank) { return _chainPartners[plank]; }

        /// <summary>True if the Remove Screw booster took this screw off the board.</summary>
        public bool IsScrewRemoved(int screw) { return screw >= 0 && screw < ScrewHole.Length && ScrewHole[screw] < 0; }

        // ------------------------------------------------------------------ boosters (Phase 3)
        // Boosters change the position but are not moves: the move count (and so the stars) stays as it is.

        /// <summary>Remove Screw booster: takes a screw off the board for good; the planks it held react. Null if not allowed.</summary>
        public MoveResult RemoveScrew(int screw)
        {
            if (!OnBoard(screw)) return null;   // works on locked and rusty screws too
            bool[] locked = LockedNow();
            var r = new MoveResult();
            r.Screw = screw;
            r.FromHole = ScrewHole[screw];
            r.ToHole = -1;
            HoleScrew[r.FromHole] = -1;
            ScrewHole[screw] = -1;
            Settle(r);
            NoteUnlocked(locked, r);
            r.Won = IsWon;
            return r;
        }

        /// <summary>Hammer booster: smashes a plank off the board; planks that leaned on nothing else react. Null if not allowed.</summary>
        public MoveResult RemovePlank(int plank)
        {
            if (plank < 0 || plank >= Planks.Length || Planks[plank].Fallen) return null;
            bool[] locked = LockedNow();
            var r = new MoveResult();
            r.Screw = -1;
            r.FromHole = -1;
            r.ToHole = -1;
            PlankState st = Planks[plank];
            st.Fallen = true;
            var f = new PlankFall();
            f.Plank = plank; f.Angle = st.Angle; f.Tx = st.Tx; f.Ty = st.Ty;
            r.Falls.Add(f);
            Settle(r);
            NoteUnlocked(locked, r);
            r.Won = IsWon;
            return r;
        }

        /// <summary>Extra Hole booster: adds an empty board hole at p. Returns its index.</summary>
        public int AddHole(Pt p)
        {
            var holes = new Pt[Holes.Length + 1];
            Array.Copy(Holes, holes, Holes.Length);
            holes[Holes.Length] = p;
            Holes = holes;                                  // a new array: clones made earlier keep the old one
            var hs = new int[HoleScrew.Length + 1];
            Array.Copy(HoleScrew, hs, HoleScrew.Length);
            hs[HoleScrew.Length] = -1;
            HoleScrew = hs;
            RefreshAlignment();
            return Holes.Length - 1;
        }

        /// <summary>
        /// Where the Extra Hole booster puts its hole: a free spot inside the level's area (a whole or half grid point),
        /// at least one grid unit from every hole and clear of every plank, as close as possible to the middle of the planks
        /// still on the board. Returns false if there is no free spot.
        /// </summary>
        public bool FindExtraHoleSpot(long minX, long minY, long maxX, long maxY, out Pt spot)
        {
            spot = new Pt(0, 0);
            long cx = 0, cy = 0; int n = 0;
            foreach (PlankState ps in Planks)
            {
                if (ps.Fallen) continue;
                foreach (Seg sg in ps.WorldSegs) { cx += (sg.A.X + sg.B.X) / 2; cy += (sg.A.Y + sg.B.Y) / 2; n++; }
            }
            if (n == 0) return false;
            cx /= n; cy /= n;
            long best = long.MaxValue;
            bool found = false;
            const long step = 500, minGap = 1000;
            for (long x = (minX / step) * step; x <= maxX; x += step)
            {
                for (long y = (minY / step) * step; y <= maxY; y += step)
                {
                    if (x < minX + 300 || x > maxX - 300 || y < minY + 300 || y > maxY - 300) continue;
                    var p = new Pt(x, y);
                    bool clear = true;
                    foreach (Pt h in Holes) if (h.Near(p, minGap - 1)) { clear = false; break; }
                    if (!clear) continue;
                    for (int i = 0; i < Planks.Length && clear; i++)
                        if (!Planks[i].Fallen && PlankNear(i, p, Rules.BlockRadius)) clear = false;
                    for (int sc = 0; sc < ScrewHole.Length && clear; sc++)
                        if (ScrewHole[sc] >= 0 && Holes[ScrewHole[sc]].Near(p, minGap - 1)) clear = false;
                    if (!clear) continue;
                    long d = (x - cx) * (x - cx) / 1000 + (y - cy) * (y - cy) / 1000;
                    if (d < best) { best = d; spot = p; found = true; }
                }
            }
            return found;
        }

        public bool IsLegalMove(int screw, int toHole)
        {
            if (!CanLift(screw)) return false;
            if (toHole == ScrewHole[screw]) return false;
            return IsHoleUsable(toHole);
        }

        // ------------------------------------------------------------------ rules: a move

        /// <summary>
        /// Every action possible now, as [screw, toHole]: moves of liftable screws to usable holes, and (Phase 4) loosening a
        /// tight rusty screw, written with toHole = the screw's own hole. Used by the solver, the stuck check and the Hint.
        /// </summary>
        public List<int[]> Actions()
        {
            var l = new List<int[]>();
            List<int> usable = UsableHoles();
            for (int sc = 0; sc < ScrewHole.Length; sc++)
            {
                if (CanLoosen(sc)) { l.Add(new[] { sc, ScrewHole[sc] }); continue; }
                if (!CanLift(sc)) continue;
                foreach (int h in usable) if (h != ScrewHole[sc]) l.Add(new[] { sc, h });
            }
            return l;
        }

        /// <summary>Applies an action from <see cref="Actions"/>: a move, or loosening when toHole is the screw's own hole.</summary>
        public MoveResult ApplyAction(int screw, int toHole)
        {
            if (OnBoard(screw) && toHole == ScrewHole[screw]) return Loosen(screw);
            return ApplyMove(screw, toHole);
        }

        /// <summary>Phase 4: the first tap on a rusty screw loosens it. It stays in its hole; this counts as a move.</summary>
        public MoveResult Loosen(int screw)
        {
            if (!CanLoosen(screw)) return null;
            Loose[screw] = true;
            Moves++;
            var r = new MoveResult();
            r.Screw = screw;
            r.FromHole = ScrewHole[screw];
            r.ToHole = ScrewHole[screw];
            r.Loosened = true;
            r.Won = IsWon;
            return r;
        }

        /// <summary>Moves a screw and lets the planks react. Returns null if the move is not allowed.</summary>
        public MoveResult ApplyMove(int screw, int toHole)
        {
            if (!IsLegalMove(screw, toHole)) return null;
            bool[] locked = LockedNow();
            var r = new MoveResult();
            r.Screw = screw;
            r.FromHole = ScrewHole[screw];
            r.ToHole = toHole;
            HoleScrew[r.FromHole] = -1;
            HoleScrew[toHole] = screw;
            ScrewHole[screw] = toHole;
            Moves++;
            Settle(r);
            NoteUnlocked(locked, r);
            r.Won = IsWon;
            return r;
        }

        private bool[] LockedNow()
        {
            var l = new bool[ScrewHole.Length];
            for (int sc = 0; sc < l.Length; sc++) l[sc] = OnBoard(sc) && IsLocked(sc);
            return l;
        }

        private void NoteUnlocked(bool[] lockedBefore, MoveResult r)
        {
            for (int sc = 0; sc < lockedBefore.Length; sc++)
                if (lockedBefore[sc] && OnBoard(sc) && !IsLocked(sc)) r.Unlocked.Add(sc);
        }

        /// <summary>
        /// Phase 4 chains: which planks stay on the board this pass. A plank stays if a screw holds it, or if it is chained
        /// (directly or through other chained planks) to a plank on the board that a screw holds.
        /// </summary>
        private bool[] Anchored()
        {
            var a = new bool[Planks.Length];
            var queue = new Queue<int>();
            for (int i = 0; i < Planks.Length; i++)
            {
                int only;
                if (!Planks[i].Fallen && PinCount(i, out only) > 0) { a[i] = true; queue.Enqueue(i); }
            }
            while (queue.Count > 0)
            {
                int i = queue.Dequeue();
                foreach (int j in _chainPartners[i])
                    if (!a[j] && !Planks[j].Fallen) { a[j] = true; queue.Enqueue(j); }
            }
            return a;
        }

        /// <summary>Lets planks fall and swing until nothing moves any more.</summary>
        public void Settle(MoveResult r)
        {
            var swingByPlank = new Dictionary<int, PlankSwing>();
            for (int pass = 0; pass < 64; pass++)
            {
                bool changed = false;

                bool[] anchored = Anchored();
                for (int i = 0; i < Planks.Length; i++)
                {
                    if (Planks[i].Fallen) continue;
                    if (!anchored[i])
                    {
                        PlankState st = Planks[i];
                        st.Fallen = true;
                        if (r != null)
                        {
                            var f = new PlankFall();
                            f.Plank = i; f.Angle = st.Angle; f.Tx = st.Tx; f.Ty = st.Ty;
                            r.Falls.Add(f);
                        }
                        changed = true;
                    }
                }

                for (int i = 0; i < Planks.Length; i++)
                {
                    if (Planks[i].Fallen) continue;
                    int only;
                    if (PinCount(i, out only) != 1) continue;
                    int from = Planks[i].Angle;
                    bool hit;
                    int over;
                    int delta = SwingToRest(i, only, out hit, out over);
                    if (delta == 0) continue;
                    changed = true;
                    if (r == null) continue;
                    PlankSwing sw;
                    if (!swingByPlank.TryGetValue(i, out sw))
                    {
                        sw = new PlankSwing();
                        sw.Plank = i;
                        sw.PivotScrew = only;
                        sw.Pivot = Holes[ScrewHole[only]];
                        sw.FromAngle = from;
                        swingByPlank[i] = sw;
                        r.Swings.Add(sw);
                    }
                    sw.Delta += delta;
                    sw.ToAngle = Planks[i].Angle;
                    sw.HitSomething = hit;
                    sw.Overswing = over;
                }

                if (!changed) return;
            }
        }

        /// <summary>Degrees per collision-check step while sweeping (contact is then found to the degree).</summary>
        private const int SweepStep = 3;

        // Height of the plank's balance point for a given angle (bigger = higher), Q14 scale.
        private static long ComHeight(long cx, long cy, int angle)
        {
            return FixedMath.Sin(angle) * cx + FixedMath.Cos(angle) * cy;
        }

        /// <summary>
        /// Turns a plank that hangs on one screw towards its lowest (resting) angle, one degree
        /// at a time, stopping early if it would touch a plank on its own layer or any screw.
        /// Returns the signed number of degrees turned.
        /// </summary>
        private int SwingToRest(int plank, int pivotScrew, out bool hit, out int overswing)
        {
            hit = false;
            overswing = 0;
            PlankDef def = Level.Planks[plank];
            PlankState st = Planks[plank];
            Pt pivot = Holes[ScrewHole[pivotScrew]];

            // Which of the plank's own holes sits on the pivot?
            int pivotHole = -1;
            int pivotBoardHole = ScrewHole[pivotScrew];
            for (int h = 0; h < st.Aligned.Length; h++)
            {
                if (st.Aligned[h] == pivotBoardHole) { pivotHole = h; break; }
            }
            if (pivotHole < 0) return 0;
            Pt lp = def.Holes[pivotHole];

            long cx = def.CenterOfMass.X - lp.X, cy = def.CenterOfMass.Y - lp.Y;
            if (FixedMath.Abs(cx) <= 2 && FixedMath.Abs(cy) <= 2) return 0; // balanced exactly on the screw

            int k = st.Angle;
            long f0 = ComHeight(cx, cy, k), fp = ComHeight(cx, cy, k + 1), fm = ComHeight(cx, cy, k - 1);
            int dir = 0;
            if (fp < f0 && fp <= fm) dir = 1;
            else if (fm < f0) dir = -1;
            if (dir == 0) return 0;

            // 1) How far would it turn with nothing in the way? (until the balance point is lowest)
            int target = 0;
            while (target < FixedMath.AngleSteps - 1)
            {
                if (ComHeight(cx, cy, k + dir * (target + 1)) >= ComHeight(cx, cy, k + dir * target)) break;
                target++;
            }
            if (target == 0) return 0;

            // 2) Sweep towards it in steps of SweepStep degrees. Steps are small enough that a plank
            //    cannot jump over a screw or another plank. On contact, go back and creep forward
            //    one degree at a time to find the exact resting angle.
            int moved = 0;
            while (moved < target)
            {
                int step = target - moved < SweepStep ? target - moved : SweepStep;
                if (!Collides(plank, PoseSegs(def, lp, pivot, k + dir * (moved + step)), pivotScrew))
                {
                    moved += step;
                    continue;
                }
                int fine = 1;
                while (fine < step && !Collides(plank, PoseSegs(def, lp, pivot, k + dir * (moved + fine)), pivotScrew)) fine++;
                moved += fine - 1;
                hit = true;
                break;
            }
            if (moved == 0) return 0;
            k += dir * moved;

            long rx, ry;
            FixedMath.Rotate(lp.X, lp.Y, FixedMath.NormalizeAngle(k), out rx, out ry);
            SetPose(plank, k, pivot.X - rx, pivot.Y - ry);

            if (!hit)
            {
                // Free room to swing a little past the rest angle (animation only).
                for (int o = 2; o <= Rules.MaxOverswing; o += 2)
                {
                    if (Collides(plank, PoseSegs(def, lp, pivot, k + dir * o), pivotScrew)) break;
                    overswing = o;
                }
            }
            return moved * dir;
        }

        private static Seg[] PoseSegs(PlankDef def, Pt localPivot, Pt pivot, int angle)
        {
            angle = FixedMath.NormalizeAngle(angle);
            long rx, ry;
            FixedMath.Rotate(localPivot.X, localPivot.Y, angle, out rx, out ry);
            return TransformSegs(def.Segments, angle, pivot.X - rx, pivot.Y - ry);
        }

        /// <summary>Would this plank shape touch a plank on its layer, or any screw except its pivot?</summary>
        private bool Collides(int plank, Seg[] segs, int pivotScrew)
        {
            int layer = Level.Planks[plank].Layer;
            long minX = long.MaxValue, minY = long.MaxValue, maxX = long.MinValue, maxY = long.MinValue;
            foreach (Seg s in segs)
            {
                if (s.MinX < minX) minX = s.MinX;
                if (s.MinY < minY) minY = s.MinY;
                if (s.MaxX > maxX) maxX = s.MaxX;
                if (s.MaxY > maxY) maxY = s.MaxY;
            }

            for (int sc = 0; sc < ScrewHole.Length; sc++)
            {
                if (sc == pivotScrew || ScrewHole[sc] < 0) continue; // removed screws are off the board
                Pt p = Holes[ScrewHole[sc]];
                if (p.X <= minX - Rules.BlockRadius || p.X >= maxX + Rules.BlockRadius ||
                    p.Y <= minY - Rules.BlockRadius || p.Y >= maxY + Rules.BlockRadius) continue;
                foreach (Seg s in segs) if (Geometry.PointNearSegment(p, s, Rules.BlockRadius)) return true;
            }

            for (int q = 0; q < Planks.Length; q++)
            {
                if (q == plank || Planks[q].Fallen || Level.Planks[q].Layer != layer) continue;
                foreach (Seg o in Planks[q].WorldSegs)
                {
                    if (o.MaxX <= minX - Rules.PlankContact || o.MinX >= maxX + Rules.PlankContact ||
                        o.MaxY <= minY - Rules.PlankContact || o.MinY >= maxY + Rules.PlankContact) continue;
                    foreach (Seg s in segs) if (Geometry.SegmentsNear(s, o, Rules.PlankContact)) return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ helpers

        /// <summary>
        /// A text key that is identical for identical positions (used by the solver). Per hole: 0 empty, 1 a screw that
        /// behaves normally, R a tight rusty screw, a/b/c... a locked screw (by the plank carrying its key). Screws that
        /// behave the same are not told apart, so the solver does not search the same position twice.
        /// </summary>
        public string Key()
        {
            var sb = new StringBuilder(Holes.Length + Planks.Length * 16);
            for (int h = 0; h < Holes.Length; h++)
            {
                int sc = HoleScrew[h];
                if (sc < 0) sb.Append('0');
                else if (IsLocked(sc)) sb.Append((char)('a' + Level.Screws[sc].KeyPlank));
                else if (IsTightRusty(sc)) sb.Append('R');
                else sb.Append('1');
            }
            foreach (PlankState p in Planks)
            {
                sb.Append('|');
                if (p.Fallen) { sb.Append('x'); continue; }
                sb.Append(p.Angle).Append(',').Append(p.Tx).Append(',').Append(p.Ty);
            }
            return sb.ToString();
        }

        /// <summary>Box around everything still on the board (milli): minX, minY, maxX, maxY.</summary>
        public void ExpandBounds(ref long minX, ref long minY, ref long maxX, ref long maxY)
        {
            foreach (Pt h in Holes)
            {
                if (h.X < minX) minX = h.X;
                if (h.Y < minY) minY = h.Y;
                if (h.X > maxX) maxX = h.X;
                if (h.Y > maxY) maxY = h.Y;
            }
            foreach (PlankState p in Planks)
            {
                if (p.Fallen) continue;
                foreach (Seg s in p.WorldSegs)
                {
                    if (s.MinX < minX) minX = s.MinX;
                    if (s.MinY < minY) minY = s.MinY;
                    if (s.MaxX > maxX) maxX = s.MaxX;
                    if (s.MaxY > maxY) maxY = s.MaxY;
                }
            }
        }

        /// <summary>The screw in a given hole, or -1.</summary>
        public int ScrewAt(int hole)
        {
            return hole >= 0 && hole < HoleScrew.Length ? HoleScrew[hole] : -1;
        }
    }
}
