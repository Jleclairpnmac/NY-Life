# Living City Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Traffic that obeys working signals, pedestrians who use sidewalks and crosswalks, ambient touches
(steam, pigeons, flags) and procedural street sound, while the WebGL build stays smooth.

**Architecture:** Pure C# simulation classes (`RoadNetwork`, `SignalController`, `TrafficSim`,
`PedestrianSim`, `SpawnRing`) in `NycGame.Life`, unit tested in EditMode. A `CityLife` MonoBehaviour owns
them, ticks them, and maps agents onto pooled GameObjects. Editor builders turn the CC0 models into
one-draw-call prefabs, generate signal poles, manholes, steam stacks and flags, and repaint the road
markings from the lane geometry.

**Tech Stack:** Unity 6000.6.11f1, URP 17.6, glTFast 6.21 (GLB import, editor only use), NUnit EditMode
tests, `unity` pipeline CLI.

## Global Constraints

- Spec: `docs/superpowers/specs/2026-12-01-living-city-design.md`.
- Grid: 5×5 blocks of 130 × 100 m, avenues 30 m (along Z), streets 20 m (along X), sidewalks 4.5 m,
  sidewalk top y = 0.15, roads y = 0. Pitch X = 160 m, pitch Z = 120 m.
- Lanes 3.5 m; avenues 2 per direction, streets 1 per direction; right-hand traffic.
- Signal cycle: avenue green 24 s, yellow 3 s, all-red 1.5 s, street green 16 s, yellow 3 s, all-red 1.5 s
  (49 s). Flashing hand = last 6 s of the parallel green.
- Cars: 50% sedan, 35% cab, 10% van (the Quaternius SUV stands in), 5% bus. 11 m/s avenues, 8 m/s
  streets. Gap ≥ 2.5 m + 1.2 s. Player corridor 12 m, stop 2 m short, honk after 2 s then every 4 s.
- Pedestrians 1.2–1.6 m/s, 50/50 continue or cross, idle 2–5 s, 1 m spacing, sidestep ≤ 1 m within
  1.2 m of the player.
- Spawn 60–180 m from the player and outside the view; recycle beyond 200 m (horizontal distance).
- Counts: Low 20 cars / 25 people, Medium 40 / 60, High 55 / 85.
- Budget: ≤ 150 extra draw calls, sim < 1 ms, ≤ 8 3D audio sources, ≤ 8 MB added download.
- Assets are CC0 only (Quaternius). Git identity stays Anonymous; never use the user's real name.
- Commands (PowerShell, from the project root):
  - Compile: `unity recompile . --format json`
  - Tests: `unity command test run --filter NycGame.Tests --project-path .`
  - Editor script: `unity command script eval --file AgentScripts/<name>.cs --timeout 900 --project-path .`

## Deviations from the spec, decided while planning

- People are about 2k triangles and cars about 3k (spec said ≤ 1.5k). Each model is merged into one mesh
  with one atlas material, so each agent is still one draw call; totals stay inside the draw-call budget.
- Edge junctions (where straight ahead or the right-hand road does not exist) also allow a left turn from
  the inner lane, and the four corners allow it from any lane. With right turns only, the counter-clockwise
  ring around the city edge can be neither entered nor left (found by the connectivity test). A left turn
  waits at the stop line while oncoming cars are near the intersection.
- Right turns connect to every lane of the target direction; otherwise inner avenue lanes starting at the
  city edge would be unreachable.
- At startup the city is seeded once anywhere 8–180 m from the player (behind the loading screen) so the
  street is not empty for the first minute. After that the 60–180 m, out-of-view rule applies.
- Pigeons use the Quaternius CC0 pigeon (pecking and hop clips) instead of a 60-triangle procedural bird.

## File structure

