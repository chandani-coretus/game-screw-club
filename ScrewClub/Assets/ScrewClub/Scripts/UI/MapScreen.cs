// Screw Club - the Level Map (Phase 2): a winding path of level buttons over the forest, level 1 at the bottom,
// with a wooden signpost at the start of each chapter of 30 levels. Won levels show their stars, the current level
// is green with Maple beside it, hard levels (every 10th) are red and marked HARD, and later levels are locked.
// Any won level can be replayed from here. Development builds can open locked levels too (for testers).
// Phase 4: 300 levels in 10 chapters. Only the chapters near the visible part of the path are built (a chapter is about
// 250 small pictures and buttons), and they are built and removed while scrolling, so the map stays smooth.

using System.Collections.Generic;
using ScrewClub.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    public sealed class MapScreen : ScreenBase
    {
        public const int LevelsPerChapter = 30;
        private const float NodeSpacing = 210, ChapterGap = 330, BottomPad = 120, TopPad = 160, Wave = 250;
        private const float NodeSize = 150, CurrentSize = 178;
        // from the last level up to the centre of the next chapter's locked signpost (190 high): leaves room for the last
        // level's stars once the whole chapter is won (test r16: the sign's text was covered there)
        private const float LockedSignGap = 430, SignHalfHeight = 95;
        // Maple stands beside the current level's button (centre this far out from the button's edge, and a little up).
        // Not on top of it: at the bends of the path the next level's button sits right above, and covered her face
        // (test r17, level 23). Beside it she stays clear of the buttons above and below (210 apart) and of the stars.
        private const float MapleBeside = 62, MapleRaise = 24;
        // centre of the HARD tag above the button's bottom edge: the 46-high tag covers the rim, below the number
        private const float HardTagRaise = 22;

        /// <summary>Chapter names (each chapter brings its own piece: see Tools/LevelChecker/Generator.cs, Phase4Spec).</summary>
        public static readonly string[] ChapterNames =
        {
            "The Workshop", "Pine Hollow", "Lock and Key", "Sawmill Steps", "Rusty Ridge",
            "Chain Bridge", "Maple Grove", "Timber Falls", "Knot Garden", "Master Bench"
        };

        private RectTransform _viewport, _content;
        private ScrollRect _scroll;
        private CountText _stars;
        private RectTransform _maple, _currentNode;
        private readonly List<GameObject> _built = new List<GameObject>();
        private float _shownAt;
        // built chapters (0-based; index = chapter count for the "more to come" sign) and what they need
        private readonly Dictionary<int, RectTransform> _chunks = new Dictionary<int, RectTransform>();
        private RectTransform _chunk;           // the chapter being built (parent of new pictures)
        private int _count, _current, _chapters;
        private float _lastScrollY = float.NaN;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            Image bg = UIKit.Image(Root, "Background", "bg_home");
            bg.preserveAspect = false;
            UIKit.Stretch(bg.rectTransform);
            // reach under the notch and the home bar as well
            bg.rectTransform.offsetMin = new Vector2(-300, -300);
            bg.rectTransform.offsetMax = new Vector2(300, 300);

            // scrolling area under the top bar
            _viewport = UIKit.Stretch(UIKit.Rect(Root, "Viewport"));
            _viewport.offsetMax = new Vector2(0, -250);
            Image hit = _viewport.gameObject.AddComponent<Image>(); // catches drags everywhere in the area
            hit.color = new Color(0, 0, 0, 0);
            _viewport.gameObject.AddComponent<RectMask2D>();
            _content = UIKit.Rect(_viewport, "Content");
            _content.anchorMin = new Vector2(0, 0);
            _content.anchorMax = new Vector2(1, 0);
            _content.pivot = new Vector2(0.5f, 0);
            _content.anchoredPosition = Vector2.zero;
            _scroll = _viewport.gameObject.AddComponent<ScrollRect>();
            _scroll.viewport = _viewport;
            _scroll.content = _content;
            _scroll.horizontal = false;
            _scroll.vertical = true;
            _scroll.movementType = ScrollRect.MovementType.Elastic;
            _scroll.elasticity = 0.12f;
            _scroll.inertia = true;
            _scroll.decelerationRate = 0.13f;
            _scroll.scrollSensitivity = 40;

            // top bar: Home button, title ribbon, stars
            Image shade = UIKit.Image(Root, "TopShade", "white");
            shade.preserveAspect = false;
            shade.color = new Color(0.16f, 0.32f, 0.5f, 0.35f);
            UIKit.Place(shade.rectTransform, 0.5f, 1, 0, -120, 1400, 330);
            // full screen width plus 300 on each side: a fixed 1400 stopped short of the edges on a 4:3 tablet (P3-2)
            shade.rectTransform.anchorMin = new Vector2(0, 1);
            shade.rectTransform.anchorMax = new Vector2(1, 1);
            shade.rectTransform.sizeDelta = new Vector2(600, 330);
            WoodButton home = UIKit.Button(Root, "Home", "ui_btn_orange", null, "ic_home", 128, 134, delegate { R.GoHome(); });
            UIKit.Place((RectTransform)home.transform, 0, 1, 98, -92, 128, 134);
            Image ribbon = UIKit.Image(Root, "Ribbon", "ui_ribbon");
            ribbon.preserveAspect = false;
            UIKit.Place(ribbon.rectTransform, 0.5f, 1, -10, -110, 520, 180);
            TextMeshProUGUI title = UIKit.Text(ribbon.rectTransform, "Title", "Level Map", 72, TextStyle.Title, Color.white);
            UIKit.Stretch(title.rectTransform);
            title.rectTransform.offsetMin = new Vector2(80, 56);
            title.rectTransform.offsetMax = new Vector2(-80, -30);
            title.enableAutoSizing = true; title.fontSizeMin = 36; title.fontSizeMax = 72;
            UIKit.Wrap(title, false);
            _stars = Counter(Root, "ic_star", 1, -150, -96, 200);
        }

        public override void Show()
        {
            base.Show();
            _shownAt = Time.unscaledTime;
            _stars.Set(R.Save.Data.TotalStars, false);
            Rebuild();
        }

        public override void Hide()
        {
            base.Hide();
            Clear();
        }

        private void Clear()
        {
            foreach (GameObject g in _built) if (g != null) Destroy(g);
            _built.Clear();
            foreach (RectTransform c in _chunks.Values) if (c != null) Destroy(c.gameObject);
            _chunks.Clear();
            _maple = null;
            _currentNode = null;
            _lastScrollY = float.NaN;
        }

        /// <summary>Vertical position (from the bottom of the content) of a level's button.</summary>
        private static float NodeY(int id)
        {
            int chapterBreaks = (id - 1) / LevelsPerChapter; // a signpost gap before each chapter
            return BottomPad + ChapterGap + (id - 1) * NodeSpacing + chapterBreaks * ChapterGap;
        }

        /// <summary>Sideways position: a gentle winding path.</summary>
        private static float NodeX(int id) { return Wave * Mathf.Sin((id - 1) * Mathf.PI / 3.5f); }

        private void Rebuild()
        {
            Clear();
            var d = R.Save.Data;
            _count = R.Levels.Count;
            _current = Mathf.Clamp(d.nextLevel, 1, Mathf.Max(1, _count));
            _chapters = Mathf.Max(1, (_count + LevelsPerChapter - 1) / LevelsPerChapter);
            float top = NodeY(Mathf.Max(1, _count)) + LockedSignGap + SignHalfHeight + TopPad;
            _content.sizeDelta = new Vector2(0, top);

            // scroll so the current level sits a little below the middle
            Canvas.ForceUpdateCanvases();
            float viewH = _viewport.rect.height;
            float maxScroll = Mathf.Max(0, top - viewH);
            float want = NodeY(_current) - viewH * 0.42f;
            _scroll.verticalNormalizedPosition = maxScroll > 0 ? Mathf.Clamp01(want / maxScroll) : 0;
            _scroll.velocity = Vector2.zero;
            RefreshChunks();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: map shows " + _count + " levels, current " + _current + ", chapters " + _chapters);
        }

        /// <summary>Lowest and highest content height a chapter's pictures use (its signpost up to its last level's stars).</summary>
        private float ChunkBottom(int c)
        {
            if (c >= _chapters) return NodeY(Mathf.Max(1, _count)) + LockedSignGap - SignHalfHeight;
            return NodeY(c * LevelsPerChapter + 1) - ChapterGap * 0.62f - SignHalfHeight;
        }

        private float ChunkTop(int c)
        {
            if (c >= _chapters) return NodeY(Mathf.Max(1, _count)) + LockedSignGap + SignHalfHeight;
            int last = Mathf.Min(_count, (c + 1) * LevelsPerChapter);
            return NodeY(last) + CurrentSize;
        }

        /// <summary>Builds the chapters that are on the screen (or within one screen of it) and removes the others.</summary>
        private void RefreshChunks()
        {
            float viewH = _viewport.rect.height;
            float bottom = -_content.anchoredPosition.y;     // content height at the bottom of the viewport
            float lo = bottom - viewH, hi = bottom + 2 * viewH;
            _lastScrollY = _content.anchoredPosition.y;
            for (int c = 0; c <= _chapters; c++)
            {
                bool want = ChunkTop(c) >= lo && ChunkBottom(c) <= hi;
                RectTransform have;
                bool built = _chunks.TryGetValue(c, out have) && have != null;
                if (want && !built) BuildChunk(c);
                else if (!want && built)
                {
                    Destroy(have.gameObject);
                    _chunks.Remove(c);
                }
            }
            if (_maple != null) _maple.SetAsLastSibling();
        }

        private void BuildChunk(int c)
        {
            RectTransform chunk = UIKit.Stretch(UIKit.Rect(_content, "Chapter" + (c + 1)));
            _chunks[c] = chunk;
            _chunk = chunk;
            var d = R.Save.Data;
            int first = c * LevelsPerChapter + 1;
            if (c >= _chapters)
            {
                Signpost(c, first, NodeY(Mathf.Max(1, _count)) + LockedSignGap, false);
                _chunk = null;
                return;
            }
            int last = Mathf.Min(_count, first + LevelsPerChapter - 1);
            Signpost(c, first, NodeY(first) - ChapterGap * 0.62f, true);
            // path dots between neighbouring levels (screw holes, like a plank), drawn under the buttons
            for (int id = first; id < last; id++)
            {
                Vector2 a = new Vector2(NodeX(id), NodeY(id)), b = new Vector2(NodeX(id + 1), NodeY(id + 1));
                for (int k = 1; k <= 3; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / 4f);
                    Image dot = UIKit.Image(_chunk, "Dot", "board_hole");
                    Place(dot.rectTransform, p, 34, 34);
                    dot.color = id < _current ? Color.white : new Color(1, 1, 1, 0.55f);
                    dot.raycastTarget = false;
                }
            }
            for (int id = first; id <= last; id++) Node(id, _current, d.stars[id - 1]);
            _chunk = null;
        }

        private void Place(RectTransform rt, Vector2 p, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = p;
            rt.sizeDelta = new Vector2(w, h);
        }

        private void Signpost(int chapter, int firstLevel, float y, bool open)
        {
            Image board = UIKit.Image(_chunk != null ? (Transform)_chunk : _content, "Chapter" + (chapter + 1), "panel_wood");
            board.preserveAspect = false;
            Place(board.rectTransform, new Vector2(0, y), 620, 190);
            bool beyond = chapter >= ChapterNames.Length;    // after the last planned chapter
            string title = beyond ? "More levels coming soon" : "Chapter " + (chapter + 1) + ": " + ChapterNames[chapter];
            TextMeshProUGUI t = UIKit.Text(board.rectTransform, "Title", title, 54, TextStyle.Title, Color.white);
            UIKit.Place(t.rectTransform, 0.5f, 0.5f, 0, 26, 560, 70);
            UIKit.Wrap(t, false);
            t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = 54;
            int last = firstLevel + LevelsPerChapter - 1;
            string sub = open ? "Levels " + firstLevel + " to " + last
                       : beyond ? "You have reached the end of the path, for now" : "Levels " + firstLevel + " to " + last + " are coming soon";
            TextMeshProUGUI s = UIKit.Text(board.rectTransform, "Sub", sub, 36, TextStyle.Plain, new Color32(255, 234, 196, 255));
            UIKit.Place(s.rectTransform, 0.5f, 0.5f, 0, -38, 560, 50);
            UIKit.Wrap(s, false);
            s.enableAutoSizing = true; s.fontSizeMin = 24; s.fontSizeMax = 36;
            if (!open)
            {
                Image lk = UIKit.Image(board.rectTransform, "Lock", "ic_lock");
                UIKit.Place(lk.rectTransform, 0, 1, 20, -10, 96, 96);
            }
        }

        private void Node(int id, int current, int stars)
        {
            bool hard = id % 10 == 0;
            bool isCurrent = id == current;
            bool won = stars > 0;
            bool locked = !won && !isCurrent;
            float size = isCurrent ? CurrentSize : NodeSize;
            string color = hard ? "round_red" : (isCurrent ? "round_green" : "round_wood");
            Vector2 p = new Vector2(NodeX(id), NodeY(id));
            int level = id;
            WoodButton b = UIKit.Button(_chunk != null ? (Transform)_chunk : _content, "Level" + id, color, locked ? null : id.ToString(), locked ? "ic_lock" : null, size, size * 184f / 176f,
                delegate { Tapped(level, current); });
            RectTransform rt = (RectTransform)b.transform;
            Place(rt, p, size, size * 184f / 176f);
            if (b.Label != null) { b.Label.fontSizeMax = size * 0.42f; b.Label.margin = Vector4.zero; }
            if (locked)
            {
                b.Background.color = new Color(0.72f, 0.72f, 0.72f, 1);
                UIKit.Place(b.Icon.rectTransform, 0.5f, 0.5f, 0, 4, size * 0.46f, size * 0.46f);
            }
            if (hard)
            {
                Image tag = UIKit.Image(rt, "HardTag", "ui_pill_dark");
                UIKit.Place(tag.rectTransform, 0.5f, 0, HardTagShift(id), HardTagRaise, 124, 46);
                TextMeshProUGUI ht = UIKit.Text(tag.rectTransform, "Text", "HARD", 32, TextStyle.Title, Palette.Gold);
                UIKit.Stretch(ht.rectTransform);
                ht.rectTransform.offsetMin = new Vector2(0, 2);
            }
            if (won)
            {
                for (int i = 0; i < 3; i++)
                {
                    Image st = UIKit.Image(rt, "Star" + i, i < stars ? "ic_star" : "ic_star_empty");
                    float sx = (i - 1) * 46, sy = i == 1 ? 10 : 0;
                    UIKit.Place(st.rectTransform, 0.5f, 1, sx, sy + 8, 52, 52);
                }
            }
            if (isCurrent)
            {
                _currentNode = rt;
                Image maple = UIKit.Image(_chunk != null ? (Transform)_chunk : _content, "Maple", "mascot_maple");
                _maple = maple.rectTransform;
                Place(_maple, p + new Vector2(MapleSide(id) * (size * 0.5f + MapleBeside), MapleRaise), 112, 140);
            }
        }

        /// <summary>
        /// Which side of the current level Maple stands on (-1 left, +1 right): away from the path dots that lead on to the
        /// next level (to the level before it on the last level), so she touches no dot. Checked for every current level
        /// of a 30-level chapter: no button, star, HARD tag, dot or sign is covered, and she stays 89+ units inside the
        /// 1080-unit wide screen (the canvas is never narrower).
        /// </summary>
        private int MapleSide(int id)
        {
            int count = _count > 0 ? _count : R.Levels.Count;
            float d = id < count ? NodeX(id + 1) - NodeX(id) : NodeX(id - 1) - NodeX(id);
            if (Mathf.Abs(d) < 1) return NodeX(id) > 0 ? -1 : 1;
            return d > 0 ? -1 : 1;
        }

        /// <summary>
        /// Sideways shift of a hard level's HARD tag. The tag sits on the button's bottom rim (HardTagRaise), just above
        /// the stars of the level below. Only the middle star, raised a little, can still reach it, and only where the
        /// path runs almost straight down (levels 10, 70, 80 ... of the 7-level wave: 48 units apart) while the hard level
        /// is the current, bigger button. There the tag moves 40 units away from the level below, still on the button.
        /// Test r18: the tag used to hang under the button and covered level 9's middle star.
        /// </summary>
        private static float HardTagShift(int id)
        {
            if (id <= 1) return 0;
            const float Clear = 88; // half the tag (62) + half a star (26)
            float dx = NodeX(id) - NodeX(id - 1);
            if (Mathf.Abs(dx) >= Clear) return 0;
            return (dx >= 0 ? 1 : -1) * (Clear - Mathf.Abs(dx));
        }

        private void Tapped(int id, int current)
        {
            var d = R.Save.Data;
            bool open = id <= current || d.stars[id - 1] > 0;
            if (!open)
            {
                if (Debug.isDebugBuild)
                {
                    // testers can jump to any level in development builds (decision 5, 1 Jan 2027)
                    R.UI.Toast("Test build: level " + id + " opened");
                    R.PlayLevel(id);
                    return;
                }
                R.UI.Toast("Win level " + current + " to open the next one");
                return;
            }
            R.PlayLevel(id);
        }

        private void Update()
        {
            if (_count > 0 && Mathf.Abs(_content.anchoredPosition.y - _lastScrollY) > 60) RefreshChunks();
            float t = Time.unscaledTime;
            if (_maple != null) _maple.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.2f) * 6f);
            if (_currentNode != null && t - _shownAt > 0.4f)
            {
                float k = 1 + Mathf.Sin(t * 4.2f) * 0.05f;
                _currentNode.localScale = new Vector3(k, k, 1);
            }
        }
    }
}
