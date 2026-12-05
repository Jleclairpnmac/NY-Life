# Luxury City Phase 1: Art Deco Kit and Penthouse Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** the penthouse becomes an Art Deco apartment in zones (arrival, grand living room, sunset lounge, Deco bar, library and piano, dining) with a dressed-up terrace, built from a shared Art Deco kit of materials, CC0 models and code-built pieces.

**Architecture:** a pure `PenthousePlan` holds every placement (furniture, lights, walks, story spots) so tests can check it without building scenes; `PenthouseBuilder` turns the plan into objects. New materials live in `MaterialLibrary` (procedural textures in `ProceduralTextures`), new CC0 models in `PropLibrary`, and pieces with no model under the triangle limit in a new `DecoPieces`. A runtime `FireBowl` adds the terrace fire.

**Tech Stack:** Unity 6000.6.11f1, URP 17.6 Lit, C# editor builders, NUnit edit-mode tests, Poly Haven CC0 FBX models, `unity` CLI.

**Spec:** `docs/superpowers/specs/2026-12-04-luxury-city-design.md`, sections 3 (Art Deco kit) and 4 (penthouse).

## Global Constraints

- Commit author **Anonymous <anonymous@example.com>** (`git -c user.name=Anonymous -c user.email=anonymous@example.com commit ...`). No real name anywhere.
- Work on branch `luxury-phase-1`, created from `main` after Phase 0 is merged.
- Never commit Editor side effects: `Assets/Settings/UniversalRenderPipelineGlobalSettings.asset`, anything in `ProjectSettings/`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins`, `Awning*.mat`, `Hair.mat`, `Tie.mat`, `NYC_*.asset`, the TMP fallback font. Restore them by name with `git restore <path>`, never `git checkout -- .`.
- After Build World, restore `Assets/Game/Generated/Probes/City_*.exr` (City probes unchanged), but **commit the re-baked `PenthouseProbe.exr`** (spec 4: the penthouse probe is re-baked).
- Never overwrite `docs/index.html` or `docs/TemplateData`.
- Download budget: WebGL `totalSizeBytes` at most **141,806,847** bytes. Phase 1 should stay under about 125,000,000 so Phases 2 and 3 keep room.
- Hero models at most 10,000 triangles; web textures at most 512 px for large props, 256 px for small ones.
- At most **8** real-time lights in the penthouse scene (today 4).
- Story spots unchanged: gift spots, guest spots, elevator door (faces south at z 307.7), `Evening.terraceSpot` (403.4, 224, 307.2). The west terrace stays clear.
- Pushing to `main` needs the user's approval (the push command shows an approval card).
- Scratch helper scripts go in `Builds/agent/` (git-ignored; Unity empties `Temp/` on start). Tests: `powershell -NoProfile -File Builds\agent\run_tests.ps1`.
- Before driving the Editor from the CLI: `unity command editor set_auto_tick --project-path . -- --enabled true`.
- Face convention for pieces and props: front faces local **+Z** at yaw 0. Yaw 180 faces south (-Z), -90 faces west (-X), 90 faces east (+X).

## File Structure

| File | Responsibility |
|---|---|
| `Assets/Game/Editor/Look/ProceduralTextures.cs` (modify) | Marble, checker marble, walnut panel, Deco fan, Deco rug textures |
| `Assets/Game/Editor/Look/MaterialLibrary.cs` (modify) | 18 new `Mat` entries and recipes |
| `AgentScripts/download_assets.py` (modify) | 11 new Poly Haven models |
| `Assets/Game/Editor/Look/PropLibrary.cs` (modify) | 13 new `Prop` values, recolour of the upholstery, per-prop web texture size |
| `Assets/Game/Editor/Hero/DecoPieces.cs` (create) | Code-built chandelier, grand piano, floor lamp, coffee table, bookcase, back bar, lantern, topiary, rug |
| `Assets/Game/Runtime/Look/FireBowl.cs` (create) | Terrace fire: particles and flickering light |
| `Assets/Game/Runtime/Look/DayCycle.cs` (modify) | Public `LampLevel` |
| `Assets/Game/Editor/Look/FireworksBuilder.cs` (modify) | Public `GlowMaterial()` shared with the fire |
| `Assets/Game/Editor/Hero/PenthousePlan.cs` (create) | Every penthouse placement, light, walk and story spot as data |
| `Assets/Game/Editor/Hero/PenthouseBuilder.cs` (rewrite) | Builds the plan, one method per zone |
| `Assets/Game/Editor/Hero/HeroTowerBuilder.cs` (modify) | Penthouse shell finishes: walnut parquet, black marble and walnut core |
| `Assets/Game/Editor/Look/DayCycleBuilder.cs` (modify) | New light emitters |
| Tests (create/modify) | `MaterialLibraryTests`, `PropLibraryTests`, `DecoPiecesTests`, `FireBowlTests`, `PenthousePlanTests` |

---

### Task 1: Art Deco materials

**Files:**
- Modify: `Assets/Game/Editor/Look/ProceduralTextures.cs`
- Modify: `Assets/Game/Editor/Look/MaterialLibrary.cs`
- Test: `Assets/Game/Tests/EditMode/MaterialLibraryTests.cs`

**Interfaces:**
- Produces: `Mat.MarbleBlack, MarbleWhite, MarbleChecker, Brass, Lacquer, VelvetEmerald, VelvetWine, SmokedMirror, WalnutPanel, WalnutParquet, DecoFan, DecoRug, GlassShelfLight, CrystalGlow, LanternGlow, LampShade, Boxwood, BottleGlass`. Textured kit materials are tiled in world metres: geometry using them must be built with `uvScale` 1 (MarbleBlack, MarbleWhite, MarbleChecker repeat every 1.2 m; WalnutPanel 1.2 m wide by 2.4 m tall). DecoFan and DecoRug expect 0..1 UVs across the panel or rug.

- [ ] **Step 1: Write the failing tests.** Append inside `MaterialLibraryTests`:

```csharp
        static readonly Mat[] Kit =
        {
            Mat.MarbleBlack, Mat.MarbleWhite, Mat.MarbleChecker, Mat.Brass, Mat.Lacquer, Mat.VelvetEmerald, Mat.VelvetWine,
            Mat.SmokedMirror, Mat.WalnutPanel, Mat.WalnutParquet, Mat.DecoFan, Mat.DecoRug, Mat.GlassShelfLight,
            Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade, Mat.Boxwood, Mat.BottleGlass,
        };
        static readonly Mat[] KitLights = { Mat.GlassShelfLight, Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade };

        [Test]
        public void ArtDecoKit_IsUrpLit_AndOnlyTheLightsGlow()
        {
            foreach (var id in Kit)
            {
                var m = MaterialLibrary.Get(id);
                Assert.AreEqual("Universal Render Pipeline/Lit", m.shader.name, id.ToString());
                Assert.AreNotEqual(Color.magenta, m.GetColor("_BaseColor"), $"{id} fell through to the default recipe");
                bool glows = m.GetColor("_EmissionColor").maxColorComponent > 0f;
                Assert.AreEqual(System.Array.IndexOf(KitLights, id) >= 0, glows, $"{id} glow");
            }
        }

        [Test]
        public void ArtDecoTextures_StayWithin512OnTheWeb()
        {
            foreach (var id in Kit) MaterialLibrary.Get(id);
            foreach (var name in new[] { "marble_black", "marble_white", "marble_checker", "walnut_panel", "deco_fan", "deco_rug" })
            {
                var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath($"{ProceduralTextures.Folder}/{name}.png");
                Assert.IsNotNull(importer, name);
                Assert.LessOrEqual(importer.GetPlatformTextureSettings("WebGL").maxTextureSize, 512, name);
            }
        }
```

- [ ] **Step 2: Run the tests.** `powershell -NoProfile -File Builds\agent\run_tests.ps1`. Expected: `COMPILE FAILED` with `'Mat' does not contain a definition for 'MarbleBlack'`.

- [ ] **Step 3: Add the procedural textures.** In `ProceduralTextures`, before the final closing braces of the class, add:

```csharp
        /// <summary>Polished marble slab: base colour with soft clouding, thin veins and a grout line at the edges; smoothness in alpha.</summary>
        public static Texture2D Marble(string name, Color stone, Color vein, float smoothness, int seed)
        {
            const int s = 512;
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
                color[y * s + x] = MarblePixel(x, y, s, stone, vein, smoothness, seed);
            return TextureTools.Save(color, s, s, $"{Folder}/{name}.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Black and white marble checkerboard: one texture is 2 x 2 tiles (1.2 m at metric UVs).</summary>
        public static Texture2D MarbleChecker()
        {
            const int s = 512, half = s / 2;
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                bool dark = (x < half) == (y < half);
                color[y * s + x] = dark
                    ? MarblePixel(x % half, y % half, half, BlackStone, BlackVein, 0.85f, 11 + x / half)
                    : MarblePixel(x % half, y % half, half, WhiteStone, WhiteVein, 0.8f, 23 + y / half);
            }
            return TextureTools.Save(color, s, s, $"{Folder}/marble_checker.png", TextureTools.Kind.Color, 512, 512);
        }

        public static readonly Color BlackStone = new Color(0.05f, 0.05f, 0.055f), BlackVein = new Color(0.8f, 0.8f, 0.78f);
        public static readonly Color WhiteStone = new Color(0.9f, 0.89f, 0.86f), WhiteVein = new Color(0.45f, 0.45f, 0.47f);

        static Color MarblePixel(int x, int y, int s, Color stone, Color vein, float smoothness, int seed)
        {
            float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
            float warp = Fbm(u * 3f + seed, v * 3f) * 4f;
            float line = Mathf.Abs(Mathf.Sin((u * 2.5f + v * 1.5f + warp) * Mathf.PI));
            float veins = Mathf.Pow(1f - line, 18f);
            float cloud = (Fbm(u * 6f, v * 6f + seed) - 0.5f) * 0.12f;
            var c = Color.Lerp(stone + new Color(cloud, cloud, cloud), vein, veins * 0.85f);
            bool grout = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v)) < 0.004f;
            if (grout) c *= 0.6f;
            c.a = grout ? 0.3f : smoothness;
            return c;
        }

        static float Fbm(float x, float y)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < 4; i++) { sum += Mathf.PerlinNoise(x * freq, y * freq) * amp; amp *= 0.5f; freq *= 2f; }
            return sum;
        }

        /// <summary>Walnut panelling 1.2 m wide by 2.4 m tall: four vertical boards with grain and a dado moulding at 0.9 m.</summary>
        public static Texture2D WalnutPanel()
        {
            const int w = 256, h = 512;
            var walnut = new Color(0.27f, 0.16f, 0.1f);
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w, v = (y + 0.5f) / h;
                int board = Mathf.FloorToInt(u * 4f);
                float bu = u * 4f - board;
                float grain = Mathf.PerlinNoise(bu * 3f + board * 7.3f, v * 40f) * 0.5f + Mathf.PerlinNoise(bu * 20f + board, v * 4f) * 0.5f;
                bool seam = bu < 0.015f || bu > 0.985f;
                bool moulding = Mathf.Abs(v - 0.375f) < 0.01f;
                var c = walnut * (0.8f + grain * 0.4f);
                if (seam) c = walnut * 0.45f;
                if (moulding) c = walnut * 1.35f;
                c.a = seam ? 0.2f : 0.55f;
                color[y * w + x] = c;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/walnut_panel.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Gold Art Deco sunburst fan on black, centred on the bottom edge, with a gold border.</summary>
        public static Texture2D DecoFan()
        {
            const int w = 512, h = 256;
            var gold = new Color(0.83f, 0.66f, 0.32f, 0.85f);
            var black = new Color(0.02f, 0.02f, 0.02f, 0.9f);
            var color = new Color[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float px = (x + 0.5f) / w * 2f - 1f, py = (y + 0.5f) / h;
                float r = Mathf.Sqrt(px * px + py * py), a = Mathf.Atan2(py, px) / Mathf.PI;
                bool ray = Mathf.Repeat(a * 24f, 1f) < 0.18f && r > 0.18f && r < 0.92f;
                bool arc = Mathf.Abs(r - 0.18f) < 0.012f || Mathf.Abs(r - 0.55f) < 0.008f || Mathf.Abs(r - 0.92f) < 0.012f;
                bool border = x < 6 || x >= w - 6 || y < 6 || y >= h - 6;
                color[y * w + x] = ray || arc || border ? gold : black;
            }
            return TextureTools.Save(color, w, h, $"{Folder}/deco_fan.png", TextureTools.Kind.Color, 512, 512);
        }

        /// <summary>Deco rug: navy field with stepped gold diamonds and a gold-and-cream border; matte.</summary>
        public static Texture2D DecoRug()
        {
            const int s = 512;
            var field = new Color(0.04f, 0.09f, 0.12f, 0.08f);
            var gold = new Color(0.72f, 0.56f, 0.28f, 0.1f);
            var cream = new Color(0.86f, 0.8f, 0.68f, 0.08f);
            var color = new Color[s * s];
            for (int y = 0; y < s; y++)
            for (int x = 0; x < s; x++)
            {
                float u = (x + 0.5f) / s, v = (y + 0.5f) / s;
                float edge = Mathf.Min(Mathf.Min(u, 1f - u), Mathf.Min(v, 1f - v));
                Color c;
                if (edge < 0.04f) c = field;
                else if (edge < 0.055f) c = gold;
                else if (edge < 0.09f) c = cream;
                else if (edge < 0.1f) c = gold;
                else
                {
                    float d = (Mathf.Abs(u - 0.5f) + Mathf.Abs(v - 0.5f)) * 14f;
                    c = Mathf.Repeat(Mathf.Floor(d), 3f) < 1f ? gold : field;
                    if (Mathf.Repeat(d, 1f) < 0.08f) c = cream;
                }
                color[y * s + x] = c;
            }
            return TextureTools.Save(color, s, s, $"{Folder}/deco_rug.png", TextureTools.Kind.Color, 512, 512);
        }
```

- [ ] **Step 4: Add the materials.** In `MaterialLibrary`:

Append to the `Mat` enum after `FarSlate, FarCopper, LimestoneFlood,`:

```csharp
        // Art Deco kit
        MarbleBlack, MarbleWhite, MarbleChecker, Brass, Lacquer, VelvetEmerald, VelvetWine, SmokedMirror,
        WalnutPanel, WalnutParquet, DecoFan, DecoRug, GlassShelfLight, CrystalGlow, LanternGlow, LampShade, Boxwood, BottleGlass,
```

In `Create`, before `default:`, add:

```csharp
                case Mat.MarbleBlack: m = Tiled(ProceduralTextures.Marble("marble_black", ProceduralTextures.BlackStone, ProceduralTextures.BlackVein, 0.85f, 11), 1.2f, 1.2f); break;
                case Mat.MarbleWhite: m = Tiled(ProceduralTextures.Marble("marble_white", ProceduralTextures.WhiteStone, ProceduralTextures.WhiteVein, 0.8f, 23), 1.2f, 1.2f); break;
                case Mat.MarbleChecker: m = Tiled(ProceduralTextures.MarbleChecker(), 1.2f, 1.2f); break;
                case Mat.WalnutPanel: m = Tiled(ProceduralTextures.WalnutPanel(), 1.2f, 2.4f); break;
                case Mat.WalnutParquet: m = Pbr("herringbone_parquet", new Color(0.62f, 0.45f, 0.33f)); break;
                case Mat.DecoFan: m = AlbedoSmooth(ProceduralTextures.DecoFan(), Color.white, 0.7f); break;
                case Mat.DecoRug: m = AlbedoSmooth(ProceduralTextures.DecoRug(), Color.white, 0f); break;
                case Mat.Brass: m = Solid(new Color(0.78f, 0.6f, 0.3f), 0.8f, 1f); break;
                case Mat.Lacquer: m = Solid(new Color(0.015f, 0.015f, 0.017f), 0.9f); break;
                case Mat.VelvetEmerald: m = Solid(new Color(0.04f, 0.2f, 0.13f), 0.25f); break;
                case Mat.VelvetWine: m = Solid(new Color(0.28f, 0.03f, 0.07f), 0.25f); break;
                case Mat.SmokedMirror: m = Solid(new Color(0.22f, 0.22f, 0.23f), 0.95f, 1f); break;
                case Mat.Boxwood: m = Solid(new Color(0.1f, 0.22f, 0.08f), 0.15f); break;
                case Mat.BottleGlass: m = Solid(new Color(0.06f, 0.16f, 0.08f), 0.92f); break;
                case Mat.GlassShelfLight:
                    m = Solid(new Color(1f, 0.93f, 0.8f), 0.9f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.8f, 0.55f) * 1.2f);
                    break;
                case Mat.CrystalGlow:
                    m = Solid(new Color(1f, 0.97f, 0.92f), 0.95f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.88f, 0.7f) * 2f);
                    break;
                case Mat.LanternGlow:
                    m = Solid(new Color(1f, 0.85f, 0.6f), 0.6f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.75f, 0.45f) * 2.2f);
                    break;
                case Mat.LampShade:
                    m = Solid(new Color(0.95f, 0.9f, 0.8f), 0.2f);
                    m.SetColor("_EmissionColor", new Color(1f, 0.82f, 0.6f) * 0.8f);
                    m.SetFloat("_Cull", 0f);
                    break;
