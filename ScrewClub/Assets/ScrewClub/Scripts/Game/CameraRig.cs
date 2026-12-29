// Screw Club - fits the puzzle into the free screen area (between the top bar and the bottom area,
// inside the notch-safe area), keeps the workshop background covering the screen, and shakes.

using UnityEngine;

namespace ScrewClub.Game
{
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        public Camera Cam { get; private set; }
        private Vector3 _basePos;
        private float _shakeTime, _shakeDuration, _shakeAmp;
        private SpriteRenderer _background;
        private Rect _frame;
        private float _topPx, _bottomPx;
        private bool _hasFrame;
        private int _lastW, _lastH;
        private Rect _lastSafe;

        private void Awake()
        {
            Cam = GetComponent<Camera>();
            Cam.orthographic = true;
            Cam.orthographicSize = 8;
            Cam.clearFlags = CameraClearFlags.SolidColor;
            Cam.backgroundColor = new Color32(70, 44, 28, 255);
            Cam.nearClipPlane = 0.1f;
            Cam.farClipPlane = 100f;
            transform.position = new Vector3(0, 0, -10);
            _basePos = transform.position;

            var bg = new GameObject("Background");
            bg.transform.SetParent(transform, false);
            bg.transform.localPosition = new Vector3(0, 0, 40);
            _background = bg.AddComponent<SpriteRenderer>();
            _background.sprite = GameAssets.Sprite("bg_workshop");
            _background.sharedMaterial = GameAssets.SpriteMaterial;
            _background.sortingOrder = -1000;
        }

        public void SetBackground(string sprite, bool visible)
        {
            _background.sprite = GameAssets.Sprite(sprite);
            _background.enabled = visible;
            CoverScreen();
        }

        /// <summary>
        /// Show the world rectangle 'frame' as large as possible inside the safe area, leaving
        /// topPx and bottomPx (screen pixels) free for the interface.
        /// </summary>
        public void Fit(Rect frame, float topPx, float bottomPx)
        {
            _frame = frame; _topPx = topPx; _bottomPx = bottomPx; _hasFrame = true;
            Refit();
        }

        private void Refit()
        {
            _lastW = Screen.width; _lastH = Screen.height; _lastSafe = Screen.safeArea;
            if (!_hasFrame) { CoverScreen(); return; }
            // the interface scale depends on the screen size: re-read the space the bars need
            if (GameRoot.I != null && GameRoot.I.UI != null) { _topPx = GameRoot.I.UI.TopReservedPx; _bottomPx = GameRoot.I.UI.BottomReservedPx; }
            Rect safe = Screen.safeArea;
            float pad = Screen.width * 0.035f;
            float availL = safe.xMin + pad, availR = safe.xMax - pad;
            float availB = safe.yMin + _bottomPx, availT = safe.yMax - _topPx;
            float availW = Mathf.Max(50, availR - availL), availH = Mathf.Max(50, availT - availB);
            float unitsPerPx = Mathf.Max(_frame.width / availW, _frame.height / availH);
            Cam.orthographicSize = Screen.height * unitsPerPx * 0.5f;
            float availCx = (availL + availR) * 0.5f, availCy = (availB + availT) * 0.5f;
            float camX = _frame.center.x - (availCx - Screen.width * 0.5f) * unitsPerPx;
            float camY = _frame.center.y - (availCy - Screen.height * 0.5f) * unitsPerPx;
            _basePos = new Vector3(camX, camY, -10);
            transform.position = _basePos;
            CoverScreen();
        }

        private void CoverScreen()
        {
            if (_background == null || _background.sprite == null) return;
            float h = Cam.orthographicSize * 2, w = h * Cam.aspect;
            Vector2 size = _background.sprite.bounds.size;
            float k = Mathf.Max(w / size.x, h / size.y) * 1.04f;
            _background.transform.localScale = new Vector3(k, k, 1);
        }

        /// <summary>World position of the bottom edge of the screen (for planks falling out of view).</summary>
        public float BottomY { get { return _basePos.y - Cam.orthographicSize; } }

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
                transform.position = _basePos + off;
            }
            else transform.position = _basePos;
        }

        public Vector2 ScreenToWorld(Vector2 screen)
        {
            Vector3 w = Cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10));
            return new Vector2(w.x, w.y);
        }

        public Vector2 WorldToScreen(Vector3 world)
        {
            Vector3 s = Cam.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }
    }
}
