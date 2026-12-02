# Better Buildings — Design

Date: 2026-12-01
Status: Approved in brainstorming, awaiting spec review

## Goal

Make the city look like New York up close and from the penthouse: detailed street-level facades, windows with
rooms behind them, recognisable landmarks on the skyline, a varied distant city, and warmer, glowing sunset
lighting — while Low quality stays playable on phones.

This is the second of four "make it fancier" projects (Living City is done). Luxury interiors and a realistic
character get their own specs later. The empty penthouse seen in the review captures belongs to the interiors
project and is out of scope here.

## Decisions

| Topic | Decision |
|---|---|
| Focus | Street-level detail, landmarks, distant skyline, lighting and atmosphere (plus fixing broken-looking parts) |
| Landmarks | Empire State, Chrysler, Billionaires' Row pencil towers, One World Trade Center (lookalikes) |
| Performance | Looks great on a laptop at Medium/High; Low strips extras so phones still run |
| Approach | Hybrid: richer procedural generator, shared detail kit, interior-mapping window shader, dedicated landmark builders, quality-scaled lighting |

## Existing context

- `CityBuilder` builds 5×5 blocks of 130 × 100 m. Each block's lots get a `BuildingPlan` from
  `BuildingBuilder.Plan` (styles Brownstone, Walkup, StoneTower, ConcreteTower, GlassTower), and all buildings
  in a block are merged into one `Detail` mesh plus one `Far` box mesh under a two-level `LODGroup` (detail
  above 25 % screen height).
- `BuildingBuilder` (≈ 400 lines) mixes planning, facade geometry and roofs. Windows are flat quads using three
  materials (`Window`, `WindowLitWarm`, `WindowLitCool`). Storefronts are one flat `Storefront` quad per bay.
- `ComputeNeighbors` only hides a side face when one neighbour covers 90 % of it, so partially exposed side walls
  above lower neighbours stay blank brick. Water towers can float when the roof bulkhead overlaps them.
- `SkylineRing` fills 4 rings of blocks outside the playable area with textured boxes plus two rough landmark
  silhouettes (`DecoLandmark`, `SpireLandmark`). No colliders.
- Lighting: fixed sunset sun (elevation 7.5°), exponential fog 0.0006, camera far plane 3000 m. The global volume
  (`PostProcess.asset`) already has Bloom, Tonemapping, ColorAdjustments, WhiteBalance and Vignette.
- Quality: three URP assets `NYC_Low/Medium/High`; `GameServices` sets the level (Low = 0, Medium = 1, High = 2).
- Avenues run along Z; the player spawns at (415, 0.15, 262) facing +Z towards the Meridian at (415, 310).
  +Z is treated as north.

## Architecture

Everything is still generated in the editor by `WorldBuilder`. Pure layout logic is separated from mesh output
so it can be unit tested in EditMode.

### Units