```

Add the recipe helper after `AlbedoSmooth`:

```csharp
        /// <summary><see cref="AlbedoSmooth"/> repeated every <paramref name="width"/> by <paramref name="height"/> metres on metric UVs.</summary>
        static Material Tiled(Texture2D tex, float width, float height)
        {
            var m = AlbedoSmooth(tex, Color.white, 0f);
            m.SetTextureScale("_BaseMap", new Vector2(1f / width, 1f / height));
            return m;
        }
```

Also delete the stray duplicate summary line above `Finish` (the one reading `/// <summary>Lets URP's own inspector logic set keywords, blend state and render queue.</summary>`), leaving the longer summary.

- [ ] **Step 5: Run the tests.** Expected: `total 160, passed 160, failed 0`.

- [ ] **Step 6: Commit.**

```bash
git add Assets/Game/Editor/Look/ProceduralTextures.cs Assets/Game/Editor/Look/MaterialLibrary.cs Assets/Game/Tests/EditMode/MaterialLibraryTests.cs Assets/Game/Generated/Materials Assets/Game/Generated/Textures
git restore --staged Assets/Game/Generated/Materials/Awning1.mat Assets/Game/Generated/Materials/Awning2.mat Assets/Game/Generated/Materials/Awning4.mat Assets/Game/Generated/Materials/Hair.mat Assets/Game/Generated/Materials/Tie.mat 2>$null
git commit -m "Art Deco material kit: marbles, brass, lacquer, velvet, walnut, Deco fan and rug, glowing fittings"
```

---

### Task 2: CC0 models for the penthouse

> **Done differently (5 December 2026), commit `0ee9509`.** The upholstered models are one material
> each, so swapping in a solid velvet material would also paint the wood. Instead `Spec.tint` bakes a
> recoloured copy of the diffuse map (`PropLibrary.Recolour`: light, unsaturated fabric becomes the
> tint, wood stays). Both sofas use `Sofa_01` (1.58 x 0.66 m, 0.8 m tall): emerald and wine;
> `sofa_02` (dark leather) was dropped. `ArmChairLeather` is `ArmChair_01` tinted cognac.
> `BarStoolVelvet` was dropped (`bar_chair_round_01` is 14,373 triangles): the bar keeps `Prop.BarStool`.
> Picture-frame glass parts are skipped (`Spec.keepMaterial`) because `_glass` materials glow.
> Models named `*_roughness` / `*_metallic` are now found. 164 tests pass. The code below is the
> original plan; read `PropLibrary.cs` for the real version.

**Files:**
- Modify: `AgentScripts/download_assets.py`
- Modify: `Assets/Game/Editor/Look/PropLibrary.cs`
- Create: `Assets/Game/Tests/EditMode/PropLibraryTests.cs`
- Generated: `Assets/ThirdParty/PolyHaven/Models/<id>/`, `Assets/Credits/CREDITS.md`, `Assets/Game/Generated/Props`, `Assets/Game/Generated/Meshes/Prop_*.asset`, `Assets/Game/Generated/Materials/Props`

**Interfaces:**
- Consumes: `Mat.VelvetEmerald`, `Mat.VelvetWine`, `Mat.Leather` (Task 1).
- Produces: `Prop.SofaVelvet, SofaWine, ArmChairVelvet, ArmChairLeather, DiningTable, DiningChair, BarStoolVelvet, ArtFancy, ArtTall, ArtWide, Daybed, FirePit, SideTable`; `public static bool PropLibrary.HasSpec(Prop)`; `public static int PropLibrary.TriangleCount(Prop)`.

Model choices (checked against the Poly Haven API on 5 December 2026; triangle counts from the API):

| Prop | Poly Haven id | Triangles | Height (m) | Recolour | Web texture |
|---|---|---|---|---|---|
| SofaVelvet | `sofa_02` | 2,728 | 0.71 | VelvetEmerald | 512 |
| SofaWine | `Sofa_01` | 4,101 | 0.80 | VelvetWine | 512 |
| ArmChairVelvet | `ArmChair_01` | 5,626 | 1.07 | VelvetEmerald | 256 |
| ArmChairLeather | `ArmChair_01` | 5,626 | 1.07 | Leather | 256 |
| DiningTable | `dining_table` | 1,048 | 0.88 | none | 512 |
| DiningChair | `GreenChair_01` | 4,213 | 1.06 | none | 256 |
| BarStoolVelvet | `bar_chair_round_01` | (existing) | 0.78 | VelvetWine | 256 |
| ArtFancy | `fancy_picture_frame_01` | 938 | 0.46 | none | 256 |
| ArtTall | `hanging_picture_frame_01` | 2,586 | 0.84 | none | 256 |
| ArtWide | `hanging_picture_frame_02` | 3,678 | 0.50 | none | 256 |
| Daybed | `vintage_day_bed` | 2,715 | 1.13 | none | 512 |
| FirePit | `stone_fire_pit` | 3,887 | 0.39 | none | 512 |
| SideTable | `side_table_01` | 2,756 | 0.55 | none | 256 |

Over the 10k limit, so code-built instead (Task 3): chandeliers (`Chandelier_01..03`, 21k to 29k), `Lantern_01` (34k), `ornate_mirror_01` (14k), the book sets (67k+). No grand piano or floor lamp exists on Poly Haven.

- [ ] **Step 1: Download the models.** In `AgentScripts/download_assets.py`, add to `MODELS` after `"mid_century_lounge_chair": "1k",`:

```python
    "sofa_02": "1k",
    "Sofa_01": "1k",
    "ArmChair_01": "1k",
    "dining_table": "1k",
    "GreenChair_01": "1k",
    "fancy_picture_frame_01": "1k",
    "hanging_picture_frame_01": "1k",
    "hanging_picture_frame_02": "1k",
    "vintage_day_bed": "1k",
    "stone_fire_pit": "1k",
    "side_table_01": "1k",
```

Run `python AgentScripts/download_assets.py`. Expected: an `OK   Model` line for each new id and no `FAILED` line. Then let Unity import: `unity command script eval --project-path . --format json -- --file AgentScripts/refresh.cs` if it exists, otherwise focus the Editor once and wait for the import to finish.

- [ ] **Step 2: Write the failing tests.** Create `Assets/Game/Tests/EditMode/PropLibraryTests.cs`:

```csharp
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
            Prop.BarStoolVelvet, Prop.ArtFancy, Prop.ArtTall, Prop.ArtWide, Prop.Daybed, Prop.FirePit, Prop.SideTable,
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

        [Test]
        public void RecolouredProps_WearTheirVelvetOrLeather()
        {
            Material[] Mats(Prop p) => PropLibrary.Get(p).GetComponent<MeshRenderer>().sharedMaterials;
            CollectionAssert.Contains(Mats(Prop.SofaVelvet), MaterialLibrary.Get(Mat.VelvetEmerald));
            CollectionAssert.Contains(Mats(Prop.SofaWine), MaterialLibrary.Get(Mat.VelvetWine));
            CollectionAssert.Contains(Mats(Prop.ArmChairLeather), MaterialLibrary.Get(Mat.Leather));
            CollectionAssert.Contains(Mats(Prop.BarStoolVelvet), MaterialLibrary.Get(Mat.VelvetWine));
            Assert.IsFalse(Mats(Prop.BarStool).Contains(MaterialLibrary.Get(Mat.VelvetWine)), "the shop stool keeps its own look");
        }
    }
}
```

- [ ] **Step 3: Run the tests.** Expected: compile error (`Prop` has no `SofaVelvet`).

- [ ] **Step 4: Implement.** In `PropLibrary.cs`:

Replace the enum:

```csharp
    public enum Prop
    {
        StreetLamp, Hydrant, TrashCan, Planter, PottedPlant, Sofa, CoffeeTable, BarStool, LoungeChair,
        // Penthouse (Art Deco kit)
        SofaVelvet, SofaWine, ArmChairVelvet, ArmChairLeather, DiningTable, DiningChair, BarStoolVelvet,
        ArtFancy, ArtTall, ArtWide, Daybed, FirePit, SideTable,
    }
```

In `Spec`, add two fields after `include`:

```csharp
            public Mat? recolor;          // replaces the material of the largest part (the upholstery)
            public int webTexture = 512;
```

Append to `Specs` after the `LoungeChair` entry:

