# Better Buildings Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Detailed NYC facades with fake-room windows, 8 enterable shops, four landmark lookalikes, a varied
distant skyline and warmer glowing sunset lighting, with Low quality still playable on phones.

**Architecture:** Pure layout classes (`FacadeLayout`, `ShopPlanner`, landmark placements) decide where
everything goes and are unit tested in EditMode. Editor builders (`FacadeBuilder`, `RoofBuilder`, `DetailKit`,
`ShopBuilder`, `LandmarkBuilder`, `SkylineRing`) turn those decisions into merged meshes during
`WorldBuilder.BuildCityScene`. Two new URP shaders (`InteriorWindow`, `FarFacade`) carry most of the visual
gain cheaply; a runtime `QualityLook` switches expensive features per quality level.

**Tech Stack:** Unity 6000.6.11f1, URP 17.6, HLSL (URP ShaderLibrary), NUnit EditMode tests, `unity` CLI.

## Global Constraints

- Spec: `docs/superpowers/specs/2026-12-01-better-buildings-design.md`.
- Grid: 5×5 blocks of 130 × 100 m, avenues 30 m (along Z, +Z is north), streets 20 m, sidewalks 4.5 m,
  sidewalk top y = 0.15. Meridian centre (415, 310). Camera far plane 3000 m.
- Lit windows: about 17 % of tower windows, 20 % of low-rise windows. AC units about 12 % of residential
  windows on floors 2+. Roll-down gates about 15 % of shop bays. Painted ads on about 30 % of exposed low-rise
  side spans taller than 3 m.
- Shops: exactly 8, types Bodega, Coffee, Pizza, Pharmacy, Boutique, Bar, Bakery, Flowers; 8–12 m wide,
  9–12 m deep, door 1.4 m, ≤ 30k triangles each, enabled within 40 m, disabled beyond 50 m.
- Landmarks: Empire State 381 m roof / 443 m tip; Chrysler 319 m; pencil towers 426–472 m; One World Trade
  417 m roof / 541 m spire, 2.4 km south. Every landmark ≥ 450 m from the Meridian and outside the grid.
- Quality: Low = flat windows, detail kit ≈ 40 m, no probes, no bloom, no shop point lights; Medium =
  interior windows, ≈ 90 m, 1 probe, bloom, shop lights; High = ≈ 150 m, several probes, shop probes.
- Budgets: ≤ 600k visible triangles on Low, ≤ 1.5M on High; ≤ 100 extra draw calls on Medium; ≤ 6 MB extra
  download; world rebuild ≤ 2 minutes slower than today (about 60 s now).
- Assets CC0 only. Git identity stays Anonymous; never use the user's real name. Never take desktop
  screenshots; use Unity render captures or headless page screenshots only.
- Commands (PowerShell, from the project root; run `Start-Sleep 2` after writing files before compiling):
  - Compile: `unity recompile . --format json` (check `"failed": false`)
  - Tests: `unity command test run --filter NycGame.Tests --project-path . --format json`
  - Editor script: `unity command script eval --file AgentScripts/<name>.cs --timeout 1500 --project-path .`
  - Rebuild world: `AgentScripts/build_world.cs`; captures: `AgentScripts/capture_buildings.cs`,
    `AgentScripts/capture_street.cs`; NaN/brightness scan: `AgentScripts/probe_flash.cs`.

## Deviations from the spec, decided while planning

- The interior atlas holds 16 cells: 12 room interiors (8 apartment, 4 office) and 4 shop interiors, instead of
  16 rooms plus 4 shops. This keeps one 1024² texture.
- `FacadeLayout` and `ShopPlanner` live in the editor assembly (`NycGame.EditorTools`) next to the builders
  that use them; the EditMode test assembly already references it (see `MeshBuilderTests`).

## File structure

| File | Responsibility |
|---|---|
| `Assets/Game/Editor/MeshBuilder.cs` (modify) | Optional per-vertex `Vector4` data in UV2 |
| `Assets/Game/Editor/MatMesh.cs` (modify) | Carries UV2 through `Build` |
| `Assets/Game/Editor/City/BuildingPlanner.cs` | Styles, floors, masses, materials (moved from `BuildingBuilder.Plan`), new styles |
| `Assets/Game/Editor/City/FacadeLayout.cs` | Pure per-face layout: windows, shops, entrance, fire escapes, AC, ads, exposed spans |
| `Assets/Game/Editor/City/FacadeBuilder.cs` | Layout → walls, recessed windows, surrounds, cornices, bands, storefronts |
| `Assets/Game/Editor/City/RoofBuilder.cs` | Parapets, bulkheads, water towers, vents on a free-cell roof grid |
| `Assets/Game/Editor/City/DetailKit.cs` | Fire escape, AC unit, awning, canopy, gate, water tower, vent meshes appended by transform |
| `Assets/Game/Editor/City/BuildingBuilder.cs` (shrinks) | `Build(plan, …)` orchestration only; keeps the signature `CityBuilder` uses |
| `Assets/Game/Editor/City/ShopPlanner.cs` | Pure: picks 8 shop sites and types |
| `Assets/Game/Editor/City/ShopBuilder.cs` | Shop interiors, doors, furniture, lights, clerk, colliders |
| `Assets/Game/Editor/City/LandmarkBuilder.cs` | Placements (pure) and meshes for the four landmarks |
| `Assets/Game/Editor/City/SkylineRing.cs` (modify) | Archetypes, landmark placement, aviation lights |
| `Assets/Game/Editor/Look/InteriorAtlas.cs` | Generates interior atlas, room palette and sign atlas textures |
| `Assets/Game/Editor/Look/MaterialLibrary.cs` (modify) | `Mat.InteriorWindow`, `Mat.FarFacade`, awning/sign/shop materials |
| `Assets/Game/Editor/Look/LookSetup.cs` | Reflection probes, fog, bloom tuning at build time |
| `Assets/Game/Shaders/InteriorWindow.shader` | Interior mapping with flat fallback keyword `_INTERIOR_OFF` |
| `Assets/Game/Shaders/FarFacade.shader` | Hashed lit window grid, vertex colour facade, blinking aviation lights |
| `Assets/Game/Runtime/Look/QualityLook.cs` | Per-quality toggles (keyword, bloom, probes, LOD bias, shop lights) |
| `Assets/Game/Runtime/World/ShopInteriorStreamer.cs` | Enables shop interiors by player distance |
| `Assets/Game/Runtime/World/AreaZone.cs` (modify) | `Area.Shop` |
| `Assets/Game/Runtime/Audio/AmbientAudio.cs` (modify) | Muffled street and a shop ambience in `Area.Shop` |
| `Assets/Game/Editor/City/CityBuilder.cs` (modify) | Uses planner, passes neighbours as spans, runs shops, Props LOD renderer |
| `Assets/Game/Editor/WorldBuilder.cs` (modify) | Calls `LookSetup`, adds `QualityLook`, `ShopInteriorStreamer` |
| `Assets/Game/Tests/EditMode/FacadeLayoutTests.cs` etc. | One test file per pure unit |

---

### Task 1: Per-vertex window data (UV2) in the mesh helpers

**Files:**
- Modify: `Assets/Game/Editor/MeshBuilder.cs`, `Assets/Game/Editor/MatMesh.cs`
- Test: `Assets/Game/Tests/EditMode/MeshBuilderTests.cs`

