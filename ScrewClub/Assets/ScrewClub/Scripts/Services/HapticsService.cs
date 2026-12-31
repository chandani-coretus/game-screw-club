// Screw Club - vibration where the device supports it.
// Android: short vibrations through the system Vibrator (amplitude control on Android 8+).
// iOS: light/medium/heavy taps through a tiny native helper (Plugins/iOS/ScrewClubHaptics.mm).

using System;
using UnityEngine;
#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace ScrewClub.Services
{
    public enum Haptic { Light = 0, Medium = 1, Heavy = 2 }

    public sealed class HapticsService
    {
        private readonly SaveService _save;
        private float _last;

#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void ScrewClub_Haptic(int style);
#endif

#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject _vibrator;
        private int _sdk;
        private bool _androidReady, _androidFailed;
#endif

        public HapticsService(SaveService save)
        {
            _save = save;
        }

        public void Play(Haptic kind)
        {
            if (_save != null && !_save.Data.vibration) return;
            if (Time.unscaledTime - _last < 0.04f) return; // don't buzz continuously
            _last = Time.unscaledTime;
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: haptic " + kind);
#if UNITY_IOS && !UNITY_EDITOR
            try { ScrewClub_Haptic((int)kind); } catch (Exception) { }
#elif UNITY_ANDROID && !UNITY_EDITOR
            PlayAndroid(kind);
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private void PlayAndroid(Haptic kind)
        {
            if (_androidFailed) return;
            try
            {
                if (!_androidReady)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        _vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        _sdk = version.GetStatic<int>("SDK_INT");
                    _androidReady = true;
                }
                long ms = kind == Haptic.Light ? 12 : (kind == Haptic.Medium ? 22 : 40);
                int amp = kind == Haptic.Light ? 60 : (kind == Haptic.Medium ? 140 : 255);
                if (_sdk >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, amp))
                        _vibrator.Call("vibrate", effect);
                }
                else _vibrator.Call("vibrate", ms);
            }
            catch (Exception)
            {
                _androidFailed = true;
                Handheld.Vibrate(); // also makes Unity add the VIBRATE permission to the Android build
            }
        }
#endif
    }
}
