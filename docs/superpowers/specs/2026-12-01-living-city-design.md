# Living City — Design

Date: 2026-12-01
Status: Approved in brainstorming, awaiting spec review

## Goal

Make the NYC streets feel alive: moving traffic that obeys working traffic lights, pedestrians who walk the
sidewalks and cross on the walk signal, small ambient touches (steam, pigeons, flags), and matching sound —
while keeping the WebGL build smooth.

This is the first of four "make it fancier" projects. The others (realistic character, richer visuals, luxury
interiors) get their own specs later.

## Decisions

| Topic | Decision |
|---|---|
| Elements | Traffic, traffic lights, pedestrians, crosswalks, ambient touches, sound |
| Player interaction | Polite: cars brake, honk and wait; pedestrians step around the player; nobody is hurt |
| Density | Balanced: about 40 cars and 60 pedestrians near the player; Low quality about 20 and 25 |
| Art | Free CC0 low-poly packs (Quaternius / Kenney): sedans, yellow cab, van, bus, animated people |
| Approach | Own lane graph and pooled agents around the player (no physics, no NavMesh) |

## Existing context

- `CityGrid` (runtime, deterministic) defines 5×5 blocks of 130 × 100 m, 6 avenues 30 m wide running along Z
  and 6 cross streets 20 m wide running along X, giving 36 intersections. Sidewalks are 4.5 m wide inside
  each block rect. The sidewalk top is at y = 0.15; roads are at y = 0.
- `AreaTracker` reports Street, Lobby, Elevator, Penthouse or Terrace and already drives `AmbientAudio`.
- `GameServices.Settings` holds the quality tier (Low = 0, Medium = 1, High = 2).
- Street props (lamps, hydrants, trash cans) are placed by `CityBuilder` along the sidewalks.

## Architecture

Simulation code is plain C# in the runtime assembly with no `UnityEngine.Object` dependencies, so it is unit
tested in EditMode like `ElevatorStateMachine`. A thin MonoBehaviour layer renders it.

### Units

| Unit | Responsibility | Depends on |
|---|---|---|
| `RoadNetwork` | Builds lanes, intersection connections, sidewalk loops and crosswalks from a `CityGrid` | `CityGrid` |
| `SignalController` | Phase cycle for one intersection; answers "may this approach go?" and "may pedestrians cross this way?" | — |
| `TrafficSim` | Car state (lane, distance, speed), car-following, stopping, yielding, player braking, honk requests | `RoadNetwork`, signals |
| `PedestrianSim` | Pedestrian state (path, distance, lateral offset), corner choices, crosswalk waiting, player avoidance | `RoadNetwork`, signals |
| `SpawnRing` | Picks spawn points 60–180 m from the player and outside the camera view; flags agents beyond 200 m for recycling | `RoadNetwork` |
| `CityLife` (MonoBehaviour) | Owns the sims, ticks them, maps agents to pooled GameObjects, applies quality-tier counts, drives signal head visuals | all of the above |
| `TrafficAudio` (MonoBehaviour) | Engine hums on the nearest cars, horns, crowd murmur | `CityLife`, `AmbientAudio` |
| Ambient components | Steam vents, pigeon flocks, flag wave shader | — |

The player's position and the camera frustum are passed into the sims each tick as plain values.

## Road network

- Avenues carry 2 lanes in each direction; cross streets carry 1 lane in each direction. Lanes are 3.5 m wide,
  symmetric about the road centre line. `CityBuilder`'s road markings are regenerated from the same lane
  geometry so paint and traffic always agree.
- Each lane runs from one intersection's stop line to the next. At an intersection, a lane connects straight
  ahead and to the right. The left lane of an avenue connects straight only.
- At the city edge, where straight ahead does not exist, lanes connect right only.
- Each block gets a sidewalk loop with two walking lines, one per direction, offset ±0.35 m from the sidewalk
  centre line. Each block corner links to crosswalks to the neighbouring blocks.

## Traffic lights

- Cycle per intersection: avenue green 24 s, yellow 3 s, all-red 1.5 s, cross-street green 16 s, yellow 3 s,
  all-red 1.5 s (49 s total).
- Each intersection's start is offset from its southern neighbour along an avenue so northbound traffic gets a
  rolling green.
- The walk signal for a crossing direction is on during the parallel green. The flashing hand covers the last
  6 s of that green. The steady hand covers everything else.
- Conflicting directions are never green at the same time.
- Signal heads (car and pedestrian) are placed at every intersection. Their bulbs are emissive and switched via
  `MaterialPropertyBlock`, updated only within 150 m of the player.

## Cars

- Mix: about 50% sedans, 35% yellow cabs, 10% vans, 5% buses. Each type has a real length used by the gap rule.
- Lane is chosen at spawn. There are no lane changes. At an intersection, a car in a lane that can turn goes
  straight about 75% of the time and turns right about 25%.
- Cruise speed is about 11 m/s (40 km/h) on avenues and 8 m/s (30 km/h) on cross streets, with smooth
  acceleration and braking.