| File | Responsibility |
|---|---|
| `Assets/Game/Runtime/Life/SignalController.cs` | Timing, car lights, walk signals, visual state rows |
| `Assets/Game/Runtime/Life/RoadNetwork.cs` | Lanes, connectors, crosswalks, walking graph built from `CityGrid` |
| `Assets/Game/Runtime/Life/TrafficSim.cs` | Cars: routing, IDM following, signals, yielding, player braking, honks |
| `Assets/Game/Runtime/Life/PedestrianSim.cs` | People: corner choices, curb waiting, spacing, player avoidance |
| `Assets/Game/Runtime/Life/SpawnRing.cs` | Spawn point lists, out-of-view ring picking, recycle test |
| `Assets/Game/Runtime/Life/CityLife.cs` | Owns sims, pools, quality counts, signal visuals, steam culling |
| `Assets/Game/Runtime/Life/PigeonFlocks.cs` | Flocks near the player that peck, hop and flee |
| `Assets/Game/Runtime/Audio/TrafficAudio.cs` | Engine hums, honks, distant horns, crowd murmur, area mixing |
| `Assets/Game/Runtime/Audio/Footsteps.cs` | Player footsteps by distance walked |
| `Assets/Game/Runtime/Audio/ProceduralAudio.cs` | Adds engine, horn, murmur, footstep clips |
| `Assets/Game/Runtime/UI/FpsOverlay.cs` | `?fps` frame counter with agent counts and sim time |
| `Assets/Game/Shaders/FlagWave.shader` | URP vertex-wave flag shader |
| `Assets/Game/Editor/Life/LifeAssetBuilder.cs` | CC0 models → atlas-coloured prefabs, animator controllers |
| `Assets/Game/Editor/Life/StreetFurnitureBuilder.cs` | Signal poles and heads, manholes, steam, stacks, flags |
| `Assets/Game/Editor/City/CityBuilder.cs` | Markings from `RoadNetwork`; trash cans moved toward the curb |
| `Assets/Game/Editor/WorldBuilder.cs` | Adds CityLife, PigeonFlocks, TrafficAudio, Footsteps to the City scene |
| `Assets/Game/Tests/EditMode/*Tests.cs` | One test file per sim unit |

---

### Task 1: SignalController

**Files:**
- Create: `Assets/Game/Runtime/Life/SignalController.cs`
- Test: `Assets/Game/Tests/EditMode/SignalControllerTests.cs`

**Interfaces:**
- Produces:
  - `enum Approach { Avenue, Street }`, `enum Light { Green, Yellow, Red }`, `enum WalkSignal { Walk, Flashing, DontWalk }`
  - `class SignalTiming { float avenueGreen=24, avenueYellow=3, streetGreen=16, streetYellow=3, allRed=1.5f, flashSeconds=6; float Cycle; }`
  - `class SignalController(SignalTiming timing, float[] offsets)` with `int Count`, `float Time`, `void Tick(float dt)`,
    `float LocalTime(int i)`, `Light CarLight(int i, Approach a)`, `WalkSignal Walk(int i, Approach parallelTo)`,
    `static int VisualRow(Light avenue, Light street, int walkAvenue, int walkStreet)` (walk codes 0 walk, 1 hand lit, 2 hand dark),
    `const int VisualRows = 81`.

- [ ] **Step 1: Write the failing tests**

```csharp
using NUnit.Framework;
using NycGame.Life;

namespace NycGame.Tests
{
    public class SignalControllerTests
    {
        static SignalController Make(params float[] offsets) =>
            new SignalController(new SignalTiming(), offsets.Length > 0 ? offsets : new[] { 0f });

        static void Advance(SignalController s, float seconds) { for (float t = 0; t < seconds - 1e-4f; t += 0.05f) s.Tick(0.05f); }

        [Test]
        public void CycleIs49Seconds() => Assert.AreEqual(49f, new SignalTiming().Cycle, 1e-4f);

        [TestCase(0f, Light.Green, Light.Red)]
        [TestCase(23.9f, Light.Green, Light.Red)]
        [TestCase(24.1f, Light.Yellow, Light.Red)]
        [TestCase(27.2f, Light.Red, Light.Red)]
        [TestCase(28.6f, Light.Red, Light.Green)]
        [TestCase(44.6f, Light.Red, Light.Yellow)]
        [TestCase(47.6f, Light.Red, Light.Red)]
        public void PhaseOrder(float t, Light avenue, Light street)
        {
            var s = Make();
            Advance(s, t);
            Assert.AreEqual(avenue, s.CarLight(0, Approach.Avenue));
            Assert.AreEqual(street, s.CarLight(0, Approach.Street));
        }

        [Test]
        public void ConflictingDirectionsNeverGreenTogether()
        {
            var s = Make(0f, 7f, 31f);
            for (int step = 0; step < 49 * 40; step++)
            {
                s.Tick(0.025f);
                for (int i = 0; i < s.Count; i++)
                    Assert.IsFalse(s.CarLight(i, Approach.Avenue) != Light.Red && s.CarLight(i, Approach.Street) != Light.Red);
            }
        }

        [Test]
        public void WalkOnlyDuringParallelGreen_FlashingInLastSixSeconds()
        {
            var s = Make();
            for (int step = 0; step < 49 * 20; step++)
            {
                s.Tick(0.05f);
                foreach (Approach a in new[] { Approach.Avenue, Approach.Street })
                {
                    var walk = s.Walk(0, a);
                    if (walk != WalkSignal.DontWalk) Assert.AreEqual(Light.Green, s.CarLight(0, a));
                }
            }
            var t = Make();
            Advance(t, 19f);
            Assert.AreEqual(WalkSignal.Flashing, t.Walk(0, Approach.Avenue));
        }

        [Test]
        public void OffsetsShiftTheCycle()
        {
            var s = Make(0f, 10f);
            Advance(s, 5f);
            Assert.AreEqual(Light.Green, s.CarLight(0, Approach.Avenue));
            Assert.AreEqual(Light.Red, s.CarLight(1, Approach.Avenue));
            Advance(s, 10f);
            Assert.AreEqual(Light.Green, s.CarLight(1, Approach.Avenue));
        }

        [Test]
        public void VisualRowsAreUnique()
        {
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (Light a in System.Enum.GetValues(typeof(Light)))
            foreach (Light b in System.Enum.GetValues(typeof(Light)))
                for (int wa = 0; wa < 3; wa++) for (int wb = 0; wb < 3; wb++)
                    Assert.IsTrue(seen.Add(SignalController.VisualRow(a, b, wa, wb)));
            Assert.AreEqual(SignalController.VisualRows, seen.Count);
        }
    }
}
```

