using NycGame.Fx;
using UnityEngine;

namespace NycGame.Audio
{
    /// <summary>
    /// The evening's one-shot sounds: the gift chime, the phone buzz, the party cheer, the power-on swell under the
    /// city lighting up, and the fireworks (launch whoosh, distant boom, crackle). Clips are synthesised in code
    /// (22050 Hz mono), cached, and warmed one per 50 ms shortly after first use; voices come from a small pool of
    /// 2D and 3D AudioSources. Fireworks use linear rolloff out to 3 km so they carry from 700 m.
    /// </summary>
    public static class EveningSounds
    {
        public enum Sound { Chime, PhoneBuzz, Cheer, PowerOn, Boom, Whoosh, Crackle }

        public const int Rate = 22050;
        const float TwoPi = 2f * Mathf.PI;

        static readonly int[] VariantCount = { 2, 1, 1, 1, 3, 2, 3 };
        // Shortest gap between two plays of the same sound, so a finale barrage does not stack identical attacks.
        static readonly float[] MinGap = { 0.05f, 0.2f, 0.1f, 0.5f, 0.06f, 0.15f, 0.12f };

        enum Reach { Flat, Near, Far }

        sealed class Voice
        {
            public AudioSource source;
            public float started, stopAt, fadeIn, fadeOut, gain;
        }

        static SoundHost host;
        static Voice[] voices2D, voices3D;
        static AudioClip[][] clips;
        static float[] lastPlayed;
        static int warmIndex;
        static float warmAt;
        static readonly System.Random rng = new System.Random(503);

        /// <summary>A gift was bought: a bright three-note bell. Spatial when <paramref name="at"/> is given.</summary>
        public static void Chime(Vector3? at = null) => Play(Sound.Chime, at, 0.75f, 0.015f, Reach.Near);

        /// <summary>Two short vibration buzzes, as heard from a pocket. 2D.</summary>
        public static void PhoneBuzz() => Play(Sound.PhoneBuzz, null, 0.8f, 0.01f, Reach.Flat);

        /// <summary>A small party crowd whooping and clapping for <paramref name="seconds"/>, then fading out.</summary>
        public static void Cheer(Vector3 at, float seconds)
        {
            if (!(seconds > 0f)) return;
            var voice = Play(Sound.Cheer, at, 0.75f, 0.03f, Reach.Near);
            if (voice == null) return;
            voice.source.loop = true;
            voice.source.volume = 0f;
            voice.fadeIn = 0.15f;
            voice.fadeOut = Mathf.Min(1.5f, seconds * 0.4f);
            voice.stopAt = Time.time + seconds;
        }

        /// <summary>The city switching on: a deep thump, then a rising electric swell (about 3.5 s). 2D.</summary>
        public static void PowerOn() => Play(Sound.PowerOn, null, 0.9f, 0f, Reach.Flat);

        /// <summary>A firework report heard from far away. Plays now; the caller applies the speed-of-sound delay.</summary>
        public static void Boom(Vector3 at) => Play(Sound.Boom, at, 1f, 0.08f, Reach.Far);

        /// <summary>A shell's launch thud and rising hiss or whistle.</summary>
        public static void Whoosh(Vector3 at) => Play(Sound.Whoosh, at, 0.55f, 0.06f, Reach.Far);

        /// <summary>Crackling glitter stars.</summary>
        public static void Crackle(Vector3 at) => Play(Sound.Crackle, at, 0.7f, 0.07f, Reach.Far);

        /// <summary>Number of pre-generated variants of a sound.</summary>
        public static int Variants(Sound sound) => VariantCount[(int)sound];

        /// <summary>Creates the voice pool now and starts warming the clips (Fireworks calls this when its scene loads).</summary>
        internal static void Warm() => EnsureHost();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics()
        {
            host = null;
            voices2D = voices3D = null;
            clips = null;
            lastPlayed = null;
            warmIndex = 0;
        }