```csharp
            [Prop.SofaVelvet] = new Spec { model = "sofa_02", height = 0.71f, cullScreen = 0.01f, castShadows = true, recolor = Mat.VelvetEmerald },
            [Prop.SofaWine] = new Spec { model = "Sofa_01", height = 0.8f, cullScreen = 0.01f, castShadows = true, recolor = Mat.VelvetWine },
            [Prop.ArmChairVelvet] = new Spec { model = "ArmChair_01", height = 1.07f, cullScreen = 0.01f, castShadows = true, recolor = Mat.VelvetEmerald, webTexture = 256 },
            [Prop.ArmChairLeather] = new Spec { model = "ArmChair_01", height = 1.07f, cullScreen = 0.01f, castShadows = true, recolor = Mat.Leather, webTexture = 256 },
            [Prop.DiningTable] = new Spec { model = "dining_table", height = 0.88f, cullScreen = 0.01f, castShadows = true },
            [Prop.DiningChair] = new Spec { model = "GreenChair_01", height = 1.06f, cullScreen = 0.01f, castShadows = true, webTexture = 256 },
            [Prop.BarStoolVelvet] = new Spec { model = "bar_chair_round_01", height = 0.78f, cullScreen = 0.01f, castShadows = true, recolor = Mat.VelvetWine, webTexture = 256 },
            [Prop.ArtFancy] = new Spec { model = "fancy_picture_frame_01", height = 0.46f, cullScreen = 0.01f, collider = false, webTexture = 256 },
            [Prop.ArtTall] = new Spec { model = "hanging_picture_frame_01", height = 0.84f, cullScreen = 0.01f, collider = false, webTexture = 256 },
            [Prop.ArtWide] = new Spec { model = "hanging_picture_frame_02", height = 0.5f, cullScreen = 0.01f, collider = false, webTexture = 256 },
            [Prop.Daybed] = new Spec { model = "vintage_day_bed", height = 1.13f, cullScreen = 0.01f, castShadows = true },
            [Prop.FirePit] = new Spec { model = "stone_fire_pit", height = 0.39f, cullScreen = 0.01f, castShadows = true },
            [Prop.SideTable] = new Spec { model = "side_table_01", height = 0.55f, cullScreen = 0.01f, castShadows = true, webTexture = 256 },
```

After `RebuildAll`, add:

```csharp
        public static bool HasSpec(Prop prop) => Specs.ContainsKey(prop);

        public static int TriangleCount(Prop prop)
        {
            var mesh = Get(prop).GetComponent<MeshFilter>().sharedMesh;
            int n = 0;
            for (int i = 0; i < mesh.subMeshCount; i++) n += (int)mesh.GetIndexCount(i) / 3;
            return n;
        }
```

In `Build`, replace the end of the method, from `foreach (var part in parts) Object.DestroyImmediate(part.mesh);` to the closing `return`, with:

```csharp
            var materials = names.Select(n => PropMaterial(spec.model, n, spec.webTexture)).ToArray();
            if (spec.recolor.HasValue)
            {
                int largest = 0;
                for (int i = 1; i < parts.Count; i++)
                    if (parts[i].mesh.GetIndexCount(0) > parts[largest].mesh.GetIndexCount(0)) largest = i;
                materials[largest] = MaterialLibrary.Get(spec.recolor.Value);
            }
            foreach (var part in parts) Object.DestroyImmediate(part.mesh);

            combined = SaveMesh(combined, $"{MeshFolder}/Prop_{prop}.asset");
            return SavePrefab(prop, spec, combined, materials);
```

Change `PropMaterial`'s signature to `static Material PropMaterial(string model, string sourceName, int webTexture)` and inside it replace the three web sizes: `TextureTools.Configure(diff, TextureTools.Kind.Color, 1024, webTexture);`, `TextureTools.Configure(nor, TextureTools.Kind.Normal, 1024, webTexture);`, and pass `webTexture` instead of `512` to `BuildMetalSmoothness(..., webTexture)` and to `BuildColorWithAlpha(..., 1024)` leave as is. (Materials are cached by name, so the existing props keep their 512 px maps.)

- [ ] **Step 5: Build the props.** `unity command script eval --project-path . --format json -- --file AgentScripts/run_props.cs` (it calls `PropLibrary.RebuildAll`). Expected: no `[NYC]` errors in `unity command console get --project-path . --format json -- --level error`.

- [ ] **Step 6: Run the tests.** Expected: `total 163, passed 163, failed 0`. If `RecolouredProps_WearTheirVelvetOrLeather` fails for one prop because its largest part is the frame rather than the upholstery, add `include = n => !n.Contains("<frame part name>")` only if that part is invisible, otherwise change that prop's recolour to `null` and note it in the commit message.

- [ ] **Step 7: Commit.**

```bash
git add AgentScripts/download_assets.py Assets/ThirdParty/PolyHaven/Models Assets/Credits Assets/Game/Editor/Look/PropLibrary.cs Assets/Game/Tests/EditMode/PropLibraryTests.cs Assets/Game/Generated/Props Assets/Game/Generated/Meshes Assets/Game/Generated/Materials/Props Assets/Game/Generated/Textures
git commit -m "Penthouse CC0 models: velvet sofas and chairs, dining set, art, daybed, fire pit"
```

---

### Task 3: Code-built Deco pieces

**Files:**
- Create: `Assets/Game/Editor/Hero/DecoPieces.cs`
- Create: `Assets/Game/Tests/EditMode/DecoPiecesTests.cs`

**Interfaces:**
- Consumes: Task 1 materials.
- Produces (all `public static void` on `DecoPieces`, front facing local +Z):
  - `Chandelier(MatMesh mm, Vector3 ceiling, float radius)` hangs from `ceiling`.
  - `GrandPiano(MatMesh mm, Vector3 pos, float yaw)` footprint 1.5 x 2.8 m centred on `pos`, keyboard and bench on the +Z side.
  - `FloorLamp(MatMesh mm, Vector3 pos)` 1.6 m.
  - `CoffeeTable(MatMesh mm, Vector3 pos, float yaw, float width, float depth, float height)`.
  - `Bookcase(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)` 0.45 m deep.
  - `BackBar(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)` 0.32 m deep, standing on `pos`.
  - `Lantern(MatMesh mm, Vector3 pos)`, `Topiary(MatMesh mm, Vector3 pos)`, `Rug(MatMesh mm, Rect rect, float y)`.

- [ ] **Step 1: Write the failing tests.** Create `Assets/Game/Tests/EditMode/DecoPiecesTests.cs`:

