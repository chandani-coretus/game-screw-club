// Screw Club - pop-up windows in the Phase 1 look: Pause/Settings, Level Complete, and message
// windows (No Moves Left, Time's Up, Quit, "coming soon").

using System;
using ScrewClub.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ScrewClub.UI
{
    // ====================================================================== pause / settings

    /// <summary>Settings are saved the moment they change. Only a close button, no "Done".</summary>
    public sealed class SettingsPopup : Popup
    {
        private GameRoot R;
        private TextMeshProUGUI _title;
        private WoodButton _sound, _music, _vibration, _quality;
        private RectTransform _gameButtons, _homeInfo;
        private static readonly Color Brown = new Color32(130, 66, 26, 255);

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(880, 1240, "Settings");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();
            AddCloseButton(delegate { Close(); });

            TextMeshProUGUI group = UIKit.Text(Panel, "SoundGroup", "Sound", 40, TextStyle.Plain, new Color32(196, 120, 50, 255));
            UIKit.Place(group.rectTransform, 0.5f, 1, -230, -190, 300, 50);
            group.alignment = TextAlignmentOptions.Left;
            _sound = Row("Sound effects", "ic_sound", -260, delegate { R.Save.Data.sound = !R.Save.Data.sound; Changed(); });
            _music = Row("Music", "ic_music", -370, delegate { R.Save.Data.music = !R.Save.Data.music; R.Audio.RefreshMusic(); Changed(); });
            _vibration = Row("Vibration", "ic_vibrate", -480, delegate
            {
                R.Save.Data.vibration = !R.Save.Data.vibration;
                Changed();
                if (R.Save.Data.vibration) R.Haptics.Play(ScrewClub.Services.Haptic.Medium);
            });
            TextMeshProUGUI g2 = UIKit.Text(Panel, "GraphicsGroup", "Graphics", 40, TextStyle.Plain, new Color32(196, 120, 50, 255));
            UIKit.Place(g2.rectTransform, 0.5f, 1, -230, -560, 300, 50);
            g2.alignment = TextAlignmentOptions.Left;
            _quality = Row("Quality", "ic_quality", -630, delegate
            {
                R.SetQuality(Quality3D.High ? 0 : 1);
                RefreshToggles();
            });

            _gameButtons = UIKit.Rect(Panel, "GameButtons");
            UIKit.Place(_gameButtons, 0.5f, 0, 0, 260, 700, 420);
            WoodButton resume = UIKit.Button(_gameButtons, "Resume", "ui_btn_green", "Resume", "ic_play", 560, 150, delegate { Close(); });
            UIKit.Place((RectTransform)resume.transform, 0.5f, 1, 0, -60, 560, 150);
            WoodButton restart = UIKit.Button(_gameButtons, "Restart", "ui_btn_orange", "Restart", "ic_restart", 330, 140, delegate
            {
                Closed = null;
                Close();
                R.Game.SetPaused(false);
                R.UI.Transition(delegate { R.Game.Restart(); });
            });
            UIKit.Place((RectTransform)restart.transform, 0.5f, 1, -175, -230, 330, 140);
            WoodButton home = UIKit.Button(_gameButtons, "Home", "ui_btn_blue", "Home", "ic_home", 330, 140, delegate
            {
                Closed = null;
                Close();
                R.GoHome();
            });
            UIKit.Place((RectTransform)home.transform, 0.5f, 1, 175, -230, 330, 140);

            _homeInfo = UIKit.Rect(Panel, "HomeInfo");
            UIKit.Place(_homeInfo, 0.5f, 0, 0, 200, 700, 300);
            TextMeshProUGUI g3 = UIKit.Text(_homeInfo, "Info", "Screw Club " + Application.version + "\nMade by BlueFeral", 36, TextStyle.Plain, Brown);
            UIKit.Place(g3.rectTransform, 0.5f, 0, 0, 40, 640, 110);
            // account and cloud save (from the backend developer's online update)
            WoodButton account = UIKit.Button(_homeInfo, "Account", "ui_btn_blue", "Account", null, 480, 130, delegate { R.UI.OpenAccount(); });
            UIKit.Place((RectTransform)account.transform, 0.5f, 0, 0, 200, 480, 130);
        }

        /// <summary>A settings row: icon and name on the left, an ON/OFF switch on the right.</summary>
        private WoodButton Row(string label, string icon, float y, Action onClick)
        {
            Image ic = UIKit.Image(Panel, label + "Icon", icon);
            ic.color = new Color32(196, 120, 50, 255);
            UIKit.Place(ic.rectTransform, 0.5f, 1, -300, y, 84, 84);
            TextMeshProUGUI t = UIKit.Text(Panel, label + "Label", label, 44, TextStyle.Plain, Brown);
            UIKit.Place(t.rectTransform, 0.5f, 1, -60, y, 360, 60);
            t.alignment = TextAlignmentOptions.Left;
            WoodButton b = UIKit.Button(Panel, label, "ui_btn_green", "ON", null, 200, 100, onClick);
            UIKit.Place((RectTransform)b.transform, 0.5f, 1, 250, y, 200, 100);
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
            Set(_sound, d.sound, "ON", "OFF");
            Set(_music, d.music, "ON", "OFF");
            Set(_vibration, d.vibration, "ON", "OFF");
            Set(_quality, Quality3D.High, "HIGH", "LOW");
            _quality.SetColor(Quality3D.High ? "ui_btn_green" : "ui_btn_orange");
        }

        private static void Set(WoodButton b, bool on, string onText, string offText)
        {
            b.SetColor(on ? "ui_btn_green" : "ui_btn_red");
            b.Label.text = on ? onText : offText;
        }

        public void OpenFor(bool inGame)
        {
            _title.text = inGame ? "Paused" : "Settings";
            _gameButtons.gameObject.SetActive(inGame);
            _homeInfo.gameObject.SetActive(!inGame);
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
        private RectTransform _coinRow, _woodRow;
        private WoodButton _next;
        private LevelResult _res;
        private static readonly Color Brown = new Color32(130, 66, 26, 255);

        public void Build(GameRoot root, RectTransform fx)
        {
            R = root;
            _fx = fx;
            BuildFrame(900, 1180, "Level Complete!");
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();

            float[] sx = { -220, 0, 220 };
            float[] sy = { -300, -262, -300 };
            for (int i = 0; i < 3; i++)
            {
                float size = i == 1 ? 250 : 200;
                Image empty = UIKit.Image(Panel, "StarEmpty" + i, "ic_star_empty");
                UIKit.Place(empty.rectTransform, 0.5f, 1, sx[i], sy[i], size, size);
                empty.rectTransform.localRotation = Quaternion.Euler(0, 0, i == 0 ? 10 : (i == 2 ? -10 : 0));
                _starFull[i] = UIKit.Image(Panel, "StarFull" + i, "ic_star");
                UIKit.Place(_starFull[i].rectTransform, 0.5f, 1, sx[i], sy[i], size, size);
                _starFull[i].rectTransform.localRotation = empty.rectTransform.localRotation;
            }

            _detail = UIKit.Text(Panel, "Detail", "", 50, TextStyle.Plain, Brown);
            UIKit.Place(_detail.rectTransform, 0.5f, 1, 0, -470, 740, 64);
            _best = UIKit.Text(Panel, "Best", "", 36, TextStyle.Plain, new Color32(176, 116, 64, 255));
            UIKit.Place(_best.rectTransform, 0.5f, 1, 0, -530, 740, 50);

            _coinRow = RewardRow("ic_coin", -170, out _coinText);
            _woodRow = RewardRow("ic_logs", 170, out _woodText);

            _next = UIKit.Button(Panel, "Next", "ui_btn_green", "Next", "ic_next", 520, 170, delegate { R.PlayNext(); });
            UIKit.Place((RectTransform)_next.transform, 0.5f, 0, 0, 300, 520, 170);
            WoodButton replay = UIKit.Button(Panel, "Replay", "ui_btn_orange", null, "ic_restart", 128, 134, delegate { R.Replay(); });
            UIKit.Place((RectTransform)replay.transform, 0.5f, 0, -110, 130, 128, 134);
            WoodButton home = UIKit.Button(Panel, "Home", "ui_btn_orange", null, "ic_home", 128, 134, delegate { R.GoHome(); });
            UIKit.Place((RectTransform)home.transform, 0.5f, 0, 110, 130, 128, 134);
        }

        private RectTransform RewardRow(string icon, float x, out TextMeshProUGUI text)
        {
            Image pill = UIKit.Image(Panel, "Reward " + icon, "ui_pill_dark");
            UIKit.Place(pill.rectTransform, 0.5f, 1, x, -650, 280, 100);
            Image ic = UIKit.Image(pill.rectTransform, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 8, 2, 124, 124);
            text = UIKit.Text(pill.rectTransform, "Value", "+0", 54, TextStyle.Title, Color.white);
            UIKit.Stretch(text.rectTransform);
            text.rectTransform.offsetMin = new Vector2(80, 2);
            text.rectTransform.offsetMax = new Vector2(-14, 0);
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
            _best.text = !res.Level.Challenge && res.Stars < 3 ? "3 stars: " + res.Level.ThreeStarMoves + " moves or fewer" : (res.FirstClear ? "" : "Replay reward");
            for (int i = 0; i < 3; i++) _starFull[i].gameObject.SetActive(false);
            _coinText.text = "+0";
            _woodText.text = "+0";
            bool more = res.Level.Id < R.Levels.Count;
            _next.Label.text = more ? "Next" : "Home";
            Open();
            R.Audio.Play("sfx_win");
            Confetti(46);

            // stars land one by one, then the rewards count up and fly to the totals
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

        /// <summary>Coins and logs fly up to the totals at the top of the screen.</summary>
        private void FlyRewards()
        {
            if (!IsOpen) return;
            var d = R.Save.Data;
            Fly("ic_coin", RowStart(_coinRow), new Vector2(-300, 0), d.coins - _res.Coins, d.coins, Mathf.Clamp(_res.Coins / 3, 4, 10));
            Fly("ic_logs", RowStart(_woodRow), new Vector2(300, 0), d.wood - _res.Wood, d.wood, Mathf.Clamp(_res.Wood / 3, 4, 10));
            int newStars = Mathf.Max(0, _res.Stars - _res.PreviousStars);
            if (newStars > 0)
                Fly("ic_star", _starFull[1].rectTransform.position, new Vector2(0, 0), d.TotalStars - newStars, d.TotalStars, newStars);
        }

        private static Vector3 RowStart(RectTransform row)
        {
            return row.TransformPoint(new Vector3(-row.rect.width * 0.5f + 40, 0, 0));
        }

        private void Fly(string icon, Vector3 startWorld, Vector2 pillOffset, int oldTotal, int newTotal, int pieces)
        {
            // temporary total pill at the top of the screen
            Image pill = UIKit.Image(_fx, "Total " + icon, "ui_pill_dark");
            RectTransform prt = pill.rectTransform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 1);
            prt.sizeDelta = new Vector2(250, 92);
            Vector2 pillPos = new Vector2(pillOffset.x * 0.8f, -90);
            prt.anchoredPosition = pillPos + new Vector2(0, 200);
            Image ic = UIKit.Image(prt, "Icon", icon);
            UIKit.Place(ic.rectTransform, 0, 0.5f, 6, 2, 116, 116);
            TextMeshProUGUI t = UIKit.Text(prt, "Value", oldTotal.ToString(), 50, TextStyle.Title, Color.white);
            UIKit.Stretch(t.rectTransform);
            t.rectTransform.offsetMin = new Vector2(70, 2);
            var count = t.gameObject.AddComponent<CountText>();
            count.Text = t;
            count.Set(oldTotal, false);
            Tween.Run(0.35f, delegate (float k) { prt.anchoredPosition = pillPos + new Vector2(0, 200 * (1 - k)); }, Ease.OutBack, null, prt);

            int arrived = 0;
            for (int i = 0; i < pieces; i++)
            {
                Image piece = UIKit.Image(_fx, "Fly", icon);
                RectTransform rt = piece.rectTransform;
                rt.sizeDelta = new Vector2(90, 90);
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
                    R.Audio.Play(icon == "ic_coin" ? "sfx_coin" : (icon == "ic_star" ? "sfx_star" : "sfx_button"), 0.6f, 1f + 0.03f * arrived);
                    int shown = oldTotal + Mathf.RoundToInt((newTotal - oldTotal) * (arrived / (float)pieces));
                    count.Set(shown, false);
                    count.Bump();
                }, rt, true, delay);
                rt.localScale = Vector3.zero; // hidden until its delay passes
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

        public override bool OnBack() { R.GoHome(); return true; }
    }

    // ====================================================================== message window

    public sealed class MessagePopup : Popup
    {
        public bool BackCloses = true;
        public WoodButton Primary { get; private set; }
        private Action _primary, _secondary;
        private TextMeshProUGUI _message, _title;
        private Image _icon;

        public void Build(string title, string message, string icon, string primaryLabel, string primaryColor, Action primary,
            string secondaryLabel, Action secondary)
        {
            _primary = primary;
            _secondary = secondary;
            BuildFrame(840, 900, title);
            _title = Panel.Find("Ribbon/Title").GetComponent<TextMeshProUGUI>();
            _icon = UIKit.Image(Panel, "Icon", icon);
            UIKit.Place(_icon.rectTransform, 0.5f, 1, 0, -290, 190, 190);
            _message = UIKit.Text(Panel, "Message", message, 46, TextStyle.Plain, new Color32(130, 66, 26, 255));
            UIKit.Place(_message.rectTransform, 0.5f, 1, 0, -470, 660, 170);
            _message.enableAutoSizing = true; _message.fontSizeMin = 30; _message.fontSizeMax = 46;
            string color = primaryColor.StartsWith("ui_") ? primaryColor : "ui_btn_" + primaryColor;
            Primary = UIKit.Button(Panel, "Primary", color, primaryLabel, null, 540, 160, delegate { if (_primary != null) _primary(); });
            UIKit.Place((RectTransform)Primary.transform, 0.5f, 0, 0, 300, 540, 160);
            if (!string.IsNullOrEmpty(secondaryLabel))
            {
                WoodButton b = UIKit.Button(Panel, "Secondary", "ui_btn_orange", secondaryLabel, null, 400, 130, delegate { if (_secondary != null) _secondary(); });
                UIKit.Place((RectTransform)b.transform, 0.5f, 0, 0, 140, 400, 130);
            }
            else
            {
                ((RectTransform)Primary.transform).anchoredPosition = new Vector2(0, 200);
                AddCloseButton(delegate { Close(); });
            }
        }

        /// <summary>Moves the window down (negative) or up, e.g. so the mascot above the board stays visible.</summary>
        public void SetOffset(float y) { Panel.anchoredPosition = new Vector2(0, y); }

        /// <summary>Tints the icon (white icons need a colour to show on the cream window).</summary>
        public void SetIconColor(Color c) { _icon.color = c; }

        /// <summary>Changes the texts before opening (used by the "coming soon" window).</summary>
        public void SetTexts(string title, string message, string icon)
        {
            _title.text = title;
            _message.text = message;
            if (!string.IsNullOrEmpty(icon)) _icon.sprite = GameAssets.Sprite(icon);
        }

        public override bool OnBack()
        {
            if (BackCloses) Close();
            else if (_secondary != null) _secondary();
            return true;
        }
    }
}

