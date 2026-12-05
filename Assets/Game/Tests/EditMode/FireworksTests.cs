using System;
using System.Collections.Generic;
using NUnit.Framework;
using NycGame.Audio;
using NycGame.Fx;
using UnityEngine;

namespace NycGame.Tests
{
    public class FireworksTests
    {
        [Test]
        public void Schedule_IsDeterministicForASeed()
        {
            var a = Fireworks.Schedule(7, 30f);
            var b = Fireworks.Schedule(7, 30f);
            Assert.Greater(a.Count, 20);
            CollectionAssert.AreEqual(a, b);
            CollectionAssert.AreNotEqual(a, Fireworks.Schedule(8, 30f));
        }

        [TestCase(0.5f)]
        [TestCase(8f)]
        [TestCase(30f)]
        [TestCase(90f)]
        public void Schedule_KeepsEveryShellInsideTheShow(float seconds)
        {
            var events = Fireworks.Schedule(3, seconds);
            Assert.IsNotEmpty(events);
            float previous = 0f;
            foreach (var e in events)
            {
                Assert.That(e.time, Is.InRange(0f, seconds));
                Assert.GreaterOrEqual(e.time, previous, "sorted by time");
                previous = e.time;
                Assert.That(e.style, Is.InRange(0, Fireworks.StyleCount - 1));
                Assert.That(e.color, Is.InRange(0, Fireworks.ShowColors.Length - 1));
                Assert.That(e.accent, Is.InRange(0, Fireworks.ShowColors.Length - 1));
                Assert.Greater(e.scale, 0f);
            }
        }

        [TestCase(30f, 64, 3289.7554867863655)]
        [TestCase(45f, 98, 5978.5554515123367)]
        [TestCase(33.75f, 73, 4003.5561164915562)]
        public void Schedule_ShortShowsAreUnchanged(float seconds, int count, double fingerprint)
        {
            var events = Fireworks.Schedule(3, seconds);
            double sum = 0;
            foreach (var e in events) sum += e.time + e.offset.x + e.offset.y + e.offset.z + e.style + e.color;
            Assert.AreEqual(count, events.Count);
            Assert.AreEqual(fingerprint, sum, 1e-6);
        }

        [Test]
        public void Schedule_LongShowHasAFinaleOfAtMostThirtySeconds()
        {
            const float seconds = 240f;
            var events = Fireworks.Schedule(3, seconds);
            float curtain = events[events.Count - 1].time;
            Assert.AreEqual(seconds - 2f, curtain, 1e-3f);
            int barrage = 0, before = 0;
            foreach (var e in events)
            {
                Assert.That(e.time, Is.InRange(0f, seconds));
                if (e.time > curtain - 30f && e.time < curtain) barrage++;
                else if (e.time > curtain - 60f && e.time <= curtain - 30f) before++;
            }
            Assert.Greater(barrage, before * 2, "the barrage is the last 30 s only");
        }

        [Test]
        public void Ring_EveryBurstSurroundsTheTowerInsideTheBand()
        {
            var axis = new Vector3(415f, 0f, 310f);
            var show = Fireworks.Schedule(5, 240f);
            var points = Fireworks.RingLayout(show, axis);
            Assert.AreEqual(show.Count, points.Length);
            var quadrants = new int[4];
            foreach (var p in points)
            {
                var flat = new Vector2(p.x - axis.x, p.z - axis.z);
                Assert.That(flat.magnitude, Is.InRange(Fireworks.RingInner - 0.01f, Fireworks.RingOuter + 0.01f));
                Assert.That(p.y, Is.InRange(Fireworks.RingHeight - 20f, Fireworks.RingHeight + 80f));
                float angle = Mathf.Atan2(flat.x, flat.y) + Mathf.PI;
                quadrants[Mathf.Clamp((int)(angle / (Mathf.PI * 0.5f)), 0, 3)]++;
            }
            foreach (int q in quadrants) Assert.Greater(q, points.Length / 8, "every side gets its share");
        }