        static Voice Play(Sound sound, Vector3? at, float gain, float pitchJitter, Reach reach)
        {
            EnsureHost();
            int id = (int)sound;
            float now = Time.time;
            if (now - lastPlayed[id] < MinGap[id]) return null;
            lastPlayed[id] = now;

            bool spatial = at.HasValue && reach != Reach.Flat;
            var voice = Pick(spatial ? voices3D : voices2D);
            var s = voice.source;
            s.Stop();
            s.clip = Clip(sound, rng.Next(VariantCount[id]));
            s.loop = false;
            s.pitch = 1f + ((float)rng.NextDouble() * 2f - 1f) * pitchJitter;
            voice.gain = gain * (0.9f + 0.1f * (float)rng.NextDouble());
            voice.started = now;
            voice.stopAt = voice.fadeIn = voice.fadeOut = 0f;
            s.volume = voice.gain;
            if (spatial)
            {
                s.transform.position = at.Value;
                bool far = reach == Reach.Far;
                s.rolloffMode = far ? AudioRolloffMode.Linear : AudioRolloffMode.Logarithmic;
                s.minDistance = far ? 60f : 4f;
                s.maxDistance = far ? 3000f : 150f;
            }
            s.Play();
            return voice;
        }

        static Voice Pick(Voice[] pool)
        {
            Voice oldest = null;
            foreach (var v in pool)
            {
                if (!v.source.isPlaying) return v;
                if (v.stopAt > 0f) continue;   // keep a running cheer unless nothing else can give way
                if (oldest == null || v.started < oldest.started) oldest = v;
            }
            return oldest ?? pool[0];
        }

        static void EnsureHost()
        {
            if (host != null) return;
            var go = new GameObject("EveningSounds");
            host = go.AddComponent<SoundHost>();
            voices2D = MakeVoices(go.transform, 4, false);
            voices3D = MakeVoices(go.transform, 20, true);
            if (lastPlayed == null)
            {
                lastPlayed = new float[VariantCount.Length];
                for (int i = 0; i < lastPlayed.Length; i++) lastPlayed[i] = -100f;
            }
            warmAt = Time.unscaledTime + 2f;
        }

        static Voice[] MakeVoices(Transform parent, int count, bool spatial)
        {
            var pool = new Voice[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(spatial ? "Voice3D" : "Voice2D");
                go.transform.SetParent(parent, false);
                var s = go.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = spatial ? 1f : 0f;
                s.dopplerLevel = 0f;
                s.priority = spatial ? 96 : 32;
                pool[i] = new Voice { source = s };
            }
            return pool;
        }

        /// <summary>Runs the timed fades and the warm-up; called every frame by <see cref="SoundHost"/>.</summary>
        internal static void Tick()
        {
            if (AudioListener.pause) return;
            float now = Time.time;
            TickPool(voices2D, now);
            TickPool(voices3D, now);

            if (Time.unscaledTime < warmAt) return;
            warmAt = Time.unscaledTime + 0.05f;
            int k = warmIndex++;
            for (int s = 0; s < VariantCount.Length; s++)
            {
                if (k < VariantCount[s]) { Clip((Sound)s, k); return; }
                k -= VariantCount[s];
            }
            warmAt = float.MaxValue;   // every clip is cached
        }

        static void TickPool(Voice[] pool, float now)
        {
            if (pool == null) return;
            foreach (var v in pool)
            {
                if (v.stopAt <= 0f) continue;
                if (now >= v.stopAt || !v.source.isPlaying)
                {
                    v.source.Stop();
                    v.source.loop = false;
                    v.stopAt = 0f;
                    continue;
                }
                float k = v.fadeIn > 0f ? Mathf.Clamp01((now - v.started) / v.fadeIn) : 1f;
                if (v.fadeOut > 0f) k = Mathf.Min(k, Mathf.Clamp01((v.stopAt - now) / v.fadeOut));
                v.source.volume = v.gain * k;
            }
        }

