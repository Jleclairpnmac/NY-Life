# Luxury City, Phase 3: the streets

Spec: `docs/superpowers/specs/2026-12-04-luxury-city-design.md`, section 6. Branch `luxury-phase-3`
(from `luxury-phase-2`). Everything is code-built, so the download budget is barely touched.

## Ground rules (from the city as built)

- Sidewalks are 4.5 m wide. Measured in from the block edge: the granite curb is 0–0.35 m, street
  lamps / hydrants / trash cans stand at 0.6–0.8 m, pedestrians walk at 1.9 m and 2.6 m, building
  faces are at 4.5 m.
- **Curb strip** 0.35–1.25 m: trees, benches, bike racks, the hot-dog cart.
- **Walking lane** 1.25–3.35 m (2.1 m): always empty at ground level (canopies and umbrellas above
  2.2 m may overhang it).
- **Frontage strip** 3.35–4.5 m: topiaries, cafe tables, newsstands, never inside a doorway's
  clear box (door width + 0.3 m either side, 1.5 m deep).
- Corners: nothing within 6 m of a block corner (crosswalks, signal poles, ramps).
- At least 1 m from lamps, hydrants, trash cans, planters, flags, steam stacks; 3 m from the spawn.

## Task 1: doorways and the plaza lot

- `BuildingBuilder.FaceInputFor(plan, mass, face, shop)` (shared by `Build`) and
  `BuildingBuilder.Doorways(plan, shop)`: world-space door centre, outward normal and width of every
  street entrance and enterable shop door on the ground mass.
- `DecorPlanner.PickPlaza(candidates, heroBlock, heroCenter)`: a mid-block lot (exactly one street
  face), not in the hero block, within two blocks of it, not a shop site, lot width 14–24 m and the
  building at most 40 m tall; nearest to the Meridian wins.
- `CityBuilder` picks shops first (unchanged result), then the plaza, removes that lot before
  `ComputeNeighbors` (so neighbours build their newly exposed side walls) and keeps its rect.

## Task 2: `DecorPlanner` (pure)

Input: grid, sidewalk width, obstacles (point + radius), doorways, shop sites, plaza rect, spawn,
seed. Output: `DecorItem { kind, pos, yaw, halfSize }` (footprint as an oriented box).

- Trees every 12–15 m (seeded jitter) in the curb strip at 0.8 m; a bench beside every third
  tree; a pair of bike racks 8–10 m from one corner of each block side.
- Two newsstands in the frontage strip on blocks next to the hero block, a hot-dog cart in the curb
  strip on the Meridian's sidewalk, two cafe tables either side of the espresso bar's door.
- Topiaries flanking every shop door and the Meridian entrance; brass sconces either side of each
  shop door (wall-mounted, no footprint).
- Plaza: paving, stepped fountain in the middle, four trees, four benches, the holiday tree.
- Holiday (behind `DecorBuilder.HolidayDecor`, default on): wreaths on each shop door's side glass
  and the Meridian lobby glass, garland on the Meridian canopy.
- Any item that breaks a rule is skipped (and counted in a log line), never forced.

## Task 3: `DecorPieces` and materials

Code-built pieces: street tree (trunk, three-blob canopy, string lights, cast-iron grate) plus a
far version, bench (cast-iron ends, wood slats), bike rack, newsstand (green kiosk, magazines,
awning), hot-dog cart with umbrella, cafe table set, wall sconce, wreath, garland, stepped
fountain, holiday tree.

New materials: `Foliage`, `Conifer`, `Bark`, `CastIron`, `KioskGreen`, `FairyLight` (night only, with
the ripple), `PoolLight` (night only), `FountainWater` (glossy, scrolling with `TextureScroller`).

## Task 4: `DecorBuilder`

One merged mesh per block for near decor (LOD culled like the block props), a far tree mesh per
block, box colliders for benches, carts, newsstands and the fountain basin. Fountain: animated
water (particle jets + scrolling water material). Hooked into `WorldBuilder` after the street
furniture.

## Task 5: tests, rebuild, check, publish

`DecorPlannerTests`: nothing in roads, crosswalk corners or doorway boxes; the walking lane is clear
on every block side; same seed gives the same plan; the plaza lot is within two blocks of the
Meridian and not a shop; tree spacing 12–15 m. `DecorPiecesTests`-style triangle limits per piece.
Then rebuild, play-mode captures day/night, clean web build, budget check, publish, handoff, merge.