**Interfaces:**
- Produces: `MeshBuilder.AddQuad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int submesh, Vector2 uvA, Vector2 uvC, Vector4 data)`
  (all four vertices get `data` in UV channel 2, i.e. `mesh.GetUVs(2, List<Vector4>)`); quads added without
  data get `Vector4.zero`. `MatMesh.Quad(Mat, a, b, c, d, Vector2 uvA, Vector2 uvC, Vector4 data)`.
  `MatMesh.Build` keeps UV2 when merging parts.

- [ ] **Step 1: Write the failing test**

```csharp
[Test]
public void QuadData_IsStoredInUv2_AndDefaultsToZero()
{
    var mb = new MeshBuilder(1);
    mb.AddQuad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 0, 1f);
    mb.AddQuad(Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, 0, Vector2.zero, Vector2.one, new Vector4(3f, 1f, 0.5f, 2f));
    var mesh = mb.Build("data");
    var data = new System.Collections.Generic.List<Vector4>();
    mesh.GetUVs(2, data);
    Assert.AreEqual(8, data.Count);
    Assert.AreEqual(Vector4.zero, data[0]);
    Assert.AreEqual(new Vector4(3f, 1f, 0.5f, 2f), data[7]);
    Object.DestroyImmediate(mesh);
}

[Test]
public void MatMeshBuild_KeepsUv2()
{
    var mm = new MatMesh();
    mm.Quad(Mat.Window, Vector3.zero, Vector3.right, Vector3.right + Vector3.up, Vector3.up, Vector2.zero, Vector2.one, new Vector4(5f, 0f, 0f, 1f));
    var (mesh, _) = mm.Build("mm");
    var data = new System.Collections.Generic.List<Vector4>();
    mesh.GetUVs(2, data);
    Assert.AreEqual(5f, data[0].x);
    Object.DestroyImmediate(mesh);
}
```

- [ ] **Step 2: Run** `unity command test run --filter NycGame.Tests.MeshBuilderTests --project-path . --format json`. Expected: compile error (overloads missing).
- [ ] **Step 3: Implement.** Add `readonly List<Vector4> data = new List<Vector4>()` to `MeshBuilder`; every existing
  `vertices.Add` path appends `Vector4.zero`; the new overload appends `data` four times. `Build` calls
  `mesh.SetUVs(2, data)` only when any entry is non-zero. In `MatMesh.Build`, read each part's UV2 with
  `GetUVs(2, …)` (zero-fill when absent) and set it on the combined mesh.
- [ ] **Step 4: Run all tests.** Expected: all pass (72).
- [ ] **Step 5: Commit** `git add Assets/Game/Editor/MeshBuilder.cs Assets/Game/Editor/MatMesh.cs Assets/Game/Tests/EditMode/MeshBuilderTests.cs; git commit -m "Store per-window data in UV2"`

---

### Task 2: BuildingPlanner split and new styles

**Files:**
- Create: `Assets/Game/Editor/City/BuildingPlanner.cs`
- Modify: `Assets/Game/Editor/City/BuildingBuilder.cs` (remove `Plan`, `Inset`, `FarMaterial` → planner), `Assets/Game/Editor/City/CityBuilder.cs` (call `BuildingPlanner.Plan`)
- Test: `Assets/Game/Tests/EditMode/BuildingPlannerTests.cs`

