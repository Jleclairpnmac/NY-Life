# Luxury City Phase 0 (Night-Lighting Fixes and Pencil Towers) Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the Empire State Building, crown bands and signs glow at night as designed, distant pyramid roofs stop shining blue-white, and the three pencil towers read as single realistic supertalls, with the daytime look unchanged.

**Architecture:** fix the material pipeline (`MaterialLibrary.Finish`) so glow colours actually render, then decide per material group when it may glow (`EmissionBands`: facades only after the ripple, floodlights only at night). Geometry fixes live in `LandmarkBuilder` and `SkylineRing`. A world rebuild regenerates meshes and scenes; the committed reflection probes are restored afterwards so lighting brightness does not drift.

**Tech Stack:** Unity 6000.6.11f1, URP 17 Lit, C#, NUnit edit-mode tests, `unity` CLI (com.unity.pipeline).

**Spec:** `docs/superpowers/specs/2026-12-04-luxury-city-design.md`, sections 2.1 to 2.4.

## Global Constraints

- Commit author is `Anonymous <anonymous@example.com>` (repo-local git config already set). No real names anywhere.
- Never overwrite `docs/index.html` or `docs/TemplateData`.
- Never commit Editor side effects: `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/*`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins/*`, `Assets/Game/Generated/Materials/Awning*.mat`, `Hair.mat`, `Tie.mat`, `Assets/Game/Settings/NYC_*.asset`, the TextMesh Pro fallback font asset. Restore them by name with `git restore <paths>`, never `git checkout -- .`.
- New `Mat` values are appended after `AviationLight` (the `Awning0..5` arithmetic relies on enum order).
- Generated materials are fixed in place (GUIDs kept); never call `MaterialLibrary.RebuildAll`.
- Daytime (golden hour, `Day = 0`) must look the same as before this phase.
- Download budget: build report `totalSizeBytes` at most 141,806,847.
- Run tests with `powershell -NoProfile -File Temp/run_tests.ps1` (prints `total N, passed N, failed N`). The console error count it prints includes stale compile errors from intentionally failing tests; judge by the pass count.
- The Editor must keep ticking while unfocused: `unity command editor set_auto_tick --project-path . --format json -- --enabled true` before long operations, `--enabled false` at the end.

## File Structure

| File | Change |
|---|---|
| `Assets/Game/Editor/Look/MaterialLibrary.cs` | `Finish` enables emission; `RefinishAll`; new `Mat` values `FarSlate`, `FarCopper`, `LimestoneFlood` and recipes |
| `AgentScripts/refinish_materials.cs` | One-off runner for `RefinishAll` |
| `Assets/Game/Runtime/Look/EmissionBands.cs` | Facades dark before the ripple; `BandMaterial` accessor for tests |
| `Assets/Game/Editor/Look/DayCycleBuilder.cs` | Floodlight materials join the lamp group (night-only) |
| `Assets/Game/Editor/City/RoofBuilder.cs` | Art Deco crown bands use `CrownLight` (night-only) instead of `WarmLight` |
| `Assets/Game/Editor/City/LandmarkBuilder.cs` | Floodlit Empire State crown; new `Pencil`, `PencilBands`, wall helpers |
| `Assets/Game/Editor/City/SkylineRing.cs` | Pyramid caps use `FarSlate` / `FarCopper` |
| `Assets/Game/Tests/EditMode/MaterialLibraryTests.cs` | New: emission guard |
| `Assets/Game/Tests/EditMode/DayCycleTests.cs` | Pre-ignition glow test |
| `Assets/Game/Tests/EditMode/LandmarkTests.cs` | Empire State flood, pencil shape and bands tests |
| `Assets/Game/Tests/EditMode/SkylineRingTests.cs` | Matte pyramid test |

---

### Task 1: Baseline captures and emission that actually renders

**Files:**
- Create: `Assets/Game/Tests/EditMode/MaterialLibraryTests.cs`
- Create: `AgentScripts/refinish_materials.cs`
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs` (`Finish`, new `RefinishAll`)

**Interfaces:**
- Produces: `MaterialLibrary.Finish(Material)` enables `_EMISSION` and clears `EmissiveIsBlack` for glowing Lit materials; `MaterialLibrary.RefinishAll()`.

- [ ] **Step 1: Capture the "before" look.** On `main`, create branch `luxury-phase-0` (`git checkout -b luxury-phase-0`). Enable auto tick, start play mode (`unity command editor.playmode start --project-path .`), wait 25 s, run `Temp/e2e_begin.cs`, then disable the story and set golden hour with a script:

```csharp
NycGame.Story.Evening.Instance.enabled = false;
NycGame.Look.DayCycle.Instance.Day = 0f;
return "day";
```

Capture these views with `Temp/look_cam.cs` (write `x,y,z,yaw,pitch,fov` to `Temp/look_cam.txt`, run the script, then `unity command capture game_view --project-path . --format json -- --camera LookCam --output-path <file>`):

| Name | look_cam.txt |
|---|---|
| `Screenshots/p0_before_day_south.png` | `415,230,300,180,-8,45` |
| `Screenshots/p0_before_day_north.png` | `415,230,320,0,-5,45` |
| `Screenshots/p0_before_day_west.png` | `403,226,306,280,-3,60` |
| `Screenshots/p0_before_day_street.png` | `415,1.7,262,0,10,70` |

Stop play mode.

- [ ] **Step 2: Write the failing emission guard test.**

```csharp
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
```

- [ ] **Step 3: Run the tests.** Expected: `EveryGlowingMaterial_HasEmissionSwitchedOn` FAILS naming the first glowing material (for example `CurtainBlue has a glow colour but _EMISSION is off`); all others pass.

- [ ] **Step 4: Fix `Finish` and add `RefinishAll`** in `MaterialLibrary.cs`, replacing the current `Finish`:

```csharp
        /// <summary>
        /// Sets URP keywords. A new material is flagged EmissiveIsBlack, which URP's fix-up keeps, so a
        /// glow colour alone never switches emission on: clear the flag first.
        /// </summary>
        public static void Finish(Material m)
        {
            bool glows = (m.HasProperty("_EmissionColor") && m.GetColor("_EmissionColor").maxColorComponent > 0f)
                || (m.HasProperty("_EmissionMap") && m.GetTexture("_EmissionMap") != null);
            if (glows)
            {
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
                m.EnableKeyword("_EMISSION");
            }
            BaseShaderGUI.SetMaterialKeywords(m, LitGUI.SetMaterialKeywords);
        }

        /// <summary>Re-applies <see cref="Finish"/> to every generated Lit material in place, keeping asset GUIDs.</summary>
        public static void RefinishAll()
        {
            foreach (Mat id in System.Enum.GetValues(typeof(Mat)))
            {
                var m = Get(id);
                if (m.shader.name != "Universal Render Pipeline/Lit") continue;
                Finish(m);
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }
```

Create `AgentScripts/refinish_materials.cs`:

```csharp
NycGame.EditorTools.MaterialLibrary.RefinishAll();
return "refinished";
```

- [ ] **Step 5: Refinish the material assets.** Recompile (`unity command recompile --project-path .`, then `unity command editor status --project-path . --until-ready`), then run `unity command script eval --project-path . --format json -- --file AgentScripts/refinish_materials.cs`. Expected: `refinished`. `git status` shows modified `.mat` files under `Assets/Game/Generated/Materials` whose `m_ValidKeywords` now include `_EMISSION` and `m_LightmapFlags: 0`.

- [ ] **Step 6: Run the tests.** Expected: all pass (153).

- [ ] **Step 7: Commit.**

```bash
git add Assets/Game/Editor/Look/MaterialLibrary.cs AgentScripts/refinish_materials.cs Assets/Game/Tests/EditMode/MaterialLibraryTests.cs Assets/Game/Tests/EditMode/MaterialLibraryTests.cs.meta AgentScripts/refinish_materials.cs.meta Assets/Game/Generated/Materials/*.mat
git restore Assets/Game/Generated/Materials/Awning1.mat Assets/Game/Generated/Materials/Awning2.mat Assets/Game/Generated/Materials/Awning4.mat Assets/Game/Generated/Materials/Hair.mat Assets/Game/Generated/Materials/Tie.mat
git commit -m "Switch emission on for glowing generated materials"
```

(Unstage any `Awning*`, `Hair` or `Tie` material first if it was staged: `git restore --staged <file>` then `git restore <file>`, unless its only change is the emission keyword fix.)

### Task 2: New materials, floodlit Empire State crown, matte pyramid roofs

**Files:**
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs` (enum, `Create`)
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs:117-131` (Empire State crown)
- Modify: `Assets/Game/Editor/City/SkylineRing.cs:153-164` (`Pyramid`)
- Test: `Assets/Game/Tests/EditMode/LandmarkTests.cs`, `Assets/Game/Tests/EditMode/SkylineRingTests.cs`

**Interfaces:**
- Consumes: `MaterialLibrary.Finish` from Task 1 (new materials go through `Create`, which calls it).
- Produces: `Mat.FarSlate`, `Mat.FarCopper`, `Mat.LimestoneFlood`.

- [ ] **Step 1: Write the failing tests.** Append to `LandmarkTests`:

```csharp
        [Test]
        public void EmpireStateCrown_IsFloodlit()
        {
            var esb = LandmarkBuilder.Placements(Grid()).Find(x => x.kind == Landmark.EmpireState);
            var mm = new MatMesh();
            LandmarkBuilder.Build(esb, mm);
            Assert.Greater(mm[Mat.LimestoneFlood].VertexCount, 0);
            Assert.AreEqual(0, mm[Mat.Limestone].VertexCount);
        }
```

Append to `SkylineRingTests`:

```csharp
        [Test]
        public void CrownedTowers_HaveMatteRoofs_NotStainless()
        {
            var palette = ScriptableObject.CreateInstance<Palette>();
            int slate = 0, copper = 0;
            for (int seed = 0; seed < 60; seed++)
            {
                var mm = new MatMesh();
                SkylineRing.BuildLot(mm, new Rect(seed * 37f, seed * 11f, 30f, 30f), SkylineRing.Archetype.CrownedTower, new System.Random(seed), palette);
                Assert.AreEqual(0, mm[Mat.StainlessCrown].VertexCount);
                if (mm[Mat.FarSlate].VertexCount > 0) slate++;
                if (mm[Mat.FarCopper].VertexCount > 0) copper++;
            }
            Assert.AreEqual(60, slate + copper);
            Assert.Greater(slate, 0);
            Assert.Greater(copper, 0);
            Object.DestroyImmediate(palette);
        }
```

- [ ] **Step 2: Run the tests.** Expected: compile errors (`Mat` has no `LimestoneFlood`, `FarSlate`, `FarCopper`), so the run reports a compile failure.

- [ ] **Step 3: Add the materials.** In the `Mat` enum, after `FarFacade, AviationLight,` add a new line:

```csharp
        // Night-only floodlit stone and matte distant crowns
        FarSlate, FarCopper, LimestoneFlood,
```

In `Create`, after the `case Mat.SpireLight:` block add:

```csharp
                case Mat.FarSlate: m = Solid(new Color(0.18f, 0.19f, 0.2f), 0.3f); break;
                case Mat.FarCopper: m = Solid(new Color(0.32f, 0.45f, 0.4f), 0.3f); break;
                case Mat.LimestoneFlood:
                    m = Solid(new Color(0.86f, 0.8f, 0.7f), 0.25f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.86f, 0.66f) * 1.5f);
                    break;
```

- [ ] **Step 4: Floodlight the Empire State crown.** In `LandmarkBuilder.EmpireState`, change the crown tier loop and the mast so every `Mat.Limestone` becomes `Mat.LimestoneFlood`:

```csharp
            (float fx, float fz, float top)[] crown = { (0.29f, 0.53f, 340f), (0.233f, 0.42f, 360f), (0.175f, 0.33f, p.roof) };
            foreach (var t in crown)
            {
                float tw = w * t.fx, td = d * t.fz;
                mm.Mass(Mat.LimestoneFlood, Mat.Roof, Centered(c, tw, td), y0, t.top, 2f, 4f);
                LightBand(mm, c, tw, td, t.top);
                y0 = t.top;
            }

            float mastTop = p.roof + 39f;
            mm[Mat.LimestoneFlood].AddCylinder(new Vector3(c.x, p.roof, c.z), 6f, 24f, 16, 0, 2f);
            mm[Mat.CrownLight].AddCylinder(new Vector3(c.x, p.roof + 24f, c.z), 4.8f, 7f, 16, 0, 2f);
            mm[Mat.LimestoneFlood].AddCylinder(new Vector3(c.x, p.roof + 31f, c.z), 3.6f, 6f, 16, 0, 2f, mastTop - (p.roof + 37f));
```

- [ ] **Step 5: Matte pyramid caps.** Replace `SkylineRing.Pyramid`:

```csharp
        /// <summary>Pyramid cap in dark slate or weathered copper, picked from the lot position so the ring's random sequence is unchanged.</summary>
        static void Pyramid(MatMesh mm, Rect r, float y, float height)
        {
            var mat = (Mathf.FloorToInt(r.center.x * 7f + r.center.y * 13f) & 1) == 0 ? Mat.FarSlate : Mat.FarCopper;
            var apex = new Vector3(r.center.x, y + height, r.center.y);
            var p00 = new Vector3(r.xMin, y, r.yMin);
            var p10 = new Vector3(r.xMax, y, r.yMin);
            var p11 = new Vector3(r.xMax, y, r.yMax);
            var p01 = new Vector3(r.xMin, y, r.yMax);
            mm.Quad(mat, p10, p00, apex, apex, 4f);
            mm.Quad(mat, p11, p10, apex, apex, 4f);
            mm.Quad(mat, p01, p11, apex, apex, 4f);
            mm.Quad(mat, p00, p01, apex, apex, 4f);
        }
```

- [ ] **Step 6: Run the tests.** Expected: all pass (155). `MaterialLibraryTests` creates the three new `.mat` assets through `Get`; confirm `Assets/Game/Generated/Materials/LimestoneFlood.mat` has `_EMISSION` in `m_ValidKeywords`. If `CrownedTowers_HaveMatteRoofs_NotStainless` fails only on `Assert.Greater(slate/copper, 0)`, change the lot rects (not the hash) until both appear, since the hash is fixed by position.

- [ ] **Step 7: Commit.**

```bash
git add Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Editor/City/SkylineRing.cs Assets/Game/Tests/EditMode/LandmarkTests.cs Assets/Game/Tests/EditMode/SkylineRingTests.cs Assets/Game/Generated/Materials/FarSlate.mat* Assets/Game/Generated/Materials/FarCopper.mat* Assets/Game/Generated/Materials/LimestoneFlood.mat*
git commit -m "Floodlit Empire State crown and matte distant pyramid roofs"
```

### Task 3: Glow only when it should (daytime unchanged)

With emission working, the existing ripple rules would light every far facade window and every crown band in daytime (`EmissionBands` gives facades `1 - windowDim`, which is 1 at golden hour, and light fittings 1). Before this project none of that rendered, so to keep the daytime look: facades stay dark until the ripple passes them, and floodlights (crown bands, spires, the Empire State crown) join the lamp group, which follows `lampLevel` (0 by day) until the ripple passes. Shop ceiling lights, lobby lights and signs stay in the light group (on by day, as interior lights are).

**Files:**
- Modify: `Assets/Game/Runtime/Look/EmissionBands.cs:107` and add `BandMaterial`
- Modify: `Assets/Game/Editor/Look/DayCycleBuilder.cs:29-30,53`
- Modify: `Assets/Game/Editor/City/RoofBuilder.cs:86`
- Test: `Assets/Game/Tests/EditMode/DayCycleTests.cs`

**Interfaces:**
- Consumes: `Mat.LimestoneFlood` from Task 2.
- Produces: `EmissionBands.BandMaterial(Material source, int band)`.

- [ ] **Step 1: Write the failing test.** Append to `DayCycleTests`:

```csharp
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
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`EmissionBands` has no `BandMaterial`).

- [ ] **Step 3: Implement.** In `EmissionBands`, after `Apply`, add:

```csharp
        /// <summary>The runtime copy of <paramref name="source"/> used for <paramref name="band"/>, or null.</summary>
        public Material BandMaterial(Material source, int band) =>
            source != null && sources.TryGetValue(source, out var s) ? s.bands[band] : null;
```

and change the facade case in `Apply` from `1f - s.windowDim` to `0f`:

```csharp
                        case Kind.Facade: v = passed ? level * (1f + s.windowBoost) : 0f; break;
```

Update the class summary's last sentence to: `Facades are dark until the ripple passes; light fittings glow from the start; lamps and floodlights follow the lamp level until the ripple passes.`

- [ ] **Step 4: Run the tests.** Expected: the new test passes; all pass (156).

- [ ] **Step 5: Floodlights join the lamp group.** In `DayCycleBuilder` add `using System.Linq;` and replace the two arrays:

```csharp
        static readonly Mat[] FacadeEmitters = { Mat.FarBrick, Mat.FarStone, Mat.FarGrey, Mat.FarGlass, Mat.CurtainBlue, Mat.CurtainBronze };
        static readonly Mat[] LightEmitters = { Mat.WarmLight, Mat.SignBoard };
        // Night-only: off by day, on with the street lamps at dusk, full once the ripple passes.
        static readonly Mat[] FloodEmitters = { Mat.CrownLight, Mat.SpireLight, Mat.LimestoneFlood };
```

and set the lamp emitters:

```csharp
            day.lampEmitters = new[] { lantern }.Concat(MaterialLibrary.Get(FloodEmitters)).ToArray();
```

- [ ] **Step 6: Art Deco crown bands are floodlights.** In `RoofBuilder.Crown` change `mm.Mass(Mat.WarmLight, Mat.Roof, ...)` to `mm.Mass(Mat.CrownLight, Mat.Roof, ...)` (same arguments).

- [ ] **Step 7: Run the tests.** Expected: all pass (156).

- [ ] **Step 8: Commit.**

```bash
git add Assets/Game/Runtime/Look/EmissionBands.cs Assets/Game/Editor/Look/DayCycleBuilder.cs Assets/Game/Editor/City/RoofBuilder.cs Assets/Game/Tests/EditMode/DayCycleTests.cs
git commit -m "Facades stay dark until the ripple; crowns and spires are night-only floodlights"
```

### Task 4: Realistic pencil towers

**Files:**
- Modify: `Assets/Game/Editor/City/LandmarkBuilder.cs:239-257` (`Pencil`) plus new helpers
- Test: `Assets/Game/Tests/EditMode/LandmarkTests.cs`

**Interfaces:**
- Produces: `public static List<float> LandmarkBuilder.PencilBands(float top, int seed)`.

- [ ] **Step 1: Write the failing tests.** Append to `LandmarkTests` (add `using System.Collections.Generic;` if missing):

```csharp
        [Test]
        public void PencilTowers_AreOneShaft_WithoutRoofsPartWayUp()
        {
            foreach (var x in LandmarkBuilder.Placements(Grid()))
            {
                if (x.kind < Landmark.PencilA || x.kind > Landmark.PencilC) continue;
                var mm = new MatMesh();
                LandmarkBuilder.Build(x, mm);
                var (mesh, _) = mm.Build(x.kind.ToString());
                float allowed = x.tip * (x.kind == Landmark.PencilB ? 0.7f : 0.85f);
                var v = mesh.vertices;
                var n = mesh.normals;
                for (int s = 0; s < mesh.subMeshCount; s++)
                {
                    var t = mesh.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        if (n[t[i]].y < 0.5f) continue;
                        float y = (v[t[i]].y + v[t[i + 1]].y + v[t[i + 2]].y) / 3f;
                        Assert.GreaterOrEqual(y, allowed, $"{x.kind} has an upward face at {y:F0} m");
                    }
                }
                Object.DestroyImmediate(mesh);
            }
        }

        [Test]
        public void PencilBands_AreSparse_Regular_AndBelowTheTop()
        {
            foreach (float top in new[] { 426f, 435f, 472f })
                for (int seed = 0; seed < 20; seed++)
                {
                    var bands = LandmarkBuilder.PencilBands(top, seed);
                    Assert.That(bands.Count, Is.InRange(3, 5));
                    for (int i = 0; i < bands.Count; i++)
                    {
                        Assert.Less(bands[i] + 1.5f, top * 0.85f);
                        Assert.That(bands[i] - (i == 0 ? 0f : bands[i - 1]), Is.InRange(54f, 72f));
                    }
                    CollectionAssert.AreEqual(bands, LandmarkBuilder.PencilBands(top, seed));
                }
        }
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`PencilBands` missing). (Once it compiles, `PencilTowers_AreOneShaft_WithoutRoofsPartWayUp` would fail on the old code with `PencilA has an upward face at 56 m`.)

- [ ] **Step 3: Implement.** Replace `Pencil` in `LandmarkBuilder` with:

```csharp
        const float PencilStorey = 4.5f, PencilBandHeight = 1.5f;

        /// <summary>Heights of a pencil tower's mechanical floors: every 12 to 16 storeys, at most five, all below 85% of <paramref name="top"/>.</summary>
        public static List<float> PencilBands(float top, int seed)
        {
            var rng = new System.Random(seed);
            var bands = new List<float>();
            for (float y = PencilStorey * rng.Next(12, 17); y + PencilBandHeight < top * 0.85f && bands.Count < 5; y += PencilStorey * rng.Next(12, 17))
                bands.Add(y);
            return bands;
        }

        /// <summary>
        /// Supertall pencil tower as one unbroken shaft with thin dark mechanical bands. A steps out a third
        /// of the way up under a short open crown (Central Park Tower), B feathers back on its south face
        /// over the top quarter (111 West 57th), C is a plain square grid with a flat top (432 Park Avenue).
        /// </summary>
        static void Pencil(MatMesh mm, Vector3 c, LandmarkPlacement p, Mat wall)
        {
            float w = p.footprint.x, d = p.footprint.y, y0 = HeroLayout.SidewalkTop;
            var shaft = Centered(c, w, d);
            var bands = PencilBands(p.tip, (int)p.kind);
            switch (p.kind)
            {
                case Landmark.PencilA:
                {
                    const float cantilever = 2.5f, crownHeight = 10f, post = 1.2f;
                    float step = Mathf.Round(p.tip * 0.3f), roof = p.tip - crownHeight;
                    var lower = new Rect(shaft.xMin, shaft.yMin, w - cantilever, d);
                    Walls(mm, wall, lower, y0, step);
                    Walls(mm, wall, shaft, step, roof);
                    Underside(mm, wall, new Rect(lower.xMax, shaft.yMin, cantilever, d), step);
                    foreach (float y in bands) Walls(mm, Mat.Steel, Grow(y < step ? lower : shaft, 0.05f), y, y + PencilBandHeight);
                    Lid(mm, Mat.Roof, shaft, roof);
                    foreach (var (x, z) in new[] { (shaft.xMin, shaft.yMin), (shaft.xMax - post, shaft.yMin), (shaft.xMin, shaft.yMax - post), (shaft.xMax - post, shaft.yMax - post) })
                        mm.BoxMinMax(Mat.Steel, new Vector3(x, roof, z), new Vector3(x + post, p.tip, z + post), 1f);
                    Walls(mm, Mat.CrownLight, Grow(shaft, 0.05f), p.tip - 1.5f, p.tip);
                    break;
                }
                case Landmark.PencilB:
                {
                    const int steps = 8;
                    float start = Mathf.Round(p.tip * 0.75f), rise = (p.tip - start) / steps;
                    Rect StepRect(int i) => new Rect(shaft.xMin, shaft.yMin + d * 0.8f * i / steps, w, d - d * 0.8f * i / steps);
                    Walls(mm, wall, shaft, y0, start);
                    foreach (float y in bands) Walls(mm, Mat.Steel, Grow(shaft, 0.05f), y, y + PencilBandHeight);
                    for (int i = 0; i < steps; i++)
                    {
                        var r = StepRect(i);
                        float hi = start + rise * (i + 1);
                        Walls(mm, wall, r, start + rise * i, hi);
                        Lid(mm, Mat.Roof, i < steps - 1 ? new Rect(r.xMin, r.yMin, w, StepRect(i + 1).yMin - r.yMin) : r, hi);
                    }
                    Walls(mm, Mat.CrownLight, Grow(StepRect(steps - 1), 0.05f), p.tip - 2f, p.tip);
                    break;
                }
                default:
                    Walls(mm, wall, shaft, y0, p.tip);
                    foreach (float y in bands) Walls(mm, Mat.Steel, Grow(shaft, 0.05f), y, y + PencilBandHeight);
                    Lid(mm, Mat.Roof, shaft, p.tip);
                    Walls(mm, Mat.CrownLight, Grow(shaft, 0.05f), p.tip - 3f, p.tip);
                    break;
            }
        }

        static Rect Grow(Rect r, float by) => new Rect(r.xMin - by, r.yMin - by, r.width + 2f * by, r.height + 2f * by);

        /// <summary>The four walls of a box, UVs in world metres so stacked pieces continue one window grid.</summary>
        static void Walls(MatMesh mm, Mat mat, Rect r, float y0, float y1)
        {
            var p00 = new Vector3(r.xMin, 0f, r.yMin);
            var p10 = new Vector3(r.xMax, 0f, r.yMin);
            var p11 = new Vector3(r.xMax, 0f, r.yMax);
            var p01 = new Vector3(r.xMin, 0f, r.yMax);
            var lo = Vector3.up * y0;
            var hi = Vector3.up * y1;
            mm.Quad(mat, p10 + lo, p00 + lo, p00 + hi, p10 + hi, new Vector2(-r.xMax, y0), new Vector2(-r.xMin, y1)); // -Z
            mm.Quad(mat, p11 + lo, p10 + lo, p10 + hi, p11 + hi, new Vector2(-r.yMax, y0), new Vector2(-r.yMin, y1)); // +X
            mm.Quad(mat, p01 + lo, p11 + lo, p11 + hi, p01 + hi, new Vector2(r.xMin, y0), new Vector2(r.xMax, y1));   // +Z
            mm.Quad(mat, p00 + lo, p01 + lo, p01 + hi, p00 + hi, new Vector2(r.yMin, y0), new Vector2(r.yMax, y1));   // -X
        }

        static void Lid(MatMesh mm, Mat mat, Rect r, float y) =>
            mm.Quad(mat, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMin, y, r.yMax), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMax, y, r.yMin), 4f);

        static void Underside(MatMesh mm, Mat mat, Rect r, float y) =>
            mm.Quad(mat, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, y, r.yMin), new Vector3(r.xMax, y, r.yMax), new Vector3(r.xMin, y, r.yMax), 4f);
```

If `Grow`, `Walls`, `Lid` or `Underside` already exists in the file, rename the new helper (for example `PencilWalls`) and update its calls.

- [ ] **Step 4: Run the tests.** Expected: all pass (158), including `MeshesBuild_WithValidNormals` (tip height unchanged).

- [ ] **Step 5: Commit.**

```bash
git add Assets/Game/Editor/City/LandmarkBuilder.cs Assets/Game/Tests/EditMode/LandmarkTests.cs
git commit -m "Pencil towers: one shaft with mechanical bands and real-world tops"
```

### Task 5: Rebuild, verify day and night, publish

**Files:** regenerated scenes, meshes and materials; `docs/Build/*`.

- [ ] **Step 1: Rebuild the world.** Enable auto tick, then:

```
unity command script eval --project-path . --format json -- --file AgentScripts/build_world.cs --timeout 1500
```

Expected: `world built in Ns`, no `[NYC]` errors in the console (`unity command console get --project-path . --format json -- --level error`; ignore stale CS0117 test compile errors from earlier steps).

- [ ] **Step 2: Restore the committed probes and side effects.**

```bash
git restore Assets/Game/Generated/Probes
git restore Assets/Settings/UniversalRenderPipelineGlobalSettings.asset ProjectSettings/GraphicsSettings.asset ProjectSettings/QualitySettings.asset ProjectSettings/ProjectAuditorSettings.asset ProjectSettings/ShaderGraphSettings.asset
```

(Only the paths that `git status` lists as modified.) Then reimport the URP global settings: `unity command script eval --project-path . --file Temp/reimport_urp.cs`.

- [ ] **Step 3: Run the tests.** Expected: all pass (158).

- [ ] **Step 4: Daytime comparison.** Repeat Task 1 Step 1 with output names `p0_after_day_*.png`. Compare each with its `p0_before_day_*` image. Expected: same brightness and colours everywhere; the only allowed differences are the pencil towers' shapes, matte pyramid caps and lit signs. If any facade, crown or the Empire State glows by day, the cause is a material missing from the right group in `DayCycleBuilder`: fix it there, rebuild, and repeat.

- [ ] **Step 5: Night check.** In the same play session run `Temp/night_setup.cs` (disables the story, sets `Day = 0.85`, ignites), wait 20 s, and capture the same four views as `p0_after_night_*.png`. Expected:
  - South: Empire State windows lit, crown tiers floodlit warm, spire light on.
  - North: three pencil towers each read as one building with a few thin dark bands and a lit top; PencilA has the cantilever step, PencilB the feathered south setbacks.
  - West: no blue-white pyramid roofs.
  - Street: unchanged apart from lit signs.
  Stop play mode.

- [ ] **Step 6: Commit the rebuilt world.**

```bash
git status --short
git add Assets/Game/Generated Assets/Scenes
git restore --staged Assets/Game/Generated/Probes
git commit -m "Rebuild world with night-lighting fixes and new pencil towers"
```

(Before committing, unstage and restore any Global Constraints side-effect file that appears.)

- [ ] **Step 7: Web build.**

```
unity command build run --project-path . --format json -- --target WebGL --output-path WebBuild --options '[\"CleanBuildCache\",\"DetailedBuildReport\"]' --confirm true --timeout 1500
```

Poll `unity command build status --project-path . --format json` every 20 s until `completed`, then save it: `unity command build status --project-path . --format json | Out-File -Encoding utf8 Temp/build_status.json`. Expected: `"result":"Succeeded"`, `Select-String -Path Temp/build_status.json -Pattern 'CoreBlit' -Quiet` is `True`, and `totalSizeBytes` is at most 141806847.

- [ ] **Step 8: Browser check.** `python -m http.server 8765 -d WebBuild` in the background, then `python Temp/web_check.py http://localhost:8765/ Temp/web_check.png`. Expected: `errors: 0` and the title screen renders. Stop the server.

- [ ] **Step 9: Publish.**

```powershell
Copy-Item -Recurse -Force WebBuild/Build/* docs/Build/
if (Test-Path WebBuild/StreamingAssets) { Copy-Item -Recurse -Force WebBuild/StreamingAssets docs/ }
```

Restore build side effects by name (see Global Constraints), then:

```bash
git add docs/Build
git commit -m "Rebuild web player with night-lighting fixes and pencil towers"
```

- [ ] **Step 10: Merge and push.** Use superpowers:finishing-a-development-branch: fast-forward `main` to `luxury-phase-0` and push `main` to `origin` (the push may need the user's approval). Disable auto tick.
