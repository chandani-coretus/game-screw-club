// Screw Club - what you see of holes, screws and planks.
// These classes only ANIMATE. Where things end up is always decided by the rules
// (ScrewClub.Core.PuzzleState); every animation finishes by snapping to that exact pose.

using System;
using System.Collections.Generic;
using ScrewClub.Core;
using UnityEngine;

namespace ScrewClub.Game
{
    public static class Sorting
    {
        public const int BoardShadow = -510;
        public const int Board = -500;
        public const int Hole = -400;
        public static int PlankShadow(int layer) { return layer * 100; }
        public static int Plank(int layer) { return layer * 100 + 10; }
        public static int PlankHole(int layer) { return layer * 100 + 20; }
        public const int FallingBoost = 700;
        public const int HoleGlow = 880;
        public const int ScrewShadow = 900;
        public const int ScrewThread = 905;
        public const int ScrewHead = 910;
        public const int LiftedBoost = 40;
    }

    public static class ViewUtil
    {
        public static Vector2 V(Pt p) { return new Vector2(p.X / 1000f, p.Y / 1000f); }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        public static SpriteRenderer NewSprite(Transform parent, string name, Sprite sprite, int order)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = GameAssets.SpriteMaterial;
            sr.sortingOrder = order;
            return sr;
        }
    }

    // ====================================================================== hole

    public sealed class HoleView : MonoBehaviour
    {
        public int Index;
        private SpriteRenderer _glow;
        private bool _usable;
        private float _flash;
        private Vector3 _home;
        private TweenHandle _shake;

        public static HoleView Create(Transform parent, int index, Vector2 pos)
        {
            var go = new GameObject("Hole " + index);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var v = go.AddComponent<HoleView>();
            v.Index = index;
            v._home = go.transform.localPosition;
            ViewUtil.NewSprite(go.transform, "Hole", GameAssets.Sprite("board_hole"), Sorting.Hole);
            v._glow = ViewUtil.NewSprite(go.transform, "Glow", GameAssets.Sprite("hole_glow"), Sorting.HoleGlow);
            v._glow.enabled = false;
            return v;
        }

        public void SetUsable(bool on)
        {
            _usable = on;
            if (on) _glow.enabled = true;
            else if (_flash <= 0) _glow.enabled = false;
        }

        /// <summary>Gentle shake + red flash: this hole cannot be used right now.</summary>
        public void FlashBlocked()
        {
            _flash = 0.45f;
            _glow.enabled = true;
            if (_shake != null) _shake.Kill();
            transform.localPosition = _home;
            _shake = Tween.Run(0.3f, delegate (float t)
            {
                float k = (1 - t) * 0.07f;
                transform.localPosition = _home + new Vector3(Mathf.Sin(t * Mathf.PI * 6) * k, 0, 0);
            }, Ease.Linear, delegate { transform.localPosition = _home; }, this, false);
        }

        private void Update()
        {
            if (_flash > 0)
            {
                _flash -= Time.deltaTime;
                float a = Mathf.Clamp01(_flash / 0.45f);
                _glow.color = new Color(1f, 0.35f, 0.3f, a);
                _glow.transform.localScale = Vector3.one * (1.1f + 0.2f * (1 - a));
                if (_flash <= 0 && !_usable) _glow.enabled = false;
                return;
            }
            if (_usable)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                _glow.color = new Color(0.55f, 1f, 0.45f, 0.6f + 0.35f * p);
                _glow.transform.localScale = Vector3.one * (0.95f + 0.12f * p);
            }
        }
    }

    // ====================================================================== screw

    public sealed class ScrewView : MonoBehaviour
    {
        public int Index;
        public bool Lifted { get; private set; }
        public bool Busy { get { return _anim != null && _anim.IsRunning; } }

        private Transform _head, _thread, _shadow;
        private SpriteRenderer _headSR, _threadSR, _shadowSR;
        private float _lift, _spin, _bob;
        private TweenHandle _anim;
        private const float LiftHeight = 0.38f;

        public static ScrewView Create(Transform parent, int index, Vector2 pos)
        {
            var go = new GameObject("Screw " + index);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            var v = go.AddComponent<ScrewView>();
            v.Index = index;
            v._shadowSR = ViewUtil.NewSprite(go.transform, "Shadow", GameAssets.Sprite("screw_shadow"), Sorting.ScrewShadow);
            v._threadSR = ViewUtil.NewSprite(go.transform, "Thread", GameAssets.Sprite("screw_thread"), Sorting.ScrewThread);
            v._headSR = ViewUtil.NewSprite(go.transform, "Head", GameAssets.Sprite("screw_head"), Sorting.ScrewHead);
            v._shadow = v._shadowSR.transform; v._thread = v._threadSR.transform; v._head = v._headSR.transform;
            v._spin = (index * 37) % 90; // screws are not all lined up the same way
            v.Apply();
            return v;
        }

        public Vector2 Position { get { return transform.localPosition; } }

        private void Apply()
        {
            float h = _lift * LiftHeight + (Lifted ? _bob : 0);
            _head.localPosition = new Vector3(0, h, 0);
            _head.localRotation = Quaternion.Euler(0, 0, _spin);
            _head.localScale = Vector3.one * (1 + 0.12f * _lift);
            bool showThread = h > 0.02f;
            _threadSR.enabled = showThread;
            if (showThread)
            {
                _thread.localPosition = new Vector3(0, h * 0.5f, 0);
                _thread.localScale = new Vector3(0.9f, (h + 0.08f) / 0.64f, 1);
            }
            _shadow.localPosition = new Vector3(0.05f + 0.2f * _lift, -0.07f - 0.28f * _lift, 0);
            _shadow.localScale = Vector3.one * (1 + 0.3f * _lift);
            _shadowSR.color = new Color(1, 1, 1, 0.7f - 0.3f * _lift);
            int boost = _lift > 0.01f ? Sorting.LiftedBoost : 0;
            _headSR.sortingOrder = Sorting.ScrewHead + boost;
            _threadSR.sortingOrder = Sorting.ScrewThread + boost;
        }

        private void Update()
        {
            if (Lifted && !Busy)
            {
                _bob = Mathf.Sin(Time.time * 3.2f) * 0.03f;
                Apply();
            }
        }

        private void Stop() { if (_anim != null) _anim.Kill(); }

        /// <summary>Unscrew: spins anticlockwise as it rises.</summary>
        public void Lift(Action done = null)
        {
            Stop();
            Lifted = true;
            _bob = 0;
            float l0 = _lift, s0 = _spin;
            _anim = Tween.Run(0.24f, delegate (float t)
            {
                _lift = Mathf.Lerp(l0, 1, t);
                _spin = s0 + 360f * Mathf.Clamp01(t * 1.2f);
                Apply();
            }, Ease.OutBack, done, this, false);
        }

        /// <summary>Screw back into the same hole (spins clockwise as it goes down).</summary>
        public void Lower(Action done = null)
        {
            Stop();
            Lifted = false;
            _bob = 0;
            float l0 = _lift, s0 = _spin;
            _anim = Tween.Run(0.2f, delegate (float t)
            {
                _lift = Mathf.Lerp(l0, 0, t);
                _spin = s0 - 360f * t;
                Apply();
            }, Ease.InQuad, done, this, false);
        }

        /// <summary>Fly to another hole and screw in. 'seated' is called when it is tight.</summary>
        public void MoveTo(Vector2 target, Action seated)
        {
            Stop();
            Lifted = true;
            _bob = 0;
            Vector2 start = transform.localPosition;
            float l0 = _lift, s0 = _spin;
            float dist = Vector2.Distance(start, target);
            float travel = Mathf.Clamp(0.14f + dist * 0.035f, 0.16f, 0.32f);
            const float down = 0.24f;
            float total = travel + down;
            _anim = Tween.Run(total, delegate (float p)
            {
                float t = p * total;
                if (t < travel)
                {
                    float u = Tween.Evaluate(Ease.InOutQuad, t / travel);
                    transform.localPosition = Vector2.Lerp(start, target, u);
                    _lift = Mathf.Lerp(l0, 1.25f, Mathf.Sin(u * Mathf.PI) * 0.6f + u * 0.4f);
                    if (u >= 1) _lift = 1;
                }
                else
                {
                    transform.localPosition = target;
                    float u = (t - travel) / down;
                    _lift = Mathf.Lerp(1, 0, Tween.Evaluate(Ease.InQuad, u));
                    _spin = s0 - 540f * u;
                }
                Apply();
            }, Ease.Linear, delegate
            {
                Lifted = false;
                _lift = 0;
                transform.localPosition = target;
                Apply();
                // tiny squash when it bites
                _anim = Tween.Run(0.14f, delegate (float t)
                {
                    float k = Mathf.Sin(t * Mathf.PI) * 0.08f;
                    _head.localScale = new Vector3(1 + k, 1 - k, 1);
                }, Ease.Linear, delegate { _head.localScale = Vector3.one; }, this, false);
                if (seated != null) seated();
            }, this, false);
        }

        public void SnapTo(Vector2 pos)
        {
            Stop();
            Lifted = false;
            _lift = 0;
            transform.localPosition = pos;
            Apply();
        }
    }

    // ====================================================================== plank

    public sealed class PlankView : MonoBehaviour
    {
        public int Index;
        public bool Falling { get; private set; }
        public bool Animating { get { return Falling || (_anim != null && _anim.IsRunning); } }

        private PlankDef _def;
        private Transform _body, _shadow;
        private float _angle;
        private Vector2 _t;
        private Vector2 _shadowOffset;
        private TweenHandle _anim;
        private readonly List<SpriteRenderer> _renderers = new List<SpriteRenderer>();
        private readonly List<int> _baseOrders = new List<int>();

        // falling
        private Vector2 _com, _vel;
        private float _spinSpeed, _bottomY;
        private bool _landed;
        private Action<Vector2> _onLanded;

        public static PlankView Create(Transform parent, PlankDef def, PlankState st)
        {
            var go = new GameObject("Plank " + def.Index);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PlankView>();
            v.Build(def);
            v.SnapTo(st);
            return v;
        }

        private void Build(PlankDef def)
        {
            _def = def;
            Index = def.Index;
            _body = new GameObject("Body").transform;
            _body.SetParent(transform, false);
            _shadow = new GameObject("Shadow").transform;
            _shadow.SetParent(transform, false);
            int L = def.Layer;
            Sprite wood = GameAssets.Sprite("plank_" + Mathf.Clamp(def.Tone, 0, 5));
            Sprite shadow = GameAssets.Sprite("plank_shadow");
            float w = Rules.PlankHalfWidth * 2 / 1000f;
            foreach (Seg s in def.Segments)
            {
                Vector2 a = ViewUtil.V(s.A), b = ViewUtil.V(s.B);
                Vector2 mid = (a + b) * 0.5f;
                float len = (b - a).magnitude;
                float ang = len > 0.0001f ? Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg : 0;
                SpriteRenderer bar = ViewUtil.NewSprite(_body, "Bar", wood, Sorting.Plank(L));
                bar.drawMode = SpriteDrawMode.Sliced;
                bar.size = new Vector2(len + w, w);
                bar.transform.localPosition = mid;
                bar.transform.localRotation = Quaternion.Euler(0, 0, ang);
                Track(bar);
                SpriteRenderer sh = ViewUtil.NewSprite(_shadow, "BarShadow", shadow, Sorting.PlankShadow(L));
                sh.drawMode = SpriteDrawMode.Sliced;
                sh.size = new Vector2(len + 1.07f, 1.07f);
                sh.transform.localPosition = mid;
                sh.transform.localRotation = Quaternion.Euler(0, 0, ang);
                sh.color = new Color(1, 1, 1, 0.6f);
                Track(sh);
            }
            // round joints where bars meet (L, T, frames - used from chapter 2 on)
            int joints = def.Closed ? def.Path.Length : def.Path.Length - 1;
            for (int i = 1; i <= joints && def.Path.Length > 2; i++)
            {
                SpriteRenderer j = ViewUtil.NewSprite(_body, "Joint", wood, Sorting.Plank(L) + 1);
                j.drawMode = SpriteDrawMode.Sliced;
                j.size = new Vector2(w, w);
                j.transform.localPosition = ViewUtil.V(def.Path[i % def.Path.Length]);
                Track(j);
            }
            foreach (Pt h in def.Holes)
            {
                SpriteRenderer hs = ViewUtil.NewSprite(_body, "Hole", GameAssets.Sprite("plank_hole"), Sorting.PlankHole(L));
                hs.transform.localPosition = ViewUtil.V(h);
                Track(hs);
            }
            _shadowOffset = new Vector2(0.06f + 0.05f * L, -(0.10f + 0.07f * L));
        }

        private void Track(SpriteRenderer r) { _renderers.Add(r); _baseOrders.Add(r.sortingOrder); }

        private void SetSortingBoost(int boost)
        {
            for (int i = 0; i < _renderers.Count; i++) _renderers[i].sortingOrder = _baseOrders[i] + boost;
        }

        private void SetPose(float angle, Vector2 t)
        {
            _angle = angle; _t = t;
            Quaternion q = Quaternion.Euler(0, 0, angle);
            _body.localPosition = t;
            _body.localRotation = q;
            _shadow.localPosition = t + _shadowOffset;
            _shadow.localRotation = q;
        }

        public void SnapTo(PlankState st)
        {
            if (_anim != null) _anim.Kill();
            SetPose(st.Angle, new Vector2(st.Tx / 1000f, st.Ty / 1000f));
        }

        /// <summary>Swing around the pivot screw with weight, ending exactly at the rules' pose.</summary>
        public void AnimateSwing(PlankSwing sw, PlankState final, Action onBump)
        {
            if (_anim != null) _anim.Kill();
            Vector2 pivot = ViewUtil.V(sw.Pivot);
            Vector2 tFinal = new Vector2(final.Tx / 1000f, final.Ty / 1000f);
            Vector2 localPivot = ViewUtil.Rotate(pivot - tFinal, -final.Angle);
            float a0 = sw.FromAngle, delta = sw.Delta, a1 = a0 + delta;
            float dir = Mathf.Sign(delta);
            float swingTime = Mathf.Clamp(0.22f + Mathf.Abs(delta) * 0.0045f, 0.28f, 0.9f);
            float over = sw.HitSomething ? -dir * Mathf.Min(4f, Mathf.Abs(delta) * 0.3f) : dir * Mathf.Min(sw.Overswing, Mathf.Abs(delta) * 0.35f);
            float settle = sw.HitSomething ? 0.35f : 0.95f;
            float total = swingTime + settle;
            bool bumped = false;
            _anim = Tween.Run(total, delegate (float p)
            {
                float time = p * total, ang;
                if (time < swingTime)
                {
                    float u = time / swingTime;
                    ang = a0 + delta * (1 - Mathf.Cos(u * Mathf.PI * 0.5f)); // speeds up like a falling weight
                }
                else
                {
                    if (!bumped) { bumped = true; if (onBump != null) onBump(); }
                    float s = (time - swingTime) / settle;
                    float env = Mathf.Exp(-4.2f * s) * (1 - s);
                    ang = a1 + over * Mathf.Sin(s * Mathf.PI * 2.3f) * env;
                }
                SetPose(ang, pivot - ViewUtil.Rotate(localPivot, ang));
            }, Ease.Linear, delegate { SnapTo(final); }, this, false);
        }

        /// <summary>Falls out of the screen. onLanded(x position) is called when it hits the bottom.</summary>
        public void AnimateFall(float bottomY, Action<Vector2> onLanded)
        {
            if (_anim != null) _anim.Kill();
            Falling = true;
            _landed = false;
            _bottomY = bottomY;
            _onLanded = onLanded;
            _com = _t + ViewUtil.Rotate(ViewUtil.V(_def.CenterOfMass), _angle);
            _vel = new Vector2(UnityEngine.Random.Range(-0.5f, 0.5f), 0.6f);
            _spinSpeed = UnityEngine.Random.Range(-70f, 70f);
            SetSortingBoost(Sorting.FallingBoost);
        }

        /// <summary>Tiny wobble (a blocked hole was tapped). Ends exactly where it started.</summary>
        public void Wiggle()
        {
            if (Animating) return;
            float a0 = _angle;
            Vector2 t0 = _t;
            Vector2 com = _t + ViewUtil.Rotate(ViewUtil.V(_def.CenterOfMass), _angle);
            Vector2 localCom = ViewUtil.V(_def.CenterOfMass);
            _anim = Tween.Run(0.3f, delegate (float t)
            {
                float a = a0 + Mathf.Sin(t * Mathf.PI * 4) * 1.4f * (1 - t);
                SetPose(a, com - ViewUtil.Rotate(localCom, a));
            }, Ease.Linear, delegate { SetPose(a0, t0); }, this, false);
        }

        private void Update()
        {
            if (!Falling) return;
            float dt = Time.deltaTime;
            _vel.y -= 24f * dt;
            _com += _vel * dt;
            _angle += _spinSpeed * dt;
            Vector2 localCom = ViewUtil.V(_def.CenterOfMass);
            SetPose(_angle, _com - ViewUtil.Rotate(localCom, _angle));
            float radius = _def.Radius / 1000f;
            if (!_landed && _com.y - radius * 0.4f < _bottomY)
            {
                _landed = true;
                if (_onLanded != null) _onLanded(new Vector2(_com.x, _bottomY));
            }
            if (_com.y + radius < _bottomY - 1f) Destroy(gameObject);
        }
    }
}
