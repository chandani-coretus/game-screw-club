// Screw Club - Phase 3 windows: Shop, Skins, 7-day Daily Rewards, Missions (with the Lucky Spin and the Star Chest),
// the reward window, buying a booster for coins, and How to Play. All built in code in the Phase 1 look.

using System;
using System.Collections.Generic;
using ScrewClub.Core;
using ScrewClub.Game;
using ScrewClub.Services;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    /// <summary>Small helpers shared by the Phase 3 windows.</summary>
    public static class P3
    {
        public static readonly Color Brown = new Color32(130, 66, 26, 255);
        public static readonly Color LightBrown = new Color32(176, 116, 64, 255);
        public static readonly Color Orange = new Color32(196, 120, 50, 255);
        public static readonly string[] BoosterIcons = { "ic_undo", "ic_hint", "ic_extrahole", "ic_hammer", "ic_unscrew" };

        public static TextMeshProUGUI Text(Transform parent, string text, float size, TextStyle style, Color color,
                                           float ax, float ay, float x, float y, float w, float h, bool autoSize = true)
        {
            TextMeshProUGUI t = UIKit.Text(parent, "Text", text, size, style, color);
            UIKit.Place(t.rectTransform, ax, ay, x, y, w, h);
            if (autoSize) { t.enableAutoSizing = true; t.fontSizeMin = Mathf.Min(22, size); t.fontSizeMax = size; }
            return t;
        }

        public static Image Img(Transform parent, string sprite, float ax, float ay, float x, float y, float w, float h)
        {
            Image i = UIKit.Image(parent, sprite, sprite);
            i.preserveAspect = true;
            UIKit.Place(i.rectTransform, ax, ay, x, y, w, h);
            return i;
        }

        /// <summary>The picture that best shows a reward (a chest when it holds a skin).</summary>
        public static string RewardIcon(Reward r)
        {
            if (r == null) return "ic_coin";
            if (r.Skin != null) return "ic_chest";
            int kinds = 0, last = -1;
            for (int i = 0; i < r.Boosters.Length; i++) if (r.Boosters[i] > 0) { kinds++; last = i; }
            if (r.Coins > 0 && kinds == 0 && r.Logs == 0) return "ic_coin";
            if (r.Logs > 0 && r.Coins == 0 && kinds == 0) return "ic_logs";
            if (kinds == 1 && r.Coins == 0 && r.Logs == 0) return BoosterIcons[last];
            if (kinds > 1 || (kinds > 0 && (r.Coins > 0 || r.Logs > 0))) return "ic_chest";
            return "ic_coin";
        }

        /// <summary>A short label for a reward tile ("50", "x2", "40 + 1").</summary>
        public static string RewardShort(Reward r)
        {
            int kinds = 0, n = 0, last = 0;
            for (int i = 0; i < r.Boosters.Length; i++) if (r.Boosters[i] > 0) { kinds++; n += r.Boosters[i]; last = i; }
            if (r.Skin != null) return "Rare skin!";
            if (kinds == 0 && r.Logs == 0) return r.Coins.ToString("#,0");
            if (kinds == 0 && r.Coins == 0) return r.Logs + " logs";
            if (kinds == 1 && r.Coins == 0 && r.Logs == 0) return "x" + n;
            var parts = new List<string>();
            if (r.Coins > 0) parts.Add(r.Coins.ToString("#,0"));
            if (r.Logs > 0) parts.Add(r.Logs + " logs");
            if (kinds == 1) parts.Add(Boosters.TrayNames[last]);
            else if (kinds > 1) parts.Add(n + " boosters");
            return string.Join(" + ", parts.ToArray());
        }

        public static void Clear(Transform t)
        {
            for (int i = t.childCount - 1; i >= 0; i--)
            {
                GameObject g = t.GetChild(i).gameObject;
                g.SetActive(false);
                UnityEngine.Object.Destroy(g);
            }
        }

        public static void Bar(Transform parent, float x, float y, float w, float k, string label, float ay = 0.5f)
        {
            Image track = UIKit.Image(parent, "Track", "ui_bar_track");
            UIKit.Place(track.rectTransform, 0.5f, ay, x, y, w, 46);
            Image fill = UIKit.Image(track.rectTransform, "Fill", "ui_bar_fill");
            RectTransform f = fill.rectTransform;
            f.anchorMin = new Vector2(0, 0); f.anchorMax = new Vector2(0, 1);
            f.pivot = new Vector2(0, 0.5f);
            f.anchoredPosition = Vector2.zero;
            f.sizeDelta = new Vector2(Mathf.Max(46, w * Mathf.Clamp01(k)), 0);
            fill.gameObject.SetActive(k > 0.001f);
            TextMeshProUGUI t = UIKit.Text(track.rectTransform, "Count", label, 32, TextStyle.Title, Color.white);
            UIKit.Stretch(t.rectTransform);
        }

        /// <summary>Price button with a coin icon: "[coin] 400".</summary>
        public static WoodButton CoinButton(Transform parent, int price, float w, float h, Action onClick, bool affordable)
        {
            WoodButton b = UIKit.Button(parent, "Buy", affordable ? "ui_btn_green" : "ui_btn_orange", price.ToString("#,0"), "ic_coin", w, h, onClick);
            return b;
        }

        public static string Countdown(GameRoot R) { return DayClock.Short(R.Wallet.Clock.UntilTomorrow); }
    }

    /// <summary>A window with a row of tabs; the body is rebuilt when the tab or the data changes.</summary>
    public abstract class TabbedPopup : Popup
    {
        protected GameRoot R;
        protected RectTransform Body;
        protected int Tab;
        private WoodButton[] _tabs;
        protected float W, H;

        protected void BuildTabbed(GameRoot root, float w, float h, string title, string[] tabs)
        {
            R = root;
            W = w; H = h;
            BuildFrame(w, h, title);
            AddCloseButton(delegate { Close(); });
            _tabs = new WoodButton[tabs.Length];
            float tw = Mathf.Min(250, (w - 140) / tabs.Length - 10);
            for (int i = 0; i < tabs.Length; i++)
            {
                int k = i;
                _tabs[i] = UIKit.Button(Panel, "Tab" + tabs[i], "ui_btn_cream", tabs[i], null, tw, 108, delegate { SelectTab(k); });
                UIKit.Place((RectTransform)_tabs[i].transform, 0.5f, 1, (i - (tabs.Length - 1) * 0.5f) * (tw + 10), -170, tw, 108);
            }
            Body = UIKit.Rect(Panel, "Body");
            Body.anchorMin = new Vector2(0, 0); Body.anchorMax = new Vector2(1, 1);
            Body.offsetMin = new Vector2(50, 60);
            Body.offsetMax = new Vector2(-50, -240);
        }

        public void OpenTab(int tab)
        {
            Tab = Mathf.Clamp(tab, 0, _tabs.Length - 1);
            Open();
            Rebuild();
        }

        protected void SelectTab(int i)
        {
            if (i == Tab) return;
            Tab = i;
            Rebuild();
        }

        public void Rebuild()
        {
            if (!IsOpen) return;
            for (int i = 0; i < _tabs.Length; i++)
            {
                bool on = i == Tab;
                _tabs[i].SetColor(on ? "ui_btn_orange" : "ui_btn_cream");
                _tabs[i].Label.color = on ? Color.white : P3.Brown;
            }
            P3.Clear(Body);
            Fill(Tab);
        }

        protected abstract void Fill(int tab);
    }

    // ====================================================================== reward window

    public sealed class RewardPopup : Popup
    {
        private GameRoot R;
        private TextMeshProUGUI _title, _text;
        private Image _icon, _glow;

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(820, 900, "Reward!");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();
            _glow = P3.Img(Panel, "ui_glow", 0.5f, 1, 0, -330, 420, 420);
            _glow.color = new Color(1, 0.9f, 0.5f, 0.8f);
            _icon = P3.Img(Panel, "ic_coin", 0.5f, 1, 0, -330, 250, 250);
            _text = P3.Text(Panel, "", 52, TextStyle.Title, P3.Brown, 0.5f, 1, 0, -570, 700, 170);
            WoodButton ok = UIKit.Button(Panel, "Collect", "ui_btn_green", "Collect", null, 440, 150, delegate { Close(); });
            UIKit.Place((RectTransform)ok.transform, 0.5f, 0, 0, 110, 440, 150);
        }

        public void Show(string title, Reward r, string iconOverride = null)
        {
            _title.text = title;
            _icon.sprite = GameAssets.Sprite(iconOverride ?? P3.RewardIcon(r));
            _text.text = r != null ? Capital(r.Describe()) : "";
            Open();
            R.Audio.Play("sfx_star", 0.9f, 1f);
            R.Haptics.Play(Haptic.Medium);
            RectTransform ic = _icon.rectTransform;
            Tween.Run(0.5f, delegate (float t) { ic.localScale = Vector3.one * Mathf.LerpUnclamped(0.3f, 1, t); }, Ease.OutBack, null, this);
        }

        private void Update()
        {
            if (_glow != null) _glow.rectTransform.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 30);
        }

        private static string Capital(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1); }
    }

    // ====================================================================== buy a booster for coins (from the tray)

    public sealed class BuyBoosterPopup : Popup
    {
        private GameRoot R;
        private TextMeshProUGUI _title, _help, _owned;
        private Image _icon;
        private WoodButton _buy, _ad;
        private Booster _b;
        public Action<Booster> Bought;

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(840, 1020, "Booster");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();
            AddCloseButton(delegate { Close(); });
            Image card = P3.Img(Panel, "ui_card", 0.5f, 1, 0, -300, 230, 260);
            card.preserveAspect = false;
            card.type = Image.Type.Sliced;
            _icon = P3.Img(Panel, "ic_hint", 0.5f, 1, 0, -290, 170, 170);
            _help = P3.Text(Panel, "", 42, TextStyle.Plain, P3.Brown, 0.5f, 1, 0, -520, 700, 150);
            _owned = P3.Text(Panel, "", 38, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -620, 700, 56);
            // a real label, not "": WoodButton makes no Label for an empty one (Refresh then threw, Phase 3 test)
            _buy = UIKit.Button(Panel, "Buy", "ui_btn_green", "Buy", "ic_coin", 520, 150, delegate { Buy(); });
            UIKit.Place((RectTransform)_buy.transform, 0.5f, 0, 0, 250, 520, 150);
            // calling point for the ad developer: one free booster for a rewarded ad (hidden while no ad is ready)
            _ad = UIKit.Button(Panel, "Ad", "ui_btn_blue", "Free (watch ad)", null, 520, 120, delegate { WatchAd(); });
            UIKit.Place((RectTransform)_ad.transform, 0.5f, 0, 0, 100, 520, 120);
        }

        public void Show(Booster b)
        {
            _b = b;
            int i = (int)b;
            _title.text = Boosters.Names[i];
            _icon.sprite = GameAssets.Sprite(P3.BoosterIcons[i]);
            _help.text = Boosters.Help[i];
            Refresh();
            Open();
        }

        private void Refresh()
        {
            int price = Boosters.Prices[(int)_b];
            bool can = R.Wallet.Coins >= price;
            _owned.text = "You have " + R.Wallet.Count(_b) + "  ·  Coins: " + R.Wallet.Coins.ToString("#,0");
            _buy.Label.text = can ? "Buy 1 for " + price : "Get coins";
            _buy.SetColor(can ? "ui_btn_green" : "ui_btn_orange");
            _buy.SetIcon(can ? "ic_coin" : "ic_shop");
            _ad.gameObject.SetActive(AdHooks.CanOfferRewarded(AdHooks.PlaceFreeBooster));
        }

        private void Buy()
        {
            if (!R.Wallet.BuyBooster(_b))
            {
                Close();
                R.UI.Toast("Not enough coins");
                if (R.Game != null && R.Game.Phase == ScrewClub.Game.PlayPhase.Playing)
                {
                    // in a level the game stays paused while the Shop is open, like the coin +
                    R.Game.SetPaused(true);
                    R.UI.Shop.Closed = delegate { if (R.Game.Phase == ScrewClub.Game.PlayPhase.Playing) R.Game.SetPaused(false); };
                }
                R.UI.OpenShop(0);
                return;
            }
            R.Audio.Play("sfx_coin", 1f, 1f);
            Close();
            if (Bought != null) Bought(_b);
        }

        private void WatchAd()
        {
            Booster b = _b;
            AdHooks.ShowRewarded(AdHooks.PlaceFreeBooster, delegate (bool watched)
            {
                if (!watched) return;
                R.Wallet.Grant(Reward.Of(0).With(b, 1), "rewarded ad");
                Close();
                if (Bought != null) Bought(b);
            });
        }
    }

    // ====================================================================== shop

    public sealed class ShopPopup : TabbedPopup
    {
        private TextMeshProUGUI _status;
        private WoodButton _restore;

        public void Build(GameRoot root)
        {
            BuildTabbed(root, 980, 1700, "Shop", new[] { "Coins", "Boosters", "Bundles" });
            Body.offsetMin = new Vector2(50, 250);
            _status = P3.Text(Panel, "", 32, TextStyle.Plain, P3.LightBrown, 0.5f, 0, 0, 200, 860, 70);
            _restore = UIKit.Button(Panel, "Restore", "ui_btn_blue", "Restore Purchases", null, 520, 116, delegate { Restore(); });
            UIKit.Place((RectTransform)_restore.transform, 0.5f, 0, 0, 100, 520, 116);
            root.Store.Changed += delegate { if (IsOpen && !root.Store.Busy) Rebuild(); };
            root.Wallet.Changed += delegate { if (IsOpen && !root.Store.Busy) Rebuild(); };
        }

        protected override void Fill(int tab)
        {
            PlayerPrefs.SetString("sc_shop_seen", R.Wallet.Clock.Today);
            StoreService s = R.Store;
            string st = s.IsTest ? "TEST STORE: nothing is charged (development build)." : s.StatusText;
            _status.text = st;
            _status.color = s.IsTest ? new Color32(200, 60, 40, 255) : P3.LightBrown;
            _restore.gameObject.SetActive(tab != 1);
            float top = 0;
            var coins = P3.Text(Body, "Coins: " + R.Wallet.Coins.ToString("#,0"), 44, TextStyle.Title, P3.Orange, 0.5f, 1, 0, top - 40, 700, 60);
            coins.name = "CoinTotal";
            if (tab == 0) FillCoins(top - 90);
            else if (tab == 1) FillBoosters(top - 90);
            else FillBundles(top - 90);
        }

        private void FillCoins(float y)
        {
            ShopProduct starter = ShopCatalog.Find("starter_pack");
            if (!R.Wallet.OwnsProduct("starter_pack"))
            {
                ProductCard(starter, y - 170, 330, true);
                y -= 360;
            }
            int n = 0;
            foreach (ShopProduct p in ShopCatalog.Products)
            {
                if (p.Tab != "Coins") continue;
                float x = (n % 3 - 1) * 290;
                float cy = y - 135 - (n / 3) * 290;
                RectTransform card = Card(x, cy, 275, 270, "ui_card");
                P3.Img(card, n >= 3 ? "ic_chest" : "ic_coin", 0.5f, 1, 0, -65, 100 + n * 6, 100 + n * 6);
                P3.Text(card, p.Reward.Coins.ToString("#,0"), 46, TextStyle.Title, P3.Brown, 0.5f, 1, 0, -145, 250, 52);
                ShopProduct pp = p;
                WoodButton b = UIKit.Button(card, "Price", "ui_btn_green", R.Store.PriceText(p), null, 235, 92, delegate { Buy(pp); });
                UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0, 24, 235, 92);
                n++;
            }
            // calling point for the ad developer: free coins for a rewarded ad (hidden while no ad is ready)
            if (AdHooks.CanOfferRewarded(AdHooks.PlaceShopCoins))
            {
                float cy = y - 135 - ((n + 2) / 3) * 290;
                WoodButton ad = UIKit.Button(Body, "FreeCoins", "ui_btn_blue", "Free 25 coins (watch ad)", "ic_coin", 600, 110, delegate
                {
                    AdHooks.ShowRewarded(AdHooks.PlaceShopCoins, delegate (bool ok) { if (ok) R.Wallet.Grant(Reward.Of(25), "rewarded ad"); });
                });
                UIKit.Place((RectTransform)ad.transform, 0.5f, 1, 0, cy, 600, 110);
            }
        }

        private void FillBoosters(float y)
        {
            P3.Text(Body, "Boosters never have to be used: every level can be won without them.", 30, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, y - 20, 840, 44);
            for (int i = 0; i < Boosters.Count; i++)
            {
                Booster b = (Booster)i;
                float cy = y - 140 - i * 222;
                RectTransform card = Card(0, cy, 870, 206, "ui_card");
                P3.Img(card, P3.BoosterIcons[i], 0, 0.5f, 90, 6, 130, 130);
                TextMeshProUGUI name = P3.Text(card, Boosters.Names[i] + "   x" + R.Wallet.Count(b), 44, TextStyle.Title, P3.Brown, 0, 0.5f, 380, 40, 400, 56);
                name.alignment = TextAlignmentOptions.Left;
                TextMeshProUGUI help = P3.Text(card, Boosters.Help[i], 28, TextStyle.Plain, P3.LightBrown, 0, 0.5f, 380, -26, 400, 84);
                help.alignment = TextAlignmentOptions.TopLeft;
                int price = Boosters.Prices[i];
                WoodButton buy = P3.CoinButton(card, price, 210, 104, delegate
                {
                    if (R.Wallet.BuyBooster(b)) { R.Audio.Play("sfx_coin", 1f, 1f); R.UI.Toast("+1 " + Boosters.Names[(int)b]); }
                    else { R.UI.Toast("Not enough coins"); SelectTab(0); }
                }, R.Wallet.Coins >= price);
                UIKit.Place((RectTransform)buy.transform, 1, 0.5f, -125, 0, 210, 104);
            }
        }

        private void FillBundles(float y)
        {
            float cy = y;
            foreach (ShopProduct p in ShopCatalog.Products)
            {
                if (p.Tab != "Bundles") continue;
                if (p.Id == "starter_pack" && R.Wallet.OwnsProduct(p.Id)) continue;
                ProductCard(p, cy - 150, 290, p.Id == "starter_pack");
                cy -= 310;
            }
        }

        /// <summary>A wide card for a bundle or the Starter Pack: picture, name, what is inside, price.</summary>
        private void ProductCard(ShopProduct p, float y, float h, bool gold)
        {
            RectTransform card = Card(0, y, 870, h, gold ? "ui_card_gold" : "ui_card");
            string icon = p.Id == "remove_ads" ? "ic_close" : (p.Id == "handy_kit" ? "ic_hammer" : "ic_chest");
            Image pic = P3.Img(card, icon, 0, 0.5f, 100, 10, 150, 150);
            if (p.Id == "remove_ads") pic.color = new Color32(226, 70, 56, 255);   // the white cross was hard to see on the card
            TextMeshProUGUI name = P3.Text(card, p.Name + (p.Consumable ? "" : "  (one time)"), 46, TextStyle.Title, P3.Brown, 0, 1, 450, -60, 480, 60);
            name.alignment = TextAlignmentOptions.Left;
            TextMeshProUGUI what = P3.Text(card, Capital(p.Reward.Describe()), 30, TextStyle.Plain, P3.LightBrown, 0, 1, 450, -125 - (h - 250) * 0.3f, 480, 100 + (h - 250) * 0.5f);
            what.alignment = TextAlignmentOptions.TopLeft;
            bool owned = !p.Consumable && R.Wallet.OwnsProduct(p.Id);
            ShopProduct pp = p;
            WoodButton b = UIKit.Button(card, "Price", owned ? "ui_btn_cream" : "ui_btn_green", owned ? "Owned" : R.Store.PriceText(p), null, 240, 100, delegate { if (!owned) Buy(pp); });
            UIKit.Place((RectTransform)b.transform, 1, 0, -140, 30, 240, 100);
            if (owned) b.Label.color = P3.Brown;
        }

        private RectTransform Card(float x, float y, float w, float h, string sprite)
        {
            Image c = UIKit.Image(Body, "Card", sprite, true);
            c.type = Image.Type.Sliced;
            UIKit.Place(c.rectTransform, 0.5f, 1, x, y, w, h);
            return c.rectTransform;
        }

        private void Buy(ShopProduct p)
        {
            if (R.Store.Busy) return;
            _status.text = "Opening " + (R.Store.IsTest ? "the test store" : R.Store.StoreName) + "...";
            R.Store.Buy(p, delegate (bool ok, string message)
            {
                if (ok)
                {
                    R.Audio.Play("sfx_coin", 1f, 1f);
                    R.UI.Reward.Show(R.Store.IsTest ? "Test purchase" : "Thank you!", p.Reward, p.Id.StartsWith("coins") ? "ic_coin" : null);
                }
                else if (!string.IsNullOrEmpty(message)) R.UI.Toast(message);
                if (IsOpen) Rebuild();
            });
        }

        private void Restore()
        {
            if (R.Store.Busy) return;
            _status.text = "Checking your purchases...";
            R.Store.Restore(delegate (bool ok, string message)
            {
                R.UI.Toast(message);
                if (IsOpen) Rebuild();
            });
        }

        private static string Capital(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1); }
    }

    // ====================================================================== skins

    public sealed class SkinsPopup : TabbedPopup
    {
        private static readonly SkinKind[] Kinds = { SkinKind.Screw, SkinKind.Wood, SkinKind.Board, SkinKind.Outfit };
        private static readonly string[] KindHelp =
        {
            "The heads of all the screws.", "The wooden frame round the board.", "The board the planks are screwed to.", "Maple's hard hat."
        };

        public void Build(GameRoot root)
        {
            BuildTabbed(root, 980, 1700, "Skins", new[] { "Screws", "Wood", "Boards", "Outfits" });
        }

        protected override void Fill(int tab)
        {
            SkinKind kind = Kinds[tab];
            PlayerPrefs.SetString("sc_skins_seen", R.Wallet.Clock.Today);
            P3.Text(Body, "Coins: " + R.Wallet.Coins.ToString("#,0"), 44, TextStyle.Title, P3.Orange, 0.5f, 1, 0, -40, 700, 60);
            P3.Text(Body, KindHelp[tab], 32, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -95, 840, 46);
            List<SkinDef> list = Skins.OfKind(kind);
            string equipped = R.Wallet.EquippedSkin(kind).Id;
            for (int i = 0; i < list.Count; i++)
            {
                SkinDef s = list[i];
                float x = (i % 3 - 1) * 290;
                float y = -290 - (i / 3) * 380;
                bool owned = R.Wallet.OwnsSkin(s.Id);
                bool on = s.Id == equipped;
                Image c = UIKit.Image(Body, "Skin " + s.Id, on ? "ui_card_green" : "ui_card", true);
                c.type = Image.Type.Sliced;
                UIKit.Place(c.rectTransform, 0.5f, 1, x, y, 270, 360);
                RectTransform card = c.rectTransform;
                Color col = new Color32(s.R, s.G, s.B, 255);
                if (kind == SkinKind.Screw)
                {
                    P3.Img(card, "screw_head", 0.5f, 1, 0, -100, 140, 140).color = col;
                }
                else if (kind == SkinKind.Outfit)
                {
                    P3.Img(card, "ic_hat_tint", 0.5f, 1, 0, -100, 150, 150).color = col;
                }
                else
                {
                    Image sw = P3.Img(card, "ui_disc", 0.5f, 1, 0, -100, 130, 130);
                    sw.color = col;
                    P3.Img(card, kind == SkinKind.Wood ? "ic_logs" : "plank_hole", 0.5f, 1, 0, -100, 80, 80).color = new Color(1, 1, 1, 0.55f);
                }
                P3.Text(card, s.Name, 34, TextStyle.Title, P3.Brown, 0.5f, 1, 0, -200, 250, 48);
                SkinDef ss = s;
                if (on)
                {
                    P3.Text(card, "In use", 40, TextStyle.Title, Color.white, 0.5f, 0, 0, 70, 240, 60);
                }
                else if (owned)
                {
                    WoodButton use = UIKit.Button(card, "Use", "ui_btn_blue", "Use", null, 210, 96, delegate { Equip(ss); });
                    UIKit.Place((RectTransform)use.transform, 0.5f, 0, 0, 40, 210, 96);
                }
                else if (Skins.ForSale(s))
                {
                    WoodButton buy = P3.CoinButton(card, s.Price, 230, 96, delegate { BuySkin(ss); }, R.Wallet.Coins >= s.Price);
                    UIKit.Place((RectTransform)buy.transform, 0.5f, 0, 0, 40, 230, 96);
                }
                else
                {
                    P3.Img(card, "ic_lock", 0.5f, 0, -80, 80, 56, 56);
                    TextMeshProUGUI src = P3.Text(card, s.Source, 28, TextStyle.Plain, P3.LightBrown, 0.5f, 0, 30, 80, 170, 70);
                    src.alignment = TextAlignmentOptions.Left;
                }
            }
        }

        private void Equip(SkinDef s)
        {
            if (!R.Wallet.Equip(s.Id)) return;
            SkinLooks.Apply(R.Wallet);
            R.Audio.Play("sfx_screw_in", 0.8f, 1.1f);
            Rebuild();
        }

        private void BuySkin(SkinDef s)
        {
            if (!R.Wallet.BuySkin(s.Id))
            {
                R.UI.Toast("Not enough coins");
                return;
            }
            SkinLooks.Apply(R.Wallet);
            R.Audio.Play("sfx_coin", 1f, 1f);
            R.UI.Toast(s.Name + " is yours!");
            Rebuild();
        }
    }

    // ====================================================================== 7-day daily rewards

    public sealed class DailyPopup : Popup
    {
        private GameRoot R;
        private RectTransform _body;
        private float _nextRefresh;
        private TextMeshProUGUI _countdown;

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(980, 1360, "Daily Rewards");
            AddCloseButton(delegate { Close(); });
            _body = UIKit.Rect(Panel, "Body");
            _body.anchorMin = Vector2.zero; _body.anchorMax = Vector2.one;
            _body.offsetMin = new Vector2(40, 50); _body.offsetMax = new Vector2(-40, -150);
        }

        public override void Open() { base.Open(); Rebuild(); }

        private void Rebuild()
        {
            P3.Clear(_body);
            Wallet w = R.Wallet;
            int today = w.DailyIndex;
            bool ready = w.DailyReady;
            P3.Text(_body, "Come back every day for a new reward.\nMissing a day never resets your calendar.", 34, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -60, 860, 100);
            for (int d = 0; d < DailyCalendar.Length; d++)
            {
                bool big = d == 6;
                float x, y, tw = 200, th = 270;
                if (d < 4) { x = (d - 1.5f) * 215; y = -290; }
                else if (!big) { x = (d - 5.5f) * 215; y = -590; }
                else { x = 215; y = -590; tw = 415; }       // day 7 takes the last two places
                bool claimed = d < today;
                bool isToday = d == today;
                string sprite = isToday && ready ? "ui_card_gold" : (claimed ? "ui_card_green" : "ui_card");
                Image c = UIKit.Image(_body, "Day" + (d + 1), sprite, true);
                c.type = Image.Type.Sliced;
                UIKit.Place(c.rectTransform, 0.5f, 1, x, y, tw, th);
                RectTransform card = c.rectTransform;
                Reward r = w.DailyRewardFor(d);
                P3.Text(card, "Day " + (d + 1), 36, TextStyle.Title, P3.Brown, 0.5f, 1, 0, -40, tw - 20, 46);
                Image ic = P3.Img(card, P3.RewardIcon(r), 0.5f, 0.5f, 0, 4, big ? 140 : 110, big ? 140 : 110);
                if (claimed) ic.color = new Color(1, 1, 1, 0.45f);
                P3.Text(card, P3.RewardShort(r), 34, TextStyle.Title, P3.Orange, 0.5f, 0, 0, 44, tw - 20, 48);
                if (claimed) P3.Img(card, "ic_check", 0.5f, 0.5f, 0, 4, 100, 100);
            }
            Reward todays = w.DailyRewardFor(today);
            TextMeshProUGUI what = P3.Text(_body, (ready ? "Today: " : "Next: ") + todays.Describe(), 36, TextStyle.Plain, P3.Brown, 0.5f, 1, 0, -790, 860, 90);
            what.name = "What";
            if (ready)
            {
                WoodButton claim = UIKit.Button(_body, "Claim", "ui_btn_green", "Claim", "ic_check", 520, 160, delegate { Claim(); });
                UIKit.Place((RectTransform)claim.transform, 0.5f, 0, 0, 80, 520, 160);
                _countdown = null;
            }
            else
            {
                _countdown = P3.Text(_body, "", 44, TextStyle.Title, P3.Orange, 0.5f, 0, 0, 120, 800, 70);
                UpdateCountdown();
            }
        }

        private void UpdateCountdown()
        {
            if (_countdown != null) _countdown.text = "Next reward in " + P3.Countdown(R);
        }

        private void Update()
        {
            if (!IsOpen || Time.unscaledTime < _nextRefresh) return;
            _nextRefresh = Time.unscaledTime + 1f;
            if (_countdown != null && R.Wallet.DailyReady) Rebuild();   // a new day started while the window was open
            else UpdateCountdown();
        }

        private void Claim()
        {
            int day = R.Wallet.DailyIndex + 1;
            Reward r = R.Wallet.ClaimDaily();
            if (r == null) return;
            Rebuild();
            R.UI.Reward.Show("Day " + day + " Reward", r);
        }
    }

    // ====================================================================== missions, lucky spin, star chest

    public sealed class MissionsPopup : TabbedPopup
    {
        private RectTransform _wheel;
        private bool _spinning;
        private float _wheelAngle;
        private float _nextRefresh;
        private TextMeshProUGUI _countdown;

        private static readonly Color32[] WheelColors =
        {
            new Color32(255, 196, 70, 255), new Color32(96, 180, 236, 255), new Color32(255, 140, 90, 255), new Color32(120, 200, 100, 255),
        };

        public void Build(GameRoot root)
        {
            BuildTabbed(root, 980, 1700, "Missions", new[] { "Missions", "Spin", "Chest" });
            root.Wallet.Changed += delegate { if (IsOpen && !_spinning) Rebuild(); };
        }

        public override bool OnBack() { if (_spinning) return true; return base.OnBack(); }

        protected override void Fill(int tab)
        {
            _countdown = null;
            _wheel = null;
            if (tab == 0) FillMissions();
            else if (tab == 1) FillSpin();
            else FillChest();
        }

        private void FillMissions()
        {
            Wallet w = R.Wallet;
            MissionDef[] m = w.TodayMissions();
            P3.Text(Body, "Three new missions every day. Replays count too!", 34, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -50, 860, 50);
            for (int i = 0; i < m.Length; i++)
            {
                float y = -230 - i * 300;
                bool claimed = w.MissionClaimed(i), done = w.MissionDone(i);
                Image c = UIKit.Image(Body, "Mission" + i, claimed ? "ui_card_green" : "ui_card", true);
                c.type = Image.Type.Sliced;
                UIKit.Place(c.rectTransform, 0.5f, 1, 0, y, 870, 270);
                RectTransform card = c.rectTransform;
                TextMeshProUGUI t = P3.Text(card, m[i].Text, 42, TextStyle.Title, P3.Brown, 0, 1, 340, -60, 600, 60);
                t.alignment = TextAlignmentOptions.Left;
                int prog = w.MissionProgress(i);
                P3.Bar(card, -100, -10, 520, prog / (float)m[i].Target, prog + " / " + m[i].Target);
                Image coin = P3.Img(card, "ic_coin", 0, 0, 80, 60, 64, 64);
                TextMeshProUGUI r = P3.Text(card, "+" + m[i].Coins, 40, TextStyle.Title, P3.Orange, 0, 0, 180, 60, 120, 56);
                r.alignment = TextAlignmentOptions.Left;
                if (claimed)
                {
                    P3.Img(card, "ic_check", 1, 0.5f, -120, 0, 120, 120);
                }
                else if (done)
                {
                    int k = i;
                    WoodButton claim = UIKit.Button(card, "Claim", "ui_btn_green", "Claim", null, 220, 110, delegate { ClaimMission(k); });
                    UIKit.Place((RectTransform)claim.transform, 1, 0.5f, -135, -10, 220, 110);
                }
                coin.name = "Coin";
            }
            _countdown = P3.Text(Body, "", 38, TextStyle.Title, P3.Orange, 0.5f, 0, 0, 40, 800, 60);
            UpdateCountdown("New missions in ");
        }

        private void ClaimMission(int i)
        {
            Reward r = R.Wallet.ClaimMission(i);
            if (r == null) return;
            R.Audio.Play("sfx_coin", 1f, 1f);
            R.UI.Toast("+" + r.Coins + " coins");
            Rebuild();
        }

        private void FillSpin()
        {
            P3.Text(Body, "One free spin every day.", 36, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -50, 860, 50);
            // the wheel: 8 coloured slices (a white disc filled one eighth at a time), labels, a pointer on top
            Image rim = P3.Img(Body, "ui_disc", 0.5f, 1, 0, -560, 800, 800);
            rim.color = new Color32(110, 64, 34, 255);
            _wheel = UIKit.Rect(Body, "Wheel");
            UIKit.Place(_wheel, 0.5f, 1, 0, -560, 760, 760);
            _wheel.localRotation = Quaternion.Euler(0, 0, _wheelAngle);
            int n = LuckySpin.Prizes.Length;
            float step = 360f / n;
            for (int i = 0; i < n; i++)
            {
                Image slice = UIKit.Image(_wheel, "Slice" + i, "ui_disc");
                UIKit.Stretch(slice.rectTransform);
                slice.type = Image.Type.Filled;
                slice.fillMethod = Image.FillMethod.Radial360;
                slice.fillOrigin = (int)Image.Origin360.Top;
                slice.fillClockwise = true;
                slice.fillAmount = 1f / n;
                slice.color = WheelColors[i % WheelColors.Length];
                slice.rectTransform.localRotation = Quaternion.Euler(0, 0, -i * step);
                float c = (i + 0.5f) * step * Mathf.Deg2Rad;
                SpinPrize p = LuckySpin.Prizes[i];
                string icon = P3.RewardIcon(p.Reward);
                RectTransform holder = UIKit.Rect(_wheel, "Prize" + i);
                UIKit.Place(holder, 0.5f, 0.5f, Mathf.Sin(c) * 250, Mathf.Cos(c) * 250, 150, 170);
                holder.localRotation = Quaternion.Euler(0, 0, -(i + 0.5f) * step);
                P3.Img(holder, icon, 0.5f, 1, 0, -45, 90, 90);
                string label = p.Reward.Coins > 0 ? p.Reward.Coins.ToString() : (p.Reward.Logs > 0 ? p.Reward.Logs.ToString() : "x1");
                P3.Text(holder, label, 40, TextStyle.Title, Color.white, 0.5f, 0, 0, 30, 150, 52);
            }
            Image hub = P3.Img(_wheel, "ui_disc", 0.5f, 0.5f, 0, 0, 150, 150);
            hub.color = new Color32(110, 64, 34, 255);
            P3.Img(_wheel, "ic_star", 0.5f, 0.5f, 0, 0, 100, 100);
            Image pointer = P3.Img(Body, "icon_next", 0.5f, 1, 0, -170, 110, 110);
            pointer.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
            pointer.color = new Color32(226, 58, 52, 255);
            if (R.Wallet.SpinReady)
            {
                WoodButton spin = UIKit.Button(Body, "Spin", "ui_btn_green", "Spin!", null, 480, 150, delegate { Spin(); });
                UIKit.Place((RectTransform)spin.transform, 0.5f, 0, 0, 60, 480, 150);
            }
            else
            {
                _countdown = P3.Text(Body, "", 40, TextStyle.Title, P3.Orange, 0.5f, 0, 0, 100, 800, 60);
                UpdateCountdown("Next free spin in ");
            }
        }

        private void Spin()
        {
            if (_spinning || _wheel == null) return;
            _spinning = true;                                   // before the prize is given: the window must not rebuild mid-spin
            int i = R.Wallet.Spin(UnityEngine.Random.value);   // the prize is chosen and given (saved) first, then shown
            if (i < 0) { _spinning = false; return; }
            Transform spinBtn = Body.Find("Spin");
            if (spinBtn != null) spinBtn.gameObject.SetActive(false);
            float step = 360f / LuckySpin.Prizes.Length;
            float target = 360f * 5 + (i + 0.5f) * step + UnityEngine.Random.Range(-step * 0.3f, step * 0.3f);
            float start = _wheelAngle;
            RectTransform wheel = _wheel;
            R.Audio.Play("sfx_screw_out", 0.9f, 0.9f);
            int lastTick = 0;
            Tween.Run(3.6f, delegate (float t)
            {
                float a = Mathf.LerpUnclamped(start, target, t);
                if (wheel != null) wheel.localRotation = Quaternion.Euler(0, 0, a);
                int tick = (int)(a / step);
                if (tick != lastTick) { lastTick = tick; R.Audio.Play("sfx_button", 0.35f, 1.4f); }
            }, Ease.OutCubic, delegate
            {
                _spinning = false;
                _wheelAngle = target % 360f;                    // the wheel stays where it stopped
                SpinPrize p = LuckySpin.Prizes[i];
                R.UI.Reward.Show("Lucky Spin", p.Reward);
                Rebuild();
            }, this);
        }

        private void FillChest()
        {
            Wallet w = R.Wallet;
            int ready = w.ChestsReady;
            P3.Text(Body, "Every " + StarChest.StarsPerChest + " stars fill a chest.\nEarn stars by finishing levels in few moves.", 36, TextStyle.Plain, P3.LightBrown, 0.5f, 1, 0, -70, 860, 100);
            Image glow = P3.Img(Body, "ui_glow", 0.5f, 1, 0, -470, 560, 560);
            glow.color = ready > 0 ? new Color(1, 0.85f, 0.4f, 0.9f) : new Color(1, 1, 1, 0.25f);
            glow.name = "ChestGlow";
            P3.Img(Body, "ic_chest", 0.5f, 1, 0, -470, 380, 380);
            int prog = ready > 0 ? StarChest.StarsPerChest : w.ChestProgress;
            P3.Bar(Body, 0, -730, 640, prog / (float)StarChest.StarsPerChest, prog + " / " + StarChest.StarsPerChest + " stars", 1);
            Reward next = StarChest.RewardFor(R.Save.Data.chestsOpened);
            P3.Text(Body, "Inside: " + next.Describe(), 38, TextStyle.Plain, P3.Brown, 0.5f, 1, 0, -830, 860, 60);
            if (ready > 0)
            {
                WoodButton open = UIKit.Button(Body, "Open", "ui_btn_green", ready > 1 ? "Open (" + ready + ")" : "Open", null, 480, 150, delegate { OpenChest(); });
                UIKit.Place((RectTransform)open.transform, 0.5f, 0, 0, 60, 480, 150);
            }
        }

        private void OpenChest()
        {
            Reward r = R.Wallet.OpenChest();
            if (r == null) return;
            R.UI.Reward.Show("Star Chest", r, "ic_chest");
            Rebuild();
        }

        private void UpdateCountdown(string prefix)
        {
            if (_countdown != null) _countdown.text = prefix + P3.Countdown(R);
        }

        private void Update()
        {
            if (!IsOpen) return;
            Transform glow = Body != null ? Body.Find("ChestGlow") : null;
            if (glow != null) glow.localRotation = Quaternion.Euler(0, 0, Time.unscaledTime * 25);
            if (Time.unscaledTime < _nextRefresh || _spinning) return;
            _nextRefresh = Time.unscaledTime + 1f;
            if (_countdown == null) return;
            if ((Tab == 1 && R.Wallet.SpinReady) || (Tab == 0 && R.Save.Data.missionDate != R.Wallet.Clock.Today)) Rebuild();
            else UpdateCountdown(Tab == 0 ? "New missions in " : "Next free spin in ");
        }
    }

    // ====================================================================== how to play

    public sealed class HelpPopup : Popup
    {
        public void Build(GameRoot root)
        {
            BuildFrame(960, 1640, "How to Play");
            AddCloseButton(delegate { Close(); });
            string text =
                "<b>Goal</b>\nDrop every plank off the board.\n\n" +
                "<b>Moving a screw</b>\nTap a screw to lift it, then tap an empty hole to screw it in. A hole only takes a screw when " +
                "every plank over it has a hole there too.\n\n" +
                "<b>Planks</b>\nA plank held by one screw swings round it. A plank held by none falls.\n\n" +
                "<b>Stars</b>\nFinish in few moves for 3 stars. Every 15 stars fill the Star Chest.\n\n" +
                "<b>Boosters</b> (never needed to win)\n";
            for (int i = 0; i < Boosters.Count; i++) text += "• <b>" + Boosters.Names[i] + "</b>: " + Boosters.Help[i] + "\n";
            TextMeshProUGUI t = P3.Text(Panel, text, 36, TextStyle.Plain, P3.Brown, 0.5f, 1, 0, -790, 840, 1240);
            t.alignment = TextAlignmentOptions.TopLeft;
            t.fontSizeMin = 24;
        }
    }
}
