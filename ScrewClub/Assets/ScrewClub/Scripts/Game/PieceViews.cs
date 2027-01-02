// Screw Club - what you see of holes, screws and planks, in 3D.
// These classes only ANIMATE. Where things end up is always decided by the rules
// (ScrewClub.Core.PuzzleState); every animation finishes by snapping to that exact pose.
// Board space: x/y = the level's grid (1 unit = 1000 milli-units), -z = towards the camera.

using System;
using System.Collections.Generic;
using ScrewClub.Core;
using ScrewClub.Geo;
using UnityEngine;
using UnityEngine.Rendering;

namespace ScrewClub.Game
{
    public static class ViewUtil
    {
        public static Vector2 V(Pt p) { return new Vector2(p.X / 1000f, p.Y / 1000f); }

        public static Vector2 Rotate(Vector2 v, float deg)
        {
            float r = deg * Mathf.Deg2Rad, c = Mathf.Cos(r), s = Mathf.Sin(r);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        public static MeshRenderer NewMesh(Transform parent, string name, Mesh mesh, Material mat, bool castShadow)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = castShadow && Quality3D.High ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return mr;
        }
    }

    // ====================================================================== hole

    /// <summary>
    /// A board hole. Its ring glows green when the lifted screw can go there (tutorial levels), red when blocked.
    /// A wider white ring circles the hole of the screw the player has picked up (every level).
    /// </summary>
    public sealed class HoleView : MonoBehaviour
    {
        public int Index;
        private MeshRenderer _ring, _selRing;
        private MaterialPropertyBlock _mpb;
        private bool _usable;
        private float _flash;
        private Vector3 _home;
        private TweenHandle _shake;

        public static HoleView Create(Transform parent, int index, Vector2 pos, Mesh ringMesh)
        {
            var go = new GameObject("Hole " + index);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(pos.x, pos.y, -PieceSizes.BoardThickness);
            var v = go.AddComponent<HoleView>();
            v.Index = index;
            v._home = go.transform.localPosition;
            v._ring = ViewUtil.NewMesh(go.transform, "Ring", ringMesh, Mats.Glow("hole", new Color(0.5f, 1f, 0.45f)), false);
            v._ring.receiveShadows = false;
            v._ring.enabled = false;
            // Round 5 test: the lifted screw's gold is nearly the same colour as the yellow and natural planks, and
            // from level 4 the free holes no longer glow, so the gold alone did not show which screw was picked.
            // White stands out on every plank colour and on the board.
            v._selRing = ViewUtil.NewMesh(go.transform, "Selected", ringMesh, Mats.Glow("hole_selected", Color.white), false);
            v._selRing.receiveShadows = false;
            v._selRing.enabled = false;
            v._mpb = new MaterialPropertyBlock();
            return v;
        }

        /// <summary>White ring around this hole while its screw is lifted (the screw the next tap will move).</summary>
        public void SetSelected(bool on)
        {
            _selRing.enabled = on;
        }

        /// <summary>Height of the surface around the hole (top of the highest plank there).</summary>
        public void SetSurface(float z)
        {
            _home = new Vector3(_home.x, _home.y, z - 0.012f);
            transform.localPosition = _home;
        }

        public void SetUsable(bool on)
        {
            _usable = on;
            if (on) _ring.enabled = true;
            else if (_flash <= 0) _ring.enabled = false;
        }

        /// <summary>Gentle shake + red flash: this hole cannot be used right now.</summary>
        public void FlashBlocked()
        {
            _flash = 0.45f;
            _ring.enabled = true;
            if (_shake != null) _shake.Kill();
            transform.localPosition = _home;
            _shake = Tween.Run(0.3f, delegate (float t)
            {
                float k = (1 - t) * 0.07f;
                transform.localPosition = _home + new Vector3(Mathf.Sin(t * Mathf.PI * 6) * k, 0, 0);
            }, Ease.Linear, delegate { transform.localPosition = _home; }, this, false);
        }

