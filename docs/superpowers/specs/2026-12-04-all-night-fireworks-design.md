# All-Night Fireworks: Design Spec

**Date:** 2026-12-04
**Status:** Approved, not yet built
**Builds on:** `2026-12-03-golden-hour-design.md`
**Goal:** the evening no longer ends at the fireworks. The show surrounds the Meridian, lasts long
enough to watch from the roof and again from the street, and then the sun comes back up so the
player can keep exploring the city in daytime.

## 1. The new ending in one paragraph

On the terrace the sun sets and the city switches on, exactly as today. Then fireworks rise on
every side of the tower, close enough to fill the view, for about four minutes. The player can stay
on the terrace or ride down and watch from the street between the buildings. When the closing ring
of gold willows fades, a short summary of the evening appears and fades by itself, and over about a
minute the sun climbs back up where it set. Window lights, street lamps and car lights fade out as
it gets brighter, until the city looks exactly like the opening golden hour. The player keeps
walking; nothing stops them.

## 2. Distant buildings at night

Today, after ignition, `FarFacade` lights 17% + 45% of the remainder (about 54%) of window cells,
and beyond about two cells per pixel it spreads that average light evenly over the whole wall. The
far ring then reads as glowing orange blocks instead of buildings with lit windows.

- `DayCycle` lowers the after-ignition extra share (`windowShareAfter`) from 0.45 to 0.2, so about
  a third of windows are lit at night, closer to a real Manhattan evening.
- `FarFacade` stops spreading the average evenly. When the grid fades out, light is kept per
  cluster: a coarse grid of 4 floors by 3 window cells, each cluster lit or dark by a hash of the
  building and cluster, with the same overall lit share. The facade stays dark with patches of lit
  floors. Clusters are big enough not to shimmer.
- At golden hour (all `_NycLit` globals zero) the result must stay exactly as today.

## 3. Fireworks around the tower

`Fireworks` gets a ring layout next to today's line layout. `PlayShow(center, seconds)` keeps its
current behaviour; a new `PlayRing(center, seconds)` uses the same `Schedule` events but places them
around `center`:

| Tunable | Default | Meaning |
|---|---|---|
| `ringInner` / `ringOuter` | 250 m / 400 m | Horizontal distance of bursts from the tower axis |
| `ringHeight` | 230 m | Burst height for an event with offset y = 0 (event y offsets add on top) |

- Each event's angle comes from its x offset and a per-event hash, so the whole 360° is covered and
  mirrored pairs stay opposite each other. Its distance maps the event's z offset into
  `[ringInner, ringOuter]`.
- The closing curtain becomes a ring: the five willows and two crackles are spread evenly around
  the circle.
- Shells launch from street level (`launchHeight` 0), so they rise past the rooftops.
- The burst scale stays at 1 (bursts are closer than the 450 m design distance, so they look
  bigger, which is the point). Brightness gain for fog is computed from the ring's middle distance.
- The centre is the Meridian's axis at `(415, 0, 310)`.

## 4. A four-minute show

`Evening.showSeconds` becomes 240. `Schedule` keeps its four phases, but the finale and curtain
keep fixed lengths so a long show does not become a minute of barrage:

- Finale: the last `min(24%, 30 s)` of the show before the curtain.
- Curtain: at `seconds - min(4%, 2 s)`, as today.
- Opening: the first `min(25%, 40 s)`.
- Build: everything in between, with volleys every 2.6 s to 1.2 s as today.

Short shows (45 s and under) produce the same events as today. The live particle count stays under
the existing 7.9k cap because the barrage rate is unchanged.

The show plays wherever the player is. The repeat shows (`showRepeatSeconds`, only while up high)
are removed.

## 5. The summary and keeping play going

- The end card is replaced by a summary message: arrival time, verdict and gifts on one line, for
  example "7:49 PM · Made it for sunset · Brought 3 of 3 gifts". It uses `GameUI.ShowMessage`, appears
  2.5 s after the show ends and fades after 8 s. The cursor stays locked.
- The pause menu gets a "PLAY AGAIN" button next to "RESUME", since the card's button goes away.
- `Evening` gets a new last state: `Opening → Exploring → Ascending → Finale → Night → Morning`.

## 6. Sunrise

When the show ends (`Fireworks.Playing` false), `Evening` enters `Morning` and runs `Day` from
`NightDay` (0.85) back to 0 over `sunriseSeconds` (60) with the same smoothstep as the sunset. The
sun, sky, fog, bloom, exposure and moon already follow `Day`, so they rewind on their own. The sun
comes back up in the west, where it set.

Lights switched on by the ignition must also go out. `DayCycle` gets a `nightLevel` (0..1) that is
1 after ignition. In `Morning`, `Evening` sets `DayCycle.Dawn(true)`, and `nightLevel` then follows
`Day` (1 at 0.62 and above, 0 at 0.4 and below, smooth between). Every after-ignition value (window
share and boost, lamps, car lights, crown floodlights) blends between its before-ignition value and
its after-ignition value by `nightLevel`. When `Day` reaches 0, `DayCycle` clears `Ignited`, and
every global is back at zero: the golden-hour look.

## 7. Testing

EditMode tests (pure functions, as today):

- `Schedule(seed, 240)`: sorted, every time in `[0, 240]`, the finale lasts at most 30 s, and the
  45 s schedule is identical to today's.
- Ring layout: every burst lies between `ringInner` and `ringOuter` from the axis, heights stay in
  range, and the angles cover all four quadrants.
- `DayCycle`: with `nightLevel` 0 and `Day` 0 after an ignition, every value equals the built
  golden-hour scene (same check as `GoldenHourMatchesTheBuiltScene`).
- The facade cluster hash gives the same lit share as the cell hash (within 2%).

Play-mode check in the editor: finale on the terrace, fireworks on all sides, ride down and see them
from the street, summary message, sunrise to golden hour. Then a web build checked in a browser
before publishing.

## 8. Out of scope

A real eastern sunrise, a repeating day and night cycle, and new firework styles.