```csharp
using NUnit.Framework;
using NycGame.EditorTools;
using UnityEngine;

namespace NycGame.Tests
{
    public class DecoPiecesTests
    {
        static Mesh Build(System.Action<MatMesh> piece, out MatMesh mm)
        {
            mm = new MatMesh();
            piece(mm);
            return mm.Build("piece").mesh;
        }

        static void Check(string name, System.Action<MatMesh> piece, int maxTriangles)
        {
            var mesh = Build(piece, out _);
            int tris = mesh.triangles.Length / 3;
            Assert.Greater(tris, 0, name);
            Assert.LessOrEqual(tris, maxTriangles, name);
            foreach (var n in mesh.normals)
                Assert.That(Mathf.Abs(n.magnitude - 1f) < 0.01f, $"{name} has a bad normal {n}");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Pieces_BuildValidMeshes_WithinTriangleBudgets()
        {
            Check("chandelier", mm => DecoPieces.Chandelier(mm, new Vector3(0f, 5f, 0f), 0.6f), 3000);
            Check("piano", mm => DecoPieces.GrandPiano(mm, Vector3.zero, 30f), 2500);
            Check("floor lamp", mm => DecoPieces.FloorLamp(mm, Vector3.zero), 400);
            Check("coffee table", mm => DecoPieces.CoffeeTable(mm, Vector3.zero, 0f, 1.2f, 0.7f, 0.4f), 200);
            Check("bookcase", mm => DecoPieces.Bookcase(mm, Vector3.zero, 90f, 3.6f, 2.6f, 7), 9000);
            Check("back bar", mm => DecoPieces.BackBar(mm, Vector3.zero, 180f, 8f, 1.6f, 3), 9000);
            Check("lantern", mm => DecoPieces.Lantern(mm, Vector3.zero), 300);
            Check("topiary", mm => DecoPieces.Topiary(mm, Vector3.zero), 800);
            Check("rug", mm => DecoPieces.Rug(mm, new Rect(0f, 0f, 3f, 2f), 0.01f), 2);
        }

        [Test]
        public void Piano_FitsItsFootprint_AndStandsOnTheFloor()
        {
            var mesh = Build(mm => DecoPieces.GrandPiano(mm, Vector3.zero, 0f), out _);
            var b = mesh.bounds;
            Assert.AreEqual(0f, b.min.y, 0.01f);
            Assert.LessOrEqual(b.size.x, 1.51f);
            Assert.LessOrEqual(b.size.z, 2.81f);
            Assert.Greater(b.max.z, 1.2f, "bench and keyboard are on the +Z side");
            Object.DestroyImmediate(mesh);
        }

        [Test]
        public void Lights_UseTheGlowingKitMaterials()
        {
            Build(mm => DecoPieces.Chandelier(mm, Vector3.up * 5f, 0.6f), out var a);
            Assert.Greater(a[Mat.CrystalGlow].VertexCount, 0);
            Build(mm => DecoPieces.BackBar(mm, Vector3.zero, 0f, 4f, 1.6f, 1), out var b);
            Assert.Greater(b[Mat.GlassShelfLight].VertexCount, 0);
            Build(mm => DecoPieces.Lantern(mm, Vector3.zero), out var c);
            Assert.Greater(c[Mat.LanternGlow].VertexCount, 0);
            Build(mm => DecoPieces.FloorLamp(mm, Vector3.zero), out var d);
            Assert.Greater(d[Mat.LampShade].VertexCount, 0);
        }

        [Test]
        public void Bookcase_IsTheSameForTheSameSeed()
        {
            var a = Build(mm => DecoPieces.Bookcase(mm, Vector3.zero, 0f, 2f, 2.6f, 42), out _);
            var b = Build(mm => DecoPieces.Bookcase(mm, Vector3.zero, 0f, 2f, 2.6f, 42), out _);
            CollectionAssert.AreEqual(a.vertices, b.vertices);
            Object.DestroyImmediate(a);
            Object.DestroyImmediate(b);
        }
    }
}
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`DecoPieces` does not exist).

- [ ] **Step 3: Implement.** Create `Assets/Game/Editor/Hero/DecoPieces.cs`:

```csharp
using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Code-built Art Deco pieces for things no CC0 model provides under the triangle limit. Each piece
    /// stands on <c>pos</c>, turned by <c>yaw</c> degrees about Y, with its front facing local +Z like the
    /// Poly Haven props.
    /// </summary>
    public static class DecoPieces
    {
        readonly struct Frame
        {
            readonly Vector3 origin;
            readonly Quaternion turn;

            public Frame(Vector3 origin, float yaw)
            {
                this.origin = origin;
                turn = Quaternion.Euler(0f, yaw, 0f);
            }

            public Vector3 P(float x, float y, float z) => origin + turn * new Vector3(x, y, z);

            public void Box(MatMesh mm, Mat mat, float x, float y, float z, float sx, float sy, float sz) =>
                mm[mat].AddOrientedBox(P(x, y, z), turn * Vector3.right, Vector3.up, turn * Vector3.forward, new Vector3(sx, sy, sz), 0, 1f);
        }

        /// <summary>Crystal chandelier hanging from <paramref name="ceiling"/>: brass stem and rings, three tiers of glowing drops.</summary>
        public static void Chandelier(MatMesh mm, Vector3 ceiling, float radius)
        {
            const int drops = 16;
            mm[Mat.Brass].AddCylinder(ceiling + Vector3.down * 0.06f, 0.12f, 0.06f, 12, 0, 1f);
            mm[Mat.Brass].AddCylinder(ceiling + Vector3.down * 0.7f, 0.015f, 0.64f, 6, 0, 1f);
            mm[Mat.CrystalGlow].AddCylinder(ceiling + Vector3.down * 1.25f, 0.09f, 0.55f, 10, 0, 1f, 0.12f);
            for (int tier = 0; tier < 3; tier++)
            {
                float r = radius * (1f - tier * 0.3f);
                var centre = ceiling + Vector3.down * (0.95f + tier * 0.22f);
                for (int i = 0; i < drops; i++)
                {
                    float a0 = (i + 0.5f * tier) * Mathf.PI * 2f / drops, a1 = (i + 1 + 0.5f * tier) * Mathf.PI * 2f / drops;
                    var p = centre + new Vector3(Mathf.Cos(a0), 0f, Mathf.Sin(a0)) * r;
                    var q = centre + new Vector3(Mathf.Cos(a1), 0f, Mathf.Sin(a1)) * r;
                    var along = (q - p).normalized;
                    mm[Mat.Brass].AddOrientedBox((p + q) * 0.5f, along, Vector3.up, Vector3.Cross(along, Vector3.up),
                        new Vector3((q - p).magnitude, 0.025f, 0.025f), 0, 1f);
                    mm[Mat.CrystalGlow].AddCylinder(p + Vector3.down * 0.2f, 0.022f, 0.17f, 5, 0, 1f, 0.03f);
                }
            }
        }

        // Grand piano case seen from above (x right, z back to front); the keyboard edge is z = 0.5.
        static readonly Vector2[] PianoOutline =
        {
            new Vector2(-0.75f, 0.5f), new Vector2(0.75f, 0.5f), new Vector2(0.75f, -0.1f), new Vector2(0.55f, -0.5f),
            new Vector2(0.2f, -0.8f), new Vector2(0.05f, -1.1f), new Vector2(-0.05f, -1.3f), new Vector2(-0.3f, -1.4f),
            new Vector2(-0.6f, -1.4f), new Vector2(-0.75f, -1.25f),
        };

        static readonly float[] BlackKeySlots = { 0.025f, 0.051f, 0.102f, 0.127f, 0.152f };

        /// <summary>Black lacquer grand piano with keyboard, music desk and bench; footprint 1.5 m x 2.8 m centred on <paramref name="pos"/>.</summary>
        public static void GrandPiano(MatMesh mm, Vector3 pos, float yaw)
        {
            var f = new Frame(pos, yaw);
            Prism(mm, Mat.Lacquer, Mat.Lacquer, f, PianoOutline, 0.62f, 0.98f);
            foreach (var (x, z) in new[] { (-0.62f, 0.38f), (0.62f, 0.38f), (-0.45f, -1.2f) })
                mm[Mat.Lacquer].AddCylinder(f.P(x, 0f, z), 0.055f, 0.62f, 8, 0, 1f);
            f.Box(mm, Mat.Lacquer, 0f, 0.68f, 0.585f, 1.5f, 0.12f, 0.17f);
            f.Box(mm, Mat.MarbleWhite, 0f, 0.755f, 0.6f, 1.32f, 0.03f, 0.15f);
            for (int octave = 0; octave < 7; octave++)
                foreach (float slot in BlackKeySlots)
                    f.Box(mm, Mat.Black, -0.61f + octave * 0.178f + slot, 0.78f, 0.57f, 0.014f, 0.02f, 0.09f);
            f.Box(mm, Mat.Lacquer, 0f, 1.13f, 0.44f, 0.7f, 0.3f, 0.02f);
            f.Box(mm, Mat.Lacquer, 0f, 0.47f, 1.15f, 0.9f, 0.06f, 0.4f);
            foreach (var (x, z) in new[] { (-0.4f, 1f), (0.4f, 1f), (-0.4f, 1.3f), (0.4f, 1.3f) })
                f.Box(mm, Mat.Lacquer, x, 0.22f, z, 0.04f, 0.44f, 0.04f);
        }

        /// <summary>Brass floor lamp with a glowing drum shade, 1.6 m tall.</summary>
        public static void FloorLamp(MatMesh mm, Vector3 pos)
        {
            mm[Mat.Brass].AddCylinder(pos, 0.17f, 0.03f, 12, 0, 1f, 0.03f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 0.05f, 0.014f, 1.2f, 6, 0, 1f);
            mm[Mat.LampShade].AddCylinder(pos + Vector3.up * 1.25f, 0.2f, 0.32f, 14, 0, 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 1.57f, 0.205f, 0.015f, 14, 0, 1f);
        }

        /// <summary>Black lacquer table on a brass frame; <paramref name="width"/> runs along local X.</summary>
        public static void CoffeeTable(MatMesh mm, Vector3 pos, float yaw, float width, float depth, float height)
        {
            var f = new Frame(pos, yaw);
            f.Box(mm, Mat.Lacquer, 0f, height - 0.03f, 0f, width, 0.06f, depth);
            f.Box(mm, Mat.Brass, 0f, height - 0.065f, 0f, width - 0.08f, 0.01f, depth - 0.08f);
            foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                f.Box(mm, Mat.Brass, x * (width * 0.5f - 0.06f), (height - 0.06f) * 0.5f, z * (depth * 0.5f - 0.06f), 0.03f, height - 0.06f, 0.03f);
            f.Box(mm, Mat.Brass, 0f, 0.06f, 0f, width - 0.12f, 0.02f, depth - 0.12f);
        }

        static readonly Mat[] Spines = { Mat.VelvetWine, Mat.VelvetEmerald, Mat.Leather, Mat.Lacquer, Mat.MarbleWhite };

        /// <summary>Walnut bookcase, five shelves of books with an occasional gap; the same books for the same <paramref name="seed"/>.</summary>
        public static void Bookcase(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)
        {
            const float depth = 0.45f, board = 0.03f;
            const int shelves = 5;
            var f = new Frame(pos, yaw);
            var rng = new System.Random(seed);
            f.Box(mm, Mat.WalnutPanel, 0f, height * 0.5f, -depth * 0.5f + board * 0.5f, width, height, board);
            foreach (float x in new[] { -width * 0.5f + board * 0.5f, width * 0.5f - board * 0.5f })
                f.Box(mm, Mat.WalnutPanel, x, height * 0.5f, 0f, board, height, depth);
            float bay = (height - 0.12f) / shelves;
            for (int s = 0; s <= shelves; s++)
            {
                float y = 0.1f + s * bay;
                f.Box(mm, Mat.WalnutPanel, 0f, y, 0f, width - 2f * board, board, depth - board);
                if (s == shelves) break;
                float x = -width * 0.5f + board + 0.02f;
                while (true)
                {
                    float w = 0.025f + (float)rng.NextDouble() * 0.03f;
                    if (x + w > width * 0.5f - board - 0.02f) break;
                    float h = bay * (0.6f + (float)rng.NextDouble() * 0.28f);
                    var spine = Spines[rng.Next(Spines.Length)];
                    if (rng.NextDouble() < 0.06) { x += 0.12f; continue; }
                    f.Box(mm, spine, x + w * 0.5f, y + board * 0.5f + h * 0.5f, 0.02f, w, h, 0.26f);
                    x += w + 0.003f;
                }
            }
            f.Box(mm, Mat.Brass, 0f, height - 0.02f, depth * 0.5f, width, 0.02f, 0.01f);
        }

        /// <summary>Mirrored back-bar shelving: smoked mirror back, lacquer sides and top, three lit glass shelves of bottles.</summary>
        public static void BackBar(MatMesh mm, Vector3 pos, float yaw, float width, float height, int seed)
        {
            const float depth = 0.32f;
            var f = new Frame(pos, yaw);
            var rng = new System.Random(seed);
            f.Box(mm, Mat.SmokedMirror, 0f, height * 0.5f, -depth * 0.5f + 0.01f, width, height, 0.02f);
            foreach (float x in new[] { -width * 0.5f + 0.03f, width * 0.5f - 0.03f })
                f.Box(mm, Mat.Lacquer, x, height * 0.5f, 0f, 0.06f, height, depth);
            f.Box(mm, Mat.Lacquer, 0f, height - 0.04f, 0f, width, 0.08f, depth);
            for (int s = 0; s < 3; s++)
            {
                float y = 0.15f + s * (height - 0.3f) / 3f;
                f.Box(mm, Mat.GlassShelfLight, 0f, y, 0f, width - 0.12f, 0.025f, depth - 0.04f);
                for (float x = -width * 0.5f + 0.14f; x < width * 0.5f - 0.14f; x += 0.11f + (float)rng.NextDouble() * 0.05f)
                {
                    var mat = rng.NextDouble() < 0.5 ? Mat.BottleGlass : Mat.Bronze;
                    float h = 0.24f + (float)rng.NextDouble() * 0.1f;
                    var b = f.P(x, y + 0.0125f, 0.02f);
                    mm[mat].AddCylinder(b, 0.035f, h * 0.7f, 6, 0, 1f, h * 0.12f);
                    mm[mat].AddCylinder(b + Vector3.up * (h * 0.78f), 0.012f, h * 0.2f, 6, 0, 1f);
                }
            }
        }

        /// <summary>Brass lantern 0.45 m tall with a glowing core.</summary>
        public static void Lantern(MatMesh mm, Vector3 pos)
        {
            mm.Box(Mat.Brass, pos + Vector3.up * 0.015f, new Vector3(0.2f, 0.03f, 0.2f), 1f);
            mm.Box(Mat.LanternGlow, pos + Vector3.up * 0.18f, new Vector3(0.13f, 0.27f, 0.13f), 1f);
            foreach (var (x, z) in new[] { (-1f, -1f), (1f, -1f), (-1f, 1f), (1f, 1f) })
                mm.Box(Mat.Brass, pos + new Vector3(x * 0.08f, 0.18f, z * 0.08f), new Vector3(0.02f, 0.3f, 0.02f), 1f);
            mm[Mat.Brass].AddCylinder(pos + Vector3.up * 0.33f, 0.12f, 0.02f, 4, 0, 1f, 0.1f);
        }

        /// <summary>Clipped boxwood ball on a stem in a white marble planter with a brass rim, 1.3 m tall.</summary>
        public static void Topiary(MatMesh mm, Vector3 pos)
        {
            mm.Box(Mat.MarbleWhite, pos + Vector3.up * 0.25f, new Vector3(0.55f, 0.5f, 0.55f), 1f);
            mm.Box(Mat.Brass, pos + Vector3.up * 0.51f, new Vector3(0.58f, 0.03f, 0.58f), 1f);
            mm[Mat.WaterTowerWood].AddCylinder(pos + Vector3.up * 0.52f, 0.025f, 0.12f, 6, 0, 1f);
            Sphere(mm, Mat.Boxwood, pos + Vector3.up * 0.96f, 0.34f, 6, 12);
        }

        /// <summary>Patterned rug just above the floor, the pattern stretched once over <paramref name="rect"/>.</summary>
        public static void Rug(MatMesh mm, Rect rect, float y) =>
            mm.Quad(Mat.DecoRug, new Vector3(rect.xMin, y, rect.yMin), new Vector3(rect.xMin, y, rect.yMax),
                new Vector3(rect.xMax, y, rect.yMax), new Vector3(rect.xMax, y, rect.yMin), Vector2.zero, Vector2.one);

        /// <summary>Upright prism over a local outline (either winding), walls and a top cap; no bottom.</summary>
        static void Prism(MatMesh mm, Mat wall, Mat top, Frame f, Vector2[] outline, float y0, float y1)
        {
            var mid2 = Vector2.zero;
            foreach (var p in outline) mid2 += p;
            mid2 /= outline.Length;
            var centre = f.P(mid2.x, y1, mid2.y);
            for (int i = 0; i < outline.Length; i++)
            {
                Vector2 a = outline[i], b = outline[(i + 1) % outline.Length];
                Vector3 a0 = f.P(a.x, y0, a.y), b0 = f.P(b.x, y0, b.y), a1 = f.P(a.x, y1, a.y), b1 = f.P(b.x, y1, b.y);
                var outward = (a0 + b0) * 0.5f - new Vector3(centre.x, y0 + f.P(0f, 0f, 0f).y, centre.z);
                outward.y = 0f;
                Facing(mm, wall, b0, a0, a1, b1, outward);
                Facing(mm, top, centre, a1, b1, b1, Vector3.up);
            }
        }

        static void Sphere(MatMesh mm, Mat mat, Vector3 centre, float radius, int rings, int segments)
        {
            Vector3 V(float t, float p) => centre + new Vector3(Mathf.Sin(t) * Mathf.Cos(p), Mathf.Cos(t), Mathf.Sin(t) * Mathf.Sin(p)) * radius;
            for (int r = 0; r < rings; r++)
            {
                float t0 = Mathf.PI * r / rings, t1 = Mathf.PI * (r + 1) / rings;
                for (int s = 0; s < segments; s++)
                {
                    float p0 = 2f * Mathf.PI * s / segments, p1 = 2f * Mathf.PI * (s + 1) / segments;
                    Vector3 a = V(t0, p0), b = V(t0, p1), c = V(t1, p1), d = V(t1, p0);
                    Facing(mm, mat, a, b, c, d, (a + b + c + d) * 0.25f - centre);
                }
            }
        }

        /// <summary>Adds a quad whose front faces <paramref name="outward"/>, flipping the winding if needed.</summary>
        static void Facing(MatMesh mm, Mat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 outward)
        {
            var n = Vector3.Cross(b - a, d - a);
            if (n.sqrMagnitude < 1e-12f) n = Vector3.Cross(c - a, d - b);
            if (Vector3.Dot(n, outward) < 0f) mm.Quad(mat, d, c, b, a, 1f);
            else mm.Quad(mat, a, b, c, d, 1f);
        }
    }
}
```

- [ ] **Step 4: Run the tests.** Expected: `total 167, passed 167, failed 0`. If `Pieces_BuildValidMeshes_WithinTriangleBudgets` reports a bad normal for the topiary, the cause is the sphere's pole rows (two coincident corners): skip the degenerate quad when `(a - b).sqrMagnitude < 1e-10f && (c - d).sqrMagnitude < 1e-10f`.

- [ ] **Step 5: Commit.**

```bash
git add Assets/Game/Editor/Hero/DecoPieces.cs Assets/Game/Tests/EditMode/DecoPiecesTests.cs
git commit -m "Code-built Deco pieces: chandelier, grand piano, lamps, bookcase, back bar, lantern, topiary, rug"
```

---

### Task 4: Terrace fire bowl

**Files:**
- Create: `Assets/Game/Runtime/Look/FireBowl.cs`
- Modify: `Assets/Game/Runtime/Look/DayCycle.cs:130-132, 441`
- Modify: `Assets/Game/Editor/Look/FireworksBuilder.cs`
- Create: `Assets/Game/Tests/EditMode/FireBowlTests.cs`

**Interfaces:**
- Produces: `NycGame.Look.FireBowl` with serialized fields `flameMaterial` (Material), `fireLight` (Light), `baseIntensity` (float); `public static float FireBowl.Flicker(float time, float seed)`; `public float DayCycle.LampLevel { get; }`; `public static Material FireworksBuilder.GlowMaterial()`.

- [ ] **Step 1: Write the failing test.** Create `Assets/Game/Tests/EditMode/FireBowlTests.cs`:

```csharp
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
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`FireBowl` does not exist).

