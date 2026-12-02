using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopCollidersTests
    {
        GameObject root;

        [TearDown]
        public void TearDown() { if (root != null) Object.DestroyImmediate(root); }

        bool Solid(Vector3 p)
        {
            foreach (var box in root.GetComponentsInChildren<BoxCollider>())
            {
                if (box.isTrigger) continue;
                if (new Bounds(box.center, box.size).Contains(p)) return true;
            }
            return false;
        }

        [Test]
        public void ShopVolumeIsOpen_RestOfGroundMassIsSolid()
        {
            var plan = new BuildingPlan
            {
                lot = new Rect(0f, 0f, 20f, 30f), baseY = 0f, style = BuildingStyle.Walkup,
                floorHeight = 3.2f, groundHeight = 4.5f, wall = Mat.BrickRed, trim = Mat.StoneTrim, seed = 3,
            };
            plan.street[0] = true;
            plan.masses.Add(new MassPlan(plan.lot, 0f, 20f));
            // Face 0 runs from x = 20 toward x = 0 along z = 0, so s 4..14 covers x 6..16.
            var site = new ShopSite { face = 0, s0 = 4f, s1 = 14f, depth = 10f, door = new Vector2(11f, 0f), outward = Vector2.down };
            root = new GameObject("Colliders");
            BuildingBuilder.Build(plan, new MatMesh(), new MatMesh(), new MatMesh(), root.transform, site);

            Assert.IsFalse(Solid(new Vector3(11f, 1f, 5f)), "shop interior is walkable");
            Assert.IsFalse(Solid(new Vector3(11f, 1f, 0.15f)), "door gap is open");
            Assert.IsTrue(Solid(new Vector3(8f, 1f, 0.15f)), "display glass blocks beside the door");
            Assert.IsTrue(Solid(new Vector3(3f, 1f, 5f)), "beside the shop is solid");
            Assert.IsTrue(Solid(new Vector3(11f, 1f, 15f)), "behind the shop is solid");
            Assert.IsTrue(Solid(new Vector3(11f, 6f, 5f)), "above the shop is solid");
        }
    }
}