**Interfaces:**
- Produces:
  - `enum BuildingStyle { Brownstone, Walkup, CastIronLoft, StoneTower, ArtDecoTower, ConcreteTower, GlassTower }`
    (`IsTower` stays `style >= StoneTower`).
  - `BuildingPlan` gains `int id` and `List<NeighborSpan>[] neighbors = new List<NeighborSpan>[4]` replacing
    `neighborTop`; `struct NeighborSpan { float s0, s1, top; }` in face coordinates (s along `GetFace(lot, f).r`).
  - `static BuildingPlan BuildingPlanner.Plan(Rect lot, float baseY, bool[] street, bool avenue, float maxHeight, System.Random rng)`
  - `static void BuildingPlanner.ComputeNeighbors(List<BuildingPlan> plans)` (moved from `CityBuilder`, now per span).
  - `static Mat BuildingPlanner.FarMaterial(BuildingPlan p)`.

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class BuildingPlannerTests
    {
        static BuildingPlan Make(int seed, float width = 24f, bool avenue = true) =>
            BuildingPlanner.Plan(new Rect(0, 0, width, 30f), 0.15f, new[] { true, false, false, false }, avenue, 190f, new System.Random(seed));

        [Test]
        public void SameSeed_SamePlan()
        {
            var a = Make(7); var b = Make(7);
            Assert.AreEqual(a.style, b.style);
            Assert.AreEqual(a.Top, b.Top, 1e-4f);
            Assert.AreEqual(a.masses.Count, b.masses.Count);
        }

        [Test]
        public void NewStylesAppear()
        {
            var seen = new HashSet<BuildingStyle>();
            for (int s = 0; s < 400; s++) { seen.Add(Make(s).style); seen.Add(Make(s, 14f, false).style); }
            Assert.Contains(BuildingStyle.CastIronLoft, new List<BuildingStyle>(seen));
            Assert.Contains(BuildingStyle.ArtDecoTower, new List<BuildingStyle>(seen));
        }

        [Test]
        public void ArtDeco_HasSetbacks_CastIron_HasTallFloors()
        {
            for (int s = 0; s < 400; s++)
            {
                var p = Make(s, 30f);
                if (p.style == BuildingStyle.ArtDecoTower && p.Top > 60f) Assert.GreaterOrEqual(p.masses.Count, 3);
                if (p.style == BuildingStyle.CastIronLoft) Assert.AreEqual(3.6f, p.floorHeight, 1e-4f);
            }
        }

        [Test]
        public void Neighbors_ArePerSpan()
        {
            var low = Make(1); low.lot = new Rect(0, 0, 10, 30); low.masses.Clear(); low.masses.Add(new MassPlan(low.lot, 0.15f, 12f));
            var tall = Make(2); tall.lot = new Rect(10, 0, 20, 30); tall.masses.Clear(); tall.masses.Add(new MassPlan(tall.lot, 0.15f, 80f));
            for (int i = 0; i < 4; i++) { low.street[i] = false; tall.street[i] = false; }
            BuildingPlanner.ComputeNeighbors(new List<BuildingPlan> { low, tall });
            var spans = tall.neighbors[3];
            Assert.AreEqual(1, spans.Count);
            Assert.AreEqual(12f, spans[0].top, 1e-3f);
            Assert.AreEqual(30f, spans[0].s1 - spans[0].s0, 1e-3f);
        }
    }
}
```

- [ ] **Step 2: Run tests.** Expected: compile errors.
- [ ] **Step 3: Implement.** Move `Plan`/`Inset`/`FarMaterial` into `BuildingPlanner`. Style rolls: narrow
  (< 16 m) Brownstone 0.45 / Walkup 0.4 / CastIronLoft 0.15; avenue Walkup 0.18, CastIronLoft 0.1, StoneTower
  0.22, ArtDecoTower 0.15, GlassTower 0.2, ConcreteTower rest; street Brownstone 0.28, Walkup 0.3,
  CastIronLoft 0.12, StoneTower 0.14, ArtDecoTower 0.06, ConcreteTower 0.05, GlassTower rest. CastIronLoft:
  `Mat.CastIron` (new, dark painted metal) or `Mat.Sandstone`, floorHeight 3.6, ground 4.8, 5–7 floors.
  ArtDecoTower: `Mat.Sandstone`/`Mat.BrickBrown`, floorHeight 3.5, ground 5.2, 20–40 floors, a setback every
  8–12 floors inset 2.5 m each (until the rect is under 10 m), last mass gets `crown = true` (new bool on
  `BuildingPlan`). `ComputeNeighbors` records each touching neighbour's overlap as a `NeighborSpan` with
  `top = neighbour.BaseTop`, using `GetFace` orientation (make `GetFace` `internal static` in `BuildingBuilder`).
  Update `BuildingBuilder.BuildFace` callers to derive the old single `hiddenBelow` as the minimum span top when
  spans cover ≥ 90 % (temporary until Task 5).
- [ ] **Step 4: Run all tests; rebuild the world; run `capture_buildings.cs`.** Expected: tests pass; city looks the
  same apart from the new styles.
- [ ] **Step 5: Commit** "Split building planning and add Art Deco and cast-iron styles".

---

### Task 3: FacadeLayout

**Files:**
- Create: `Assets/Game/Editor/City/FacadeLayout.cs`
- Test: `Assets/Game/Tests/EditMode/FacadeLayoutTests.cs`

**Interfaces:**
- Consumes: `BuildingStyle`, `NeighborSpan`.
- Produces (namespace `NycGame.EditorTools`, all rects in face space: x = s along the face, y = world height):
  - `struct FaceInput { float width, y0, y1, floorHeight, groundHeight; bool hasGround, street, residential; BuildingStyle style; List<NeighborSpan> neighbors; Vector2? reservedShop; int seed; }`
    (`reservedShop` = s-range kept for an enterable shop).
  - `struct WindowSlot { Rect rect; int room; bool lit, warm; float blind; bool ac; }` (`room` 0–11)
  - `struct ShopBay { Rect rect; bool awning; int awningColor; int sign; float gate; bool enterable; }` (`sign` 0–15, `gate` 0–1)
  - `struct FireEscape { float s0, s1, y0, y1; }`
  - `struct PaintedAd { Rect rect; int variant; }` (`variant` 0–7)
  - `class FacadeLayout { List<WindowSlot> windows; List<ShopBay> shops; Rect? entrance; List<FireEscape> fireEscapes; List<PaintedAd> ads; List<Rect> exposed; List<(float y0, float y1)> rows; float corniceY; static FacadeLayout Build(FaceInput f); }`
    (`corniceY` = NaN when none).
  - `const float FacadeLayout.MinExposedHeight = 3f;`

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class FacadeLayoutTests
    {
        static FaceInput Street(BuildingStyle style, float width = 24f, int seed = 1) => new FaceInput
        {
            width = width, y0 = 0.15f, y1 = 0.15f + 4.2f + 6 * 3.1f, floorHeight = 3.1f, groundHeight = 4.2f,
            hasGround = true, street = true, residential = true, style = style, neighbors = new List<NeighborSpan>(), seed = seed,
        };

        static IEnumerable<Rect> Solids(FacadeLayout l)
        {
            foreach (var w in l.windows) yield return w.rect;
            foreach (var s in l.shops) yield return s.rect;
            if (l.entrance.HasValue) yield return l.entrance.Value;
            foreach (var a in l.ads) yield return a.rect;
        }

        static bool Overlap(Rect a, Rect b) => a.xMin < b.xMax - 1e-3f && b.xMin < a.xMax - 1e-3f && a.yMin < b.yMax - 1e-3f && b.yMin < a.yMax - 1e-3f;

        [TestCase(BuildingStyle.Brownstone)] [TestCase(BuildingStyle.Walkup)] [TestCase(BuildingStyle.CastIronLoft)]
        [TestCase(BuildingStyle.StoneTower)] [TestCase(BuildingStyle.ArtDecoTower)] [TestCase(BuildingStyle.ConcreteTower)]
        public void ElementsStayInsideFace_AndNeverOverlap(BuildingStyle style)
        {
            for (int seed = 0; seed < 50; seed++)
            {
                var f = Street(style, 9f + seed % 30, seed);
                var l = FacadeLayout.Build(f);
                var solids = new List<Rect>(Solids(l));
                foreach (var r in solids)
                {
                    Assert.GreaterOrEqual(r.xMin, -1e-3f); Assert.LessOrEqual(r.xMax, f.width + 1e-3f);
                    Assert.GreaterOrEqual(r.yMin, f.y0 - 1e-3f); Assert.LessOrEqual(r.yMax, f.y1 + 1e-3f);
                }
                for (int i = 0; i < solids.Count; i++)
                for (int j = i + 1; j < solids.Count; j++)
                    Assert.IsFalse(Overlap(solids[i], solids[j]), $"{style} seed {seed}: {solids[i]} overlaps {solids[j]}");
            }
        }

        [Test]
        public void FireEscapes_OnWalkups_AboveGround_NotOverEntrance()
        {
            int found = 0;
            for (int seed = 0; seed < 40; seed++)
            {
                var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 20f, seed));
                foreach (var fe in l.fireEscapes)
                {
                    found++;
                    Assert.GreaterOrEqual(fe.y0, 0.15f + 4.2f - 1e-3f);
                    if (l.entrance.HasValue) Assert.IsTrue(fe.s1 <= l.entrance.Value.xMin + 1e-3f || fe.s0 >= l.entrance.Value.xMax - 1e-3f);
                }
            }
            Assert.Greater(found, 20);
        }

        [Test]
        public void ExposedSideSpans_GetDetail()
        {
            var f = Street(BuildingStyle.StoneTower, 30f);
            f.street = false; f.y1 = 80f;
            f.neighbors = new List<NeighborSpan> { new NeighborSpan { s0 = 0f, s1 = 30f, top = 20f } };
            var l = FacadeLayout.Build(f);
            Assert.AreEqual(1, l.exposed.Count);
            Assert.AreEqual(20f, l.exposed[0].yMin, 1e-3f);
            Assert.IsTrue(l.windows.Exists(w => w.rect.yMin >= 20f), "tower lot-line windows above the neighbour");
            Assert.IsFalse(l.windows.Exists(w => w.rect.yMin < 20f), "no windows behind the neighbour");
        }

        [Test]
        public void LowRiseExposedSpans_SometimesGetAds()
        {
            int ads = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var f = Street(BuildingStyle.Walkup, 25f, seed);
                f.street = false;
                ads += FacadeLayout.Build(f).ads.Count;
            }
            Assert.That(ads, Is.InRange(8, 35));
        }

        [Test]
        public void DataStaysInRange_AndLitShareIsRight()
        {
            int lit = 0, total = 0;
            for (int seed = 0; seed < 30; seed++)
            {
                var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 24f, seed));
                foreach (var w in l.windows)
                {
                    Assert.That(w.room, Is.InRange(0, 11)); Assert.That(w.blind, Is.InRange(0f, 1f));
                    total++; if (w.lit) lit++;
                }
                foreach (var s in l.shops) { Assert.That(s.sign, Is.InRange(0, 15)); Assert.That(s.gate, Is.InRange(0f, 1f)); }
            }
            Assert.That(lit / (float)total, Is.InRange(0.14f, 0.26f));
        }

        [Test]
        public void ReservedShop_IsEnterableBay()
        {
            var f = Street(BuildingStyle.Walkup, 24f);
            f.reservedShop = new Vector2(4f, 14f);
            var l = FacadeLayout.Build(f);
            var bay = l.shops.Find(s => s.enterable);
            Assert.AreEqual(4f, bay.rect.xMin, 1e-3f); Assert.AreEqual(14f, bay.rect.xMax, 1e-3f);
        }

        [Test]
        public void NarrowFace_DropsExtrasInsteadOfOverlapping()
        {
            var l = FacadeLayout.Build(Street(BuildingStyle.Walkup, 4f));
            Assert.IsFalse(l.entrance.HasValue && l.shops.Count > 0);
            Assert.AreEqual(0, l.fireEscapes.Count);
        }

        [Test]
        public void SameSeed_SameLayout()
        {
            var a = FacadeLayout.Build(Street(BuildingStyle.CastIronLoft, 22f, 9));
            var b = FacadeLayout.Build(Street(BuildingStyle.CastIronLoft, 22f, 9));
            Assert.AreEqual(a.windows.Count, b.windows.Count);
            for (int i = 0; i < a.windows.Count; i++) Assert.AreEqual(a.windows[i].rect, b.windows[i].rect);
        }
    }
}
```