- [ ] **Step 2:** Run `unity command test run --filter NycGame.Tests.SignalControllerTests --project-path .` — expect compile failure (types missing).
- [ ] **Step 3:** Implement `SignalController.cs`: local time `t = Repeat(Time - offset[i], Cycle)`; avenue green `[0, 24)`, yellow `[24, 27)`, street green `[28.5, 44.5)`, yellow `[44.5, 47.5)`; walk for `parallelTo` is `Walk` in the first `green - 6` seconds of that approach's green, `Flashing` in the last 6, else `DontWalk`. `VisualRow = avenue*27 + street*9 + walkAvenue*3 + walkStreet`.
- [ ] **Step 4:** Run the tests — expect PASS.
- [ ] **Step 5:** Commit `Add traffic signal controller`.

### Task 2: RoadNetwork

**Files:**
- Create: `Assets/Game/Runtime/Life/RoadNetwork.cs`
- Test: `Assets/Game/Tests/EditMode/RoadNetworkTests.cs`

**Interfaces:**
- Consumes: `CityGrid`, `Approach`.
- Produces:
  - `enum SegmentKind { Lane, Connector }`, `enum Turn { Straight, Right, Left }`
  - `class Segment { int id; SegmentKind kind; Vector2[] points; float[] cumulative; float length; Approach approach; int intersection; int laneIndex; Vector2 direction; float speedLimit; List<int> next; int[] crosswalks; Turn turn; Vector2 PointAt(float d, out Vector2 tangent); }`
    - Lanes: `intersection` = the one at the lane end (-1 if none); `next` = connector ids.
    - Connectors: `intersection` = the one crossed; `next` = exactly one lane; `crosswalks` = near and far crosswalks crossed.
  - `class Crosswalk { int id; int intersection; Approach parallelTo; Vector2 a, b; int edgeAB, edgeBA; }`
  - `class WalkNode { Vector2 position; List<int> edges; }`
  - `class WalkEdge { int id, from, to, reverse, crosswalk; Vector2 a, b, dir, right; float length; bool IsCrosswalk; Vector2 PointAt(float d, float lateral); }`
  - `class RoadNetwork { static RoadNetwork Build(CityGrid grid, float sidewalkWidth); CityGrid grid; List<Segment> segments; int LaneCount; List<Crosswalk> crosswalks; List<WalkNode> nodes; List<WalkEdge> edges; int IntersectionCount; int IntersectionIndex(int i, int j); Rect IntersectionRect(int i, int j); Vector2 IntersectionCenter(int index); float[] GreenWaveOffsets(float speed, float cycle); const float LaneWidth = 3.5f, StopBack = 5f, WalkOffset = 0.35f; float CurbDistance; }`

- [ ] **Step 1: Write the failing tests**

