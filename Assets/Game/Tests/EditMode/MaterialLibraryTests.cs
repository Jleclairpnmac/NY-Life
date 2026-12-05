using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class MaterialLibraryTests
    {
        [Test]
        public void EveryGlowingMaterial_HasEmissionSwitchedOn()
        {
            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                var m = MaterialLibrary.Get(id);
                if (m.shader.name != "Universal Render Pipeline/Lit") continue;
                if (m.GetColor("_EmissionColor").maxColorComponent <= 0f) continue;
                Assert.IsTrue(m.IsKeywordEnabled("_EMISSION"), $"{id} has a glow colour but _EMISSION is off");
                Assert.AreEqual(MaterialGlobalIlluminationFlags.None,
                    m.globalIlluminationFlags & MaterialGlobalIlluminationFlags.EmissiveIsBlack, $"{id} is flagged EmissiveIsBlack");
            }
        }
    }
}
