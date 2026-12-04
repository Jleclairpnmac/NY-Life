# Golden Hour: Design Spec

**Date:** 2026-12-03
**Status:** Built on branch `golden-hour`
**Goal:** turn the NYC walk into a short evening you live through once, with a beginning, some
pressure, choices and an ending you remember. This is a demo, so how impressive it looks and feels
comes first.

## 1. The evening in one paragraph

A camera sweeps in over the river toward Midtown at golden hour, and NEW YORK sits over the skyline.
Click, and the shot glides down to a man in a black suit on the Meridian's plaza. His phone buzzes:
Mara is throwing a rooftop party at the Meridian at sunset. The sun really is going down. He can head
straight up, or first pick up flowers, pizza or wine at the shops nearby, each a small, satisfying
moment. The elevator ride stays inside the car as the floor counter climbs. On the
terrace the sun touches the horizon, and the city switches on in a ripple that starts at the
Meridian and runs out to the edge of the skyline. Then the fireworks rise from the horizon. The
guests cheer, a short card sums up the evening, and the player can keep walking the city at night.

## 2. Rules carried over from earlier games

- One signature moment, guaranteed to land: the city lighting up. It is never missable.
- Show the goal in the world rather than in text. The Meridian is visible from everywhere and its
  crown glows. There are no waypoint arrows, dotted lines or floating markers.
- Words only where someone is speaking: Mara's texts have a voice and stay under 12 words. There
  are no tutorial sentences. The title screen shows the controls once, in one line.
- Every state change gets a visible and audible answer within 100 ms.
- Input stays live except during two directed shots: the finale (about 26 s on time, 12 s when
  late) and the elevator ride, which already locks movement.

## 3. Run state (one owner)

`NycGame.Story.Evening` owns the run. The states are
`Opening → Exploring → Ascending → Finale → Night`, and the outcome is `OnTime` or `Late`.

| Tunable | Default | Meaning |
|---|---|---|
| `sunsetSeconds` | 300 | Seconds of play from the first click until the sun would set |
| `exploringMaxDay` | 0.55 | `DayCycle` value reached just as `sunsetSeconds` runs out (sun low, still up) |
| `lateSetSeconds` | 20 | How long the late sunset takes if the player is still out |

- The clock on the HUD starts at 7:42 PM and reaches 7:51 PM (sunset) when `sunsetSeconds` runs
  out.
- **On time:** the player steps onto the terrace before that. The finale plays the full sunset.
- **Late:** the sun sets wherever the player is and the city lights up seen from there. A text
  arrives, and the fireworks still play when the player reaches the terrace.
- Restart reloads the Bootstrap scene and resets every static.

## 4. Systems and owners

| System | Files | Owner |
|---|---|---|
| Player character: the Quaternius `Man_Suit` rig with Idle/Walk/Run blend and Jump/Fall/Land, a white shirt, a right-hand carry socket; party guest prefabs with Idle and Clapping | `Editor/Player/PlayerRigBuilder.cs`, `Editor/Player/SuitedManBuilder.cs`, `Editor/Life/PartyGuestBuilder.cs`, `Runtime/Player/PlayerAnimator.cs` | Character |
| Day cycle: sun, sky, ambient, fog, reflections, window shaders, street lamps and their light pools, car lights, and the ignition ripple | `Runtime/Look/DayCycle.cs`, `Shaders/FarFacade.shader`, `Shaders/InteriorWindow.shader`, `Runtime/Look/LampPools.cs` and similar | Day cycle |
| Fireworks and the evening's sounds: shells, bursts, distance-delayed booms, chime, phone buzz, cheer, power-on swell, a procedural music pad for the finale | `Runtime/Fx/Fireworks.cs`, `Runtime/Audio/EveningSounds.cs`, `Runtime/Audio/EveningMusic.cs` | Fireworks |
| Run state, opening flyover, elevator ride, finale direction, errands, guests in the penthouse, HUD (clock, phone, gift tray, letterbox, end card), camera feel, WorldBuilder wiring | `Runtime/Story/*`, `Runtime/UI/GameUI.cs`, `Runtime/Player/CameraFeel.cs`, `Editor/WorldBuilder.cs`, `Editor/Hero/PenthouseBuilder.cs` | Director |

