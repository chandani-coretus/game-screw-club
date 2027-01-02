// Screw Club - runs one level: taps, moves, animations, tutorial hand and swing guide, stuck check, win.
// Every 10th level is a hard level: a harder puzzle with bigger rewards, no timer (Phase 2, new brief).
// Phase 4: locked screws (their key lies on a plank), rusty screws (tap once to loosen, one move) and chained planks.
// The rules themselves live in ScrewClub.Core (plain C#); this class only connects them to the screen.

using System.Collections.Generic;
using System.Threading;
using ScrewClub.Core;
using ScrewClub.Geo;
using ScrewClub.Services;
using UnityEngine;

namespace ScrewClub.Game
{
    public enum PlayPhase { None, Playing, Won }

    /// <summary>Boosters that wait for a tap on the board: the Hammer (a plank) and Remove Screw (a screw).</summary>
    public enum BoosterAim { None, Hammer, RemoveScrew }

    public sealed class LevelResult
    {
        public LevelDef Level;
        public int Moves;
        public int Stars;
        public int Coins;
        public int Wood;
        public bool FirstClear;
        public int PreviousStars;    // best stars on this level before this win
        public int Streak;           // new levels won in a row, this one included (0 on a replay)
        public int StreakBonus;      // coins for the streak, already included in Coins
    }

    public sealed class GameController : MonoBehaviour
    {
        public LevelDef Level { get; private set; }
        public PuzzleState State { get; private set; }
        public PlayPhase Phase { get; private set; }
        public bool Paused { get; private set; }
        public int Moves { get { return State != null ? State.Moves : 0; } }
        public bool TutorialActive { get { return Level != null && Level.Tutorial && Level.Solution != null && _tutorialStep < Level.Solution.Path.Count; } }

        private GameRoot R;
        private Board _board;
        private int _selected = -1;
        private float _inputLockUntil;
        private int _combo;
        private int _tutorialStep;
        private int _fallsPending;
        private bool _winPending;
        private readonly List<PuzzleState> _history = new List<PuzzleState>();
        private System.Action _undoWhenSettled;

        // boosters (Phase 3)
        public BoosterAim Aim { get; private set; }
        public bool UsedUndo { get; private set; }            // for the "win without Undo" mission
        public event System.Action AimChanged;
        private System.Action _aimDone;
        private int[] _hintMove;                              // [fromHole, toHole] while a hint is shown ([h, h]: loosen)
        private float _tipUntil;                              // Phase 4: the level's tip shows until then
        private bool _lockToastShown;
        private bool _hintSearching;
        private int _hintToken;
        private int[] _hintAnswer;
        private bool _hintAnswered;
        private System.Action<bool> _hintDone;
        private bool _hintRanOut;
        /// <summary>The last Hint search stopped at its size limit (a win may still exist), not "no win left".</summary>
        public bool HintRanOut { get; private set; }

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
            UsedUndo = false;
            ClearBoosterState();
            _lockToastShown = false;
            _tipUntil = string.IsNullOrEmpty(level.Tip) ? 0 : Time.unscaledTime + 6f;
            lock (_stuckLock) { _stuckToken++; _stuckAnswerToken = -1; }
            _board.Build(State);
            R.Camera.Fit(_board.Frame, R.UI.TopReservedPx, R.UI.BottomReservedPx);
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
            var sp = new System.Text.StringBuilder();
            for (int i = 0; i < Level.Screws.Length; i++)
                if (Level.Screws[i].Kind != "normal") sp.Append(' ').Append(Level.Screws[i].Kind).Append('@').Append(Level.Screws[i].Hole);
            foreach (int[] c in Level.Chains) sp.Append(" chain ").Append(c[0]).Append('-').Append(c[1]);
            if (sp.Length > 0) Debug.Log("Screw Club test: level " + Level.Id + " specials" + sp);
            if (_board.Screws != null && _board.Screws.Length > 0 && _board.Screws[0] != null)
                Debug.Log("Screw Club test: screw look " + _board.Screws[0].DescribeLook());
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
        }

