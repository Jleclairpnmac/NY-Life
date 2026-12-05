using NUnit.Framework;
using NycGame.Story;
using UnityEngine;

namespace NycGame.Tests
{
    public class EveningTests
    {
        const float Sunset = 300f;

        [Test]
        public void ClockStartsAt742AndSetsAt751()
        {
            Assert.AreEqual("7:42 PM", EveningClock.Text(0f, Sunset));
            Assert.AreEqual("7:50 PM", EveningClock.Text(Sunset - 0.1f, Sunset));
            Assert.AreEqual("7:51 PM", EveningClock.Text(Sunset, Sunset));
        }

        [Test]
        public void SummaryFitsOnOneLine()
        {
            Assert.AreEqual("7:49 PM  ·  Made it for sunset  ·  Brought all 3 gifts", Evening.SummaryText("7:49 PM", Outcome.OnTime, 3));
            Assert.AreEqual("8:02 PM  ·  Fashionably late  ·  Brought 1 of 3 gifts", Evening.SummaryText("8:02 PM", Outcome.Late, 1));
        }

        [Test]
        public void ClockRollsOverTheHour()
        {
            // 18 minutes after 7:42 is 8:00, reached at twice the sunset time.
            Assert.AreEqual("8:00 PM", EveningClock.Text(Sunset * 2f, Sunset));
            Assert.AreEqual("7:42 PM", EveningClock.Text(-5f, Sunset));
        }

        [Test]
        public void ExploringDayRisesFromGoldenHourToTheCap()
        {
            Assert.AreEqual(0f, EveningClock.ExploringDay(0f, Sunset, 0.55f), 1e-5f);
            Assert.AreEqual(0.55f, EveningClock.ExploringDay(Sunset, Sunset, 0.55f), 1e-5f);
            Assert.AreEqual(0.55f, EveningClock.ExploringDay(Sunset * 3f, Sunset, 0.55f), 1e-5f);
            float previous = -1f;
            for (float t = 0f; t <= Sunset; t += 10f)
            {
                float d = EveningClock.ExploringDay(t, Sunset, 0.55f);
                Assert.Greater(d, previous);
                previous = d;
            }
            // Ease-in keeps the first half golden.
            Assert.Less(EveningClock.ExploringDay(Sunset * 0.5f, Sunset, 0.55f), 0.55f * 0.5f);
        }

        [Test]
        public void LateOnlyFromSunset()
        {
            Assert.IsFalse(EveningClock.IsLate(Sunset - 0.01f, Sunset));
            Assert.IsTrue(EveningClock.IsLate(Sunset, Sunset));
        }

        [Test]
        public void IgnitionHappensBetweenTheExploringCapAndNight()
        {
            Assert.Greater(Evening.IgniteDay, 0.55f);
            Assert.Less(Evening.IgniteDay, Evening.NightDay);
        }

        [Test]
        public void CameraPathPassesThroughEveryPoint()
        {
            var points = new[] { new Vector3(0, 0, 0), new Vector3(10, 5, 0), new Vector3(20, 0, 10), new Vector3(30, 2, 0) };
            for (int i = 0; i < points.Length; i++)
            {
                var p = CameraPath.Evaluate(points, i / (float)(points.Length - 1));
                Assert.Less(Vector3.Distance(points[i], p), 1e-4f, $"point {i}");
            }
            var mid = CameraPath.Evaluate(points, 0.5f);
            Assert.IsFalse(float.IsNaN(mid.x));
        }
    }
}
