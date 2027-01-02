// Screw Club - the interface root: canvas, notch-safe area, layers, board taps, tutorial hand,
// combo messages, screen fades, and the list of screens and pop-ups.

using System;
using System.Collections.Generic;
using ScrewClub.Game;
using ScrewClub.Services.Online;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    public sealed class UIRoot : MonoBehaviour
    {
        public const float RefWidth = 1080, RefHeight = 1920;
        public const float HudTop = 350;     // reference pixels kept free for the top bar (pause, level, coins, moves)
        public const float HudBottom = 345;  // reference pixels kept free at the bottom (the booster tray)

        public Canvas Canvas { get; private set; }
        public RectTransform Safe { get; private set; }
        public TutorialHand Hand { get; private set; }

        public SplashScreen Splash { get; private set; }
        public HomeScreen Home { get; private set; }
        public HudScreen Hud { get; private set; }
        public MapScreen Map { get; private set; }
        public SettingsPopup Settings { get; private set; }
        public LevelCompletePopup Complete { get; private set; }
        public MessagePopup Stuck { get; private set; }
        public MessagePopup Quit { get; private set; }
        public MessagePopup Soon { get; private set; }
        public DevPopup Dev { get; private set; }
        public MessagePopup CloudChoice { get; private set; }
        public MessagePopup UpdateNeeded { get; private set; }
        public AccountPopup Account { get; private set; }
        // Phase 3
        public ShopPopup Shop { get; private set; }
        public SkinsPopup Skins { get; private set; }
        public DailyPopup Daily { get; private set; }
        public MissionsPopup Missions { get; private set; }
        public RewardPopup Reward { get; private set; }
        public BuyBoosterPopup BuyBooster { get; private set; }
        public HelpPopup Help { get; private set; }
        public MessagePopup DeleteConfirm { get; private set; }

        private CanvasScaler _scaler;
        private RectTransform _screens, _popups, _fx, _popupFx, _fadeLayer;
        private Image _fade;
        private BoardTouch _touch;
        private GameRoot R;
        private readonly List<Popup> _allPopups = new List<Popup>();

        public float ScaleFactor
        {
            get
            {
                float match = _scaler != null ? _scaler.matchWidthOrHeight : 0;
                float lw = Mathf.Log(Screen.width / RefWidth, 2), lh = Mathf.Log(Screen.height / RefHeight, 2);
                return Mathf.Pow(2, Mathf.Lerp(lw, lh, match));
            }
        }

        public float TopReservedPx { get { return HudTop * ScaleFactor; } }
        public float BottomReservedPx { get { return HudBottom * ScaleFactor; } }
        public float HomeTopReservedPx { get { return HomeScreen.TopReserved * ScaleFactor + SafeInsetTop; } }
        public float HomeBottomReservedPx { get { return HomeScreen.BottomReserved * ScaleFactor + SafeInsetBottom; } }
        private float SafeInsetTop { get { return Mathf.Max(0, Screen.height - Screen.safeArea.yMax); } }
        private float SafeInsetBottom { get { return Mathf.Max(0, Screen.safeArea.yMin); } }

        public void Build(GameRoot root)
        {
            R = root;
            gameObject.layer = 5;
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 10;
            _scaler = gameObject.AddComponent<CanvasScaler>();
            _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            _scaler.referenceResolution = new Vector2(RefWidth, RefHeight);
            _scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            _scaler.referencePixelsPerUnit = 100;
            UpdateMatch();
            gameObject.AddComponent<GraphicRaycaster>();

            var rt = (RectTransform)transform;
            _touch = UIKit.Stretch(UIKit.Rect(rt, "BoardTouch")).gameObject.AddComponent<BoardTouch>();
            _touch.color = new Color(0, 0, 0, 0);
            _touch.OnTap = delegate (Vector2 p)
            {
                if (Home.Visible) { if (R.Home3D != null) R.Home3D.OnTap(p); }
                else if (R.Game != null) R.Game.OnBoardTap(p);
            };
            _touch.gameObject.SetActive(false);

            Safe = UIKit.Stretch(UIKit.Rect(rt, "SafeArea"));
            Safe.gameObject.AddComponent<SafeArea>();
            _screens = UIKit.Stretch(UIKit.Rect(Safe, "Screens"));
            _fx = UIKit.Stretch(UIKit.Rect(Safe, "Fx"));
            _popups = UIKit.Stretch(UIKit.Rect(Safe, "Popups"));
            _popupFx = UIKit.Stretch(UIKit.Rect(Safe, "PopupFx")); // confetti and flying rewards, drawn above windows
            _fadeLayer = UIKit.Stretch(UIKit.Rect(rt, "Fade"));
            _fade = UIKit.Image(_fadeLayer, "Black", "white", true);
            _fade.preserveAspect = false;
            UIKit.Stretch(_fade.rectTransform);
            _fade.color = new Color(0.12f, 0.07f, 0.04f, 0);
            _fade.raycastTarget = false;

            Hud = New<HudScreen>(_screens, "Hud"); Hud.Build(R);
            Home = New<HomeScreen>(_screens, "Home"); Home.Build(R);
            Map = New<MapScreen>(_screens, "Map"); Map.Build(R);
            Splash = New<SplashScreen>(_screens, "Splash"); Splash.Build(R);

            Hand = New<TutorialHand>(_fx, "TutorialHand"); Hand.Build(R, this);

            Settings = AddPopup(New<SettingsPopup>(_popups, "Settings")); Settings.Build(R);
            Complete = AddPopup(New<LevelCompletePopup>(_popups, "LevelComplete")); Complete.Build(R, _popupFx);
            Stuck = AddPopup(New<MessagePopup>(_popups, "Stuck"));
            Stuck.Build("No Moves Left", "The planks are stuck.\nUndo a move or try again!", "ic_restart", "Try Again", "green",
                delegate { Stuck.Close(); R.Game.Restart(); }, "Undo", delegate { StuckUndo(); });
            Stuck.SetOffset(-220); // Maple's worried face above the board stays in view
            Stuck.SetIconColor(new Color32(196, 120, 50, 255));
            Quit = AddPopup(New<MessagePopup>(_popups, "Quit"));
            Quit.Build("Leaving?", "Your progress is saved.\nSee you soon at the club!", "ic_home", "Stay", "green",
                delegate { Quit.Close(); }, "Quit", delegate { R.QuitApp(); });
            Quit.SetIconColor(new Color32(196, 120, 50, 255)); // a white icon on the cream card was hard to see
            Soon = AddPopup(New<MessagePopup>(_popups, "Soon"));
            Soon.Build("Coming Soon", "", "ic_lock", "OK", "green", delegate { Soon.Close(); }, null, null);
            Soon.SetIconColor(new Color32(196, 120, 50, 255));
            Dev = AddPopup(New<DevPopup>(_popups, "Dev")); Dev.Build(R);

            Shop = AddPopup(New<ShopPopup>(_popups, "Shop")); Shop.Build(R);
            Skins = AddPopup(New<SkinsPopup>(_popups, "Skins")); Skins.Build(R);
            Daily = AddPopup(New<DailyPopup>(_popups, "Daily")); Daily.Build(R);
            Missions = AddPopup(New<MissionsPopup>(_popups, "Missions")); Missions.Build(R);
            BuyBooster = AddPopup(New<BuyBoosterPopup>(_popups, "BuyBooster")); BuyBooster.Build(R);
            Help = AddPopup(New<HelpPopup>(_popups, "Help")); Help.Build(R);
            DeleteConfirm = AddPopup(New<MessagePopup>(_popups, "DeleteConfirm"));
            DeleteConfirm.Build("Delete Account?", "This deletes your progress, coins, boosters and skins on this phone and signs you out. It cannot be undone.",
                "ic_close", "Keep", "green", delegate { DeleteConfirm.Close(); }, "Delete", delegate { DeleteConfirm.Close(); R.DeleteAccount(); });
            DeleteConfirm.SetIconColor(new Color32(200, 60, 40, 255));
            Reward = AddPopup(New<RewardPopup>(_popups, "Reward")); Reward.Build(R);   // last: it opens over the others
        }

        public void OpenShop(int tab) { Shop.OpenTab(tab); }

        private string _cloudJson, _storeUrl;

        /// <summary>Connects the Game Platform events (cloud save conflict, forced update) to pop-ups.</summary>
        public void HookOnline(OnlineSync online)
        {
            if (online == null) return;
            Account = AddPopup(New<AccountPopup>(_popups, "Account")); Account.Build(R);
            CloudChoice = AddPopup(New<MessagePopup>(_popups, "CloudChoice"));
            CloudChoice.Build("Progress Found", "Another device has saved more progress.\nWhich one do you want to keep?", "icon_star",
                "Keep Online", "green", delegate { CloudChoice.Close(); if (_cloudJson != null) online.KeepCloud(_cloudJson); _cloudJson = null; ShowHomeIfIdle(); },
                "Keep This Phone", delegate { CloudChoice.Close(); _cloudJson = null; online.KeepDevice(); });
            CloudChoice.BackCloses = false;
            UpdateNeeded = AddPopup(New<MessagePopup>(_popups, "UpdateNeeded"));
            UpdateNeeded.Build("Update Ready", "A new version of Screw Club is available.\nPlease update to keep playing online.", "icon_next",
                "Update", "green", delegate { UpdateNeeded.Close(); if (!string.IsNullOrEmpty(_storeUrl)) Application.OpenURL(_storeUrl); },
                "Later", delegate { UpdateNeeded.Close(); });

            online.CloudConflict = delegate (string json, ScrewClub.Services.PlayerData cloud)
            {
                _cloudJson = json;
                if (!CloudChoice.IsOpen) CloudChoice.Open();
            };
            online.UpdateRequired = delegate (string url)
            {
                _storeUrl = url;
                if (!UpdateNeeded.IsOpen) UpdateNeeded.Open();
            };
        }

        // After adopting a cloud save, refresh the Home counters (nothing to do while a level is running).
        private void ShowHomeIfIdle()
        {
            if (Home != null && Home.gameObject.activeInHierarchy) ShowHome();
        }

        private T New<T>(Transform parent, string name) where T : Component
        {
            RectTransform rt = UIKit.Stretch(UIKit.Rect(parent, name));
            return rt.gameObject.AddComponent<T>();
        }

        private T AddPopup<T>(T p) where T : Popup
        {
            _allPopups.Add(p);
            return p;
        }

        private void UpdateMatch()
        {
            // Phones (tall): fit the width. Tablets (wider than 9:16): fit the height so nothing gets too big.
            float aspect = Screen.width / (float)Mathf.Max(1, Screen.height);
            _scaler.matchWidthOrHeight = aspect > RefWidth / RefHeight + 0.01f ? 1f : 0f;
        }

        private int _lastW, _lastH;
        private void Update()
        {
            if (Screen.width != _lastW || Screen.height != _lastH)
            {
                _lastW = Screen.width; _lastH = Screen.height;
                UpdateMatch();
            }
        }

        // ------------------------------------------------------------------ screens

        public void ShowSplash() { HideAllScreens(); Splash.Show(); }

        public void ShowHome()
        {
            HideAllScreens();
            _touch.gameObject.SetActive(true); // taps on the 3D clubhouse
            Home.Show();
        }

        /// <summary>The Level Map (no board taps: the map scrolls and its buttons open levels).</summary>
        public void ShowMap()
        {
            HideAllScreens();
            Map.Show();
        }

        public void ShowHud()
        {
            HideAllScreens();
            _touch.gameObject.SetActive(true);
            Hud.Show();
        }

        private void HideAllScreens()
        {
            Splash.Hide(); Home.Hide(); Hud.Hide(); Map.Hide();
            _touch.gameObject.SetActive(false);
            SetHint(null);
            Hand.Hide();
            foreach (Popup p in _allPopups) if (p.IsOpen) p.Close();
        }

        /// <summary>Fades to the wood colour, runs 'middle', and fades back in.</summary>
        public bool InTransition { get; private set; }

        public void Transition(Action middle)
        {
            if (InTransition) return; // one at a time (e.g. "Next" and the back key pressed together)
            InTransition = true;
            _fade.raycastTarget = true;
            Tween.Run(0.22f, delegate (float t) { _fade.color = new Color(0.12f, 0.07f, 0.04f, t); }, Ease.InQuad, delegate
            {
                try
                {
                    if (middle != null) middle();
                }
                catch (Exception e) { Debug.LogException(e); }
                finally
                {
                    // always fade back in, even if something went wrong, so the screen never stays dark
                    Tween.Run(0.3f, delegate (float t) { _fade.color = new Color(0.12f, 0.07f, 0.04f, 1 - t); }, Ease.OutQuad,
                        delegate { _fade.raycastTarget = false; InTransition = false; }, this, true, 0.05f);
                }
            }, this);
        }

        // ------------------------------------------------------------------ pop-ups

        public void OpenPause()
        {
            if (Settings.IsOpen || InTransition || R.Game.Phase != PlayPhase.Playing) return;
            R.Game.SetPaused(true);
            Settings.OpenFor(true);
        }

        public void OpenSettings() { Settings.OpenFor(false); }
        public void OpenAccount() { if (Account != null) Account.Open(); }

        public void ShowStuck() { Stuck.Open(); if (R.Game.Level != null) R.Online.LevelFailed(R.Game.Level.Id, "no_moves"); }
        public void ShowLevelComplete(LevelResult res)
        {
            // the top bar steps aside so the coin, wood and star totals can fly to the top of the screen
            Hud.Hide();
            Hand.Hide();
            Complete.Show(res);
        }
        public void ShowQuit() { Quit.Open(); }

        /// <summary>"Coming in a later phase" window for features that are not built yet.</summary>
        public void ShowSoon(string title, string message)
        {
            if (Soon.IsOpen) return;
            Soon.SetTexts(title, message, "ic_lock");
            Soon.Open();
        }

        private void StuckUndo()
        {
            if (R.Save.Data.undo <= 0)
            {
                if (R.Wallet.Coins >= ScrewClub.Core.Boosters.Prices[0] && R.Wallet.BuyBooster(ScrewClub.Core.Booster.Undo)) Toast("Bought 1 Undo");
                else { Toast("No Undos left. Try again!"); return; }
            }
            Stuck.Close();
            if (R.Game.Undo())
            {
                R.Wallet.UseOne(ScrewClub.Core.Booster.Undo);
                Hud.RefreshBoosters();
            }
        }

        /// <summary>Short message that pops up in the middle of the screen and fades away.</summary>
        public void Toast(string text)
        {
            Image bg = UIKit.Image(_popupFx, "Toast", "ui_toast", true);
            RectTransform rt = bg.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            // long messages get two lines and stay longer: squeezed into one line they shrank to tiny text and were
            // gone before they could be read (Phase 3 test: "Nothing to restore: ..." on the tablet)
            bool longText = text != null && text.Length > 34;
            rt.sizeDelta = new Vector2(longText ? 860 : 760, longText ? 190 : 130);
            rt.anchoredPosition = new Vector2(0, -200);
            bg.raycastTarget = false;
            TextMeshProUGUI t = UIKit.Text(rt, "Text", text, 46, TextStyle.Title, Color.white);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(36, 10);
            t.rectTransform.offsetMax = new Vector2(-36, -6);
            UIKit.Wrap(t, longText);
            t.enableAutoSizing = true; t.fontSizeMin = 30; t.fontSizeMax = longText ? 42 : 46;
            float duration = longText ? Mathf.Min(3.6f, 1.9f + 0.03f * (text.Length - 34)) : 1.9f;
            t.raycastTarget = false;
            CanvasGroup g = bg.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = false;
            Tween.Run(duration, delegate (float k)
            {
                float s = k < 0.12f ? Tween.Evaluate(Ease.OutBack, k / 0.12f) : 1f;
                rt.localScale = new Vector3(s, s, 1);
                rt.anchoredPosition = new Vector2(0, -200 + 60 * k);
                g.alpha = k < 0.8f ? 1 : 1 - (k - 0.8f) / 0.2f;
            }, Ease.Linear, delegate { Destroy(rt.gameObject); }, rt);
        }

        public bool AnyPopupOpen
        {
            get
            {
                foreach (Popup p in _allPopups) if (p.IsOpen) return true;
                return false;
            }
        }

        /// <summary>Android back button. Returns true if a pop-up or screen handled it.</summary>
        public bool HandleBack()
        {
            for (int i = _popups.childCount - 1; i >= 0; i--)
            {
                var p = _popups.GetChild(i).GetComponent<Popup>();
                if (p != null && p.IsOpen) return p.OnBack();
            }
            return false;
        }

        // ------------------------------------------------------------------ in-game extras

        public void SetHint(string text) { Hud.SetHint(text); }

        public Vector2 WorldToCanvas(Vector3 world, RectTransform space)
        {
            Vector2 screen = R.Camera.WorldToScreen(world);
            Vector2 local;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, null, out local);
            return local;
        }

        private static readonly string[] ComboWords = { "Nice!", "Great!", "Super!", "Amazing!", "Woodtastic!" };

        public void ShowCombo(int combo, Vector3 world)
        {
            int i = Mathf.Clamp(combo - 2, 0, ComboWords.Length - 1);
            R.Audio.Play("sfx_combo", 0.9f, 1f + 0.09f * Mathf.Min(combo - 2, 6));
            TextMeshProUGUI t = UIKit.Text(_fx, "Combo", ComboWords[i], 96 + 8 * i, TextStyle.Title, Color.white);
            t.colorGradient = new VertexGradient(new Color32(255, 246, 170, 255), new Color32(255, 246, 170, 255), new Color32(255, 170, 60, 255), new Color32(255, 170, 60, 255));
            t.enableVertexGradient = true;
            UIKit.Wrap(t, false);
            RectTransform rt = t.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(900, 160);
            Vector2 start = WorldToCanvas(world, _fx);
            start.x = Mathf.Clamp(start.x, -260, 260);
            rt.anchoredPosition = start;
            rt.localRotation = Quaternion.Euler(0, 0, UnityEngine.Random.Range(-6f, 6f));
            Tween.Run(1.1f, delegate (float k)
            {
                float s = k < 0.25f ? Tween.Evaluate(Ease.OutBack, k / 0.25f) : 1f;
                rt.localScale = Vector3.one * s;
                rt.anchoredPosition = start + new Vector2(0, 160 * k);
                t.alpha = k < 0.7f ? 1 : 1 - (k - 0.7f) / 0.3f;
            }, Ease.Linear, delegate { Destroy(rt.gameObject); }, rt);
        }

        /// <summary>
        /// Tutorial swing guide: dotted arc along the path of the swinging plank's far end (world points, in order), an
        /// arrow at its end and a ring on the screw it swings on. The dots appear while the plank swings, then fade.
        /// </summary>
        public void ShowSwingGuide(List<Vector3> path, Vector3 pivot, float swingTime)
        {
            if (path == null || path.Count < 2) return;
            var made = new List<Graphic>();
            Image ring = UIKit.Image(_fx, "SwingPivot", "hole_glow");
            ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            ring.rectTransform.sizeDelta = new Vector2(170, 170);
            ring.rectTransform.anchoredPosition = WorldToCanvas(pivot, _fx);
            ring.color = new Color(1f, 0.95f, 0.6f, 0);
            made.Add(ring);
            var dots = new List<Image>();
            for (int i = 1; i < path.Count; i++)
            {
                Image dot = UIKit.Image(_fx, "SwingDot", "fx_glow");
                RectTransform rt = dot.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
                bool last = i == path.Count - 1;
                if (last)
                {
                    // arrow head pointing along the swing
                    dot.sprite = GameAssets.Sprite("icon_next");
                    Vector2 a = WorldToCanvas(path[i - 1], _fx), b = WorldToCanvas(path[i], _fx);
                    rt.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg);
                    rt.sizeDelta = new Vector2(96, 96);
                }
                else rt.sizeDelta = new Vector2(58, 58);
                rt.anchoredPosition = WorldToCanvas(path[i], _fx);
                dot.color = new Color(1f, 0.93f, 0.45f, 0);
                dots.Add(dot);
                made.Add(dot);
            }
            float total = swingTime + 1.6f;
            Tween.Run(total, delegate (float k)
            {
                float time = k * total;
                float fade = time < swingTime + 0.9f ? 1 : 1 - (time - swingTime - 0.9f) / 0.7f;
                ring.color = new Color(1f, 0.95f, 0.6f, 0.9f * fade * Mathf.Clamp01(time * 6));
                ring.rectTransform.localScale = Vector3.one * (0.8f + 0.15f * Mathf.Sin(time * 9));
                for (int i = 0; i < dots.Count; i++)
                {
                    // follows the plank's end: the swing speeds up like a falling weight (PlankView.AnimateSwing)
                    float f = (i + 1) / (float)dots.Count;
                    float appear = swingTime * Mathf.Acos(1 - f) * 2 / Mathf.PI;
                    float a = Mathf.Clamp01((time - appear) * 8) * fade;
                    dots[i].color = new Color(1f, 0.93f, 0.45f, a);
                }
            }, Ease.Linear, delegate { foreach (Graphic g in made) if (g != null) Destroy(g.gameObject); }, _fx);
        }

        public RectTransform FxLayer { get { return _fx; } }
    }

    /// <summary>Invisible full-screen layer under the interface; taps here go to the board.
    /// Because it sits under the buttons, a tap on a button never reaches the board.</summary>
    public sealed class BoardTouch : Graphic, IPointerDownHandler
    {
        public Action<Vector2> OnTap;
        private int _activePointer = int.MinValue;
        private float _activeSince;

        protected override void OnPopulateMesh(VertexHelper vh) { vh.Clear(); } // draws nothing, still catches taps

        public void OnPointerDown(PointerEventData e)
        {
            // one finger at a time: a second finger touching within a moment is ignored
            if (_activePointer != int.MinValue && _activePointer != e.pointerId && Time.unscaledTime - _activeSince < 0.15f) return;
            _activePointer = e.pointerId;
            _activeSince = Time.unscaledTime;
            if (OnTap != null) OnTap(e.position);
        }
    }

    /// <summary>Keeps its children inside the notch-free part of the screen.</summary>
    public sealed class SafeArea : MonoBehaviour
    {
        private Rect _last;
        private Vector2Int _lastSize;

        private void OnEnable() { Apply(); }

        private void Update()
        {
            if (Screen.safeArea != _last || _lastSize.x != Screen.width || _lastSize.y != Screen.height) Apply();
        }

        private void Apply()
        {
            Rect s = Screen.safeArea;
            _last = s;
            _lastSize = new Vector2Int(Screen.width, Screen.height);
            if (Screen.width <= 0 || Screen.height <= 0) return;
            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(s.xMin / Screen.width, s.yMin / Screen.height);
            rt.anchorMax = new Vector2(s.xMax / Screen.width, s.yMax / Screen.height);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }
    }

    /// <summary>Pointing hand used in the tutorial levels. Follows a point on the board.</summary>
    public sealed class TutorialHand : MonoBehaviour
    {
        private RectTransform _rt, _hand, _ring;
        private Image _ringImg, _handImg;
        private UIRoot _ui;
        private Vector3 _world;
        private bool _shown;
        private float _shownAt, _delay;
        private float _nudge;

        public void Build(GameRoot root, UIRoot ui)
        {
            _ui = ui;
            _rt = (RectTransform)transform;
            _rt.anchorMin = _rt.anchorMax = new Vector2(0.5f, 0.5f);
            _rt.sizeDelta = Vector2.zero;
            _ringImg = UIKit.Image(_rt, "Ring", "hole_glow");
            _ring = _ringImg.rectTransform;
            UIKit.Place(_ring, 0.5f, 0.5f, 0, 0, 150, 150);
            _handImg = UIKit.Image(_rt, "Hand", "icon_hand");
            _hand = _handImg.rectTransform;
            _hand.anchorMin = _hand.anchorMax = new Vector2(0.5f, 0.5f);
            _hand.pivot = new Vector2(0.42f, 0.95f); // fingertip
            _hand.sizeDelta = new Vector2(170, 170);
            gameObject.SetActive(false);
        }

        public void PointAt(Vector3 world, float delay)
        {
            _world = world;
            _delay = delay;
            if (!_shown) _shownAt = Time.unscaledTime;
            else _shownAt = Time.unscaledTime - 0.3f;
            _shown = true;
            gameObject.SetActive(true);
            Place();
        }

        public void Hide()
        {
            _shown = false;
            gameObject.SetActive(false);
        }

        /// <summary>The player tapped something else: wiggle to draw attention.</summary>
        public void Nudge()
        {
            _nudge = 0.4f;
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: hand nudge");
            if (GameRoot.I != null) GameRoot.I.Audio.Play("sfx_tap_blocked", 0.4f, 1.2f);
        }

        private void Place()
        {
            var parent = (RectTransform)_rt.parent;
            _rt.anchoredPosition = _ui.WorldToCanvas(_world, parent);
        }

        private void Update()
        {
            if (!_shown) return;
            Place();
            float t = Time.unscaledTime - _shownAt - _delay;
            float a = Mathf.Clamp01(t * 4f);
            _handImg.color = new Color(1, 1, 1, a);
            float cycle = Mathf.Repeat(Mathf.Max(0, t), 1.1f) / 1.1f;
            float press = cycle < 0.35f ? Mathf.Sin(cycle / 0.35f * Mathf.PI) : 0f;
            float wob = 0;
            if (_nudge > 0) { _nudge -= Time.unscaledDeltaTime; wob = Mathf.Sin(_nudge * 50f) * 14f * _nudge / 0.4f; }
            _hand.anchoredPosition = new Vector2(8 + wob, -6 - 34 * (1 - press));
            _hand.localScale = Vector3.one * (1 - 0.08f * press);
            float ringK = cycle < 0.35f ? 0 : (cycle - 0.35f) / 0.65f;
            _ring.localScale = Vector3.one * (0.6f + 0.8f * ringK);
            _ringImg.color = new Color(1, 0.95f, 0.6f, a * (1 - ringK) * 0.9f);
        }
    }
}
