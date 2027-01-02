// Screw Club - level data (one JSON file per level, see Resources/Levels/level_001.json).
//
// Coordinates are written in grid units (1 = distance between two neighbouring holes),
// x to the right, y upwards. Internally they become whole milli-units.

using System;
using System.Collections.Generic;

namespace ScrewClub.Core
{
    public sealed class PlankDef
    {
        public int Index;
        public int Layer;          // 0 = lowest layer, sits on the board
        public int Tone;           // wood tone 0..5 (look only)
        public string Kind;        // "bar" (chapter 1). Later: "L", "T", "triangle", "ring"
        public string Material;    // "wood" (later "glass")
        public Pt[] Path;          // shape centre line, in board coordinates at the start
        public bool Closed;        // true for frames/rings: last point joins the first
        public Pt[] Holes;         // holes in the plank, in board coordinates at the start

        // Worked out from the above when the level is loaded:
        public Seg[] Segments;     // shape as straight bars (local = start coordinates)
        public Pt CenterOfMass;    // balance point (local)
        public long Radius;        // furthest shape point from any of its holes, plus half width

        public void Build()
        {
            if (Path == null || Path.Length < 1) throw new FormatException("Plank " + (Index + 1) + " has no shape points");
            if (Holes == null || Holes.Length < 1) throw new FormatException("Plank " + (Index + 1) + " has no holes");

            var segs = new List<Seg>();
            if (Path.Length == 1) segs.Add(new Seg(Path[0], Path[0]));
            for (int i = 0; i + 1 < Path.Length; i++) segs.Add(new Seg(Path[i], Path[i + 1]));
            if (Closed && Path.Length > 2) segs.Add(new Seg(Path[Path.Length - 1], Path[0]));
            Segments = segs.ToArray();

            // Centre of mass of the bars, weighted by their length.
            long totalLen = 0, sx = 0, sy = 0;
            foreach (Seg s in Segments)
            {
                long dx = s.B.X - s.A.X, dy = s.B.Y - s.A.Y;
                long len = FixedMath.ISqrt(dx * dx + dy * dy);
                if (len == 0) len = 1;
                totalLen += len;
                sx += (s.A.X + s.B.X) * len;
                sy += (s.A.Y + s.B.Y) * len;
            }
            CenterOfMass = new Pt(sx / (2 * totalLen), sy / (2 * totalLen));

            long r = 0;
            foreach (Pt h in Holes)
            {
                foreach (Seg s in Segments)
                {
                    long d1 = Dist(h, s.A), d2 = Dist(h, s.B);
                    if (d1 > r) r = d1;
                    if (d2 > r) r = d2;
                }
            }
            Radius = r + Rules.PlankHalfWidth;
        }

        private static long Dist(Pt a, Pt b)
        {
            long dx = a.X - b.X, dy = a.Y - b.Y;
            return FixedMath.ISqrt(dx * dx + dy * dy);
        }
    }

    public sealed class ScrewDef
    {
        public int Hole;                 // index into LevelDef.Holes
        /// <summary>"normal", "locked" (Phase 4: cannot be lifted until the plank carrying its key has fallen) or
        /// "rusty" (Phase 4: the first tap only loosens it, which costs a move; after that it is a normal screw).</summary>
        public string Kind = "normal";
        /// <summary>Locked screws: the plank that carries the key (the lock opens when that plank falls off). -1 otherwise.</summary>
        public int KeyPlank = -1;

        public bool IsLocked { get { return Kind == "locked"; } }
        public bool IsRusty { get { return Kind == "rusty"; } }
    }

    public sealed class SolutionInfo
    {
        public int Moves;                          // fewest moves needed
        public List<int[]> Path = new List<int[]>(); // each move: [fromHole, toHole]
        public int States;                         // positions the checker explored
        public bool Exhaustive;                    // true if every reachable position was explored
        public double DeadEndShare;                // share of positions from which the level can no longer be won
    }

    public sealed class LevelDef
    {
        public int Format = 1;
        public int Id;
        public int Chapter;
        public string Name = "";
        public bool Hard;              // every 10th level: a harder puzzle, no timer, 2.5 x the coins and logs (Phase 2)
        public bool Tutorial;          // levels 1-3: hand pointer follows the saved solution
        public Pt[] Holes;
        public PlankDef[] Planks;
        public ScrewDef[] Screws;
        public SolutionInfo Solution;  // written by the level checker
        public double Difficulty;      // 1 (easy) .. 10 (hard), written by the level checker
        public int ThreeStarMoves;     // written by the level checker
        public int TwoStarMoves;
        public long[] Frame;           // area the level can ever use: minX, minY, maxX, maxY (milli)
        /// <summary>Phase 4: pairs of chained planks [a, b]. A chained plank with no screw left does not fall while the plank
        /// it is chained to is still on the board: chained planks fall together.</summary>
        public List<int[]> Chains = new List<int[]>();
        public string Source = "";     // "handmade" or generator notes
        public string Tip = "";        // Phase 4: a short tip shown when the level starts (first level with a new piece)

