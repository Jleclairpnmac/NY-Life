using NUnit.Framework;
using NycGame.Look;
using UnityEngine;

namespace NycGame.Tests
{
    public class NightSkyTests
    {
        [Test]
        public void StarLevel_IsDarkAtSunsetAndFullAtNight()
        {
            Assert.AreEqual(0f, DayCycle.StarLevel(DayCycle.SunsetDay));
            Assert.AreEqual(0f, DayCycle.StarLevel(0.7f));
            Assert.AreEqual(1f, DayCycle.StarLevel(0.85f), 1e-5f);
            Assert.Less(DayCycle.StarLevel(0.75f), DayCycle.StarLevel(0.8f));
        }

        [Test]
        public void Direction_FollowsCompassAzimuth()
        {
            Assert.That(Vector3.Distance(NightSky.Direction(0f, 0f), Vector3.forward), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NightSky.Direction(90f, 0f), Vector3.right), Is.LessThan(1e-5f));
            Assert.That(Vector3.Distance(NightSky.Direction(123f, 90f), Vector3.up), Is.LessThan(1e-5f));
        }

        [Test]
        public void Constellations_FitTheShaderAndStayAboveTheHaze()
        {
            int stars = 0, lines = 0;
            foreach (var c in NightSky.Constellations)
            {
                stars += c.stars.Length;
                lines += c.lines.Length / 2;
                Assert.AreEqual(0, c.lines.Length % 2);
                foreach (int i in c.lines) Assert.That(i, Is.InRange(0, c.stars.Length - 1));
                foreach (var d in NightSky.StarDirections(c))
                {
                    Assert.AreEqual(1f, d.magnitude, 1e-4f);
                    Assert.Greater(Mathf.Asin(d.y) * Mathf.Rad2Deg, 12f, "clear of the horizon fade");
                }
            }
            Assert.LessOrEqual(stars, NightSky.MaxConstellationStars);
            Assert.LessOrEqual(lines, NightSky.MaxConstellationLines);
        }

        [Test]
        public void Constellations_KeepTheirShape()
        {
            var orion = NightSky.Constellations[0];
            var dirs = NightSky.StarDirections(orion);
            float span = Vector3.Angle(dirs[0], dirs[7]);   // Betelgeuse to Rigel
            float plane = new Vector2(orion.stars[0].x - orion.stars[7].x, orion.stars[0].y - orion.stars[7].y).magnitude * orion.scale;
            Assert.AreEqual(plane, span, plane * 0.03f);
        }
    }
}