- [ ] **Step 2: Run tests.** Expected: compile errors.
- [ ] **Step 3: Implement `FacadeLayout.Build`.**
  - `rng = new System.Random(seed)`. Rows: ground row (if `hasGround`) then floors of `floorHeight` up to `y1`.
  - Exposed rects: if `street`, one rect `[0,width]×[y0,y1]`. Otherwise subtract each neighbour span's
    `[s0,s1]×[y0,top]` from the face; keep pieces at least `MinExposedHeight` tall and 2 m wide.
  - Window bays by style: Brownstone bay 2.7 m (win 1.15 × 1.95), Walkup 2.4 (1.0 × 1.7), CastIronLoft 3.0
    (1.6 × 2.6), StoneTower 2.2 (1.25 × 1.9), ArtDeco 2.0 (1.1 × 2.2) with every 3rd pier doubled,
    ConcreteTower 1.9 (1.45 × 2.1). Grouping: per building pick singles/pairs/triples (0.5/0.3/0.2); within a
    group the pier is 0.35 m, between groups the normal pier. Windows are only placed inside exposed rects and
    not in the ground row. GlassTower returns no windows (curtain wall stays a material).
  - Per window: `room = rng.Next(residential ? 8 : 12)` (offices are 8–11), lit share 0.2 low-rise / 0.17 tower,
    `warm = rng.NextDouble() < 0.65`, `blind = rng.NextDouble() < 0.4 ? (float)rng.NextDouble() : 0`,
    `ac = residential && row index ≥ 1 && rng.NextDouble() < 0.12`.
  - Ground row on street faces: if width ≥ 7 m place an entrance (1.8 m wide, 3 m tall) centred on a pier
    near the middle for residential/tower styles; remaining width split into shop bays of 4–5.5 m with 0.6 m
    piers, never overlapping the entrance or `reservedShop` (which becomes one `enterable` bay). If width < 7 m
    use either an entrance or one shop bay, not both. Shops: `awning = rng.NextDouble() < 0.55`,
    `awningColor = rng.Next(6)`, `sign = rng.Next(16)`, `gate = rng.NextDouble() < 0.15 ? 0.3f + 0.6f*(float)rng.NextDouble() : 0`.
  - Fire escapes: Walkup and CastIronLoft street faces with ≥ 4 bays: one or two 2-bay spans chosen away from
    the entrance, from the first floor row to the top row.
  - Ads: for each exposed rect on a non-street low-rise face taller than `MinExposedHeight`, with probability
    0.3 an ad covering 60–80 % of it (variant `rng.Next(8)`). Windows are not placed inside ads.
  - `corniceY = y1` for Brownstone/Walkup/CastIronLoft street faces, NaN otherwise.
- [ ] **Step 4: Run all tests.** Expected: all pass.
- [ ] **Step 5: Commit** "Add pure facade layout".

---

### Task 4: Interior atlas and InteriorWindow shader

**Files:**
- Create: `Assets/Game/Editor/Look/InteriorAtlas.cs`, `Assets/Game/Shaders/InteriorWindow.shader`
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs` (`Mat.InteriorWindow`)
- Create: `AgentScripts/capture_window_closeup.cs`

**Interfaces:**
- Produces: `InteriorAtlas.Rooms()` → `Texture2D` 1024² (4×4 cells of 256², cells 0–7 apartment, 8–11
  office, 12–15 shop: back wall with furniture silhouettes, cell alpha = furniture mask);
  `InteriorAtlas.Palette()` → 16×4 texture (rows: wall, floor, ceiling, light tint per cell);
  `InteriorAtlas.Signs()` → 1024×512 (4×4 cells of 256×128 shop-name boards with the names Deli, Pizza,
  Pharmacy, Coffee, Bagels, Dry Cleaners, Nail Salon, Wine & Liquor, Hardware, Florist, Bakery, Shoes, Optical,
  Bank, Laundromat, Thai Food).
  Shader `NycGame/InteriorWindow`: UV0 = 0–1 across the glass; UV2 = (room 0–15, lit 0/1/2 = off/warm/cool,
  blind 0–1, depth in metres). Properties `_Rooms`, `_Palette`, `_LitStrength` (default 2.2), keyword
  `_INTERIOR_OFF`.
- Material conventions: one material `Mat.InteriorWindow` used for all windows and shop windows.

- [ ] **Step 1: Write `InteriorAtlas`.** Generate procedurally (like `ProceduralTextures`): per cell, back wall
  colour from the palette, a window-height band, 2–4 furniture silhouettes (sofa, lamp, shelf, desk, plant;
  shops: shelf rows, counter, deli case, clothing rack), and a soft ceiling-light spot. Save as PNG under
  `Assets/Game/Generated/Textures/` with `TextureTools` import settings (sRGB, mipmaps, max 1024). Signs: dark
  board with light text drawn via a 5×7 pixel font scaled 4× (no TMP dependency) and a coloured border.
- [ ] **Step 2: Write the shader.** Vertex: pass UV0, UV2, world position, tangent-space view direction
  (tangent = quad's +s direction, built from mesh tangents; call `mesh.RecalculateTangents()` in
  `MatMesh.Build` when UV2 present). Fragment (interior mapping): the room is the box `[0,1]×[0,1]×[0,-depth]`
  in (u, v, z). Ray from `(uv, 0)` along the view direction; intersect the planes x=0/1, y=0/1, z=-depth; the
  nearest hit picks back wall (atlas cell from room index), floor/ceiling/sides (palette colours shaded by
  distance). Composite furniture silhouettes from the cell alpha at 60 % depth with parallax. Blind: if
  `uv.y > 1 - blind` show a pale blind colour. Lit: multiply by palette light tint and add emission
  `_LitStrength`; unlit rooms are dark (×0.15). Add Fresnel sky reflection from `unity_SpecCube0`
  (`GlossyEnvironmentReflection`), main-light specular and fog. `#pragma multi_compile _ _INTERIOR_OFF`: flat
  path = glass colour from palette light tint × lit + reflection, matching today's look. Include
  `ShadowCaster` and `DepthOnly` passes via `UsePass "Universal Render Pipeline/Lit/..."`, and a fallback
  `Fallback "Universal Render Pipeline/Lit"`.
- [ ] **Step 3: Add `Mat.InteriorWindow`** to `MaterialLibrary` (shader `NycGame/InteriorWindow`, textures from
  `InteriorAtlas`). Keep the old window materials for now.
- [ ] **Step 4: Verify.** Write `AgentScripts/capture_window_closeup.cs`: builds a temporary 3×3 grid of window
  quads with varied UV2 data in front of a camera in an empty scene and renders 3 angles to `Temp/Captures`.
  Run it, view the PNGs (parallax visible, lit/unlit/blinds distinct), and run `probe_flash.cs`-style NaN scan on
  the same frames (no NaN, max < 30).
- [ ] **Step 5: Commit** "Add interior-mapped window shader and atlases".

---

### Task 5: DetailKit, FacadeBuilder and RoofBuilder