namespace ScrewClub.UI
{
    /// <summary>
    /// Hidden test panel (development builds and the editor only): tap the logo on the Home screen 5 times.
    /// Gives logs and coins, jumps to a level, changes the time of day and the graphics quality.
    /// </summary>
    public sealed class DevPopup : Popup
    {
        private GameRoot R;
        private int _level = 1;
        private TextMeshProUGUI _levelText, _info;

        public void Build(GameRoot root)
        {
            R = root;
            BuildFrame(900, 1180, "Test Panel");
            AddCloseButton(delegate { Close(); });
            Row(0, "+500 Logs", "ui_btn_orange", delegate { R.Save.Data.wood += 500; Saved(); });
            Row(1, "+1000 Coins", "ui_btn_orange", delegate { R.Save.Data.coins += 1000; Saved(); });
            Row(2, "Time of day", "ui_btn_blue", delegate
            {
                // cycles real time -> morning -> noon -> evening -> night
                float[] hours = { -1, 8, 13, 18.5f, 22 };
                int i = Array.IndexOf(hours, R.Home3D.HourOverride);
                R.Home3D.HourOverride = hours[(i + 1) % hours.Length];
                R.Lighting.SetHomeLook(R.Home3D.Hour);
                Refresh();
            });
            Row(3, "Quality", "ui_btn_blue", delegate { R.SetQuality(Quality3D.High ? 0 : 1); Refresh(); });

            WoodButton minus = UIKit.Button(Panel, "LevelMinus", "ui_btn_red", "-", null, 130, 120, delegate { _level = Mathf.Max(1, _level - 1); Refresh(); });
            UIKit.Place((RectTransform)minus.transform, 0.5f, 0, -300, 300, 130, 120);
            WoodButton plus = UIKit.Button(Panel, "LevelPlus", "ui_btn_green", "+", null, 130, 120, delegate { _level = Mathf.Min(R.Levels.Count, _level + 1); Refresh(); });
            UIKit.Place((RectTransform)plus.transform, 0.5f, 0, 300, 300, 130, 120);
            WoodButton play = UIKit.Button(Panel, "PlayLevel", "ui_btn_green", "Play 1", null, 400, 130, delegate { int id = _level; Close(); R.PlayLevel(id); });
            UIKit.Place((RectTransform)play.transform, 0.5f, 0, 0, 300, 400, 130);
            _levelText = play.Label;
            _info = UIKit.Text(Panel, "Info", "", 34, TextStyle.Plain, new Color32(130, 66, 26, 255));
            UIKit.Place(_info.rectTransform, 0.5f, 0, 0, 150, 760, 120);
        }

        private void Row(int i, string label, string color, Action onClick)
        {
            WoodButton b = UIKit.Button(Panel, label, color, label, null, 600, 130, onClick);
            UIKit.Place((RectTransform)b.transform, 0.5f, 1, 0, -230 - i * 150, 600, 130);
        }

        private void Saved()
        {
            R.Save.MarkDirty();
            R.Save.Flush();
            R.UI.Home.Refresh(true);
            Refresh();
        }

        private void Refresh()
        {
            _levelText.text = "Play " + _level;
            float h = R.Home3D.HourOverride;
            _info.text = "Logs " + R.Save.Data.wood + "   Coins " + R.Save.Data.coins + "\nTime " + (h < 0 ? "real clock" : h.ToString("0.#") + "h") +
                         "   Quality " + (Quality3D.High ? "High" : "Low") + "   Clubhouse " + R.Save.Data.clubLevel + "/" + ScrewClub.Geo.ClubUpgrades.Count;
        }

        public void Show()
        {
            _level = Mathf.Clamp(R.Save.Data.nextLevel, 1, Mathf.Max(1, R.Levels.Count));
            Refresh();
            Open();
        }
    }
}
