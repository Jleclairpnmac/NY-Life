# NYC Penthouse Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Build the free-roam third-person NYC sunset game from `docs/superpowers/specs/2026-12-01-nyc-penthouse-design.md`, playable in the Editor and as a WebGL build.

**Architecture:** Pure C# logic (city grid math, elevator state machine, settings) lives in a runtime assembly with EditMode tests. An Editor-only generator builds the `City` and `Penthouse` scenes from Poly Haven CC0 textures and models into saved scene objects. Runtime MonoBehaviours wrap the logic for the player, camera, elevator, UI and audio.

**Tech Stack:** Unity 6000.6.11f1, URP 17.6, Input System 1.20, Cinemachine 3.1, uGUI + TextMeshPro, Unity Test Framework 1.8, Unity CLI + Pipeline package for Editor automation.

## Global Constraints

- Walkable city: 5 × 5 blocks, ≈ 750 m square, hero skyscraper on the center block.
- Hero skyscraper ≈ 60 floors (≈ 250 m), Art Deco stone-and-glass; lobby + penthouse only interiors.
- Elevator ride ≈ 8 s, lobby ↔ penthouse, E to call and select; never strands the player.
- Controls: WASD move, mouse look, Shift run, Space jump, E interact, wheel zoom 2–6 m, Esc pause.
- Walk ≈ 1.4 m/s, run ≈ 5 m/s. Camera: right-shoulder third person, 3.5 m default, collision-aware.
- Golden-hour sunset; Poly Haven `belfast_sunset_puresky` HDRI; bloom, tonemapping, vignette.
- Only CC0 or game-permitted assets; every third-party asset listed in `Assets/Credits/CREDITS.md`.
- Scenes: `Bootstrap` (index 0), `City` (1), `Penthouse` (2, additive during the ride).
- WebGL target: 60 fps typical laptop, ≥ 30 fps weak machines; quality Low/Medium/High, web default Medium.
- Git author is "Anonymous"; nothing is pushed to any remote.

## File Structure

| Path | Responsibility |
|---|---|
| `Assets/Game/Runtime/NycGame.Runtime.asmdef` | Runtime assembly |
| `Assets/Game/Runtime/City/CityLayout.cs` | ScriptableObject: grid size, block/street sizes, seed, hero block |
| `Assets/Game/Runtime/City/CityGrid.cs` | Pure math: block rects, street rects, lot subdivision |
| `Assets/Game/Runtime/Elevator/ElevatorStateMachine.cs` | Pure elevator logic |
| `Assets/Game/Runtime/Elevator/Elevator.cs` | MonoBehaviour: doors, car motion, scene load, floor display |
| `Assets/Game/Runtime/Elevator/ElevatorButton.cs` | Interactable call/panel button |
| `Assets/Game/Runtime/Interaction/IInteractable.cs`, `Interactor.cs` | Proximity interaction and prompt |
| `Assets/Game/Runtime/Player/GameInput.cs` | Input actions built in code (keyboard/mouse now, touch later) |
| `Assets/Game/Runtime/Player/PlayerController.cs` | CharacterController movement, look target, ride lock |
| `Assets/Game/Runtime/Player/SuitedManAnimator.cs` | Procedural walk/run/idle animation of the placeholder rig |
| `Assets/Game/Runtime/Player/CameraZoom.cs` | Wheel zoom and indoor/terrace distance on Cinemachine Third Person Follow |
| `Assets/Game/Runtime/Settings/GameSettings.cs` | Settings model, clamping, `ISettingsStore`, PlayerPrefs store |
| `Assets/Game/Runtime/UI/GameUI.cs` | Runtime-built HUD (prompt, floor counter, messages) and pause menu |
| `Assets/Game/Runtime/UI/Bootstrapper.cs` | Loading screen, loads `City` |
| `Assets/Game/Runtime/Audio/ProceduralAudio.cs`, `AmbientAudio.cs`, `AudioZone.cs` | Generated ambience clips and zone crossfade |
| `Assets/Game/Runtime/Look/Palette.cs` | ScriptableObject: key colors |
| `Assets/Game/Editor/NycGame.Editor.asmdef` | Editor assembly |
| `Assets/Game/Editor/MeshBuilder.cs` | Box/quad mesh building with world-scale UVs |
| `Assets/Game/Editor/MaterialLibrary.cs` | Creates URP materials from Poly Haven textures and generated textures |
| `Assets/Game/Editor/BuildingStyle.cs`, `BlockBuilder.cs`, `StreetBuilder.cs`, `SkylineRing.cs` | City generation units |
| `Assets/Game/Editor/HeroTowerBuilder.cs` | Hero tower exterior, lobby, elevator shaft and car |
| `Assets/Game/Editor/PenthouseBuilder.cs` | Penthouse interior and terrace scene content |
| `Assets/Game/Editor/SuitedManBuilder.cs` | Placeholder suited character rig |
| `Assets/Game/Editor/WorldBuilder.cs` | Menu `NYC/Build World`: lighting, sky, post, scenes, build settings |
| `Assets/Game/Tests/EditMode/*` | EditMode tests for the pure logic and MeshBuilder |

