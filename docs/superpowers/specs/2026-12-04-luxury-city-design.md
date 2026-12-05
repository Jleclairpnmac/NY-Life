# Luxury City: Design Spec

**Date:** 2026-12-04
**Status:** Approved, not yet built
**Builds on:** `2026-12-01-nyc-penthouse-design.md`, `2026-12-01-better-buildings-design.md`,
`2026-12-01-living-city-design.md`
**Goal:** the city stops looking bare. The penthouse becomes an Art Deco apartment worth the ride,
the eight walk-in shops become upscale versions of themselves, and the streets around the Meridian
get trees, sidewalk life, a fountain plaza and winter holiday touches. Two night-lighting bugs are
fixed first.

## 1. Decisions

| Question | Decision |
|---|---|
| Scope | One spec, built in four phases, each published on its own |
| Source of detail | Richer code-built rooms plus free CC0 models (Poly Haven, Kenney, Quaternius) for hero pieces |
| Style | Art Deco glamour: black and white marble, brass and gold, velvet, geometric patterns |
| Penthouse | Same 20 m x 20 m footprint, split into zones; dressed-up terrace |
| Shops | Keep all eight types, each an upscale version |
| Streets | Trees, sidewalk life, storefront dressing, an Art Deco plaza, holiday decor |
| Download budget | At most 30 MB more than today (web data about 47.6 MB, wasm about 9.5 MB) |
| Out of scope | Lobby redesign, new walk-in rooms, interactive furniture, new shop gameplay |

Phases: **0** night-lighting fixes and the shared Art Deco kit, **1** penthouse, **2** shops,
**3** streets. Each phase ends with a web build that is published and pushed.

## 2. Phase 0: night-lighting fixes

### 2.1 Emission never switched on

`MaterialLibrary.Finish` calls URP's `BaseShaderGUI.SetMaterialKeywords`. A new material's
`globalIlluminationFlags` is `EmissiveIsBlack`, which URP's fix-up leaves alone, so `_EMISSION` is
never enabled even when `_EmissionColor` is set. Every generated Lit material with a glow colour
(`FarStone`, `FarGrey`, `FarGlass`, `CurtainBlue`, `CurtainBronze`, `FarBrick`, `WarmLight`,
`CrownLight`, `SpireLight`, `SignBoard`, `LampGlow` and the rest) renders without emission. Visible
result: the Empire State Building is completely dark at night (no windows, no crown), and crown
bands and lit signs never glow.

- `Finish` sets `globalIlluminationFlags = None` and enables `_EMISSION` when `_EmissionColor` is
  not black (or an `_EmissionMap` is set), before calling `SetMaterialKeywords`.
- All generated materials are rebuilt once (`MaterialLibrary.RebuildAll`) and committed.
- `EmissionBands` copies the source material, so band copies inherit the keyword; no change there.
- Daytime must look the same as today, apart from emission that was always meant to show (signs,
  crown bands). Before/after golden-hour screenshots from the street and terrace are compared; any
  material that becomes visibly brighter by day gets its emission colour checked against its
  intent.

### 2.2 Floodlit Empire State crown

The real building's crown is floodlit at night. The limestone crown tiers (`Limestone`, above
320 m) get a new material `LimestoneFlood`: same albedo, a soft warm emission (about 0.6 of
`CrownLight`) and listed in `DayCycleBuilder.LightEmitters`, so it follows the ignition ripple and is
dark by day. The thin `CrownLight` bands stay on top of it.

### 2.3 Glowing pyramid roofs

`SkylineRing.Pyramid` uses `StainlessCrown` (metallic 0.9, smoothness 0.75). At night these caps
reflect as bright blue-white triangles; with a matte material the glow disappears (checked in play
mode). A new material `FarCrown` replaces it in `SkylineRing` only: per building, one of dark slate
(about 0.18 grey) or weathered copper green (about 0.32, 0.45, 0.4), metallic 0, smoothness 0.3,
chosen by the building hash. The Chrysler Building keeps `StainlessCrown`.

### 2.4 Pencil towers that look stacked

`LandmarkBuilder.Pencil` builds each of the three supertall pencil towers (PencilA 472 m glass,
PencilB 435 m stone, PencilC 426 m glass) as separate 56 m boxes, each with its own roof cap,
separated by 4 m recessed steel gaps. From the city each tower reads as about eight buildings
stacked on top of each other.

- The shaft becomes one continuous mass, so the facade and its window grid run unbroken from
  street to crown, with no roof faces part-way up.
- Mechanical floors become thin flush bands (about 1.5 m tall, dark `Steel`, set back at most
  0.3 m, no roof caps) at irregular realistic spacing, roughly every 12 to 16 storeys, never
  more than five per tower.