        private void SetColor(Color c)
        {
            _mpb.SetColor(Mats.BaseColor, c);
            _mpb.SetColor("_Color", c);
            _ring.SetPropertyBlock(_mpb);
        }

        private void Update()
        {
            if (_selRing.enabled)
            {
                // wider than the lifted head (radius 0.27 x 1.1) so it shows around it, with a slow pulse
                float s = 0.5f + 0.5f * Mathf.Sin(Time.time * 5f);
                _selRing.transform.localScale = new Vector3(1.5f + 0.12f * s, 1.5f + 0.12f * s, 1f);
            }
            if (_flash > 0)
            {
                _flash -= Time.deltaTime;
                float a = Mathf.Clamp01(_flash / 0.45f);
                SetColor(Color.Lerp(new Color(0.5f, 0.2f, 0.15f), new Color(1f, 0.32f, 0.25f), a));
                _ring.transform.localScale = Vector3.one * (1.05f + 0.2f * (1 - a));
                if (_flash <= 0 && !_usable) _ring.enabled = false;
                return;
            }
            if (_usable)
            {
                float p = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
                SetColor(Color.Lerp(new Color(0.35f, 0.85f, 0.3f), new Color(0.7f, 1f, 0.6f), p));
                _ring.transform.localScale = Vector3.one * (0.95f + 0.1f * p);
            }
        }
    }

    // ====================================================================== screw

    /// <summary>
    /// A screw. Lifted: it unscrews (spins up towards the camera), tilts a little and glows gold.
    /// Moving: flies over in an arc and twists into the new hole.
    /// </summary>
    public sealed class ScrewView : MonoBehaviour
    {
        public int Index;
        public bool Lifted { get; private set; }
        public bool Busy { get { return (_anim != null && _anim.IsRunning) || (_lockAnim != null && _lockAnim.IsRunning); } }
        /// <summary>Phase 4: a padlock hangs in front of the head.</summary>
        public bool HasPadlock { get { return _padlock != null; } }

        private Transform _spin;
        private MeshRenderer _mr;
        private Material _normal, _glow, _rust;
        private bool _rusty;
        private Transform _padlock;
        private TweenHandle _lockAnim;
        private static Mesh _lockBody, _lockShackle, _keyhole;
        // the padlock sits in front of the head, a little below its centre, so the screw still shows above it
        private static readonly Vector3 PadlockAt = new Vector3(0.05f, -0.07f, -(PieceSizes.ScrewHeadHeight + 0.075f));
        private float _seatZ, _lift, _angle, _bob, _tilt;
        private TweenHandle _anim;
        private const float LiftHeight = 0.62f;

        public static ScrewView Create(Transform parent, int index, Vector2 pos, float seatZ, Mesh mesh)
        {
            var go = new GameObject("Screw " + index);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<ScrewView>();
            v.Index = index;
            v._seatZ = seatZ;
            v._normal = Mats.Get(PieceLooks.Screw);
            v._glow = Mats.Emissive("screw_lifted", new Color(1f, 0.84f, 0.4f), new Color(0.55f, 0.4f, 0.08f), 0.85f, 0.9f, "screw_head");
            v._mr = ViewUtil.NewMesh(go.transform, "Mesh", mesh, v._normal, true);
            v._spin = v._mr.transform;
            v._angle = (index * 37) % 90; // screws are not all lined up the same way
            go.transform.localPosition = new Vector3(pos.x, pos.y, seatZ);
            v.Apply();
            return v;
        }