```csharp
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using NycGame.City;
using NycGame.Life;
using UnityEngine;

namespace NycGame.Tests
{
    public class RoadNetworkTests
    {
        static RoadNetwork Make() => RoadNetwork.Build(new CityGrid(5, 5, 130f, 100f, 30f, 20f), 4.5f);

        [Test]
        public void LaneAndCrosswalkCounts()
        {
            var n = Make();
            Assert.AreEqual(180, n.LaneCount);            // avenues 6*5*2*2 + streets 6*5*2*1
            Assert.AreEqual(80, n.crosswalks.Count);       // only between two existing blocks
            Assert.AreEqual(36, n.IntersectionCount);
            Assert.AreEqual(100, n.nodes.Count);           // 4 corners per block
            Assert.AreEqual(200 + 160, n.edges.Count);     // sidewalk edges both ways + crosswalks both ways
        }

        [Test]
        public void EveryLaneHasAnExit_AndEveryConnectorLeadsToALane()
        {
            var n = Make();
            foreach (var s in n.segments)
            {
                Assert.Greater(s.next.Count, 0, $"segment {s.id} is a dead end");
                if (s.kind == SegmentKind.Connector) Assert.AreEqual(SegmentKind.Lane, n.segments[s.next[0]].kind);
            }
        }

        [Test]
        public void LanesAreStronglyConnected()
        {
            var n = Make();
            var forward = Reach(n, 0, s => n.segments[s].next);
            var incoming = new Dictionary<int, List<int>>();
            foreach (var s in n.segments) foreach (int t in s.next) { if (!incoming.ContainsKey(t)) incoming[t] = new List<int>(); incoming[t].Add(s.id); }
            var backward = Reach(n, 0, s => incoming.TryGetValue(s, out var l) ? l : new List<int>());
            Assert.AreEqual(n.segments.Count, forward.Count, "some segments are unreachable");
            Assert.AreEqual(n.segments.Count, backward.Count, "some segments cannot get back");
        }

        static HashSet<int> Reach(RoadNetwork n, int start, System.Func<int, IEnumerable<int>> next)
        {
            var seen = new HashSet<int> { start };
            var queue = new Queue<int>(seen);
            while (queue.Count > 0) foreach (int t in next(queue.Dequeue())) if (seen.Add(t)) queue.Enqueue(t);
            return seen;
        }

        [Test]
        public void RightHandTraffic_NorthboundLanesSitEastOfCentre()
        {
            var n = Make();
            var north = n.segments.Where(s => s.kind == SegmentKind.Lane && s.direction == Vector2.up).ToList();
            Assert.IsNotEmpty(north);
            foreach (var lane in north)
            {
                float centre = Mathf.Round((lane.points[0].x - 15f) / 160f) * 160f + 15f;
                float offset = lane.points[0].x - centre;
                Assert.That(offset, Is.EqualTo(1.75f).Within(0.01f).Or.EqualTo(5.25f).Within(0.01f));
            }
        }

        [Test]
        public void InnerAvenueLaneGoesStraightOnly_WhereStraightExists()
        {
            var n = Make();
            foreach (var lane in n.segments.Where(s => s.kind == SegmentKind.Lane && s.approach == Approach.Avenue && s.laneIndex == 0))
            {
                var turns = lane.next.Select(c => n.segments[c].turn).ToList();
                if (turns.Contains(Turn.Straight)) Assert.IsTrue(turns.All(t => t == Turn.Straight));
            }
        }

        [Test]
        public void SidewalkLoopsAreClosed()
        {
            var n = Make();
            foreach (var node in n.nodes)
                Assert.AreEqual(2, node.edges.Count(e => !n.edges[e].IsCrosswalk), "each corner has two sidewalk edges out");
            foreach (var e in n.edges)
                Assert.AreEqual(e.id, n.edges[e.reverse].reverse);
        }

        [Test]
        public void RightTurnConnectorsCrossTheFarCrosswalk()
        {
            var n = Make();
            var rights = n.segments.Where(s => s.kind == SegmentKind.Connector && s.turn == Turn.Right && s.crosswalks.Length > 0).ToList();
            Assert.IsNotEmpty(rights);
            foreach (var c in rights)
                foreach (int cw in c.crosswalks) Assert.AreEqual(c.intersection, n.crosswalks[cw].intersection);
        }
    }
}
```

