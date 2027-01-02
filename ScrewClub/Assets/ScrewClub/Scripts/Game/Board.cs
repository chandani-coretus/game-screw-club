// Screw Club - builds the 3D board for a level (wooden tray with holes and a raised frame, the teal
// plank wall behind it, the planks, the screws, and Maple peeking over the top) and finds what a tap touched.

using System.Collections.Generic;
using ScrewClub.Core;
using ScrewClub.Geo;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScrewClub.Game
{
    public sealed class Board : MonoBehaviour
    {
        public HoleView[] Holes { get; private set; }
        public ScrewView[] Screws { get; private set; }
        public PlankView[] Planks { get; private set; }
        /// <summary>World area the camera must show (the whole tray, with room above for Maple).</summary>
        public Rect Frame { get; private set; }
        public BeaverRig Peek { get; private set; }

        private Transform _root;
        private PuzzleState _state;
        private Mesh _screwMesh, _ringMesh;
        private int _screwMeshSegments;

        public void Build(PuzzleState s)
        {
            Clear();
            _state = s;
            _root = new GameObject("BoardContent").transform;
            _root.SetParent(transform, false);
            LevelDef L = s.Level;
            Physics.gravity = new Vector3(0, -30f, 0);   // board units are small: stronger gravity looks right

            // Area the level can ever use (start pieces, plus room for every swing), from the level file.
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Pt h in s.Holes) Grow(ViewUtil.V(h), 0, ref minX, ref minY, ref maxX, ref maxY);
            foreach (PlankDef p in L.Planks)
                foreach (Pt q in p.Path) Grow(ViewUtil.V(q), 0.4f, ref minX, ref minY, ref maxX, ref maxY);
            const float margin = 0.6f;
            Rect f;
            if (L.Frame != null && L.Frame.Length == 4)
                f = Rect.MinMaxRect(L.Frame[0] / 1000f, L.Frame[1] / 1000f, L.Frame[2] / 1000f, L.Frame[3] / 1000f);
            else
            {
                long a = long.MaxValue, b = long.MaxValue, c = long.MinValue, d = long.MinValue;
                s.ExpandBounds(ref a, ref b, ref c, ref d);
                f = Rect.MinMaxRect(a / 1000f - 0.5f, b / 1000f - 0.5f, c / 1000f + 0.5f, d / 1000f + 0.5f);
            }
            // The tray's flat area covers all of it, so swinging planks always stay over the wood;
            // the raised frame sits just outside.
            var area = Rect.MinMaxRect(Mathf.Min(f.xMin - 0.2f, minX - margin), Mathf.Min(f.yMin - 0.2f, minY - margin),
                                       Mathf.Max(f.xMax + 0.2f, maxX + margin), Mathf.Max(f.yMax + 0.2f, maxY + margin));
            float rim = PieceSizes.RimWidth;
            var outer = Rect.MinMaxRect(area.xMin - rim, area.yMin - rim, area.xMax + rim, area.yMax + rim);
            Frame = Rect.MinMaxRect(outer.xMin - 0.1f, outer.yMin - 0.15f, outer.xMax + 0.1f, outer.yMax + 1.2f);

            float cell = Quality3D.Cell;
            var hx = new float[s.Holes.Length];
            var hy = new float[s.Holes.Length];
            for (int i = 0; i < hx.Length; i++) { hx[i] = s.Holes[i].X / 1000f; hy[i] = s.Holes[i].Y / 1000f; }
            Mesh baseMesh = MeshBridge.ToMesh(PieceMeshes.BoardBase(outer.xMin + 0.02f, outer.yMin + 0.02f, outer.xMax - 0.02f, outer.yMax - 0.02f, 0.55f, hx, hy, Mathf.Max(cell, 0.06f)), "BoardBase");
            Mesh rimMesh = MeshBridge.ToMesh(PieceMeshes.BoardRim(outer.xMin, outer.yMin, outer.xMax, outer.yMax, 0.62f, cell), "BoardRim");
            ViewUtil.NewMesh(_root, "Tray", baseMesh, Mats.Get(PieceLooks.Board), true);
            ViewUtil.NewMesh(_root, "Frame", rimMesh, Mats.Get(PieceLooks.Rim), true);

            // dark inside the holes
            MeshRenderer back = ViewUtil.NewMesh(_root, "HoleBacking", SceneBuilder.MeshFor(MeshGen.Quad(1, 1), "UnitQuad"), Mats.Get(PieceLooks.HoleBack), false);
            back.transform.localPosition = new Vector3(outer.center.x, outer.center.y, 0.01f);
            back.transform.localScale = new Vector3(outer.width - 0.2f, outer.height - 0.2f, 1);

            // teal plank wall behind the tray
            MeshData wallQ = MeshGen.Quad(1, 1);
            UV.Planar(wallQ, new V3(1, 0, 0), new V3(0, 1, 0), -0.5f, -0.5f, 0.125f, 0.125f);
            MeshRenderer wall = ViewUtil.NewMesh(_root, "Wall", MeshBridge.ToMesh(wallQ, "Wall"), Mats.Get(PieceLooks.Wall), false);
            wall.transform.localPosition = new Vector3(outer.center.x, outer.center.y + 2, 1.2f);
            wall.transform.localScale = new Vector3(40, 60, 1);

            // gold screws in the frame's corners
            if (_screwMesh == null || _screwMeshSegments != Quality3D.ScrewSegments)
            {
                _screwMeshSegments = Quality3D.ScrewSegments;
                _screwMesh = MeshBridge.ToMesh(PieceMeshes.ScrewIntoBoard(_screwMeshSegments, true), "Screw");
                _ringMesh = MeshBridge.ToMesh(PieceMeshes.HoleRing(32), "HoleRing");
            }
            float rimTop = -(PieceSizes.BoardThickness + PieceSizes.RimHeight);
            float ci = rim * 0.5f;
            Vector2[] corners = { new Vector2(outer.xMin + ci, outer.yMin + ci), new Vector2(outer.xMax - ci, outer.yMin + ci), new Vector2(outer.xMin + ci, outer.yMax - ci), new Vector2(outer.xMax - ci, outer.yMax - ci) };
            for (int i = 0; i < corners.Length; i++)
            {
                MeshRenderer cs = ViewUtil.NewMesh(_root, "CornerScrew", _screwMesh, Mats.Get(PieceLooks.GoldScrew), false);
                cs.transform.localPosition = new Vector3(corners[i].x, corners[i].y, rimTop + 0.02f);
                cs.transform.localRotation = Quaternion.Euler(0, 0, 20 + i * 35);
                cs.transform.localScale = Vector3.one * 0.62f;
            }

            Holes = new HoleView[s.Holes.Length];
            for (int i = 0; i < s.Holes.Length; i++) Holes[i] = HoleView.Create(_root, i, ViewUtil.V(s.Holes[i]), _ringMesh);

            Planks = new PlankView[L.Planks.Length];
            for (int i = 0; i < L.Planks.Length; i++)
            {
                float grain;
                Mesh pm = MeshBridge.ToMesh(PieceMeshes.Plank(L.Planks[i], cell, out grain), "Plank" + i);
                Planks[i] = PlankView.Create(_root, L.Planks[i], s.Planks[i], pm);
                if (s.Planks[i].Fallen) Planks[i].gameObject.SetActive(false);   // after an Undo
            }

            Screws = new ScrewView[s.ScrewHole.Length];
            for (int i = 0; i < s.ScrewHole.Length; i++)
            {
                int h = s.ScrewHole[i];
                if (h < 0)
                {
                    // taken off the board by the Remove Screw booster (after an Undo rebuild): kept hidden
                    Screws[i] = ScrewView.Create(_root, i, Vector2.zero, 0, _screwMesh);
                    Screws[i].gameObject.SetActive(false);
                    continue;
                }
                Screws[i] = ScrewView.Create(_root, i, ViewUtil.V(s.Holes[h]), SurfaceZ(h), _screwMesh);
                Screws[i].SetSpecial(s.IsLocked(i), s.IsTightRusty(i));
            }
            RefreshHoleSurfaces();

            // Phase 4: the key for each lock lies on its plank (while that plank is on the board), and chains join planks
            for (int i = 0; i < L.Screws.Length; i++)
            {
                int kp = L.Screws[i].KeyPlank;
                if (!L.Screws[i].IsLocked || kp < 0 || kp >= Planks.Length || s.Planks[kp].Fallen) continue;
                Vector2 at; float ang;
                KeySpot(L.Planks[kp], out at, out ang);
                Planks[kp].AddKey(at, ang);
            }
            foreach (int[] c in L.Chains)
            {
                if (s.Planks[c[0]].Fallen || s.Planks[c[1]].Fallen) continue;
                ChainView.Create(_root, s, c[0], c[1], Planks[c[0]], Planks[c[1]]);
            }

            // Maple peeks over the top-left of the frame
            var desc = new SceneDesc();
            BeaverModel.Build(desc, null, "Peek", new V3(outer.xMin + 1.9f, outer.yMax - 0.45f, 0.55f), 8, 1.05f, Quality3D.Detail);
            Dictionary<Part, Transform> map = SceneBuilder.Build(desc, _root, Quality3D.High);
            Peek = map[desc.Parts[0]].gameObject.AddComponent<BeaverRig>();
            Peek.Init(map, "Peek", true);
        }

        /// <summary>
        /// Where the key lies on its plank (level start coordinates): the point of the plank's shape furthest from its holes,
        /// turned along the plank, so it never covers a screw.
        /// </summary>
        public static void KeySpot(PlankDef p, out Vector2 at, out float angleDeg)
        {
            at = ViewUtil.V(p.Path[0]);
            angleDeg = 0;
            float best = -1;
            foreach (Seg sg in p.Segments)
            {
                Vector2 a = ViewUtil.V(sg.A), b = ViewUtil.V(sg.B);
                for (int i = 0; i <= 16; i++)
                {
                    Vector2 q = Vector2.Lerp(a, b, i / 16f);
                    float d = float.MaxValue;
                    foreach (Pt h in p.Holes) d = Mathf.Min(d, (ViewUtil.V(h) - q).sqrMagnitude);
                    if (d > best + 0.0001f)
                    {
                        best = d; at = q;
                        Vector2 dir = b - a;
                        angleDeg = dir.sqrMagnitude > 0.0001f ? Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg : 0;
                    }
                }
            }
        }

        /// <summary>The key lying on a plank, or null (Phase 4).</summary>
        public Transform KeyOn(int plank) { return plank >= 0 && plank < Planks.Length && Planks[plank] != null ? Planks[plank].Key : null; }

        private static void Grow(Vector2 p, float r, ref float minX, ref float minY, ref float maxX, ref float maxY)
        {
            minX = Mathf.Min(minX, p.x - r); minY = Mathf.Min(minY, p.y - r);
            maxX = Mathf.Max(maxX, p.x + r); maxY = Mathf.Max(maxY, p.y + r);
        }

        public void Clear()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            _state = null;
            Peek = null;
            Holes = new HoleView[0];
            Screws = new ScrewView[0];
            Planks = new PlankView[0];
        }

        /// <summary>
        /// Height of the surface at a hole: the top of the highest plank lying there (with or without a hole
        /// at that spot), or the tray. Screws sit on it; hole rings are drawn on it.
        /// </summary>
        public float SurfaceZ(int hole)
        {
            float z = -PieceSizes.BoardThickness;
            if (_state == null) return z;
            Pt p = _state.Holes[hole];
            for (int i = 0; i < _state.Planks.Length; i++)
            {
                if (_state.Planks[i].Fallen) continue;
                if (_state.PlankHasHoleAt(i, p) || _state.PlankNear(i, p, Rules.BlockRadius))
                    z = Mathf.Min(z, PieceSizes.PlankTopZ(_state.Level.Planks[i].Layer));
            }
            return z;
        }

        /// <summary>Seat height for a screw: the top of the highest plank it holds at that hole.</summary>
        public float SeatZ(int hole)
        {
            float z = -PieceSizes.BoardThickness;
            if (_state == null) return z;
            Pt p = _state.Holes[hole];
            for (int i = 0; i < _state.Planks.Length; i++)
                if (!_state.Planks[i].Fallen && _state.PlankHasHoleAt(i, p))
                    z = Mathf.Min(z, PieceSizes.PlankTopZ(_state.Level.Planks[i].Layer));
            return z;
        }

        /// <summary>Moves every hole ring onto the surface around it (after planks moved or fell).</summary>
        public void RefreshHoleSurfaces()
        {
            for (int i = 0; i < Holes.Length; i++) Holes[i].SetSurface(SurfaceZ(i));
        }

        /// <summary>Screw under a board point (the closest within reach), or -1.</summary>
        public int ScrewAt(Vector2 world, float reach)
        {
            int best = -1;
            float bestD = reach;
            for (int i = 0; i < Screws.Length; i++)
            {
                if (!Screws[i].gameObject.activeSelf) continue;
                float d = Vector2.Distance(world, Screws[i].Position);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Hole under a board point (the closest within reach), or -1.</summary>
        public int HoleAt(Vector2 world, float reach)
        {
            int best = -1;
            float bestD = reach;
            for (int i = 0; i < Holes.Length; i++)
            {
                Vector3 h = Holes[i].transform.localPosition;
                float d = Vector2.Distance(world, new Vector2(h.x, h.y));
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>The top plank under a board point (Hammer booster), or -1.</summary>
        public int PlankAt(Vector2 world)
        {
            if (_state == null) return -1;
            var p = new Pt((long)Mathf.Round(world.x * 1000), (long)Mathf.Round(world.y * 1000));
            int best = -1, bestLayer = int.MinValue;
            for (int i = 0; i < _state.Planks.Length; i++)
            {
                if (_state.Planks[i].Fallen) continue;
                if (!_state.PlankNear(i, p, Rules.PlankHalfWidth + 120)) continue;
                int layer = _state.Level.Planks[i].Layer;
                if (layer > bestLayer) { bestLayer = layer; best = i; }
            }
            return best;
        }

        public void ShowUsable(ICollection<int> usable)
        {
            for (int i = 0; i < Holes.Length; i++) Holes[i].SetUsable(usable != null && usable.Contains(i));
        }

        /// <summary>Rings the hole of the lifted screw (-1: none).</summary>
        public void ShowSelected(int hole)
        {
            for (int i = 0; i < Holes.Length; i++) Holes[i].SetSelected(i == hole);
        }

        public Vector3 HoleWorld(int hole)
        {
            return transform.TransformPoint(Holes[hole].transform.localPosition);
        }

        /// <summary>A point on the board (grid units, as in the level files) at height z, in world space.</summary>
        public Vector3 BoardToWorld(Vector2 p, float z)
        {
            return transform.TransformPoint(new Vector3(p.x, p.y, z));
        }
    }
}
