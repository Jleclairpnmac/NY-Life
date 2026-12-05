using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>
    /// The finale's score: a 32 s seamless loop of warm detuned pads (Dmaj9, Bm11, Gmaj7(#11), Asus4 resolving to A,
    /// 4 s each, twice), a soft sub, a celesta-like bell melody and a feedback-delay reverb. It is synthesised across
    /// frames within a per-frame time budget, starting a few seconds after load; <see cref="Prepare"/> lets a caller
    /// wait for it or start it sooner. Plays in 2D through the AudioSource on this object.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class EveningMusic : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] float volume = 0.5f;
        [Tooltip("Milliseconds of synthesis per frame while preparing.")]
        [SerializeField] float frameBudgetMs = 2.5f;
        [Tooltip("Start preparing this many seconds after load; negative waits for Prepare() or Play().")]
        [SerializeField] float prepareAfter = 4f;

        AudioSource source;
        AudioClip clip;
        Score score;
        float fadeFrom, fadeTo, fadeTime, fadeLength, pendingFadeIn = -1f;
        bool fading, stopWhenFaded;

        public static EveningMusic Instance { get; private set; }

        /// <summary>True once the clip exists and <see cref="Play"/> starts without delay.</summary>
        public bool Ready => clip != null;

        void Awake()
        {
            Instance = this;
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = true;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.priority = 0;
            source.volume = 0f;
        }

        IEnumerator Start()
        {
            if (prepareAfter < 0f) yield break;
            yield return new WaitForSecondsRealtime(prepareAfter);
            yield return Prepare();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (clip != null) Destroy(clip);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Instance = null;

        /// <summary>
        /// Synthesises the clip a little each frame until it is ready. Safe to call early and more than once: every
        /// caller advances the same render, and a stopped coroutine loses no work.
        /// </summary>
        public IEnumerator Prepare()
        {
            while (!Ready)
            {
                if (score == null) score = new Score();
                double end = Time.realtimeSinceStartupAsDouble + frameBudgetMs / 1000.0;
                do score.Step(1024);
                while (!score.Done && Time.realtimeSinceStartupAsDouble < end);
                if (score.Done)
                {
                    Finish();
                    yield break;
                }
                yield return null;
            }
        }

        void Finish()
        {
            if (clip != null) return;
            var data = score.Result;
            score = null;
            clip = AudioClip.Create("EveningMusic", data.Length, 1, Score.Rate, false);
            clip.SetData(data, 0);
            source.clip = clip;
            if (pendingFadeIn >= 0f) Play(pendingFadeIn);
        }

        /// <summary>Fades the loop in. If the clip is not ready yet it finishes preparing first, then fades in.</summary>
        public void Play(float fadeIn)
        {
            if (!Ready)
            {
                pendingFadeIn = Mathf.Max(0f, fadeIn);
                StartCoroutine(Prepare());
                return;
            }
            pendingFadeIn = -1f;
            if (!source.isPlaying)
            {
                source.volume = 0f;
                source.Play();
            }
            FadeTo(volume, fadeIn, false);
        }

        /// <summary>Fades out and stops.</summary>
        public void Stop(float fadeOut)
        {
            pendingFadeIn = -1f;
            if (source.isPlaying) FadeTo(0f, fadeOut, true);
        }

        void FadeTo(float target, float seconds, bool stop)
        {
            fadeFrom = source.volume;
            fadeTo = target;
            fadeTime = 0f;
            fadeLength = Mathf.Max(0f, seconds);
            stopWhenFaded = stop;
            fading = true;
        }

        void Update()
        {
            if (!fading) return;
            fadeTime += Time.unscaledDeltaTime;
            float k = fadeLength > 0f ? Mathf.Clamp01(fadeTime / fadeLength) : 1f;
            source.volume = Mathf.Lerp(fadeFrom, fadeTo, k * k * (3f - 2f * k));
            if (k < 1f) return;
            fading = false;
            if (stopWhenFaded) source.Stop();
        }

        /// <summary>
        /// The score as an incremental renderer. Notes are additive events with their own oscillator and filter state,
        /// so rendering proceeds block by block; the reverb runs on each block as it is finished. The tail past 32 s
        /// (pad releases, ringing bells, reverb) is folded back onto the start, which makes the loop seamless.
        /// </summary>
        public sealed class Score
        {
            public const int Rate = 22050;
            public const float LoopSeconds = 32f;
            const float TailSeconds = 7f;
            const int Block = 4096;
            const float TwoPi = 2f * Mathf.PI;

            enum Kind : byte { Pad, Sub, Bell }

            sealed class Note
            {
                public Kind kind;
                public int start, off, release;
                public int End => off + release;
                public float freq, amp, attack, lfo, coef;
                public float p1, p2, p3, p4, lp1, lp2;
            }

            static readonly int[][] Chords =
            {
                new[] { 50, 57, 61, 64, 66 },   // Dmaj9: D A C# E F#
                new[] { 47, 54, 57, 62, 64 },   // Bm11: B F# A D E
                new[] { 43, 50, 54, 59, 61 },   // Gmaj7(#11): G D F# B C#
                new[] { 45, 52, 57, 62, 64 },   // Asus4/A: A E A D E
            };
            static readonly int[] Roots = { 38, 35, 31, 33 };

            // Bell melody as (seconds, MIDI note, velocity); the second half answers the first an octave brighter.
            static readonly float[] Melody =
            {
                0.6f, 78, 0.8f, 1.6f, 81, 0.9f, 2.6f, 76, 0.7f, 3.4f, 78, 0.6f,
                4.6f, 74, 0.8f, 5.6f, 78, 0.85f, 6.6f, 76, 0.7f,
                8.6f, 83, 0.9f, 9.6f, 85, 0.8f, 10.6f, 78, 0.7f, 11.6f, 81, 0.6f,
                12.6f, 76, 0.8f, 13.6f, 74, 0.7f, 15f, 69, 0.55f,
                16.6f, 81, 0.85f, 17.3f, 85, 0.7f, 18f, 88, 0.9f, 19.6f, 85, 0.6f,
                20.6f, 86, 0.85f, 21.6f, 83, 0.75f, 22.6f, 81, 0.7f, 23.6f, 78, 0.6f,
                24.6f, 83, 0.85f, 25.3f, 85, 0.7f, 26f, 90, 0.8f, 27.6f, 86, 0.6f,
                28.6f, 81, 0.8f, 29.6f, 76, 0.7f, 30.4f, 73, 0.75f,
            };

            static readonly int[] CombLengths = { 743, 811, 877, 947 };
            static readonly int[] AllpassLengths = { 278, 211 };

            readonly List<Note> notes = new List<Note>();
            readonly int loopLength, total;
            readonly float[] dry, send = new float[Block];
            readonly float[][] combs, allpasses;
            readonly int[] combIndex, allpassIndex;
            readonly float[] combDamp;
            readonly float[] echo;
            int echoIndex, position;

            public bool Done { get; private set; }

            /// <summary>The finished loop (32 s, peak 0.7); null until <see cref="Done"/>.</summary>
            public float[] Result { get; private set; }

            public Score()
            {
                loopLength = (int)(LoopSeconds * Rate);
                total = loopLength + (int)(TailSeconds * Rate);
                dry = new float[total];

                const float slot = 4f;
                for (int s = 0; s < 8; s++)
                {
                    int c = s % 4;
                    float t0 = s * slot;
                    foreach (int m in Chords[c])
                    {
                        if (s == 7 && m == 62)
                        {
                            // The last bar resolves: the suspended D falls to C# halfway through.
                            AddNote(Kind.Pad, t0, slot * 0.5f, 62, 0.05f, 1.6f, 1.6f);
                            AddNote(Kind.Pad, t0 + slot * 0.5f, slot * 0.5f, 61, 0.05f, 0.9f, 2.2f);
                            continue;
                        }
                        AddNote(Kind.Pad, t0, slot, m, 0.05f, 1.6f, 2.2f);
                    }
                    if (s >= 4) AddNote(Kind.Pad, t0 + 0.5f, slot - 0.5f, Chords[c][2] + 12, 0.025f, 2f, 2.4f);
                    AddNote(Kind.Sub, t0, slot, Roots[c], 0.16f, 0.9f, 1.4f);
                }
                for (int i = 0; i + 2 < Melody.Length; i += 3)
                    AddNote(Kind.Bell, Melody[i], 2.6f, (int)Melody[i + 1], 0.11f * Melody[i + 2], 0.004f, 0.4f);

                combs = new float[CombLengths.Length][];
                combIndex = new int[CombLengths.Length];
                combDamp = new float[CombLengths.Length];
                for (int i = 0; i < combs.Length; i++) combs[i] = new float[CombLengths[i]];
                allpasses = new float[AllpassLengths.Length][];
                allpassIndex = new int[AllpassLengths.Length];
                for (int i = 0; i < allpasses.Length; i++) allpasses[i] = new float[AllpassLengths[i]];
                echo = new float[(int)(0.42f * Rate)];
            }

            /// <summary>Renders the whole loop at once (tests and tools).</summary>
            public static float[] RenderAll()
            {
                var score = new Score();
                while (!score.Done) score.Step(Block);
                return score.Result;
            }

            void AddNote(Kind kind, float at, float hold, int midi, float amp, float attack, float release)
            {
                int start = (int)(at * Rate);
                notes.Add(new Note
                {
                    kind = kind, start = start, off = start + (int)(hold * Rate), release = (int)(release * Rate),
                    freq = 440f * Mathf.Pow(2f, (midi - 69) / 12f), amp = amp, attack = attack, lfo = notes.Count * 0.37f,
                });
            }

            /// <summary>Renders up to <paramref name="samples"/> more samples (at most 4096).</summary>
            public void Step(int samples)
            {
                if (Done) return;
                int a = position, b = Mathf.Min(total, position + Mathf.Clamp(samples, 1, Block));
                System.Array.Clear(send, 0, b - a);
                foreach (var n in notes)
                    if (n.End > a && n.start < b) Render(n, Mathf.Max(a, n.start), Mathf.Min(b, n.End), a);
                Reverb(a, b);
                position = b;
                if (position >= total) Finish();
            }

            static float Envelope(Note n, int i)
            {
                float a = n.attack > 0f ? Mathf.Clamp01((i - n.start) / (n.attack * Rate)) : 1f;
                a = a * a * (3f - 2f * a);
                if (i < n.off) return a;
                float r = 1f - (float)(i - n.off) / n.release;
                return r > 0f ? a * r * r : 0f;
            }

            void Render(Note n, int from, int to, int blockStart)
            {
                float inc = n.freq / Rate;
                switch (n.kind)
                {
                    case Kind.Pad:
                    {
                        // Two sawtooths 7 cents apart and a triangle, through a two-pole lowpass that breathes on a
                        // 16 s cycle (two whole cycles per loop, so the seam matches).
                        float inc1 = inc * 1.002f, inc2 = inc * 0.998f;
                        for (int i = from; i < to; i++)
                        {
                            if (((i - n.start) & 63) == 0 || i == from)
                            {
                                float lfo = 0.5f + 0.5f * Mathf.Sin(TwoPi * i / (16f * Rate) + n.lfo);
                                float cutoff = 420f + 950f * lfo * (0.55f + 0.45f * Envelope(n, i));
                                n.coef = 1f - Mathf.Exp(-TwoPi * cutoff / Rate);
                            }
                            n.p1 += inc1;
                            if (n.p1 >= 1f) n.p1 -= 1f;
                            n.p2 += inc2;
                            if (n.p2 >= 1f) n.p2 -= 1f;
                            n.p3 += inc;
                            if (n.p3 >= 1f) n.p3 -= 1f;
                            float osc = n.p1 + n.p2 - 1f + 0.6f * (Mathf.Abs(4f * n.p3 - 2f) - 1f);
                            n.lp1 += (osc - n.lp1) * n.coef;
                            n.lp2 += (n.lp1 - n.lp2) * n.coef;
                            float s = n.lp2 * n.amp * Envelope(n, i);
                            dry[i] += s;
                            send[i - blockStart] += s * 0.25f;
                        }
                        break;
                    }
                    case Kind.Sub:
                        for (int i = from; i < to; i++)
                        {
                            n.p1 += inc;
                            if (n.p1 >= 1f) n.p1 -= 1f;
                            // A touch of second harmonic so the bass still reads on small speakers.
                            dry[i] += (Mathf.Sin(TwoPi * n.p1) + 0.25f * Mathf.Sin(2f * TwoPi * n.p1)) * n.amp * Envelope(n, i);
                        }
                        break;
                    default:
                    {
                        // Celesta: a near-harmonic bell whose upper partials die away first.
                        float fall = Mathf.Exp(-1.6f / Rate);
                        float e1 = Mathf.Exp(-1.6f * (from - n.start) / Rate);
                        for (int i = from; i < to; i++)
                        {
                            n.p1 += inc;
                            n.p1 -= Mathf.Floor(n.p1);
                            n.p2 += inc * 2f;
                            n.p2 -= Mathf.Floor(n.p2);
                            n.p3 += inc * 3f;
                            n.p3 -= Mathf.Floor(n.p3);
                            n.p4 += inc * 4.07f;
                            n.p4 -= Mathf.Floor(n.p4);
                            float e2 = e1 * e1, e3 = e2 * e1, e4 = e2 * e2;
                            float s = Mathf.Sin(TwoPi * n.p1) * e1 + 0.3f * Mathf.Sin(TwoPi * n.p2) * e2
                                    + 0.1f * Mathf.Sin(TwoPi * n.p3) * e3 + 0.06f * Mathf.Sin(TwoPi * n.p4) * e4;
                            s *= n.amp * Envelope(n, i);
                            dry[i] += s;
                            send[i - blockStart] += s;
                            e1 *= fall;
                        }
                        break;
                    }
                }
            }

            /// <summary>A 0.42 s feedback echo into four damped combs and two allpasses (a small Schroeder reverb).</summary>
            void Reverb(int a, int b)
            {
                for (int i = a; i < b; i++)
                {
                    float x = send[i - a];
                    float e = echo[echoIndex];
                    echo[echoIndex] = x + e * 0.32f;
                    echoIndex = echoIndex + 1 == echo.Length ? 0 : echoIndex + 1;
                    float input = (x + e * 0.5f) * 0.25f, wet = 0f;
                    for (int c = 0; c < combs.Length; c++)
                    {
                        var line = combs[c];
                        int k = combIndex[c];
                        float y = line[k];
                        combDamp[c] = y * 0.75f + combDamp[c] * 0.25f;
                        line[k] = input + combDamp[c] * 0.84f;
                        combIndex[c] = k + 1 == line.Length ? 0 : k + 1;
                        wet += y;
                    }
                    for (int p = 0; p < allpasses.Length; p++)
                    {
                        var line = allpasses[p];
                        int k = allpassIndex[p];
                        float held = line[k];
                        line[k] = wet + held * 0.5f;
                        wet = held - wet;
                        allpassIndex[p] = k + 1 == line.Length ? 0 : k + 1;
                    }
                    dry[i] += wet * 0.55f;
                }
            }

            void Finish()
            {
                for (int i = loopLength; i < total; i++) dry[i - loopLength] += dry[i];
                float peak = 1e-6f;
                for (int i = 0; i < loopLength; i++) peak = Mathf.Max(peak, Mathf.Abs(dry[i]));
                float gain = 0.7f / peak;
                var result = new float[loopLength];
                for (int i = 0; i < loopLength; i++) result[i] = dry[i] * gain;
                Result = result;
                Done = true;
            }
        }
    }
}
