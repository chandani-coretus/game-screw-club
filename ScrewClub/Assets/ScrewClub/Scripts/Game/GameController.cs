// Screw Club - runs one level: taps, moves, animations, tutorial hand, Challenge timer, stuck check, win.
// The rules themselves live in ScrewClub.Core (plain C#); this class only connects them to the screen.

using System.Collections.Generic;
using System.Threading;
using ScrewClub.Core;
using ScrewClub.Services;
using UnityEngine;

namespace ScrewClub.Game
{
    public enum PlayPhase { None, Playing, Won, TimeUp }

    public sealed class LevelResult
    {
        public LevelDef Level;
        public int Moves;
        public int Stars;
        public int Coins;
        public int Wood;
        public bool FirstClear;
        public int PreviousStars;    // best stars on this level before this win
        public float TimeLeft;
    }

    public sealed class GameController : MonoBehaviour
    {
        public LevelDef Level { get; private set; }
        public PuzzleState State { get; private set; }
        public PlayPhase Phase { get; private set; }
        public bool Paused { get; private set; }
        public float TimeLeft { get; private set; }
        public int Moves { get { return State != null ? State.Moves : 0; } }
        public bool TutorialActive { get { return Level != null && Level.Tutorial && Level.Solution != null && _tutorialStep < Level.Solution.Path.Count; } }

        private GameRoot R;
        private Board _board;
        private int _selected = -1;
        private float _inputLockUntil;
        private int _combo;
        private int _tutorialStep;
        private bool _timerRunning;
        private int _lastTick;
        private int _fallsPending;
        private bool _winPending;
        private readonly List<PuzzleState> _history = new List<PuzzleState>();
        private System.Action _undoWhenSettled;

        // background stuck check
        private readonly object _stuckLock = new object();
        private int _stuckToken;
        private int _stuckAnswerToken = -1;
        private bool _stuckAnswerCanWin = true;
        private bool _stuckShown;

        public const float TapReach = 0.62f;
        private const int StuckSearchLimit = 150000;

        public void Init(GameRoot root, Board board)
        {
            R = root;
            _board = board;
        }

        // ------------------------------------------------------------------ level flow

        public void Begin(LevelDef level)
        {
            Level = level;
            State = PuzzleState.FromLevel(level);
            Phase = PlayPhase.Playing;
            Paused = false;
            Time.timeScale = 1;
            Application.targetFrameRate = GameRoot.TargetFps;
            _selected = -1;
            _combo = 0;
            _tutorialStep = 0;
            _fallsPending = 0;
            _winPending = false;
            _stuckShown = false;
            _undoWhenSettled = null;
            _history.Clear();
            lock (_stuckLock) { _stuckToken++; _stuckAnswerToken = -1; }
            _board.Build(State);
            R.Camera.Fit(_board.Frame, R.UI.TopReservedPx, R.UI.BottomReservedPx);
            TimeLeft = level.Challenge ? Mathf.Max(10, level.TimeLimitSeconds) : 0;
            _timerRunning = false;
            _lastTick = -1;
            _inputLockUntil = Time.unscaledTime + 0.35f;
            PlayIntro();
            UpdateTutorial();
            if (Debug.isDebugBuild) LogHoleScreenPositions();
        }

        /// <summary>Development builds only: where each hole is on the screen (top-left origin, pixels), so a
        /// device test script can play the level with real taps (adb input tap).</summary>
        private void LogHoleScreenPositions()
        {
            var sb = new System.Text.StringBuilder("Screw Club test: level ");
            sb.Append(Level.Id).Append(" screen ").Append(Screen.width).Append('x').Append(Screen.height).Append(" holes");
            for (int i = 0; i < Level.Holes.Length; i++)
            {
                Vector2 p = R.Camera.WorldToScreen(_board.HoleWorld(i));
                sb.Append(' ').Append(i).Append(':').Append(Mathf.RoundToInt(p.x)).Append(',').Append(Mathf.RoundToInt(Screen.height - p.y));
            }
            Debug.Log(sb.ToString());
        }