- [ ] **Step 3: Implement.**

In `DayCycle.cs`, after the `CarLevel` property add:

```csharp
        /// <summary>The street-lamp level now (0 by day, 1 at night), held at 1 behind the ignition ripple.</summary>
        public float LampLevel { get; private set; }
```

and after the line `CarLevel = Ignited ? Mathf.Max(s.carLevel, 1f - douse) : s.carLevel;` add:

```csharp
            LampLevel = Ignited ? Mathf.Max(s.lampLevel, 1f - douse) : s.lampLevel;
```

Create `Assets/Game/Runtime/Look/FireBowl.cs`:

```csharp
using UnityEngine;

namespace NycGame.Look
{
    /// <summary>
    /// The terrace fire bowl: a small additive particle flame made at start-up and a point light that
    /// flickers, dim by day and full once the street lamps are on.
    /// </summary>
    public class FireBowl : MonoBehaviour
    {
        [SerializeField] Material flameMaterial;
        [SerializeField] Light fireLight;
        [SerializeField] float baseIntensity = 2.2f;
        float seed;

        void Start()
        {
            seed = Random.value * 100f;
            if (flameMaterial != null) MakeFlames();
        }

        void Update()
        {
            if (fireLight == null) return;
            float night = DayCycle.Instance != null ? DayCycle.Instance.LampLevel : 1f;
            fireLight.intensity = baseIntensity * Flicker(Time.time, seed) * Mathf.Lerp(0.3f, 1f, night);
        }

        /// <summary>Light flicker multiplier, always within 0.75 to 1.25.</summary>
        public static float Flicker(float time, float seed) =>
            1f + 0.17f * Mathf.Sin(time * 11.3f + seed) + 0.08f * Mathf.Sin(time * 23.7f + seed * 2.1f);

        void MakeFlames()
        {
            var go = new GameObject("Flames");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = Vector3.up * 0.1f;
            go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.9f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.55f, 0.18f), new Color(1f, 0.75f, 0.3f));
            main.maxParticles = 60;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var emission = ps.emission;
            emission.rateOverTime = 45f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 8f;
            shape.radius = 0.32f;
            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(1f, 0.4f, 0.1f), 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(0.9f, 0.15f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.2f));
            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = flameMaterial;
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            ps.Play();
        }
    }
}
```

In `FireworksBuilder`, replace the first two lines of `Build` (`var glow = ...` and `var star = ...` stay as they are) by adding this method after `Build`, and use it for `star`:

```csharp
        /// <summary>The soft additive glow material, shared by the fireworks' stars and the terrace fire bowl.</summary>
        public static Material GlowMaterial() => AdditiveMaterial("FireworkStar", SaveTexture("FireworkGlow", 64, 64, GlowAlpha));
```

and in `Build` change `var star = AdditiveMaterial("FireworkStar", glow);` to `var star = GlowMaterial();` and delete the now unused `var glow = ...` line.

- [ ] **Step 4: Run the tests.** Expected: `total 168, passed 168, failed 0`.

- [ ] **Step 5: Commit.**

```bash
git add Assets/Game/Runtime/Look/FireBowl.cs Assets/Game/Runtime/Look/FireBowl.cs.meta Assets/Game/Runtime/Look/DayCycle.cs Assets/Game/Editor/Look/FireworksBuilder.cs Assets/Game/Tests/EditMode/FireBowlTests.cs Assets/Game/Tests/EditMode/FireBowlTests.cs.meta
git commit -m "Terrace fire bowl: particle flame and a flickering light that follows the lamps"
```

---

### Task 5: Penthouse plan

**Files:**
- Create: `Assets/Game/Editor/Hero/PenthousePlan.cs`
- Create: `Assets/Game/Tests/EditMode/PenthousePlanTests.cs`

**Interfaces:**
- Consumes: `Prop` values (Task 2).
- Produces: `enum PieceKind`, `struct PlanItem` (`kind`, `prop`, `position` (world X/Z, Y up from the floor), `yaw`, `size` (local X by Z footprint), `height`, `Solid`, `Footprint`), and on `PenthousePlan`: `Room`, `Terrace`, `Core`, `BarBlocks`, `ArrivalFloor`, `LiftDoor`, `GlassWalls`, `GiftSpots`, `GuestSpots`, `Lights`, `FireBowl`, `FireLight`, `Walks`, `Items`.

Zone layout (world metres; the room is x 405 to 425, z 300 to 320; the elevator core x 413.2 to 416.8, z 307.7 to 311.3 with its door on the south face):

| Zone | Pieces |
|---|---|
| Arrival (centre south of the core) | Marble checker floor x 412 to 418, z 301.5 to 307.7; chandelier at (415, 304.6) |
| Grand living room (south-west) | Rug 5.6 x 4.4 at (408.7, 303.6); emerald sofas facing each other at (406.3, 303.6) and (411.1, 303.6); lacquer coffee table; two emerald armchairs facing the south glass at z 305.9; brass floor lamps |
| Sunset lounge (west) | Rug at (408.4, 312); wine sofa facing west at (409.3, 312); lacquer table at (407.5, 312), 0.4 m tall (pizza spot); floor lamp |
| Deco bar (north) | Same counter footprint in black marble with a brass rail; five velvet stools; mirrored back bar with three lit shelves of bottles, x 411 to 419 |
| Library and piano (east) | Bookcases on the core's east face and the east wall; grand piano at (420.8, 313.4), keyboard south; two leather club chairs with a side table; reading lamp |
| Dining (south-east) | Table for eight at (421.6, 303.4) under a chandelier |
| Walls | Black marble core front with brass strips and a Deco fan over the doors; walnut on the other core faces with two framed pictures on the west face, one by the doors, and a smoked mirror on the north face |
| Terrace | Four topiaries, twelve brass lanterns on the south, north and east rail posts, two daybeds on the east side, stone fire bowl in the south-east corner; the two existing south lounge chairs stay; the west side stays clear |

- [ ] **Step 1: Write the failing tests.** Create `Assets/Game/Tests/EditMode/PenthousePlanTests.cs`:

```csharp
using System.Linq;
using NUnit.Framework;
using NycGame.EditorTools;
using NycGame.Story;
using UnityEngine;

namespace NycGame.Tests
{
    public class PenthousePlanTests
    {
        static float Distance(Vector2 p, Rect r)
        {
            float dx = Mathf.Max(r.xMin - p.x, 0f, p.x - r.xMax);
            float dz = Mathf.Max(r.yMin - p.y, 0f, p.y - r.yMax);
            return Mathf.Sqrt(dx * dx + dz * dz);
        }

        static Rect[] Obstacles() =>
            PenthousePlan.Items.Where(i => i.Solid).Select(i => i.Footprint)
                .Concat(PenthousePlan.BarBlocks).Concat(PenthousePlan.GlassWalls).Append(PenthousePlan.Core).ToArray();

        [Test]
        public void GiftAndGuestSpots_AreUnchanged()
        {
            var gifts = PenthousePlan.GiftSpots;
            Assert.AreEqual((Gift.Flowers, new Vector3(416.5f, 1.1f, 316.65f), 20f), gifts[0]);
            Assert.AreEqual((Gift.Pizza, new Vector3(407.5f, 0.4f, 312f), 12f), gifts[1]);
            Assert.AreEqual((Gift.Wine, new Vector3(411.6f, 1.1f, 316.6f), 0f), gifts[2]);
            CollectionAssert.AreEqual(new[]
            {
                (402.4f, 300.6f, -70f), (403.6f, 299.4f, -40f), (404.2f, 301.4f, -100f),
                (402.6f, 314.2f, -110f), (403.9f, 315.6f, -150f), (402.5f, 316.4f, -80f),
                (411.2f, 314.4f, 20f), (413.0f, 314.2f, -20f),
            }, PenthousePlan.GuestSpots);
        }

        [Test]
        public void PizzaSitsOnTheSunsetTable()
        {
            var pizza = PenthousePlan.GiftSpots[1].position;
            var table = PenthousePlan.Items.Single(i => i.kind == PieceKind.CoffeeTable && i.Footprint.Contains(new Vector2(pizza.x, pizza.z)));
            Assert.AreEqual(pizza.y, table.height, 0.01f);
        }

        [Test]
        public void TerraceSpot_MatchesTheStory_AndIsClear()
        {
            var go = new GameObject("Evening");
            var spot = go.AddComponent<Evening>().terraceSpot;
            Object.DestroyImmediate(go);
            Assert.AreEqual(new Vector3(403.4f, 224f, 307.2f), spot);
            foreach (var r in Obstacles()) Assert.GreaterOrEqual(Distance(new Vector2(spot.x, spot.z), r), 0.6f, r.ToString());
        }

        [Test]
        public void SolidPieces_StayInsideTheRoomOrOnTheTerrace_AndNeverOverlap()
        {
            var room = PenthousePlan.Room;
            var t = PenthousePlan.Terrace;
            var deck = Rect.MinMaxRect(t.xMin + 0.2f, t.yMin + 0.2f, t.xMax - 0.2f, t.yMax - 0.2f);
            var solid = PenthousePlan.Items.Where(i => i.Solid).ToList();
            foreach (var item in solid)
            {
                var f = item.Footprint;
                bool inside = f.xMin >= room.xMin && f.xMax <= room.xMax && f.yMin >= room.yMin && f.yMax <= room.yMax;
                bool outside = !f.Overlaps(room);
                Assert.IsTrue(inside || outside, $"{item.kind} {item.prop} straddles the glass at {f}");
                Assert.IsTrue(f.xMin >= deck.xMin && f.xMax <= deck.xMax && f.yMin >= deck.yMin && f.yMax <= deck.yMax, $"{item.kind} {item.prop} off the deck at {f}");
                Assert.IsFalse(f.Overlaps(PenthousePlan.Core), $"{item.kind} {item.prop} inside the core");
                foreach (var bar in PenthousePlan.BarBlocks) Assert.IsFalse(f.Overlaps(bar), $"{item.kind} {item.prop} inside the bar");
            }
            for (int a = 0; a < solid.Count; a++)
                for (int b = a + 1; b < solid.Count; b++)
                    Assert.IsFalse(solid[a].Footprint.Overlaps(solid[b].Footprint),
                        $"{solid[a].kind} {solid[a].prop} at {solid[a].Footprint} overlaps {solid[b].kind} {solid[b].prop} at {solid[b].Footprint}");
        }

        [Test]
        public void Walks_FromTheLift_KeepHalfAMetreClear()
        {
            var obstacles = Obstacles();
            foreach (var walk in PenthousePlan.Walks)
            {
                Assert.AreEqual(PenthousePlan.LiftDoor, walk[0]);
                for (int s = 0; s + 1 < walk.Length; s++)
                {
                    float length = Vector2.Distance(walk[s], walk[s + 1]);
                    for (float d = 0f; d <= length; d += 0.1f)
                    {
                        var p = Vector2.Lerp(walk[s], walk[s + 1], d / length);
                        foreach (var r in obstacles) Assert.GreaterOrEqual(Distance(p, r), 0.45f, $"walk to {walk[walk.Length - 1]} blocked at {p} by {r}");
                    }
                }
            }
        }

        [Test]
        public void Walks_ReachTheBarAndAllFourTerraces()
        {
            var ends = PenthousePlan.Walks.Select(w => w[w.Length - 1]).ToList();
            Assert.IsTrue(ends.Any(e => e.y > 313f && e.y < 316f), "bar");
            Assert.IsTrue(ends.Any(e => e.x < PenthousePlan.Room.xMin), "west terrace");
            Assert.IsTrue(ends.Any(e => e.x > PenthousePlan.Room.xMax), "east terrace");
            Assert.IsTrue(ends.Any(e => e.y < PenthousePlan.Room.yMin), "south terrace");
        }

        [Test]
        public void WestTerrace_StaysClear()
        {
            var west = Rect.MinMaxRect(PenthousePlan.Terrace.xMin, PenthousePlan.Terrace.yMin, PenthousePlan.Room.xMin, PenthousePlan.Terrace.yMax);
            foreach (var item in PenthousePlan.Items)
                Assert.IsFalse(item.Footprint.Overlaps(west), $"{item.kind} {item.prop} on the west terrace");
        }

        [Test]
        public void AtMostEightRealTimeLights() => Assert.LessOrEqual(PenthousePlan.Lights.Length + 1, 8);

        [Test]
        public void EveryZoneIsFurnished()
        {
            int Count(PieceKind k, Prop p = Prop.StreetLamp) =>
                PenthousePlan.Items.Count(i => i.kind == k && (k != PieceKind.Prop || i.prop == p));
            Assert.AreEqual(2, Count(PieceKind.Chandelier));
            Assert.AreEqual(1, Count(PieceKind.Piano));
            Assert.AreEqual(2, Count(PieceKind.Bookcase));
            Assert.AreEqual(1, Count(PieceKind.BackBar));
            Assert.AreEqual(2, Count(PieceKind.Prop, Prop.SofaVelvet));
            Assert.AreEqual(1, Count(PieceKind.Prop, Prop.SofaWine));
            Assert.AreEqual(8, Count(PieceKind.Prop, Prop.DiningChair));
            Assert.AreEqual(5, Count(PieceKind.Prop, Prop.BarStoolVelvet));
            Assert.AreEqual(2, Count(PieceKind.Prop, Prop.Daybed));
            Assert.AreEqual(1, Count(PieceKind.Prop, Prop.FirePit));
            Assert.AreEqual(3, PenthousePlan.Items.Count(i => i.prop == Prop.ArtFancy || i.prop == Prop.ArtTall || i.prop == Prop.ArtWide));
            Assert.GreaterOrEqual(Count(PieceKind.Topiary), 4);
            Assert.GreaterOrEqual(Count(PieceKind.Lantern), 8);
        }
    }
}
```