- Each tower gets its own real-world-inspired silhouette so they stop looking like copies:
  - **PencilA** (like Central Park Tower): glass shaft with one slim cantilevered step about a
    third of the way up and a short open crown.
  - **PencilB** (like 111 West 57th): stone shaft whose south face steps back in a series of thin
    feathered setbacks over the top quarter, ending in a slender point.
  - **PencilC** (like 432 Park Avenue): a pure square grid with the open mechanical bands as its
    only articulation and a flat top.
- Their crowns keep a soft `CrownLight` glow at night (works once 2.1 is fixed) plus the existing
  aviation lights.
- A test checks that no pencil tower has an upward-facing face below 85% of its height except on
  the deliberate setbacks.

## 3. The shared Art Deco kit

### 3.1 Materials

New `Mat` entries in `MaterialLibrary`, Poly Haven textures where a CC0 set exists, otherwise
procedural textures from `ProceduralTextures`:

| Mat | Look |
|---|---|
| `MarbleBlack` | Black marble with faint white veins, smoothness 0.85 |
| `MarbleWhite` | White marble with grey veins, smoothness 0.8 |
| `MarbleChecker` | 60 cm black-and-white checkerboard of the two marbles |
| `Brass` | Polished brass, metallic 1, smoothness 0.8 |
| `Lacquer` | Black lacquer, smoothness 0.9 |
| `VelvetEmerald`, `VelvetWine` | Velvet, low smoothness, slight sheen via albedo |
| `SmokedMirror` | Dark grey mirror, metallic 1, smoothness 0.95 |
| `WalnutPanel` | Walnut panelling, vertical boards with a moulding line |
| `DecoFan` | Gold Art Deco fan pattern on black, for feature panels |
| `GlassShelfLight` | Emissive warm glass for lit shelves (light emitter) |

Existing `Marble`, `MarbleDark`, `Gold`, `Bronze`, `Leather` and `Parquet` stay and are reused.

### 3.2 Models

About 20 to 30 CC0 models under `Assets/ThirdParty/<Source>/Models/<name>/`, imported exactly like
today's Poly Haven furniture and exposed through `PropLibrary` as new `Prop` values so builders place
them with `HeroTowerBuilder.PlaceProp`-style calls. Target list (final picks depend on what is
available under CC0; a missing piece gets a code-built stand-in):

- Penthouse: crystal chandelier, velvet armchair, grand piano, bookcase, dining table, dining
  chair, floor lamp, table lamp, framed art (3 variants), wall mirror, daybed, fire bowl, lantern,
  topiary.
- Shops: deli case, espresso machine, bentwood chair, cake stand, flower bucket, plinth.
- Streets: street tree (with a lower-detail far version), bench, bike rack, newsstand, hot-dog cart,
  cafe table and chair, fountain parts if not code-built, wreath.

Import rules: textures at most 1024 px (512 px for small props), meshes at most about 10k triangles
for hero pieces and 3k for repeated street props, materials remapped to URP Lit by the existing
import code.

### 3.3 Budget

A script reads the WebGL build report after each build: `totalSizeBytes` must stay at or below
the pre-project baseline of 110,349,567 bytes (build of 2026-12-04, commit 16b7c93) plus 30 MB,
i.e. 141,806,847 bytes. Over budget fails the phase.

## 4. Phase 1: the penthouse

Footprint, ceiling height, elevator, zones and story spots stay: the elevator door faces south at
z 308.2, the party guests and the player's sunset spot are on the west terrace, the bouquet and
bottle sit on the bar, the pizza on the sunset-lounge table. `PenthouseBuilder` is reorganised
into one method per zone so each stays readable.

| Zone | Contents |
|---|---|
| Arrival (centre) | Core clad in `MarbleBlack` with `Brass` inlay strips, `DecoFan` panel over the doors, `MarbleChecker` entry floor, crystal chandelier |
| South: grand living room | Two emerald velvet sofas, pair of armchairs, large patterned rug, black lacquer coffee table, brass floor lamps, facing the south glass |
| West: sunset lounge | Wine velvet sofa and table facing the sunset (pizza spot unchanged) |
| North: Deco bar | Same footprint: `MarbleBlack` bar, brass foot rail, the five stools in velvet, mirrored back bar with `GlassShelfLight` shelves of bottles |
| East: library and piano | Walnut bookcases on the east wall, black grand piano, two leather club chairs, reading lamp |
| South-east: dining | Table for eight under a second chandelier |

Finishes: walnut parquet outside the entry, `WalnutPanel` on solid walls with framed art and one
`SmokedMirror` panel, a coffered ceiling grid around the existing cove light.

Terrace: topiaries in planters, brass lanterns on the rail posts, two daybeds on the east side, a
stone fire bowl in the south-east corner (small flame particles and a flickering point light at
night). The west rail stays clear.

Lighting: at most 8 real-time point lights (today 4). Chandeliers, lanterns and lit shelves are
emissive light emitters, so they follow the ripple. The penthouse reflection probe is re-baked.

## 5. Phase 2: the shops

