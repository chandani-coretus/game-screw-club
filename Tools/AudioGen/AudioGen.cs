// Screw Club - placeholder sound effects and music, synthesised from scratch.
//   AudioGen.exe <outDir>
// Writes 16-bit mono WAV files. These are clean, usable PLACEHOLDERS; the final sound list
// is in Docs/ArtAndAudioNeeds.md.

using System;
using System.Collections.Generic;
using System.IO;

namespace ScrewClub.AudioGen
{
    public static class Program
    {
        const int Rate = 44100;
        static Random rng = new Random(7);

        public static int Main(string[] args)
        {
            string dir = args.Length > 0 ? args[0] : ".";
            Directory.CreateDirectory(dir);
            Save(dir, "sfx_screw_out", ScrewOut());
            Save(dir, "sfx_screw_in", ScrewIn());
            Save(dir, "sfx_tap_blocked", Blocked());
            Save(dir, "sfx_creak", Creak());
            Save(dir, "sfx_thud", Thud());
            Save(dir, "sfx_whoosh", Whoosh(0.42f, 300, 2400));
            Save(dir, "sfx_button", Button());
            Save(dir, "sfx_combo", Chime(new float[] { 784, 988, 1175 }, 0.07f, 0.9f));
            Save(dir, "sfx_star", Sparkle());
            Save(dir, "sfx_coin", Coin());
            Save(dir, "sfx_win", Win());
            Save(dir, "sfx_popup", Popup());
            Save(dir, "sfx_tick", Tick());
            Save(dir, "sfx_time_up", TimeUp());
            Save(dir, "sfx_spark", Spark());
            SaveRate(dir, "music_game", Music(84, 0), 22050);
            SaveRate(dir, "music_home", Music(96, 1), 22050);
            Console.WriteLine("Audio written to " + dir);
            return 0;
        }

        // ------------------------------------------------------------------ helpers

        static float[] Buf(float seconds) { return new float[(int)(seconds * Rate)]; }
        static float Noise() { return (float)(rng.NextDouble() * 2 - 1); }
        static float Env(float t, float attack, float decay) { return t < attack ? t / attack : (float)Math.Exp(-(t - attack) / decay); }

        static void Add(float[] dst, float[] src, int offset, float gain)
        {
            for (int i = 0; i < src.Length; i++)
            {
                int j = i + offset;
                if (j >= 0 && j < dst.Length) dst[j] += src[i] * gain;
            }
        }

        /// <summary>Biquad band-pass (constant skirt gain).</summary>
        static float[] BandPass(float[] x, float freq, float q)
        {
            double w0 = 2 * Math.PI * freq / Rate, alpha = Math.Sin(w0) / (2 * q);
            double b0 = alpha, b1 = 0, b2 = -alpha, a0 = 1 + alpha, a1 = -2 * Math.Cos(w0), a2 = 1 - alpha;
            return Biquad(x, b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
        }

        static float[] LowPass(float[] x, float freq, float q)
        {
            double w0 = 2 * Math.PI * freq / Rate, alpha = Math.Sin(w0) / (2 * q), cs = Math.Cos(w0);
            double b0 = (1 - cs) / 2, b1 = 1 - cs, b2 = (1 - cs) / 2, a0 = 1 + alpha, a1 = -2 * cs, a2 = 1 - alpha;
            return Biquad(x, b0 / a0, b1 / a0, b2 / a0, a1 / a0, a2 / a0);
        }

        static float[] Biquad(float[] x, double b0, double b1, double b2, double a1, double a2)
        {
            var y = new float[x.Length];
            double x1 = 0, x2 = 0, y1 = 0, y2 = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double v = b0 * x[i] + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
                x2 = x1; x1 = x[i]; y2 = y1; y1 = v;
                y[i] = (float)v;
            }
            return y;
        }

        static void Normalize(float[] x, float peak)
        {
            float m = 0;
            foreach (float v in x) m = Math.Max(m, Math.Abs(v));
            if (m <= 0) return;
            for (int i = 0; i < x.Length; i++) x[i] *= peak / m;
        }

        static void FadeOut(float[] x, float seconds)
        {
            int n = Math.Min(x.Length, (int)(seconds * Rate));
            for (int i = 0; i < n; i++) x[x.Length - 1 - i] *= i / (float)n;
        }

        // A short metallic "tick" (screw thread click)
        static float[] Click(float freq, float dur, float bright)
        {
            var b = Buf(dur);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float e = (float)Math.Exp(-t / (dur * 0.18f));
                b[i] = e * ((float)Math.Sin(2 * Math.PI * freq * t) * 0.6f + (float)Math.Sin(2 * Math.PI * freq * 2.71 * t) * 0.3f * bright + Noise() * 0.25f * bright);
            }
            return b;
        }

