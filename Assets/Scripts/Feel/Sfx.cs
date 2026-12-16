using System.Collections.Generic;
using UnityEngine;

namespace ThirteenthNight.Feel
{
    // Placeholder sound effects synthesized in code (no audio files yet).
    // Each name is a slot to swap for a real sound later:
    //   glint (attack cue), clash (pitch rises with each clash won), whoosh, hit, flinch,
    //   blocked (plain hit on the clash-only yellow part), break, execute.
    // Statics are checked for destroyed objects (Unity null) on use, so they survive play-mode restarts safely.
    [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
    public static class Sfx
    {
        const int Rate = 44100;
        static readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        static AudioSource[] pool;
        static int next;

        public static void Play(string name, float volume = 1f, float pitch = 1f)
        {
            if (pool == null || pool[0] == null)
            {
                var go = new GameObject("Sfx");
                pool = new AudioSource[8];
                for (int i = 0; i < pool.Length; i++)
                {
                    pool[i] = go.AddComponent<AudioSource>();
                    pool[i].playOnAwake = false;
                    pool[i].spatialBlend = 0f;
                }
            }
            var clip = Get(name);
            if (clip == null) return;
            var src = pool[next];
            next = (next + 1) % pool.Length;
            src.pitch = pitch;
            src.PlayOneShot(clip, volume);
        }

        static AudioClip Get(string name)
        {
            if (clips.TryGetValue(name, out var c) && c != null) return c;
            float[] data = name switch
            {
                "glint" => Metal(0.3f, new[] { 2650f, 3980f, 5300f }, new[] { 1f, 0.5f, 0.25f }, 14f, 0.002f, 0f),
                "clash" => Metal(0.55f, new[] { 1870f, 2490f, 3350f, 4520f, 6100f }, new[] { 1f, 0.7f, 0.55f, 0.4f, 0.25f }, 8f, 0.001f, 0.35f),
                "whoosh" => Whoosh(0.16f),
                "hit" => Thump(0.3f, 120f, 55f, 0.5f),
                "flinch" => Thump(0.14f, 260f, 140f, 0.35f),
                "blocked" => Thump(0.1f, 420f, 380f, 0.15f),
                "break" => Break(0.7f),
                "execute" => Execute(1.2f),
                _ => null
            };
            if (data == null) return null;
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            clips[name] = clip;
            return clip;
        }

        static float[] Metal(float len, float[] freqs, float[] amps, float decay, float attack, float noise)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(7);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Min(1f, t / attack);
                float s = 0f;
                for (int k = 0; k < freqs.Length; k++)
                    s += amps[k] * Mathf.Sin(2f * Mathf.PI * freqs[k] * t) * Mathf.Exp(-t * decay * (1f + k * 0.35f));
                float burst = noise * (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 90f);
                d[i] = (s * env * 0.32f) + burst;
            }
            return d;
        }

        static float[] Whoosh(float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(3);
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / n;
                float cutoff = Mathf.Lerp(0.05f, 0.35f, Mathf.Sin(t * Mathf.PI));
                lp += cutoff * ((float)(rng.NextDouble() * 2 - 1) - lp);
                d[i] = lp * Mathf.Sin(t * Mathf.PI) * 0.6f;
            }
            return d;
        }

        static float[] Thump(float len, float f0, float f1, float noise)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(5);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float f = Mathf.Lerp(f0, f1, t / len);
                phase += 2f * Mathf.PI * f / Rate;
                float body = Mathf.Sin(phase) * Mathf.Exp(-t * 14f);
                float n0 = noise * (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 45f);
                d[i] = (body * 0.7f + n0) * 0.8f;
            }
            return d;
        }

        static float[] Break(float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var rng = new System.Random(11);
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float f = Mathf.Lerp(420f, 90f, t / len);
                phase += 2f * Mathf.PI * f / Rate;
                float saw = (phase / Mathf.PI % 2f) - 1f;
                d[i] = (saw * 0.25f + (float)(rng.NextDouble() * 2 - 1) * 0.15f) * Mathf.Exp(-t * 4f);
            }
            return d;
        }

        static float[] Execute(float len)
        {
            int n = (int)(len * Rate);
            var d = new float[n];
            var metal = Metal(len, new[] { 1240f, 1660f, 2230f, 3010f }, new[] { 1f, 0.7f, 0.5f, 0.3f }, 4f, 0.001f, 0.5f);
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float boom = Mathf.Sin(2f * Mathf.PI * 52f * t) * Mathf.Exp(-t * 3f);
                d[i] = boom * 0.7f + metal[i] * 0.8f;
            }
            return d;
        }
    }
}