## Tasks

### Task 1: Assemblies, CityLayout and CityGrid (TDD)

**Files:** asmdefs; `CityLayout.cs`; `CityGrid.cs`; `Tests/EditMode/CityGridTests.cs`.

**Interfaces — Produces:**
- `CityGrid(int blocksX, int blocksZ, float blockX, float blockZ, float avenueWidth, float streetWidth)`
- `Vector2 TotalSize`, `Rect BlockRect(int ix, int iz)`, `Vector2Int HeroBlock`, `IEnumerable<Rect> StreetRects()`
- `static List<Rect> SubdivideBlock(Rect inner, System.Random rng, float minLot, float maxLot)` — two rows of lots along X, gapless.

- [ ] Write failing tests: total size = blocks·size + (blocks+1)·street; block (0,0) starts after the first street; hero = center; subdivided lots cover the inner rect with no gaps or overlaps and respect min/max width.
- [ ] Run `unity command test run --mode editor --filter NycGame.Tests.CityGridTests` → FAIL (types missing).
- [ ] Implement `CityGrid` and `CityLayout`.
- [ ] Re-run → PASS. Commit `feat: city grid math`.

### Task 2: Elevator state machine (TDD)

**Interfaces — Produces:** `ElevatorStateMachine(float doorSeconds, float travelSeconds)`; `State` (`Idle`, `Opening`, `Open`, `Closing`, `AwaitingDestination`, `Moving`); `int CurrentFloor`, `int TargetFloor`, `float DoorOpen01`, `float Travel01`; `Call(int floor)`, `SelectOther()`, `NotifyDestinationReady(bool ok)`, `Tick(float dt)`; events `DestinationRequested(int)`, `Arrived(int)`, `DepartureFailed()`.

- [ ] Tests: call on current floor opens; select other closes → requests destination → moves only after ready → arrives and opens; failure reopens on origin and raises `DepartureFailed`; call from other floor travels empty then opens; input ignored while moving.
- [ ] Run → FAIL; implement; run → PASS. Commit `feat: elevator state machine`.

### Task 3: Settings model (TDD)

**Interfaces — Produces:** `GameSettings(ISettingsStore)`; properties `MouseSensitivity` (0.1–5, default 1), `InvertY` (false), `Volume` (0–1, default 0.8), `Quality` (0–2, default 1); `Save()`; event `Changed`; `PlayerPrefsSettingsStore`, `MemorySettingsStore`.

- [ ] Tests: defaults, clamping, round trip through `MemorySettingsStore`.
- [ ] FAIL → implement → PASS. Commit `feat: settings model`.

### Task 4: MeshBuilder (TDD)

**Interfaces — Produces:** `MeshBuilder.AddBox(Vector3 center, Vector3 size, int submesh, float uvScale)`, `AddQuad(Vector3 a, b, c, d, int submesh, float uvScale)`, `Mesh Build(string name)`.