- [ ] **Step 2:** Run tests — expect compile failure.
- [ ] **Step 3:** Implement. Avenue `i` centre x = `160i + 15`, street `j` centre z = `120j + 10`; intersection box
  `x∈[160i, 160i+30], z∈[120j, 120j+20]`. Lane centre = road centre + right × 3.5 × (index + 0.5), right of
  direction `(dx, dz)` = `(dz, -dx)`. Lanes run from 5 m past one box to 5 m before the next. Exits: straight
  (same index) if it exists; right (to every lane of the right-hand direction) if it exists and the lane is
  the outermost or no straight exists; if neither exists, left to the inner lane. Turns are quadratic Béziers
  through the corner where the lane lines meet, sampled at 8 points. Crosswalks connect block corner nodes
  (inset `sidewalkWidth/2`) of two existing blocks; `parallelTo` is `Street` when the walker moves along X.
  Connectors list the crosswalk on the approach side and the one on the exit side at their intersection.
  Walk edges are offset 0.35 m to the right of travel. Green-wave offsets: `Repeat(j * 120 / speed, cycle)`.
- [ ] **Step 4:** Run tests — expect PASS.
- [ ] **Step 5:** Commit `Add road network built from the city grid`.

### Task 3: TrafficSim

**Files:**
- Create: `Assets/Game/Runtime/Life/TrafficSim.cs`
- Test: `Assets/Game/Tests/EditMode/TrafficSimTests.cs`

**Interfaces:**
- Consumes: `RoadNetwork`, `SignalController`, `IPedestrianQuery { bool AnyOnCrosswalk(int crosswalk); }`.
- Produces:
  - `enum BlockReason { None, Leader, Signal, Player, Pedestrian }`
  - `class Car { int id; int model; float length; int segment, next, next2; float distance, speed, speedFactor; bool committed; float playerWait, honkTimer, stuckTime; BlockReason blocked, rootCause; Vector2 position, forward; object tag; }`
  - `class TrafficSim(RoadNetwork network, SignalController signals, int seed)` with `List<Car> Cars`,
    `IPedestrianQuery Pedestrians`, `Vector2 PlayerPosition`, `bool PlayerOnRoad`, `List<Car> Honks`,
    `List<Car> Stuck`, `Car Spawn(int segment, float distance, int model, float length)`, `void Despawn(Car c)`,
    `bool IsFree(int segment, float distance, float clearance)`, `void Tick(float dt)`, constants
    `MinGap = 2.5f, TimeGap = 1.2f, Corridor = 12f, PlayerStopGap = 2f, HonkAfter = 2f, HonkEvery = 4f, DeadlockSeconds = 30f`.

- [ ] **Step 1: Write the failing tests** (`TrafficSimTests.cs`): a helper builds the network and a
  `SignalController` with all offsets 0; a `FakePeds : IPedestrianQuery` holds a set of occupied crosswalks.
  - `StopsBeforeRedStopLine`: advance signals to street green (avenue red), spawn a car 40 m before the end of a
    northbound lane, tick 15 s; assert it stays on that lane with `distance <= length + 0.01` and speed ≈ 0,
    `blocked == Signal`.
  - `GoesOnGreen`: same with avenue green; after 15 s the car is no longer on that lane.
  - `NeverCloserThanMinGap`: two cars on one lane, follower 6 m behind, leader stopped at a red; tick 20 s
    sampling every step; assert `leader.distance - leader.length - follower.distance >= 2.5 - 1e-3`.
  - `BrakesForPlayerInCorridor_HonksAfterTwoSeconds_ResumesWhenClear`: avenue green, car 30 m from the
    player who stands in its lane (`PlayerOnRoad = true`); tick 6 s; assert stopped ≥ 2 m short, at least one
    honk after 2 s and the second ≥ 4 s later; move the player away; tick 3 s; assert speed > 1.
  - `IgnoresPlayerOnSidewalk`: `PlayerOnRoad = false` with the same position; car passes.
  - `RightTurnWaitsForPedestrianOnCrosswalk`: car at a lane end whose only chosen next is a right turn;
    `FakePeds` marks that connector's crosswalks occupied; tick 5 s; car still on lane, `blocked == Pedestrian`;
    clear; tick 5 s; car has left the lane.
  - `DeadlockGuardFlagsStuckCar`: a car stopped behind a leader that is forced to speed 0 every tick (fake
    obstacle) with no red light; after 31 s the follower appears in `Stuck`.
- [ ] **Step 2:** Run — expect compile failure.
- [ ] **Step 3:** Implement: per-tick occupancy lists per segment sorted by distance; leader search along
  `segment → next → next2` within 80 m; IDM (`a = 2[1 - (v/v0)^4 - (s*/s)^2]`, `s* = s0 + vT + vΔv/(2√(2·3))`)
  with `s0 = 3, T = 1.2` for cars and `s0 = 0.4, T = 0.4` for stop points; hard clamps so a car never moves
  past `leaderRear - 2.5`, a required stop line, or `player - 2`. Stop line rule: red → stop unless already
  committed or physically unable (needs > 8 m/s²); yellow → stop if `remaining >= v²/6`, else commit;
  pedestrians on `next` connector's crosswalks → stop. Route choice on entering a lane: straight 75%, right
  25% (split across its connectors), left only when it is the sole exit. Player corridor: project onto the
  route polylines, lateral < 2.1 m and 0 < along ≤ 12 m. Root cause propagates from the leader's previous
  tick; `stuckTime` grows while stopped for any cause other than Signal or Player.
