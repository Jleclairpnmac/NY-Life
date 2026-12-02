using NUnit.Framework;
using NycGame.Life;

namespace NycGame.Tests
{
    public class SignalControllerTests
    {
        static SignalController Make(params float[] offsets) =>
            new SignalController(new SignalTiming(), offsets.Length > 0 ? offsets : new[] { 0f });

        static void Advance(SignalController s, float seconds)
        {
            for (float t = 0; t < seconds - 1e-4f; t += 0.05f) s.Tick(0.05f);
        }

        [Test]
        public void CycleIs49Seconds() => Assert.AreEqual(49f, new SignalTiming().Cycle, 1e-4f);

        [TestCase(0f, Light.Green, Light.Red)]
        [TestCase(23.9f, Light.Green, Light.Red)]
        [TestCase(24.1f, Light.Yellow, Light.Red)]
        [TestCase(27.2f, Light.Red, Light.Red)]
        [TestCase(28.6f, Light.Red, Light.Green)]
        [TestCase(44.6f, Light.Red, Light.Yellow)]
        [TestCase(47.6f, Light.Red, Light.Red)]
        public void PhaseOrder(float t, Light avenue, Light street)
        {
            var s = Make();
            Advance(s, t);
            Assert.AreEqual(avenue, s.CarLight(0, Approach.Avenue));
            Assert.AreEqual(street, s.CarLight(0, Approach.Street));
        }

        [Test]
        public void ConflictingDirectionsNeverGreenTogether()
        {
            var s = Make(0f, 7f, 31f);
            for (int step = 0; step < 49 * 40; step++)
            {
                s.Tick(0.025f);
                for (int i = 0; i < s.Count; i++)
                    Assert.IsFalse(s.CarLight(i, Approach.Avenue) != Light.Red && s.CarLight(i, Approach.Street) != Light.Red);
            }
        }

        [Test]
        public void WalkOnlyDuringParallelGreen()
        {
            var s = Make();
            for (int step = 0; step < 49 * 20; step++)
            {
                s.Tick(0.05f);
                foreach (var a in new[] { Approach.Avenue, Approach.Street })
                    if (s.Walk(0, a) != WalkSignal.DontWalk) Assert.AreEqual(Light.Green, s.CarLight(0, a));
            }
        }

        [Test]
        public void HandFlashesInLastSixSecondsOfGreen()
        {
            var s = Make();
            Advance(s, 17f);
            Assert.AreEqual(WalkSignal.Walk, s.Walk(0, Approach.Avenue));
            Advance(s, 2f);
            Assert.AreEqual(WalkSignal.Flashing, s.Walk(0, Approach.Avenue));
            Advance(s, 11f);
            Assert.AreEqual(WalkSignal.Walk, s.Walk(0, Approach.Street));
            Assert.AreEqual(WalkSignal.DontWalk, s.Walk(0, Approach.Avenue));
            Advance(s, 10f);
            Assert.AreEqual(WalkSignal.Flashing, s.Walk(0, Approach.Street));
        }

        [Test]
        public void OffsetsShiftTheCycle()
        {
            var s = Make(0f, 10f);
            Advance(s, 5f);
            Assert.AreEqual(Light.Green, s.CarLight(0, Approach.Avenue));
            Assert.AreEqual(Light.Red, s.CarLight(1, Approach.Avenue));
            Advance(s, 10f);
            Assert.AreEqual(Light.Green, s.CarLight(1, Approach.Avenue));
        }

        [Test]
        public void VisualRowsAreUnique()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (Light a in System.Enum.GetValues(typeof(Light)))
            foreach (Light b in System.Enum.GetValues(typeof(Light)))
                for (int wa = 0; wa < 3; wa++)
                for (int wb = 0; wb < 3; wb++)
                    Assert.IsTrue(seen.Add(SignalController.VisualRow(a, b, wa, wb)));
            Assert.AreEqual(SignalController.VisualRows, seen.Count);
        }
    }
}
