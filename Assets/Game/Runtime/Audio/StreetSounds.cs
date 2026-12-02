using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Generates the traffic, crowd and footstep clips on first use and caches them.</summary>
    public static class StreetSounds
    {
        const int Rate = 22050;
        const int Voices = 7;

        static AudioClip engine, horn, crowd;
        static AudioClip[] footsteps;

        public static AudioClip Engine => engine != null ? engine : engine = MakeEngine();
        public static AudioClip Horn => horn != null ? horn : horn = MakeHorn();
        public static AudioClip Crowd => crowd != null ? crowd : crowd = MakeCrowd();

        public static AudioClip[] Footsteps
        {
            get
            {
                if (footsteps == null || footsteps[0] == null)
                {
                    footsteps = new AudioClip[3];
                    for (int i = 0; i < footsteps.Length; i++) footsteps[i] = MakeFootstep(i);
                }
                return footsteps;
            }
        }

        static AudioClip MakeEngine()
        {
            var rng = new System.Random(7);
            int fade = Rate / 8;
            var data = new float[Rate + fade];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float tone = 0f;
                for (int k = 1; k <= 6; k++) tone += Mathf.Sin(2f * Mathf.PI * 38f * k * t + k * 0.7f) / k;
                tone *= 0.8f + 0.2f * Mathf.Sin(2f * Mathf.PI * 19f * t);
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.08f;
                lp2 += (lp - lp2) * 0.08f;
                data[i] = tone * 0.5f + lp2 * 2.5f;
            }
            return Loop("Engine", data, fade, 0.45f);
        }

        static AudioClip MakeHorn()
        {
            const float length = 0.45f;
            int n = (int)(length * Rate);
            var data = new float[n];
            float lp = 0f, lp2 = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Clamp01(t / 0.015f) * Mathf.Clamp01((length - t) / 0.06f);
                float saw = Saw(t * 400f) + Saw(t * 403.5f) + Saw(t * 500f) + Saw(t * 496f);
                lp += (saw - lp) * 0.3f;
                lp2 += (lp - lp2) * 0.3f;
                data[i] = lp2 * env;
            }
            return Normalize("Horn", data, n, 0.55f);
        }

        static AudioClip MakeCrowd()
        {
            var rng = new System.Random(31);
            int fade = Rate / 2;
            var data = new float[4 * Rate + fade];
            for (int v = 0; v < Voices; v++)
            {
                float brightness = 0.25f + (float)rng.NextDouble() * 0.2f;
                float body = 0.03f + (float)rng.NextDouble() * 0.03f;
                float gain = 0.6f + (float)rng.NextDouble() * 0.4f;
                float lp = 0f, band = 0f, amp = 0f;
                int start = 0, end = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    if (i >= end)
                    {
                        start = i;
                        end = i + (int)(Rate / (3f + 3f * (float)rng.NextDouble()));
                        amp = rng.NextDouble() < 0.2 ? 0f : 0.3f + 0.7f * (float)rng.NextDouble();
                    }
                    float env = Mathf.Sin((float)(i - start) / (end - start) * Mathf.PI);
                    lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * brightness;
                    band += (lp - band) * body;
                    data[i] += (lp - band) * env * env * amp * gain;
                }
            }
            return Loop("Crowd", data, fade, 0.5f);
        }

        static AudioClip MakeFootstep(int variant)
        {
            var rng = new System.Random(41 + variant);
            const float length = 0.12f;
            int n = (int)(length * Rate);
            var data = new float[n];
            float pitch = 70f + 12f * variant + (float)rng.NextDouble() * 8f;
            float decay = 36f + (float)rng.NextDouble() * 10f;
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * pitch * (t - 0.75f * t * t)) * Mathf.Exp(-t * decay);
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.25f;
                float scuff = lp * Mathf.Exp(-t * 70f);
                float edges = Mathf.Clamp01(t * 1500f) * Mathf.Clamp01((length - t) * 200f);
                data[i] = (thump + scuff * 0.8f) * edges;
            }
            return Normalize("Footstep" + variant, data, n, 0.6f);
        }

        static float Saw(float cycles) => 2f * (cycles % 1f) - 1f;

        /// <summary>Crossfades the last <paramref name="fade"/> samples into the head so the clip loops seamlessly.</summary>
        static AudioClip Loop(string name, float[] data, int fade, float peak)
        {
            int length = data.Length - fade;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[length + i] * (1f - w);
            }
            return Normalize(name, data, length, peak);
        }

        static AudioClip Normalize(string name, float[] data, int length, float peak)
        {
            float max = 0.0001f;
            for (int i = 0; i < length; i++) max = Mathf.Max(max, Mathf.Abs(data[i]));
            float scale = peak / max;
            var samples = new float[length];
            for (int i = 0; i < length; i++) samples[i] = data[i] * scale;

            var clip = AudioClip.Create(name, length, 1, Rate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
