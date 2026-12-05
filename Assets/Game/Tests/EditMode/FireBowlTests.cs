using NUnit.Framework;
using NycGame.Look;

namespace NycGame.Tests
{
    public class FireBowlTests
    {
        [Test]
        public void Flicker_StaysWithinAQuarter_AndKeepsMoving()
        {
            float lo = float.MaxValue, hi = float.MinValue;
            for (float t = 0f; t < 10f; t += 0.05f)
            {
                float f = FireBowl.Flicker(t, 3.7f);
                Assert.That(f, Is.InRange(0.75f, 1.25f));
                lo = System.Math.Min(lo, f);
                hi = System.Math.Max(hi, f);
            }
            Assert.Greater(hi - lo, 0.2f);
        }
    }
}