## 5. Interfaces between systems

```csharp
// Day cycle (NycGame.Look)
public class DayCycle : MonoBehaviour {
    public static DayCycle Instance { get; }
    public float Day { get; set; }            // 0 = golden hour (today's look), 0.6 = sun on the horizon, 1 = night
    public void Ignite(Vector3 origin, float seconds); // city lights ripple outward from origin
    public float IgniteProgress { get; }      // 0..1
    public bool Ignited { get; }
}

// Fireworks (NycGame.Fx)
public class Fireworks : MonoBehaviour {
    public static Fireworks Instance { get; }
    public void PlayShow(Vector3 center, float seconds); // a choreographed show centred on a sky point
    public void Shell(Vector3 from, Vector3 burstAt, int style, Color color);
    public bool Playing { get; }
}

// Sounds (NycGame.Audio)
public static class EveningSounds {
    public static void Chime(Vector3? at = null);   // a gift was picked up
    public static void PhoneBuzz();
    public static void Cheer(Vector3 at, float seconds);
    public static void PowerOn();                    // the swell under the ignition
    public static void Boom(Vector3 at);             // delayed by the caller or by Fireworks
}
public class EveningMusic : MonoBehaviour { public void Play(float fadeIn); public void Stop(float fadeOut); }

// Character (NycGame.Player)
public class PlayerAnimator : MonoBehaviour {
    public Transform RightHand { get; }    // carry socket, palm forward
    public void Celebrate(bool on);        // clap in place (finale)
}
// Party guests: prefabs under Assets/Game/Generated/Life/Guests/Guest_*.prefab,
// Animator states "Idle" and "Clap", with a GuestReaction component exposing Cheer(bool).
```

## 6. The moments

**Opening (attract mode).** A `CinemachineCamera` at priority 20 flies a looping Catmull-Rom path:
in from above the river (west), past the Meridian crown, around the skyline. The title is shown in
letterboxed bars. A click sends the opening camera on a 5.5 s dive down to the plaza, and it hands over
to the player camera in 1.6 s. The first text arrives 2 s after control is handed over.

**Errands.** The Flowers, Pizza and Bar shops each get a `GiftCounter` interactable at their counter,
for a bouquet, a pizza box and a wine bottle. Buying one plays a chime, the clerk turns, the item
pops into the right hand and an icon pops into the gift tray. Gifts are optional, and each one
shows at the party: the bouquet on the bar, the pizza on the table, the bottle by the stools.

**Elevator.** The camera stays inside the car for the 9 s ride, and a floor counter at the top left
counts up to the penthouse. (The first version cut to a camera climbing the south facade outside. From
there the car floor flickered and the player camera escaped through the tower walls, so it was cut.)

**Finale (on time).** On the first step onto the terrace:

1. Letterbox in and a wide shot from the terrace looking west.
2. The sun goes down over 14 s, `Day` going from about 0.5 to 0.85.
3. At the sun's last light, `Ignite(Meridian, 6 s)`: the window ripple, lamps and light pools,
   plus `PowerOn`.
4. Music in, guests cheer, fireworks rise from the horizon 1.2 km west, past the edge of the city.
5. Letterbox out and control returns.
6. 20 s after control returns, once the fireworks have finished, the end card shows: the time, on time or late, and gifts brought out of 3. It offers
   Keep exploring and Play again.

**Night.** The fireworks repeat every 90 s or so while the player is up high. The street is lit by
lamps, windows and car lights.

## 7. Camera feel

- Sprinting widens the FOV from 60 to 67 over 0.25 s.
- A hard landing fires a small Cinemachine impulse.
- The opening and finale shots blend, never cut.

## 8. Verification

- EditMode tests cover pure logic: the `Evening` timeline and the late check, the clock text, `DayCycle`
  curve mapping, and the fireworks scheduler. The existing 116 tests still pass.
- Play mode checks through `unity command script eval`: drive the evening from start to finish (skip
  to the terrace, force late), and capture the opening, the street, the elevator, the ignition and
  the fireworks.
- The WebGL build loads and runs at an acceptable frame rate on Medium.