        static AudioClip Clip(Sound sound, int variant)
        {
            int id = (int)sound;
            if (clips == null) clips = new AudioClip[VariantCount.Length][];
            if (clips[id] == null) clips[id] = new AudioClip[VariantCount[id]];
            var clip = clips[id][variant];
            if (clip != null) return clip;
            var data = Samples(sound, variant);
            clip = AudioClip.Create("Evening" + sound + variant, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clips[id][variant] = clip;
        }

        // ---------------- synthesis (pure, deterministic per sound and variant) ----------------
        // Decays run as per-sample multipliers and steady tones as recurrences or table lookups, because these clips
        // are generated inside a WebGL frame and transcendental calls are the cost there.

        /// <summary>The raw samples of one variant of a sound: 22050 Hz mono, peak below 1.</summary>
        public static float[] Samples(Sound sound, int variant)
        {
            variant = Mathf.Clamp(variant, 0, VariantCount[(int)sound] - 1);
            var r = new System.Random(7919 + 131 * (int)sound + variant);
            switch (sound)
            {
                case Sound.Chime: return MakeChime(variant, r);
                case Sound.PhoneBuzz: return MakeBuzz(r);
                case Sound.Cheer: return MakeCheer(r);
                case Sound.PowerOn: return MakePowerOn(r);
                case Sound.Boom: return MakeBoom(r);
                case Sound.Whoosh: return MakeWhoosh(r, variant == 1);
                default: return MakeCrackle(r);
            }
        }

        /// <summary>Three bell notes (a rising major arpeggio) with slightly inharmonic overtones and a soft tink.</summary>
        static float[] MakeChime(int variant, System.Random r)
        {
            float[] notes = variant == 0 ? new[] { 987.77f, 1318.51f, 1661.22f } : new[] { 1108.73f, 1318.51f, 1760f };
            float[] ratio = { 1f, 2f, 2.76f, 5.4f }, amp = { 1f, 0.38f, 0.16f, 0.06f }, decay = { 3f, 4.5f, 8f, 14f };
            var d = new float[(int)(1.9f * Rate)];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * 0.09f * Rate);
                float gain = k == notes.Length - 1 ? 1f : 0.75f;
                for (int p = 0; p < ratio.Length; p++)
                {
                    // sin((n+1)w) = 2cos(w) sin(nw) - sin((n-1)w), in double so it stays exact over the clip.
                    double w = TwoPi * notes[k] * ratio[p] / Rate, twoCos = 2.0 * System.Math.Cos(w);
                    double previous = -System.Math.Sin(w), current = 0.0;
                    double env = amp[p] * gain, fall = System.Math.Exp(-decay[p] / Rate);
                    for (int i = start; i < d.Length; i++)
                    {
                        d[i] += (float)(current * env);
                        double next = twoCos * current - previous;
                        previous = current;
                        current = next;
                        env *= fall;
                    }
                }
                float tink = 0.12f * gain, tinkFall = Mathf.Exp(-900f / Rate);
                for (int j = start; j < d.Length && tink > 1e-4f; j++, tink *= tinkFall) d[j] += Noise(r) * tink;
            }
            return Finish(d, 0.8f, true);
        }

