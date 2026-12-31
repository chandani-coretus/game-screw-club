// Screw Club - the living 3D clubhouse on the home screen.
// Trees sway, clouds drift, the chimney smokes, windows glow and flicker in the evening, the light
// follows the phone's clock (morning, day, sunset, night). Tap Maple, the door, trees, the chimney,
// the giant screw, the log pile, mushrooms and the mailbox for little reactions. Maple waves when you
// arrive, dances after a win and falls asleep if nobody plays. Clubhouse upgrades bought with logs
// appear on the island with a small building animation.

using System.Collections.Generic;
using ScrewClub.Geo;
using UnityEngine;

namespace ScrewClub.Game
{
    public sealed class HomeWorld : MonoBehaviour
    {
        public static readonly Vector3 FitMin = new Vector3(-5.2f, -2.2f, -4.6f), FitMax = new Vector3(5.2f, 4.6f, 4.4f);
        public const float SleepAfterSeconds = 25f;

        public BeaverRig Beaver { get; private set; }
        /// <summary>Hour of the day to show (0..24); below 0 = the phone's clock. Set by the developer panel.</summary>
        public float HourOverride = -1;

        private GameRoot R;
        private readonly List<Transform> _trees = new List<Transform>();
        private readonly List<Quaternion> _treeRot = new List<Quaternion>();
        private readonly List<float> _treeShake = new List<float>();
        private readonly List<Transform> _clouds = new List<Transform>();
        private readonly List<MeshRenderer> _glass = new List<MeshRenderer>();
        private readonly List<MeshRenderer> _lamps = new List<MeshRenderer>();
        private readonly List<KeyValuePair<Transform, string>> _tagged = new List<KeyValuePair<Transform, string>>();
        private readonly Dictionary<Transform, Vector3> _baseScale = new Dictionary<Transform, Vector3>();
        private Transform _door, _giantScrew, _mailFlag;
        private ParticleSystem _smoke, _snore;
        private MaterialPropertyBlock _mpb;
        private float _smokeTimer, _idle, _windowBoost;
        private Material _cloudMat;
        private static readonly Color SunsetBottom = new Color32(255, 176, 120, 255), SunsetTop = new Color32(104, 112, 196, 255);
        private static readonly Color NightBottom = new Color32(40, 52, 104, 255), NightTop = new Color32(10, 16, 46, 255);
        private int _clubLevel = -1;

        public void Build(GameRoot root)
        {
            R = root;
            _mpb = new MaterialPropertyBlock();
            SceneDesc desc = HomeScene.Build(Quality3D.Detail);
            Dictionary<Part, Transform> map = SceneBuilder.Build(desc, transform, Quality3D.High);
            foreach (Part p in desc.Parts)
            {
                Transform t = map[p];
                _baseScale[t] = t.localScale;
                if (p.Tag != null) _tagged.Add(new KeyValuePair<Transform, string>(t, p.Tag));
                if (p.Tappable) AddTapBox(t, p.Tag);
                string tag = p.Tag ?? "";
                if (Has(tag, "tree")) { _trees.Add(t); _treeRot.Add(t.localRotation); _treeShake.Add(0); }
                else if (Has(tag, "cloud")) _clouds.Add(t);
                else if (Has(tag, "door")) _door = t;
                else if (Has(tag, "giantscrew")) _giantScrew = t;
                else if (Has(tag, "mailflag")) _mailFlag = t;
                if (Has(tag, "glass") && t.GetComponent<MeshRenderer>() != null) _glass.Add(t.GetComponent<MeshRenderer>());
                if (Has(tag, "lamp") && t.GetComponent<MeshRenderer>() != null) _lamps.Add(t.GetComponent<MeshRenderer>());
                if (p.Name == "Beaver")
                {
                    Beaver = t.gameObject.AddComponent<BeaverRig>();
                }
            }
            if (Beaver != null)
            {
                Beaver.Init(map, "Beaver", false);
                Beaver.OnSnore = delegate (Vector3 at) { Emit(_snore, at, new Vector3(0.25f, 0.7f, 0), 0.45f, Color.white, 1.8f, 1, 15f); }; // Zs stay upright
            }
            _smoke = Fx.MakeSystem(transform, "Smoke", "fx_dust", -0.02f, 3.5f, true);
            _snore = Fx.MakeSystem(transform, "Snore", "fx_z", -0.05f, 1.8f, true);
            gameObject.SetActive(false);
        }