        // Marimba-like mallet note
        static float[] Mallet(float freq, float dur, float decay)
        {
            var b = Buf(dur);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float e = Env(t, 0.002f, decay);
                float s = (float)(Math.Sin(2 * Math.PI * freq * t) + 0.35 * Math.Sin(2 * Math.PI * freq * 4 * t) * Math.Exp(-t / (decay * 0.15)) + 0.12 * Math.Sin(2 * Math.PI * freq * 10 * t) * Math.Exp(-t / 0.01));
                b[i] = s * e;
            }
            return b;
        }

        // Bell with inharmonic partials
        static float[] Bell(float freq, float dur, float decay)
        {
            var b = Buf(dur);
            float[] ratio = { 1, 2.76f, 5.4f, 8.93f };
            float[] amp = { 1, 0.45f, 0.25f, 0.12f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float s = 0;
                for (int k = 0; k < ratio.Length; k++) s += amp[k] * (float)(Math.Sin(2 * Math.PI * freq * ratio[k] * t) * Math.Exp(-t / (decay / (1 + k * 0.8))));
                b[i] = s * Math.Min(1, t / 0.002f);
            }
            return b;
        }

        // Plucked string (Karplus-Strong)
        static float[] Pluck(float freq, float dur, float damping)
        {
            var b = Buf(dur);
            int n = Math.Max(2, (int)(Rate / freq));
            var ring = new float[n];
            for (int i = 0; i < n; i++) ring[i] = Noise() * 0.8f;
            int p = 0;
            float last = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float v = ring[p];
                float nv = (v + last) * 0.5f * damping;
                last = v;
                ring[p] = nv;
                p = (p + 1) % n;
                b[i] = v;
            }
            return LowPass(b, 3800, 0.7f);
        }

        // ------------------------------------------------------------------ effects

        static float[] ScrewOut()
        {
            var b = Buf(0.5f);
            for (int k = 0; k < 9; k++)
            {
                float t = k * 0.045f * (1 - k * 0.04f);
                Add(b, Click(2400 + k * 160, 0.04f, 0.8f), (int)(t * Rate), 0.6f - k * 0.03f);
            }
            // squeak rising
            var sq = Buf(0.35f);
            for (int i = 0; i < sq.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 900 + 1400 * t / 0.35f;
                sq[i] = (float)Math.Sin(2 * Math.PI * f * t) * Env(t, 0.05f, 0.12f) * 0.18f;
            }
            Add(b, sq, (int)(0.05f * Rate), 1);
            Normalize(b, 0.8f);
            return b;
        }

        static float[] ScrewIn()
        {
            var b = Buf(0.55f);
            for (int k = 0; k < 8; k++)
            {
                float t = k * 0.04f;
                Add(b, Click(3000 - k * 170, 0.035f, 0.7f), (int)(t * Rate), 0.55f);
            }
            Add(b, Bell(1760, 0.3f, 0.12f), (int)(0.34f * Rate), 0.35f); // final tight "tink"
            Add(b, Click(900, 0.06f, 0.3f), (int)(0.34f * Rate), 0.5f);
            Normalize(b, 0.8f);
            return b;
        }

        static float[] Blocked()
        {
            var b = Buf(0.18f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                b[i] = (float)(Math.Sin(2 * Math.PI * 220 * t) * 0.8 + Math.Sin(2 * Math.PI * 340 * t) * 0.3) * (float)Math.Exp(-t / 0.035) + Noise() * 0.2f * (float)Math.Exp(-t / 0.008);
            }
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Creak()
        {
            var b = Buf(0.8f);
            double phase = 0;
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 95 + 40 * (float)Math.Sin(t * 5.3) + 15 * Noise();
                phase += f / Rate;
                // stick-slip pulses
                float pulse = (float)(phase % 1.0 < 0.08 ? 1 : 0);
                float env = (float)Math.Sin(Math.PI * Math.Min(1, t / 0.8)) * (0.6f + 0.4f * (float)Math.Sin(t * 17));
                b[i] = pulse * env;
            }
            b = BandPass(b, 900, 3.5f);
            float[] b2 = BandPass(b, 1800, 5);
            for (int i = 0; i < b.Length; i++) b[i] = b[i] + b2[i] * 0.6f;
            Normalize(b, 0.55f);
            FadeOut(b, 0.1f);
            return b;
        }

        static float[] Thud()
        {
            var b = Buf(0.55f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = i / (float)Rate;
                float f = 110 * (float)Math.Exp(-t / 0.12) + 45;
                b[i] = (float)Math.Sin(2 * Math.PI * f * t) * (float)Math.Exp(-t / 0.14);
            }
            var n = Buf(0.2f);
            for (int i = 0; i < n.Length; i++) n[i] = Noise() * (float)Math.Exp(-i / (float)Rate / 0.03);
            n = LowPass(n, 900, 0.8f);
            Add(b, n, 0, 0.9f);
            Add(b, Mallet(180, 0.3f, 0.05f), 0, 0.3f); // woody knock
            Normalize(b, 0.9f);
            return b;
        }

        static float[] Whoosh(float dur, float f0, float f1)
        {
            var b = Buf(dur);
            for (int i = 0; i < b.Length; i++) b[i] = Noise();
            var y = new float[b.Length];
            // sweep: process in chunks with changing band-pass
            int chunk = 512;
            for (int s = 0; s < b.Length; s += chunk)
            {
                float t = s / (float)b.Length;
                float f = f0 + (f1 - f0) * (float)Math.Sin(t * Math.PI);
                var part = new float[Math.Min(chunk * 2, b.Length - s)];
                Array.Copy(b, s, part, 0, part.Length);
                part = BandPass(part, f, 1.2f);
                for (int i = 0; i < Math.Min(chunk, part.Length); i++) y[s + i] = part[i] * (float)Math.Sin(Math.PI * Math.Min(1, (s + i) / (float)b.Length));
            }
            Normalize(y, 0.5f);
            return y;
        }

        static float[] Button()
        {
            var b = Mallet(660, 0.18f, 0.04f);
            Add(b, Click(1500, 0.02f, 0.4f), 0, 0.4f);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Chime(float[] notes, float gap, float dur)
        {
            var b = Buf(dur + gap * notes.Length);
            for (int k = 0; k < notes.Length; k++) Add(b, Bell(notes[k], dur, 0.35f), (int)(k * gap * Rate), 0.5f);
            Normalize(b, 0.75f);
            return b;
        }

        static float[] Sparkle()
        {
            var b = Buf(0.7f);
            float[] f = { 1568, 2093, 2637, 3136 };
            for (int k = 0; k < f.Length; k++) Add(b, Bell(f[k], 0.5f, 0.18f), (int)(k * 0.05f * Rate), 0.4f);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Coin()
        {
            var b = Buf(0.45f);
            Add(b, Bell(1318, 0.3f, 0.1f), 0, 0.5f);
            Add(b, Bell(1976, 0.35f, 0.14f), (int)(0.07f * Rate), 0.5f);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Win()
        {
            var b = Buf(2.2f);
            float[] mel = { 523.25f, 659.25f, 783.99f, 1046.5f, 987.77f, 1046.5f };
            float[] at = { 0, 0.14f, 0.28f, 0.42f, 0.66f, 0.8f };
            for (int k = 0; k < mel.Length; k++)
            {
                Add(b, Mallet(mel[k], 1.2f, k == mel.Length - 1 ? 0.6f : 0.25f), (int)(at[k] * Rate), 0.45f);
                Add(b, Bell(mel[k] * 2, 0.8f, 0.3f), (int)(at[k] * Rate), 0.12f);
            }
            // soft chord under the last note
            foreach (float f in new float[] { 261.63f, 329.63f, 392f })
                Add(b, Mallet(f, 1.4f, 0.7f), (int)(0.8f * Rate), 0.22f);
            Normalize(b, 0.85f);
            FadeOut(b, 0.3f);
            return b;
        }

        static float[] Popup()
        {
            var b = Whoosh(0.22f, 600, 3000);
            Add(b, Mallet(880, 0.12f, 0.03f), (int)(0.1f * Rate), 0.3f);
            Normalize(b, 0.5f);
            return b;
        }

        static float[] Tick()
        {
            var b = Click(1800, 0.06f, 0.5f);
            Normalize(b, 0.5f);
            return b;
        }

        static float[] TimeUp()
        {
            var b = Buf(1.2f);
            Add(b, Mallet(659.25f, 0.8f, 0.3f), 0, 0.5f);
            Add(b, Mallet(523.25f, 0.9f, 0.4f), (int)(0.22f * Rate), 0.5f);
            Add(b, Mallet(392f, 1.0f, 0.5f), (int)(0.44f * Rate), 0.5f);
            Normalize(b, 0.7f);
            return b;
        }

        static float[] Spark()
        {
            var b = Buf(0.15f);
            for (int i = 0; i < b.Length; i++) b[i] = Noise() * (float)Math.Exp(-i / (float)Rate / 0.02);
            b = BandPass(b, 5000, 2);
            Normalize(b, 0.4f);
            return b;
        }

        // ------------------------------------------------------------------ music

        /// <summary>Gentle looping tune: plucked melody over soft mallet chords (C major pentatonic).</summary>
        static float[] Music(int bpm, int variant)
        {
            float beat = 60f / bpm;
            int bars = 16;
            float total = bars * 4 * beat;
            var b = Buf(total);
            // chords: I - vi - IV - V (variant 1: I - IV - vi - V)
            float[][] chords = variant == 0
                ? new[] { new[] { 261.63f, 329.63f, 392f }, new[] { 220f, 261.63f, 329.63f }, new[] { 174.61f, 220f, 261.63f }, new[] { 196f, 246.94f, 293.66f } }
                : new[] { new[] { 261.63f, 329.63f, 392f }, new[] { 174.61f, 220f, 261.63f }, new[] { 220f, 261.63f, 329.63f }, new[] { 196f, 246.94f, 293.66f } };
            float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880f, 1046.5f };
            var r = new Random(variant == 0 ? 11 : 23);
            var tails = new List<KeyValuePair<int, float[]>>();
            for (int bar = 0; bar < bars; bar++)
            {
                float[] ch = chords[bar % 4];
                // soft chord on beats 1 and 3
                for (int beatN = 0; beatN < 4; beatN += 2)
                {
                    int at = (int)((bar * 4 + beatN) * beat * Rate);
                    foreach (float f in ch) tails.Add(new KeyValuePair<int, float[]>(at, Scale(Mallet(f, beat * 2.2f, beat * 0.9f), 0.1f)));
                    tails.Add(new KeyValuePair<int, float[]>(at, Scale(Pluck(ch[0] / 2, beat * 2, 0.996f), 0.22f)));
                }
                // melody: eighth-note plucks following a gentle random walk
                int idx = 2;
                for (int e = 0; e < 8; e++)
                {
                    bool play = r.NextDouble() < (e % 2 == 0 ? 0.8 : 0.35);
                    if (bar % 4 == 3 && e > 4) play = false; // breathe at phrase ends
                    if (!play) continue;
                    idx = Math.Max(0, Math.Min(scale.Length - 1, idx + r.Next(-2, 3)));
                    int at = (int)((bar * 4 + e * 0.5f) * beat * Rate);
                    tails.Add(new KeyValuePair<int, float[]>(at, Scale(Pluck(scale[idx], beat * 1.5f, 0.995f), 0.28f)));
                }
            }
            // mix with wrap-around so the loop is seamless
            foreach (var t in tails)
                for (int i = 0; i < t.Value.Length; i++) b[(t.Key + i) % b.Length] += t.Value[i];
            Normalize(b, 0.6f);
            return b;
        }

        static float[] Scale(float[] x, float g) { for (int i = 0; i < x.Length; i++) x[i] *= g; return x; }

        // ------------------------------------------------------------------ WAV writing

        // every sound effect ends with a 10 ms fade, so none stops with a click
        // (test round 4: sfx_screw_in and sfx_time_up ended at about -22 dB). Music is not faded: it loops.
        static void Save(string dir, string name, float[] data) { FadeOut(data, 0.01f); SaveRate(dir, name, data, Rate); }

        static void SaveRate(string dir, string name, float[] data, int outRate)
        {
            float[] d = data;
            if (outRate != Rate)
            {
                int n = (int)((long)data.Length * outRate / Rate);
                d = new float[n];
                for (int i = 0; i < n; i++)
                {
                    double src = i * (double)Rate / outRate;
                    int a = (int)src;
                    float f = (float)(src - a);
                    float v0 = data[Math.Min(a, data.Length - 1)], v1 = data[Math.Min(a + 1, data.Length - 1)];
                    d[i] = v0 + (v1 - v0) * f;
                }
            }
            string file = Path.Combine(dir, name + ".wav");
            using (var w = new BinaryWriter(File.Create(file)))
            {
                int bytes = d.Length * 2;
                w.Write(new[] { 'R', 'I', 'F', 'F' }); w.Write(36 + bytes);
                w.Write(new[] { 'W', 'A', 'V', 'E' });
                w.Write(new[] { 'f', 'm', 't', ' ' }); w.Write(16); w.Write((short)1); w.Write((short)1);
                w.Write(outRate); w.Write(outRate * 2); w.Write((short)2); w.Write((short)16);
                w.Write(new[] { 'd', 'a', 't', 'a' }); w.Write(bytes);
                foreach (float v in d)
                {
                    int s = (int)Math.Round(Math.Max(-1, Math.Min(1, v)) * 32000);
                    w.Write((short)s);
                }
            }
        }
    }
}
