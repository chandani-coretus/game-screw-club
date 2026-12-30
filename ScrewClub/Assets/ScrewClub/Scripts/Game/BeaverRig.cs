// Screw Club - brings Maple the beaver to life: breathing, blinking, waving, a happy dance after a
// win, falling asleep when nobody plays, and (on the board) peeking over the frame with arms up.
// Works on the parts built by ScrewClub.Geo.BeaverModel (pivots named <prefix>/Body, /Head, /ArmL ...).

using System;
using System.Collections.Generic;
using ScrewClub.Geo;
using UnityEngine;

namespace ScrewClub.Game
{
    public sealed class BeaverRig : MonoBehaviour
    {
        private enum Mode { Idle, Wave, Celebrate, Poke, Sleep, Worry }

        public bool Sleeping { get { return _mode == Mode.Sleep; } }
        /// <summary>Called about once a second while asleep (the home screen shows a floating "z").</summary>
        public Action<Vector3> OnSnore;

        private Transform _body, _head, _eyeL, _eyeR, _armL, _armR, _tail;
        private Vector3 _basePos, _eyeScale;
        private Quaternion _headRot, _tailRot;
        private float _scale;
        private bool _peek;
        private Mode _mode;
        private float _modeT, _modeLen;
        private float _nextBlink, _blink, _nextSnore;
        private float _sleepAmount;
        private bool _waveAfter;

        public void Init(Dictionary<Part, Transform> map, string prefix, bool peek)
        {
            _peek = peek;
            foreach (KeyValuePair<Part, Transform> kv in map)
            {
                string n = kv.Key.Name;
                if (n == prefix + "/Body") _body = kv.Value;
                else if (n == prefix + "/Head") _head = kv.Value;
                else if (n == prefix + "/EyeL") _eyeL = kv.Value;
                else if (n == prefix + "/EyeR") _eyeR = kv.Value;
                else if (n == prefix + "/ArmL") _armL = kv.Value;
                else if (n == prefix + "/ArmR") _armR = kv.Value;
                else if (n == prefix + "/Tail") _tail = kv.Value;
            }
            _basePos = transform.localPosition;
            _scale = transform.localScale.y;
            if (_head != null) _headRot = _head.localRotation;
            if (_tail != null) _tailRot = _tail.localRotation;
            if (_eyeL != null) _eyeScale = _eyeL.localScale;
            _nextBlink = Time.time + UnityEngine.Random.Range(1.5f, 3.5f);
        }

        private void Play(Mode m, float length)
        {
            _mode = m;
            _modeT = 0;
            _modeLen = length;
        }

        public void Wave() { if (_mode != Mode.Celebrate) Play(Mode.Wave, 1.7f); }
        public void Celebrate() { Play(Mode.Celebrate, 2.4f); }
        public void Worry() { Play(Mode.Worry, 1.1f); }
        public void Poke() { Play(Mode.Poke, 0.55f); }

        public void Sleep()
        {
            if (_mode == Mode.Sleep) return;
            Play(Mode.Sleep, float.MaxValue);
            _nextSnore = Time.time + 1.2f;
        }

        /// <summary>Wakes up with a little start, then waves.</summary>
        public void Wake()
        {
            if (_mode != Mode.Sleep) return;
            Play(Mode.Poke, 0.45f);
            _waveAfter = true;
        }

        private void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            _modeT += dt;
            if (_mode != Mode.Idle && _mode != Mode.Sleep && _modeT >= _modeLen)
            {
                bool wave = _waveAfter;
                _waveAfter = false;
                _mode = Mode.Idle;
                if (wave) Wave();
            }
            _sleepAmount = Mathf.MoveTowards(_sleepAmount, _mode == Mode.Sleep ? 1 : 0, dt * 1.5f);
            float s = _sleepAmount;

            // resting pose: arms down at home, raised over the frame on the board
            float restL = _peek ? -128 + Mathf.Sin(t * 2.6f) * 7 : -18 + Mathf.Sin(t * 1.4f) * 3;
            float restR = _peek ? 128 + Mathf.Sin(t * 2.6f + 1.3f) * 7 : 18 - Mathf.Sin(t * 1.4f + 0.6f) * 3;
            float armL = restL, armR = restR;
            float breathe = Mathf.Lerp(Mathf.Sin(t * 2.2f) * 0.018f, Mathf.Sin(t * 1.1f) * 0.035f, s);
            float headX = -12 * s, headY = Mathf.Sin(t * 0.7f) * 6 * (1 - s), headZ = Mathf.Sin(t * 0.9f) * 4 * (1 - s) + 9 * s;
            float jump = 0, squash = 0, tail = Mathf.Sin(t * 3f) * 6 * (1 - s);
            float k = _modeLen > 0 && _modeLen < float.MaxValue ? Mathf.Clamp01(_modeT / _modeLen) : 0;
            float env = Mathf.Clamp01(Mathf.Min(_modeT * 6f, (_modeLen - _modeT) * 5f));

            switch (_mode)
            {
                case Mode.Wave:
                    armR = Mathf.Lerp(restR, 150 + Mathf.Sin(_modeT * 13) * 24, env);
                    headZ += -8 * env;
                    break;
                case Mode.Celebrate:
                    armL = Mathf.Lerp(restL, -152 + Mathf.Sin(_modeT * 15) * 16, env);
                    armR = Mathf.Lerp(restR, 152 - Mathf.Sin(_modeT * 15) * 16, env);
                    jump = Mathf.Abs(Mathf.Sin(_modeT * Mathf.PI * 2.2f)) * 0.42f * (1 - k * 0.6f);
                    headX += Mathf.Sin(_modeT * 18) * 6 * env;
                    tail = Mathf.Sin(t * 12f) * 18;
                    break;
                case Mode.Poke:
                    squash = Mathf.Sin(k * Mathf.PI) * 0.12f;
                    jump = Mathf.Sin(k * Mathf.PI) * 0.15f;
                    break;
                case Mode.Worry:
                    headY += Mathf.Sin(_modeT * 22) * 14 * env;
                    break;
            }

            // blink (eyes stay shut while asleep)
            if (t > _nextBlink) { _blink = 0.13f; _nextBlink = t + UnityEngine.Random.Range(2.2f, 5f); }
            _blink -= dt;
            float eyeOpen = Mathf.Min(_blink > 0 ? 0.12f : 1f, Mathf.Lerp(1, 0.1f, s));

            transform.localPosition = _basePos + Vector3.up * (jump * _scale);
            if (_body != null) _body.localScale = new Vector3(1 + squash * 0.6f, 1 + breathe - squash, 1 + squash * 0.6f);
            if (_head != null) _head.localRotation = _headRot * Quaternion.Euler(headX, headY, headZ);
            if (_armL != null) _armL.localRotation = Quaternion.Euler(0, 0, armL);
            if (_armR != null) _armR.localRotation = Quaternion.Euler(0, 0, armR);
            if (_tail != null) _tail.localRotation = _tailRot * Quaternion.Euler(0, tail, 0);
            if (_eyeL != null) _eyeL.localScale = new Vector3(_eyeScale.x, _eyeScale.y * eyeOpen, _eyeScale.z);
            if (_eyeR != null) _eyeR.localScale = new Vector3(_eyeScale.x, _eyeScale.y * eyeOpen, _eyeScale.z);

            if (_mode == Mode.Sleep && t > _nextSnore && OnSnore != null && _head != null)
            {
                _nextSnore = t + 1.3f;
                OnSnore(_head.TransformPoint(new Vector3(0.35f, 0.7f, -0.2f)));
            }
        }
    }
}
