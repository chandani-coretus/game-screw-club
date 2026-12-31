// Screw Club - starts the game and moves between Splash, Home and levels.
// It lives in the Main scene (created by "Screw Club > Set Up Project"). If someone presses Play in a
// Main scene without it, it creates itself.

using System;
using ScrewClub.Core;
using ScrewClub.Services;
using ScrewClub.Services.Online;
using ScrewClub.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace ScrewClub.Game
{
    public sealed class GameRoot : MonoBehaviour
    {
        public static GameRoot I { get; private set; }

        public SaveService Save { get; private set; }
        public AudioService Audio { get; private set; }
        public HapticsService Haptics { get; private set; }
        public LevelRepository Levels { get; private set; }
        public CameraRig Camera { get; private set; }
        public Board Board { get; private set; }
        public GameController Game { get; private set; }
        public Lighting3D Lighting { get; private set; }
        public HomeWorld Home3D { get; private set; }
        public UIRoot UI { get; private set; }
        public OnlineSync Online { get; private set; }

        private bool _inLevel;
        private bool _justWon;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void AutoCreate()
        {
            if (I != null || FindAnyObjectByType<GameRoot>() != null) return;
            if (SceneManager.GetActiveScene().name != "Main") return;
            new GameObject("GameRoot").AddComponent<GameRoot>();
        }

        private void Awake()
        {
            if (I != null && I != this) { Destroy(gameObject); return; }
            I = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = TargetFps;
            QualitySettings.vSyncCount = 0;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;

            Save = new SaveService();
            Save.Load();
            Levels = new LevelRepository();
            Online = new OnlineSync(Save, transform); // BlueFeral Game Platform (offline-safe)
            Haptics = new HapticsService(Save);
            Audio = new GameObject("Audio").AddComponent<AudioService>();
            Audio.transform.SetParent(transform, false);
            Audio.Init(Save);

            Camera cam = UnityEngine.Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            cam.transform.SetParent(transform, false);
            Camera = cam.gameObject.GetComponent<CameraRig>();
            if (Camera == null) Camera = cam.gameObject.AddComponent<CameraRig>();

            var world = new GameObject("World");
            world.transform.SetParent(transform, false);
            Lighting = world.AddComponent<Lighting3D>();
            Lighting.Init();
            Quality3D.Apply(Save.Data.quality, Lighting.Sun, cam);
            Fx.Init(world.transform);
            Home3D = new GameObject("Home").AddComponent<HomeWorld>();
            Home3D.transform.SetParent(world.transform, false);
            Home3D.Build(this);
            Board = new GameObject("Board").AddComponent<Board>();
            Board.transform.SetParent(world.transform, false);
            Game = gameObject.AddComponent<GameController>();
            Game.Init(this, Board);

            EnsureEventSystem();
            UI = new GameObject("UI").AddComponent<UIRoot>();
            UI.transform.SetParent(transform, false);
            UI.Build(this);
            UI.HookOnline(Online);
        }

        private void EnsureEventSystem()
        {
            if (FindAnyObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem");
            go.transform.SetParent(transform, false);
            go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            go.AddComponent<InputSystemUIInputModule>();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        private void Start()
        {
#if UNITY_EDITOR
            // "Screw Club > Play Level..." in the editor: skip the splash and open that level directly.
            int startAt = UnityEditor.EditorPrefs.GetInt("ScrewClub.StartLevel", 0);
            if (startAt > 0)
            {
                UnityEditor.EditorPrefs.DeleteKey("ScrewClub.StartLevel");
                if (startAt <= Levels.Count) { PlayLevel(startAt); return; }
                Debug.LogWarning("Screw Club: level " + startAt + " does not exist yet (" + Levels.Count + " levels available).");
            }
#endif
            Online.Start();
            Camera.SetSkyVisible(true);
            StartCoroutine(SplashWhenSmooth());
        }

        /// <summary>The first frames after loading are long (meshes and shaders warming up). The animated logo
        /// waits for a few smooth frames, so the player sees all of it instead of its last moment.</summary>
        private System.Collections.IEnumerator SplashWhenSmooth()
        {
            float waited = 0;
            int smooth = 0;
            while (smooth < 3 && waited < 3f)
            {
                yield return null;
                float dt = Time.unscaledDeltaTime;
                waited += dt;
                smooth = dt < 0.05f ? smooth + 1 : 0;
            }
            // animated logo (about 1.5 s), then the clubhouse; a tap skips it
            bool left = false;
            Action leave = delegate { if (left) return; left = true; UI.Transition(ShowHomeNow); };
            UI.Splash.Skip = leave;
            UI.ShowSplash();
            Audio.PlayMusic("music_home");
            Tween.Delay(2.2f, delegate { leave(); }, this);
        }

        // ------------------------------------------------------------------ navigation

        private void ShowHomeNow()
        {
            if (_inLevel) { Game.End(); _inLevel = false; }
            Lighting.SetHomeLook(Home3D.Hour);
            Home3D.Show(Save.Data.clubLevel, _justWon);
            _justWon = false;
            UI.ShowHome();
            Camera.SetSkyVisible(true);
            Camera.FitHome(HomeWorld.FitMin, HomeWorld.FitMax, UI.HomeTopReservedPx, UI.HomeBottomReservedPx);
            Audio.PlayMusic("music_home");
        }

        public void GoHome()
        {
            Game.SetPaused(false);
            UI.Transition(ShowHomeNow);
        }

        /// <summary>Home's Play button: the level it shows (the next unfinished one).
        /// Level Complete's Next: the level after the one just won, so a replay goes on in order.</summary>
        public void PlayNext()
        {
            int count = Levels.Count;
            if (count == 0) { Debug.LogError("Screw Club: no levels found in Resources/Levels"); return; }
            int id = Mathf.Clamp(Save.Data.nextLevel, 1, count);
            if (_inLevel && Game.Level != null && Game.Phase == PlayPhase.Won)
            {
                id = ScrewClub.Core.Progress.NextAfterWin(Game.Level.Id, count);
                if (id == 0)
                {
                    // from the Level Complete window on the last level: go home instead
                    Game.SetPaused(false);
                    UI.Transition(delegate { ShowHomeNow(); UI.Toast("More levels are coming soon!"); });
                    return;
                }
            }
            PlayLevel(id);
        }

        public void Replay()
        {
            if (Game.Level != null) PlayLevel(Game.Level.Id);
        }

        public void PlayLevel(int id)
        {
            LevelDef L = Levels.Load(id);
            if (L == null) return;
            UI.Transition(delegate
            {
                _inLevel = true;
                Home3D.Hide();
                Lighting.SetBoardLook();
                Camera.SetSkyVisible(false);
                Game.Begin(L);
                Online.LevelStarted(L.Id);
                UI.ShowHud();
                Game.RefreshTutorial();
                Audio.PlayMusic("music_game");
            });
        }

        public void OnLevelWon(LevelResult res)
        {
            Save.RecordWin(res.Level.Id, res.Stars, res.Moves, res.Coins, res.Wood, Levels.Count);
            _justWon = true;
            Online.LevelWon(res.Level.Id, res.Stars, res.Moves, res.Level.Challenge);
            UI.ShowLevelComplete(res);
        }

        /// <summary>Graphics quality from Settings or the developer panel: 0 = Low, 1 = High. Rebuilds the current view.</summary>
        public void SetQuality(int q)
        {
            Save.Data.quality = q;
            Save.MarkDirty();
            Save.Flush();
            Quality3D.Apply(q, Lighting.Sun, Camera.Cam);
            // the board keeps its current meshes; the new detail applies from the next level
        }

        /// <summary>Spends logs on the next clubhouse upgrade. Returns false if there are not enough logs.</summary>
        public bool BuildNextUpgrade()
        {
            int next = Save.Data.clubLevel;
            if (next >= ScrewClub.Geo.ClubUpgrades.Count) return false;
            int cost = ScrewClub.Geo.ClubUpgrades.Costs[next];
            if (Save.Data.wood < cost) return false;
            Save.Data.wood -= cost;
            Save.Data.clubLevel = next + 1;
            Save.MarkDirty();
            Save.Flush();
            Home3D.SetClubLevel(Save.Data.clubLevel, true);
            Audio.Play("sfx_win", 0.7f);
            Haptics.Play(Haptic.Medium);
            return true;
        }

        public void QuitApp()
        {
            Save.Flush();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ------------------------------------------------------------------ device events

        // automatic quality check: only when the player has not chosen a quality themselves
        private bool _qualityChecked;
        private float _qualityWarm, _qualityTime;
        private int _qualityFrames;
        public const int TargetFps = 60, PausedFps = 30;
        public const float SmoothFps = 45f;

        /// <summary>If High was picked automatically but the phone cannot keep it smooth, switch to Low once
        /// (saved, and the player is told; Settings can turn High back on).</summary>
        private void CheckAutoQuality()
        {
            if (_qualityChecked) return;
            if (Save.Data.quality >= 0 || !Quality3D.High) { _qualityChecked = true; return; }
            bool steady = (UI.Home.Visible || (_inLevel && Game.Phase == PlayPhase.Playing)) && !UI.InTransition && !UI.AnyPopupOpen;
            if (!steady) { _qualityWarm = _qualityTime = 0; _qualityFrames = 0; return; }
            float dt = Time.unscaledDeltaTime;
            _qualityWarm += dt;
            if (_qualityWarm < 2f) return; // let the scene settle first
            _qualityTime += dt;
            _qualityFrames++;
            if (_qualityTime < 6f) return;
            _qualityChecked = true;
            float fps = _qualityFrames / _qualityTime;
            if (fps >= SmoothFps) return;
            Debug.Log("Screw Club: High quality ran at " + fps.ToString("0") + " FPS, switching to Low.");
            SetQuality(0);
            UI.Toast("Graphics set to Low for smoother play");
        }

        private void Update()
        {
            CheckAutoQuality();
            if (BackPressed() && !UI.InTransition)
            {
                if (UI.HandleBack()) return;
                if (_inLevel && Game.Phase == PlayPhase.Playing) UI.OpenPause();
                else if (UI.Home.Visible) UI.ShowQuit();
            }
        }

        private static bool BackPressed()
        {
#if ENABLE_INPUT_SYSTEM
            // Android's back button arrives as the Escape key.
            return Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Escape);
#endif
        }

        private void OnApplicationPause(bool paused)
        {
            if (!paused) { if (Online != null) Online.AppForeground(); return; }
            if (Game != null) Game.OnAppBackground();
            if (Save != null) Save.Flush();
            if (Online != null) Online.AppBackground();
        }

        private void OnApplicationFocus(bool focus)
        {
            if (!focus && Save != null) Save.Flush();
        }

        private void OnApplicationQuit()
        {
            if (Save != null) Save.Flush();
            Quality3D.Restore();
        }
    }
}
