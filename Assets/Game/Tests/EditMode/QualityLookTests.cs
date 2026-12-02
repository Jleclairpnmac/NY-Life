using NUnit.Framework;
using NycGame.Look;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace NycGame.Tests
{
    public class QualityLookTests
    {
        VolumeProfile profile;
        ReflectionProbe[] cityProbes;
        Light[] shopLights;
        ReflectionProbe[] shopProbes;
        GameObject root;
        float lodBias;

        [SetUp]
        public void SetUp()
        {
            lodBias = QualitySettings.lodBias;
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            profile.Add<Bloom>(true);
            root = new GameObject("QualityLookTest");
            cityProbes = new ReflectionProbe[3];
            for (int i = 0; i < 3; i++) cityProbes[i] = new GameObject($"probe{i}").AddComponent<ReflectionProbe>();
            shopLights = new[] { new GameObject("light").AddComponent<Light>() };
            shopProbes = new[] { new GameObject("shopProbe").AddComponent<ReflectionProbe>() };
            foreach (var c in new Component[] { cityProbes[0], cityProbes[1], cityProbes[2], shopLights[0], shopProbes[0] })
                c.transform.SetParent(root.transform);
        }

        [TearDown]
        public void TearDown()
        {
            Shader.DisableKeyword(QualityLook.InteriorOffKeyword);
            QualitySettings.lodBias = lodBias;
            Object.DestroyImmediate(root);
            foreach (var c in profile.components) Object.DestroyImmediate(c);
            Object.DestroyImmediate(profile);
        }

        int EnabledProbes() { int n = 0; foreach (var p in cityProbes) if (p.enabled) n++; return n; }

        [Test]
        public void Low_TurnsOffInteriorsBloomProbesAndShopLights()
        {
            QualityLook.Apply(0, profile, cityProbes, shopLights, shopProbes);
            Assert.IsTrue(Shader.IsKeywordEnabled(QualityLook.InteriorOffKeyword));
            profile.TryGet<Bloom>(out var bloom);
            Assert.IsFalse(bloom.active);
            Assert.AreEqual(0.45f, QualitySettings.lodBias, 1e-4f);
            Assert.AreEqual(0, EnabledProbes());
            Assert.IsFalse(shopLights[0].enabled);
            Assert.IsFalse(shopProbes[0].enabled);
        }

        [Test]
        public void Medium_KeepsOneProbe_AndNoShopProbes()
        {
            QualityLook.Apply(1, profile, cityProbes, shopLights, shopProbes);
            Assert.IsFalse(Shader.IsKeywordEnabled(QualityLook.InteriorOffKeyword));
            profile.TryGet<Bloom>(out var bloom);
            Assert.IsTrue(bloom.active);
            Assert.AreEqual(1f, QualitySettings.lodBias, 1e-4f);
            Assert.AreEqual(1, EnabledProbes());
            Assert.IsTrue(cityProbes[0].enabled);
            Assert.IsTrue(shopLights[0].enabled);
            Assert.IsFalse(shopProbes[0].enabled);
        }

        [Test]
        public void High_EnablesEverything()
        {
            QualityLook.Apply(0, profile, cityProbes, shopLights, shopProbes);
            QualityLook.Apply(2, profile, cityProbes, shopLights, shopProbes);
            Assert.IsFalse(Shader.IsKeywordEnabled(QualityLook.InteriorOffKeyword));
            Assert.AreEqual(1.7f, QualitySettings.lodBias, 1e-4f);
            Assert.AreEqual(3, EnabledProbes());
            Assert.IsTrue(shopLights[0].enabled);
            Assert.IsTrue(shopProbes[0].enabled);
        }
    }
}
