using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class PropLibraryTests
    {
        static readonly Prop[] Penthouse =
        {
            Prop.SofaVelvet, Prop.SofaWine, Prop.ArmChairVelvet, Prop.ArmChairLeather, Prop.DiningTable, Prop.DiningChair,
            Prop.ArtFancy, Prop.ArtTall, Prop.ArtWide, Prop.Daybed, Prop.FirePit, Prop.SideTable,
        };

        [Test]
        public void EveryProp_HasASpec()
        {
            foreach (Prop p in System.Enum.GetValues(typeof(Prop))) Assert.IsTrue(PropLibrary.HasSpec(p), p.ToString());
        }

        [Test]
        public void PenthouseProps_StayUnderTenThousandTriangles()
        {
            foreach (var p in Penthouse)
            {
                int n = PropLibrary.TriangleCount(p);
                Assert.Greater(n, 0, p.ToString());
                Assert.LessOrEqual(n, 10000, p.ToString());
            }
        }

        static Material[] Mats(Prop p) => PropLibrary.Get(p).GetComponent<MeshRenderer>().sharedMaterials;

        [Test]
        public void TintedProps_WearTheirOwnRecolouredTexture()
        {
            foreach (var (prop, tint) in new[] { (Prop.SofaVelvet, "emerald"), (Prop.SofaWine, "wine"), (Prop.ArmChairVelvet, "emerald"), (Prop.ArmChairLeather, "cognac") })
            {
                var m = Mats(prop).Single();
                Assert.IsTrue(m.name.EndsWith("_" + tint), $"{prop} uses {m.name}");
                StringAssert.Contains("_" + tint, m.GetTexture("_BaseMap").name, prop.ToString());
            }
        }

        [Test]
        public void PictureFrames_HaveNoGlowingGlass()
        {
            foreach (var prop in new[] { Prop.ArtFancy, Prop.ArtTall, Prop.ArtWide })
                foreach (var m in Mats(prop))
                {
                    Assert.IsFalse(m.name.EndsWith("_glass"), $"{prop} {m.name}");
                    Assert.LessOrEqual(m.GetColor("_EmissionColor").maxColorComponent, 0f, $"{prop} {m.name} glows");
                }
        }
    }
}
