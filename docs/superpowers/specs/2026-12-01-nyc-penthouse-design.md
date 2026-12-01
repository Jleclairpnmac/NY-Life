# NYC Penthouse — Design Spec

**Date:** 2026-12-01
**Project:** `CollectAvoid` Unity project (Unity 6000.6.11f1, URP 3D)
**Status:** Approved design, awaiting spec review

## 1. Summary

A free-roam, third-person 3D web game set in a stylized-realistic slice of Midtown Manhattan at
golden hour. The player is a man in a sharp black suit who walks the streets with WASD and mouse
look, enters a hero Art Deco skyscraper, rides the elevator to the top, and takes in the skyline
from the penthouse and its wraparound terrace.

This replaces the earlier collect-and-avoid concept. No collect-and-avoid content was built, so
nothing needs removing.

## 2. Goals and non-goals

### Goals

- Immersive, believable NYC street feel within a browser-friendly budget.
- Smooth third-person movement and camera with keyboard and mouse.
- A working lobby → elevator → penthouse → terrace journey, both directions.
- A memorable sunset view from the top.
- WebGL build that runs locally in a browser; structure ready for later mobile touch controls.

### Non-goals (first version)

- Traffic, pedestrians/crowds, missions, score, timers, or fail states.
- Mobile touch controls (input is structured so they can be added later).
- Enterable buildings other than the hero skyscraper.
- Interiors for floors between the lobby and the penthouse.
- Day/night cycle.
- Real-world map data (exact Manhattan geometry).
- Publishing online (decided separately later).

## 3. Player experience

1. Loading screen, then the player stands on a Midtown sidewalk at sunset.
2. Click to lock the mouse and start; walk or run the 5 × 5 block grid freely.
3. Enter the hero skyscraper lobby on the center block.
4. Press **E** at the elevator call button; doors open; step in; press **E** on the panel.
5. ~8-second ride with a floor counter; the penthouse loads in the background.
6. Doors open on the penthouse: floor-to-ceiling windows on all sides, terrace with glass railing.
7. Walk out on the terrace; the camera pulls back to frame the player against the skyline.
8. Ride the elevator back down at any time.

## 4. Controls and camera

| Input | Action |
|---|---|
| W A S D | Move |
| Mouse | Look / turn |
| Shift (hold) | Run |
| Space | Jump |
| E | Interact (elevator call button, elevator panel) |
| Mouse wheel | Camera zoom, 2–6 m |
| Esc | Pause menu; releases the mouse cursor |
| Left click | Lock the mouse cursor and resume play |

- Walk speed ≈ 1.4 m/s; run speed ≈ 5 m/s.
- Pause menu: Resume, mouse sensitivity, invert Y, master volume, quality (Low/Medium/High).
- Settings persist between sessions (browser storage via Unity `PlayerPrefs`).
- Camera: Cinemachine third-person follow, right-shoulder offset, default distance 3.5 m.
  - Collision-aware: pulls in near walls, indoors, and inside the elevator; never clips geometry.
  - Terrace: pulls back slightly for skyline framing.
- Input uses the Input System with actions, so touch controls can bind to the same actions later.

## 5. World

### 5.1 Walkable city

- 5 × 5 grid of Manhattan-style blocks, ≈ 750 m × 750 m.
- Avenues (wider) run one direction; cross streets (narrower) run the other.
- Building mix per block: 4–6 story brownstones and brick walk-ups, 15–30 story stone/brick
  towers, and a few glass office towers.
- Street dressing: sidewalks with curbs, yellow crosswalks, lane markings, street lamps,
  hydrants, trash cans, benches, planters, scaffolding on one or two buildings, static parked cars.
- Rooftop detail on mid-rise buildings: water towers and AC units.
- Invisible boundary walls at the walkable edge.

### 5.2 Skyline ring

- Low-detail towers surrounding the walkable grid out to the horizon, unreachable.
- Ground beyond the boundary is hidden by distance haze/fog.
- Purpose: make the penthouse view read as a full city.

### 5.3 Hero skyscraper

- Center block; ~60 floors, ~250 m tall; stone-and-glass Art Deco style, distinct on the skyline.
- **Lobby:** marble floor, front desk, revolving-door entrances (open doorways styled as
  revolving doors), bank of 2 elevators: one working car, one decorative with closed doors.
- **Penthouse:** open-plan top floor; floor-to-ceiling windows on all four sides; living area;
  bar; wraparound terrace with glass railing.
- Exterior only for floors between lobby and penthouse.

### 5.4 Elevator behavior

- States: Idle (doors closed) → Doors opening → Open → Doors closing → Moving → Arrived.
- Call button: press E → doors open if the car is on this floor; otherwise the car travels here
  first.
- Inside panel: press E → doors close → travel to the other stop (lobby ↔ penthouse).
- Ride ≈ 8 s with a floor counter display and a smooth, motion-safe camera.
- The player rides inside the moving car (parented to the car for the ride).
- Failure handling: if the penthouse scene fails to load, the car does not move, the doors reopen,
  and a short on-screen message appears. The player is never left stuck.

### 5.5 Lighting and mood

