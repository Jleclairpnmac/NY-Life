# All-Night Fireworks Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** a four-minute fireworks show all around the Meridian, then a sunrise back to golden hour while the player keeps playing, with realistic distant windows at night.

**Architecture:** `Fireworks` gains a ring layout (pure `RingLayout`, runtime `PlayRing`) on top of the unchanged `Schedule`, whose phase lengths are capped for long shows. `DayCycle` gains `Douse`, the ignition ripple run backwards. `Evening` gets a `Morning` state that rewinds `Day` and douses the city, and a summary message replaces the end card. `FarFacade` lights distant windows in clusters at night.

**Tech Stack:** Unity 6000.6.11f1, URP, C#, HLSL, NUnit EditMode tests, `unity` CLI with `com.unity.pipeline`.

## Global Constraints

- Spec: `docs/superpowers/specs/2026-12-04-all-night-fireworks-design.md`.
- Commit author is `Anonymous <anonymous@example.com>` (repo-local config already set). No real names anywhere.
- At golden hour (all `_NycLit` / `_NycGlow` globals zero) every shader must render exactly as today.
- Shows of 45 s and under must produce exactly today's events.
- Never commit Editor side effects: `UniversalRenderPipelineGlobalSettings.asset`, `ProjectSettings/*`, `.vsconfig`, `NY-Life.slnx`, `Data/Plugins/*`, awning materials. Run `git checkout -- <file>` on them before each commit.
- Do not touch `docs/index.html` or `docs/TemplateData`.
- Tests: `unity command test run --project-path . --format json -- --filter NycGame.Tests` (all must pass; there are 142 today).

## Shell preamble (every command block)

```powershell
$env:Path = [Environment]::GetEnvironmentVariable('Path','Machine') + ';' + [Environment]::GetEnvironmentVariable('Path','User')
cd C:\Users\jayle\Projects\NY-Life
```

After editing C# or shaders, run `unity command script eval --project-path . --format json -- --file Temp/refresh.cs --timeout 120` then `unity status --until-ready --project-path . --format json` before testing. `Temp/refresh.cs` contains `UnityEditor.AssetDatabase.Refresh(); return "refreshed";`.

---

### Task 1: Realistic distant windows at night

**Files:**
- Modify: `Assets/Game/Runtime/Look/DayCycle.cs:190`
- Modify: `Assets/Game/Shaders/FarFacade.shader:103-108`
- Test: `Assets/Game/Tests/EditMode/DayCycleTests.cs`

**Interfaces:** Produces `DayCycle.NightWindowShare` (const float 0.2).

- [ ] **Step 1: Write the failing test** (add to `DayCycleTests`)

```csharp
        [Test]
        public void AboutAThirdOfWindowsAreLitAtNight()
        {
            Assert.AreEqual(DayCycle.NightWindowShare, DayCycle.Sample(0.85f).windowShareAfter, 1e-4f);
            float farShare = 0.17f + DayCycle.NightWindowShare * (1f - 0.17f);
            Assert.That(farShare, Is.InRange(0.3f, 0.4f));
        }
```

- [ ] **Step 2: Run tests, expect a compile error** (`NightWindowShare` missing).

- [ ] **Step 3: Implement.** In `DayCycle`, next to `SunsetDay`:

```csharp
        /// <summary>Extra share of unlit windows the ripple switches on: with FarFacade's 17% base, about a third lit.</summary>
        public const float NightWindowShare = 0.2f;
```

and in `Sample` replace `windowShareAfter = 0.45f,` with `windowShareAfter = NightWindowShare,`.

In `FarFacade.shader` replace

```hlsl
                float glow = lerp(lit * mask, share * coverage, fade) * scale;
```

with

```hlsl
                // At night the faded grid keeps its light in clusters of 3 windows by 4 floors, so a distant
                // tower reads as dark walls with lit patches instead of an even glow. Same average share.
                float night = saturate(_NycLit.y / 0.35);
                float clusterLit = step(Hash(float3(floor(cell / float2(3.0, 4.0)), building + _Seed + 5.0)), share);
                float faded = lerp(share, clusterLit, night) * coverage;
                float glow = lerp(lit * mask, faded, fade) * scale;
```

- [ ] **Step 4: Refresh, run tests, expect all pass.**

- [ ] **Step 5: Commit**

```powershell
git add Assets/Game/Runtime/Look/DayCycle.cs Assets/Game/Shaders/FarFacade.shader Assets/Game/Tests/EditMode/DayCycleTests.cs
git commit -m "Light about a third of windows at night and keep distant windows in lit clusters"
```