        private static bool Has(string tags, string tag)
        {
            if (string.IsNullOrEmpty(tags)) return false;
            foreach (string s in tags.Split(';')) if (s == tag) return true;
            return false;
        }

        /// <summary>Box collider around everything under a tappable part, so taps can find it.</summary>
        private static void AddTapBox(Transform t, string tag)
        {
            var b = new Bounds();
            bool any = false;
            foreach (MeshFilter mf in t.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null) continue;
                Bounds mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 c = new Vector3((i & 1) == 0 ? mb.min.x : mb.max.x, (i & 2) == 0 ? mb.min.y : mb.max.y, (i & 4) == 0 ? mb.min.z : mb.max.z);
                    Vector3 local = t.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(local, Vector3.zero); any = true; }
                    else b.Encapsulate(local);
                }
            }
            if (!any) return;
            var box = t.gameObject.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = b.size + Vector3.one * 0.1f;
            t.gameObject.AddComponent<HomeTappable>().Tag = tag;
        }

        // ------------------------------------------------------------------ show / hide

        public void Show(int clubLevel, bool justWon)
        {
            gameObject.SetActive(true);
            SetClubLevel(clubLevel, false);
            _idle = 0;
            ApplyTimeOfDay();
            if (Beaver != null)
            {
                if (justWon) Tween.Delay(0.45f, delegate { if (Beaver != null) Beaver.Celebrate(); }, this, false);
                else Tween.Delay(0.6f, delegate { if (Beaver != null) Beaver.Wave(); }, this, false);
            }
        }

        public void Hide() { gameObject.SetActive(false); }

        // ------------------------------------------------------------------ clubhouse upgrades

        /// <summary>Shows the upgrades built so far. With 'animate', the newest one is built in front of the player.</summary>
        public void SetClubLevel(int level, bool animate)
        {
            if (level == _clubLevel && !animate) return;
            _clubLevel = level;
            foreach (KeyValuePair<Transform, string> kv in _tagged)
            {
                bool show = true, isNew = false;
                foreach (string s in kv.Value.Split(';'))
                {
                    if (s == "never") show = false;
                    else if (s.StartsWith("upgrade:")) { int n = int.Parse(s.Substring(8)); if (n > level) show = false; if (n == level) isNew = true; }
                    else if (s.StartsWith("before:")) { int n = int.Parse(s.Substring(7)); if (n <= level) show = false; }
                }
                Transform t = kv.Key;
                t.gameObject.SetActive(show);
                if (show && animate && isNew) BuildAnimation(t);
            }
        }

        private void BuildAnimation(Transform t)
        {
            Vector3 s = _baseScale[t];
            t.localScale = Vector3.zero;
            float delay = Random.Range(0f, 0.35f);
            Tween.Run(0.45f, delegate (float k) { t.localScale = s * k; }, Ease.OutBack, delegate
            {
                t.localScale = s;
                Fx.Dust(t.position + Vector3.up * 0.2f, 6, 0.4f);
            }, t, false, delay);
            if (R != null) Tween.Delay(delay, delegate { R.Audio.Play("sfx_thud", 0.5f, Random.Range(1.1f, 1.3f)); }, this, false);
        }

        // ------------------------------------------------------------------ taps

        public void OnTap(Vector2 screen)
        {
            _idle = 0;
            RaycastHit hit;
            Ray ray = R.Camera.Cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0));
            if (!Physics.Raycast(ray, out hit, 500f)) return;
            HomeTappable tap = hit.collider.GetComponent<HomeTappable>();
            if (tap == null) return;
            React(tap.transform, tap.Tag ?? "");
        }

        private void React(Transform t, string tag)
        {
            if (Has(tag, "beaver"))
            {
                if (Beaver.Sleeping) Beaver.Wake();
                else { Beaver.Poke(); Tween.Delay(0.35f, delegate { Beaver.Wave(); }, this, false); }
                R.Audio.Play("sfx_star", 0.6f, 1.5f);
                R.Haptics.Play(Services.Haptic.Light);
            }
            else if (Has(tag, "door") && _door != null)
            {
                R.Audio.Play("sfx_creak", 0.8f, 1.1f);
                Transform d = _door;
                Tween.Run(1.4f, delegate (float k)
                {
                    float open = k < 0.3f ? Tween.Evaluate(Ease.OutBack, k / 0.3f) : (k < 0.7f ? 1 : 1 - Tween.Evaluate(Ease.InOutQuad, (k - 0.7f) / 0.3f));
                    d.localRotation = Quaternion.Euler(0, -80 * open, 0);
                }, Ease.Linear, delegate { d.localRotation = Quaternion.identity; }, d, false);
            }
            else if (Has(tag, "tree"))
            {
                int i = _trees.IndexOf(t);
                if (i >= 0) _treeShake[i] = 1;
                R.Audio.Play("sfx_whoosh", 0.5f, 1.3f);
                Emit(_smoke, t.position + Vector3.up * 2.5f, new Vector3(0, 0.6f, 0), 0.35f, new Color(0.55f, 0.85f, 0.45f, 0.9f), 1.2f, 6);
            }
            else if (Has(tag, "chimney"))
            {
                R.Audio.Play("sfx_whoosh", 0.6f, 0.8f);
                for (int k = 0; k < 6; k++) Emit(_smoke, transform.TransformPoint(MeshBridge.U(HomeScene.SmokePoint)), new Vector3(Random.Range(-0.3f, 0.3f), 1.6f + k * 0.2f, 0), 0.5f, new Color(0.95f, 0.95f, 0.95f, 0.9f), 2.4f);
            }
            else if (Has(tag, "stump") && _giantScrew != null)
            {
                R.Audio.Play("sfx_screw_out", 0.9f, 0.85f);
                Transform g = _giantScrew;
                Quaternion q0 = g.localRotation;
                Vector3 p0 = g.localPosition;
                Tween.Run(0.9f, delegate (float k)
                {
                    g.localRotation = q0 * Quaternion.Euler(0, 720 * Tween.Evaluate(Ease.InOutQuad, k), 0);
                    g.localPosition = p0 + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.35f;
                }, Ease.Linear, delegate { g.localRotation = q0; g.localPosition = p0; R.Audio.Play("sfx_screw_in", 0.7f, 0.85f); }, g, false);
            }
            else if (Has(tag, "window"))
            {
                _windowBoost = _windowBoost > 0.5f ? 0 : 1.2f;
                R.Audio.Play("sfx_button", 0.6f, 1.3f);
            }
            else if (Has(tag, "upgrade:5") && _mailFlag != null)
            {
                Transform f = _mailFlag;
                Quaternion q0 = f.localRotation;
                R.Audio.Play("sfx_coin", 0.5f, 1.4f);
                Tween.Run(0.8f, delegate (float k) { f.localRotation = q0 * Quaternion.Euler(-80 * Mathf.Sin(k * Mathf.PI), 0, 0); }, Ease.Linear, delegate { f.localRotation = q0; }, f, false);
                Bounce(t);
            }
            else
            {
                R.Audio.Play(Has(tag, "logs") ? "sfx_thud" : "sfx_button", 0.5f, 1.2f);
                Bounce(t);
            }
        }

        private void Bounce(Transform t)
        {
            Vector3 s = _baseScale.ContainsKey(t) ? _baseScale[t] : t.localScale;
            Tween.Run(0.4f, delegate (float k)
            {
                float q = Mathf.Sin(k * Mathf.PI * 2) * (1 - k) * 0.18f;
                t.localScale = new Vector3(s.x * (1 + q), s.y * (1 - q), s.z * (1 + q));
            }, Ease.Linear, delegate { t.localScale = s; }, t, false);
        }

        // ------------------------------------------------------------------ the living scene

        public float Hour
        {
            get
            {
                if (HourOverride >= 0) return HourOverride;
                System.DateTime now = System.DateTime.Now;
                return now.Hour + now.Minute / 60f;
            }
        }

        private void ApplyTimeOfDay()
        {
            float h = Hour;
            if (R.Lighting != null) R.Lighting.SetHomeLook(h);
            float day = Lighting3D.DayAmount(h);
            float sunset = Mathf.Clamp01(1 - Mathf.Abs(h - 18.5f) / 2f);
            // the sky gradient itself changes colour (a tint on a blue picture could only make it grey)
            Color bottom = Color.Lerp(NightBottom, Color.Lerp(CameraRig.SkyDayBottom, SunsetBottom, sunset), day);
            Color top = Color.Lerp(NightTop, Color.Lerp(CameraRig.SkyDayTop, SunsetTop, sunset), day);
            R.Camera.SetSkyTint(Color.white);
            R.Camera.SetSkyGradient(bottom, top);
            // clouds glow softly by day, warm at sunset, and dim at night
            if (_cloudMat == null && _clouds.Count > 0)
            {
                MeshRenderer mr = _clouds[0].GetComponentInChildren<MeshRenderer>();
                if (mr != null) _cloudMat = mr.sharedMaterial;
            }
            if (_cloudMat != null)
            {
                Color em = Color.Lerp(new Color(0.03f, 0.04f, 0.09f), Color.Lerp(new Color(0.42f, 0.45f, 0.5f), new Color(0.55f, 0.34f, 0.26f), sunset), day);
                Color baseC = Color.Lerp(new Color(0.45f, 0.5f, 0.68f), Color.Lerp(Color.white, new Color(1f, 0.86f, 0.78f), sunset), day);
                _cloudMat.SetColor(Mats.EmissionColor, em);
                _cloudMat.SetColor(Mats.BaseColor, baseC);
            }
        }

        private void Update()
        {
            float t = Time.time, dt = Time.deltaTime;
            _idle += dt;
            if (Beaver != null && !Beaver.Sleeping && _idle > SleepAfterSeconds) Beaver.Sleep();

            for (int i = 0; i < _trees.Count; i++)
            {
                float ph = i * 1.7f;
                _treeShake[i] = Mathf.MoveTowards(_treeShake[i], 0, dt * 1.2f);
                float shake = Mathf.Sin(t * 22 + ph) * 9 * _treeShake[i];
                _trees[i].localRotation = _treeRot[i] * Quaternion.Euler(Mathf.Sin(t * 1.3f + ph) * 1.4f, 0, Mathf.Sin(t * 1.05f + ph) * 2f + shake);
            }
            for (int i = 0; i < _clouds.Count; i++)
            {
                Vector3 p = _clouds[i].localPosition;
                p.x += dt * (0.18f + 0.05f * (i % 3));
                if (p.x > 11f) p.x = -11f;
                _clouds[i].localPosition = p;
            }

            // smoke from the chimney
            _smokeTimer -= dt;
            if (_smokeTimer <= 0)
            {
                _smokeTimer = Random.Range(0.45f, 0.8f);
                Emit(_smoke, transform.TransformPoint(MeshBridge.U(HomeScene.SmokePoint)), new Vector3(0.18f + Random.Range(-0.05f, 0.1f), 0.75f, 0), 0.42f, new Color(1f, 1f, 1f, 0.85f), 3.5f);
            }

            // windows and lanterns: brighter in the evening, with a soft flicker
            if (Time.frameCount % 3 == 0) ApplyTimeOfDay();
            float night = 1 - Lighting3D.DayAmount(Hour);
            float flick = 1 + 0.07f * Mathf.Sin(t * 11f) + 0.05f * Mathf.Sin(t * 23.7f);
            float glow = Mathf.Lerp(0.35f, 1.7f, night) * flick + _windowBoost;
            foreach (MeshRenderer mr in _glass) SetGlow(mr, new Color(0.9f, 0.62f, 0.25f) * glow);
            foreach (MeshRenderer mr in _lamps) SetGlow(mr, new Color(1f, 0.7f, 0.3f) * (Mathf.Lerp(0.25f, 2.0f, night) * flick));
        }

        private void SetGlow(MeshRenderer mr, Color c)
        {
            if (mr == null || !mr.gameObject.activeInHierarchy) return;
            mr.GetPropertyBlock(_mpb);
            _mpb.SetColor(Mats.EmissionColor, c);
            mr.SetPropertyBlock(_mpb);
        }

        /// <param name="spin">Random tilt either way, in degrees (180 = any angle; letters such as Z use a small value).</param>
        private static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, float size, Color c, float life, int count = 1, float spin = 180f)
        {
            if (ps == null) return;
            var ep = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                ep.position = pos + Random.insideUnitSphere * 0.08f * (count > 1 ? 6 : 1);
                ep.velocity = vel + Random.insideUnitSphere * 0.08f;
                ep.startSize = size * Random.Range(0.85f, 1.15f);
                ep.startColor = c;
                ep.startLifetime = life * Random.Range(0.85f, 1.1f);
                ep.rotation = Random.Range(-spin, spin);
                ps.Emit(ep, 1);
            }
        }

        public void NotifyInput() { _idle = 0; }
    }

    /// <summary>Marks a tappable part of the home island.</summary>
    public sealed class HomeTappable : MonoBehaviour
    {
        public string Tag;
    }
}