- Golden-hour sunset: low warm sun, long shadows.
- Poly Haven HDRI for sky and reflections.
- Light atmospheric haze.
- Some windows across the city glow warm.
- URP post-processing: bloom, tonemapping/color grading, vignette.
- One `Palette` asset holds key colors (sunset tint, window glow, suit black, accent colors).

### 5.6 Audio

- Street: distant traffic and occasional horns.
- Lobby: quiet interior hum.
- Elevator: ding and motor sound.
- Terrace: wind.
- Switching handled by audio zones.

## 6. Character

- Mixamo businessman character, rigged and humanoid.
- Recolored to a black suit, white shirt, dark tie.
- Animations: idle (with occasional look-around), walk, run, jump; blended by speed.
- Driven by Unity Starter Assets – Third Person controller logic.
- Until the Mixamo model is imported, a placeholder suited figure stands in so other work isn't
  blocked.

## 7. Asset sources and licensing

| Asset | Source | License | Acquired by |
|---|---|---|---|
| Sunset HDRI | Poly Haven | CC0 | Agent downloads |
| PBR textures (brick, concrete, asphalt, marble, glass, metal) | Poly Haven, ambientCG | CC0 | Agent downloads |
| Props (hydrants, lamps, benches, bins, plants, furniture) | Poly Haven, Quaternius, Kenney | CC0 | Agent downloads |
| Third-person controller | Unity Starter Assets – Third Person | Unity Asset Store EULA (free) | User adds to My Assets; agent imports in Editor |
| Suited character + animations | Mixamo (Adobe) | Mixamo terms (free for games) | User signs in and downloads FBX; agent sets up |
| Sound effects / ambience | Freesound (CC0 only), Kenney | CC0 | Agent downloads |
| Buildings, streets, lobby, elevator, penthouse | Built in-project | Project-owned | Agent builds |

- Only CC0 or explicitly game-permitted assets are used.
- `Assets/Credits/CREDITS.md` lists every third-party asset, source URL, and license.

## 8. Architecture

### 8.1 Scenes

| Scene | Contents |
|---|---|
| `Bootstrap` | Loading screen; persistent pause menu, settings, audio manager |
| `City` | Streets, buildings, skyline ring, hero tower exterior, lobby, elevator car |
| `Penthouse` | Penthouse interior and terrace; loaded additively during the elevator ride |

### 8.2 Editor-time city generation

The city is generated once in the Editor and saved as normal scene objects. Nothing generates at
runtime.

| Unit | Responsibility |
|---|---|
| `CityLayout` (ScriptableObject) | Grid size (5 × 5), block dimensions, avenue/street widths, hero block index, random seed |
| `BuildingStyle` (ScriptableObject, one per style) | Materials, floor height, height range, window pattern, rooftop details |
| `BlockBuilder` | Fills a block's lots with buildings chosen from the styles |
| `StreetBuilder` | Roads, sidewalks, curbs, crosswalks, lane markings, street props |
| `SkylineRing` | Low-detail towers outside the walkable boundary |
| City generator menu command | Runs the builders from `CityLayout`; same seed always yields the same city |

### 8.3 Runtime systems

| Unit | Responsibility | Depends on |
|---|---|---|
| `PlayerController` | Movement and animation (Starter Assets logic on the Mixamo rig) | Input actions, character model |
| `Interactor` | Detects nearby interactables, shows the "Press E" prompt, triggers them | `IInteractable` interface |
| `Elevator` | Doors, ride, floor counter, additive Penthouse load, failure fallback | `Interactor`, scene loading |
| `GameSettings` | Load/save sensitivity, invert Y, volume, quality via `PlayerPrefs` | — |
| `PauseMenu` | Esc menu UI (uGUI + TextMeshPro) and cursor lock | `GameSettings` |
| `AmbientAudioZones` | Crossfades ambience by trigger zone | Audio mixer |
| `Palette` (ScriptableObject) | Single source for key colors | — |

## 9. Web build and performance

- Platform: WebGL with compression (Brotli; Gzip fallback when the host lacks Brotli support).
- Size target: total ≈ 200–300 MB; first playable load under ≈ 100 MB (Penthouse scene and
  distant detail load afterward).
- Frame rate target: 60 fps on a typical laptop in Chrome/Edge; at least 30 fps on weaker machines.
- Techniques: LOD groups on buildings, occlusion culling, limited shadow distance, compressed
  textures, baked lighting where practical, simple skyline geometry.
- Quality tiers: Low / Medium / High; web default Medium.
- Local testing: serve the WebGL build with the installed `serve` tool on `localhost`.

## 10. Verification

After each implementation step, in the Editor:

- Walk every street: no falling through, no getting stuck on curbs or props.
- Elevator works lobby → penthouse and penthouse → lobby; the Penthouse scene loads.
- Camera never clips through walls (street, lobby, elevator, terrace).
- Zero console errors.
- Frame rate holds on the terrace with the full skyline in view.

Then a WebGL build is played in the browser. Each working step is committed to Git.

## 11. Future rounds (out of scope now)

Mobile touch controls; traffic and pedestrians; more enterable buildings; landmarks (e.g. Central
Park edge); day/night cycle; online publishing.
