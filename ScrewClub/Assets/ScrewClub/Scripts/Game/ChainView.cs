// Screw Club - a chain between two planks (Phase 4). Only a picture: the rules (PuzzleState) decide that chained
// planks fall together. The chain is drawn link by link between a point on each plank and follows both planks every
// frame, as they swing and as they fall. When one plank leaves the board without the other (the Hammer), the chain
// snaps and disappears.

using ScrewClub.Core;
using ScrewClub.Geo;
using UnityEngine;

namespace ScrewClub.Game
{
    public sealed class ChainView : MonoBehaviour
    {
        private PlankView _a, _b;
        private int _ia, _ib;
        private Vector3 _localA, _localB;      // anchor points in each plank's own coordinates (on its top surface)
        private PuzzleState _state;
        private Transform[] _links = new Transform[0];
        private bool _broken;
        private static Mesh _linkMesh;
        private const float LinkStep = 0.105f;  // distance between link centres
        private const int MaxLinks = 80;

        /// <summary>Builds the chain between planks a and b of the level.</summary>
        public static ChainView Create(Transform parent, PuzzleState state, int a, int b, PlankView va, PlankView vb)
        {
            var go = new GameObject("Chain " + a + "-" + b);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ChainView>();
            v._state = state;
            v._ia = a; v._ib = b;
            v._a = va; v._b = vb;
            Vector2 pa, pb;
            Anchors(state.Level.Planks[a], state.Level.Planks[b], out pa, out pb);
            float top = -PieceSizes.PlankThickness - 0.02f;
            v._localA = new Vector3(pa.x, pa.y, top);
            v._localB = new Vector3(pb.x, pb.y, top);
            if (_linkMesh == null) _linkMesh = MeshBridge.ToMesh(PieceMeshes.ChainLink(), "ChainLink");
            v.LateUpdate();
            return v;
        }

        /// <summary>
        /// The closest pair of points on the two planks (level start coordinates), keeping away from the planks' holes so
        /// the chain never covers a screw. Sampled along every straight part of both shapes.
        /// </summary>
        public static void Anchors(PlankDef p, PlankDef q, out Vector2 best1, out Vector2 best2)
        {
            best1 = ViewUtil.V(p.Path[0]); best2 = ViewUtil.V(q.Path[0]);
            float best = float.MaxValue;
            const int N = 12;
            foreach (Seg s in p.Segments)
                for (int i = 0; i <= N; i++)
                {
                    Vector2 a = Vector2.Lerp(ViewUtil.V(s.A), ViewUtil.V(s.B), i / (float)N);
                    if (NearHole(p, a)) continue;
                    foreach (Seg t in q.Segments)
                        for (int j = 0; j <= N; j++)
                        {
                            Vector2 b = Vector2.Lerp(ViewUtil.V(t.A), ViewUtil.V(t.B), j / (float)N);
                            if (NearHole(q, b)) continue;
                            float d = (a - b).sqrMagnitude;
                            if (d < best) { best = d; best1 = a; best2 = b; }
                        }
                }
        }

        private static bool NearHole(PlankDef p, Vector2 at)
        {
            foreach (Pt h in p.Holes) if ((ViewUtil.V(h) - at).sqrMagnitude < 0.33f * 0.33f) return true;
            return false;
        }

        private void LateUpdate()
        {
            if (_broken) return;
            if (_a == null || _b == null || _state == null) { Hide(); return; }
            // one plank left the board without the other (Hammer): the chain snaps
            if (_state.Planks[_ia].Fallen != _state.Planks[_ib].Fallen)
            {
                Fx.Sparks(Vector3.Lerp(_a.transform.TransformPoint(_localA), _b.transform.TransformPoint(_localB), 0.5f), 10);
                Hide();
                return;
            }
            Vector3 wa = _a.transform.TransformPoint(_localA), wb = _b.transform.TransformPoint(_localB);
            Vector3 pa = transform.parent.InverseTransformPoint(wa), pb = transform.parent.InverseTransformPoint(wb);
            Vector3 d = pb - pa;
            float len = d.magnitude;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / LinkStep) + 1, 2, MaxLinks);
            Ensure(n);
            Quaternion look = len > 0.0001f ? Quaternion.FromToRotation(Vector3.right, d / len) : Quaternion.identity;
            for (int i = 0; i < _links.Length; i++)
            {
                Transform l = _links[i];
                bool on = i < n;
                if (l.gameObject.activeSelf != on) l.gameObject.SetActive(on);
                if (!on) continue;
                float k = n == 1 ? 0.5f : i / (float)(n - 1);
                // a gentle sag towards the board in the middle, as a real chain would hang
                Vector3 p = Vector3.Lerp(pa, pb, k) + new Vector3(0, 0, 0.04f * Mathf.Sin(k * Mathf.PI));
                l.localPosition = p;
                l.localRotation = look * Quaternion.Euler(i % 2 == 0 ? 0 : 90, 0, 0); // every other link turned edge-on
            }
        }

        private void Ensure(int n)
        {
            if (_links.Length >= n) return;
            var arr = new Transform[n];
            for (int i = 0; i < _links.Length; i++) arr[i] = _links[i];
            for (int i = _links.Length; i < n; i++)
            {
                MeshRenderer mr = ViewUtil.NewMesh(transform, "Link", _linkMesh, Mats.Get(PieceLooks.ChainIron), false);
                arr[i] = mr.transform;
            }
            _links = arr;
        }

        private void Hide()
        {
            _broken = true;
            foreach (Transform l in _links) if (l != null) l.gameObject.SetActive(false);
        }
    }
}
