// Screw Club - pop-up windows: Pause/Settings, Level Complete, and simple message windows
// (No Moves Left, Time's Up, Quit).

using System;
using System.Collections.Generic;
using ScrewClub.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    // ====================================================================== pause / settings

    public sealed class SettingsPopup : Popup
    {
        private GameRoot R;
        private TextMeshProUGUI _title;
        private WoodButton _sound, _music, _vibration;
        private RectTransform _gameButtons, _homeButtons;

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(840, 1020, "Paused");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();

            WoodButton close = UIKit.Button(Panel, "Close", "round_red", null, "close", 120, 125, delegate { Close(); });
            UIKit.Place((RectTransform)close.transform, 1, 1, -40, -40, 120, 125);

            _sound = Toggle("Sound", -230, delegate { R.Save.Data.sound = !R.Save.Data.sound; Changed(); });
            _music = Toggle("Music", 0, delegate { R.Save.Data.music = !R.Save.Data.music; R.Audio.RefreshMusic(); Changed(); });
            _vibration = Toggle("Vibration", 230, delegate
            {
                R.Save.Data.vibration = !R.Save.Data.vibration;
                Changed();
                if (R.Save.Data.vibration) R.Haptics.Play(ScrewClub.Services.Haptic.Medium);
            });

            _gameButtons = UIKit.Rect(Panel, "GameButtons");
            UIKit.Place(_gameButtons, 0.5f, 0.5f, 0, -170, 640, 560);
            WoodButton resume = UIKit.Button(_gameButtons, "Resume", "green", "Resume", "play", 600, 170, delegate { Close(); });
            UIKit.Place((RectTransform)resume.transform, 0.5f, 1, 0, -85, 600, 170);
            WoodButton restart = UIKit.Button(_gameButtons, "Restart", "orange", "Restart", "restart", 600, 170, delegate
            {
                Closed = null;
                Close();
                R.Game.SetPaused(false);
                R.UI.Transition(delegate { R.Game.Restart(); });
            });
            UIKit.Place((RectTransform)restart.transform, 0.5f, 1, 0, -270, 600, 170);
            WoodButton home = UIKit.Button(_gameButtons, "Home", "blue", "Home", "home", 600, 170, delegate
            {
                Closed = null;
                Close();
                R.GoHome();
            });
            UIKit.Place((RectTransform)home.transform, 0.5f, 1, 0, -455, 600, 170);

            _homeButtons = UIKit.Rect(Panel, "HomeButtons");
            UIKit.Place(_homeButtons, 0.5f, 0.5f, 0, -170, 640, 560);
            TextMeshProUGUI ver = UIKit.Text(_homeButtons, "Version", "Screw Club " + Application.version, 34, TextStyle.Plain, Palette.Ink);
            UIKit.Place(ver.rectTransform, 0.5f, 0, 0, 40, 600, 50);
            WoodButton done = UIKit.Button(_homeButtons, "Done", "green", "Done", "check", 520, 170, delegate { Close(); });
            UIKit.Place((RectTransform)done.transform, 0.5f, 1, 0, -150, 520, 170);
            WoodButton account = UIKit.Button(_homeButtons, "Account", "blue", "Account", null, 520, 150, delegate { R.UI.OpenAccount(); });
            UIKit.Place((RectTransform)account.transform, 0.5f, 1, 0, -340, 520, 150);
        }

        private WoodButton Toggle(string label, float x, Action onClick)
        {
            WoodButton b = UIKit.Button(Panel, label, "round_green", null, "sound_on", 170, 178, onClick);
            UIKit.Place((RectTransform)b.transform, 0.5f, 1, x, -250, 170, 178);
            TextMeshProUGUI t = UIKit.Text(Panel, label + "Label", label, 38, TextStyle.Plain, Palette.Ink);
            UIKit.Place(t.rectTransform, 0.5f, 1, x, -370, 220, 50);
            return b;
        }

        private void Changed()
        {
            R.Save.MarkDirty();
            R.Save.Flush();
            RefreshToggles();
        }

        private void RefreshToggles()
        {
            var d = R.Save.Data;
            Set(_sound, d.sound, d.sound ? "sound_on" : "sound_off");
            Set(_music, d.music, d.music ? "music_on" : "music_off");
            Set(_vibration, d.vibration, "vibrate");
        }

        private static void Set(WoodButton b, bool on, string icon)
        {
            b.SetIcon(icon);
            b.SetColor(on ? "round_green" : "round_red");
            b.Icon.color = on ? Color.white : new Color(1, 1, 1, 0.6f);
        }

        public void OpenFor(bool inGame)
        {
            _title.text = inGame ? "Paused" : "Settings";
            _gameButtons.gameObject.SetActive(inGame);
            _homeButtons.gameObject.SetActive(!inGame);
            RefreshToggles();
            if (inGame) Closed = delegate { R.Game.SetPaused(false); };
            else Closed = null;
            Open();
        }
    }

    // ====================================================================== level complete

    public sealed class LevelCompletePopup : Popup
    {
        private GameRoot R;
        private RectTransform _fx;
        private TextMeshProUGUI _title, _detail, _coinText, _woodText, _best;
        private Image[] _starFull = new Image[3];
        private Image[] _starEmpty = new Image[3];
        private RectTransform _mascot, _coinRow, _woodRow;
        private WoodButton _next;
        private LevelResult _res;
        private float _openedAt;

        public void Build(GameRoot root, RectTransform fx)
        {
            R = root;
            _fx = fx;
            BuildFrame(900, 1160, "Level Complete!");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();

            float[] sx = { -230, 0, 230 };
            float[] sy = { -250, -215, -250 };
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 250 : 210;
                _starEmpty[i] = UIKit.Image(Panel, "StarEmpty" + i, "star_big_empty");
                UIKit.Place(_starEmpty[i].rectTransform, 0.5f, 1, sx[i], sy[i], size, size);
                _starEmpty[i].rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 10 : (i == 2 ? -10 : 0));
                _starFull[i] = UIKit.Image(Panel, "StarFull" + i, "star_big_full");
                UIKit.Place(_starFull[i].rectTransform, 0.5f, 1, sx[i], sy[i], size, size);
                _starFull[i].rectTransform.localRotation = _starEmpty[i].rectTransform.localRotation;
            }

            _detail = UIKit.Text(Panel, "Detail", "", 46, TextStyle.Plain, Palette.Ink);
            UIKit.Place(_detail.rectTransform, 0.5f, 1, 0, -420, 760, 64);
            _best = UIKit.Text(Panel, "Best", "", 34, TextStyle.Plain, new Color32(140, 98, 60, 255));
            UIKit.Place(_best.rectTransform, 0.5f, 1, 0, -476, 760, 50);

            _coinRow = RewardRow("icon_coin", -150, out _coinText);
            _woodRow = RewardRow("icon_wood", 150, out _woodText);

            _next = UIKit.Button(Panel, "Next", "green", "Next", "next", 560, 180, delegate { R.PlayNext(); });
            UIKit.Place((RectTransform)_next.transform, 0.5f, 0, 0, 275, 560, 180);
            WoodButton replay = UIKit.Button(Panel, "Replay", "round_wood", null, "restart", 140, 146, delegate { R.Replay(); });
            UIKit.Place((RectTransform)replay.transform, 0.5f, 0, -150, 100, 140, 146);
            WoodButton home = UIKit.Button(Panel, "Home", "round_wood", null, "home", 140, 146, delegate { R.GoHome(); });
            UIKit.Place((RectTransform)home.transform, 0.5f, 0, 150, 100, 140, 146);

            _mascot = UIKit.Image(Panel, "Mascot", "mascot_maple").rectTransform;
            UIKit.Place(_mascot, 0, 0, -10, 120, 280, 280);
        }

        private RectTransform RewardRow(string icon, float x, out TextMeshProUGUI text)
        {
            Image pill = UIKit.Image(Panel, "Reward " + icon, "counter_pill");
            UIKit.Place(pill.rectTransform, 0.5f, 1, x, -590, 260, 104);
            Image ic = UIKit.Image(pill.rectTransform, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 26, 4, 108, 108);
            text = UIKit.Text(pill.rectTransform, "Value", "+0", 52, TextStyle.Body, Color.white);
            UIKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(78, 4);
            return pill.rectTransform;
        }

        public void Show(LevelResult res)
        {
            _res = res;
            _title.text = res.Level.Challenge ? "Challenge Complete!" : "Level Complete!";
            if (res.Level.Challenge)
                _detail.text = "Time left: " + Mathf.FloorToInt(res.TimeLeft / 60) + ":" + Mathf.FloorToInt(res.TimeLeft % 60).ToString("00");
            else
                _detail.text = "Solved in " + res.Moves + (res.Moves == 1 ? " move" : " moves");
            _best.text = !res.Level.Challenge && res.Stars < 3 ? "Get 3 stars in " + res.Level.ThreeStarMoves + " moves or fewer" : (res.FirstClear ? "" : "Replay reward");
            for (int i = 0; i < 3; i++) _starFull[i].gameObject.SetActive(false);
            _coinText.text = "+0";
            _woodText.text = "+0";
            bool more = res.Level.Id < R.Levels.Count;
            _next.Label.text = more ? "Next" : "Home";
            Open();
            _openedAt = Time.unscaledTime;
            R.Audio.Play("sfx_win");
            Confetti(46);

            for (int i = 0; i < res.Stars; i++)
            {
                int k = i;
                Tween.Delay(0.45f + 0.32f * i, delegate { PopStar(k); }, this);
            }
            float rewardsAt = 0.55f + 0.32f * res.Stars;
            Tween.Delay(rewardsAt, delegate { CountReward(_coinText, res.Coins); CountReward(_woodText, res.Wood); }, this);
            Tween.Delay(rewardsAt + 0.55f, delegate { FlyRewards(); }, this);
        }

        private void PopStar(int i)
        {
            Image s = _starFull[i];
            s.gameObject.SetActive(true);
            RectTransform rt = s.rectTransform;
            rt.localScale = Vector3.one * 2.2f;
            Tween.Run(0.35f, delegate (float t) { rt.localScale = Vector3.one * Mathf.LerpUnclamped(2.2f, 1f, t); }, Ease.OutBack, null, this);
            s.color = new Color(1, 1, 1, 0);
            Tween.Run(0.15f, delegate (float t) { s.color = new Color(1, 1, 1, t); }, Ease.Linear, null, this);
            R.Audio.Play("sfx_star", 1f, 1f + 0.12f * i);
            R.Haptics.Play(ScrewClub.Services.Haptic.Light);
            Sparkle(rt, 10);
        }

        private void CountReward(TextMeshProUGUI t, int value)
        {
            Tween.Run(0.5f, delegate (float k) { t.text = "+" + Mathf.RoundToInt(value * k); }, Ease.OutQuad, null, this);
        }

        /// <summary>Coins and wood fly up to the totals at the top of the screen.</summary>
        private void FlyRewards()
        {
            if (!IsOpen) return;
            var d = R.Save.Data;
            Fly("icon_coin", RowStart(_coinRow), new Vector2(-300, 0), d.coins - _res.Coins, d.coins, Mathf.Clamp(_res.Coins / 3, 4, 10));
            Fly("icon_wood", RowStart(_woodRow), new Vector2(300, 0), d.wood - _res.Wood, d.wood, Mathf.Clamp(_res.Wood / 3, 4, 10));
            int newStars = Mathf.Max(0, _res.Stars - _res.PreviousStars);
            if (newStars > 0)
                Fly("icon_star", _starFull[1].rectTransform.position, new Vector2(0, 0), d.TotalStars - newStars, d.TotalStars, newStars);
        }

        private static Vector3 RowStart(RectTransform row)
        {
            return row.TransformPoint(new Vector3(-row.rect.width * 0.5f + 30, 0, 0));
        }

        private void Fly(string icon, Vector3 startWorld, Vector2 pillOffset, int oldTotal, int newTotal, int pieces)
        {
            // temporary total pill at the top of the screen
            Image pill = UIKit.Image(_fx, "Total " + icon, "counter_pill");
            RectTransform prt = pill.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1);
            prt.sizeDelta = new Vector2(250, 96);
            Vector2 pillPos = new Vector2(pillOffset.x * 0.8f, -80);
            prt.anchoredPosition = pillPos + new Vector2(0, 200);
            Image ic = UIKit.Image(prt, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 22, 4, 98, 98);
            TextMeshProUGUI t = UIKit.Text(prt, "Value", oldTotal.ToString(), 50, TextStyle.Body, Color.white);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(74, 4);
            var count = t.gameObject.AddComponent<CountText>();
            count.Text = t;
            count.Set(oldTotal, false);
            Tween.Run(0.35f, delegate (float k) { prt.anchoredPosition = pillPos + new Vector2(0, 200 * (1 - k)); }, Ease.OutBack, null, prt);

            int arrived = 0;
            for (int i = 0; i < pieces; i++)
            {
                Image piece = UIKit.Image(_fx, "Fly", icon);
                RectTransform rt = piece.rectTransform;
                rt.sizeDelta = new Vector2(84, 84);
                rt.position = startWorld;
                Vector3 a = rt.position;
                Vector3 spread = new Vector3(UnityEngine.Random.Range(-90f, 90f), UnityEngine.Random.Range(-40f, 90f), 0) * R.UI.Canvas.scaleFactor;
                float delay = 0.25f + i * 0.05f;
                Tween.Run(0.75f, delegate (float k)
                {
                    Vector3 b = ic.rectTransform.position;
                    Vector3 mid = Vector3.Lerp(a, b, 0.35f) + spread + new Vector3(0, 160, 0) * R.UI.Canvas.scaleFactor;
                    Vector3 p1 = Vector3.Lerp(a, mid, k), p2 = Vector3.Lerp(mid, b, k);
                    rt.position = Vector3.Lerp(p1, p2, k);
                    rt.localScale = Vector3.one * Mathf.Lerp(1.15f, 0.8f, k);
                }, Ease.InOutQuad, delegate
                {
                    Destroy(rt.gameObject);
                    arrived++;
                    R.Audio.Play(icon == "icon_coin" ? "sfx_coin" : (icon == "icon_star" ? "sfx_star" : "sfx_button"), 0.6f, 1f + 0.03f * arrived);
                    int shown = oldTotal + Mathf.RoundToInt((newTotal - oldTotal) * (arrived / (float)pieces));
                    count.Set(shown, false);
                    count.Bump();
                }, rt, true, delay);
                // start hidden until its delay passes
                rt.localScale = Vector3.zero;
            }
            Tween.Delay(0.25f + pieces * 0.05f + 1.7f, delegate
            {
                if (prt == null) return;
                Tween.Run(0.3f, delegate (float k) { prt.anchoredPosition = pillPos + new Vector2(0, 220 * k); }, Ease.InBack, delegate { Destroy(prt.gameObject); }, prt);
            }, prt);
        }

        private void Sparkle(RectTransform at, int n)
        {
            for (int i = 0; i < n; i++)
            {
                Image sp = UIKit.Image(_fx, "Sparkle", "fx_spark");
                RectTransform rt = sp.rectTransform;
                rt.sizeDelta = new Vector2(70, 70);
                rt.position = at.position;
                Vector3 start = rt.position;
                float ang = UnityEngine.Random.Range(0, Mathf.PI * 2);
                Vector3 dir = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 0) * UnityEngine.Random.Range(120f, 230f) * R.UI.Canvas.scaleFactor;
                sp.color = new Color(1f, 0.92f, 0.5f);
                Tween.Run(0.55f, delegate (float k)
                {
                    rt.position = start + dir * k;
                    sp.color = new Color(1f, 0.92f, 0.5f, 1 - k);
                    rt.localScale = Vector3.one * (1 - 0.6f * k);
                }, Ease.OutCubic, delegate { Destroy(rt.gameObject); }, rt);
            }
        }

        private static readonly Color[] ConfettiColors =
        {
            new Color32(255, 112, 92, 255), new Color32(255, 214, 92, 255), new Color32(140, 220, 90, 255),
            new Color32(92, 180, 255, 255), new Color32(255, 150, 210, 255), new Color32(255, 160, 70, 255)
        };

        private void Confetti(int n)
        {
            RectTransform area = _fx;
            float w = area.rect.width, h = area.rect.height;
            for (int i = 0; i < n; i++)
            {
                Image c = UIKit.Image(area, "Confetti", "fx_confetti");
                c.preserveAspect = false;
                c.color = ConfettiColors[i % ConfettiColors.Length];
                RectTransform rt = c.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1);
                rt.sizeDelta = new Vector2(30, 44);
                float x0 = UnityEngine.Random.Range(-w * 0.5f, w * 0.5f);
                float y0 = UnityEngine.Random.Range(20f, 300f);
                float fall = h * UnityEngine.Random.Range(0.8f, 1.15f);
                float sway = UnityEngine.Random.Range(30f, 90f), freq = UnityEngine.Random.Range(2f, 4f), spin = UnityEngine.Random.Range(-540f, 540f);
                float dur = UnityEngine.Random.Range(2.0f, 3.0f), delay = UnityEngine.Random.Range(0f, 0.5f);
                float phase = UnityEngine.Random.Range(0f, 6f);
                rt.anchoredPosition = new Vector2(x0, y0);
                Tween.Run(dur, delegate (float k)
                {
                    rt.anchoredPosition = new Vector2(x0 + Mathf.Sin(k * freq * Mathf.PI * 2 + phase) * sway, y0 - fall * k);
                    rt.localRotation = Quaternion.Euler(0, 0, spin * k);
                    rt.localScale = new Vector3(Mathf.Cos(k * freq * 7 + phase), 1, 1);
                }, Ease.Linear, delegate { Destroy(rt.gameObject); }, rt, true, delay);
            }
        }

        private void Update()
        {
            if (!IsOpen) return;
            float t = Time.unscaledTime - _openedAt;
            float hop = Mathf.Abs(Mathf.Sin(t * 5f)) * 30 * Mathf.Clamp01(2.5f - t * 0.6f) + Mathf.Abs(Mathf.Sin(t * 2f)) * 8;
            _mascot.anchoredPosition = new Vector2(-10, 120 + hop);
            _mascot.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * 5f) * 6);
        }

        public override bool OnBack() { R.GoHome(); return true; }
    }

    // ====================================================================== simple message window

    public sealed class MessagePopup : Popup
    {
        public bool BackCloses = true;
        private Action _primary, _secondary;
        private TextMeshProUGUI _message;

        public void Build(string title, string message, string icon, string primaryLabel, string primaryColor, Action primary,
            string secondaryLabel, Action secondary)
        {
            _primary = primary;
            _secondary = secondary;
            BuildFrame(820, 900, title);
            Image ic = UIKit.Image(Panel, "Icon", icon);
            ic.color = new Color32(150, 100, 60, 255);
            UIKit.Place(ic.rectTransform, 0.5f, 1, 0, -270, 170, 170);
            _message = UIKit.Text(Panel, "Message", message, 46, TextStyle.Plain, Palette.Ink);
            UIKit.Place(_message.rectTransform, 0.5f, 1, 0, -440, 660, 160);
            _message.enableAutoSizing = true; _message.fontSizeMin = 30; _message.fontSizeMax = 46;
            WoodButton a = UIKit.Button(Panel, "Primary", primaryColor, primaryLabel, null, 560, 170, delegate { if (_primary != null) _primary(); });
            UIKit.Place((RectTransform)a.transform, 0.5f, 0, 0, 290, 560, 170);
            if (!string.IsNullOrEmpty(secondaryLabel))
            {
                WoodButton b = UIKit.Button(Panel, "Secondary", "wood", secondaryLabel, null, 400, 140, delegate { if (_secondary != null) _secondary(); });
                UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0, 130, 400, 140);
            }
        }

        public override bool OnBack()
        {
            if (BackCloses) Close();
            else if (_secondary != null) _secondary();
            return true;
        }
    }
}