- Gap rule: keep at least 2.5 m plus 1.2 s of travel behind the car ahead.
- Signals: stop at the stop line on red. On yellow, stop if the car can do so comfortably, otherwise continue.
- A right-turning car waits while any pedestrian is on the crosswalk it is about to cross.
- Player: if the player is within the lane corridor up to 12 m ahead, the car brakes to stop 2 m short. After
  2 s waiting it honks (once, then every 4 s). It continues when the player leaves the corridor. Cars ignore a
  player on the sidewalk.
- Cars have no colliders that block the player. Visual wheel spin is optional.

## Pedestrians

- Walking speed is 1.2–1.6 m/s, chosen per person.
- At each corner a person either continues around the block or crosses to the next block, about 50/50.
- Crossers wait at the curb until the walk signal. Someone already crossing when the hand starts flashing
  finishes the crossing. Nobody enters the road anywhere else.
- Occasionally a person stops for 2–5 s in an idle pose, then continues.
- Spacing: a person catching up to a slower one on the same walking line slows to keep about 1 m behind.
- Player: if the player is within about 1.2 m ahead, the person eases sideways up to 1 m, or pauses briefly when
  there is no room. Pedestrians have no collision with the player.
- Pedestrians do not enter buildings or the Meridian lobby.
- Street props must not block the walking lines. Props that do are moved toward the curb or building line.

## Spawning, pooling and visibility

- Cars and people spawn only at lane or path points 60–180 m (horizontal distance) from the player and outside
  the camera frustum. They are recycled beyond 200 m.
- The sim keeps running in the penthouse and on the terrace, using horizontal distance, so traffic is visible
  far below.
- Rendering uses a fixed pool of GameObjects per model. Materials enable GPU instancing.
- Pedestrian animation: full rate within 40 m, reduced rate beyond, none off screen.

## Ambient touches

- Manhole covers in the roads, roughly one every few intersections. About a third emit soft steam (about 12
  particles each, emitting only within 80 m).
- 3–4 orange-and-white striped steam stacks near the Meridian.
- 2–3 pigeon flocks of 5–8 birds near the player. Each pigeon is about 60 triangles with code-driven pecking and
  wing flaps. A flock flies off when the player comes within 3 m and lands nearby.
- Flagpoles on the Meridian podium and a few other buildings, with a vertex-wave shader for the flags.

## Sound

All sounds are generated procedurally, like the existing city ambience. Recorded CC0 samples can replace them
later.

- Engine hum on the 6 nearest cars, pitch following speed, fully 3D.
- Polite-brake honks, plus occasional distant random horns.
- Crowd murmur scaled by the number of pedestrians within 25 m.
- Player footsteps timed to the walk and run cycle.
- Mixed through the existing area system: full on the street, muffled in the lobby and elevator, a faint
  distant hum on the terrace and in the penthouse.

## Performance budget (WebGL, Medium unless noted)

| Item | Budget |
|---|---|
| Frame rate | 60 fps on a typical laptop (Medium); 30 fps on phones (Low) |
| Car model | ≤ 1,500 triangles; about 60k for all cars |
| Pedestrian model | ≤ 1,500 triangles |
| Extra draw calls | ≤ 150 |
| Simulation | < 1 ms per frame |
| 3D audio sources | ≤ 8 |
| Added download | ≤ 8 MB |

Cars cast shadows within the existing 90 m shadow distance. Pedestrian shadows are off on Low.

## Failure handling

- If `RoadNetwork` cannot be built (for example zero lanes), `CityLife` disables itself and logs a warning. The
  game stays playable.
- If no valid spawn point is free, fewer agents are present until one is.
- Deadlock guard: a car waiting more than 30 s with no red light and no player in its corridor is recycled. A
  pedestrian stuck more than 20 s is recycled.

## Testing

EditMode unit tests, written before the code they cover:

- `RoadNetwork`: lane and crosswalk counts for the 5×5 grid; every lane can reach every other lane; no dead
  ends; sidewalk loops are closed.
- `SignalController`: phase order and durations; conflicting directions never green together; walk only during
  the parallel green; flashing hand in the last 6 s.
- `TrafficSim`: stops before a red stop line; never closer than the minimum gap; brakes for a player in the
  corridor; honks after 2 s; resumes when the player leaves; a right turn waits for a pedestrian on the
  crosswalk; deadlock guard recycles.
- `PedestrianSim`: waits for walk; finishes crossing when the hand starts flashing; keeps spacing; steps around
  the player.
- `SpawnRing`: never spawns inside the camera frustum or closer than 60 m; recycles beyond 200 m.

In-browser checks with the headless Edge script: frame-rate log, agent counts, street-level and terrace
screenshots. A `?fps` URL option shows a frame counter for manual checks.

## Out of scope

- Left turns, lane changes, and car-to-car collisions.
- Pedestrians entering buildings.
- Player driving or riding vehicles.
- Recorded audio samples (possible later).
