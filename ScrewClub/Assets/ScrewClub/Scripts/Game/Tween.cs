// Screw Club - tiny animation helper (no paid tween plugin needed).
// Tween.Run(duration, t => ..., Ease.OutBack, onDone) calls the step with an eased 0..1 value every frame.

using System;
using System.Collections.Generic;
using UnityEngine;

namespace ScrewClub.Game
{
    public enum Ease { Linear, InQuad, OutQuad, InOutQuad, OutCubic, InCubic, OutBack, InBack, OutElastic, OutBounce, InOutSine }

    public sealed class TweenHandle
    {
        internal bool Killed;
        internal bool Done;
        public bool IsRunning { get { return !Killed && !Done; } }
        public void Kill() { Killed = true; }
    }

    public sealed class Tween : MonoBehaviour
    {
        private sealed class Entry
        {
            public float Time, Duration, Delay;
            public Action<float> Step;
            public Action OnDone;
            public Ease Ease;
            public bool Unscaled;
            public TweenHandle Handle;
            public UnityEngine.Object Owner;
            public bool HasOwner;
        }

        /// <summary>Longest time one frame may advance a tween (seconds).</summary>
        public const float MaxStep = 0.1f;

        private static Tween _instance;
        private readonly List<Entry> _active = new List<Entry>();
        private readonly List<Entry> _pending = new List<Entry>();

        private static Tween Instance
        {
            get
            {
                if (_instance == null)
                {
                    var go = new GameObject("Tween");
                    DontDestroyOnLoad(go);
                    _instance = go.AddComponent<Tween>();
                }
                return _instance;
            }
        }

        /// <param name="owner">If this object is destroyed the tween stops quietly.</param>
        /// <param name="unscaled">Keep running while the game is paused (for menus).</param>
        public static TweenHandle Run(float duration, Action<float> step, Ease ease = Ease.OutQuad, Action onDone = null,
            UnityEngine.Object owner = null, bool unscaled = true, float delay = 0f)
        {
            var e = new Entry();
            e.Duration = Mathf.Max(0.0001f, duration);
            e.Step = step;
            e.OnDone = onDone;
            e.Ease = ease;
            e.Unscaled = unscaled;
            e.Delay = delay;
            e.Owner = owner;
            e.HasOwner = owner != null;
            e.Handle = new TweenHandle();
            Instance._pending.Add(e);
            return e.Handle;
        }

        public static TweenHandle Delay(float seconds, Action action, UnityEngine.Object owner = null, bool unscaled = true)
        {
            return Run(seconds, null, Ease.Linear, action, owner, unscaled);
        }

        private void Update()
        {
            if (_pending.Count > 0) { _active.AddRange(_pending); _pending.Clear(); }
            for (int i = 0; i < _active.Count; i++)
            {
                Entry e = _active[i];
                if (e.Handle.Killed || (e.HasOwner && e.Owner == null)) { e.Handle.Done = true; _active.RemoveAt(i--); continue; }
                // a long frame (loading, shader warm-up) slows an animation down instead of skipping it
                float dt = Mathf.Min(e.Unscaled ? UnityEngine.Time.unscaledDeltaTime : UnityEngine.Time.deltaTime, MaxStep);
                if (e.Delay > 0) { e.Delay -= dt; continue; }
                e.Time += dt;
                float p = Mathf.Clamp01(e.Time / e.Duration);
                try
                {
                    if (e.Step != null) e.Step(Evaluate(e.Ease, p));
                    if (p >= 1f)
                    {
                        e.Handle.Done = true;
                        _active.RemoveAt(i--);
                        if (e.OnDone != null) e.OnDone();
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogException(ex);
                    e.Handle.Done = true;
                    int idx = _active.IndexOf(e);
                    if (idx >= 0)
                    {
                        _active.RemoveAt(idx);
                        if (idx <= i) i--;
                    }
                }
            }
        }

        public static float Evaluate(Ease ease, float t)
        {
            switch (ease)
            {
                case Ease.Linear: return t;
                case Ease.InQuad: return t * t;
                case Ease.OutQuad: return 1 - (1 - t) * (1 - t);
                case Ease.InOutQuad: return t < 0.5f ? 2 * t * t : 1 - Mathf.Pow(-2 * t + 2, 2) / 2;
                case Ease.OutCubic: return 1 - Mathf.Pow(1 - t, 3);
                case Ease.InCubic: return t * t * t;
                case Ease.OutBack: { const float c1 = 1.70158f, c3 = c1 + 1; return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2); }
                case Ease.InBack: { const float c1 = 1.70158f, c3 = c1 + 1; return c3 * t * t * t - c1 * t * t; }
                case Ease.OutElastic:
                    if (t <= 0) return 0;
                    if (t >= 1) return 1;
                    return Mathf.Pow(2, -10 * t) * Mathf.Sin((t * 10 - 0.75f) * (2 * Mathf.PI / 3)) + 1;
                case Ease.OutBounce:
                    {
                        const float n1 = 7.5625f, d1 = 2.75f;
                        if (t < 1 / d1) return n1 * t * t;
                        if (t < 2 / d1) { t -= 1.5f / d1; return n1 * t * t + 0.75f; }
                        if (t < 2.5f / d1) { t -= 2.25f / d1; return n1 * t * t + 0.9375f; }
                        t -= 2.625f / d1; return n1 * t * t + 0.984375f;
                    }
                case Ease.InOutSine: return -(Mathf.Cos(Mathf.PI * t) - 1) / 2;
            }
            return t;
        }
    }
}