        /// <summary>A phone's vibration motor rattling in a pocket: two buzzes, muffled by cloth.</summary>
        static float[] MakeBuzz(System.Random r)
        {
            var d = new float[(int)(1.1f * Rate)];
            float phase = 0f, lp1 = 0f, lp2 = 0f, c = Coef(1100f);
            const float length = 0.36f;
            float[] starts = { 0.02f, 0.62f };
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate, env = 0f, spin = 1f;
                foreach (float start in starts)
                {
                    float u = t - start;
                    if (u < 0f || u >= length) continue;
                    env = Smooth(0f, 0.015f, u) * (1f - Smooth(length - 0.03f, length, u));
                    spin = Mathf.Lerp(0.7f, 1f, Smooth(0f, 0.05f, u));   // the motor spinning up
                }
                phase += 168f * spin * (1f + 0.01f * Mathf.Sin(TwoPi * 11f * t)) / Rate;
                phase -= Mathf.Floor(phase);
                float sine = Mathf.Sin(TwoPi * phase);
                float motor = (float)System.Math.Tanh(3.5f * sine);
                float s2 = sine * sine;
                float rattle = Noise(r) * s2 * s2 * s2 * 0.8f;
                float x = (motor * 0.6f + rattle) * env;
                lp1 += (x - lp1) * c;
                lp2 += (lp1 - lp2) * c;
                d[i] = lp2 + x * 0.08f;
            }
            return Finish(d, 0.85f, true);
        }

        /// <summary>
        /// A small rooftop party: fourteen people clapping, whoops and shouts with a voice-like formant filter, and a
        /// murmur underneath. The tail is folded back onto the head so the clip loops seamlessly.
        /// </summary>
        static float[] MakeCheer(System.Random r)
        {
            const float loop = 6f, tail = 1f;
            int n = (int)(loop * Rate);
            var d = new float[(int)((loop + tail) * Rate)];

            int clapLength = (int)(0.045f * Rate);
            float clapFall = Mathf.Exp(-1f / (0.011f * Rate));
            for (int c = 0; c < 14; c++)
            {
                float rate = 3.4f + Rand(r) * 1.9f, gain = 0.5f + Rand(r) * 0.5f;
                float f = Svf.Coefficient(900f + Rand(r) * 1300f);
                for (float t = Rand(r) / rate; t < loop; t += (1f + (Rand(r) * 2f - 1f) * 0.12f) / rate)
                {
                    int s = (int)(t * Rate);
                    float env = gain * (0.6f + 0.4f * Rand(r)) * 1.6f;
                    var band = new Svf();
                    for (int j = 0; j < clapLength && s + j < d.Length; j++, env *= clapFall)
                        d[s + j] += band.Band(Noise(r), f, 0.9f) * env;
                }
            }

            const int whoops = 8;
            for (int w = 0; w < whoops; w++)
            {
                float start = 0.15f + (loop - 0.3f) * (w + Rand(r) * 0.8f) / whoops;
                float f0 = r.NextDouble() < 0.5 ? 330f + Rand(r) * 120f : 170f + Rand(r) * 70f;
                AddVoice(d, start, 0.45f + Rand(r) * 0.4f, f0, r.NextDouble() < 0.35, r, 0.55f);
            }

            // Murmur: band-limited noise in syllables. Whole syllable cycles per loop keep the seam smooth.
            for (int v = 0; v < 4; v++)
            {
                float rate = (9 + r.Next(10)) / (loop * 0.5f), offset = Rand(r) * TwoPi, a = 0f, b = 0f, syllable = 0f;
                for (int i = 0; i < n; i++)
                {
                    if ((i & 31) == 0) syllable = Mathf.Max(0f, Mathf.Sin((float)i / Rate * rate * Mathf.PI + offset));
                    a += (Noise(r) - a) * 0.1f;
                    b += (a - b) * 0.03f;
                    d[i] += (a - b) * syllable * 0.35f;
                }
            }

            for (int i = n; i < d.Length; i++) d[i - n] += d[i];
            var looped = new float[n];
            System.Array.Copy(d, looped, n);
            return Finish(looped, 0.8f, false);
        }

        /// <summary>One "woo!" or "hey!": a sawtooth voice through two moving formants.</summary>
        static void AddVoice(float[] d, float start, float length, float f0, bool shout, System.Random r, float gain)
        {
            int s = (int)(start * Rate), count = (int)(length * Rate);
            var formant1 = new Svf();
            var formant2 = new Svf();
            float phase = 0f, vibrato = Rand(r) * TwoPi, pitch = f0, c1 = 0f, c2 = 0f, env = 0f;
            for (int j = 0; j < count && s + j < d.Length; j++)
            {
                if ((j & 15) == 0)
                {
                    float u = (float)j / count, t = (float)j / Rate;
                    float contour = shout ? Mathf.Lerp(1.15f, 0.85f, u)
                        : u < 0.35f ? Mathf.Lerp(1f, 1.9f, Smooth(0f, 0.35f, u)) : Mathf.Lerp(1.9f, 1.25f, Smooth(0.35f, 1f, u));
                    pitch = f0 * contour * (1f + 0.015f * Mathf.Sin(TwoPi * 5.5f * t + vibrato));
                    c1 = Svf.Coefficient(shout ? Mathf.Lerp(550f, 750f, u) : Mathf.Lerp(320f, 520f, u));
                    c2 = Svf.Coefficient(shout ? Mathf.Lerp(1800f, 1150f, u) : Mathf.Lerp(850f, 1050f, u));
                    env = Mathf.Sqrt(Mathf.Sin(Mathf.PI * u)) * Smooth(0f, 0.04f, t);
                }
                phase += pitch / Rate;
                phase -= Mathf.Floor(phase);
                float source = 2f * phase - 1f + Noise(r) * 0.15f;
                float y = formant1.Band(source, c1, 0.35f) + 0.6f * formant2.Band(source, c2, 0.4f);
                d[s + j] += y * env * gain;
            }
        }

        /// <summary>
        /// The city switching on: a contactor clunk and sub thump, then mains hum, a rising sawtooth and an air riser
        /// that swell for three seconds and settle with a high shimmer.
        /// </summary>
        static float[] MakePowerOn(System.Random r)
        {
            var d = new float[(int)(3.9f * Rate)];

            // One cycle of 60 Hz mains hum with its harmonics, read back with a phase accumulator.
            const int table = 1024;
            var hum = new float[table];
            float[] harmonics = { 1f, 0.55f, 0.4f, 0.22f, 0.14f };
            for (int i = 0; i < table; i++)
                for (int k = 0; k < harmonics.Length; k++) hum[i] += Mathf.Sin(TwoPi * (k + 1) * i / table) * harmonics[k];

            var clank = new Svf();
            var air = new Svf();
            float clankF = Svf.Coefficient(620f);
            float thump = 0f, humPhase = 0f, sawA = 0f, sawB = 0f, lpA = 0f, lpB = 0f, cut = 0f, airF = 0f, swell = 0f, rise = 0f;
            float glide = 1f, glideFall = Mathf.Exp(-7f / Rate), body = 1f, bodyFall = Mathf.Exp(-4f / Rate);
            float onset = 1f, onsetFall = Mathf.Exp(-600f / Rate), ring = 1f, ringFall = Mathf.Exp(-35f / Rate);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate, white = Noise(r);
                if ((i & 15) == 0)
                {
                    swell = Smooth(0.12f, 2.9f, t) * (1f - Smooth(3.05f, 3.85f, t));
                    rise = Smooth(0.2f, 3f, t);
                    cut = Coef(Mathf.Lerp(300f, 2600f, rise));
                    airF = Svf.Coefficient(Mathf.Lerp(300f, 2400f, Smooth(0.1f, 3.1f, t)));
                }
                thump += (32f + 30f * glide) / Rate;
                thump -= Mathf.Floor(thump);
                float low = Mathf.Sin(TwoPi * thump) * (1f - onset) * body * 1.1f;
                float metal = clank.Band(white, clankF, 0.25f) * ring * 0.9f;
                glide *= glideFall;
                body *= bodyFall;
                onset *= onsetFall;
                ring *= ringFall;

                humPhase += 60f / Rate;
                humPhase -= Mathf.Floor(humPhase);
                float tremolo = 1f + 0.25f * Smooth(2f, 3f, t) * Mathf.Sin(TwoPi * 14f * t);
                float mains = hum[(int)(humPhase * table) & (table - 1)] * swell * 0.28f * tremolo;

                float f = 110f * Mathf.Pow(2f, 2.8f * rise);
                sawA += f / Rate;
                sawA -= Mathf.Floor(sawA);
                sawB += f * 1.006f / Rate;
                sawB -= Mathf.Floor(sawB);
                lpA += (2f * sawA - 1f + 2f * sawB - 1f - lpA) * cut;
                lpB += (lpA - lpB) * cut;
                float riser = lpB * swell * 0.22f;
                float hiss = air.Band(white, airF, 0.6f) * swell * 0.35f;

                float sparkle = 0f;
                if (t > 2.6f)
                {
                    float e = Smooth(2.6f, 2.95f, t) * (t > 2.95f ? Mathf.Exp(-(t - 2.95f) * 2.5f) : 1f);
                    sparkle = (Mathf.Sin(TwoPi * 2637f * t) + 0.8f * Mathf.Sin(TwoPi * 3136f * t) + 0.5f * Mathf.Sin(TwoPi * 3951f * t))
                              * e * 0.07f * (0.6f + 0.4f * Mathf.Sin(TwoPi * 17f * t));
                }
                d[i] = low + metal + mains + riser + hiss + sparkle;
            }
            return Finish(d, 0.9f, true);
        }

        /// <summary>
        /// A shell bursting 400 to 800 m away: a soft crack (the air has eaten the highs), a falling body thump, a long
        /// low rumble and slap-back echoes off the towers, lightly saturated so it still reads on laptop speakers.
        /// </summary>
        static float[] MakeBoom(System.Random r)
        {
            int n = (int)(3.2f * Rate);
            var dry = new float[n];
            float body = 34f + Rand(r) * 10f, drop = 40f + Rand(r) * 25f, wobble = Rand(r) * TwoPi;
            float cCrack = Coef(900f + Rand(r) * 500f), cRumble = Coef(110f + Rand(r) * 40f);
            float phase = 0f, crack1 = 0f, crack2 = 0f, brown = 0f, rumble1 = 0f, rumble2 = 0f, swell = 0f;
            float glide = 1f, glideFall = Mathf.Exp(-9f / Rate), onset = 1f, onsetFall = Mathf.Exp(-500f / Rate);
            float thumpEnv = 1f, thumpFall = Mathf.Exp(-4.5f / Rate), crackEnv = 3f, crackFall = Mathf.Exp(-28f / Rate);
            float rumbleIn = 1f, rumbleInFall = Mathf.Exp(-20f / Rate), rumbleEnv = 14f, rumbleFall = Mathf.Exp(-(1.1f + Rand(r) * 0.5f) / Rate);
            for (int i = 0; i < n; i++)
            {
                float white = Noise(r);
                phase += (body + drop * glide) / Rate;
                phase -= Mathf.Floor(phase);
                float thump = Mathf.Sin(TwoPi * phase) * (1f - onset) * thumpEnv;
                crack1 += (white - crack1) * cCrack;
                crack2 += (crack1 - crack2) * cCrack;
                brown = (brown + 0.02f * white) / 1.02f;
                rumble1 += (brown - rumble1) * cRumble;
                rumble2 += (rumble1 - rumble2) * cRumble;
                if ((i & 63) == 0) swell = 0.8f + 0.2f * Mathf.Sin((float)i / Rate * 7f + wobble);
                dry[i] = thump + crack2 * crackEnv + rumble2 * (1f - rumbleIn) * rumbleEnv * swell;
                glide *= glideFall;
                onset *= onsetFall;
                thumpEnv *= thumpFall;
                crackEnv *= crackFall;
                rumbleIn *= rumbleInFall;
                rumbleEnv *= rumbleFall;
            }

            var d = (float[])dry.Clone();
            for (int e = 0; e < 3; e++)
            {
                int delay = (int)((0.3f + Rand(r) * 0.8f) * Rate);
                float gain = 0.32f / (e + 1), c = Coef(500f - e * 120f), lp = 0f;
                for (int i = delay; i < n; i++)
                {
                    lp += (dry[i - delay] - lp) * c;
                    d[i] += lp * gain;
                }
            }
            for (int i = 0; i < n; i++)
            {
                float x = d[i] * 1.6f;
                d[i] = x / (1f + Mathf.Abs(x));
            }
            return Finish(d, 0.95f, true);
        }

        /// <summary>A distant mortar thud, then a rising hiss; variant 1 adds a whistle.</summary>
        static float[] MakeWhoosh(System.Random r, bool whistle)
        {
            var d = new float[(int)(1.7f * Rate)];
            var band = new Svf();
            float thud = 0f, tone = 0f, lp = 0f, curve = 0.85f + Rand(r) * 0.3f, bandF = 0f, env = 0f, toneF = 0f;
            float glide = 1f, glideFall = Mathf.Exp(-18f / Rate), body = 0.7f, bodyFall = Mathf.Exp(-16f / Rate);
            float onset = 1f, onsetFall = Mathf.Exp(-800f / Rate), pop = 1.5f, popFall = Mathf.Exp(-40f / Rate);
            for (int i = 0; i < d.Length; i++)
            {
                float t = (float)i / Rate, white = Noise(r);
                if ((i & 15) == 0)
                {
                    float u = Mathf.Clamp01(t / 1.4f);
                    env = Smooth(0.03f, 0.25f, t) * (1f - Smooth(0.9f, 1.65f, t));
                    bandF = Svf.Coefficient(Mathf.Lerp(700f, 2400f, Mathf.Pow(u, curve)));
                    toneF = Mathf.Lerp(650f, 1900f, Mathf.Pow(u, 0.8f)) * (1f + 0.012f * Mathf.Sin(TwoPi * 7f * t));
                }
                thud += (42f + 40f * glide) / Rate;
                thud -= Mathf.Floor(thud);
                float low = Mathf.Sin(TwoPi * thud) * body * (1f - onset);
                lp += (white - lp) * 0.08f;
                float hiss = band.Band(white, bandF, 0.5f) * env * 0.9f;
                float whistleTone = 0f;
                if (whistle)
                {
                    tone += toneF / Rate;
                    tone -= Mathf.Floor(tone);
                    whistleTone = (Mathf.Sin(TwoPi * tone) + 0.15f * Mathf.Sin(2f * TwoPi * tone)) * env * 0.3f;
                }
                d[i] = low + lp * pop + hiss + whistleTone;
                glide *= glideFall;
                body *= bodyFall;
                onset *= onsetFall;
                pop *= popFall;
            }
            return Finish(d, 0.8f, true);
        }

        /// <summary>Hundreds of tiny pops thinning out over two seconds, over a faint fizz.</summary>
        static float[] MakeCrackle(System.Random r)
        {
            var d = new float[(int)(1.9f * Rate)];
            int pops = 260 + r.Next(120);
            for (int p = 0; p < pops; p++)
            {
                float t0 = 0.04f + 1.55f * Mathf.Pow(Rand(r), 1.5f);
                int s = (int)(t0 * Rate), length = 30 + r.Next(140);
                float amp = (0.25f + 0.75f * Rand(r)) * Mathf.Exp(-t0 * 1.1f), fall = Mathf.Exp(-5f / length);
                for (int j = 0; j < length && s + j < d.Length; j++, amp *= fall) d[s + j] += Noise(r) * amp;
            }
            float lp = 0f, bed = 0f, c = Coef(3800f), fizz = 0.06f, fizzFall = Mathf.Exp(-1.6f / Rate);
            for (int i = 0; i < d.Length; i++, fizz *= fizzFall)
            {
                bed += (Noise(r) - bed) * 0.3f;
                lp += (d[i] + bed * fizz * Smooth(0f, 0.1f, (float)i / Rate) - lp) * c;
                d[i] = lp;
            }
            return Finish(d, 0.85f, true);
        }

        /// <summary>Chamberlin state-variable filter; stable here because cutoffs stay at or below 2.5 kHz.</summary>
        struct Svf
        {
            float low, band;

            public static float Coefficient(float hz) => 2f * Mathf.Sin(Mathf.PI * Mathf.Min(hz, 2500f) / Rate);

            public float Band(float x, float f, float damping)
            {
                low += f * band;
                float high = x - low - damping * band;
                band += f * high;
                return band;
            }
        }

        static float Rand(System.Random r) => (float)r.NextDouble();

        static float Noise(System.Random r) => (float)(r.NextDouble() * 2.0 - 1.0);

        /// <summary>One-pole lowpass coefficient for a cutoff in Hz.</summary>
        static float Coef(float hz) => 1f - Mathf.Exp(-TwoPi * hz / Rate);

        static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Optionally fades the edges (no click), then scales so the loudest sample sits at <paramref name="peak"/>.</summary>
        static float[] Finish(float[] d, float peak, bool fadeEdges)
        {
            if (fadeEdges)
            {
                int fadeIn = Mathf.Min(d.Length, Rate / 400), fadeOut = Mathf.Min(d.Length, Rate / 50);
                for (int i = 0; i < fadeIn; i++) d[i] *= (float)i / fadeIn;
                for (int i = 0; i < fadeOut; i++) d[d.Length - 1 - i] *= (float)i / fadeOut;
            }
            float max = 0f;
            foreach (float x in d) max = Mathf.Max(max, Mathf.Abs(x));
            if (max <= 1e-6f) return d;
            float scale = peak / max;
            for (int i = 0; i < d.Length; i++) d[i] *= scale;
            return d;
        }
    }
}