        /// <summary>Test builds: the material this screw really renders with (checks skins).</summary>
        public string DescribeLook()
        {
            Material m = _mr != null ? _mr.sharedMaterial : null;
            if (m == null) return "no material";
            Texture t = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            return m.name + " shader " + m.shader.name + " color " + (m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor").ToString() : "-") +
                   " tex " + (t != null ? t.name : "none") + " metal " + (m.HasProperty("_Metallic") ? m.GetFloat("_Metallic").ToString("0.00") : "-") +
                   " smooth " + (m.HasProperty("_Smoothness") ? m.GetFloat("_Smoothness").ToString("0.00") : "-") +
                   " keywords " + string.Join(",", m.shaderKeywords) + " same " + ReferenceEquals(m, _normal);
        }

        public Vector2 Position { get { return transform.localPosition; } }

        /// <summary>Where the head sits: the top of the highest plank it holds (or the board).</summary>
        public float SeatZ { get { return _seatZ; } }

        private void Apply()
        {
            Vector3 p = transform.localPosition;
            transform.localPosition = new Vector3(p.x, p.y, _seatZ - _lift * LiftHeight - (Lifted ? _bob : 0));
            transform.localRotation = Quaternion.Euler(-_tilt, _tilt * 0.6f, 0);
            _spin.localRotation = Quaternion.Euler(0, 0, _angle);
            _spin.localScale = Vector3.one * (1 + 0.1f * Mathf.Clamp01(_lift));
            _mr.sharedMaterial = _lift > 0.05f ? _glow : (_rusty ? _rust : _normal);
        }

        // ------------------------------------------------------------------ Phase 4: locks and rust

        /// <summary>Shows a padlock (locked screw) and/or the rust look (tight rusty screw).</summary>
        public void SetSpecial(bool locked, bool rusty)
        {
            _rusty = rusty;
            if (_rust == null) _rust = Mats.Get(PieceLooks.RustyScrew);
            if (locked && _padlock == null)
            {
                if (_lockBody == null)
                {
                    _lockBody = MeshBridge.ToMesh(PieceMeshes.PadlockBody(), "PadlockBody");
                    _lockShackle = MeshBridge.ToMesh(PieceMeshes.PadlockShackle(), "PadlockShackle");
                    _keyhole = MeshBridge.ToMesh(PieceMeshes.Keyhole(), "Keyhole");
                }
                var go = new GameObject("Padlock");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = PadlockAt;
                _padlock = go.transform;
                ViewUtil.NewMesh(_padlock, "Shackle", _lockShackle, Mats.Get(PieceLooks.LockSteel), true);
                ViewUtil.NewMesh(_padlock, "Body", _lockBody, Mats.Get(PieceLooks.LockBrass), true);
                ViewUtil.NewMesh(_padlock, "Keyhole", _keyhole, Mats.Get(PieceLooks.HoleBack), false);
            }
            else if (!locked && _padlock != null) { Destroy(_padlock.gameObject); _padlock = null; }
            Apply();
        }

        /// <summary>World position of the padlock (where a freed key flies to).</summary>
        public Vector3 PadlockWorld { get { return _padlock != null ? _padlock.position : transform.position; } }

        /// <summary>Tapped while locked: the padlock rattles.</summary>
        public void RattleLock()
        {
            if (_padlock == null || (_lockAnim != null && _lockAnim.IsRunning)) return;
            Transform pl = _padlock;
            _lockAnim = Tween.Run(0.36f, delegate (float t)
            {
                if (pl == null) return;
                pl.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * Mathf.PI * 6) * 14f * (1 - t));
            }, Ease.Linear, delegate { if (pl != null) pl.localRotation = Quaternion.identity; }, this, false);
        }

        /// <summary>The key arrived: the shackle springs open and the padlock drops away, spinning and shrinking.</summary>
        public void Unlock()
        {
            if (_padlock == null) return;
            Transform pl = _padlock;
            _padlock = null;
            Transform shackle = pl.Find("Shackle");
            Vector3 p0 = pl.localPosition;
            if (_lockAnim != null) _lockAnim.Kill();
            _lockAnim = Tween.Run(0.5f, delegate (float t)
            {
                if (pl == null) return;
                if (shackle != null) shackle.localPosition = new Vector3(0, Mathf.Min(1, t * 4) * 0.07f, 0);
                float fall = Mathf.Max(0, t - 0.25f) / 0.75f;
                pl.localPosition = p0 + new Vector3(0.25f * fall, -0.9f * fall * fall, -0.3f * fall);
                pl.localRotation = Quaternion.Euler(0, 0, -160f * fall);
                pl.localScale = Vector3.one * (1 - 0.8f * fall);
            }, Ease.Linear, delegate { if (pl != null) Destroy(pl.gameObject); }, this, false);
        }