        private void PlayIntro()
        {
            // planks and screws drop in gently
            for (int i = 0; i < _board.Planks.Length; i++) _board.Planks[i].Intro(0.04f * i);
            for (int i = 0; i < _board.Screws.Length; i++)
            {
                Transform t = _board.Screws[i].transform;
                t.localScale = Vector3.zero;
                Tween.Run(0.3f, delegate (float k) { t.localScale = Vector3.one * k; }, Ease.OutBack, null, t, false, 0.18f + 0.03f * i);
            }
            if (Level.Challenge)
                Tween.Delay(0.6f, delegate { if (Phase == PlayPhase.Playing) _timerRunning = true; }, this, false);
        }

        public void Restart()
        {
            if (Level != null) Begin(Level);
        }

        public void End()
        {
            Phase = PlayPhase.None;
            Level = null;
            State = null;
            _undoWhenSettled = null;
            Paused = false;
            Time.timeScale = 1;
            Application.targetFrameRate = GameRoot.TargetFps;
            _board.Clear();
            if (R.UI.Hand != null) R.UI.Hand.Hide();
        }

        public void SetPaused(bool on)
        {
            Paused = on;
            Time.timeScale = on ? 0 : 1;
            // nothing moves while paused: 30 FPS saves battery (round 2 test: ~0.8 CPU cores at 60 FPS)
            Application.targetFrameRate = on ? GameRoot.PausedFps : GameRoot.TargetFps;
        }

        // ------------------------------------------------------------------ taps

        public void OnBoardTap(Vector2 screenPos)
        {
            if (Phase != PlayPhase.Playing || Paused || State == null) return;
            if (Time.unscaledTime < _inputLockUntil) return;
            if (_undoWhenSettled != null) return; // the board is about to go back one move
            Vector2 w = R.Camera.ScreenToWorld(screenPos);
            int hole = _board.HoleAt(w, TapReach);
            if (hole < 0)
            {
                if (_selected >= 0) Deselect(true);
                return;
            }
            int screw = State.HoleScrew[hole];
            if (screw >= 0) TapScrew(screw);
            else TapEmptyHole(hole);
        }

        private void TapScrew(int screw)
        {
            if (TutorialActive && !TutorialAllowsScrew(screw)) { R.UI.Hand.Nudge(); return; }
            if (_selected == screw) { Deselect(true); return; }
            if (_selected >= 0) Deselect(false);
            if (!State.CanLift(screw)) return;
            _selected = screw;
            ScrewView v = _board.Screws[screw];
            v.Lift();
            R.Audio.Play("sfx_screw_out", 0.9f, Random.Range(0.95f, 1.08f));
            R.Haptics.Play(Haptic.Light);
            Fx.Sparks(v.transform.position, 5);
            _board.RefreshHoleSurfaces();
            _board.ShowSelected(State.ScrewHole[screw]);
            // The glowing free holes are a teaching aid for the tutorial levels (1-3), whose hints say "tap the glowing
            // hole". From level 4 on a lifted screw gives no hint: the player works out where it can go.
            if (Level.Tutorial) _board.ShowUsable(State.UsableHoles());
            UpdateTutorial();
        }

        private void TapEmptyHole(int hole)
        {
            if (_selected < 0)
            {
                if (!State.IsHoleUsable(hole)) Blocked(hole);
                return;
            }
            if (TutorialActive && !TutorialAllowsHole(hole)) { R.UI.Hand.Nudge(); return; }
            if (State.IsLegalMove(_selected, hole)) DoMove(_selected, hole);
            else Blocked(hole);
        }

        private void Blocked(int hole)
        {
            _board.RefreshHoleSurfaces();
            _board.Holes[hole].FlashBlocked();
            Pt p = State.Holes[hole];
            for (int i = 0; i < State.Planks.Length; i++)
                if (!State.Planks[i].Fallen && State.PlankNear(i, p, Rules.BlockRadius) && !State.PlankHasHoleAt(i, p))
                    _board.Planks[i].Wiggle();
            R.Audio.Play("sfx_tap_blocked", 0.8f);
            R.Haptics.Play(Haptic.Medium);
        }

