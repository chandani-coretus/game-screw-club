// Screw Club - full screens in the Phase 1 look: animated logo Splash, the Home screen over the 3D
// clubhouse (counters, logo, next upgrade, pulsing Play button, bottom menu) and the gameplay HUD
// (pause, level title, coins, moves and stars, booster tray).

using System;
using ScrewClub.Game;
using ScrewClub.Geo;
using ScrewClub.Services;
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

        /// <summary>Dark counter pill with a big icon overlapping its left end (coins, logs, stars).</summary>
        protected CountText Counter(Transform parent, string icon, float ax, float x, float y, float w)
        {
            Image pill = UIKit.Image(parent, "Counter " + icon, "ui_pill_dark");
            UIKit.Place(pill.rectTransform, ax, 1, x, y, w, 92);
            Image ic = UIKit.Image(pill.rectTransform, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 6, 2, 118, 118);
            TextMeshProUGUI t = UIKit.Text(pill.rectTransform, "Value", "0", 52, TextStyle.Title, Color.white);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(64, 2);
            t.rectTransform.offsetMax = new Vector2(-12, 0);
            UIKit.Wrap(t, false);
            t.enableAutoSizing = true; t.fontSizeMin = 26; t.fontSizeMax = 52;
            var c = t.gameObject.AddComponent<CountText>();
            c.Text = t;
            return c;
        }

        /// <summary>Coins with a separate green + button (opens the shop in Phase 3).</summary>
        protected CountText CoinCounter(Transform parent, float ax, float x, float y)
        {
            CountText c = Counter(parent, "ic_coin", ax, x, y, 290);
            c.Text.rectTransform.offsetMax = new Vector2(-62, 0);
            Pressable plus = Pressable.Create(parent, "CoinPlus", "ui_plus", 84, 84, delegate { if (R.Game.Phase == PlayPhase.Playing) R.Game.SetPaused(true); R.UI.Shop.Closed = delegate { if (R.Game.Phase == PlayPhase.Playing) R.Game.SetPaused(false); }; R.UI.OpenShop(0); });
            RectTransform prt = (RectTransform)plus.transform;
            UIKit.Place(prt, ax, 1, x + 145 - 26, y, 84, 84);
            return c;
        }

        protected static string Thousands(int v) { return v.ToString("#,0"); }
    }

    // ====================================================================== splash

    /// <summary>The logo drops in, then its two screws spin in one after the other. Tap to skip.</summary>
    public sealed class SplashScreen : ScreenBase
    {
        public Action Skip;
        private RectTransform _logo;
        private RectTransform[] _screws = new RectTransform[2];
        private TextMeshProUGUI _studio;
        private const float LogoW = 920, LogoH = 575;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            Pressable tap = Pressable.Create(Root, "TapToSkip", "white", 10, 10, delegate { if (Skip != null) Skip(); });
            tap.ClickSound = null;
            UIKit.Stretch((RectTransform)tap.transform);
            tap.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            tap.enabled = true;
            _logo = UIKit.Image(Root, "Logo", "logo_noscrews").rectTransform;
            UIKit.Place(_logo, 0.5f, 0.5f, 0, 160, LogoW, LogoH);
            float k = LogoW / 1024f;
            float[] sx = { 234.4f, 789.6f }, sy = { 454.5f, 425.5f };
            for (int i = 0; i < 2; i++)
            {
                _screws[i] = UIKit.Image(_logo, "Screw" + i, "logo_screw").rectTransform;
                _screws[i].anchorMin = _screws[i].anchorMax = new Vector2(0, 1);
                _screws[i].pivot = new Vector2(0.5f, (128f - 58f) / 128f);
                _screws[i].sizeDelta = new Vector2(128 * k, 128 * k);
                _screws[i].anchoredPosition = new Vector2(sx[i] * k, -sy[i] * k);
            }
            _studio = UIKit.Text(Root, "Studio", "BlueFeral", 46, TextStyle.Title, Color.white);
            UIKit.Place(_studio.rectTransform, 0.5f, 0, 0, 140, 600, 80);
        }

        public override void Show()
        {
            base.Show();
            RectTransform rt = _logo;
            rt.anchoredPosition = new Vector2(0, 1400);
            Tween.Run(0.7f, delegate (float t) { rt.anchoredPosition = new Vector2(0, Mathf.LerpUnclamped(1400, 160, t)); }, Ease.OutBounce, null, this);
            for (int i = 0; i < 2; i++)
            {
                RectTransform s = _screws[i];
                Image img = s.GetComponent<Image>();
                img.color = new Color(1, 1, 1, 0);
                s.localScale = Vector3.one * 2f;
                float delay = 0.75f + i * 0.22f;
                int idx = i;
                Tween.Run(0.32f, delegate (float t)
                {
                    img.color = new Color(1, 1, 1, Mathf.Clamp01(t * 3));
                    s.localScale = Vector3.one * Mathf.Lerp(2f, 1f, t);
                    s.localRotation = Quaternion.Euler(0, 0, Mathf.Lerp(-540f, 0f, t));
                }, Ease.OutQuad, delegate
                {
                    R.Audio.Play("sfx_screw_in", 0.8f, 1f + 0.1f * idx);
                    Tween.Run(0.18f, delegate (float t) { float q = Mathf.Sin(t * Mathf.PI) * 0.03f; rt.localScale = new Vector3(1 + q, 1 - q, 1); }, Ease.Linear, delegate { rt.localScale = Vector3.one; }, this);
                }, this, true, delay);
            }
        }
    }

    // ====================================================================== home

    public sealed class HomeScreen : ScreenBase
    {
        /// <summary>Reference pixels above and below the 3D island that the interface uses.
        /// Bottom: up to the top of the upgrade card's log icon (card centre 600, icon 150 high, so 679) plus a small gap.
        /// It was 620, so on 4:3 tablets, where the island fills the height, the card covered the island's lower edge (test round 4).</summary>
        public const float TopReserved = 470, BottomReserved = 690;

        private CountText _coins, _wood, _stars;
        private WoodButton _play;
        private RectTransform _logo, _upCard, _upFill;
        private TextMeshProUGUI _upTitle, _upCount;
        private WoodButton _build;
        private float _shownAt;
        private int _logoTaps;
        private float _lastLogoTap;
        private readonly Image[] _badges = new Image[5];
        private readonly TextMeshProUGUI[] _badgeText = new TextMeshProUGUI[5];
        private float _nextBadges;

        public void Build(GameRoot root)
        {
            BuildBase(root);
            _coins = CoinCounter(Root, 0, 205, -96);
            _wood = Counter(Root, "ic_logs", 0, 512, -96, 200);
            _stars = Counter(Root, "ic_star", 0, 772, -96, 200);
            WoodButton settings = UIKit.Button(Root, "Settings", "ui_btn_orange", null, "ic_gear", 128, 134, delegate { R.UI.OpenSettings(); });
            UIKit.Place((RectTransform)settings.transform, 1, 1, -98, -92, 128, 134);

            _logo = UIKit.Image(Root, "Logo", "logo", true).rectTransform;
            // hidden test panel: tap the logo 5 times (development builds and the editor only)
            var logoTap = _logo.gameObject.AddComponent<Pressable>();
            logoTap.ClickSound = null;
            logoTap.OnClick = delegate
            {
                if (!Debug.isDebugBuild) return;
                if (Time.unscaledTime - _lastLogoTap > 1.5f) _logoTaps = 0;
                _lastLogoTap = Time.unscaledTime;
                if (++_logoTaps >= 5) { _logoTaps = 0; R.UI.Dev.Show(); }
            };
            UIKit.Place(_logo, 0.5f, 1, 0, -360, 700, 438);

            // next clubhouse upgrade
            Image card = UIKit.Image(Root, "NextUpgrade", "ui_card_upgrade", true);
            _upCard = card.rectTransform;
            UIKit.Place(_upCard, 0.5f, 0, 20, 600, 720, 136);
            Image logs = UIKit.Image(_upCard, "Logs", "ic_logs");
            UIKit.Place(logs.rectTransform, 0, 0.5f, 30, 4, 150, 150);
            _upTitle = UIKit.Text(_upCard, "Title", "", 38, TextStyle.Plain, new Color32(130, 66, 26, 255));
            UIKit.Place(_upTitle.rectTransform, 0.5f, 0.5f, 50, 24, 540, 52);
            _upTitle.alignment = TextAlignmentOptions.Left;
            UIKit.Wrap(_upTitle, false);
            _upTitle.enableAutoSizing = true; _upTitle.fontSizeMin = 24; _upTitle.fontSizeMax = 38;
            Image track = UIKit.Image(_upCard, "Track", "ui_bar_track");
            UIKit.Place(track.rectTransform, 0.5f, 0.5f, 50, -26, 520, 46);
            Image fill = UIKit.Image(track.rectTransform, "Fill", "ui_bar_fill");
            _upFill = fill.rectTransform;
            _upFill.anchorMin = new Vector2(0, 0); _upFill.anchorMax = new Vector2(0, 1);
            _upFill.pivot = new Vector2(0, 0.5f);
            _upFill.anchoredPosition = Vector2.zero;
            _upFill.sizeDelta = new Vector2(100, 0);
            _upCount = UIKit.Text(track.rectTransform, "Count", "", 34, TextStyle.Title, Color.white);
            UIKit.Stretch(_upCount.rectTransform);
            _build = UIKit.Button(_upCard, "Build", "ui_btn_green", "Build", null, 190, 110, delegate { BuildUpgrade(); });
            UIKit.Place((RectTransform)_build.transform, 1, 0.5f, -20, 0, 190, 110);

            _play = UIKit.Button(Root, "Play", "ui_btn_green", "Level 1", "ic_play", 640, 200, delegate { R.PlayNext(); });
            UIKit.Place((RectTransform)_play.transform, 0.5f, 0, 0, 405, 640, 200);
            _play.Label.fontSizeMax = 96;
            _play.Label.fontSize = 96;

            // bottom menu
            string[] names = { "Shop", "Skins", "Map", "Missions", "Daily" };
            string[] icons = { "ic_shop", "ic_skins", "ic_map", "ic_missions", "ic_daily" };
            Action[] open =
            {
                delegate { R.UI.OpenShop(0); },
                delegate { R.UI.Skins.OpenTab(0); },
                delegate { R.OpenMap(); },
                delegate { R.UI.Missions.OpenTab(R.Wallet.MissionsReady > 0 || (!R.Wallet.SpinReady && R.Wallet.ChestsReady == 0) ? 0 : (R.Wallet.SpinReady ? 1 : 2)); },
                delegate { R.UI.Daily.Open(); },
            };
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                WoodButton tile = UIKit.Button(Root, names[i], "ui_nav", null, icons[i], 190, 200, delegate { open[k](); });
                UIKit.Place((RectTransform)tile.transform, 0.5f, 0, (i - 2) * 204, 150, 190, 200);
                UIKit.Place(tile.Icon.rectTransform, 0.5f, 0.5f, 0, 18, 136, 136);
                TextMeshProUGUI label = UIKit.Text(tile.Content, "Label", names[i], 40, TextStyle.Title, Color.white);
                UIKit.Place(label.rectTransform, 0.5f, 0, 0, 34, 186, 56);
                UIKit.Wrap(label, false);
                label.enableAutoSizing = true; label.fontSizeMin = 22; label.fontSizeMax = 40;
                // red dot: something is waiting behind this button (real state, RefreshBadges)
                Image b = UIKit.Image(tile.transform, "Badge", "ui_badge");
                UIKit.Place(b.rectTransform, 1, 1, -8, -6, 70, 70);
                TextMeshProUGUI bt = UIKit.Text(b.rectTransform, "Text", "", 40, TextStyle.Title, Color.white);
                UIKit.Stretch(bt.rectTransform);
                bt.rectTransform.offsetMin = new Vector2(0, 4);
                _badges[i] = b; _badgeText[i] = bt;
                b.gameObject.SetActive(false);
            }
            root.Wallet.Changed += delegate { if (Visible) Refresh(true); };
        }

        /// <summary>
        /// Red dots from the real state: Shop = the Starter Pack not bought yet (shown until the first visit each day);
        /// Skins = a skin you own but never looked at, or one you can now afford; Missions = finished missions, the free
        /// spin and full chests; Daily = today's reward not claimed.
        /// </summary>
        public void RefreshBadges()
        {
            Wallet w = R.Wallet;
            var d = R.Save.Data;
            string today = w.Clock.Today;
            bool shop = !w.OwnsProduct("starter_pack") && PlayerPrefs.GetString("sc_shop_seen", "") != today;
            bool skins = false;
            foreach (ScrewClub.Core.SkinDef s in ScrewClub.Core.Skins.All)
                if (ScrewClub.Core.Skins.ForSale(s) && !w.OwnsSkin(s.Id) && w.Coins >= s.Price && PlayerPrefs.GetString("sc_skins_seen", "") != today) { skins = true; break; }
            int missions = w.MissionsBadge;
            SetBadge(0, shop ? "!" : null);
            SetBadge(1, skins ? "!" : null);
            SetBadge(2, null);
            SetBadge(3, missions > 0 ? missions.ToString() : null);
            SetBadge(4, w.DailyReady ? "1" : null);
        }

        private void SetBadge(int i, string text)
        {
            _badges[i].gameObject.SetActive(text != null);
            if (text != null) _badgeText[i].text = text;
        }

        public override void Show()
        {
            base.Show();
            _shownAt = Time.unscaledTime;
            Refresh(false);
            RectTransform p = (RectTransform)_play.transform;
            p.localScale = Vector3.one * 0.6f;
            Tween.Run(0.45f, delegate (float t) { p.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1, t); }, Ease.OutBack, null, this, true, 0.1f);
        }

        public void Refresh(bool animate)
        {
            var d = R.Save.Data;
            RefreshBadges();
            _coins.Set(d.coins, animate);
            _wood.Set(d.wood, animate);
            _stars.Set(d.TotalStars, animate);
            int count = R.Levels.Count;
            int next = Mathf.Clamp(d.nextLevel, 1, Mathf.Max(1, count));
            _play.Label.text = "LEVEL " + next;

            int lvl = d.clubLevel;
            if (lvl >= ClubUpgrades.Count)
            {
                _upTitle.text = "Clubhouse complete!";
                _upFill.sizeDelta = new Vector2(520, 0);
                _upCount.text = "More coming soon";
                _build.gameObject.SetActive(false);
                return;
            }
            int cost = ClubUpgrades.Costs[lvl];
            float k = Mathf.Clamp01(d.wood / (float)cost);
            bool can = d.wood >= cost;
            // when it can be built, the Build button takes the right side of the card
            _upTitle.text = (can ? "Ready: " : "Next upgrade: ") + ClubUpgrades.Names[lvl];
            _upTitle.rectTransform.anchoredPosition = new Vector2(can ? -45 : 50, 24);
            _upTitle.rectTransform.sizeDelta = new Vector2(can ? 350 : 540, 52);
            _build.gameObject.SetActive(can);
            float trackW = can ? 330 : 520;
            ((RectTransform)_upFill.parent).sizeDelta = new Vector2(trackW, 46);
            ((RectTransform)_upFill.parent).anchoredPosition = new Vector2(can ? -45 : 50, -26);
            _upFill.sizeDelta = new Vector2(Mathf.Max(46, trackW * k), 0);
            _upCount.text = Mathf.Min(d.wood, cost) + " / " + cost;
        }

        private void BuildUpgrade()
        {
            if (!R.BuildNextUpgrade()) return;
            Refresh(true);
            RectTransform c = _upCard;
            Tween.Run(0.35f, delegate (float t) { float q = 1 + Mathf.Sin(t * Mathf.PI) * 0.06f; c.localScale = new Vector3(q, q, 1); }, Ease.Linear, delegate { c.localScale = Vector3.one; }, this);
        }

        private void Update()
        {
            float t = Time.unscaledTime;
            _logo.anchoredPosition = new Vector2(0, -360 + Mathf.Sin(t * 1.3f) * 7);
            // the Play button gently pulses so it stays the strongest thing on the screen
            if (t - _shownAt > 0.6f)
            {
                float k = 1 + Mathf.Sin(t * 4.2f) * 0.035f;
                _play.transform.localScale = new Vector3(k, k, 1);
            }
            if (_build.gameObject.activeSelf)
            {
                float b = 1 + Mathf.Sin(t * 6f) * 0.05f;
                _build.Content.localScale = new Vector3(b, b, 1);
            }
            if (t >= _nextBadges) { _nextBadges = t + 5; RefreshBadges(); }   // a new day can start while Home is open
        }
    }

    // ====================================================================== gameplay HUD

    public sealed class HudScreen : ScreenBase
    {
        private TextMeshProUGUI _level, _moves, _movesLabel, _hint, _hardLabel;
        private CountText _coins;
        private Image _hintBox;
        private Image[] _stars = new Image[3];
        private int _shownMoves = -1, _shownStars = -1;
        private RectTransform _hintRt;
        private TextMeshProUGUI[] _boosterCounts = new TextMeshProUGUI[5];
        private Image[] _boosterCoins = new Image[5];
        private WoodButton[] _boosterCards = new WoodButton[5];

        private static readonly string[] BoosterNames = { "Undo", "Hint", "Extra Hole", "Hammer", "Unscrew" };
        private static readonly string[] BoosterIcons = { "ic_undo", "ic_hint", "ic_extrahole", "ic_hammer", "ic_unscrew" };
        /// <summary>Coin prices for boosters you have none of (decided 1 Jan 2027, Docs/Phase1/Phase1_Decisions.md):
        /// the price follows the power, Hammer (a whole plank) the most. "Unscrew" is the Remove Screw booster.</summary>
        public static readonly int[] BoosterPrices = { 40, 60, 100, 150, 80 };

        public void Build(GameRoot root)
        {
            BuildBase(root);
            WoodButton pause = UIKit.Button(Root, "Pause", "ui_btn_orange", null, "ic_pause", 128, 134, delegate { R.UI.OpenPause(); });
            UIKit.Place((RectTransform)pause.transform, 0, 1, 98, -92, 128, 134);

            _level = UIKit.Text(Root, "Level", "LEVEL 1", 92, TextStyle.Title, Color.white);
            UIKit.Place(_level.rectTransform, 0.5f, 1, -70, -92, 520, 120);
            UIKit.Wrap(_level, false);
            _level.enableAutoSizing = true; _level.fontSizeMin = 50; _level.fontSizeMax = 92;
            // "Hard Level!" under the level name on every 10th level (harder puzzle, 2.5 x rewards, no timer)
            _hardLabel = UIKit.Text(Root, "HardLevel", "Hard Level!", 52, TextStyle.Title, Palette.Gold);
            UIKit.Place(_hardLabel.rectTransform, 0.5f, 1, -70, -172, 420, 64);
            UIKit.Wrap(_hardLabel, false);
            _hardLabel.gameObject.SetActive(false);

            _coins = CoinCounter(Root, 1, -215, -92);

            Image moves = UIKit.Image(Root, "MovesPanel", "ui_panel_dark");
            UIKit.Place(moves.rectTransform, 1, 1, -200, -262, 360, 172);
            _movesLabel = UIKit.Text(moves.rectTransform, "Label", "Moves", 42, TextStyle.Plain, new Color32(255, 226, 170, 255));
            UIKit.Place(_movesLabel.rectTransform, 0.5f, 0.5f, -50, 36, 200, 56);
            _movesLabel.alignment = TextAlignmentOptions.Left;
            _moves = UIKit.Text(moves.rectTransform, "Value", "0", 62, TextStyle.Title, Color.white);
            UIKit.Place(_moves.rectTransform, 0.5f, 0.5f, 44, 36, 170, 70);
            _moves.alignment = TextAlignmentOptions.Right;
            UIKit.Wrap(_moves, false);
            _moves.enableAutoSizing = true; _moves.fontSizeMin = 40; _moves.fontSizeMax = 62;
            for (int i = 0; i < 3; i++)
            {
                _stars[i] = UIKit.Image(moves.rectTransform, "Star" + i, "ic_star");
                UIKit.Place(_stars[i].rectTransform, 0.5f, 0.5f, -100 + i * 100, -36, 82, 82);
            }

            // booster tray
            Image tray = UIKit.Image(Root, "BoosterTray", "ui_tray");
            UIKit.Place(tray.rectTransform, 0.5f, 0, 0, 168, 1024, 312);
            for (int i = 0; i < 5; i++)
            {
                int k = i;
                WoodButton card = UIKit.Button(tray.rectTransform, BoosterNames[i], "ui_card", null, BoosterIcons[i], 176, 190, delegate { UseBooster(k); });
                _boosterCards[i] = card;
                UIKit.Place((RectTransform)card.transform, 0.5f, 0.5f, (i - 2) * 194, 36, 176, 190);
                UIKit.Place(card.Icon.rectTransform, 0.5f, 0.5f, 0, 22, 120, 120);
                Image pill = UIKit.Image(card.Content, "Count", "ui_pill_green");
                UIKit.Place(pill.rectTransform, 0.5f, 0, 0, 6, 130, 64);
                _boosterCounts[i] = UIKit.Text(pill.rectTransform, "Text", "x0", 40, TextStyle.Title, Color.white);
                UIKit.Stretch(_boosterCounts[i].rectTransform);
                _boosterCounts[i].rectTransform.offsetMin = new Vector2(8, 4);
                _boosterCounts[i].rectTransform.offsetMax = new Vector2(-8, 0);
                UIKit.Wrap(_boosterCounts[i], false);
                _boosterCoins[i] = UIKit.Image(pill.rectTransform, "Coin", "ic_coin");
                UIKit.Place(_boosterCoins[i].rectTransform, 0, 0.5f, 26, 2, 50, 50);
                TextMeshProUGUI label = UIKit.Text(tray.rectTransform, "Label" + i, BoosterNames[i], 38, TextStyle.Title, Color.white);
                UIKit.Place(label.rectTransform, 0.5f, 0.5f, (i - 2) * 194, -98, 190, 50);
                UIKit.Wrap(label, false);
                label.enableAutoSizing = true; label.fontSizeMin = 22; label.fontSizeMax = 38;
            }

            // tutorial tip (levels 1-3), just above the tray
            _hintBox = UIKit.Image(Root, "Hint", "ui_card_upgrade");
            _hintRt = _hintBox.rectTransform;
            UIKit.Place(_hintRt, 0.5f, 0, 0, 400, 900, 120);
            _hint = UIKit.Text(_hintRt, "Text", "", 42, TextStyle.Plain, new Color32(130, 66, 26, 255));
            UIKit.Stretch(_hint.rectTransform);
            _hint.rectTransform.offsetMin = new Vector2(40, 18);
            _hint.rectTransform.offsetMax = new Vector2(-40, -14);
            _hint.enableAutoSizing = true; _hint.fontSizeMin = 26; _hint.fontSizeMax = 42;
            _hintBox.gameObject.SetActive(false);
            root.Game.AimChanged += delegate { if (Visible) ShowAim(); };
            root.Wallet.Changed += delegate { if (Visible) { RefreshBoosters(); _coins.Set(R.Wallet.Coins, true); } };
        }

        public override void Show()
        {
            base.Show();
            var L = R.Game.Level;
            if (L == null) return;
            _level.text = "LEVEL " + L.Id;
            _movesLabel.text = "Moves";
            _hardLabel.gameObject.SetActive(L.Hard);
            if (L.Hard)
            {
                RectTransform cr = _hardLabel.rectTransform;
                cr.localScale = Vector3.zero;
                Tween.Run(0.45f, delegate (float t) { cr.localScale = Vector3.one * t; }, Ease.OutBack, null, this, false, 0.2f);
                Tween.Delay(0.7f, delegate { if (Visible && R.Game.Level == L && R.Game.Moves == 0) R.UI.Toast("Hard level: 2.5 x coins and logs!"); }, this);
            }
            _shownMoves = _shownStars = -1;
            RectTransform lr = _level.rectTransform;
            lr.localScale = Vector3.zero;
            Tween.Run(0.4f, delegate (float t) { lr.localScale = Vector3.one * t; }, Ease.OutBack, null, this);
            _coins.Set(R.Save.Data.coins, false);
            RefreshBoosters();
            ShowAim();
            Refresh();
        }

        private int Owned(int i) { return R.Wallet.Count((ScrewClub.Core.Booster)i); }

        public void RefreshBoosters()
        {
            for (int i = 0; i < 5; i++)
            {
                int n = Owned(i);
                _boosterCounts[i].text = n > 0 ? "x" + n : BoosterPrices[i].ToString();
                _boosterCoins[i].gameObject.SetActive(n <= 0);
                _boosterCounts[i].rectTransform.offsetMin = new Vector2(n > 0 ? 8 : 48, 4);
            }
        }

        private void UseBooster(int i)
        {
            GameController g = R.Game;
            var b = (ScrewClub.Core.Booster)i;
            if (g.Phase != PlayPhase.Playing || g.Paused) return;
            // tapping the waiting booster again puts it away
            if ((b == ScrewClub.Core.Booster.Hammer && g.Aim == BoosterAim.Hammer) || (b == ScrewClub.Core.Booster.RemoveScrew && g.Aim == BoosterAim.RemoveScrew))
            {
                g.CancelAim();
                return;
            }
            if (b != ScrewClub.Core.Booster.Undo && g.TutorialActive) { R.UI.Toast("Boosters unlock after the tutorial"); return; }
            if (Owned(i) <= 0)
            {
                // none left: buy one for coins (the game pauses while the window is open)
                g.SetPaused(true);
                R.UI.BuyBooster.Closed = delegate { g.SetPaused(false); };
                R.UI.BuyBooster.Bought = delegate { RefreshBoosters(); _coins.Set(R.Wallet.Coins, true); };
                R.UI.BuyBooster.Show(b);
                return;
            }
            if (g.Aim != BoosterAim.None) g.CancelAim();
            switch (b)
            {
                case ScrewClub.Core.Booster.Undo:
                    // right after a move the pieces may still be moving: the Undo then happens as soon as they stop
                    if (!g.RequestUndo(delegate { R.Wallet.UseOne(ScrewClub.Core.Booster.Undo); RefreshBoosters(); }))
                        R.UI.Toast("Nothing to undo yet");
                    break;
                case ScrewClub.Core.Booster.Hint:
                    if (!g.CanUseBooster) { R.UI.Toast("Wait for the pieces to stop"); return; }
                    R.UI.Toast("Thinking...");
                    g.RequestHint(delegate (bool ok)
                    {
                        if (ok) { R.Wallet.UseOne(ScrewClub.Core.Booster.Hint); RefreshBoosters(); R.UI.Toast("Follow the hand!"); }
                        else if (g.HintRanOut) R.UI.Toast("Too many ways to go from here for a hint. Try a move or two first.");
                        else R.UI.Toast("No way to win from here. Try Undo or Restart.");
                    });
                    break;
                case ScrewClub.Core.Booster.ExtraHole:
                    if (!g.CanUseBooster) { R.UI.Toast("Wait for the pieces to stop"); return; }
                    if (g.AddExtraHole()) { R.Wallet.UseOne(ScrewClub.Core.Booster.ExtraHole); RefreshBoosters(); R.UI.Toast("New hole added!"); }
                    else R.UI.Toast("No room for another hole");
                    break;
                case ScrewClub.Core.Booster.Hammer:
                    if (!g.CanUseBooster) { R.UI.Toast("Wait for the pieces to stop"); return; }
                    g.StartAim(BoosterAim.Hammer, delegate { R.Wallet.UseOne(ScrewClub.Core.Booster.Hammer); RefreshBoosters(); });
                    break;
                default:
                    if (!g.CanUseBooster) { R.UI.Toast("Wait for the pieces to stop"); return; }
                    g.StartAim(BoosterAim.RemoveScrew, delegate { R.Wallet.UseOne(ScrewClub.Core.Booster.RemoveScrew); RefreshBoosters(); });
                    break;
            }
        }

        /// <summary>While the Hammer or Remove Screw waits for a tap, its card glows and a tip says what to tap.</summary>
        private void ShowAim()
        {
            BoosterAim a = R.Game.Aim;
            for (int i = 0; i < 5; i++)
            {
                bool on = (i == 3 && a == BoosterAim.Hammer) || (i == 4 && a == BoosterAim.RemoveScrew);
                _boosterCards[i].SetColor(on ? "ui_card_gold" : "ui_card");
            }
            if (a == BoosterAim.Hammer) SetHint("Tap a plank to smash it. Tap Hammer again to cancel.");
            else if (a == BoosterAim.RemoveScrew) SetHint("Tap a screw to take it off. Tap Unscrew again to cancel.");
            else if (!R.Game.TutorialActive) SetHint(null);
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
            if (g.Moves != _shownMoves)
            {
                _shownMoves = g.Moves;
                _moves.text = g.Moves.ToString();
            }
            ShowStars(ScrewClub.Core.Scoring.StarsForMoves(g.Level, g.Moves));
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
                _stars[i].sprite = GameAssets.Sprite(on ? "ic_star" : "ic_star_empty");
                if (!on && drop && i == n)
                {
                    RectTransform rt = _stars[i].rectTransform;
                    Tween.Run(0.35f, delegate (float t) { float k = 1 + Mathf.Sin(t * Mathf.PI) * 0.35f; rt.localScale = new Vector3(k, k, 1); }, Ease.Linear, null, this);
                }
            }
        }
    }
}