        /// <summary>First tap on a rusty screw: it jerks back and forth, creaks loose and loses its rust.</summary>
        public void Loosen(Action done)
        {
            Stop();
            float a0 = _angle;
            bool switched = false;
            _anim = Tween.Run(0.5f, delegate (float t)
            {
                // two hard tugs, then it gives and turns a little
                float tug = t < 0.6f ? Mathf.Sin(t / 0.6f * Mathf.PI * 4) * 16f * (1 - t / 0.6f) : 0;
                float give = t >= 0.6f ? Tween.Evaluate(Ease.OutBack, (t - 0.6f) / 0.4f) * 60f : 0;
                _angle = a0 + tug + give;
                _lift = t >= 0.6f ? Mathf.Sin((t - 0.6f) / 0.4f * Mathf.PI) * 0.12f : 0;
                if (!switched && t >= 0.6f) { switched = true; _rusty = false; }
                Apply();
            }, Ease.Linear, delegate { _lift = 0; _rusty = false; Apply(); if (done != null) done(); }, this, false);
        }

        private void Update()
        {
            if (Lifted && !Busy)
            {
                _bob = Mathf.Sin(Time.time * 3.2f) * 0.04f;
                _angle += Time.deltaTime * 40f;
                Apply();
            }
        }

        private void Stop() { if (_anim != null) _anim.Kill(); }

        /// <summary>Unscrew: spins anticlockwise as it rises, then tilts.</summary>
        public void Lift(Action done = null)
        {
            Stop();
            Lifted = true;
            _bob = 0;
            float l0 = _lift, a0 = _angle, t0 = _tilt;
            _anim = Tween.Run(0.26f, delegate (float t)
            {
                _lift = Mathf.Lerp(l0, 1, t);
                _angle = a0 + 420f * Mathf.Clamp01(t * 1.15f);
                _tilt = Mathf.Lerp(t0, 16, t);
                Apply();
            }, Ease.OutBack, done, this, false);
        }

