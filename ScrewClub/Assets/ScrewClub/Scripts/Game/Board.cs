// Screw Club - builds the visible board for a level and finds what a tap touched.

using System.Collections.Generic;
using ScrewClub.Core;
using UnityEngine;

namespace ScrewClub.Game
{
    public sealed class Board : MonoBehaviour
    {
        public HoleView[] Holes { get; private set; }
        public ScrewView[] Screws { get; private set; }
        public PlankView[] Planks { get; private set; }
        /// <summary>World area the camera must show (everything the level can ever use).</summary>
        public Rect Frame { get; private set; }

        private Transform _root;

        public void Build(PuzzleState s)
        {
            Clear();
            _root = new GameObject("BoardContent").transform;
            _root.SetParent(transform, false);
            LevelDef L = s.Level;

            // Area the level can ever use (start pieces, plus room for every swing), from the level file.
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (Pt h in s.Holes) Grow(ViewUtil.V(h), 0, ref minX, ref minY, ref maxX, ref maxY);
            foreach (PlankDef p in L.Planks)
                foreach (Pt q in p.Path) Grow(ViewUtil.V(q), 0.4f, ref minX, ref minY, ref maxX, ref maxY);
            const float margin = 0.95f;
            Rect f;
            if (L.Frame != null && L.Frame.Length == 4)
                f = Rect.MinMaxRect(L.Frame[0] / 1000f, L.Frame[1] / 1000f, L.Frame[2] / 1000f, L.Frame[3] / 1000f);
            else
            {
                long a = long.MaxValue, b = long.MaxValue, c = long.MinValue, d = long.MinValue;
                s.ExpandBounds(ref a, ref b, ref c, ref d);
                f = Rect.MinMaxRect(a / 1000f - 0.5f, b / 1000f - 0.5f, c / 1000f + 0.5f, d / 1000f + 0.5f);
            }
            // The board panel covers all of it, so swinging planks always stay over the wood.
            var boardRect = Rect.MinMaxRect(Mathf.Min(f.xMin - 0.3f, minX - margin), Mathf.Min(f.yMin - 0.3f, minY - margin),
                                            Mathf.Max(f.xMax + 0.3f, maxX + margin), Mathf.Max(f.yMax + 0.3f, maxY + margin));
            Frame = boardRect;

            SpriteRenderer shadow = ViewUtil.NewSprite(_root, "BoardShadow", GameAssets.Sprite("plank_shadow"), Sorting.BoardShadow);
            shadow.drawMode = SpriteDrawMode.Sliced;
            shadow.size = new Vector2(boardRect.width + 0.6f, boardRect.height + 0.6f);
            shadow.transform.localPosition = boardRect.center + new Vector2(0.12f, -0.22f);
            shadow.color = new Color(1, 1, 1, 0.8f);
            SpriteRenderer board = ViewUtil.NewSprite(_root, "Board", GameAssets.Sprite("board"), Sorting.Board);
            board.drawMode = SpriteDrawMode.Sliced;
            board.size = boardRect.size;
            board.transform.localPosition = boardRect.center;

            Holes = new HoleView[s.Holes.Length];
            for (int i = 0; i < s.Holes.Length; i++) Holes[i] = HoleView.Create(_root, i, ViewUtil.V(s.Holes[i]));

            Planks = new PlankView[L.Planks.Length];
            for (int i = 0; i < L.Planks.Length; i++) Planks[i] = PlankView.Create(_root, L.Planks[i], s.Planks[i]);

            Screws = new ScrewView[s.ScrewHole.Length];
            for (int i = 0; i < s.ScrewHole.Length; i++) Screws[i] = ScrewView.Create(_root, i, ViewUtil.V(s.Holes[s.ScrewHole[i]]));

        }

        private static void Grow(Vector2 p, float r, ref float minX, ref float minY, ref float maxX, ref float maxY)
        {
            minX = Mathf.Min(minX, p.x - r); minY = Mathf.Min(minY, p.y - r);
            maxX = Mathf.Max(maxX, p.x + r); maxY = Mathf.Max(maxY, p.y + r);
        }

        public void Clear()
        {
            if (_root != null) Destroy(_root.gameObject);
            _root = null;
            Holes = new HoleView[0];
            Screws = new ScrewView[0];
            Planks = new PlankView[0];
        }

        /// <summary>Screw under a world point (the closest within reach), or -1.</summary>
        public int ScrewAt(Vector2 world, float reach)
        {
            int best = -1;
            float bestD = reach;
            for (int i = 0; i < Screws.Length; i++)
            {
                float d = Vector2.Distance(world, Screws[i].Position);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        /// <summary>Hole under a world point (the closest within reach), or -1.</summary>
        public int HoleAt(Vector2 world, float reach)
        {
            int best = -1;
            float bestD = reach;
            for (int i = 0; i < Holes.Length; i++)
            {
                float d = Vector2.Distance(world, (Vector2)Holes[i].transform.localPosition);
                if (d < bestD) { bestD = d; best = i; }
            }
            return best;
        }

        public void ShowUsable(ICollection<int> usable)
        {
            for (int i = 0; i < Holes.Length; i++) Holes[i].SetUsable(usable != null && usable.Contains(i));
        }

        public Vector3 HoleWorld(int hole)
        {
            return transform.TransformPoint(Holes[hole].transform.localPosition);
        }
    }
}