| Unit | Responsibility | Depends on |
|---|---|---|
| `BuildingPlanner` | Style, floors, setback masses, materials per lot (today's `Plan`, plus ArtDecoTower and CastIronLoft styles) | `CityGrid` rects |
| `FacadeLayout` (pure) | For one face: window rects grouped in pairs/triples, shop bays, entrance, sign band, fire-escape bays, AC units, exposed side-wall spans | plan + face |
| `FacadeBuilder` | Turns a `FacadeLayout` into walls, recessed windows, surrounds, cornices, bands | `MatMesh`, `FacadeLayout` |
| `RoofBuilder` | Parapets, bulkheads, water towers, vents; guarantees props sit on the roof and do not overlap | `MatMesh` |
| `DetailKit` | Builds each kit mesh once (fire-escape section, AC unit, awning, canopy, roll-down gate, water tower, vent) and appends transformed copies | `MatMesh` |
| `InteriorWindow.shader` | One window material with fake interiors (interior mapping) and a flat fallback | generated interior atlas |
| `InteriorAtlas` / `SignAtlas` | Generated textures: room interiors (apartment, office, shop) and made-up shop-name signs | `ProceduralTextures` |
| `LandmarkBuilder` | Empire State, Chrysler, pencil towers, One World Trade; placed by `SkylineRing` | `MatMesh` |
| `SkylineRing` | Distant blocks from tower archetypes, landmark placement, aviation lights | `LandmarkBuilder` |
| `FarFacade.shader` | Far-tower facade with hashed lit windows (no visible repetition) and blinking aviation-light support | — |
| `LookSetup` (editor) + `QualityLook` (runtime) | Reflection probes, fog, bloom tuning; toggles expensive features per quality level | quality settings |

`BuildingBuilder` is split into `BuildingPlanner`, `FacadeLayout`, `FacadeBuilder` and `RoofBuilder`; its public
entry points used by `CityBuilder` keep working.

## Street-level facades

- **Window grouping:** bays are grouped in singles, pairs or triples per building, with wider piers between
  groups. Stone surrounds and sills on masonry styles; lintels on brownstones.
- **Cornices and bands:** low-rise buildings get a projecting cornice with brackets at the roofline and a band
  above the shops. Stone towers get bands at setbacks.
- **New styles:**
  - ArtDecoTower: setbacks every 8–12 floors, vertical piers, a stepped crown.
  - CastIronLoft: 5–7 floors, tall windows (3.6 m floors), column-and-lintel grid, cornice.
- **Fire escapes:** on street faces of Walkup and CastIronLoft buildings, stacked from floor 2 to the top over a
  2-bay span. Platforms, railings and zig-zag stairs come from the detail kit.
- **AC units:** in about 12 % of residential windows on floors 2+.
- **Shops:** every street-facing ground bay is a shop with an awning (fabric colour from a palette) or a sign
  board from the sign atlas. The display window uses the shop interiors from the interior shader. About 15 % of
  bays have the roll-down gate partly down.
- **Entrances:** one per street face of each residential or tower building, with a canopy over a lit door.
- **Exposed side walls:** for every non-street face, `FacadeLayout` computes the spans not hidden by touching
  neighbours (per neighbour, not only the 90 % rule). Exposed spans taller than 3 m get lot-line windows (towers)
  or a faded painted ad (low-rise, about 30 %), otherwise brick with bands.
- **Roof fixes:** water towers, bulkheads and vents are placed in free roof cells so nothing overlaps or floats.

## Windows (interior mapping)

- One material `NycGame/InteriorWindow` replaces `Window`, `WindowLitWarm`, `WindowLitCool` and `Storefront`.
- Each window quad carries per-window data in UV2: room index (16 variants), lit (0/1, warm or cool tint), blind
  height (0–1) and room depth. `FacadeLayout` picks these with the building's seeded RNG.
- The shader ray-casts into a virtual box room behind the glass (back wall, floor, ceiling, side walls) sampling
  a 4×4 interior atlas, adds a furniture silhouette layer, the blind, and glass reflection of the sky.
- Shop bays use 4 shop-interior variants (shelves, counter, deli case, clothing rack) with deeper rooms.
- Lit windows add emission that blooms at sunset. About 17 % of tower windows and 20 % of low-rise windows are lit.
- Fallback: keyword `_INTERIOR_OFF` (Low quality, or when the shader is unsupported) shows flat glass tinted by
  the lit flag, matching today's look.

## Landmarks

Real silhouettes, proportions near real heights, built with medium detail because they are seen from 400 m+.

| Landmark | Placement (block coords relative to the grid) | Height | Signature details |
|---|---|---|---|
| Empire State | 2 blocks south of the grid, on the hero avenue line, so it shows down the avenue | 381 m roof, 443 m tip | Limestone setbacks, vertical piers, lit top tiers (warm white with coloured floodlight), mast |
| Chrysler | Second ring east of the grid, near the hero block's Z | 319 m | Terraced stainless arches with triangular lit windows, needle spire, eagle corners as simple wedges |
| Pencil towers | 3 slim towers in the second and third rings north of the grid | 426–472 m | 15–20 m wide, glass or stone bands, open mechanical gaps |
| One World Trade | 2.4 km south, outside the rings | 417 m roof, 541 m spire | Square base, tapering chamfered glass, lit spire |

All landmarks get night lighting through emissive materials (no real lights). They are placed so they never
overlap the playable grid or block the Meridian's view from the penthouse terrace.

## Distant skyline

- `SkylineRing` keeps 4 rings but builds each lot from an archetype: brick slab, setback tower, glass slab,
  crowned tower, spire tower. Mix weighted towards mid-rise near the grid and taller further out.
- `FarFacade.shader` draws window grids from world position, with a per-building hash deciding lit windows, so no
  two buildings share a pattern. Facade colour comes from vertex colour, so the whole ring stays a few materials.
- Towers over 150 m get a red aviation light that blinks (shader time, about 1 Hz) on the roof corners.

## Lighting and atmosphere

- Bloom retuned so lit windows, signs, landmark crowns and aviation lights glow without washing out the sky.
- Fog becomes warmer and denser near the ground: exponential density raised slightly and coloured from the
  sunset horizon; the skybox horizon blends into it.
- Reflection probes are baked at world-build time and store what the glass reflects:
  - Medium: one probe over the hero block.
  - High: one per block row near the player.
  - Low: no probes; glass reflects the skybox only.
- `QualityLook` (runtime, on the camera) applies the per-quality toggles when `GameSettings` changes.

## Quality tiers and budgets

| Feature | Low | Medium | High |
|---|---|---|---|
| Interior-mapped windows | Flat | On | On |
| Detail kit range | ≈ 40 m | ≈ 90 m | ≈ 150 m |
| Reflection probes | Skybox only | 1 | Several |
| Bloom | Off | On | On |
| Haze, landmarks, skyline | On | On | On |

- The detail kit for each block lives in a separate `Props` renderer in the block's LODGroup with an earlier
  cutoff, so its distance follows the quality level's LOD bias.
- Budgets: visible triangles at most 600k (Low) and 1.5M (High); at most 100 extra draw calls at Medium; at most
  6 MB extra download; world rebuild time increases by at most 2 minutes.

## Error handling

- If `FacadeLayout` cannot fit an element (narrow lot, short floor), it drops that element instead of
  overlapping.
- If the interior shader fails to compile on a device, the fallback subshader renders flat glass.
- Landmark placement asserts at build time that each footprint is outside the playable grid and inside the far
  plane.

## Testing

- EditMode tests:
  - `FacadeLayout`: windows, shop bays, signs, fire escapes and AC units stay inside the face and never overlap;
    every exposed side span taller than 3 m gets detail.
  - Planner and layout are deterministic for a seed.
  - Window UV2 data stays in range.
  - Landmark footprints sit outside the grid, heights match the table, and every landmark is at least 450 m
    from the Meridian so none crowds the terrace view.
- Before/after Unity captures from the same views used in the review (street, corner, avenue looking up, skyline
  from the terrace), plus scene triangle and draw-call counts checked against the budgets.
- Play-mode check for errors, then WebGL build, commit and push. Real GPU frame rate is reported by the user with
  `?fps`, since headless browsers only have software rendering.

## Out of scope

- Penthouse, lobby and other interiors (next project).
- Enterable buildings or shops.
- Day/night cycle; the scene stays at sunset.
- Rivers, bridges and the Statue of Liberty.