        /// <summary>Remove Screw booster: unscrews, flies up towards the camera spinning, shrinks and is gone.</summary>
        public void FlyAway()
        {
            Stop();
            Lifted = false;
            float a0 = _angle, t0 = _tilt;
            Vector3 p0 = transform.localPosition;
            float drift = (Index % 2 == 0 ? 1 : -1) * 0.8f;
            _anim = Tween.Run(0.55f, delegate (float t)
            {
                _lift = 1 + t * 4f;
                _angle = a0 + 900f * t;
                _tilt = Mathf.Lerp(t0, 40, t);
                Apply();
                Vector3 p = transform.localPosition;
                transform.localPosition = new Vector3(p0.x + drift * t, p0.y + 1.2f * t, p.z);
                transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.2f, t * t);
            }, Ease.InQuad, delegate { gameObject.SetActive(false); }, this, false);
        }

        /// <summary>Screw back into the same hole (spins clockwise as it goes down).</summary>
        public void Lower(Action done = null)
        {
            Stop();
            Lifted = false;
            _bob = 0;
            float l0 = _lift, a0 = _angle, t0 = _tilt;
            _anim = Tween.Run(0.22f, delegate (float t)
            {
                _lift = Mathf.Lerp(l0, 0, t);
                _angle = a0 - 360f * t;
                _tilt = Mathf.Lerp(t0, 0, t);
                Apply();
            }, Ease.InQuad, done, this, false);
        }

        /// <summary>Fly to another hole and twist in. 'seated' is called when it is tight.</summary>
        public void MoveTo(Vector2 target, float targetSeatZ, Action seated)
        {
            Stop();
            Lifted = true;
            _bob = 0;
            Vector2 start = transform.localPosition;
            float l0 = _lift, a0 = _angle, t0 = _tilt, z0 = _seatZ;
            float dist = Vector2.Distance(start, target);
            float travel = Mathf.Clamp(0.16f + dist * 0.035f, 0.18f, 0.34f);
            const float down = 0.3f;
            float total = travel + down;
            float a1 = a0;
            _anim = Tween.Run(total, delegate (float p)
            {
                float t = p * total;
                Vector2 xy;
                if (t < travel)
                {
                    float u = Tween.Evaluate(Ease.InOutQuad, t / travel);
                    xy = Vector2.Lerp(start, target, u);
                    _seatZ = Mathf.Lerp(z0, targetSeatZ, u);
                    _lift = Mathf.Lerp(l0, 1, u) + Mathf.Sin(u * Mathf.PI) * 0.45f;
                    _tilt = Mathf.Lerp(t0, 22, Mathf.Sin(u * Mathf.PI)) * (1 - u) + 10 * u;
                    a1 = _angle;
                }
                else
                {
                    xy = target;
                    _seatZ = targetSeatZ;
                    float u = (t - travel) / down;
                    _lift = Mathf.Lerp(1, 0, Tween.Evaluate(Ease.InQuad, u));
                    _angle = a1 - 600f * u;
                    _tilt = Mathf.Lerp(10, 0, u * 2);
                }
                transform.localPosition = new Vector3(xy.x, xy.y, transform.localPosition.z);
                Apply();
            }, Ease.Linear, delegate
            {
                Lifted = false;
                _lift = 0; _tilt = 0;
                _seatZ = targetSeatZ;
                transform.localPosition = new Vector3(target.x, target.y, _seatZ);
                Apply();
                // tiny squash when it bites
                _anim = Tween.Run(0.14f, delegate (float t)
                {
                    float k = Mathf.Sin(t * Mathf.PI) * 0.1f;
                    _spin.localScale = new Vector3(1 + k, 1 + k, 1 - k);
                }, Ease.Linear, delegate { _spin.localScale = Vector3.one; }, this, false);
                if (seated != null) seated();
            }, this, false);
        }

        public void SnapTo(Vector2 pos, float seatZ)
        {
            Stop();
            Lifted = false;
            _lift = 0; _tilt = 0;
            _seatZ = seatZ;
            transform.localPosition = new Vector3(pos.x, pos.y, seatZ);
            Apply();
        }
    }

    // ====================================================================== plank

    /// <summary>A plank. Swings around its last screw (animated, ending at the rules' pose) and falls with real physics.</summary>
    public sealed class PlankView : MonoBehaviour
    {
        public int Index;
        public bool Falling { get; private set; }
        public bool Animating { get { return Falling || (_anim != null && _anim.IsRunning); } }

        private PlankDef _def;
        private float _angle, _z, _zOff;
        private Vector2 _t;
        private TweenHandle _anim;
        private Rigidbody _rb;
        private float _bottomY, _killY;
        private bool _landed;
        private Action<Vector2> _onLanded;

        public static PlankView Create(Transform parent, PlankDef def, PlankState st, Mesh mesh)
        {
            var go = new GameObject("Plank " + def.Index);
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<PlankView>();
            v._def = def;
            v.Index = def.Index;
            v._z = PieceSizes.PlankBackZ(def.Layer);
            ViewUtil.NewMesh(go.transform, "Mesh", mesh, Mats.Get(PieceLooks.Plank(def.Tone)), true);
            v.SnapTo(st);
            return v;
        }

        public float BackZ { get { return _z; } }

        private Transform _key;
        private static Mesh _keyMesh;

        /// <summary>Phase 4: lays a gold key on the plank at a point of its shape (level start coordinates).</summary>
        public void AddKey(Vector2 local, float angleDeg)
        {
            if (_keyMesh == null) _keyMesh = MeshBridge.ToMesh(PieceMeshes.Key(), "Key");
            MeshRenderer mr = ViewUtil.NewMesh(transform, "Key", _keyMesh, Mats.Get(PieceLooks.KeyGold), true);
            _key = mr.transform;
            _key.localPosition = new Vector3(local.x, local.y, -PieceSizes.PlankThickness - 0.03f);
            _key.localRotation = Quaternion.Euler(0, 0, angleDeg);
        }

        /// <summary>World position and rotation of the key on this plank (null if it has none or it was taken).</summary>
        public Transform Key { get { return _key; } }

        /// <summary>The key leaves the plank (a copy flies to the lock).</summary>
        public void HideKey() { if (_key != null) _key.gameObject.SetActive(false); }

        /// <summary>Level start: drops onto the board from just in front of it.</summary>
        public void Intro(float delay)
        {
            _zOff = -1.4f;
            SetPose(_angle, _t);
            Tween.Run(0.38f, delegate (float k) { _zOff = -1.4f * (1 - k); if (!Animating) SetPose(_angle, _t); }, Ease.OutBack, delegate { _zOff = 0; SetPose(_angle, _t); }, this, false, delay);
        }

        private void SetPose(float angle, Vector2 t)
        {
            _angle = angle; _t = t;
            transform.localPosition = new Vector3(t.x, t.y, _z + _zOff);
            transform.localRotation = Quaternion.Euler(0, 0, angle);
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

        /// <summary>
        /// Drops off the board with real physics (it tumbles a little towards the camera and can knock
        /// into other falling planks). onLanded(position) is called as it passes the bottom of the screen.
        /// </summary>
        /// <param name="bottomY">Where it "lands" (thud and dust): the bottom rail of the board, so the player sees it.</param>
        /// <param name="killY">Below this (off the screen) it is removed.</param>
        public void AnimateFall(float bottomY, float killY, Action<Vector2> onLanded)
        {
            if (_anim != null) _anim.Kill();
            Falling = true;
            _landed = false;
            _bottomY = bottomY;
            _killY = Mathf.Min(killY, bottomY);
            _onLanded = onLanded;
            float thick = PieceSizes.PlankThickness, w = PieceSizes.PlankHalfWidth * 2;
            foreach (Seg s in _def.Segments)
            {
                Vector2 a = ViewUtil.V(s.A), b = ViewUtil.V(s.B);
                float len = (b - a).magnitude;
                float ang = len > 0.0001f ? Mathf.Atan2(b.y - a.y, b.x - a.x) * Mathf.Rad2Deg : 0;
                var c = new GameObject("Collider");
                c.transform.SetParent(transform, false);
                Vector2 mid = (a + b) * 0.5f;
                c.transform.localPosition = new Vector3(mid.x, mid.y, -thick * 0.5f);
                c.transform.localRotation = Quaternion.Euler(0, 0, ang);
                var box = c.AddComponent<BoxCollider>();
                box.size = new Vector3(len + w * 0.9f, w * 0.9f, thick);
            }
            _rb = gameObject.AddComponent<Rigidbody>();
            _rb.mass = 1f + _def.Segments.Length * 0.4f;
            _rb.linearDamping = 0.05f;
            _rb.angularDamping = 0.2f;
            _rb.interpolation = RigidbodyInterpolation.Interpolate;
            _rb.collisionDetectionMode = CollisionDetectionMode.Discrete;
            _rb.linearVelocity = new Vector3(UnityEngine.Random.Range(-0.6f, 0.6f), 1.2f, -2.2f);
            _rb.angularVelocity = new Vector3(UnityEngine.Random.Range(-1.2f, 1.2f), UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(-2.4f, 2.4f));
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
            if (!Falling || _rb == null) return;
            Vector3 com = _rb.worldCenterOfMass;
            Vector3 local = transform.parent != null ? transform.parent.InverseTransformPoint(com) : com;
            float radius = _def.Radius / 1000f;
            if (!_landed && local.y - radius * 0.4f < _bottomY)
            {
                _landed = true;
                if (_onLanded != null) _onLanded(new Vector2(local.x, _bottomY));
            }
            if (local.y + radius < _killY - 3f) Destroy(gameObject);
        }
    }
}
