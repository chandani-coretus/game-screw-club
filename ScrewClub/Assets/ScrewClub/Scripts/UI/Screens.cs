// Screw Club - full screens: Splash, Home (clubhouse + Play) and the in-game top bar (HUD).

using ScrewClub.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    public abstract class ScreenBase : MonoBehaviour
    {
        protected GameRoot R;
        protected RectTransform Root;
        private CanvasGroup _group;
        public bool Visible { get; private set; }

        protected void BuildBase(GameRoot root)
        {
            R = root;
            Root = (RectTransform)transform;
            _group = gameObject.AddComponent<CanvasGroup>();
            gameObject.SetActive(false);
        }

        public virtual void Show()
        {
            Visible = true;
            gameObject.SetActive(true);
            _group.alpha = 0;
            _group.blocksRaycasts = true;
            Tween.Run(0.25f, delegate (float t) { _group.alpha = t; }, Ease.OutQuad, null, this);
        }

        public virtual void Hide()
        {
            Visible = false;
            gameObject.SetActive(false);
        }

        /// <summary>Counter pill: icon + number (coins, wood, stars).</summary>
        protected CountText Pill(Transform parent, string icon, float x, float y, float ax)
        {
            Image pill = UIKit.Image(parent, "Pill " + icon, "counter_pill");
            UIKit.Place(pill.rectTransform, ax, 1, x, y, 230, 92);
            Image ic = UIKit.Image(pill.rectTransform, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 20, 4, 96, 96);
            TextMeshProUGUI t = UIKit.Text(pill.rectTransform, "Value", "0", 50, TextStyle.Body, Color.white);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(72, 4);
            t.rectTransform.offsetMax = new Vector2(-14, 0);
            var c = t.gameObject.AddComponent<CountText>();
            c.Text = t;
            return c;
        }
    }

    // ====================================================================== splash

    public sealed class SplashScreen : ScreenBase
    {
        private Image _logo;
        private TextMeshProUGUI _studio;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            _logo = UIKit.Image(Root, "Logo", "logo");
            UIKit.Place(_logo.rectTransform, 0.5f, 0.5f, 0, 120, 960, 563);
            _studio = UIKit.Text(Root, "Studio", "BlueFeral", 46, TextStyle.Body, Palette.Cream);
            UIKit.Place(_studio.rectTransform, 0.5f, 0, 0, 120, 600, 80);
        }

        public override void Show()
        {
            base.Show();
            RectTransform rt = _logo.rectTransform;
            rt.localScale = Vector3.one * 0.3f;
            Tween.Run(0.6f, delegate (float t) { rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1f, t); }, Ease.OutBack, null, this);
        }
    }

    // ====================================================================== home

    public sealed class HomeScreen : ScreenBase
    {
        private CountText _coins, _wood, _stars;
        private WoodButton _play;
        private TextMeshProUGUI _chapter, _note;
        private RectTransform _mascot, _logo, _clubhouse;
        private float _toastUntil;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            _coins = Pill(Root, "icon_coin", 150, -70, 0);
            _wood = Pill(Root, "icon_wood", 400, -70, 0);
            _stars = Pill(Root, "icon_star", 650, -70, 0);
            WoodButton settings = UIKit.Button(Root, "Settings", "round_wood", null, "settings", 150, 156, delegate { R.UI.OpenSettings(); });
            UIKit.Place((RectTransform)settings.transform, 1, 1, -100, -82, 150, 156);

            _logo = UIKit.Image(Root, "Logo", "logo").rectTransform;
            UIKit.Place(_logo, 0.5f, 1, 0, -420, 900, 528);

            Image club = UIKit.Image(Root, "Clubhouse", "clubhouse", true);
            _clubhouse = club.rectTransform;
            UIKit.Place(_clubhouse, 0.5f, 0.5f, 0, -80, 820, 640);
            var clubBtn = club.gameObject.AddComponent<Button>();
            clubBtn.transition = Selectable.Transition.None;
            clubBtn.onClick.AddListener(delegate { Toast("The clubhouse opens soon!"); });

            _mascot = UIKit.Image(Root, "Mascot", "mascot_maple").rectTransform;
            UIKit.Place(_mascot, 0, 0, 175, 470, 330, 330);

            _chapter = UIKit.Text(Root, "Chapter", "Chapter 1", 46, TextStyle.Body, Palette.Cream);
            UIKit.Place(_chapter.rectTransform, 0.5f, 0, 90, 440, 600, 70);
            _play = UIKit.Button(Root, "Play", "green", "Play", "play", 600, 210, delegate { R.PlayNext(); });
            UIKit.Place((RectTransform)_play.transform, 0.5f, 0, 90, 300, 600, 210);
            _note = UIKit.Text(Root, "Note", "", 40, TextStyle.Body, Palette.Cream);
            UIKit.Place(_note.rectTransform, 0.5f, 0, 0, 120, 960, 120);
        }

        public override void Show()
        {
            base.Show();
            Refresh(false);
            RectTransform p = (RectTransform)_play.transform;
            p.localScale = Vector3.one * 0.6f;
            Tween.Run(0.45f, delegate (float t) { p.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, t); }, Ease.OutBack, null, this, true, 0.1f);
        }

        public void Refresh(bool animate)
        {
            var d = R.Save.Data;
            _coins.Set(d.coins, animate);
            _wood.Set(d.wood, animate);
            _stars.Set(d.TotalStars, animate);
            int count = R.Levels.Count;
            int next = Mathf.Clamp(d.nextLevel, 1, Mathf.Max(1, count));
            _play.Label.text = "Level " + next;
            _chapter.text = "Chapter " + ((next - 1) / 30 + 1);
            bool allDone = count > 0 && d.stars[count - 1] > 0 && next == count;
            if (_toastUntil < Time.unscaledTime)
                _note.text = allDone ? "You finished every level for now.\nMore levels are coming soon!" : "";
        }

        private void Toast(string text)
        {
            _note.text = text;
            _toastUntil = Time.unscaledTime + 2.5f;
            Transform c = _clubhouse;
            Tween.Run(0.3f, delegate (float t) { float k = 1 + Mathf.Sin(t * Mathf.PI) * 0.04f; c.localScale = new Vector3(k, k, 1); }, Ease.Linear, null, this);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            _mascot.anchoredPosition = new Vector2(175, 470 + Mathf.Abs(Mathf.Sin(t * 2.2f)) * 18);
            _mascot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 2.2f) * 4);
            _logo.anchoredPosition = new Vector2(0, -420 + Mathf.Sin(t * 1.3f) * 8);
            if (_toastUntil > 0 && _toastUntil < t) { _toastUntil = 0; Refresh(false); }
        }
    }

    // ====================================================================== in-game top bar

    public sealed class HudScreen : ScreenBase
    {
        private TextMeshProUGUI _level, _name, _moves, _timer, _hint;
        private Image _timerPill, _movesPill, _hintBox, _clock;
        private Image[] _stars = new Image[3];
        private int _shownMoves = -1, _shownStars = -1, _shownSeconds = -1;
        private RectTransform _hintRt;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            WoodButton pause = UIKit.Button(Root, "Pause", "round_wood", null, "pause", 150, 156, delegate { R.UI.OpenPause(); });
            UIKit.Place((RectTransform)pause.transform, 0, 1, 100, -100, 150, 156);

            _level = UIKit.Text(Root, "Level", "Level 1", 76, TextStyle.Title, Color.white);
            UIKit.Place(_level.rectTransform, 0.5f, 1, 0, -78, 520, 100);
            _name = UIKit.Text(Root, "Name", "", 40, TextStyle.Body, Palette.Cream);
            UIKit.Place(_name.rectTransform, 0.5f, 1, 0, -152, 560, 56);

            _movesPill = UIKit.Image(Root, "Moves", "counter_pill");
            UIKit.Place(_movesPill.rectTransform, 1, 1, -150, -78, 240, 96);
            _moves = UIKit.Text(_movesPill.rectTransform, "Value", "0", 48, TextStyle.Body, Color.white);
            UIKit.Stretch(_moves.rectTransform);
            _moves.rectTransform.offsetMin = new Vector2(10, 4);
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = UIKit.Image(Root, "Star" + i, "icon_star");
                UIKit.Place(_stars[i].rectTransform, 1, 1, -214 + i * 64, -172, 62, 62);
            }

            _timerPill = UIKit.Image(Root, "Timer", "counter_pill");
            UIKit.Place(_timerPill.rectTransform, 1, 1, -150, -78, 240, 96);
            _clock = UIKit.Image(_timerPill.rectTransform, "Clock", "icon_clock");
            UIKit.Place(_clock.rectTransform, 0, 0.5f, 22, 4, 92, 92);
            _timer = UIKit.Text(_timerPill.rectTransform, "Value", "0:00", 50, TextStyle.Body, Color.white);
            UIKit.Stretch(_timer.rectTransform);
            _timer.rectTransform.offsetMin = new Vector2(70, 4);

            _hintBox = UIKit.Image(Root, "Hint", "panel_paper");
            _hintRt = _hintBox.rectTransform;
            UIKit.Place(_hintRt, 0.5f, 0, 0, 150, 920, 150);
            _hint = UIKit.Text(_hintRt, "Text", "", 46, TextStyle.Plain, Palette.Ink);
            UIKit.Stretch(_hint.rectTransform);
            _hint.rectTransform.offsetMin = new Vector2(40, 18);
            _hint.rectTransform.offsetMax = new Vector2(-40, -18);
            _hint.enableAutoSizing = true; _hint.fontSizeMin = 28; _hint.fontSizeMax = 46;
            _hintBox.gameObject.SetActive(false);
        }

        public override void Show()
        {
            base.Show();
            var L = R.Game.Level;
            if (L == null) return;
            _level.text = "Level " + L.Id;
            _name.text = L.Challenge ? "<color=#FFD65C>Challenge!</color>  " + L.Name : L.Name;
            _timerPill.gameObject.SetActive(L.Challenge);
            _movesPill.gameObject.SetActive(!L.Challenge);
            _shownMoves = _shownStars = _shownSeconds = -1;
            RectTransform lr = _level.rectTransform;
            lr.localScale = Vector3.zero;
            Tween.Run(0.4f, delegate (float t) { lr.localScale = Vector3.one * t; }, Ease.OutBack, null, this);
            Refresh();
        }

        public void SetHint(string text)
        {
            bool on = !string.IsNullOrEmpty(text);
            if (!on) { _hintBox.gameObject.SetActive(false); return; }
            bool changed = _hint.text != text || !_hintBox.gameObject.activeSelf;
            _hint.text = text;
            _hintBox.gameObject.SetActive(true);
            if (changed)
            {
                RectTransform rt = _hintRt;
                rt.localScale = Vector3.one * 0.85f;
                Tween.Run(0.3f, delegate (float t) { rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.85f, 1, t); }, Ease.OutBack, null, this);
            }
        }

        private void Update() { Refresh(); }

        private void Refresh()
        {
            GameController g = R.Game;
            if (g.Level == null) return;
            if (g.Level.Challenge)
            {
                int secs = Mathf.CeilToInt(g.TimeLeft);
                if (secs != _shownSeconds)
                {
                    _shownSeconds = secs;
                    _timer.text = (secs / 60) + ":" + (secs % 60).ToString("00");
                    _timer.color = secs <= 10 ? Palette.Red : Color.white;
                    if (secs <= 10 && secs > 0)
                    {
                        RectTransform rt = _timerPill.rectTransform;
                        Tween.Run(0.25f, delegate (float t) { float k = 1 + Mathf.Sin(t * Mathf.PI) * 0.1f; rt.localScale = new Vector3(k, k, 1); }, Ease.Linear, null, this);
                    }
                }
                int st = ScrewClub.Core.Scoring.StarsForTime(g.TimeLeft, g.Level.TimeLimitSeconds);
                ShowStars(st);
            }
            else
            {
                if (g.Moves != _shownMoves)
                {
                    _shownMoves = g.Moves;
                    _moves.text = "<size=30>Moves</size> " + g.Moves;
                }
                ShowStars(ScrewClub.Core.Scoring.StarsForMoves(g.Level, g.Moves));
            }
        }

        private void ShowStars(int n)
        {
            n = Mathf.Max(1, n);
            if (n == _shownStars) return;
            bool drop = _shownStars > n;
            _shownStars = n;
            for (int i = 0; i < 3; i++)
            {
                bool on = i < n;
                _stars[i].color = on ? Color.white : new Color(0.25f, 0.18f, 0.12f, 0.75f);
                if (!on && drop && i == n)
                {
                    RectTransform rt = _stars[i].rectTransform;
                    Tween.Run(0.35f, delegate (float t) { float k = 1 + Mathf.Sin(t * Mathf.PI) * 0.35f; rt.localScale = new Vector3(k, k, 1); }, Ease.Linear, null, this);
                }
            }        }
    }
}