Every shop keeps its site, size, clerk, door, zone, ambience and (florist, pizzeria, bar) gift
counter geometry. `ShopBuilder.Furnish` splits into one method per shop type.

Shared upgrades: marble or checkerboard floor, dark wood or lacquer wainscot with a brass trim
line, moulded ceiling edge, brass pendants replacing the ceiling light boxes, and a lit window
display just inside the glass, visible from the sidewalk.

| Shop | Character |
|---|---|
| Gourmet deli (Bodega) | Glass deli case with cheeses and meats, wooden shelves of jars and bottles, chalkboard menu, marble counter |
| Wood-fired pizzeria | Tiled dome oven with a glowing, flickering mouth, white tile walls, marble tables, bentwood chairs |
| Apothecary (Pharmacy) | Floor-to-ceiling dark wood cabinets, brass rolling ladder, rows of glass jars, marble counter |
| Espresso bar (Coffee) | Brass espresso machine, standing bar along the window, pastry case, menu board |
| Flower atelier (Flowers) | Tiered flower buckets, hanging plants, marble work table, green walls |
| Patisserie (Bakery) | Lit cake cases, macaron towers, glass cake stands, mirrored back wall |
| Designer boutique | Lit wall niches with bags and shoes, plinths, full-length brass mirrors, velvet bench |
| Deco cocktail bar (Bar) | Dark lacquer, the existing bottle wall backlit, velvet booths, brass pendants |

Limits: at most 30,000 triangles (existing check) and at most 2 real-time lights per shop. Shop
streaming by distance is unchanged.

## 6. Phase 3: the streets

A new pure planner, `DecorPlanner`, decides positions from the road network, building plans, shop
sites and existing furniture; a new `DecorBuilder` turns the plan into objects. Placement is
deterministic for a seed and limited to the playable blocks.

Rules for every item: not in a doorway or shop entrance (1.5 m clear in front), not on a crosswalk
or road, at least 1 m from hydrants, lamps, signals and steam stacks, and a clear walking lane of at
least 2 m along every sidewalk.

| Group | Contents |
|---|---|
| Trees | One every 12 to 15 m along sidewalks, cast-iron tree-pit grates, lower-detail far version; warm string lights in the canopy that switch on with the ripple |
| Sidewalk life | Benches beside some trees, bike racks near corners, two newsstands, a hot-dog cart with umbrella, cafe tables outside the espresso bar |
| Storefronts | Awnings with brass sconces over each walk-in shop, topiaries flanking shop doors and the Meridian entrance, window boxes with flowers on lower floors of brick facades (`FacadeBuilder`) |
| Plaza | A small Art Deco plaza replacing one low building lot within two blocks of the Meridian: stepped fountain with animated water (particles plus a scrolling water material), underwater lights at night, benches, trees. The plan picks the lot after reading `CityPlanner` output and must not cut the walk from the Meridian to the gift shops |
| Holiday | Wreaths on shop doors and the Meridian entrance, a lit garland on the Meridian canopy, a large lit tree in the plaza, all behind one `HolidayDecor` switch in the world builder (on by default) |

Performance: repeated pieces use GPU instancing on shared materials; trees switch to the far
version by `LODGroup`; benches, carts, newsstands and the fountain basin get box colliders, small
items do not. Pedestrian paths (`Life`) keep working: the walking lane rule is what guarantees it,
and the play-mode check watches pedestrians on decorated blocks.

## 7. Testing

Edit-mode tests (added to the existing suite):

- **Emission guard:** every generated Lit material with a non-black `_EmissionColor` has
  `_EMISSION` enabled and `globalIlluminationFlags` not `EmissiveIsBlack`.
- **Ring roofs:** `SkylineRing` pyramids never use `StainlessCrown`.
- **Penthouse story spots:** gift spots, guest spots and the terrace spot are unchanged; no solid
  collider blocks a straight walk from the elevator door to the bar and to the west terrace.
- **Shop limits:** triangle count and light count per shop type; gift counters reachable from the
  door.
- **Decor planner:** nothing in doorways, crosswalks or roads; the 2 m lane is always clear; same
  seed gives the same plan; the plaza lot is within two blocks of the Meridian.
- **Budget:** build report size within 30 MB of the baseline (run after each web build).

Per phase: rebuild the world, run all tests, take day and night play-mode captures of the changed
areas and compare them with the previous look (nothing else gets brighter or darker), check the
console, make a clean WebGL build (`CleanBuildCache`, report lists `CoreBlit`), load it in a
browser, copy `Build` and `StreamingAssets` into `docs/` (never `index.html` or `TemplateData`),
commit as Anonymous and push.

## 8. Error handling

If a CC0 model is missing, fails to import or exceeds its triangle or texture limit, the builder
logs `[NYC]` errors and places a simple code-built stand-in, so the world still builds and the
test run shows the problem. The planner logs and skips any item it cannot place legally rather than
forcing it.
