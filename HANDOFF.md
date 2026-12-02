# Handoff: NY Life (Unity WebGL NYC game)

Everything needed to pick this project up on a fresh computer with only this GitHub repo.
Last updated: 2 December 2026.

- Repo: https://github.com/Jleclairpnmac/NY-Life (branch `main`)
- Playable web build: GitHub Pages serves the `docs/` folder of `main`
  (https://jleclairpnmac.github.io/NY-Life/). Add `?fps` to the URL for a frame counter.
- Author identity for commits: **Anonymous <anonymous@example.com>**. Do not put a real name anywhere
  in the project (code, docs, commits, credits).

---

## 1. What the game is

A third-person walk around a stylised Manhattan at golden hour. You play a man in a black suit who
walks the streets, enters a hero Art Deco skyscraper ("the Meridian"), rides the elevator to a penthouse
with a terrace and views of the skyline, and can ride back down.

Controls: WASD move, mouse look, Shift run, Space jump, E interact (elevator call button and panel),
mouse wheel zoom, Esc pause (frees the cursor), left click to resume.

## 2. What has been built so far

Three design specs and their implementation plans live in `docs/superpowers/specs/` and
`docs/superpowers/plans/`. Read them for full detail.

1. **NYC Penthouse** (`2026-12-01-nyc-penthouse*.md`), done: city grid, streets, buildings, hero tower,
   lobby, working elevator, penthouse and terrace, player and camera, UI, settings, audio, quality
   tiers (Low/Medium/High), WebGL build.
2. **Living City** (`2026-12-01-living-city*.md`), done: traffic lights, a road network, car traffic,
   pedestrians, spawn ring, pigeons, street furniture, road markings, flags, ambient sound, footsteps,
   `?fps` overlay. Also fixed the "white flash" bug (NaN normals on manhole covers made bloom blow out).
3. **Better Buildings** (`2026-12-01-better-buildings*.md`), done (all 11 tasks):
   - Facade layout per building face, new styles (Art Deco, cast-iron lofts, glass towers, walk-ups).
   - Interior-mapped windows (one shader fakes a room behind every window; per-window data in UV2).
   - A detail kit: fire escapes, AC units, awnings, canopies, gates, water towers, vents, cornices.
   - Roofs with parapets, bulkheads, penthouse cores, water towers and Art Deco crowns.
   - Three LOD levels per building plus a separate Props renderer.
   - **8 enterable shops** near the Meridian (deli, pizza, pharmacy, coffee, florist, bakery, boutique,
     bar) with interiors, a clerk, their own ambient sound, and streaming on/off by distance.
   - Landmarks in the distant skyline: Empire State, Chrysler, three pencil towers, One World Trade.
   - Distant skyline drawn by one `FarFacade` shader (world-space window grid, lit windows per building)
     with five building types (brick slab, setback, glass slab, pyramid crown, spire) and blinking red
     aviation lights on towers over 150 m.
   - `LookSetup` (fog 0.0008; bloom threshold 1.1, intensity 0.6, scatter 0.65, clamp 40; three baked
     street reflection probes) and `QualityLook` on the camera. Low turns off interior windows, bloom,
     probes and shop lights; LOD bias is 0.45 / 1.0 / 1.7 for Low / Medium / High.

The web build in `docs/` matches the code as of "Rebuild web player with better buildings"
(109,454,860 bytes, 3.3 MB more than before).

Deviations from the Better Buildings plan: tower windows are flat quads in front of the wall rather than
recessed; no separate cast-iron material; no colour bands on the Empire State crown; shop bays can be as
narrow as 2.4 m; low-rise side walls get ads or brick instead of windows; signs SHOES and BANK were renamed
BOUTIQUE and BAR; no reflection probes inside shops; shop interiors are fairly simple.

**Open question:** in the headless (software-rendered) browser test, surfaces near the start have a strong
red cast. It looks like that renderer mishandling reflection probes (the lobby looked pinkish there in older
builds too), but it has not been checked on a real GPU. If you see a red tint in a normal browser, the quick
fix is to disable the `City_*` probes on WebGL (or switch the game to Low quality).

### Planned next projects (not started, no spec yet)

- Luxury interiors (penthouse and lobby upgrade).
- A more realistic player character.

Each should get its own design spec and implementation plan in `docs/superpowers/` before coding.

## 3. Setup on a fresh computer

### Install

1. **Git** (https://git-scm.com). Git LFS is not used; everything is in normal git (about 450 MB).
2. **Unity Hub** (https://unity.com/download), then install the editor version
   **6000.6.11f1** (Unity 6.6) with the **WebGL Build Support** module.
   The exact version is in `ProjectSettings/ProjectVersion.txt`. Use the same version to avoid upgrades.
3. Optional: an editor such as Cursor, VS Code or Rider for the C# code.

### Clone

```powershell
git clone https://github.com/Jleclairpnmac/NY-Life.git
cd NY-Life
git config user.name "Anonymous"
git config user.email "anonymous@example.com"
```

### Open in Unity

1. Unity Hub, then **Add**, then **Add project from disk**, then pick the cloned `NY-Life` folder.
2. Open it with 6000.6.11f1. The first import takes several minutes (Library is rebuilt and packages
   are downloaded: URP 17.6, Cinemachine 3, Input System, glTFast, Test Framework and others listed in
   `Packages/manifest.json`).
3. If asked about the new Input System or backends, choose **Yes** and let it restart.

### Play in the editor

1. Open `Assets/Scenes/Bootstrap.unity` (this scene loads `City` and `Penthouse`).
2. Press Play.

The generated scenes, meshes and materials are committed, so the game should run without rebuilding.

### Regenerate the world

All the city content is procedural and built by editor code. After changing generator code, run
the menu item **NYC > Build World** (`Assets/Game/Editor/WorldBuilder.cs`). It takes about a minute and
rewrites the scenes, meshes (`Assets/Game/Generated/`), materials, prefabs, lighting and build settings.
Commit the regenerated files together with the code (`git add -A`).

### Run the tests

**Window > General > Test Runner > EditMode**, then run everything under `NycGame.Tests`.
116 tests pass.

### Build for the web

1. **File > Build Profiles**, choose **Web** (WebGL) and switch platform if needed. The scenes are already
   set by Build World: Bootstrap, City, Penthouse.
2. Build into a folder named `WebBuild` at the project root (ignored by git). It takes about 20 minutes.
3. Copy only `WebBuild/Build`, `WebBuild/StreamingAssets` and `WebBuild/TemplateData` into `docs/`,
   replacing the old ones.
   **Do not overwrite `docs/index.html`**: it has a custom dark theme. Only touch it if the loader file
   names in `Build/` changed.
4. Commit and push. GitHub Pages republishes in a minute or two.

To test locally, serve the build folder over HTTP (opening the file directly does not work), for
example `npx http-server WebBuild` or `python -m http.server -d WebBuild`.

## 4. Project layout

| Path | What it holds |
|---|---|
| `Assets/Game/Runtime/` | Game code (player, elevator, city life, audio, UI, look, shops) |
| `Assets/Game/Editor/` | World generators: `WorldBuilder`, `City/` (planner, facades, roofs, shops, landmarks, skyline ring), `Look/` (materials, props, atlases), `Life/` (cars, people) |
| `Assets/Game/Shaders/` | Custom URP shaders (interior windows, far facade, flags and others) |
| `Assets/Game/Tests/EditMode/` | NUnit tests (`NycGame.Tests`) |
| `Assets/Game/Generated/` | Generator output (meshes, materials, prefabs). Committed. Do not hand-edit |
| `Assets/Game/Settings/` | Palette, city layout, URP quality assets (`NYC_Low/Medium/High`), post-processing |
| `Assets/Scenes/` | `Bootstrap`, `City`, `Penthouse` (generated) |
| `Assets/ThirdParty/PolyHaven/` | CC0 textures, models and HDRI (re-downloadable with `AgentScripts/download_assets.py`) |
| `AgentScripts/` | C# snippets run inside the editor for automation: build, captures, probes, play-mode checks |
| `docs/` | GitHub Pages site (web build plus `index.html`) and `superpowers/` specs and plans |

## 5. Technical notes and gotchas

- **Face convention** in `BuildingBuilder.GetFace`: face 0 = −Z, 1 = +X, 2 = +Z, 3 = −X. Seen from outside,
  the face's s axis runs to the viewer's left, so sign and mural textures need their u flipped.
- **Window data** in UV2 = (room 0–15, lit 0 off / 1 warm / 2 cool, blind 0–1, depth in m). Shops use rooms
  12–15. `PropLibrary.SaveMesh` must keep UV2 and vertex colours when it overwrites a mesh asset.
- **LOD** per building: `LOD(0.25, detail + props)`, `LOD(0.08, detail)`, `LOD(0, far)`.
- **Budget:** keep any single view under 1.5M triangles (`AgentScripts/scene_budget.cs`).
  The worst view was 1.08M.
- **Materials are cached as assets.** To regenerate one, delete its `.mat` under
  `Assets/Game/Generated/Materials` (or use `MaterialLibrary.RebuildAll`). The shop sign texture has
  `AgentScripts/regen_signs.cs`.
- **Do not force-reimport shaders** inside a capture script; textures render missing afterwards.
- A MonoBehaviour must live in a file with the same name as its class.
- Teleporting by disabling the CharacterController skips `OnTriggerExit`. `AreaTracker` therefore also
  checks `AreaZone.Contains` each frame.
- Bright single pixels at sunset are sun glints; Task 10's bloom clamp handles them.

## 6. Command-line automation (optional)

The original computer drove Unity from a terminal with the `unity` CLI and the `com.unity.pipeline`
package (already in the manifest). Run these from the project root with the editor open:

```powershell
unity recompile . --format json
unity status --until-ready
unity command test run --filter NycGame.Tests --project-path . --format json
unity command script eval --file AgentScripts/build_world.cs --timeout 1500 --project-path .
unity command script eval --file AgentScripts/capture_buildings.cs --timeout 300 --project-path .
unity command build run --target WebGL --output-path WebBuild --confirm true
```

Captures go to `Temp/Captures/`. Play-mode checks: run `open_bootstrap.cs`, then
`unity command editor.playmode start --project-path .`, wait about 25 s, then run `play_1_boot.cs`,
`play_shop_walk.cs`, `play_life_check.cs` and so on.

A headless browser check (`webcheck/check.js`, Node + Edge) lived outside the repo on the original
computer and is not needed. Opening the site in a normal browser is enough.

## 7. Resuming with an AI assistant

Point it at this file and the specs and plans in `docs/superpowers/`. The next projects are luxury
interiors and a realistic character, each needing a spec and plan first. Ask it to keep the anonymous
identity, keep `docs/index.html`, and push to `main` when done.