        public void Restart()
        {
            if (Level == null) return;
            EndStreakIfUnfinished();
            Begin(Level);
        }

        /// <summary>
        /// Win streak: restarting or leaving a level the player has not won yet ends it (Scoring.StreakBonus).
        /// Replays of levels already won never touch the streak. Called before a restart and when leaving a level.
        /// </summary>
        public void EndStreakIfUnfinished()
        {
            if (Level == null || Phase != PlayPhase.Playing) return;
            var d = R.Save.Data;
            if (d.stars[Level.Id - 1] > 0 || d.winStreak == 0) return;
            d.winStreak = 0;
            R.Save.MarkDirty();
            R.Save.Flush(); // at once: otherwise a force-close before the next save would bring the streak back (test r19)
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: win streak ended on level " + Level.Id);
        }

        public void End()
        {
            ClearBoosterState();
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
            if (_hintSearching) return;           // the Hint is thinking about this position: keep it still
            Vector2 w = R.Camera.ScreenToWorld(screenPos);
            if (Aim != BoosterAim.None) { AimTap(w); return; }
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
            if (State.OnBoard(screw) && State.IsLocked(screw)) { LockedTap(screw); return; }
            if (State.CanLoosen(screw)) { DoLoosen(screw); return; }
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

        // ------------------------------------------------------------------ Phase 4: locks and rust

        private void LockedTap(int screw)
        {
            _board.Screws[screw].RattleLock();
            R.Audio.Play("sfx_tap_blocked", 0.8f, 1.15f);
            R.Haptics.Play(Haptic.Light);
            if (!_lockToastShown) { _lockToastShown = true; R.UI.Toast("Locked! Drop the plank with the key to open it"); }
            Transform key = _board.KeyOn(Level.Screws[screw].KeyPlank);
            if (key != null) Fx.Sparks(key.position, 6);   // a glint on the key shows where it is
        }

        /// <summary>First tap on a rusty screw: it is loosened where it is. That counts as a move (and can be undone).</summary>
        private void DoLoosen(int screw)
        {
            PuzzleState before = State.Clone();
            MoveResult r = State.Loosen(screw);
            if (r == null) return;
            _history.Add(before);
            if (_history.Count > 50) _history.RemoveAt(0);
            _hintMove = null;
            _inputLockUntil = Time.unscaledTime + 0.35f;
            ScrewView v = _board.Screws[screw];
            R.Audio.Play("sfx_creak", 0.9f, 1.25f);
            R.Haptics.Play(Haptic.Medium);
            Vector3 at = v.transform.position;
            Fx.Dust(at, 10, 0.25f);   // rust flakes
            v.Loosen(delegate
            {
                if (State == null) return;
                R.Audio.Play("sfx_screw_out", 0.6f, 1.2f);
                Fx.Sparks(v.transform.position, 6);
            });
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: loosen screw " + screw + " in hole " + r.FromHole + " level " + Level.Id + " moves " + State.Moves);
            UpdateTutorial();
            QueueStuckCheck();
        }

        /// <summary>The key's plank fell: the key flies from it to its padlock, which then drops open.</summary>
        private void FlyKeys(MoveResult r)
        {
            foreach (int sc in r.Unlocked)
            {
                int screw = sc;
                ScrewView sv = _board.Screws[screw];
                Transform key = _board.KeyOn(Level.Screws[screw].KeyPlank);
                Vector3 from = key != null ? key.position : sv.PadlockWorld + new Vector3(0, 1f, -0.5f);
                Quaternion rot = key != null ? key.rotation : Quaternion.identity;
                if (key != null) _board.Planks[Level.Screws[screw].KeyPlank].HideKey();
                Transform fly = null;
                if (key != null)
                {
                    fly = Object.Instantiate(key.gameObject, _board.transform).transform;
                    fly.gameObject.SetActive(true);
                    fly.position = from;
                    fly.rotation = rot;
                }
                R.Audio.Play("sfx_combo", 0.55f, 1.4f);
                Transform f = fly;
                Tween.Run(0.5f, delegate (float t)
                {
                    if (f == null || sv == null) return;
                    Vector3 to = sv.PadlockWorld;
                    Vector3 p = Vector3.Lerp(from, to, t) + new Vector3(0, 0, -0.9f * Mathf.Sin(t * Mathf.PI)); // arcs towards the camera
                    f.position = p;
                    f.rotation = rot * Quaternion.Euler(0, 0, 540f * t);
                    f.localScale = Vector3.one * (1 + 0.5f * Mathf.Sin(t * Mathf.PI));
                }, Ease.InOutQuad, delegate
                {
                    if (f != null) Destroy(f.gameObject);
                    if (sv == null) return;
                    sv.Unlock();
                    Fx.Sparks(sv.transform.position, 14);
                    R.Audio.Play("sfx_screw_out", 0.9f, 1.35f);
                    R.Haptics.Play(Haptic.Light);
                    if (Debug.isDebugBuild) Debug.Log("Screw Club test: unlocked screw " + screw + " level " + Level.Id);
                }, this, false);
            }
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
            _hintMove = null;
            R.Audio.Play("sfx_whoosh", 0.45f, Random.Range(0.95f, 1.1f));
            ScrewView v = _board.Screws[screw];
            Vector2 target = ViewUtil.V(State.Holes[hole]);
            UpdateTutorial();
            v.MoveTo(target, _board.SeatZ(hole), delegate { OnScrewSeated(r, v); });
        }

        private void OnScrewSeated(MoveResult r, ScrewView v)
        {
            if (State == null) return;
            R.Audio.Play("sfx_screw_in", 1f, Random.Range(0.95f, 1.06f));
            R.Audio.Play("sfx_spark", 0.35f);
            R.Haptics.Play(Haptic.Medium);
            Fx.Sparks(v.transform.position, 12);
            Fx.Dust(v.transform.position, 5, 0.12f);
            React(r, v.transform.position);
        }

        /// <summary>Planks swing and fall as the rules decided (after a move or a booster); then the win or stuck check.</summary>
        private void React(MoveResult r, Vector3 at)
        {
            if (r.Unlocked.Count > 0) FlyKeys(r);
            if (r.Swings.Count > 0) R.Audio.Play("sfx_creak", 0.7f, Random.Range(0.9f, 1.1f));
            foreach (PlankSwing sw in r.Swings)
            {
                PlankSwing s = sw;
                PlankView pv = _board.Planks[s.Plank];
                if (Level.Tutorial) ShowSwingGuide(s);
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
                if (_combo >= 2 || r.Falls.Count >= 2) R.UI.ShowCombo(_combo, at);
                if (R.Wallet != null) { R.Wallet.Track(MissionKind.DropPlanks, r.Falls.Count); R.Wallet.Track(MissionKind.Combo, _combo); }
            }
            else _combo = 0;

            if (!r.Won) QueueStuckCheck();
        }

        private void WinSoon()
        {
            if (Phase != PlayPhase.Playing) return;
            Phase = PlayPhase.Won;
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
                res.Stars = Scoring.StarsForMoves(Level, State.Moves);
                res.PreviousStars = R.Save.Data.stars[Level.Id - 1];
                res.FirstClear = R.Save.Data.stars[Level.Id - 1] == 0;
                res.Coins = Scoring.CoinsFor(Level, res.Stars, res.FirstClear);
                res.Wood = Scoring.WoodFor(Level, res.Stars, res.FirstClear);
                R.OnLevelWon(res);
            }, this, false);
        }

        // ------------------------------------------------------------------ boosters

        public bool CanUndo { get { return HasMoveToUndo && !Paused && !_hintSearching && !AnythingMoving(); } }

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
            UsedUndo = true;
            _hintMove = null;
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

        // ------------------------------------------------------------------ boosters: Hint, Extra Hole, Hammer, Remove Screw (Phase 3)

        /// <summary>Boosters can be used now: a level is running, nothing is moving and no other booster is waiting.</summary>
        public bool CanUseBooster
        {
            get { return Phase == PlayPhase.Playing && !Paused && State != null && !TutorialActive && _undoWhenSettled == null && !_hintSearching && !AnythingMoving(); }
        }

        private void ClearBoosterState()
        {
            bool aimed = Aim != BoosterAim.None;
            Aim = BoosterAim.None;
            _aimDone = null;
            _hintMove = null;
            _hintSearching = false;
            _hintDone = null;
            _hintToken++;
            if (aimed && AimChanged != null) AimChanged();
        }

        private void PushHistory()
        {
            _history.Add(State.Clone());
            if (_history.Count > 50) _history.RemoveAt(0);
        }

        /// <summary>
        /// Hint: finds the next move of a shortest winning solution from here (in the background) and points at it with the
        /// hand: first the screw, then the hole. 'done(true)' when a hint is shown (the booster is then used up), false when no
        /// win is left from this position.
        /// </summary>
        public void RequestHint(System.Action<bool> done)
        {
            if (!CanUseBooster) { done(false); return; }
            if (_selected >= 0) Deselect(false);
            _hintSearching = true;
            _hintAnswered = false;
            _hintDone = done;
            int token = ++_hintToken;
            // Still on the level's saved best solution (at the start, or after following it)? Then its next move is a
            // shortest way on: no search needed. This makes a Hint instant on big levels (Phase 3 test: ~7 s on level 30).
            int[] saved = SavedSolutionNext(State);
            if (saved != null)
            {
                lock (_stuckLock) { _hintAnswer = saved; _hintRanOut = false; _hintAnswered = true; }
                return;
            }
            PuzzleState copy = State.Clone();
            ThreadPool.QueueUserWorkItem(delegate
            {
                int[] m = null;
                bool ranOut = false;
                try
                {
                    // the shortest line if it is found quickly; on big levels any winning line (depth first, cheap)
                    SolveResult r = Solver.Solve(copy, 40000, false);
                    if (r.Solvable && r.Path.Count > 0) m = r.Path[0];
                    else if (r.HitLimit)
                    {
                        m = Solver.FirstMoveOfAnyWin(copy, 250000);
                        ranOut = m == null; // unsure: the stuck check says separately when no win is left
                    }
                }
                catch (System.Exception) { m = null; ranOut = true; }
                lock (_stuckLock) { if (token == _hintToken) { _hintAnswer = m; _hintRanOut = ranOut; _hintAnswered = true; } }
            });
        }

        /// <summary>
        /// If this position is one the level's saved shortest solution passes through, the solution's next move; else null.
        /// Only positions with the original holes (no Extra Hole) and no removed screws can match.
        /// </summary>
        private int[] SavedSolutionNext(PuzzleState now)
        {
            if (Level.Solution == null || Level.Solution.Path == null || Level.Solution.Path.Count == 0) return null;
            if (now.Holes.Length != Level.Holes.Length) return null;
            string key = now.Key();
            PuzzleState s = PuzzleState.FromLevel(Level);
            List<int[]> path = Level.Solution.Path;
            for (int k = 0; k < path.Count; k++)
            {
                if (s.Key() == key) return path[k];
                int sc = s.ScrewAt(path[k][0]);
                if (sc < 0 || s.ApplyAction(sc, path[k][1]) == null) return null;
            }
            return null;
        }

        private void FinishHint()
        {
            int[] m;
            lock (_stuckLock) { if (!_hintAnswered) return; m = _hintAnswer; HintRanOut = _hintRanOut; _hintAnswered = false; }
            _hintSearching = false;
            System.Action<bool> done = _hintDone;
            _hintDone = null;
            if (Phase != PlayPhase.Playing) return;
            _hintMove = m;
            if (m != null)
            {
                R.Audio.Play("sfx_combo", 0.5f, 1.3f);
                UpdateTutorial();
                if (Debug.isDebugBuild) Debug.Log("Screw Club test: hint level " + Level.Id + " move " + m[0] + "->" + m[1]);
            }
            if (done != null) done(m != null);
        }

        /// <summary>Extra Hole: adds one empty hole on a free spot near the planks. False if there is no free spot.</summary>
        public bool AddExtraHole()
        {
            if (!CanUseBooster) return false;
            long minX, minY, maxX, maxY;
            if (Level.Frame != null && Level.Frame.Length == 4) { minX = Level.Frame[0]; minY = Level.Frame[1]; maxX = Level.Frame[2]; maxY = Level.Frame[3]; }
            else { minX = minY = long.MaxValue; maxX = maxY = long.MinValue; State.ExpandBounds(ref minX, ref minY, ref maxX, ref maxY); }
            Pt spot;
            if (!State.FindExtraHoleSpot(minX, minY, maxX, maxY, out spot)) return false;
            if (_selected >= 0) Deselect(false);
            PushHistory();
            int hole = State.AddHole(spot);
            _hintMove = null;
            _board.Build(State);
            Vector3 at = _board.HoleWorld(hole);
            Fx.Sparks(at, 14);
            Fx.Dust(at, 10, 0.4f);
            R.Audio.Play("sfx_screw_in", 0.9f, 0.8f);
            R.Haptics.Play(Haptic.Medium);
            _board.Holes[hole].FlashBlocked();
            _inputLockUntil = Time.unscaledTime + 0.25f;
            _stuckShown = false;
            QueueStuckCheck();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: extra hole " + hole + " at " + spot.X + "," + spot.Y + " level " + Level.Id);
            return true;
        }

        /// <summary>Hammer or Remove Screw: waits for a tap on a plank or a screw. 'done' runs when it really worked.</summary>
        public void StartAim(BoosterAim aim, System.Action done)
        {
            if (!CanUseBooster) return;
            if (_selected >= 0) Deselect(false);
            Aim = aim;
            _aimDone = done;
            _hintMove = null;
            UpdateTutorial();
            if (AimChanged != null) AimChanged();
        }

        public void CancelAim()
        {
            if (Aim == BoosterAim.None) return;
            Aim = BoosterAim.None;
            _aimDone = null;
            if (AimChanged != null) AimChanged();
        }

        private void AimTap(Vector2 w)
        {
            if (AnythingMoving()) return;
            MoveResult r = null;
            Vector3 at = Vector3.zero;
            if (Aim == BoosterAim.Hammer)
            {
                int plank = _board.PlankAt(w);
                if (plank < 0) { R.UI.Toast("Tap a plank to smash it"); return; }
                PushHistory();
                at = _board.Planks[plank].transform.position;
                r = State.RemovePlank(plank);
                if (r == null) { _history.RemoveAt(_history.Count - 1); return; }
                R.Audio.Play("sfx_thud", 1f, 0.8f);
                R.Haptics.Play(Haptic.Heavy);
                R.Camera.Shake(0.16f, 0.3f);
                Vector3 hit = _board.BoardToWorld(w, PieceSizes.PlankTopZ(Level.Planks[plank].Layer) - 0.1f);
                Fx.Sparks(hit, 16);
                Fx.Dust(hit, 24, 1.2f);
                if (Debug.isDebugBuild) Debug.Log("Screw Club test: hammer plank " + plank + " level " + Level.Id);
            }
            else
            {
                int hole = _board.HoleAt(w, TapReach);
                int screw = hole >= 0 ? State.HoleScrew[hole] : -1;
                if (screw < 0) { R.UI.Toast("Tap a screw to take it off"); return; }
                PushHistory();
                ScrewView v = _board.Screws[screw];
                at = v.transform.position;
                r = State.RemoveScrew(screw);
                if (r == null) { _history.RemoveAt(_history.Count - 1); return; }
                R.Audio.Play("sfx_screw_out", 1f, 0.9f);
                R.Haptics.Play(Haptic.Medium);
                Fx.Sparks(at, 12);
                v.FlyAway();
                if (Debug.isDebugBuild) Debug.Log("Screw Club test: remove screw " + screw + " from hole " + hole + " level " + Level.Id);
            }
            System.Action done = _aimDone;
            Aim = BoosterAim.None;
            _aimDone = null;
            _hintMove = null;
            if (AimChanged != null) AimChanged();
            _board.RefreshHoleSurfaces();
            _inputLockUntil = Time.unscaledTime + 0.3f;
            _stuckShown = false;
            React(r, at);
            if (done != null) done();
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
            if (!TutorialActive && Aim != BoosterAim.None) { R.UI.Hand.Hide(); return; }   // the tray's tip says what to tap
            if (!TutorialActive && _hintMove != null && Phase == PlayPhase.Playing && Aim == BoosterAim.None)
            {
                // Hint booster: the hand points at the screw, then (once it is lifted) at the hole
                // a loosening hint ([h, h]) points at the rusty screw: one tap there loosens it
                bool liftedHinted = _selected >= 0 && State.ScrewHole[_selected] == _hintMove[0] && _hintMove[0] != _hintMove[1];
                R.UI.Hand.PointAt(_board.HoleWorld(liftedHinted ? _hintMove[1] : _hintMove[0]), 0.1f);
                return;
            }
            int[] m = TutorialMove();
            if (m == null || Phase != PlayPhase.Playing)
            {
                R.UI.Hand.Hide();
                R.UI.SetHint(Phase == PlayPhase.Playing && Time.unscaledTime < _tipUntil ? Level.Tip : null);
                return;
            }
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
                case 1: return _tutorialStep == 0 ? "Tap a screw to lift it out" : "One screw left: the plank swings. Take it out to drop it!";
                case 2: return _tutorialStep < 2 ? "Planks on top cover the holes underneath" : "Free the top plank to open the way";
                case 3: return _tutorialStep < 2 ? "One screw can hold two planks at once" : "Keep going - drop every plank!";
                default: return "Drop every plank to win";
            }
        }

        // ------------------------------------------------------------------ swing guide (tutorial levels)

        /// <summary>
        /// Tutorial levels only: a dotted arc with an arrow shows the path of the plank's far end as it swings on its last
        /// screw, and a ring marks that screw, so the new player sees why the plank moved (Phase 2 plan: "swing guide").
        /// </summary>
        private void ShowSwingGuide(PlankSwing s)
        {
            if (Mathf.Abs(s.Delta) < 8) return; // a tiny settle is not worth a guide
            PlankState ps = State.Planks[s.Plank];
            Vector2 pivot = ViewUtil.V(s.Pivot);
            // far end of the plank after the swing, turned back to where the swing starts
            Vector2 farEnd = pivot;
            float best = -1;
            foreach (Seg seg in ps.WorldSegs)
            {
                foreach (Pt q in new[] { seg.A, seg.B })
                {
                    Vector2 v = ViewUtil.V(q);
                    float d = (v - pivot).sqrMagnitude;
                    if (d > best) { best = d; farEnd = v; }
                }
            }
            Vector2 start = pivot + ViewUtil.Rotate(farEnd - pivot, -s.Delta);
            float z = PieceSizes.PlankTopZ(Level.Planks[s.Plank].Layer) - 0.05f;
            var points = new List<Vector3>();
            const int steps = 10;
            for (int k = 0; k <= steps; k++)
            {
                Vector2 p = pivot + ViewUtil.Rotate(start - pivot, s.Delta * k / (float)steps);
                points.Add(_board.BoardToWorld(p, z));
            }
            float swingTime = Mathf.Clamp(0.22f + Mathf.Abs(s.Delta) * 0.0045f, 0.28f, 0.9f); // same as PlankView.AnimateSwing
            R.UI.ShowSwingGuide(points, _board.BoardToWorld(pivot, z), swingTime);
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: swing guide level " + Level.Id + " plank " + s.Plank + " " + s.Delta + " deg");
        }

        // ------------------------------------------------------------------ every frame

        private void Update()
        {
            if (Phase != PlayPhase.Playing || State == null) return;

            if (_hintSearching) FinishHint();
            if (_tipUntil > 0 && Time.unscaledTime >= _tipUntil) { _tipUntil = 0; UpdateTutorial(); }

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

        /// <summary>App went to the background: pause a running level.</summary>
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