**Files:**
- Create: `Assets/Game/Editor/City/DetailKit.cs`, `Assets/Game/Editor/City/FacadeBuilder.cs`, `Assets/Game/Editor/City/RoofBuilder.cs`
- Modify: `Assets/Game/Editor/City/BuildingBuilder.cs` (orchestration only), `Assets/Game/Editor/City/CityBuilder.cs` (Props LOD), `Assets/Game/Editor/Look/MaterialLibrary.cs` (`Awning0..5`, `SignBoard`, `CastIron`, `Gate`, `Mural`)
- Test: `Assets/Game/Tests/EditMode/DetailKitTests.cs`

**Interfaces:**
- Consumes: `FacadeLayout`, `BuildingPlan`, `Mat.InteriorWindow`, `MatMesh.Quad(..., Vector4 data)`.
- Produces:
  - `enum KitPiece { FireEscapeFloor, FireEscapeStair, AcUnit, Awning, Canopy, Gate, WaterTower, Vent, CorniceBracket }`
  - `static void DetailKit.Add(MatMesh target, KitPiece piece, Matrix4x4 transform, Vector3 size)` (size scales
    the unit piece; awning colour is chosen by the caller through `DetailKit.AddAwning(MatMesh, Matrix4x4, float width, int color)`).
  - `static int DetailKit.Triangles(KitPiece piece)` for budget checks.
  - `static void FacadeBuilder.Build(BuildingPlan p, MassPlan mass, int face, FacadeLayout layout, MatMesh detail, MatMesh props)`
  - `static void RoofBuilder.Build(BuildingPlan p, MassPlan mass, bool topMass, MatMesh detail, MatMesh props, System.Random rng)`
  - `BuildingBuilder.Build(BuildingPlan p, MatMesh detail, MatMesh props, MatMesh far, Transform colliderParent, Vector2? reservedShop = null)`

- [ ] **Step 1: Write failing tests** (kit pieces are well-formed and within triangle budgets):

```csharp
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class DetailKitTests
    {
        [TestCase(KitPiece.FireEscapeFloor, 300)] [TestCase(KitPiece.FireEscapeStair, 200)] [TestCase(KitPiece.AcUnit, 60)]
        [TestCase(KitPiece.Awning, 80)] [TestCase(KitPiece.Canopy, 120)] [TestCase(KitPiece.Gate, 40)]
        [TestCase(KitPiece.WaterTower, 600)] [TestCase(KitPiece.Vent, 80)] [TestCase(KitPiece.CorniceBracket, 40)]
        public void PieceIsValid_AndWithinBudget(KitPiece piece, int maxTriangles)
        {
            var mm = new MatMesh();
            DetailKit.Add(mm, piece, Matrix4x4.identity, Vector3.one);
            var (mesh, _) = mm.Build(piece.ToString());
            Assert.Greater(mesh.triangles.Length, 0);
            Assert.LessOrEqual(mesh.triangles.Length / 3, maxTriangles);
            Assert.AreEqual(mesh.triangles.Length / 3, DetailKit.Triangles(piece));
            foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
            Object.DestroyImmediate(mesh);
        }
    }
}
```

- [ ] **Step 2: Run tests.** Expected: compile errors.
- [ ] **Step 3: Implement `DetailKit`.** Each piece is built once into a cached `MeshBuilder`-like vertex list
  (positions, normals, UVs, material) and appended with the transform (normals by the inverse-transpose).
  Fire escape floor: 2-bay platform 4.8 × 1.2 m, slatted floor (box strips), railing posts and top rail;
  stair: diagonal stringers and 8 treads. AC unit 0.65 × 0.45 × 0.5 box with grille band. Awning: sloped
  fabric quad, valance and side triangles. Canopy: 2 m deep flat box with two poles and a lit underside
  (`Mat.WarmLight`). Gate: corrugated quad (`Mat.Gate`). Water tower: move the existing code from
  `BuildingBuilder.BuildRoof`, legs standing on y = 0 of the piece. Vent: cylinder with cap. Cornice bracket:
  wedge box.
- [ ] **Step 4: Implement `FacadeBuilder`** from the layout: wall pieces around every window and ad rect
  (reuse `Wall`, `Band`, recessed reveal logic from `InsetRow`), window quads with `Mat.InteriorWindow` and
  `data = (room, lit ? (warm ? 1 : 2) : 0, blind, depth)` where depth = 3.5 m (rooms) or 6 m (shops, room
  index 12 + shop variant). Stone surrounds/sills/lintels per style. Cornice: projecting box 0.6 m with
  `CorniceBracket` every 1.2 m into `props`. Shops: kick plate, display glass (shop interiors), sign band
  with `Mat.SignBoard` quads using UVs of the sign cell, awning or plain, gate quad lowered by `gate`.
  Enterable bays: leave a real opening (no glass back, door gap 1.4 m at the bay centre, glass to both sides).
  Entrances: lit door quad, canopy into `props`. Fire escapes and AC units into `props`. Ads: `Mat.Mural`
  quad (8 faded variants in one generated texture from `InteriorAtlas.Murals()`; add that method).
- [ ] **Step 5: Implement `RoofBuilder`.** Divide the roof into 3 × 3 m cells; place bulkhead, water tower
  (Walkup/CastIronLoft 45 %), and 0–4 vents into free cells only, each piece fully inside the parapet; Art Deco
  `crown` masses get a stepped crown (three shrinking boxes with lit band in `Mat.WarmLight`).
- [ ] **Step 6: Rewire `BuildingBuilder.Build`** to compute a `FaceInput` per mass face (neighbours, street, style,
  seed `p.seed * 31 + m * 4 + f`), call `FacadeLayout.Build`, `FacadeBuilder.Build`, `RoofBuilder.Build`. In
  `CityBuilder.BuildBlock` create a third renderer `Props` and set the LODGroup to
  `LOD(0.25, detail+props)`, `LOD(0.08, detail)`, `LOD(0, far)` so props drop first. Remove the old window
  materials from use.
- [ ] **Step 7: Verify.** Run tests, rebuild the world, `capture_buildings.cs`, `capture_street.cs`; view the PNGs
  (fire escapes on walk-ups, awnings and signs, cornices, no blank exposed walls, no floating water towers).
  Run `probe_flash.cs` (no NaN). Log triangles and renderers of the City scene with a new
  `AgentScripts/scene_budget.cs` (sum of `MeshFilter.sharedMesh` triangles for renderers inside the frustum of
  the five capture views; print per-view totals). Expected: ≤ 1.5M per view at LOD 0.
- [ ] **Step 8: Commit** "Rebuild facades with detail kit, interior windows and roofs".

---

### Task 6: ShopPlanner

**Files:**
- Create: `Assets/Game/Editor/City/ShopPlanner.cs`
- Test: `Assets/Game/Tests/EditMode/ShopPlannerTests.cs`