        public int MaxLayer
        {
            get
            {
                int m = 0;
                foreach (PlankDef p in Planks) if (p.Layer > m) m = p.Layer;
                return m;
            }
        }

        // ------------------------------------------------------------------ JSON in

        public static LevelDef FromJson(string text)
        {
            var root = Json.AsObject(Json.Parse(text), "Level file");
            var L = new LevelDef();
            L.Format = Json.GetInt(root, "format", 1);
            L.Id = Json.GetInt(root, "id", 0);
            L.Chapter = Json.GetInt(root, "chapter", 1);
            L.Name = Json.GetString(root, "name", "");
            // "hard" since Phase 2. Older files (and backend copies) marked every 10th level "challenge" with a timer:
            // those are read as hard levels and the time limit is ignored (the new brief has no timers).
            L.Hard = Json.GetBool(root, "hard", Json.GetBool(root, "challenge", false));
            L.Tutorial = Json.GetBool(root, "tutorial", false);
            L.Difficulty = Json.GetNumber(root, "difficulty", 0);
            L.Source = Json.GetString(root, "source", "");
            L.Tip = Json.GetString(root, "tip", "");

            var holes = Json.AsArray(Json.Get(root, "holes"), "holes");
            L.Holes = new Pt[holes.Count];
            for (int i = 0; i < holes.Count; i++) L.Holes[i] = ReadPoint(holes[i], "hole " + (i + 1));

            var planks = Json.AsArray(Json.Get(root, "planks"), "planks");
            L.Planks = new PlankDef[planks.Count];
            for (int i = 0; i < planks.Count; i++)
            {
                var o = Json.AsObject(planks[i], "plank " + (i + 1));
                var p = new PlankDef();
                p.Index = i;
                p.Layer = Json.GetInt(o, "layer", 0);
                p.Tone = Json.GetInt(o, "tone", i % 6);
                p.Kind = Json.GetString(o, "kind", "bar");
                p.Material = Json.GetString(o, "material", "wood");
                p.Closed = Json.GetBool(o, "closed", false);
                p.Path = ReadPoints(Json.Get(o, "path"), "plank " + (i + 1) + " path");
                p.Holes = ReadPoints(Json.Get(o, "holes"), "plank " + (i + 1) + " holes");
                p.Build();
                L.Planks[i] = p;
            }

            var screws = Json.AsArray(Json.Get(root, "screws"), "screws");
            L.Screws = new ScrewDef[screws.Count];
            for (int i = 0; i < screws.Count; i++)
            {
                var s = new ScrewDef();
                if (screws[i] is double) s.Hole = (int)Math.Round((double)screws[i]);
                else
                {
                    var o = Json.AsObject(screws[i], "screw " + (i + 1));
                    s.Hole = Json.GetInt(o, "hole", -1);
                    s.Kind = Json.GetString(o, "kind", "normal");
                    s.KeyPlank = Json.GetInt(o, "key", -1);
                }
                L.Screws[i] = s;
            }

            var chains = Json.Get(root, "chains") as List<object>;
            if (chains != null)
            {
                foreach (object c in chains)
                {
                    var pair = Json.AsArray(c, "chain");
                    if (pair.Count != 2) throw new FormatException("A chain must join exactly two planks: [a, b]");
                    L.Chains.Add(new int[] { (int)Json.ToNumber(pair[0], "chain"), (int)Json.ToNumber(pair[1], "chain") });
                }
            }

            var sol = Json.Get(root, "solution") as Dictionary<string, object>;
            if (sol != null)
            {
                var si = new SolutionInfo();
                si.Moves = Json.GetInt(sol, "moves", 0);
                si.States = Json.GetInt(sol, "states", 0);
                si.Exhaustive = Json.GetBool(sol, "exhaustive", false);
                si.DeadEndShare = Json.GetNumber(sol, "deadEndShare", 0);
                var path = Json.Get(sol, "path") as List<object>;
                if (path != null)
                {
                    foreach (object m in path)
                    {
                        var pair = Json.AsArray(m, "solution move");
                        si.Path.Add(new int[] { (int)Json.ToNumber(pair[0], "move"), (int)Json.ToNumber(pair[1], "move") });
                    }
                }
                L.Solution = si;
            }

            var stars = Json.Get(root, "stars") as Dictionary<string, object>;
            if (stars != null)
            {
                L.ThreeStarMoves = Json.GetInt(stars, "three", 0);
                L.TwoStarMoves = Json.GetInt(stars, "two", 0);
            }

            var frame = Json.Get(root, "frame") as List<object>;
            if (frame != null && frame.Count == 4)
            {
                L.Frame = new long[4];
                for (int i = 0; i < 4; i++) L.Frame[i] = FixedMath.FromGrid(Json.ToNumber(frame[i], "frame"));
            }
            return L;
        }