        private void Deselect(bool sound)
        {
            if (_selected < 0) return;
            _board.Screws[_selected].Lower();
            if (sound) R.Audio.Play("sfx_screw_in", 0.6f, 1.1f);
            _selected = -1;
            _board.ShowUsable(null);
            _board.ShowSelected(-1);
            UpdateTutorial();
        }

        // ------------------------------------------------------------------ a move

        private void DoMove(int screw, int hole)
        {
            PuzzleState before = State.Clone();
            MoveResult r = State.ApplyMove(screw, hole);
            if (r == null) return;
            _history.Add(before);
            if (_history.Count > 50) _history.RemoveAt(0);
            _selected = -1;
            _board.ShowUsable(null);
            _board.ShowSelected(-1);
            _inputLockUntil = Time.unscaledTime + 0.42f;
            if (TutorialActive) _tutorialStep++;
            R.Audio.Play("sfx_whoosh", 0.45f, Random.Range(0.95f, 1.1f));
            ScrewView v = _board.Screws[screw];
            Vector2 target = ViewUtil.V(State.Holes[hole]);
            UpdateTutorial();
            v.MoveTo(target, _board.SeatZ(hole), delegate { OnScrewSeated(r, v); });
            if (r.Won) _timerRunning = false; // the clock stops the moment the last plank is free
        }

        private void OnScrewSeated(MoveResult r, ScrewView v)
        {
            if (State == null) return;
            R.Audio.Play("sfx_screw_in", 1f, Random.Range(0.95f, 1.06f));
            R.Audio.Play("sfx_spark", 0.35f);
            R.Haptics.Play(Haptic.Medium);
            Fx.Sparks(v.transform.position, 12);
            Fx.Dust(v.transform.position, 5, 0.12f);

            if (r.Swings.Count > 0) R.Audio.Play("sfx_creak", 0.7f, Random.Range(0.9f, 1.1f));
            foreach (PlankSwing sw in r.Swings)
            {
                PlankSwing s = sw;
                PlankView pv = _board.Planks[s.Plank];
                pv.AnimateSwing(s, State.Planks[s.Plank], delegate
                {
                    if (s.HitSomething)
                    {
                        R.Audio.Play("sfx_thud", 0.35f, 1.3f);
                        R.Camera.Shake(0.04f, 0.15f);
                    }
                });
            }

            _fallsPending += r.Falls.Count;
            _winPending = r.Won;
            // planks land (thud, dust) as they tumble over the board's bottom rail, where the player can see it,
            // then keep falling and are removed below the screen (behind the booster tray)
            float screenBottom = R.Camera.BottomY - 0.3f;
            float rail = Mathf.Max(_board.Frame.yMin, screenBottom);
            foreach (PlankFall f in r.Falls)
            {
                _board.Planks[f.Plank].AnimateFall(rail, screenBottom, delegate (Vector2 at)
                {
                    R.Audio.Play("sfx_thud", 0.9f, Random.Range(0.9f, 1.05f));
                    R.Haptics.Play(Haptic.Medium);
                    R.Camera.Shake(0.11f, 0.25f);
                    Fx.Dust(new Vector3(at.x, at.y + 0.3f, -1f), 22, 1.4f); // bigger puff on the rail (round 2: faint)
                    _fallsPending--;
                    if (_fallsPending <= 0 && _winPending) WinSoon();
                });
            }
            if (r.Falls.Count > 0)
            {
                R.Audio.Play("sfx_whoosh", 0.6f, 0.8f);
                _combo += r.Falls.Count;
                if (_combo > R.Save.Data.bestCombo) { R.Save.Data.bestCombo = _combo; R.Save.MarkDirty(); }
                if (_combo >= 2 || r.Falls.Count >= 2) R.UI.ShowCombo(_combo, v.transform.position);
            }
            else _combo = 0;

            if (!r.Won) QueueStuckCheck();
        }