**Interfaces:**
- Produces:
  - `enum ShopType { Bodega, Coffee, Pizza, Pharmacy, Boutique, Bar, Bakery, Flowers }`
  - `struct ShopCandidate { int buildingId; int face; Vector2 faceStart; Vector2 faceDir; Vector2 outward; float faceWidth; float lotDepth; float groundHeight; Vector2Int block; }`
    (`faceStart` world XZ of s = 0, `faceDir` unit along s, `outward` unit toward the street)
  - `struct ShopSite { ShopType type; int buildingId; int face; float s0, s1, depth; Vector2 door; Vector2 outward; }`
  - `static List<ShopSite> ShopPlanner.Pick(IList<ShopCandidate> candidates, Vector2Int heroBlock, Vector2 heroCenter, IList<Vector2> props, int seed)`
  - `const float ShopPlanner.MinWidth = 8f, MaxWidth = 12f, MinDepth = 9f, MaxDepth = 12f, DoorWidth = 1.4f, PropClearance = 1.5f, MinGround = 4.2f;`

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Collections.Generic;
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class ShopPlannerTests
    {
        static readonly Vector2Int Hero = new Vector2Int(2, 2);
        static readonly Vector2 HeroCenter = new Vector2(415f, 310f);

        static List<ShopCandidate> Ring()
        {
            var list = new List<ShopCandidate>();
            int id = 0;
            for (int bx = 1; bx <= 3; bx++)
            for (int bz = 1; bz <= 3; bz++)
            {
                if (bx == 2 && bz == 2) continue;
                for (int k = 0; k < 4; k++)
                {
                    var start = new Vector2(100f + bx * 160f + k * 25f, 60f + bz * 120f);
                    list.Add(new ShopCandidate { buildingId = id++, face = 0, faceStart = start, faceDir = Vector2.right, outward = Vector2.down,
                        faceWidth = 10f + k * 3f, lotDepth = 14f + k, groundHeight = k == 0 ? 3.4f : 4.8f, block = new Vector2Int(bx, bz) });
                }
            }
            list.Add(new ShopCandidate { buildingId = id++, face = 0, faceStart = new Vector2(400f, 280f), faceDir = Vector2.right, outward = Vector2.down,
                faceWidth = 20f, lotDepth = 20f, groundHeight = 5f, block = Hero });
            return list;
        }

        [Test]
        public void PicksEightDistinctTypes_OnValidSites()
        {
            var c = Ring();
            var sites = ShopPlanner.Pick(c, Hero, HeroCenter, new List<Vector2>(), 3);
            Assert.AreEqual(8, sites.Count);
            Assert.AreEqual(8, new HashSet<ShopType>(sites.ConvertAll(s => s.type)).Count);
            foreach (var s in sites)
            {
                var cand = c.Find(x => x.buildingId == s.buildingId);
                Assert.AreNotEqual(Hero, cand.block);
                Assert.GreaterOrEqual(cand.groundHeight, ShopPlanner.MinGround);
                Assert.That(s.s1 - s.s0, Is.InRange(ShopPlanner.MinWidth, ShopPlanner.MaxWidth));
                Assert.GreaterOrEqual(s.s0, 0f); Assert.LessOrEqual(s.s1, cand.faceWidth);
                Assert.That(s.depth, Is.InRange(ShopPlanner.MinDepth, ShopPlanner.MaxDepth));
                Assert.LessOrEqual(s.depth, cand.lotDepth - 1f);
                Assert.AreEqual(cand.outward, s.outward);
            }
        }

        [Test]
        public void AtLeastOneShopOnEachSideOfTheMeridian()
        {
            var sites = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 5);
            var sides = new HashSet<int>();
            foreach (var s in sites)
            {
                var d = s.door - HeroCenter;
                sides.Add(Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? 1 : 3) : (d.y > 0 ? 0 : 2));
            }
            Assert.AreEqual(4, sides.Count);
        }

        [Test]
        public void DoorsKeepClearOfProps()
        {
            var c = Ring();
            var props = new List<Vector2>();
            foreach (var cand in c) props.Add(cand.faceStart + cand.faceDir * (cand.faceWidth * 0.5f) + cand.outward * 1f);
            var sites = ShopPlanner.Pick(c, Hero, HeroCenter, props, 7);
            foreach (var s in sites)
            foreach (var p in props)
                Assert.Greater(Vector2.Distance(s.door + s.outward * 1f, p), ShopPlanner.PropClearance - 1e-3f);
        }

        [Test]
        public void SameSeed_SameSites()
        {
            var a = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 11);
            var b = ShopPlanner.Pick(Ring(), Hero, HeroCenter, new List<Vector2>(), 11);
            for (int i = 0; i < a.Count; i++) { Assert.AreEqual(a[i].buildingId, b[i].buildingId); Assert.AreEqual(a[i].type, b[i].type); }
        }
    }
}
```

- [ ] **Step 2: Run tests.** Expected: compile errors.
- [ ] **Step 3: Implement.** Filter candidates: block is a neighbour of `heroBlock` (Chebyshev distance 1),
  `groundHeight ≥ MinGround`, `faceWidth ≥ MinWidth`, `lotDepth - 1 ≥ MinDepth`. Bucket by side of the
  Meridian (same rule as the test). Shuffle with `seed`; take one per side first, then fill to 8 from all
  buckets, at most one shop per building. For each, width = min(MaxWidth, faceWidth) rounded down to 0.5 m,
  then slide `s0` in 0.5 m steps from the face centre outward until the door point
  (`faceStart + faceDir * (s0+s1)/2`, 1 m out along `outward`) is ≥ `PropClearance` from every prop; skip the
  candidate if no position works. Depth = clamp(lotDepth - 1, MinDepth, MaxDepth). Assign shuffled types.
- [ ] **Step 4: Run all tests.** Expected: all pass.
- [ ] **Step 5: Commit** "Add shop site planner".

---

### Task 7: Enterable shops

**Files:**
- Create: `Assets/Game/Editor/City/ShopBuilder.cs`, `Assets/Game/Runtime/World/ShopInteriorStreamer.cs`, `AgentScripts/play_shop_walk.cs`
- Modify: `Assets/Game/Runtime/World/AreaZone.cs` (`Area.Shop`), `Assets/Game/Runtime/Audio/AmbientAudio.cs`, `Assets/Game/Runtime/Audio/ProceduralAudio.cs` (`FridgeHum`, `CafeChatter`, `BarMusic`), `Assets/Game/Editor/City/CityBuilder.cs`, `Assets/Game/Editor/City/BuildingBuilder.cs` (collider split), `Assets/Game/Editor/WorldBuilder.cs`

**Interfaces:**
- Consumes: `ShopPlanner.Pick`, `ShopSite`, `FaceInput.reservedShop`, Life people prefabs (`LifeAssets.people`).
- Produces:
  - `static GameObject ShopBuilder.Build(ShopSite site, float floorY, float height, GameObject clerkPrefab, Transform parent)`
    returning the shop root (children `Interior` (meshes, lights, clerk) and `Shell` (colliders, always on)).
  - `ShopInteriorStreamer : MonoBehaviour { public Transform player; public GameObject[] interiors; public float enableDistance = 40f, disableDistance = 50f; }`
  - `Area.Shop` appended at the end of the enum (keeps serialized values).

- [ ] **Step 1: Planning in `CityBuilder`.** After planning all blocks (two passes: plan every block, then build),
  collect `ShopCandidate`s from street faces of ground masses, and prop positions (lamps, hydrants, trash cans,
  signal poles from `StreetFurnitureBuilder` pole positions — expose `StreetFurnitureBuilder.PolePositions(RoadNetwork)`).
  Call `ShopPlanner.Pick(..., layout.seed)`; pass each site's `[s0, s1]` as `reservedShop` into that building's
  `BuildingBuilder.Build`.
- [ ] **Step 2: Collider split.** In `BuildingBuilder.AddCollider`, for the ground mass of a building with a shop,
  emit boxes around the shop volume (left, right, back, above) instead of one box, so the shop interior is
  walkable; the display glass gets a thin box collider with the 1.4 m door gap open.
- [ ] **Step 3: `ShopBuilder`.** Interior shell (floor, walls, ceiling) with per-type materials (Bodega tile,
  Coffee wood, Pizza checker tile, Pharmacy white terrazzo, Boutique pale wood, Bar dark wood, Bakery tile,
  Flowers concrete). Furniture from boxes/cylinders and the kit: counter with register for all; per type:
  Bodega shelves + 2 fridges with lit doors; Coffee espresso bar, 3 tables, chairs, menu board; Pizza oven
  (lit mouth), display case, 2 tables; Pharmacy 3 aisles; Boutique racks, mirror, bench; Bar bar top, 6 stools,
  bottle wall (lit); Bakery glass cases with bread boxes; Flowers buckets with coloured cones. Ceiling fixtures in
  `Mat.WarmLight`; one point light (range 10, intensity 6, no shadows) tagged for `QualityLook`. Clerk: the
  first `Man_*`/`Woman_*` prefab by type index, idle clip, behind the counter, with a small component that
  yaw-turns to the player within 4 m (`ShopClerk` in `ShopInteriorStreamer.cs`). Add an `AreaZone`
  (`Area.Shop`, priority 2) box trigger over the interior. Assert triangles ≤ 30k (log error otherwise).
- [ ] **Step 4: Runtime.** `ShopInteriorStreamer` checks distances every 0.25 s and toggles `Interior`
  children. `AmbientAudio`: in `Area.Shop` lower the street bed to 25 % and play `InteriorHum` (or the shop's
  clip via a `ShopAmbience` field on the zone). Add the three clips to `ProceduralAudio` (8 s loops built like
  `InteriorHum`).
- [ ] **Step 5: `WorldBuilder`** adds `ShopInteriorStreamer` to the City scene with the player and all
  interiors.
- [ ] **Step 6: Verify.** `AgentScripts/play_shop_walk.cs` (run in play mode): for each shop, teleport the player
  2 m outside the door facing in, drive `PlayerController` forward input for 3 s (or move the CharacterController
  with `Move` toward the door + 4 m inside), assert `AreaTracker.Current == Area.Shop`, then back out and assert
  `Street`. Print a pass/fail line per shop. Also run tests, rebuild, capture each shop interior from the door
  (add views to a new `AgentScripts/capture_shops.cs`), `probe_flash.cs`.
- [ ] **Step 7: Commit** "Add eight enterable shops".

---

### Task 8: Landmarks

**Files:**
- Create: `Assets/Game/Editor/City/LandmarkBuilder.cs`
- Modify: `Assets/Game/Editor/City/SkylineRing.cs` (remove `DecoLandmark`, `SpireLandmark`, call `LandmarkBuilder`), `Assets/Game/Editor/Look/MaterialLibrary.cs` (`Limestone`, `StainlessCrown`, `CrownLight`, `SpireLight`)
- Test: `Assets/Game/Tests/EditMode/LandmarkTests.cs`

**Interfaces:**
- Produces:
  - `enum Landmark { EmpireState, Chrysler, PencilA, PencilB, PencilC, OneWorldTrade }`
  - `struct LandmarkPlacement { Landmark kind; Vector2 center; Vector2 footprint; float roof; float tip; }`
  - `static List<LandmarkPlacement> LandmarkBuilder.Placements(CityGrid grid)`
  - `static void LandmarkBuilder.Build(LandmarkPlacement p, MatMesh mm)`
  - `static Vector2Int LandmarkBuilder.BlockOf(LandmarkPlacement p, CityGrid grid)` (ring block coordinates, for `SkylineRing` to skip)

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.City;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class LandmarkTests
    {
        static CityGrid Grid() => AssetDatabaseGrid();
        static CityGrid AssetDatabaseGrid() =>
            UnityEditor.AssetDatabase.LoadAssetAtPath<CityLayout>("Assets/Game/Settings/CityLayout.asset").CreateGrid();

        [Test]
        public void AllSixArePlaced_WithRealHeights()
        {
            var p = LandmarkBuilder.Placements(Grid());
            Assert.AreEqual(6, p.Count);
            var esb = p.Find(x => x.kind == Landmark.EmpireState);
            Assert.AreEqual(381f, esb.roof, 1f); Assert.AreEqual(443f, esb.tip, 1f);
            Assert.AreEqual(319f, p.Find(x => x.kind == Landmark.Chrysler).tip, 1f);
            var wtc = p.Find(x => x.kind == Landmark.OneWorldTrade);
            Assert.AreEqual(417f, wtc.roof, 1f); Assert.AreEqual(541f, wtc.tip, 1f);
            foreach (var x in p) if (x.kind >= Landmark.PencilA && x.kind <= Landmark.PencilC) Assert.That(x.tip, Is.InRange(426f, 472f));
        }

        [Test]
        public void OutsideGrid_FarFromMeridian_InsideFarPlane()
        {
            var g = Grid();
            var size = g.TotalSize;
            var hero = new Vector2(415f, 310f);
            foreach (var x in LandmarkBuilder.Placements(g))
            {
                var r = new Rect(x.center - x.footprint / 2, x.footprint);
                Assert.IsFalse(r.Overlaps(new Rect(0, 0, size.x, size.y)), $"{x.kind} overlaps the grid");
                Assert.GreaterOrEqual(Vector2.Distance(x.center, hero), 450f, $"{x.kind} too close");
                Assert.Less(Vector2.Distance(x.center, hero), 2900f, $"{x.kind} beyond the far plane");
            }
        }

        [Test]
        public void Directions_MatchManhattan()
        {
            var p = LandmarkBuilder.Placements(Grid());
            var hero = new Vector2(415f, 310f);
            Assert.Less(p.Find(x => x.kind == Landmark.EmpireState).center.y, hero.y);
            Assert.Greater(p.Find(x => x.kind == Landmark.Chrysler).center.x, hero.x);
            Assert.Greater(p.Find(x => x.kind == Landmark.PencilA).center.y, hero.y);
            Assert.Less(p.Find(x => x.kind == Landmark.OneWorldTrade).center.y, hero.y - 2000f);
        }

        [Test]
        public void MeshesBuild_WithValidNormals()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                var mm = new MatMesh();
                LandmarkBuilder.Build(x, mm);
                var (mesh, _) = mm.Build(x.kind.ToString());
                Assert.Greater(mesh.vertexCount, 0);
                foreach (var n in mesh.normals) Assert.AreEqual(1f, n.magnitude, 1e-3f);
                Assert.AreEqual(x.tip, mesh.bounds.max.y, 2f);
                Object.DestroyImmediate(mesh);
            }
        }
    }
}
```