        [Test]
        public void Ring_TheCurtainIsSpreadEvenlyAround()
        {
            var show = Fireworks.Schedule(5, 240f);
            var points = Fireworks.RingLayout(show, Vector3.zero);
            float curtain = show[show.Count - 1].time;
            var angles = new List<float>();
            for (int i = 0; i < show.Count; i++)
                if (show[i].time >= curtain) angles.Add(Mathf.Atan2(points[i].x, points[i].z));
            Assert.AreEqual(7, angles.Count);
            angles.Sort();
            for (int i = 1; i < angles.Count; i++)
                Assert.AreEqual(2f * Mathf.PI / 7f, angles[i] - angles[i - 1], 1e-3f);
        }

        [Test]
        public void Ring_IsEmptyForAnEmptyShow()
        {
            Assert.IsEmpty(Fireworks.RingLayout(new List<ShowEvent>(), Vector3.zero));
        }

        [Test]
        public void Schedule_IsEmptyWithoutTime()
        {
            Assert.IsEmpty(Fireworks.Schedule(1, 0f));
            Assert.IsEmpty(Fireworks.Schedule(1, -5f));
        }

        [Test]
        public void Schedule_FinaleIsDenserThanTheOpening()
        {
            const float seconds = 30f;
            for (int seed = 0; seed < 10; seed++)
            {
                int opening = 0, finale = 0;
                foreach (var e in Fireworks.Schedule(seed, seconds))
                {
                    if (e.time < seconds * 0.25f) opening++;
                    else if (e.time >= seconds * 0.72f) finale++;
                }
                float openingRate = opening / (seconds * 0.25f), finaleRate = finale / (seconds * 0.28f);
                Assert.Greater(opening, 0);
                Assert.Greater(finaleRate, openingRate * 3f, $"seed {seed}: {opening} opening shells, {finale} in the finale");
            }
        }

        [Test]
        public void EverySound_IsAudibleFiniteAndUnclipped()
        {
            foreach (EveningSounds.Sound sound in Enum.GetValues(typeof(EveningSounds.Sound)))
            for (int v = 0; v < EveningSounds.Variants(sound); v++)
            {
                var data = EveningSounds.Samples(sound, v);
                Assert.Greater(data.Length, EveningSounds.Rate / 4, $"{sound} {v} length");
                AssertClip(data, $"{sound} {v}");
                CollectionAssert.AreEqual(data, EveningSounds.Samples(sound, v), $"{sound} {v} is deterministic");
            }
        }

        [Test]
        public void Music_IsAThirtyTwoSecondLoopWithoutAColdStart()
        {
            var data = EveningMusic.Score.RenderAll();
            Assert.AreEqual((int)(EveningMusic.Score.LoopSeconds * EveningMusic.Score.Rate), data.Length);
            AssertClip(data, "music");

            // The folded tail means the loop starts mid-phrase (pads and reverb already sounding), not from silence.
            float head = Rms(data, 0, EveningMusic.Score.Rate / 2), whole = Rms(data, 0, data.Length);
            Assert.Greater(head, whole * 0.3f);
        }

        static void AssertClip(float[] data, string name)
        {
            float peak = 0f;
            foreach (float x in data)
            {
                Assert.IsFalse(float.IsNaN(x) || float.IsInfinity(x), $"{name} has a non-finite sample");
                peak = Math.Max(peak, Math.Abs(x));
            }
            Assert.LessOrEqual(peak, 1f, $"{name} clips");
            Assert.Greater(peak, 0.05f, $"{name} is silent");
        }

        static float Rms(float[] data, int start, int count)
        {
            double sum = 0;
            for (int i = start; i < start + count; i++) sum += data[i] * data[i];
            return (float)Math.Sqrt(sum / count);
        }
    }
}