---

### Task 2: Long shows keep a short finale

**Files:**
- Modify: `Assets/Game/Runtime/Fx/Fireworks.cs:226` (phase lengths in `Schedule`)
- Test: `Assets/Game/Tests/EditMode/FireworksTests.cs`

**Interfaces:** `Schedule(int seed, float seconds)` unchanged signature.

- [ ] **Step 1: Write the failing tests** (add to `FireworksTests`; fingerprints recorded from today's code)

```csharp
        [TestCase(30f, 64, 3289.7554867863655)]
        [TestCase(45f, 98, 5978.5554515123367)]
        [TestCase(33.75f, 73, 4003.5561164915562)]
        public void Schedule_ShortShowsAreUnchanged(float seconds, int count, double fingerprint)
        {
            var events = Fireworks.Schedule(3, seconds);
            double sum = 0;
            foreach (var e in events) sum += e.time + e.offset.x + e.offset.y + e.offset.z + e.style + e.color;
            Assert.AreEqual(count, events.Count);
            Assert.AreEqual(fingerprint, sum, 1e-6);
        }

        [Test]
        public void Schedule_LongShowHasAFinaleOfAtMostThirtySeconds()
        {
            const float seconds = 240f;
            var events = Fireworks.Schedule(3, seconds);
            float curtain = events[events.Count - 1].time;
            Assert.AreEqual(seconds - 2f, curtain, 1e-3f);
            int barrage = 0;
            foreach (var e in events)
            {
                Assert.That(e.time, Is.InRange(0f, seconds));
                if (e.time > curtain - 30f && e.time < curtain) barrage++;
            }
            int before = 0;
            foreach (var e in events) if (e.time > curtain - 60f && e.time <= curtain - 30f) before++;
            Assert.Greater(barrage, before * 2, "the barrage is the last 30 s only");
        }
```

- [ ] **Step 2: Run tests.** Expect `Schedule_LongShowHasAFinaleOfAtMostThirtySeconds` to FAIL (curtain at 230.4 today); the fingerprint tests pass.

- [ ] **Step 3: Implement.** In `Schedule` replace

```csharp
            float openingEnd = seconds * 0.25f, finaleStart = seconds * 0.72f, curtain = seconds * 0.96f;
```

with

```csharp
            // Long shows stretch the build only: the opening tops out at 40 s, the barrage at 30 s and the
            // pause before the curtain at 2 s. Up to 45 s these give exactly the old fractions.
            float openingEnd = Mathf.Min(seconds * 0.25f, 40f);
            float curtain = Mathf.Max(seconds * 0.96f, seconds - 2f);
            float finaleStart = Mathf.Max(seconds * 0.72f, curtain - 30f);
```

and update the summary above `Schedule` to: "singles for the opening (a quarter, at most 40 s), volleys of two to four shells that come faster, a barrage (at most 30 s), then the willow curtain."

- [ ] **Step 4: Run tests, expect all pass** (including the three fingerprints and the existing `[TestCase(90f)]`).

- [ ] **Step 5: Commit**

```powershell
git add Assets/Game/Runtime/Fx/Fireworks.cs Assets/Game/Tests/EditMode/FireworksTests.cs
git commit -m "Cap the opening, barrage and curtain pause so long shows stretch the build"
```

---

### Task 3: Fireworks all around the tower

**Files:**
- Modify: `Assets/Game/Runtime/Fx/Fireworks.cs` (constants, fields, `PlayShow`, new `PlayRing`, new `RingLayout`, `Update`, `LaunchEvent`)
- Test: `Assets/Game/Tests/EditMode/FireworksTests.cs`

**Interfaces:**
- Produces: `Fireworks.RingInner` (250f), `Fireworks.RingOuter` (400f), `Fireworks.RingHeight` (230f), `public static Vector3[] RingLayout(List<ShowEvent> show, Vector3 axis)`, `public void PlayRing(Vector3 axis, float seconds)`.

- [ ] **Step 1: Write the failing tests**

```csharp
        [Test]
        public void Ring_EveryBurstSurroundsTheTowerInsideTheBand()
        {
            var axis = new UnityEngine.Vector3(415f, 0f, 310f);
            var show = Fireworks.Schedule(5, 240f);
            var points = Fireworks.RingLayout(show, axis);
            Assert.AreEqual(show.Count, points.Length);
            var quadrants = new int[4];
            foreach (var p in points)
            {
                var flat = new UnityEngine.Vector2(p.x - axis.x, p.z - axis.z);
                Assert.That(flat.magnitude, Is.InRange(Fireworks.RingInner - 0.01f, Fireworks.RingOuter + 0.01f));
                Assert.That(p.y, Is.InRange(Fireworks.RingHeight - 20f, Fireworks.RingHeight + 80f));
                float angle = UnityEngine.Mathf.Atan2(flat.x, flat.y) + UnityEngine.Mathf.PI;
                quadrants[UnityEngine.Mathf.Clamp((int)(angle / (UnityEngine.Mathf.PI * 0.5f)), 0, 3)]++;
            }
            foreach (int q in quadrants) Assert.Greater(q, points.Length / 8, "every side gets its share");
        }

        [Test]
        public void Ring_TheCurtainIsSpreadEvenlyAround()
        {
            var axis = UnityEngine.Vector3.zero;
            var show = Fireworks.Schedule(5, 240f);
            var points = Fireworks.RingLayout(show, axis);
            float curtain = show[show.Count - 1].time;
            var angles = new System.Collections.Generic.List<float>();
            for (int i = 0; i < show.Count; i++)
                if (show[i].time >= curtain) angles.Add(UnityEngine.Mathf.Atan2(points[i].x, points[i].z));
            Assert.AreEqual(7, angles.Count);
            angles.Sort();
            for (int i = 1; i < angles.Count; i++)
                Assert.AreEqual(2f * UnityEngine.Mathf.PI / 7f, angles[i] - angles[i - 1], 1e-3f);
        }

        [Test]
        public void Ring_IsEmptyForAnEmptyShow()
        {
            Assert.IsEmpty(Fireworks.RingLayout(new System.Collections.Generic.List<ShowEvent>(), UnityEngine.Vector3.zero));
        }
```

- [ ] **Step 2: Run tests, expect compile errors** (`RingLayout`, `RingInner` missing).

- [ ] **Step 3: Implement.** In `Fireworks`, after `DesignDistance`:

```csharp
        /// <summary>Ring shows: bursts this far from the tower axis, at this height plus the event's y offset.</summary>
        public const float RingInner = 250f, RingOuter = 400f, RingHeight = 230f;
        // Radians per second the ring show's heading turns, so every side keeps getting shells.
        const float RingSpin = 0.9f;
```

Field next to `showCenter`: `Vector3[] ringPoints;`

At the end of `PlayShow` add `ringPoints = null;`. After `PlayShow` add:

```csharp
        /// <summary>
        /// Plays the same choreography wrapped all the way around <paramref name="axis"/> (a point on the tower's
        /// vertical axis; only x and z are used). See <see cref="RingLayout"/>.
        /// </summary>
        public void PlayRing(Vector3 axis, float seconds)
        {
            show = Schedule(seed + shows++, seconds);
            ringPoints = RingLayout(show, axis);
            float middle = (RingInner + RingOuter) * 0.5f;
            FitToDistance(new Vector2(middle, RingHeight - ViewerPosition().y).magnitude);
            showIndex = 0;
            showClock = 0f;
            showRunning = show.Count > 0;
        }

        /// <summary>
        /// Burst points for a ring show. The heading turns with time and alternate shells go to the opposite side;
        /// an event's x offset becomes an angle along the ring, its z offset the distance between
        /// <see cref="RingInner"/> and <see cref="RingOuter"/>. The curtain (the events at the last time) is
        /// spread evenly around the circle.
        /// </summary>
        public static Vector3[] RingLayout(List<ShowEvent> show, Vector3 axis)
        {
            var points = new Vector3[show.Count];
            if (show.Count == 0) return points;
            float curtain = show[show.Count - 1].time, middle = (RingInner + RingOuter) * 0.5f;
            int curtainCount = 0, curtainIndex = 0;
            foreach (var e in show) if (e.time >= curtain) curtainCount++;
            for (int i = 0; i < show.Count; i++)
            {
                var e = show[i];
                float angle = e.time >= curtain
                    ? curtainIndex++ * 2f * Mathf.PI / curtainCount
                    : e.time * RingSpin + e.offset.x / middle + (i % 2) * Mathf.PI;
                float distance = Mathf.Lerp(RingInner, RingOuter, Mathf.InverseLerp(-90f, 90f, e.offset.z));
                points[i] = new Vector3(axis.x + Mathf.Sin(angle) * distance, RingHeight + e.offset.y, axis.z + Mathf.Cos(angle) * distance);
            }
            return points;
        }
```

In `Update` replace

```csharp
                while (showIndex < show.Count && show[showIndex].time <= showClock) LaunchEvent(show[showIndex++], ear);
```

with

```csharp
                while (showIndex < show.Count && show[showIndex].time <= showClock) { LaunchEvent(showIndex, ear); showIndex++; }
```

and change `LaunchEvent` to:

```csharp
        void LaunchEvent(int index, Vector3 ear)
        {
            var e = show[index];
            var burst = ringPoints != null
                ? ringPoints[index]
                : showCenter + (showRight * e.offset.x + Vector3.up * e.offset.y + showForward * e.offset.z) * reach;
            float drift = 18f * reach;
            var from = new Vector3(burst.x + Range(-drift, drift), Mathf.Min(launchHeight, burst.y - 40f * reach), burst.z + Range(-drift, drift));
            Launch(from, burst, e.style, ColorAt(e.color), ColorAt(e.accent), e.scale * reach, ear);
        }
```

- [ ] **Step 4: Refresh, run tests, expect all pass.**

- [ ] **Step 5: Commit**

```powershell
git add Assets/Game/Runtime/Fx/Fireworks.cs Assets/Game/Tests/EditMode/FireworksTests.cs
git commit -m "Add a ring layout that wraps a show all the way around the tower"
```

---

### Task 4: Douse, the ignition ripple in reverse

**Files:**
- Modify: `Assets/Game/Runtime/Look/DayCycle.cs` (fields, `Ignite`, new `Douse`/`DouseRadius`, `LateUpdate`, `Apply`)
- Test: `Assets/Game/Tests/EditMode/DayCycleTests.cs`

**Interfaces:** Produces `public void Douse(float seconds)`, `public bool Dousing`, `public static float DouseRadius(float progress, float maxRadius)`. When a douse finishes, `Ignited` becomes false.

- [ ] **Step 1: Write the failing test**

```csharp
        [Test]
        public void DouseRunsTheRippleBackToTheTower()
        {
            float previous = float.MaxValue;
            for (int i = 0; i <= 100; i++)
            {
                float r = DayCycle.DouseRadius(i / 100f, 1300f);
                Assert.LessOrEqual(r, previous);
                previous = r;
            }
            Assert.AreEqual(1300f, DayCycle.DouseRadius(0f, 1300f), 1e-3f);
            Assert.Less(DayCycle.DouseRadius(1f, 1300f), 10f);
        }
```

- [ ] **Step 2: Run tests, expect a compile error.**

- [ ] **Step 3: Implement.** Fields next to `igniteOrigin`: `float douseStart = -1f, douseSeconds;`

After `IgniteProgress`:

```csharp
        /// <summary>True while <see cref="Douse"/> is switching the city off.</summary>
        public bool Dousing => douseStart >= 0f;
```

In `Ignite`, after `Ignited = true;` add `douseStart = -1f;`. After `Ignite` add:

```csharp
        /// <summary>
        /// Runs the ignition ripple backwards over <paramref name="seconds"/>: lights go out from the horizon in to the
        /// origin, then the city is unlit again (<see cref="Ignited"/> false) and follows <see cref="Day"/> alone.
        /// </summary>
        public void Douse(float seconds)
        {
            if (!Ignited || Dousing) return;
            douseStart = Time.time;
            douseSeconds = Mathf.Max(0.01f, seconds);
        }
```

Next to `IgniteRadius`:

```csharp
        /// <summary>Ripple radius while dousing: the ignition curve played backwards.</summary>
        public static float DouseRadius(float progress, float maxRadius) => IgniteRadius(1f - Mathf.Clamp01(progress), maxRadius);
```

In `LateUpdate` replace `bool igniting = Ignited && !igniteFinished;` and its use with

```csharp
            bool animating = Ignited && (!igniteFinished || Dousing);
            if (animating || !Mathf.Approximately(day, appliedDay)) Apply();
```

In `Apply`, after `float progress = IgniteProgress;` add

```csharp
            float douse = Dousing ? Mathf.Clamp01((Time.time - douseStart) / douseSeconds) : 0f;
```

change the ground line to

```csharp
            var ground = s.ambientGround + cityBounce * (Mathf.SmoothStep(0f, 1f, progress) * (1f - douse));
```

replace the ripple block

```csharp
            if (Ignited)
            {
                igniteFinished = progress >= 1f;
                radius = igniteFinished ? 1e5f : IgniteRadius(progress, rippleRadius + 250f);
                edge = IgniteEdge(progress);
            }
```

with

```csharp
            if (Ignited && Dousing)
            {
                radius = DouseRadius(douse, rippleRadius + 250f);
                edge = IgniteEdge(1f - douse);
                if (douse >= 1f)
                {
                    Ignited = false;
                    igniteFinished = false;
                    douseStart = -1f;
                    radius = edge = 0f;
                }
            }
            else if (Ignited)
            {
                igniteFinished = progress >= 1f;
                radius = igniteFinished ? 1e5f : IgniteRadius(progress, rippleRadius + 250f);
                edge = IgniteEdge(progress);
            }
```

and replace `CarLevel = Ignited ? 1f : s.carLevel;` with

```csharp
            CarLevel = Ignited ? Mathf.Max(s.carLevel, 1f - douse) : s.carLevel;
```

- [ ] **Step 4: Refresh, run tests, expect all pass.**

- [ ] **Step 5: Commit**

```powershell
git add Assets/Game/Runtime/Look/DayCycle.cs Assets/Game/Tests/EditMode/DayCycleTests.cs
git commit -m "Add Douse: the ignition ripple in reverse, ending unlit"
```

---

### Task 5: The new ending in Evening

**Files:**
- Modify: `Assets/Game/Runtime/Story/Evening.cs`
- Modify: `Assets/Scenes/City.unity:2821-2830` (serialized `Evening` values)
- Test: `Assets/Game/Tests/EditMode/EveningTests.cs`

**Interfaces:** Consumes `Fireworks.PlayRing(Vector3, float)`, `DayCycle.Douse(float)`. Produces `EveningState.Morning`, `public static string Evening.SummaryText(string time, Outcome outcome, int giftCount)`.

- [ ] **Step 1: Write the failing test** (add to `EveningTests`)

```csharp
        [Test]
        public void SummaryFitsOnOneLine()
        {
            Assert.AreEqual("7:49 PM  ·  Made it for sunset  ·  Brought all 3 gifts", Evening.SummaryText("7:49 PM", Outcome.OnTime, 3));
            Assert.AreEqual("8:02 PM  ·  Fashionably late  ·  Brought 1 of 3 gifts", Evening.SummaryText("8:02 PM", Outcome.Late, 1));
        }
```

- [ ] **Step 2: Run tests, expect a compile error.**

- [ ] **Step 3: Implement in `Evening.cs`.**
  - Enum: `public enum EveningState { Opening, Exploring, Ascending, Finale, Night, Morning }`
  - Replace `public float showSeconds = 45f, showRepeatSeconds = 90f;` with
    ```csharp
            public float showSeconds = 240f;
            public float sunriseSeconds = 60f, douseSeconds = 14f;
    ```
  - Delete the `showCenter` field and its comment, the `nextShow` field (`float arrivalElapsed, nextShow;` becomes `float arrivalElapsed;`), the night repeat block in `Update` (the `if (State == EveningState.Night && ...)` block) and `IsUpHigh`.
  - In `Finale`, replace `Fireworks.Instance?.PlayShow(showCenter, showSeconds);` with
    ```csharp
            Fireworks.Instance?.PlayRing(new Vector3(meridian.x, 0f, meridian.z), showSeconds);
    ```
  - Delete `nextShow = Time.time + showRepeatSeconds;` and replace the `UI.ShowEndCard(...)` call with
    ```csharp
            UI.ShowMessage(SummaryText(EveningClock.Text(arrivalElapsed, sunsetSeconds), Outcome, GiftCount), 8f);
            StartCoroutine(Morning());
    ```
    and change the comment above the waits to `// The summary waits for the show to end, so it never covers the closing ring of willows.`
  - Add after `Ignite()`:
    ```csharp
        // ---------- morning ----------

        /// <summary>The sunset in reverse: the sun climbs back where it set and the city switches off from the horizon in.</summary>
        IEnumerator Morning()
        {
            State = EveningState.Morning;
            EveningMusic.Instance?.Stop(6f);
            var day = DayCycle.Instance;
            float from = day != null ? day.Day : NightDay;
            bool doused = false;
            for (float t = 0f; t < sunriseSeconds; t += Time.deltaTime)
            {
                float d = Mathf.Lerp(from, 0f, Mathf.SmoothStep(0f, 1f, t / sunriseSeconds));
                if (day != null) day.Day = d;
                if (!doused && d < IgniteDay) { doused = true; day?.Douse(douseSeconds); }
                yield return null;
            }
            if (day != null)
            {
                day.Day = 0f;
                if (!doused) day.Douse(0.01f);
            }
        }
    ```
  - Add before `Text(string body)`:
    ```csharp
        public static string SummaryText(string time, Outcome outcome, int giftCount) =>
            $"{time}  ·  {(outcome == Outcome.OnTime ? "Made it for sunset" : "Fashionably late")}  ·  " +
            (giftCount == 3 ? "Brought all 3 gifts" : $"Brought {giftCount} of 3 gifts");
    ```
  - Update the class summary: "...the finale on the terrace, the night and the morning after."

- [ ] **Step 4: Update the scene.** In `Assets/Scenes/City.unity` change `  showSeconds: 45` to `  showSeconds: 240`, delete the `  showRepeatSeconds: 90` and `  showCenter: {x: -796, y: 262, z: 270}` lines, and add `  sunriseSeconds: 60` and `  douseSeconds: 14` right after `  showSeconds: 240`.

- [ ] **Step 5: Refresh, run tests, expect all pass. Check the console has no errors:** `unity command console get --project-path . --format json -- --level error`.

- [ ] **Step 6: Commit**

```powershell
git add Assets/Game/Runtime/Story/Evening.cs Assets/Scenes/City.unity Assets/Game/Tests/EditMode/EveningTests.cs
git commit -m "Play a four-minute ring show, show a summary and bring the sun back up"
```

---

### Task 6: Play again from the pause menu

**Files:**
- Modify: `Assets/Game/Runtime/UI/GameUI.cs:500-504`

- [ ] **Step 1: Implement.** Replace the `RESUME` button with two buttons:

```csharp
            MakeButton(panel.transform, "RESUME", new Vector2(-150f, -540f), new Vector2(280f, 64f), 30, () =>
            {
                settings.Save();
                SetMode(Mode.Playing);
            });
            MakeButton(panel.transform, "PLAY AGAIN", new Vector2(150f, -540f), new Vector2(280f, 64f), 30, () =>
            {
                settings.Save();
                Time.timeScale = 1f;
                AudioListener.pause = false;
                UnityEngine.SceneManagement.SceneManager.LoadScene(0);
            });
```

- [ ] **Step 2: Refresh, run tests, expect all pass.**

- [ ] **Step 3: Commit**

```powershell
git add Assets/Game/Runtime/UI/GameUI.cs
git commit -m "Add Play again to the pause menu"
```

---

### Task 7: Play-mode check, web build and publish

- [ ] **Step 1: Play-mode check.** Open `Bootstrap` (`AgentScripts/open_bootstrap.cs`), enable auto tick and run in background, start play mode, wait 30 s. With a script, set `GameUI` to Playing (as `AgentScripts/play_1_boot.cs` does), then call the finale directly: teleport is not needed; instead run `Fireworks.Instance.PlayRing(new Vector3(415,0,310), 240f)` with `DayCycle.Instance.Day = 0.85f` and `Ignite`. Capture the game view at 15 s and 60 s (`unity command capture game_view ... --source screen`): bursts on more than one side over time, distant buildings dark with lit patches. Then call `DayCycle.Instance.Douse(14f)` while lowering `Day` to 0 over 60 s from a script coroutine-free loop of `script eval` calls, and capture at the end: the golden-hour look, `DayCycle.Instance.Ignited == false`. Console: no errors.
- [ ] **Step 2: Stop play mode**, turn run in background off, `git checkout -- .` for side effects.
- [ ] **Step 3: Web build.** Reimport the URP global settings (`Temp/reimport_urp.cs`), then `unity command build run --project-path . --format json -- --target WebGL --output-path WebBuild --options '[\"CleanBuildCache\",\"DetailedBuildReport\"]' --confirm true --timeout 600` and poll `unity command build status` until `completed`. The report must list `CoreBlit`.
- [ ] **Step 4: Browser check.** Serve `WebBuild` with `python -m http.server 8765 -d WebBuild` and run `python Temp/web_check.py http://localhost:8765/ Temp/web_check.png`: the city renders, no console errors.
- [ ] **Step 5: Publish.** Copy `WebBuild/Build` and `WebBuild/StreamingAssets` into `docs/` (not `index.html`, not `TemplateData`), `git checkout -- .` for Editor side effects, commit "Rebuild web player with the all-night fireworks", and push `main` to `origin`.