        private void WinSoon()
        {
            if (Phase != PlayPhase.Playing) return;
            Phase = PlayPhase.Won;
            _timerRunning = false;
            _undoWhenSettled = null; // the winning move stands
            if (_board.Peek != null) _board.Peek.Celebrate();
            if (R.UI.Hand != null) R.UI.Hand.Hide();
            PuzzleState wonState = State;
            Tween.Delay(0.55f, delegate
            {
                if (Level == null || State != wonState || Phase != PlayPhase.Won) return; // restarted or left meanwhile
                var res = new LevelResult();
                res.Level = Level;
                res.Moves = State.Moves;
                res.TimeLeft = TimeLeft;
                res.Stars = Level.Challenge ? Scoring.StarsForTime(TimeLeft, Level.TimeLimitSeconds) : Scoring.StarsForMoves(Level, State.Moves);
                res.PreviousStars = R.Save.Data.stars[Level.Id - 1];
                res.FirstClear = R.Save.Data.stars[Level.Id - 1] == 0;
                res.Coins = Scoring.CoinsFor(Level, res.Stars, res.FirstClear);
                res.Wood = Scoring.WoodFor(Level, res.Stars, res.FirstClear);
                R.OnLevelWon(res);
            }, this, false);
        }

        // ------------------------------------------------------------------ boosters

        public bool CanUndo { get { return HasMoveToUndo && !Paused && !AnythingMoving(); } }

        /// <summary>A move has been made that Undo can take back (perhaps once the pieces stop moving).</summary>
        public bool HasMoveToUndo { get { return Phase == PlayPhase.Playing && _history.Count > 0; } }

        /// <summary>
        /// The Undo booster. Takes back the last move now, or, if the screw is still flying or a plank still swinging
        /// or falling, as soon as everything has stopped (round 5 test: a quick Undo right after a move said
        /// "Nothing to undo yet" and was lost). 'undone' runs when the move has really been taken back.
        /// Returns false if there is no move to take back.
        /// </summary>
        public bool RequestUndo(System.Action undone)
        {
            if (!HasMoveToUndo) return false;
            if (_undoWhenSettled != null) return true; // already asked for; one tap = one Undo
            if (CanUndo)
            {
                if (Undo() && undone != null) undone();
                return true;
            }
            _undoWhenSettled = undone ?? delegate { };
            return true;
        }

        /// <summary>Takes back the last move. The board is rebuilt in the earlier position.</summary>
        public bool Undo()
        {
            if (!CanUndo) return false;
            _undoWhenSettled = null;
            if (_selected >= 0) Deselect(false);
            State = _history[_history.Count - 1];
            _history.RemoveAt(_history.Count - 1);
            _board.Build(State);
            lock (_stuckLock) { _stuckToken++; _stuckAnswerToken = -1; }
            _stuckShown = false;
            _combo = 0;
            _fallsPending = 0;
            _winPending = false;
            _inputLockUntil = Time.unscaledTime + 0.2f;
            R.Audio.Play("sfx_whoosh", 0.6f, 1.3f);
            if (TutorialActive && _tutorialStep > 0) _tutorialStep--;
            UpdateTutorial();
            return true;
        }

        // ------------------------------------------------------------------ stuck check (runs in the background)

        private void QueueStuckCheck()
        {
            PuzzleState copy = State.Clone();
            int token;
            lock (_stuckLock) { token = ++_stuckToken; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                bool canWin = true;
                try { canWin = Solver.CanStillWin(copy, StuckSearchLimit); }
                catch (System.Exception) { canWin = true; }
                lock (_stuckLock)
                {
                    if (token == _stuckToken) { _stuckAnswerToken = token; _stuckAnswerCanWin = canWin; }
                }
            });
        }