- [ ] **Step 2: Run tests.** Expected: compile errors.
- [ ] **Step 3: Implement placements.** Empire State: the ring block 2 below the grid (`iz = -3`) on the hero
  avenue line (`x` of the hero block centre), footprint 57 × 129 m → scaled 0.8 to fit a 130 × 100 block.
  Chrysler: second ring east (`ix = BlocksX + 1`), hero block row, footprint 60 × 60. Pencil A/B/C: rings
  north (`iz = BlocksZ + 1` and `+2`), spread across three columns, footprints 18 × 18, tips 472, 435, 426.
  One World Trade: (hero.x − 150, hero.y − 2400), footprint 61 × 61. Then assert distance and grid rules at
  build time (`Debug.LogError` on violation).
- [ ] **Step 4: Implement meshes.** Empire State: 5-storey base to 25 m, main shaft with setbacks at 85, 260,
  320, 381 m, vertical limestone piers as proud strips every 4 m, lit top tiers (`Mat.CrownLight`, warm white
  with blue/red bands) from 320 m, mooring mast cylinder 381–420 m and antenna to 443 m. Chrysler: shaft to
  240 m with corner setbacks, crown of 7 stacked terraced arches (each arch = ring of 12 quads in
  `Mat.StainlessCrown` with triangular `Mat.CrownLight` windows), needle cone to 319 m, corner wedge eagles at
  the 61st-floor setback. Pencils: square shafts with recessed mechanical gap bands every 60 m, alternating
  stone/glass, flat lit tops. One World Trade: 20-storey square base to 57 m, chamfered tapering shaft (8
  triangles per storey band forming the octagonal cross-section rotating 45° from base to top) in
  `Mat.FarGlass`, parapet ring at 417 m, spire cylinder to 541 m with `Mat.SpireLight` top. Each landmark ≤
  40k triangles.