- [ ] Tests: one box → 24 vertices, 36 indices; UVs scale with world size / uvScale; submeshes kept separate.
- [ ] FAIL → implement → PASS. Commit `feat: mesh builder`.

### Task 5: Materials, sky, lighting and post-processing

**Files:** `MaterialLibrary.cs`, `Palette.cs`, `WorldBuilder.cs` (lighting part).

- [ ] Import settings: HDRI as cube texture; normal maps flagged; max texture size 2048 (web override 1024).
- [ ] URP Lit materials per Poly Haven texture set; generated textures: glass curtain wall, far facade (lit windows), window glass, emissive window glow.
- [ ] Sun: directional, elevation ≈ 7°, aligned with cross streets, warm color; skybox from HDRI; exponential haze; Global Volume with ACES tonemapping, bloom 0.8 @ 0.9, warm color adjustments, vignette 0.25; camera post-processing on.
- [ ] Verify by eval: no `Default-Material` in scene, skybox is the HDRI material, volume profile has the overrides. Commit.

### Task 6: City generation

**Files:** `BuildingStyle.cs`, `BlockBuilder.cs`, `StreetBuilder.cs`, `SkylineRing.cs`, `WorldBuilder.cs`.

- [ ] Styles: Brownstone (4–6 fl, 3.2 m, red brick, cornice), Walk-up (5–8 fl, brick wall 02, water tower), Stone tower (15–30 fl, sandstone/concrete facade, setbacks), Glass tower (20–40 fl, curtain wall). Avenue lots favour taller styles.
- [ ] Buildings: combined mesh per building (wall, inset windows, lit windows, trim submeshes), box collider per mass, LODGroup with far-facade box as LOD1.
- [ ] Streets: asphalt, raised sidewalks with granite curbs, white crosswalks, lane lines; props (street lamps every ~30 m, hydrants, trash cans, planters) from Poly Haven models.
- [ ] Skyline ring of low-detail towers beyond the boundary; boundary walls.
- [ ] Verify: generation is deterministic for a seed; player-height raycasts find ground on every street sample; commit.

### Task 7: Hero tower, lobby, elevator, penthouse

- [ ] Tower: podium 44 × 44 m (lobby 8 m tall), shaft 32 × 32 m to floor 50, setbacks to floor 56, penthouse level at y = 224 m with a 4 m wraparound terrace and glass railing, Art Deco crown and spire.
- [ ] Lobby: marble floor, front desk, entrances, two elevator doors (one working).
- [ ] Elevator car with doors, panel button, call buttons at both stops, floor display; `Elevator` + `ElevatorButton` wired.
- [ ] `Penthouse` scene: interior furniture (Poly Haven sofa, tables, chairs, plants), bar, lights.
- [ ] Verify in Play Mode: ride up loads `Penthouse`, ride down works, failure path reopens doors. Commit.

### Task 8: Player, camera, interaction

- [ ] Placeholder suited man (black suit, white shirt, dark tie, shoes, skin, hair) with procedural animation.
- [ ] `PlayerController` + `GameInput`; Cinemachine camera with Third Person Follow (right shoulder, 3.5 m, obstacle avoidance), `CameraZoom`.
- [ ] `Interactor` prompt + E. Verify in Play Mode by moving the player and reading positions via eval. Commit.

### Task 9: UI, settings, audio, bootstrap

- [ ] `GameUI` HUD + pause menu (Resume, sensitivity, invert Y, volume, quality); cursor lock rules.
- [ ] Procedural ambience: street, lobby, elevator, wind; elevator ding; zones.
- [ ] `Bootstrap` scene loading screen → `City`. Build settings order Bootstrap, City, Penthouse. Commit.

### Task 10: Quality tiers, WebGL build, verification

- [ ] Quality tiers Low/Medium/High; WebGL default Medium; WebGL player settings (Brotli, decompression fallback, texture overrides).
- [ ] Editor checks: console 0 errors, EditMode tests pass, Play Mode walk + elevator round trip.
- [ ] `unity build` WebGL to `WebBuild/`, serve locally with `serve`, smoke test in browser. Commit.