        private bool AnythingMoving()
        {
            if (_fallsPending > 0) return true;
            foreach (PlankView p in _board.Planks) if (p != null && p.Animating) return true;
            foreach (ScrewView s in _board.Screws) if (s != null && s.Busy) return true;
            return false;
        }

        // ------------------------------------------------------------------ tutorial (levels 1-3)

        private int[] TutorialMove()
        {
            return TutorialActive ? Level.Solution.Path[_tutorialStep] : null;
        }

        private bool TutorialAllowsScrew(int screw)
        {
            int[] m = TutorialMove();
            return m == null || State.ScrewHole[screw] == m[0];
        }

        private bool TutorialAllowsHole(int hole)
        {
            int[] m = TutorialMove();
            return m == null || hole == m[1];
        }

        /// <summary>Shows the tutorial hand and hint again (after the screens were switched).</summary>
        public void RefreshTutorial() { UpdateTutorial(); }

        private void UpdateTutorial()
        {
            if (R.UI.Hand == null) return;
            int[] m = TutorialMove();
            if (m == null || Phase != PlayPhase.Playing) { R.UI.Hand.Hide(); R.UI.SetHint(null); return; }
            bool lifted = _selected >= 0;
            int targetHole = lifted ? m[1] : m[0];
            R.UI.Hand.PointAt(_board.HoleWorld(targetHole), lifted ? 0.15f : 0.4f);
            R.UI.SetHint(TutorialText(lifted));
        }

        private string TutorialText(bool lifted)
        {
            if (lifted) return _tutorialStep == 0 && Level.Id == 1 ? "Now tap the glowing hole" : "Put it in a glowing hole";
            switch (Level.Id)
            {
                case 1: return _tutorialStep == 0 ? "Tap a screw to lift it out" : "A plank falls when all its screws are out";
                case 2: return _tutorialStep < 2 ? "Planks on top cover the holes underneath" : "Free the top plank to open the way";
                case 3: return _tutorialStep < 2 ? "One screw can hold two planks at once" : "Keep going - drop every plank!";
                default: return "Drop every plank to win";
            }
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (Phase != PlayPhase.Playing || State == null) return;

            if (_timerRunning && !Paused)
            {
                TimeLeft = Mathf.Max(0, TimeLeft - Time.deltaTime);
                int whole = Mathf.CeilToInt(TimeLeft);
                if (whole <= 10 && whole != _lastTick && whole > 0)
                {
                    _lastTick = whole;
                    R.Audio.Play("sfx_tick", 0.7f, whole <= 3 ? 1.25f : 1f);
                }
                if (TimeLeft <= 0) { OnTimeUp(); return; }
            }

            if (_undoWhenSettled != null && !Paused && !AnythingMoving())
            {
                System.Action undone = _undoWhenSettled;
                _undoWhenSettled = null;
                if (Undo()) undone();
            }

            if (!_stuckShown && !Paused)
            {
                bool stuck = false;
                lock (_stuckLock)
                {
                    if (_stuckAnswerToken == _stuckToken && !_stuckAnswerCanWin) stuck = true;
                }
                if (stuck && !AnythingMoving() && _selected < 0)
                {
                    _stuckShown = true;
                    if (_board.Peek != null) _board.Peek.Worry();
                    R.UI.ShowStuck();
                }
            }
        }

        private void OnTimeUp()
        {
            Phase = PlayPhase.TimeUp;
            _timerRunning = false;
            _undoWhenSettled = null;
            if (_selected >= 0) Deselect(false);
            R.Audio.Play("sfx_time_up");
            R.Haptics.Play(Haptic.Heavy);
            R.UI.ShowTimeUp();
        }

        /// <summary>App went to the background: pause a running level (and the timer).</summary>
        public void OnAppBackground()
        {
            if (Phase == PlayPhase.Playing && !Paused) R.UI.OpenPause();
        }

        /// <summary>Screws currently glowing as possible targets (for tests and future hints).</summary>
        public List<int> UsableHoles()
        {
            return State != null ? State.UsableHoles() : new List<int>();
        }
    }
}