- [ ] **Step 5: Wire into `SkylineRing`.** Skip ring blocks returned by `BlockOf`; build landmarks into their own
  `Landmarks` mesh (no LOD, no colliders, cast shadows off beyond the shadow distance by default).
- [ ] **Step 6: Verify.** Run tests, rebuild, capture `b2_facade`, `b4_skyline` plus new views looking south
  down the hero avenue and from the terrace (add to `capture_buildings.cs`: `("b5_south", (415,1.7,262) →
  (415,120,-400))`, `("b6_terrace", (415,226,300) → (415,200,-500))`, `("b7_north", (415,226,320) →
  (415,200,1300))`). View PNGs: silhouettes recognisable.
- [ ] **Step 7: Commit** "Add Empire State, Chrysler, pencil towers and One World Trade".

---

### Task 9: Distant skyline archetypes and FarFacade shader

**Files:**
- Create: `Assets/Game/Shaders/FarFacade.shader`
- Modify: `Assets/Game/Editor/City/SkylineRing.cs`, `Assets/Game/Editor/Look/MaterialLibrary.cs` (`Mat.FarFacade`, `Mat.AviationLight`), `Assets/Game/Editor/MeshBuilder.cs` (vertex colours)

**Interfaces:**
- Produces: `MeshBuilder.Color` property (current vertex colour applied to added vertices, default white),
  `MatMesh.Mass(..., Color tint)` overload; shader `NycGame/FarFacade` with `_WindowSize` (default (2.2, 3.5)),
  `_LitShare` (0.17), `_LitColor`, `_Seed`; aviation-light material blinking by `_Time` at 1 Hz.

- [ ] **Step 1: Shader.** World-space facade grid: `cell = floor(float2(dot(posWS.xz, faceTangent), posWS.y) / _WindowSize)`
  using the face normal to pick the tangent (X for ±Z faces, Z for ±X faces). Window mask from the fractional
  cell position (window 60 % × 55 %). `hash(cell, building id from vertex colour alpha)` decides lit (share
  `_LitShare`), giving emission `_LitColor × 2`. Facade colour = vertex colour RGB × lighting (main light
  Lambert + SH), fog. Roof faces (normal.y > 0.5) are plain roof colour. One material for the whole ring.
- [ ] **Step 2: Archetypes in `SkylineRing`.** Per lot pick: brick slab (40–90 m), setback tower (2–3 masses),
  glass slab (80–200 m, bluish tint), crowned tower (setbacks + pyramid cap), spire tower (setback + thin
  cylinder). Weight mid-rise near the grid (ring 1) and taller further out. Tint by archetype with ±8 %
  random variation in vertex colour; alpha = building hash.
- [ ] **Step 3: Aviation lights.** For towers over 150 m add a 0.8 m `Mat.AviationLight` cube at each roof
  corner (max 4 per tower).
- [ ] **Step 4: Verify.** Rebuild, capture `b4_skyline`, `b6_terrace`, `b7_north`; check visually that no
  pattern repeats and lights blink (capture twice 0.5 s apart in play mode with `capture_play.cs`). Run
  `probe_flash.cs`.
- [ ] **Step 5: Commit** "Vary the distant skyline with a far-facade shader and aviation lights".

---

### Task 10: Lighting setup and quality toggles

**Files:**
- Create: `Assets/Game/Editor/Look/LookSetup.cs`, `Assets/Game/Runtime/Look/QualityLook.cs`
- Modify: `Assets/Game/Editor/WorldBuilder.cs` (fog values move into `LookSetup`; add `QualityLook` to the camera), `Assets/Game/Settings/PostProcess.asset` (via `LookSetup`)

**Interfaces:**
- Produces:
  - `static void LookSetup.Apply(Transform cityRoot, Palette palette)` (fog, bloom, probes)
  - `QualityLook : MonoBehaviour { public Volume volume; public ReflectionProbe[] cityProbes; public Light[] shopLights; public ReflectionProbe[] shopProbes; static void Apply(int level, ...); }`
    applying: `Shader.EnableKeyword/DisableKeyword("_INTERIOR_OFF")` (global keyword, Low on),
    bloom `active` (Low off), `QualitySettings.lodBias` (Low 0.45, Medium 1.0, High 1.7, which maps the Props LOD
    cutoff to ≈ 40/90/150 m), probes enabled count (Low 0, Medium 1, High all), shop lights (Low off), shop
    probes (High only).

- [ ] **Step 1: `LookSetup`.** Fog density 0.0008, colour lerp(horizon, sun, 0.5) × 0.85 (warmer); bloom
  threshold 1.1, intensity 0.6, scatter 0.65, clamp 40 (also a safety cap on fireflies); probes: one baked
  probe over the hero block (box 400 × 250 × 400) plus one per block row near the hero for High, baked with
  `Lightmapping.BakeReflectionProbe` into `Assets/Game/Generated/Probes/City_*.exr`, resolution 128.
- [ ] **Step 2: `QualityLook`.** Subscribes to `GameServices.Settings.Changed` and applies on `Start`.
- [ ] **Step 3: Verify.** In play mode, switch quality 0/1/2 with an agent script (`AgentScripts/play_quality_cycle.cs`
  calls `GameServices.Settings` setter) and capture `b2_facade` at each level with `capture_play.cs`; check flat
  windows on Low, interiors on Medium/High, bloom off on Low. Run `scene_budget.cs` at Low and High (LOD bias
  applied): Low ≤ 600k, High ≤ 1.5M per view. Run `probe_flash.cs`.
- [ ] **Step 4: Commit** "Add lighting setup and per-quality look toggles".

---

### Task 11: Verify, build and ship

**Files:** none new beyond agent scripts.

- [ ] **Step 1:** Run all EditMode tests. Expected: all pass.
- [ ] **Step 2:** Rebuild the world; record the build time (≤ 2 minutes slower than the 60 s baseline).
- [ ] **Step 3:** Captures: `capture_buildings.cs` (all views), `capture_street.cs`, `capture_shops.cs`; compare
  with the review captures from the start of this project and show them to the user.
- [ ] **Step 4:** Play mode: `play_life_check.cs` (counts unchanged), `play_shop_walk.cs` (all 8 pass), Editor.log
  free of exceptions, `probe_flash.cs` in play mode (no NaN).
- [ ] **Step 5:** WebGL build (`unity command build run --target WebGL --output-path WebBuild --confirm true`),
  check `totalSizeBytes` grew ≤ 6 MB over 106,151,468, copy `Build`, `StreamingAssets`, `TemplateData` into
  `docs/` but keep the user's customised `docs/index.html` (only replace it if the build template changed the
  loader file names).
- [ ] **Step 6:** Headless Edge check with `?fps` (`C:\Users\jleclair\Downloads\Unity\webcheck\check.js`): loads,
  no errors; the frame rate there is software-rendered and not meaningful.
- [ ] **Step 7:** Commit "Rebuild web player with better buildings", `git fetch` and merge `origin/main` if it
  moved, then `git push origin HEAD:main`.
- [ ] **Step 8:** Report to the user: what changed, deviations, and ask them to open the site with `?fps` and
  report the number.
