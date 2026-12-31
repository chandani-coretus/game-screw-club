// Screw Club - sound effects and music. Clips live in Resources/Audio (placeholders for now).

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace ScrewClub.Services
{
    public sealed class AudioService : MonoBehaviour
    {
        private readonly List<AudioSource> _sfx = new List<AudioSource>();
        private AudioSource _music, _musicFade;
        private readonly Dictionary<string, AudioClip> _clips = new Dictionary<string, AudioClip>();
        private readonly Dictionary<string, float> _lastPlayed = new Dictionary<string, float>();
        private SaveService _save;
        private string _currentMusic;

        public void Init(SaveService save)
        {
            _save = save;
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _sfx.Add(s);
            }
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true; _music.playOnAwake = false; _music.volume = 0;
            _musicFade = gameObject.AddComponent<AudioSource>();
            _musicFade.loop = true; _musicFade.playOnAwake = false; _musicFade.volume = 0;
        }

        private AudioClip Clip(string name)
        {
            AudioClip c;
            if (_clips.TryGetValue(name, out c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning("Screw Club: missing sound Resources/Audio/" + name);
            _clips[name] = c;
            return c;
        }

        /// <summary>Plays a sound effect. Very fast repeats of the same sound are skipped to avoid noise.</summary>
        public void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (_save != null && !_save.Data.sound) return;
            AudioClip c = Clip(name);
            if (c == null) return;
            float last;
            if (_lastPlayed.TryGetValue(name, out last) && Time.unscaledTime - last < 0.03f) return;
            _lastPlayed[name] = Time.unscaledTime;
            AudioSource free = null;
            foreach (AudioSource s in _sfx) if (!s.isPlaying) { free = s; break; }
            if (free == null) free = _sfx[0];
            free.clip = c;
            free.volume = volume;
            free.pitch = pitch;
            free.Play();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: sfx " + name + " pitch " + pitch.ToString("0.00"));
        }

        public void PlayMusic(string name)
        {
            _currentMusic = name;
            if (_save != null && !_save.Data.music) { StopMusic(); return; }
            AudioClip c = Clip(name);
            if (c == null) return;
            if (_music.clip == c && _music.isPlaying) return;
            // cross-fade: old track to the fade source, new track fades in
            AudioSource tmp = _musicFade; _musicFade = _music; _music = tmp;
            _music.clip = c;
            _music.volume = 0;
            _music.Play();
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: music " + name + " loop " + _music.loop);
            StopAllCoroutines();
            StartCoroutine(Fade(_music, 0.35f, 1.2f));
            StartCoroutine(Fade(_musicFade, 0f, 0.8f));
        }

        public void StopMusic()
        {
            if (Debug.isDebugBuild) Debug.Log("Screw Club test: music stop");
            StopAllCoroutines();
            StartCoroutine(Fade(_music, 0f, 0.4f));
            StartCoroutine(Fade(_musicFade, 0f, 0.4f));
        }

        /// <summary>Call after the music setting changed.</summary>
        public void RefreshMusic()
        {
            if (_save.Data.music && !string.IsNullOrEmpty(_currentMusic)) PlayMusic(_currentMusic);
            else StopMusic();
        }

        private IEnumerator Fade(AudioSource s, float to, float time)
        {
            float from = s.volume, t = 0;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                s.volume = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            s.volume = to;
            if (to <= 0.001f) s.Stop();
        }
    }
}