- [ ] **Step 4:** Run — expect PASS.
- [ ] **Step 5:** Commit `Add traffic simulation`.

### Task 4: PedestrianSim

**Files:**
- Create: `Assets/Game/Runtime/Life/PedestrianSim.cs`
- Test: `Assets/Game/Tests/EditMode/PedestrianSimTests.cs`

**Interfaces:**
- Consumes: `RoadNetwork`, `SignalController`.
- Produces:
  - `enum PedState { Walking, Waiting, Idle }`
  - `class Pedestrian { int id; int model; int edge; float distance, baseSpeed, speed, lateral, lateralTarget, timer, stuckTime; PedState state; Vector2 position, forward; object tag; }`
  - `class PedestrianSim(RoadNetwork network, SignalController signals, int seed) : IPedestrianQuery` with
    `List<Pedestrian> People`, `Vector2 PlayerPosition`, `bool PlayerPresent`, `float IdleChancePerMeter = 1/150f`,
    `float CrossChance = 0.5f`, `List<Pedestrian> Stuck`, `Pedestrian Spawn(int edge, float distance, int model, float speed)`,
    `void Despawn(Pedestrian p)`, `bool AnyOnCrosswalk(int crosswalk)`, `int CountWithin(Vector2 p, float r)`,
    `void Tick(float dt)`, constants `Spacing = 1f, AvoidRadius = 1.2f, MaxSidestep = 1f, StuckSeconds = 20f`.

- [ ] **Step 1: Write the failing tests** (`PedestrianSimTests.cs`, idle chance 0 unless stated):
  - `WaitsAtCurbForWalk`: signals at avenue green (street-parallel crossings are DontWalk); spawn on a
    crosswalk edge whose `parallelTo == Street` at distance 0; tick 10 s; assert `distance < CurbDistance` and
    `state == Waiting`; advance to street green + 1 s; tick 5 s; assert it has entered the roadway.
  - `FinishesCrossingWhenHandFlashes`: spawn mid-crosswalk during the flashing hand; tick until the edge
    changes; assert it never stops in the roadway (speed > 0 every tick while in the roadway).
  - `KeepsSpacing`: slow walker (1.2) 2 m ahead of a fast one (1.6) on one sidewalk edge; tick 20 s; assert
    the gap never drops below 0.95 m while both are on the edge.
  - `StepsAroundPlayer`: player stands on the walking line 4 m ahead; tick until past; assert the closest
    distance ≥ 0.6 m and the walker got past within 15 s.
  - `CrossesOrContinues_RoughlyHalfAndHalf`: 400 walkers arriving at a corner with a crosswalk; count edge
    choices; assert crossings between 35% and 65%.
  - `ReportsCrosswalkOccupancy`: walker inside the roadway part makes `AnyOnCrosswalk(id)` true.
- [ ] **Step 2:** Run — expect compile failure.
- [ ] **Step 3:** Implement per the spec: curb wait at `CurbDistance - 0.3`, `Walk` required to step off,
  never stop once in the roadway, hard spacing clamp, lateral avoidance toward the free side (sidewalk range
  ±1 m, crosswalk ±1.5 m) and a pause if neither side clears 0.6 m, random idle 2–5 s on sidewalks only,
  corner choice as specified, stuck timer.
- [ ] **Step 4:** Run — expect PASS.
- [ ] **Step 5:** Commit `Add pedestrian simulation`.

### Task 5: SpawnRing

**Files:**
- Create: `Assets/Game/Runtime/Life/SpawnRing.cs`
- Test: `Assets/Game/Tests/EditMode/SpawnRingTests.cs`

**Interfaces:**
- Produces: `struct SpawnPoint { int index; float distance; Vector2 position; }`;
  `class SpawnRing(List<SpawnPoint> points, int seed)` with `float MinDistance = 60, MaxDistance = 180, RecycleDistance = 200`,
  `static List<SpawnPoint> LanePoints(RoadNetwork n, float spacing)`, `static List<SpawnPoint> WalkPoints(RoadNetwork n, float spacing)`,
  `bool TryPick(Vector2 player, System.Func<Vector2, bool> visible, System.Func<SpawnPoint, bool> free, out SpawnPoint p, float minDistanceOverride = -1f)`,
  `bool ShouldRecycle(Vector2 player, Vector2 agent)`.