        private static Pt ReadPoint(object o, string what)
        {
            var a = Json.AsArray(o, what);
            if (a.Count != 2) throw new FormatException(what + " must be [x, y]");
            return new Pt(FixedMath.FromGrid(Json.ToNumber(a[0], what)), FixedMath.FromGrid(Json.ToNumber(a[1], what)));
        }

        private static Pt[] ReadPoints(object o, string what)
        {
            var a = Json.AsArray(o, what);
            var r = new Pt[a.Count];
            for (int i = 0; i < a.Count; i++) r[i] = ReadPoint(a[i], what);
            return r;
        }

        // ------------------------------------------------------------------ JSON out

        public string ToJson()
        {
            var root = new Dictionary<string, object>();
            root["format"] = Format;
            root["id"] = Id;
            root["chapter"] = Chapter;
            if (!string.IsNullOrEmpty(Name)) root["name"] = Name;
            root["hard"] = Hard;
            if (Tutorial) root["tutorial"] = true;
            if (!string.IsNullOrEmpty(Tip)) root["tip"] = Tip;
            root["holes"] = PointsOut(Holes);

            var planks = new List<object>();
            foreach (PlankDef p in Planks)
            {
                var o = new Dictionary<string, object>();
                o["kind"] = p.Kind;
                o["layer"] = p.Layer;
                o["tone"] = p.Tone;
                if (p.Material != "wood") o["material"] = p.Material;
                if (p.Closed) o["closed"] = true;
                o["path"] = PointsOut(p.Path);
                o["holes"] = PointsOut(p.Holes);
                planks.Add(o);
            }
            root["planks"] = planks;

            var screws = new List<object>();
            bool allNormal = true;
            foreach (ScrewDef s in Screws) if (s.Kind != "normal") allNormal = false;
            foreach (ScrewDef s in Screws)
            {
                if (allNormal) screws.Add(s.Hole);
                else
                {
                    var o = new Dictionary<string, object>();
                    o["hole"] = s.Hole;
                    o["kind"] = s.Kind;
                    if (s.IsLocked) o["key"] = s.KeyPlank;
                    screws.Add(o);
                }
            }
            root["screws"] = screws;
            if (Chains.Count > 0)
            {
                var chains = new List<object>();
                foreach (int[] c in Chains) chains.Add(new List<object> { c[0], c[1] });
                root["chains"] = chains;
            }

            if (Solution != null)
            {
                var sol = new Dictionary<string, object>();
                sol["moves"] = Solution.Moves;
                var path = new List<object>();
                foreach (int[] m in Solution.Path) path.Add(new List<object> { m[0], m[1] });
                sol["path"] = path;
                sol["states"] = Solution.States;
                sol["exhaustive"] = Solution.Exhaustive;
                sol["deadEndShare"] = Math.Round(Solution.DeadEndShare, 3);
                root["solution"] = sol;
                root["difficulty"] = Math.Round(Difficulty, 1);
                var stars = new Dictionary<string, object>();
                stars["three"] = ThreeStarMoves;
                stars["two"] = TwoStarMoves;
                root["stars"] = stars;
            }
            if (Frame != null)
            {
                root["frame"] = new List<object> { FixedMath.ToGrid(Frame[0]), FixedMath.ToGrid(Frame[1]), FixedMath.ToGrid(Frame[2]), FixedMath.ToGrid(Frame[3]) };
            }
            if (!string.IsNullOrEmpty(Source)) root["source"] = Source;
            return Json.Write(root);
        }

        private static List<object> PointsOut(Pt[] pts)
        {
            var l = new List<object>();
            foreach (Pt p in pts) l.Add(new List<object> { FixedMath.ToGrid(p.X), FixedMath.ToGrid(p.Y) });
            return l;
        }
    }
}
