using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>Generates the ambience loops and the elevator ding at startup, so no audio files ship.</summary>
    public static class ProceduralAudio
    {
        const int Rate = 22050;

        public static AudioClip CityStreet(float seconds = 12f)
        {
            var rng = new System.Random(11);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float brown = 0f, rumble = 0f;
            for (int i = 0; i < n; i++)
            {
                float white = (float)(rng.NextDouble() * 2 - 1);
                brown = (brown + 0.02f * white) / 1.02f;
                rumble += (white - rumble) * 0.004f;
                float t = (float)i / Rate;
                float swell = 0.75f + 0.25f * Mathf.Sin(t * 0.7f) * Mathf.Sin(t * 0.23f + 1f);
                data[i] = (brown * 3.2f + rumble * 6f) * swell;
            }
            AddHorn(data, 2.4f, 0.6f, 311f, 392f, 0.05f);
            AddHorn(data, 7.9f, 0.35f, 349f, 440f, 0.035f);
            AddHorn(data, 8.4f, 0.25f, 349f, 440f, 0.03f);
            return Finish("CityStreet", data);
        }

        public static AudioClip InteriorHum(float seconds = 8f)
        {
            var rng = new System.Random(5);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.01f;
                data[i] = Mathf.Sin(2f * Mathf.PI * 60f * t) * 0.03f + Mathf.Sin(2f * Mathf.PI * 120f * t) * 0.012f + lp * 0.5f;
            }
            return Finish("InteriorHum", data);
        }

        public static AudioClip Wind(float seconds = 14f)
        {
            var rng = new System.Random(23);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float a = 0f, b = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float white = (float)(rng.NextDouble() * 2 - 1);
                float gust = 0.45f + 0.55f * Mathf.Pow(0.5f + 0.5f * Mathf.Sin(t * 0.9f + Mathf.Sin(t * 0.31f) * 2f), 2f);
                float cutoff = 0.02f + 0.06f * gust;
                a += (white - a) * cutoff;
                b += (a - b) * cutoff;
                data[i] = (a - b) * 4.5f * gust;
            }
            return Finish("Wind", data);
        }

        public static AudioClip ElevatorMotor(float seconds = 6f)
        {
            var rng = new System.Random(3);
            int n = (int)(seconds * Rate);
            var data = new float[n];
            float lp = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                lp += ((float)(rng.NextDouble() * 2 - 1) - lp) * 0.03f;
                data[i] = Mathf.Sin(2f * Mathf.PI * 92f * t) * 0.06f + Mathf.Sin(2f * Mathf.PI * 740f * t) * 0.006f + lp * 0.35f;
            }
            return Finish("ElevatorMotor", data);
        }

        public static AudioClip Ding()
        {
            int n = (int)(1.6f * Rate);
            var data = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Exp(-t * 3.2f) * Mathf.Clamp01(t * 400f);
                data[i] = env * (Mathf.Sin(2f * Mathf.PI * 1046.5f * t) * 0.5f + Mathf.Sin(2f * Mathf.PI * 2093f * t) * 0.15f + Mathf.Sin(2f * Mathf.PI * 1568f * t) * 0.12f);
            }
            var clip = AudioClip.Create("Ding", n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static void AddHorn(float[] data, float start, float length, float f1, float f2, float gain)
        {
            int s = (int)(start * Rate);
            int n = (int)(length * Rate);
            for (int i = 0; i < n && s + i < data.Length; i++)
            {
                float t = (float)i / Rate;
                float env = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((length - t) * 20f);
                float saw1 = 2f * (t * f1 % 1f) - 1f;
                float saw2 = 2f * (t * f2 % 1f) - 1f;
                data[s + i] += (saw1 + saw2) * gain * env;
            }
        }

        /// <summary>Crossfades the tail into the head so the clip loops seamlessly, then normalizes.</summary>
        static AudioClip Finish(string name, float[] data)
        {
            int fade = Rate / 2;
            for (int i = 0; i < fade; i++)
            {
                float w = (float)i / fade;
                data[i] = data[i] * w + data[data.Length - fade + i] * (1f - w);
            }
            int length = data.Length - fade;
            float peak = 0.0001f;
            for (int i = 0; i < length; i++) peak = Mathf.Max(peak, Mathf.Abs(data[i]));
            float scale = 0.8f / peak;
            var trimmed = new float[length];
            for (int i = 0; i < length; i++) trimmed[i] = data[i] * scale;

            var clip = AudioClip.Create(name, length, 1, Rate, false);
            clip.SetData(trimmed, 0);
            return clip;
        }
    }
}
