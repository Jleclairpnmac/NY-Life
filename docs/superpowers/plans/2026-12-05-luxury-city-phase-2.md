# Luxury City Phase 2: Upscale Shops — Implementation Plan

> **For agentic workers:** carry this out task by task. Each task ends with tests passing and a commit
> (author `Anonymous <anonymous@example.com>`). Never commit the Editor side effects listed in
> `HANDOFF.md` section 5.

**Goal:** the eight walk-in shops become upscale versions of themselves (spec section 5): a shared
Art Deco shell, one furnishing method per shop type, a lit window display visible from the sidewalk.

**Architecture:** everything stays code-built inside `ShopBuilder` (one combined mesh per shop, so
streaming, colliders and the 30,000-triangle limit work as today). Shop furniture reuses the Phase 1
kit: `DecoPieces` (back bar, bookcase-style cabinets, chandelier, topiary) and the Art Deco materials,
plus four new flat finishes. No new downloads, so the web size barely moves.

**Tech stack:** Unity 6000.6 URP, edit-mode NUnit tests, `unity` CLI.

---

## Fixed geometry (unchanged, tests rely on it)

Local shop frame: `u` along the face (door at `u = 0`), `y` up, `w` inward from the facade.
Width 8–12 m (`hw` 4–6), depth 9–12 m, ceiling `groundHeight - 0.5` (3.7–5.5 m).

- Counter: `cu = -hw + 1.5`, `u` in `cu ± 0.35`, `w` from 2.4 to `min(depth - 2, 6)`, top at 1.05 m.
  The clerk stands at `u = -hw + 0.65`. The florist, pizzeria and bar gift sits on this counter.
- Door gap `±FacadeBuilder.DoorGap / 2` at the front; the walking lane from the door to the
  customer side of the counter stays clear.
- At most 2 real-time lights per shop (today 1); `ShopInteriorStreamer` is unchanged.

## Shared shell (every shop)

| Part | Detail |
|---|---|
| Floor | Per type: `MarbleChecker`, `MarbleWhite` or `WalnutParquet` |
| Wainscot | 1.05 m high panel on the three walls (`WalnutPanel`, `Lacquer`, `MarbleWhite` or tile) with a `Brass` trim line on top |
| Upper walls | Per type: `Plaster`, `PaintSage`, `PaintBlush`, `SubwayTile`, `WalnutPanel` |
| Ceiling | `Plaster` with a 0.18 m moulded edge (`Brass` or `WalnutPanel`) on the three walls |
| Pendants | Three brass pendants (rod plus glowing `LampShade` cone) down the centre, replacing the `WarmLight` boxes |
| Window display | A plinth on each side of the door just inside the glass (`w` 0.35–0.95), type-specific goods on top, and a `GlassShelfLight` strip along the window head so it reads from the sidewalk at night |

## Shops

| Shop | Floor / wainscot / wall | Furniture |
|---|---|---|
| Gourmet deli (Bodega) | checker / walnut / plaster | Counter becomes a glass deli case of cheese wheels and hams on a lit base; walnut shelves of jars and bottles on the right wall and behind the clerk; walnut island with bread baskets; the two drinks fridges and a chalkboard menu on the back wall |
| Pizzeria | checker / tile / tile | Tiled dome oven at the back with a glowing mouth and a flickering second light; glass pizza case on the counter; marble bistro tables with bentwood chairs; chalkboard menu |
| Apothecary (Pharmacy) | white marble / walnut / walnut | Floor-to-ceiling walnut cabinets on the right and back walls (closed lower doors, open upper shelves of glass jars with brass lids); brass rolling ladder; marble display table |
| Espresso bar (Coffee) | parquet / lacquer / plaster | Brass espresso machine and a glass pastry case on the marble counter; walnut standing bar with a brass foot rail along the right wall; marble bistro tables; menu board |
| Flower atelier | white marble / white marble / sage | Three-step flower stands of steel buckets on the right wall; hanging plants on brass chains; marble work table; topiaries at the back |
| Patisserie (Bakery) | checker / white marble / blush | Two lit cake cases (lacquer base, glass top) of layer cakes; macaron towers and glass cake stands on a back counter; smoked mirror across the back wall; crystal chandelier |
| Designer boutique | white marble / lacquer / plaster | Lit wall niches of bags and shoes on the right wall; marble plinths with bags; two full-length brass-framed mirrors; emerald velvet bench; one clothes rail |
| Deco cocktail bar | parquet / lacquer / walnut | `DecoPieces.BackBar` behind the clerk (the bottle wall, backlit); brass-and-velvet stools along the counter; wine velvet booths with lacquer tables on the right wall |

## New materials

`SubwayTile` (white glazed tile with grout, procedural), `PaintSage` and `PaintBlush` (flat paint),
`Chalkboard` (procedural dark slate with chalk lines). None glow.

## Tasks

### Task 1: build a shop without saving assets; tests for the fixed geometry

- `MatMesh.CreateObject` skips saving when the path is null; `ShopBuilder.Build` takes an optional
  mesh path (null for tests).
- New `ShopBuilderTests` build every type at the smallest (8 x 9 m, ground 4.2 m) and largest
  (12 x 12 m, ground 6 m) size and check:
  - at most 30,000 triangles and at most 2 lights;
  - the customer side of the counter is reachable from the door on a 0.2 m grid with a 0.3 m body
    radius, avoiding every solid collider;
  - the doorway lane (`|u| < 0.7`, `w` 0.15–1.6) is free of solid colliders;
  - every glowing material in the shop mesh is one of the night-glow light emitters.
- Commit.

### Task 2: new finishes

Add the four `Mat` entries with textures (`ProceduralTextures.SubwayTile`, `Chalkboard`), a test
that they are URP Lit and do not glow, commit.

### Task 3: shared shell

Rewrite `Shell` with a `Style` per shop type (floor, wainscot, wall, trim), pendants and window
displays. Tests stay green, commit.

### Task 4: per-shop furniture

Split `Furnish` into eight methods as in the table; keep the counter geometry; add the pizzeria
oven light with `FireBowl` flicker (no flames). Tests stay green, commit.

### Task 5: rebuild, check, publish

Rebuild the world, run all tests, capture every shop by day and night from inside and from the
sidewalk, fix what looks wrong, clean WebGL build (budget 141,806,847 bytes, `CoreBlit` present),
browser check, copy `Build` into `docs/`, update `HANDOFF.md`, push with approval.