- [ ] **Step 1: Write the failing tests:** 500 picks with a "visible" predicate covering a 90° cone north of the
  player never return a visible point or one closer than 60 / farther than 180 m; `ShouldRecycle` is true at
  201 m and false at 199 m; `minDistanceOverride = 8` allows close points; a `free` predicate returning
  false makes `TryPick` fail.
- [ ] **Step 2:** Run — expect compile failure.
- [ ] **Step 3:** Implement random sampling with up to 32 attempts.
- [ ] **Step 4:** Run — expect PASS.
- [ ] **Step 5:** Commit `Add spawn ring`.

### Task 6: Life asset prefabs (editor)

**Files:**
- Create: `Assets/Game/Editor/Life/LifeAssetBuilder.cs`
- Create: `AgentScripts/build_life_assets.cs`

**Interfaces:**
- Produces: `LifeAssetBuilder.BuildAll()` returning `LifeAssets { List<(GameObject prefab, float length, float weight)> cars; List<GameObject> people; GameObject pigeon; }`.
  Prefabs live in `Assets/Game/Generated/Life/`.

- [ ] **Step 1:** For each car model: merge every renderer into one mesh; for each source material, paint a
  4×4 cell in a 32×32 atlas (base colour; alpha = smoothness; headlights and tail lights also go in an emission
  atlas); remap that submesh's UVs to the cell centre; one URP Lit material per colour variant (sedans and SUV:
  black, silver, white, navy, maroon, grey; taxi: yellow; bus: blue/white). Orient so headlights face +Z,
  pivot at the base centre, scale to real length (sedan 4.6 m, taxi 4.7 m, SUV 4.8 m, bus 12 m with
  proportional height and 2.55 m width). No colliders. Cars cast shadows, LODGroup culls below 1.5% of screen.
- [ ] **Step 2:** For each person: instantiate the GLB prefab, copy the skinned mesh, merge submeshes into one
  with atlas UVs, four colour variants per model (shirt, trousers, hair and skin palettes), scale to 1.62–1.85 m
  with feet at y = 0, an AnimatorController with `Walk` (default) and `Idle` states from the model's clips,
  `cullingMode = CullCompletely`. Shadows off on Low is handled at runtime.
- [ ] **Step 3:** Pigeon prefab: atlas material, scale to 0.32 m long, AnimatorController with `Idle`, `Peck`
  (Bite_Front), `Walk`, `Fly` (Jump, looping).
- [ ] **Step 4:** Run `AgentScripts/build_life_assets.cs`; it logs triangle counts and prefab paths. Expect
  people ≤ 3k, cars ≤ 3.5k triangles, one material per prefab.
- [ ] **Step 5:** Commit `Add CC0 car, people and pigeon prefabs`.

### Task 7: Street furniture, markings and props (editor)

**Files:**
- Create: `Assets/Game/Editor/Life/StreetFurnitureBuilder.cs`, `Assets/Game/Shaders/FlagWave.shader`
- Modify: `Assets/Game/Editor/City/CityBuilder.cs` (markings, trash can inset)

- [ ] **Step 1:** Markings from `RoadNetwork`: double yellow centre lines, dashed white between same-direction
  lanes, solid white edge lines at the outer lane edge, stop bars across each approach half at the lane end,
  ladder crosswalks only for the 80 real crosswalks.
- [ ] **Step 2:** Trash cans move from 1.2 m to 0.8 m off the curb so walking lines (1.9 m and 2.6 m) are clear.
- [ ] **Step 3:** Signals: a pole at each block corner touching an intersection, carrying a car head facing
  each approach that sees it across the intersection and a pedestrian head facing each crosswalk. Static
  poles and housings are merged per intersection (`Mat.DarkTrim`). Bulbs are one mesh per intersection whose
  UVs pick a column per channel in a 16 × 81 state atlas (columns: avenue R/Y/G, street R/Y/G, avenue
  hand/man, street hand/man), with `_BaseMap_ST` selecting the row at runtime.
