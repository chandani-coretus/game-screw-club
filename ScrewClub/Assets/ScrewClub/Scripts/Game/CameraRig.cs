// Screw Club - the 3D camera. Gameplay: looks at the board from slightly below its centre, so the
// bottom is a little closer (gentle 3D tilt), and fits the board between the top bar and the booster
// bar inside the notch-safe area. Home: looks down on the clubhouse island. Also shakes, and turns
// screen taps into board positions.

using UnityEngine;

namespace ScrewClub.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public const float BoardTilt = 8f;      // degrees the camera looks up at the board
        public const float BoardFov = 30f;
        public const float HomeFov = 30f;
        public const float HomePitch = 14f;
        public const float TapPlaneZ = -0.5f;   // taps are read on a plane just above the planks

        public Camera Cam { get; private set; }
        private Vector3 _basePos;
        private float _shakeTime, _shakeDuration, _shakeAmp;
        private Transform _sky;
        private Vector3[] _fitPoints;
        private bool _home;
        private float _topPx, _bottomPx;
        private int _lastW, _lastH;
        private Rect _lastSafe;

        private void Awake()
        {
            Cam = GetComponent<Camera>();
            Cam.orthographic = false;
            Cam.fieldOfView = BoardFov;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color32(40, 120, 124, 255);
            Cam.nearClipPlane = 1f;
            Cam.farClipPlane = 200f;
            transform.position = new Vector3(0, 0, -25);
            _basePos = transform.position;
            BuildSky();
        }

        public static readonly Color SkyDayBottom = new Color32(168, 222, 250, 255), SkyDayTop = new Color32(46, 150, 232, 255);
        private Texture2D _skyTex;
        private Color _skyBottom, _skyTop;
        private readonly Color[] _skyPx = new Color[4 * 128];

        /// <summary>Gradient sky picture far behind everything (seen on the home screen).</summary>
        private void BuildSky()
        {
            var tex = new Texture2D(4, 128, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            _skyTex = tex;
            SetSkyGradient(SkyDayBottom, SkyDayTop);
            var go = new GameObject("Sky");
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = SceneBuilder.MeshFor(ScrewClub.Geo.MeshGen.Quad(1, 1), "SkyQuad");
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = Mats.Picture("sky", tex);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            _sky = go.transform;
            _sky.localPosition = new Vector3(0, 0, 150);
            _sky.localRotation = Quaternion.identity;
        }

        /// <summary>Tints the sky (time of day on the home screen).</summary>
        public void SetSkyTint(Color c)
        {
            if (_sky == null) return;
            _sky.GetComponent<MeshRenderer>().sharedMaterial.SetColor(Mats.BaseColor, c);
        }

        /// <summary>Repaints the sky gradient (time of day). Skipped when the colours barely change.</summary>
        public void SetSkyGradient(Color bottom, Color top)
        {
            if (_skyTex == null) return;
            if (Near(bottom, _skyBottom) && Near(top, _skyTop) && _skyBottom.a > 0) return;
            _skyBottom = bottom; _skyTop = top;
            _skyBottom.a = _skyTop.a = 1;
            for (int y = 0; y < 128; y++)
            {
                Color c = Color.Lerp(_skyBottom, _skyTop, Mathf.SmoothStep(0, 1, y / 127f));
                for (int x = 0; x < 4; x++) _skyPx[y * 4 + x] = c;
            }
            _skyTex.SetPixels(_skyPx);
            _skyTex.Apply();
        }

        private static bool Near(Color a, Color b)
        {
            return Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b) < 0.004f;
        }

        public void SetSkyVisible(bool on) { if (_sky != null) _sky.gameObject.SetActive(on); }

        private void CoverSky()
        {
            if (_sky == null) return;
            float h = 2 * 150 * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * 1.1f;
            _sky.localScale = new Vector3(h * Mathf.Max(1, Cam.aspect), h, 1);
        }

        // ------------------------------------------------------------------ framing

        /// <summary>Gameplay: show 'frame' (plus room above for the beaver) between the reserved bars.</summary>
        public void Fit(Rect frame, float topPx, float bottomPx)
        {
            _home = false;
            const float zFront = -0.9f, zBack = 0f;
            _fitPoints = new[]
            {
                new Vector3(frame.xMin, frame.yMin, zFront), new Vector3(frame.xMax, frame.yMin, zFront),
                new Vector3(frame.xMin, frame.yMax, zFront), new Vector3(frame.xMax, frame.yMax, zFront),
                new Vector3(frame.xMin, frame.yMin, zBack), new Vector3(frame.xMax, frame.yMin, zBack),
                new Vector3(frame.xMin, frame.yMax, zBack), new Vector3(frame.xMax, frame.yMax, zBack),
            };
            _topPx = topPx; _bottomPx = bottomPx;
            Cam.fieldOfView = BoardFov;
            transform.rotation = Quaternion.Euler(-BoardTilt, 0, 0);
            Refit();
        }

        /// <summary>Home: show the island (min..max box) between the top counters/logo and the bottom buttons.</summary>
        public void FitHome(Vector3 min, Vector3 max, float topPx, float bottomPx)
        {
            _home = true;
            _fitPoints = new Vector3[8];
            for (int i = 0; i < 8; i++)
                _fitPoints[i] = new Vector3((i & 1) == 0 ? min.x : max.x, (i & 2) == 0 ? min.y : max.y, (i & 4) == 0 ? min.z : max.z);
            _topPx = topPx; _bottomPx = bottomPx;
            Cam.fieldOfView = HomeFov;
            transform.rotation = Quaternion.Euler(HomePitch, 0, 0);
            Refit();
        }

        public bool HomeView { get { return _home; } }

        private void Refit()
        {
            _lastW = Screen.width; _lastH = Screen.height; _lastSafe = Screen.safeArea;
            CoverSky();
            if (_fitPoints == null) return;
            if (!_home && GameRoot.I != null && GameRoot.I.UI != null) { _topPx = GameRoot.I.UI.TopReservedPx; _bottomPx = GameRoot.I.UI.BottomReservedPx; }
            Rect safe = Screen.safeArea;
            float W = Mathf.Max(1, Screen.width), H = Mathf.Max(1, Screen.height);
            float pad = W * (_home ? 0.0f : 0.03f);
            float l = safe.xMin + pad, r = safe.xMax - pad, b = safe.yMin + _bottomPx, t = safe.yMax - _topPx;
            if (t - b < H * 0.2f) { float mid = (t + b) * 0.5f; t = mid + H * 0.1f; b = mid - H * 0.1f; }
            var target = Rect.MinMaxRect(l / W, b / H, r / W, t / H);
            _basePos = FitPosition(_fitPoints, transform.rotation, Cam.fieldOfView, W / H, target);
            transform.position = _basePos;
        }

        /// <summary>
        /// Camera position (for a fixed direction) that makes all points fill the target area of the screen
        /// (viewport 0..1) as much as possible, centred. A few rounds of correction are enough.
        /// </summary>
        public static Vector3 FitPosition(Vector3[] pts, Quaternion rot, float fovDeg, float aspect, Rect target)
        {
            Vector3 right = rot * Vector3.right, up = rot * Vector3.up, fwd = rot * Vector3.forward;
            Vector3 c = Vector3.zero;
            foreach (Vector3 p in pts) c += p;
            c /= pts.Length;
            float tanY = Mathf.Tan(fovDeg * 0.5f * Mathf.Deg2Rad), tanX = tanY * aspect;
            Vector3 pos = c - fwd * 30f;
            for (int iter = 0; iter < 10; iter++)
            {
                float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
                foreach (Vector3 p in pts)
                {
                    Vector3 q = p - pos;
                    float z = Mathf.Max(0.1f, Vector3.Dot(q, fwd));
                    float x = (Vector3.Dot(q, right) / (z * tanX) + 1) * 0.5f;
                    float y = (Vector3.Dot(q, up) / (z * tanY) + 1) * 0.5f;
                    minX = Mathf.Min(minX, x); maxX = Mathf.Max(maxX, x);
                    minY = Mathf.Min(minY, y); maxY = Mathf.Max(maxY, y);
                }
                float dc = Vector3.Dot(c - pos, fwd);
                float dx = ((minX + maxX) * 0.5f - target.center.x) * 2 * dc * tanX;
                float dy = ((minY + maxY) * 0.5f - target.center.y) * 2 * dc * tanY;
                pos += right * dx + up * dy;
                float s = Mathf.Max((maxX - minX) / Mathf.Max(0.01f, target.width), (maxY - minY) / Mathf.Max(0.01f, target.height));
                pos += fwd * (dc - dc * s);
            }
            return pos;
        }

        /// <summary>World height of the bottom edge of the screen on the board (for planks falling out of view).</summary>
        public float BottomY
        {
            get
            {
                Vector3 p;
                if (RayToPlane(Cam.ViewportPointToRay(new Vector3(0.5f, 0, 0)), -1f, out p)) return p.y;
                return _basePos.y - 10;
            }
        }

        public void Shake(float amplitude, float duration)
        {
            if (amplitude * Mathf.Max(0.01f, _shakeDuration - _shakeTime) > _shakeAmp * duration || _shakeTime >= _shakeDuration)
            {
                _shakeAmp = amplitude; _shakeDuration = duration; _shakeTime = 0;
            }
        }

        private void LateUpdate()
        {
            if (Screen.width != _lastW || Screen.height != _lastH || Screen.safeArea != _lastSafe) Refit();
            if (_shakeTime < _shakeDuration)
            {
                _shakeTime += Time.unscaledDeltaTime;
                float k = 1 - Mathf.Clamp01(_shakeTime / _shakeDuration);
                float t = Time.unscaledTime * 40f;
                Vector3 off = new Vector3(Mathf.PerlinNoise(t, 0.3f) - 0.5f, Mathf.PerlinNoise(0.7f, t) - 0.5f, 0) * 2f * _shakeAmp * k * k;
                transform.position = _basePos + transform.rotation * off;
            }
            else transform.position = _basePos;
        }

        private static bool RayToPlane(Ray ray, float z, out Vector3 hit)
        {
            hit = Vector3.zero;
            if (Mathf.Abs(ray.direction.z) < 1e-5f) return false;
            float t = (z - ray.origin.z) / ray.direction.z;
            if (t < 0) return false;
            hit = ray.origin + ray.direction * t;
            return true;
        }

        /// <summary>Board position under a screen point (read just above the planks).</summary>
        public Vector2 ScreenToWorld(Vector2 screen)
        {
            Vector3 p;
            if (RayToPlane(Cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0)), TapPlaneZ, out p)) return new Vector2(p.x, p.y);
            return Vector2.zero;
        }

        public Vector2 WorldToScreen(Vector3 world)
        {
            Vector3 s = Cam.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }
    }
}