- [ ] **Step 2: Run the tests.** Expected: compile error (`PenthousePlan` does not exist).

- [ ] **Step 3: Implement.** Create `Assets/Game/Editor/Hero/PenthousePlan.cs`:

```csharp
using System.Collections.Generic;
using NycGame.Story;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    public enum PieceKind { Prop, Chandelier, Piano, FloorLamp, Bookcase, BackBar, CoffeeTable, Lantern, Topiary, Rug }

    /// <summary>
    /// One placed piece. <see cref="position"/> is world X and Z with Y measured up from the penthouse
    /// floor; <see cref="size"/> is the footprint before turning (local X by local Z).
    /// </summary>
    public readonly struct PlanItem
    {
        public readonly PieceKind kind;
        public readonly Prop prop;
        public readonly Vector3 position;
        public readonly float yaw;
        public readonly Vector2 size;
        public readonly float height;

        public PlanItem(PieceKind kind, Prop prop, Vector3 position, float yaw, Vector2 size, float height)
        {
            this.kind = kind;
            this.prop = prop;
            this.position = position;
            this.yaw = yaw;
            this.size = size;
            this.height = height;
        }

        /// <summary>Takes floor space and blocks walking. Rugs, chandeliers, rail lanterns, the back bar (on its cabinet) and wall art do not.</summary>
        public bool Solid => kind != PieceKind.Rug && kind != PieceKind.Chandelier && kind != PieceKind.Lantern
            && kind != PieceKind.BackBar && position.y < 0.3f;

        /// <summary>Floor rectangle; yaws are multiples of 90 degrees, so a quarter turn swaps the sides.</summary>
        public Rect Footprint
        {
            get
            {
                bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 1f;
                var s = turned ? new Vector2(size.y, size.x) : size;
                return new Rect(position.x - s.x * 0.5f, position.z - s.y * 0.5f, s.x, s.y);
            }
        }
    }

    /// <summary>
    /// Every placement in the Art Deco penthouse and on its terrace, as data, so tests can check the
    /// layout without building a scene. <see cref="PenthouseBuilder"/> turns it into objects.
    /// </summary>
    public static class PenthousePlan
    {
        public static Rect Room => L.PenthouseRect;
        public static Rect Terrace => L.TierRect;
        public static readonly Rect Core = Rect.MinMaxRect(413.2f, 307.7f, 416.8f, 311.3f);
        public static readonly Rect[] BarBlocks = { Rect.MinMaxRect(408.5f, 316.2f, 421.5f, 317.1f), Rect.MinMaxRect(409f, 319.1f, 421f, 319.8f) };
        public static readonly Rect ArrivalFloor = Rect.MinMaxRect(412f, 301.5f, 418f, 307.7f);
        public static readonly Vector2 LiftDoor = new Vector2(415f, 307.2f);

        /// <summary>The glass walls between the terrace openings, 0.12 m thick.</summary>
        public static readonly Rect[] GlassWalls =
        {
            Rect.MinMaxRect(405f, 299.94f, 412f, 300.06f), Rect.MinMaxRect(418f, 299.94f, 425f, 300.06f),
            Rect.MinMaxRect(405f, 319.94f, 421f, 320.06f), Rect.MinMaxRect(423.5f, 319.94f, 425f, 320.06f),
            Rect.MinMaxRect(404.94f, 300f, 405.06f, 308.5f), Rect.MinMaxRect(404.94f, 311.5f, 405.06f, 320f),
            Rect.MinMaxRect(424.94f, 300f, 425.06f, 308.5f), Rect.MinMaxRect(424.94f, 311.5f, 425.06f, 320f),
        };

        /// <summary>Bouquet on the bar, pizza on the sunset-lounge table, bottle by the stools (Y above the floor).</summary>
        public static readonly (Gift gift, Vector3 position, float yaw)[] GiftSpots =
        {
            (Gift.Flowers, new Vector3(416.5f, 1.1f, 316.65f), 20f),
            (Gift.Pizza, new Vector3(407.5f, 0.4f, 312f), 12f),
            (Gift.Wine, new Vector3(411.6f, 1.1f, 316.6f), 0f),
        };

        /// <summary>Two groups at the west rail either side of the player's spot, two at the bar.</summary>
        public static readonly (float x, float z, float yaw)[] GuestSpots =
        {
            (402.4f, 300.6f, -70f), (403.6f, 299.4f, -40f), (404.2f, 301.4f, -100f),
            (402.6f, 314.2f, -110f), (403.9f, 315.6f, -150f), (402.5f, 316.4f, -80f),
            (411.2f, 314.4f, 20f), (413.0f, 314.2f, -20f),
        };

        /// <summary>Real-time point lights inside (Y above the floor); the fire bowl adds one more.</summary>
        public static readonly (Vector3 position, float range, float intensity)[] Lights =
        {
            (new Vector3(409f, 4.8f, 304f), 9f, 2.2f),
            (new Vector3(409f, 4.8f, 314f), 9f, 2.2f),
            (new Vector3(421f, 4.8f, 314f), 9f, 2.2f),
            (new Vector3(415f, 3.7f, 304.6f), 7f, 1.8f),
            (new Vector3(421.6f, 3.6f, 303.4f), 6f, 1.6f),
            (new Vector3(420.5f, 4.8f, 310.5f), 7f, 1.4f),
        };

        public static readonly Vector3 FireBowl = new Vector3(426.4f, 0.3f, 298.4f);
        public static readonly (float range, float intensity) FireLight = (6f, 2.2f);

        /// <summary>Walking routes from the elevator door, checked against every solid piece.</summary>
        public static readonly Vector2[][] Walks =
        {
            new[] { LiftDoor, new Vector2(412.2f, 307.2f), new Vector2(412.2f, 314.3f) },
            new[] { LiftDoor, new Vector2(406.6f, 307.2f), new Vector2(406.6f, 310f), new Vector2(402.6f, 310f) },
            new[] { LiftDoor, new Vector2(415f, 298.6f) },
            new[] { LiftDoor, new Vector2(423.6f, 307.2f), new Vector2(423.6f, 310f), new Vector2(427.2f, 310f) },
        };

        public static readonly IReadOnlyList<PlanItem> Items = BuildItems();

        static PlanItem P(Prop prop, float x, float z, float yaw, float w, float d, float h, float y = 0f) =>
            new PlanItem(PieceKind.Prop, prop, new Vector3(x, y, z), yaw, new Vector2(w, d), h);

        static PlanItem C(PieceKind kind, float x, float z, float yaw, float w, float d, float h, float y = 0f) =>
            new PlanItem(kind, Prop.StreetLamp, new Vector3(x, y, z), yaw, new Vector2(w, d), h);

        static List<PlanItem> BuildItems()
        {
            const float ceiling = L.PenthouseCeiling - 0.1f - L.PenthouseFloor;
            var items = new List<PlanItem>
            {
                // Arrival
                C(PieceKind.Chandelier, 415f, 304.6f, 0f, 1.2f, 1.2f, 1.6f, ceiling),

                // Grand living room, facing the south glass
                C(PieceKind.Rug, 408.7f, 303.6f, 0f, 5.6f, 4.4f, 0.01f),
                P(Prop.SofaVelvet, 406.3f, 303.6f, 90f, 1.81f, 0.82f, 0.71f),
                P(Prop.SofaVelvet, 411.1f, 303.6f, -90f, 1.81f, 0.82f, 0.71f),
                C(PieceKind.CoffeeTable, 408.7f, 303.6f, 90f, 1.2f, 0.7f, 0.4f),
                P(Prop.ArmChairVelvet, 407.7f, 305.9f, 180f, 0.85f, 0.77f, 1.07f),
                P(Prop.ArmChairVelvet, 409.7f, 305.9f, 180f, 0.85f, 0.77f, 1.07f),
                C(PieceKind.FloorLamp, 405.75f, 305.6f, 0f, 0.4f, 0.4f, 1.6f),
                C(PieceKind.FloorLamp, 411.65f, 305.6f, 0f, 0.4f, 0.4f, 1.6f),

                // Sunset lounge, facing west
                C(PieceKind.Rug, 408.4f, 312f, 0f, 3f, 2.6f, 0.01f),
                P(Prop.SofaWine, 409.3f, 312f, -90f, 1.57f, 0.66f, 0.8f),
                C(PieceKind.CoffeeTable, 407.5f, 312f, 90f, 1.2f, 0.6f, 0.4f),
                C(PieceKind.FloorLamp, 410f, 313.7f, 0f, 0.4f, 0.4f, 1.6f),

                // Deco bar: back-bar shelving stands on the existing cabinet
                C(PieceKind.BackBar, 415f, 319.55f, 180f, 8f, 0.32f, 1.6f, 1f),

                // Library and piano
                C(PieceKind.Bookcase, 417.025f, 309.5f, 90f, 3.2f, 0.45f, 2.6f),
                C(PieceKind.Bookcase, 424.775f, 314f, -90f, 3.6f, 0.45f, 2.6f),
                C(PieceKind.Piano, 420.8f, 313.4f, 180f, 1.5f, 2.8f, 1f),
                P(Prop.ArmChairLeather, 418.65f, 308.95f, -90f, 0.85f, 0.77f, 1.07f),
                P(Prop.ArmChairLeather, 418.65f, 310.85f, -90f, 0.85f, 0.77f, 1.07f),
                P(Prop.SideTable, 418.65f, 309.9f, 0f, 0.55f, 0.45f, 0.55f),
                C(PieceKind.FloorLamp, 417.7f, 312f, 0f, 0.4f, 0.4f, 1.6f),

                // Dining for eight
                C(PieceKind.Chandelier, 421.6f, 303.4f, 0f, 1f, 1f, 1.5f, ceiling),
                P(Prop.DiningTable, 421.6f, 303.4f, 0f, 2.26f, 1.39f, 0.88f),
                P(Prop.DiningChair, 419.75f, 303.4f, 90f, 0.67f, 0.66f, 1.06f),
                P(Prop.DiningChair, 423.45f, 303.4f, -90f, 0.67f, 0.66f, 1.06f),

                // Art on the core: one by the doors, two on the west face
                P(Prop.ArtFancy, 413.75f, 307.68f, 180f, 0.6f, 0.02f, 0.46f, 1.4f),
                P(Prop.ArtTall, 413.18f, 308.6f, -90f, 0.59f, 0.02f, 0.84f, 1.3f),
                P(Prop.ArtWide, 413.18f, 310.4f, -90f, 0.75f, 0.03f, 0.5f, 1.55f),

                // Terrace
                P(Prop.LoungeChair, 413f, 297.8f, 180f, 0.75f, 0.85f, 0.95f),
                P(Prop.LoungeChair, 417f, 297.8f, 180f, 0.75f, 0.85f, 0.95f),
                P(Prop.Daybed, 427.55f, 304.5f, -90f, 1.97f, 0.85f, 1.13f),
                P(Prop.Daybed, 427.55f, 315.5f, -90f, 1.97f, 0.85f, 1.13f),
                P(Prop.FirePit, FireBowl.x, FireBowl.z, 0f, 1.45f, 1.43f, 0.39f),
            };
            for (int i = 0; i < 5; i++)
                items.Add(P(Prop.BarStoolVelvet, 410f + i * 2.5f, 315.4f, 0f, 0.5f, 0.5f, 0.78f));
            foreach (float x in new[] { 420.85f, 421.6f, 422.35f })
            {
                items.Add(P(Prop.DiningChair, x, 301.95f, 0f, 0.67f, 0.66f, 1.06f));
                items.Add(P(Prop.DiningChair, x, 304.85f, 180f, 0.67f, 0.66f, 1.06f));
            }
            foreach (var (x, z) in new[] { (405.8f, 300.8f), (424.2f, 300.8f), (405.8f, 319.2f), (424.2f, 319.2f) })
                items.Add(P(Prop.PottedPlant, x, z, 0f, 0.5f, 0.5f, 1.25f));
            foreach (var (x, z) in new[] { (409.5f, 297.6f), (420.5f, 297.6f), (409.5f, 322.4f), (420.5f, 322.4f) })
                items.Add(C(PieceKind.Topiary, x, z, 0f, 0.6f, 0.6f, 1.3f));

            // Lanterns on every other rail post of the south, north and east rails (the same posts HeroTowerBuilder makes).
            var t = Terrace;
            const float inset = 0.15f, post = 2.8f, rail = 1.16f;
            float rx0 = t.xMin + inset, rx1 = t.xMax - inset, rz0 = t.yMin + inset, rz1 = t.yMax - inset;
            for (int k = 2; k <= 8; k += 2)
            {
                items.Add(C(PieceKind.Lantern, rx0 + k * post, rz0, 0f, 0.2f, 0.2f, 0.45f, rail));
                items.Add(C(PieceKind.Lantern, rx0 + k * post, rz1, 0f, 0.2f, 0.2f, 0.45f, rail));
                items.Add(C(PieceKind.Lantern, rx1, rz0 + k * post, 0f, 0.2f, 0.2f, 0.45f, rail));
            }
            return items;
        }
    }
}
```