- [ ] **Step 4:** Manholes (about one per two intersections, disc 0.9 m), a third of them with a 12-particle
  steam system; four orange-and-white striped stacks with steam near the Meridian at (395, 244), (440, 256),
  (345, 300), (325, 330); flags on poles at the Meridian podium front and on three other buildings, using the
  FlagWave shader (URP, vertex wave weighted by the flag's horizontal UV, main-light Lambert plus ambient).
- [ ] **Step 5:** Commit `Add signals, markings from lanes, manholes, steam and flags`.

### Task 8: CityLife runtime

**Files:**
- Create: `Assets/Game/Runtime/Life/CityLife.cs`, `Assets/Game/Runtime/Life/PigeonFlocks.cs`
- Modify: `Assets/Game/Editor/WorldBuilder.cs`

- [ ] **Step 1:** `CityLife` serialized fields: `CityLayout layout`, `CarModel[] carModels` (prefab, length,
  weight), `GameObject[] peoplePrefabs`, `Renderer[] signalBulbs` (index = intersection), `ParticleSystem[] steam`,
  `int[] carCounts = {20, 40, 55}`, `int[] peopleCounts = {25, 60, 85}`. On `Start`: build the network (disable
  with a warning if it has no lanes), signals with green-wave offsets, sims, spawn rings, prewarm pools, seed.
  `Update`: clamp dt to 0.1; feed player position (`PlayerOnRoad = y < 0.08`, `PlayerPresent = y < 1`); tick
  signals, traffic, people (Stopwatch → `SimMilliseconds`); recycle far or stuck agents; spawn up to three per
  frame; sync transforms; pedestrian Animator: CrossFade Walk/Idle, `speed = currentSpeed / 1.35`, full rate
  within 40 m, every third frame beyond; signal rows for intersections within 150 m (flashing hand blinks at
  1 Hz); steam emission on within 80 m.
- [ ] **Step 2:** `PigeonFlocks`: three flocks of 5–8, placed 12–40 m away on sidewalks out of view, peck/idle/
  hop, flee within 3 m (fly up and away 7 m/s for 2.5 s, hide, respawn after 6 s elsewhere), recycle beyond 70 m.
- [ ] **Step 3:** WorldBuilder: call `LifeAssetBuilder.BuildAll()` and `StreetFurnitureBuilder.Build(...)`,
  add `CityLife`, `PigeonFlocks`, `TrafficAudio`, `Footsteps` with references.
- [ ] **Step 4:** Rebuild the world, enter play mode via `AgentScripts/play_life_check.cs` and log car/people
  counts, sim ms and any errors after 20 s. Expect counts near the Medium targets and no errors.
- [ ] **Step 5:** Commit `Add CityLife runtime and pigeon flocks`.

### Task 9: Sound and FPS overlay

**Files:**
- Create: `Assets/Game/Runtime/Audio/TrafficAudio.cs`, `Assets/Game/Runtime/Audio/Footsteps.cs`, `Assets/Game/Runtime/UI/FpsOverlay.cs`
- Modify: `Assets/Game/Runtime/Audio/ProceduralAudio.cs`, `Assets/Game/Runtime/UI/GameUI.cs`

- [ ] **Step 1:** Procedural clips: engine loop (harmonics of 38 Hz with noise), horn (two detuned saws,
  0.45 s), crowd murmur (band-limited noise with syllable-rate amplitude modulation), footstep (short filtered
  thump).
- [ ] **Step 2:** `TrafficAudio`: six 3D engine sources follow the nearest cars (re-picked every 0.25 s, pitch
  0.8 + 0.6·v/11), two 3D one-shot horn sources for honks, a random distant horn every 8–20 s, a 2D murmur scaled
  by people within 25 m, master volume by area (Street 1, Lobby 0.3, Elevator 0.1, Terrace 0.25, Penthouse 0.1).
- [ ] **Step 3:** `Footsteps` on the player: a step every 0.7 m walked (0.95 m running) while grounded.
- [ ] **Step 4:** `FpsOverlay`: shown when the page URL contains `fps` (or `-fps` on desktop); smoothed fps,
  car and people counts, sim ms.
- [ ] **Step 5:** Commit `Add traffic sound, footsteps and fps overlay`.

### Task 10: Verify, build and ship

- [ ] **Step 1:** All EditMode tests pass; console has no errors after a world build.
- [ ] **Step 2:** Render captures (street, avenue, aerial, terrace) via `AgentScripts/capture_views.cs`
  with the sim advanced so agents are visible; inspect them.
- [ ] **Step 3:** WebGL build, copy to `docs/`, headless Edge check with `?fps`: loads, counts present, fps
  logged, screenshots at street level.
- [ ] **Step 4:** Commit `Rebuild web player with the living city` and `git push origin HEAD:main`.
