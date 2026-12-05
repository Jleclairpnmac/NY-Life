using System.Reflection;
using NUnit.Framework;
using NycGame.Look;
using UnityEngine;

namespace NycGame.Tests
{
    public class DayCycleTests
    {
        [Test]
        public void GoldenHourMatchesTheBuiltScene()
        {
            var s = DayCycle.Sample(0f);
            var b = DayBase.Default;
            Assert.AreEqual(7.5f, s.sunElevation, 1e-4f);
            Assert.AreEqual(2.1f, s.sunIntensity, 1e-3f);
            Assert.AreEqual(b.sunColor, s.sunColor);
            Assert.AreEqual(b.shadowStrength, s.shadowStrength, 1e-4f);
            Assert.AreEqual(1f, s.skyExposure, 1e-4f);
            Assert.AreEqual(0f, s.skySink, 1e-6f);
            Assert.AreEqual(1f, s.ambientScale, 1e-4f);
            Assert.AreEqual(1f, s.reflectionScale, 1e-4f);
            Assert.AreEqual(b.fogDensity, s.fogDensity, 1e-7f);
            Assert.AreEqual(b.postExposure, s.postExposure, 1e-4f);
            Assert.AreEqual(b.bloomIntensity, s.bloomIntensity, 1e-4f);
            Assert.AreEqual(0f, s.windowDim, 1e-4f);
            Assert.AreEqual(0f, s.windowBoost, 1e-4f);
            Assert.AreEqual(0f, s.windowShareBefore, 1e-4f);
            Assert.AreEqual(0f, s.lampLevel, 1e-4f);
            Assert.AreEqual(0f, s.carLevel, 1e-4f);
        }

        [Test]
        public void AboutAThirdOfWindowsAreLitAtNight()
        {
            Assert.AreEqual(DayCycle.NightWindowShare, DayCycle.Sample(0.85f).windowShareAfter, 1e-4f);
            float farShare = 0.17f + DayCycle.NightWindowShare * (1f - 0.17f);
            Assert.That(farShare, Is.InRange(0.3f, 0.4f));
        }

        [Test]
        public void SunSinksSteadilyAndSetsAtPointSix()
        {
            float previous = float.MaxValue;
            for (int i = 0; i <= 200; i++)
            {
                float elevation = DayCycle.Sample(i / 200f).sunElevation;
                Assert.Less(elevation, previous, $"day {i / 200f}");
                previous = elevation;
            }
            Assert.AreEqual(0f, DayCycle.Sample(0.6f).sunElevation, 1e-3f);
            Assert.Greater(DayCycle.Sample(0.59f).sunElevation, 0f);
            Assert.Less(DayCycle.Sample(0.61f).sunElevation, 0f);
            Assert.AreEqual(-8f, DayCycle.Sample(1f).sunElevation, 0.5f);
        }

        [Test]
        public void NightIsDarkWithTheStreetLightsOn()
        {
            foreach (var day in new[] { 0.85f, 1f })
            {
                var s = DayCycle.Sample(day);
                Assert.AreEqual(0f, s.sunIntensity, 1e-4f);
                Assert.AreEqual(0f, s.shadowStrength, 1e-4f);
                Assert.Less(s.skyExposure, 0.05f);
                Assert.Less(s.ambientScale, 0.05f);
                Assert.Less(s.fogColor.linear.maxColorComponent, 0.1f);
                Assert.Less(s.moonIntensity, 0.3f);
                Assert.Less(s.reflectionScale, 0.15f);
                Assert.Greater(s.lampLevel, 0f);
                Assert.Greater(s.carLevel, 0f);
            }
        }

        [Test]
        public void EveryValueIsFiniteForAnyInput()
        {
            var fields = typeof(DaySample).GetFields(BindingFlags.Public | BindingFlags.Instance);
            foreach (var day in new[] { -1f, float.NaN, 2f, 0f, 0.3f, 0.6f, 0.62f, 0.85f, 1f })
                Check(DayCycle.Sample(day), day);
            for (int i = 0; i <= 400; i++) Check(DayCycle.Sample(i / 400f), i / 400f);

            void Check(DaySample s, float day)
            {
                object boxed = s;
                foreach (var f in fields)
                {
                    var value = f.GetValue(boxed);
                    if (value is float x) Assert.IsTrue(float.IsFinite(x), $"{f.Name} at {day}");
                    else if (value is Color c)
                        Assert.IsTrue(float.IsFinite(c.r) && float.IsFinite(c.g) && float.IsFinite(c.b) && float.IsFinite(c.a), $"{f.Name} at {day}");
                }
            }
        }

        [Test]
        public void RippleStartsAtTheTowerAndReachesTheHorizon()
        {
            float previous = -1f;
            for (int i = 0; i <= 100; i++)
            {
                float r = DayCycle.IgniteRadius(i / 100f, 1300f);
                Assert.GreaterOrEqual(r, previous);
                previous = r;
            }
            Assert.Less(DayCycle.IgniteRadius(0f, 1300f), 10f);
            Assert.AreEqual(1300f, DayCycle.IgniteRadius(1f, 1300f), 1e-3f);
        }

        [Test]
        public void DouseRunsTheRippleBackToTheTower()
        {
            float previous = float.MaxValue;
            for (int i = 0; i <= 100; i++)
            {
                float r = DayCycle.DouseRadius(i / 100f, 1300f);
                Assert.LessOrEqual(r, previous);
                previous = r;
            }
            Assert.AreEqual(1300f, DayCycle.DouseRadius(0f, 1300f), 1e-3f);
            Assert.Less(DayCycle.DouseRadius(1f, 1300f), 10f);
        }

        [Test]
        public void LightsAreOffAheadOfTheRippleAndSteadyWellBehindIt()
        {
            Assert.Less(EmissionBands.IgniteLevel(100f, 50f, 200f, 0.3f, 1f), 0f);
            Assert.Less(EmissionBands.IgniteLevel(0f, 0f, 0f, 0f, 1f), 0f);
            Assert.AreEqual(1f, EmissionBands.IgniteLevel(1e5f, 220f, 500f, 0.3f, 7f), 1e-4f);
        }

        [Test]
        public void BeforeTheRipple_FacadesAndFloodlightsStayDark_LightFittingsGlow()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            var facade = new Material(lit); facade.SetColor("_EmissionColor", Color.white);
            var fitting = new Material(lit); fitting.SetColor("_EmissionColor", Color.white);
            var flood = new Material(lit); flood.SetColor("_EmissionColor", Color.white);
            var bands = new EmissionBands(new[] { facade }, new[] { fitting }, new[] { flood });
            bands.Apply(new DaySample { windowDim = 0f, windowBoost = 0f, lampLevel = 0f }, 0f, 0f, 0f);
            for (int b = 0; b < EmissionBands.BandCount; b++)
            {
                Assert.AreEqual(0f, bands.BandMaterial(facade, b).GetColor("_EmissionColor").maxColorComponent, 1e-4f, "facade");
                Assert.AreEqual(0f, bands.BandMaterial(flood, b).GetColor("_EmissionColor").maxColorComponent, 1e-4f, "flood");
                Assert.Greater(bands.BandMaterial(fitting, b).GetColor("_EmissionColor").maxColorComponent, 0.5f, "fitting");
            }
            foreach (var source in new[] { facade, fitting, flood })
            {
                for (int b = 0; b < EmissionBands.BandCount; b++) Object.DestroyImmediate(bands.BandMaterial(source, b));
                Object.DestroyImmediate(source);
            }
        }
    }
}
