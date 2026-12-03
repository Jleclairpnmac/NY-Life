using NUnit.Framework;
using NycGame.Player;
using UnityEngine;

namespace NycGame.Tests
{
    public class PlayerAnimatorTests
    {
        [Test]
        public void Lean_IsZeroWhenStandingStill()
        {
            var lean = PlayerAnimator.LeanAngles(0f, 0f, 0f);
            Assert.AreEqual(0f, lean.x, 1e-5f);
            Assert.AreEqual(0f, lean.y, 1e-5f);
        }

        [Test]
        public void Lean_RollsIntoTheTurnSymmetrically()
        {
            var right = PlayerAnimator.LeanAngles(1.5f, 30f, 0f);
            var left = PlayerAnimator.LeanAngles(1.5f, -30f, 0f);
            Assert.Less(right.y, 0f, "turning right tips toward the right (negative roll about forward)");
            Assert.AreEqual(-right.y, left.y, 1e-4f);
            Assert.AreEqual(0f, PlayerAnimator.LeanAngles(0f, 90f, 0f).y, 1e-5f, "turning on the spot does not bank");
        }

        [Test]
        public void Lean_PitchesForwardWhenSpeedingUpAndBackWhenSlowing()
        {
            Assert.Greater(PlayerAnimator.LeanAngles(2f, 0f, 5f).x, 0f);
            Assert.Less(PlayerAnimator.LeanAngles(2f, 0f, -5f).x, 0f);
        }

        [Test]
        public void Lean_StaysWithinAFewDegrees()
        {
            var hard = PlayerAnimator.LeanAngles(5.2f, 720f, 100f);
            Assert.AreEqual(PlayerAnimator.MaxPitch, hard.x, 1e-4f);
            Assert.AreEqual(-PlayerAnimator.MaxRoll, hard.y, 1e-4f);
            var braking = PlayerAnimator.LeanAngles(5.2f, -720f, -100f);
            Assert.AreEqual(-PlayerAnimator.MaxPitch, braking.x, 1e-4f);
            Assert.AreEqual(PlayerAnimator.MaxRoll, braking.y, 1e-4f);
        }
    }
}