- [ ] **Step 4: Run the tests.** Expected: `total 177, passed 177, failed 0`. If an overlap or walk test fails, the message names the two pieces or the blocking rectangle: move the named piece within its zone (keep yaws at multiples of 90) and update the zone table above to match.

- [ ] **Step 5: Commit.**

```bash
git add Assets/Game/Editor/Hero/PenthousePlan.cs Assets/Game/Editor/Hero/PenthousePlan.cs.meta Assets/Game/Tests/EditMode/PenthousePlanTests.cs Assets/Game/Tests/EditMode/PenthousePlanTests.cs.meta
git commit -m "Penthouse plan: Art Deco zones, terrace, lights and walking routes as tested data"
```

---

### Task 6: Build the Art Deco penthouse

**Files:**
- Rewrite: `Assets/Game/Editor/Hero/PenthouseBuilder.cs`
- Modify: `Assets/Game/Editor/Hero/HeroTowerBuilder.cs:298, 321-326` (`BuildPenthouseShell`)
- Modify: `Assets/Game/Editor/Look/DayCycleBuilder.cs:31`

**Interfaces:**
- Consumes: everything from Tasks 1 to 5.

- [ ] **Step 1: Shell finishes.** In `HeroTowerBuilder.BuildPenthouseShell`:
  - Change the room floor `Horizontal(mm, Mat.Parquet, r.xMin, r.yMin, r.xMax, r.yMax, y, true, 2f);` to use `Mat.WalnutParquet`.
  - Change the core walls:

```csharp
            WallZOpenings(mm, Mat.MarbleBlack, c0, c1, y, g1, BackWallZ, true, new List<(float, float, float)> { (cx - half, cx + half, L.DoorHeight) }, 1f);
            WallX(mm, Mat.WalnutPanel, BackWallZ, CoreBackZ, y, g1, c0, false, 1f);
            WallX(mm, Mat.WalnutPanel, BackWallZ, CoreBackZ, y, g1, c1, true, 1f);
            WallZ(mm, Mat.WalnutPanel, c0, c1, y, g1, CoreBackZ, false, 1f);
            Frame(mm, Mat.Brass, cx - half, cx + half, y, doorTop, BackWallZ, BackWallZ + WallThick);
            mm.BoxMinMax(Mat.Brass, new Vector3(c0 - 0.03f, y + 2.9f, BackWallZ - 0.03f), new Vector3(c1 + 0.03f, y + 2.96f, CoreBackZ + 0.03f), 1f);
```

- [ ] **Step 2: New light emitters.** In `DayCycleBuilder`, replace the `LightEmitters` line with:

```csharp
        static readonly Mat[] LightEmitters = { Mat.WarmLight, Mat.SignBoard, Mat.GlassShelfLight, Mat.CrystalGlow, Mat.LanternGlow, Mat.LampShade };
```

- [ ] **Step 3: Rewrite the penthouse builder.** Replace the whole of `Assets/Game/Editor/Hero/PenthouseBuilder.cs` with:

```csharp
using System.Collections.Generic;
using System.Linq;
using NycGame.Look;
using NycGame.Story;
using NycGame.World;
using UnityEditor;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    /// <summary>
    /// Contents of the additive Penthouse scene, built from <see cref="PenthousePlan"/>: the Art Deco
    /// zones, wall finishes, coffered ceiling, terrace dressing, lights, fire bowl, party, area zones and
    /// a reflection probe. The shell, core and terrace railing live in the City scene.
    /// </summary>
    public static class PenthouseBuilder
    {
        const string MeshFolder = MaterialLibrary.GeneratedRoot + "/Meshes/Penthouse";

        public static void Build(Transform root)
        {
            float y = L.PenthouseFloor, top = L.PenthouseCeiling - 0.1f;
            var r = L.PenthouseRect;
            var t = L.TierRect;

            var mm = new MatMesh();
            var colliders = Group(root, "Colliders");
            var props = Group(root, "Furniture");

            BuildArrival(mm, y);
            BuildBar(mm, colliders, y, top);
            BuildWalls(mm, y);
            BuildCeiling(mm, top);
            foreach (var item in PenthousePlan.Items) Place(item, mm, props, colliders, y, top);
            mm.CreateObject("PenthouseDecor", root, $"{MeshFolder}/PenthouseDecor.asset");

            var lights = Group(root, "Lights");
            foreach (var (p, range, intensity) in PenthousePlan.Lights)
                HeroTowerBuilder.PointLight(lights, new Vector3(p.x, y + p.y, p.z), range, intensity);
            BuildFire(root, y);
            BuildParty(root, y);

            HeroTowerBuilder.Probe(root, "PenthouseProbe", new Vector3(r.center.x, y + 2.7f, r.center.y), new Vector3(r.width, top - y, r.height));
            HeroTowerBuilder.Zone(root, "PenthouseZone", Area.Penthouse, 5, new Vector3(r.xMin, y, r.yMin), new Vector3(r.xMax, top, r.yMax));
            HeroTowerBuilder.Zone(root, "TerraceZone", Area.Terrace, 3, new Vector3(t.xMin, y, t.yMin), new Vector3(t.xMax, y + 6f, t.yMax));
        }

        static Transform Group(Transform root, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            return go.transform;
        }

        static void Col(Transform parent, Vector3 min, Vector3 max)
        {
            var go = new GameObject("Collider");
            go.transform.SetParent(parent, false);
            go.transform.position = (min + max) * 0.5f;
            go.AddComponent<BoxCollider>().size = max - min;
            go.isStatic = true;
        }

        /// <summary>Marble checker floor with brass edging, brass inlay on the black marble core and a Deco fan over the doors.</summary>
        static void BuildArrival(MatMesh mm, float y)
        {
            var a = PenthousePlan.ArrivalFloor;
            float fy = y + 0.004f;
            mm.Quad(Mat.MarbleChecker, new Vector3(a.xMin, fy, a.yMin), new Vector3(a.xMin, fy, a.yMax), new Vector3(a.xMax, fy, a.yMax), new Vector3(a.xMax, fy, a.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMin - 0.04f, y, a.yMin - 0.04f), new Vector3(a.xMax + 0.04f, y + 0.008f, a.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMin - 0.04f, y, a.yMin), new Vector3(a.xMin, y + 0.008f, a.yMax), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(a.xMax, y, a.yMin), new Vector3(a.xMax + 0.04f, y + 0.008f, a.yMax), 1f);

            var c = PenthousePlan.Core;
            float z = c.yMin - 0.012f, top = L.PenthouseCeiling - 0.1f;
            foreach (float x in new[] { c.xMin + 0.22f, c.xMax - 0.22f })
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.02f, y, z - 0.004f), new Vector3(x + 0.02f, top, c.yMin), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(c.xMin, y + 2.38f, z - 0.004f), new Vector3(c.xMax, y + 2.42f, c.yMin), 1f);

            const float x0 = 413.5f, x1 = 416.5f, y0 = 2.48f, y1 = 3.55f;
            mm.Quad(Mat.DecoFan, new Vector3(x1, y + y0, z), new Vector3(x0, y + y0, z), new Vector3(x0, y + y1, z), new Vector3(x1, y + y1, z), Vector2.zero, Vector2.one);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.03f, y + y1, z - 0.01f), new Vector3(x1 + 0.03f, y + y1 + 0.03f, c.yMin), 1f);
        }

        /// <summary>Black marble bar with a white marble top and brass foot rail, lacquer back-bar cabinet, brass pendants.</summary>
        static void BuildBar(MatMesh mm, Transform colliders, float y, float top)
        {
            mm.BoxMinMax(Mat.MarbleBlack, new Vector3(408.5f, y, 316.2f), new Vector3(421.5f, y + 1.05f, 317.1f), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(408.4f, y + 1.05f, 316.1f), new Vector3(421.6f, y + 1.1f, 317.2f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(408.5f, y + 0.12f, 316.05f), new Vector3(421.5f, y + 0.16f, 316.12f), 1f);
            mm.BoxMinMax(Mat.Lacquer, new Vector3(409f, y, 319.1f), new Vector3(421f, y + 0.95f, 319.8f), 1f);
            mm.BoxMinMax(Mat.MarbleWhite, new Vector3(408.9f, y + 0.95f, 319.05f), new Vector3(421.1f, y + 1f, 319.85f), 1f);
            foreach (var bar in PenthousePlan.BarBlocks)
                Col(colliders, new Vector3(bar.xMin, y, bar.yMin), new Vector3(bar.xMax, y + 1.1f, bar.yMax));
            for (int i = 0; i < 4; i++)
            {
                float x = 410.5f + i * 3f;
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.01f, y + 2.6f, 316.64f), new Vector3(x + 0.01f, top, 316.66f), 1f);
                mm[Mat.WarmLight].AddCylinder(new Vector3(x, y + 2.35f, 316.65f), 0.18f, 0.25f, 10, 0, 1f, 0.12f);
            }
        }

        /// <summary>Smoked mirror in a brass frame on the core's north face, facing the bar.</summary>
        static void BuildWalls(MatMesh mm, float y)
        {
            var c = PenthousePlan.Core;
            float z = c.yMax + 0.012f;
            const float x0 = 413.6f, x1 = 416.4f, y0 = 0.9f, y1 = 2.9f;
            mm.Quad(Mat.SmokedMirror, new Vector3(x0, y + y0, z), new Vector3(x1, y + y0, z), new Vector3(x1, y + y1, z), new Vector3(x0, y + y1, z), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y0 - 0.04f, c.yMax), new Vector3(x1 + 0.04f, y + y0, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y1, c.yMax), new Vector3(x1 + 0.04f, y + y1 + 0.04f, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x0 - 0.04f, y + y0, c.yMax), new Vector3(x0, y + y1, z + 0.01f), 1f);
            mm.BoxMinMax(Mat.Brass, new Vector3(x1, y + y0, c.yMax), new Vector3(x1 + 0.04f, y + y1, z + 0.01f), 1f);
        }

        /// <summary>Cove light around the edge and a coffer grid that leaves the band around the core plain.</summary>
        static void BuildCeiling(MatMesh mm, float top)
        {
            var r = L.PenthouseRect;
            const float cove = 0.45f;
            void Cove(float x0, float z0, float x1, float z1) =>
                mm.Quad(Mat.WarmLight, new Vector3(x0, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z0), new Vector3(x1, top - 0.01f, z1), new Vector3(x0, top - 0.01f, z1), 1f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMin + 0.3f + cove * 0.4f);
            Cove(r.xMin + 0.3f, r.yMax - 0.3f - cove * 0.4f, r.xMax - 0.3f, r.yMax - 0.3f);
            Cove(r.xMin + 0.3f, r.yMin + 0.3f, r.xMin + 0.3f + cove * 0.4f, r.yMax - 0.3f);
            Cove(r.xMax - 0.3f - cove * 0.4f, r.yMin + 0.3f, r.xMax - 0.3f, r.yMax - 0.3f);

            foreach (float z in new[] { 302.5f, 305f, 315f, 317.5f })
            {
                mm.BoxMinMax(Mat.Plaster, new Vector3(r.xMin + 0.8f, top - 0.2f, z - 0.11f), new Vector3(r.xMax - 0.8f, top, z + 0.11f), 1f);
                mm.BoxMinMax(Mat.Brass, new Vector3(r.xMin + 0.8f, top - 0.21f, z - 0.02f), new Vector3(r.xMax - 0.8f, top - 0.2f, z + 0.02f), 1f);
            }
            foreach (float x in new[] { 407.5f, 410f, 420f, 422.5f })
            {
                mm.BoxMinMax(Mat.Plaster, new Vector3(x - 0.11f, top - 0.2f, r.yMin + 0.8f), new Vector3(x + 0.11f, top, r.yMax - 0.8f), 1f);
                mm.BoxMinMax(Mat.Brass, new Vector3(x - 0.02f, top - 0.21f, r.yMin + 0.8f), new Vector3(x + 0.02f, top - 0.2f, r.yMax - 0.8f), 1f);
            }
        }

        static void Place(PlanItem item, MatMesh mm, Transform props, Transform colliders, float floor, float top)
        {
            var p = new Vector3(item.position.x, floor + item.position.y, item.position.z);
            switch (item.kind)
            {
                case PieceKind.Prop: HeroTowerBuilder.PlaceProp(item.prop, p, item.yaw, props); return;
                case PieceKind.Chandelier: DecoPieces.Chandelier(mm, new Vector3(p.x, top, p.z), item.size.x * 0.5f); return;
                case PieceKind.BackBar: DecoPieces.BackBar(mm, p, item.yaw, item.size.x, item.height, 5); return;
                case PieceKind.Lantern: DecoPieces.Lantern(mm, p); return;
                case PieceKind.Rug: DecoPieces.Rug(mm, item.Footprint, p.y + 0.008f); return;
                case PieceKind.Piano: DecoPieces.GrandPiano(mm, p, item.yaw); break;
                case PieceKind.FloorLamp: DecoPieces.FloorLamp(mm, p); break;
                case PieceKind.Bookcase: DecoPieces.Bookcase(mm, p, item.yaw, item.size.x, item.height, Mathf.RoundToInt(p.x * 7f + p.z)); break;
                case PieceKind.CoffeeTable: DecoPieces.CoffeeTable(mm, p, item.yaw, item.size.x, item.size.y, item.height); break;
                case PieceKind.Topiary: DecoPieces.Topiary(mm, p); break;
            }
            var f = item.Footprint;
            Col(colliders, new Vector3(f.xMin, p.y, f.yMin), new Vector3(f.xMax, p.y + item.height, f.yMax));
        }

        /// <summary>Flames and a flickering warm light over the stone fire pit in the south-east corner.</summary>
        static void BuildFire(Transform root, float floor)
        {
            var go = new GameObject("FireBowl");
            go.transform.SetParent(root, false);
            var at = PenthousePlan.FireBowl;
            go.transform.position = new Vector3(at.x, floor + at.y, at.z);
            var light = HeroTowerBuilder.PointLight(go.transform, go.transform.position + Vector3.up * 0.6f, PenthousePlan.FireLight.range, PenthousePlan.FireLight.intensity);
            light.color = new Color(1f, 0.6f, 0.3f);
            var fire = go.AddComponent<FireBowl>();
            SerializedTools.Set(fire, "flameMaterial", FireworksBuilder.GlowMaterial());
            SerializedTools.Set(fire, "fireLight", light);
            SerializedTools.Set(fire, "baseIntensity", PenthousePlan.FireLight.intensity);
        }

        /// <summary>
        /// Guests in small groups on the west terrace (facing the sunset) and two at the bar, plus a
        /// hidden spot for each gift that <see cref="PartyRoom"/> shows once the player brings it.
        /// </summary>
        static void BuildParty(Transform root, float y)
        {
            var partyGo = new GameObject("Party");
            partyGo.transform.SetParent(root, false);
            var party = partyGo.AddComponent<PartyRoom>();

            var prefabs = AssetDatabase.FindAssets("t:Prefab Guest_", new[] { GuestFolder })
                .Select(g => AssetDatabase.GUIDToAssetPath(g)).OrderBy(p => p)
                .Select(p => AssetDatabase.LoadAssetAtPath<GameObject>(p)).Where(p => p != null).ToArray();
            var guests = new List<GuestReaction>();
            if (prefabs.Length == 0) Debug.LogError($"[NYC] No party guest prefabs in {GuestFolder}");
            else
            {
                var spots = PenthousePlan.GuestSpots;
                for (int i = 0; i < spots.Length; i++)
                {
                    var (gx, gz, yaw) = spots[i];
                    var guest = (GameObject)PrefabUtility.InstantiatePrefab(prefabs[i % prefabs.Length], partyGo.transform);
                    guest.transform.SetPositionAndRotation(new Vector3(gx, y, gz), Quaternion.Euler(0f, yaw, 0f));
                    var reaction = guest.GetComponent<GuestReaction>();
                    if (reaction != null) guests.Add(reaction);
                }
            }
            party.guests = guests.ToArray();
            party.giftSpots = PenthousePlan.GiftSpots
                .Select(s => GiftSpot(s.gift, partyGo.transform, new Vector3(s.position.x, y + s.position.y, s.position.z), s.yaw)).ToArray();
        }

        const string GuestFolder = PartyGuestBuilder.Folder;

        static GameObject GiftSpot(Gift gift, Transform parent, Vector3 position, float yaw)
        {
            var prefab = GiftPropBuilder.Load(gift);
            if (prefab == null) { Debug.LogError($"[NYC] Missing gift prefab {gift}"); return null; }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            return go;
        }
    }
}
```

- [ ] **Step 4: Run the tests.** Expected: `total 177, passed 177, failed 0`.

- [ ] **Step 5: Commit the code.**

```bash
git add Assets/Game/Editor/Hero/PenthouseBuilder.cs Assets/Game/Editor/Hero/HeroTowerBuilder.cs Assets/Game/Editor/Look/DayCycleBuilder.cs
git commit -m "Build the Art Deco penthouse from the plan: zones, finishes, coffers, terrace, fire"
```

---

### Task 7: Rebuild, check, publish

**Files:** regenerated scenes, meshes, materials, `Assets/Game/Generated/Probes/PenthouseProbe.exr`; `docs/Build/*`.

- [ ] **Step 1: Rebuild the world.** `unity command editor set_auto_tick --project-path . -- --enabled true`, then `unity command script eval --project-path . --format json -- --file AgentScripts/build_world.cs --timeout 1500`. Expected: `world built in Ns`. If the connection drops and the Editor is gone (Direct3D "device lost" in `Logs/Editor.log`), reopen Unity and run it again. Then `unity command console get --project-path . --format json -- --level error` shows no `[NYC]` errors.

- [ ] **Step 2: Restore side effects.** `git status --short`, then restore by name only what is listed, for example:

```bash
git restore Assets/Game/Generated/Probes/City_Hero.exr Assets/Game/Generated/Probes/City_RowNorth.exr Assets/Game/Generated/Probes/City_RowSouth.exr Assets/Game/Generated/Probes/LobbyProbe.exr
git restore ProjectSettings/GraphicsSettings.asset ProjectSettings/ProjectAuditorSettings.asset ProjectSettings/ProjectSettings.asset ProjectSettings/QualitySettings.asset ProjectSettings/ShaderGraphSettings.asset ProjectSettings/URPProjectSettings.asset
git restore Assets/Game/Generated/Materials/Awning1.mat Assets/Game/Generated/Materials/Awning2.mat Assets/Game/Generated/Materials/Awning4.mat Assets/Game/Generated/Materials/Hair.mat Assets/Game/Generated/Materials/Tie.mat
git restore Assets/ThirdParty/PolyHaven/HDRI/belfast_sunset_puresky_2k.hdr.meta Assets/Game/Settings/PostProcess.asset Assets/Game/Settings/PostProcess.asset.meta
```

Keep `PenthouseProbe.exr`. Reimport the URP settings: `unity command script eval --project-path . --format json -- --file Builds/agent/reimport_urp.cs`.

- [ ] **Step 3: Run the tests.** Expected: `total 177, passed 177, failed 0`.

- [ ] **Step 4: Penthouse captures.** Create `Builds/agent/p1_capture.ps1`:

```powershell
param([string]$prefix)
$views = [ordered]@{
    arrival = "415,225.65,306.9,180,-6,70"
    living  = "412.3,225.6,306.6,225,-10,72"
    bar     = "412.4,225.6,313.2,20,-6,70"
    library = "416.2,225.6,307.4,50,-8,72"
    dining  = "418.2,225.6,307.0,140,-12,70"
    terrace = "404.2,225.7,298.4,60,-8,72"
}
foreach ($k in $views.Keys) {
    Set-Content Builds/agent/look_cam.txt $views[$k]
    unity command script eval --project-path . --file Builds/agent/look_cam.cs 2>$null | Out-Null
    Start-Sleep 1
    unity command capture game_view --project-path . --format json -- --camera LookCam --output-path "Screenshots/p1_${prefix}_$k.png" 2>$null | Out-Null
}
"captured $prefix"
```

Start play mode (`unity command editor.playmode start --project-path . --format json`), wait 25 s, run `Builds/agent/day_setup.cs`, then `powershell -NoProfile -File Builds\agent\p1_capture.ps1 day`; run `Builds/agent/night_setup.cs`, wait 20 s, `p1_capture.ps1 night`; stop play mode. Look at every image. Expected:
- Arrival: checker floor, chandelier glowing, black marble core with brass strips and the gold fan over the doors.
- Living: emerald sofas facing each other on the rug, lacquer table, armchairs, lamps, the south view.
- Bar: black marble bar, velvet stools, mirrored lit back bar with bottles, bouquet and bottle spots on the bar top when gifts are brought.
- Library: bookcases full of books, grand piano, leather chairs.
- Dining: table for eight under the chandelier.
- Terrace: topiaries, lanterns on the rail, daybeds, fire bowl with flames (bright at night). West rail clear.
- Art faces outward. If a picture shows its back, add 180 to that item's yaw in `PenthousePlan` (the `Art*` lines), rebuild and re-check.
- If any upholstery recolour landed on the wrong part (a velvet frame with wooden-looking cushions), set that prop's `recolor` to null in `PropLibrary`, rebuild props and the world.
- Nothing else in the city changed (compare a street capture with `Builds/agent/p0_capture.ps1 p1check` against `Screenshots/p0_after_day_street.png`).

- [ ] **Step 5: Commit the rebuilt world.**

```bash
git add Assets/Game/Generated Assets/Scenes
git restore --staged Assets/Game/Generated/Probes/City_Hero.exr Assets/Game/Generated/Probes/City_RowNorth.exr Assets/Game/Generated/Probes/City_RowSouth.exr Assets/Game/Generated/Probes/LobbyProbe.exr 2>$null
git status --short
git commit -m "Rebuild world with the Art Deco penthouse"
```

(Before committing, unstage and restore any Global Constraints side-effect file that appears.)

- [ ] **Step 6: Web build.** `unity command build run --project-path . --format json -- --target WebGL --output-path WebBuild --options '[\"CleanBuildCache\",\"DetailedBuildReport\"]' --confirm true --timeout 1500`. Poll `unity command build status --project-path . --format json` every 20 s until it reports completed, then save it: `unity command build status --project-path . --format json | Out-File -Encoding utf8 Builds/agent/build_status.json`. Expected: `"result":"Succeeded"`, `Select-String -Path Builds/agent/build_status.json -Pattern 'CoreBlit' -Quiet` is `True`, `totalSizeBytes` at most 141806847 (aim for 125000000 or less; if over, lower `webTexture` to 256 for the sofas, daybed and fire pit and rebuild).

- [ ] **Step 7: Browser check.** `python -m http.server 8765 -d WebBuild` in the background, then `python Builds/agent/web_check.py http://localhost:8765/ Builds/agent/web_check.png`. Expected: `errors: 0` and the title screen renders. Stop the server.

- [ ] **Step 8: Publish.**

```powershell
Copy-Item -Recurse -Force WebBuild/Build/* docs/Build/
if (Test-Path WebBuild/StreamingAssets) { Copy-Item -Recurse -Force WebBuild/StreamingAssets docs/ }
```

Restore build side effects by name, then:

```bash
git add docs/Build
git commit -m "Rebuild web player with the Art Deco penthouse"
```

- [ ] **Step 9: Handoff and merge.** Update `HANDOFF.md` (section 2, item 6: Phase 1 done, Phase 2 next; test count; web build size), commit, then use superpowers:finishing-a-development-branch: fast-forward `main` to `luxury-phase-1` and push `main` to `origin` (needs the user's approval).
