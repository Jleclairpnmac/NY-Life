using System.Collections;
using NycGame.Audio;
using NycGame.Fx;
using NycGame.Look;
using NycGame.Player;
using NycGame.UI;
using NycGame.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NycGame.Story
{
    public enum EveningState { Opening, Exploring, Ascending, Finale, Night, Morning }
    public enum Outcome { None, OnTime, Late }
    public enum Gift { Flowers, Pizza, Wine }

    /// <summary>The evening's clock: 7:42 PM at the first click, sunset at 7:51 PM. Pure, so it is unit tested.</summary>
    public static class EveningClock
    {
        public const int StartMinute = 42, SunsetMinute = 51;

        /// <summary>Minutes past 7 PM after <paramref name="elapsed"/> seconds of play.</summary>
        public static int MinutesPastSeven(float elapsed, float sunsetSeconds) =>
            StartMinute + Mathf.FloorToInt(Mathf.Max(0f, elapsed) / sunsetSeconds * (SunsetMinute - StartMinute) + 1e-4f);

        public static string Text(float elapsed, float sunsetSeconds)
        {
            int m = MinutesPastSeven(elapsed, sunsetSeconds);
            return $"{7 + m / 60}:{m % 60:00} PM";
        }

        /// <summary>Sun position while exploring: golden for longer, then sinking toward <paramref name="maxDay"/>.</summary>
        public static float ExploringDay(float elapsed, float sunsetSeconds, float maxDay) =>
            maxDay * Mathf.Pow(Mathf.Clamp01(elapsed / sunsetSeconds), 1.4f);

        public static bool IsLate(float elapsed, float sunsetSeconds) => elapsed >= sunsetSeconds;
    }

    /// <summary>
    /// Owns the run: the opening, the clock and the sun while exploring, gifts, Mara's texts, the
    /// elevator, the finale on the terrace, the night and the morning after. One owner; everything else reacts.
    /// </summary>
    public class Evening : MonoBehaviour
    {
        public const float IgniteDay = 0.62f, NightDay = 0.85f;

        public static Evening Instance { get; private set; }

        [Header("Timing")]
        public float sunsetSeconds = 300f;
        [Range(0f, 1f)] public float exploringMaxDay = 0.55f;
        public float lateSetSeconds = 20f;
        public float showSeconds = 240f;
        public float sunriseSeconds = 60f, douseSeconds = 14f;

        [Header("Scene")]
        public PlayerController player;
        public AreaTracker areaTracker;
        public OpeningShot opening;
        public FinaleShot finale;
        public Vector3 meridian = new Vector3(415f, 0f, 310f);
        public Vector3 terraceSpot = new Vector3(403.4f, 224f, 307.2f);
        public float terraceYaw = -90f;

        public EveningState State { get; private set; } = EveningState.Opening;
        public Outcome Outcome { get; private set; }
        public float Elapsed { get; private set; }
        public bool Arrived { get; private set; }
        public int GiftCount { get; private set; }
        public bool Has(Gift gift) => (gifts & (1 << (int)gift)) != 0;
        public int Gifts => gifts;

        int gifts;
        bool ignited, lateRunning, finaleStarted, warnedLow, warnedMinute;
        float arrivalElapsed;
        Transform carried;
        PlayerAnimator animator;

        GameUI UI => GameUI.Instance;

        void Awake()
        {
            Instance = this;
            GameUI.EnsureExists();
            if (player != null) animator = player.GetComponentInChildren<PlayerAnimator>();
        }

        void OnEnable()
        {
            GameUI.Began += Begin;
            if (areaTracker != null) areaTracker.Changed += OnArea;
        }

        void OnDisable()
        {
            GameUI.Began -= Begin;
            if (areaTracker != null) areaTracker.Changed -= OnArea;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Start()
        {
            if (UI != null)
            {
                UI.ResetStory();
                UI.SetLetterbox(true, 0f);
            }
            if (DayCycle.Instance != null) DayCycle.Instance.Day = 0f;
            if (opening != null) opening.StartAttract();
        }

        void Begin()
        {
            if (State != EveningState.Opening) return;
            StartCoroutine(OpeningRoutine());
        }

        IEnumerator OpeningRoutine()
        {
            UI.Cinematic = true;
            if (opening != null) yield return opening.Dive();
            UI.SetLetterbox(false, 1.2f);
            UI.Cinematic = false;
            State = EveningState.Exploring;
            UI.ShowClock(true);
            UI.SetClock(EveningClock.Text(0f, sunsetSeconds), false);

            yield return new WaitForSeconds(2f);
            Text("Party's on the Meridian roof at sunset. Don't be late!");
            yield return new WaitForSeconds(6f);
            Text("Grab flowers? Or pizza. Or wine. Or all three.");
            UI.ShowTray(true);
        }

        void Update()
        {
            bool clockRunning = !Arrived && (State == EveningState.Exploring || State == EveningState.Ascending);
            if (clockRunning)
            {
                Elapsed += Time.deltaTime;
                float remaining = sunsetSeconds - Elapsed;
                if (!ignited && !lateRunning && DayCycle.Instance != null)
                    DayCycle.Instance.Day = EveningClock.ExploringDay(Elapsed, sunsetSeconds, exploringMaxDay);
                UI.SetClock(EveningClock.Text(Elapsed, sunsetSeconds), remaining < 60f && remaining > 0f);

                if (!warnedLow && Elapsed > sunsetSeconds * 0.5f && State == EveningState.Exploring)
                {
                    warnedLow = true;
                    Text("Sun's getting low...");
                }
                if (!warnedMinute && remaining < 60f && State == EveningState.Exploring)
                {
                    warnedMinute = true;
                    Text("One minute!! Where are you?");
                }
                if (EveningClock.IsLate(Elapsed, sunsetSeconds) && !lateRunning && !ignited) StartCoroutine(LateSunset());
            }
        }

        void OnArea(Area area)
        {
            switch (area)
            {
                case Area.Elevator:
                    if (State == EveningState.Exploring) State = EveningState.Ascending;
                    break;
                case Area.Penthouse:
                    Arrive();
                    break;
                case Area.Terrace:
                    Arrive();
                    if (!finaleStarted) StartCoroutine(Finale());
                    break;
            }
        }

        void Arrive()
        {
            if (Arrived || State == EveningState.Opening) return;
            Arrived = true;
            arrivalElapsed = Elapsed;
            Outcome = ignited || lateRunning ? Outcome.Late : Outcome.OnTime;
            UI.SetClock(EveningClock.Text(arrivalElapsed, sunsetSeconds), false);
            if (carried != null) carried.gameObject.SetActive(false);
            animator?.Carry(false);
            PartyRoom.Instance?.ShowGifts(gifts);
            if (Outcome == Outcome.OnTime) Text(GiftCount > 0 ? "You brought stuff!! Come out to the terrace." : "You made it! We're out on the terrace.");
            else Text("Finally!! Get out here, fireworks any second.");
        }

        // ---------- sunset and the city lighting up ----------

        IEnumerator LateSunset()
        {
            lateRunning = true;
            var day = DayCycle.Instance;
            float from = day != null ? day.Day : exploringMaxDay;
            for (float t = 0f; t < lateSetSeconds; t += Time.deltaTime)
            {
                float d = Mathf.Lerp(from, NightDay, Mathf.SmoothStep(0f, 1f, t / lateSetSeconds));
                if (day != null) day.Day = d;
                if (!ignited && d >= IgniteDay) Ignite();
                yield return null;
            }
            if (day != null) day.Day = NightDay;
            if (!ignited) Ignite();
            if (!Arrived) Text("Sun's down. You missed it!! Fireworks soon, hurry.");
        }

        void Ignite()
        {
            if (ignited) return;
            ignited = true;
            DayCycle.Instance?.Ignite(meridian, 6f);
            EveningSounds.PowerOn();
        }

        // ---------- the finale ----------

        IEnumerator Finale()
        {
            finaleStarted = true;
            State = EveningState.Finale;
            UI.Cinematic = true;
            yield return UI.Fade(1f, 0.45f);

            player.Teleport(terraceSpot, terraceYaw);
            if (finale != null) finale.Begin();
            UI.SetLetterbox(true, 0f);
            yield return new WaitForSeconds(0.15f);
            yield return UI.Fade(0f, 0.9f);

            var day = DayCycle.Instance;
            if (Outcome == Outcome.OnTime && day != null)
            {
                float from = day.Day;
                const float sunsetDuration = 14f; // long enough to watch the gold go and the city switch on
                for (float t = 0f; t < sunsetDuration; t += Time.deltaTime)
                {
                    day.Day = Mathf.Lerp(from, NightDay, Mathf.SmoothStep(0f, 1f, t / sunsetDuration));
                    if (!ignited && day.Day >= IgniteDay) Ignite();
                    yield return null;
                }
                day.Day = NightDay;
                if (!ignited) Ignite();
                yield return new WaitForSeconds(1.5f);
            }
            else
            {
                if (!ignited) Ignite();
                yield return new WaitForSeconds(1.2f);
            }

            EveningMusic.Instance?.Play(3f);
            Fireworks.Instance?.PlayRing(new Vector3(meridian.x, 0f, meridian.z), showSeconds);
            // The opening salvo and the messages go off in front of the crane's end pose, so the shot holds them all.
            if (finale != null)
            {
                finale.Settle(3f);
                Fireworks.Instance?.PlayGrandOpening(finale.endPosition, finale.endLook);
            }
            else if (Camera.main != null)
            {
                var eye = Camera.main.transform;
                Fireworks.Instance?.PlayGrandOpening(eye.position, eye.position + eye.forward);
            }
            yield return new WaitForSeconds(0.8f);
            PartyRoom.Instance?.Cheer(true);
            EveningSounds.Cheer(terraceSpot + Vector3.right * 6f, 4f);
            animator?.Celebrate(true);

            // Long enough for the salvo, the two messages and their sparkle down (about 13 s after the first launch).
            yield return new WaitForSeconds(13.5f);
            if (finale != null) finale.End();
            UI.SetLetterbox(false, 1.5f);
            animator?.Celebrate(false);
            UI.Cinematic = false;
            State = EveningState.Night;

            // The summary waits for the show to end, so it never covers the closing ring of willows.
            yield return new WaitForSeconds(20f);
            while (Fireworks.Instance != null && Fireworks.Instance.Playing) yield return null;
            yield return new WaitForSeconds(2.5f);
            PartyRoom.Instance?.Cheer(false);
            UI.ShowMessage(SummaryText(EveningClock.Text(arrivalElapsed, sunsetSeconds), Outcome, GiftCount), 8f);
            StartCoroutine(Morning());
        }

        // ---------- morning ----------

        /// <summary>The sunset in reverse: the sun climbs back where it set and the city switches off from the horizon in.</summary>
        IEnumerator Morning()
        {
            State = EveningState.Morning;
            EveningMusic.Instance?.Stop(6f);
            UI.ShowClock(false); // frozen at the arrival time, which the summary already shows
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

        // ---------- gifts ----------

        /// <summary>Called by a <see cref="GiftCounter"/>: the item on the counter pops into the right hand.</summary>
        public void Collect(Gift gift, Transform item)
        {
            if (Has(gift) || Arrived) return;
            gifts |= 1 << (int)gift;
            GiftCount++;
            EveningSounds.Chime(item != null ? item.position : (Vector3?)null);
            UI.ShowTray(true);
            UI.SetGift((int)gift, true);
            if (item != null) StartCoroutine(PopToHand(gift, item));
            if (GiftCount == 3) Text("Wait, all three?? You're my favorite.");
        }

        IEnumerator PopToHand(Gift gift, Transform item)
        {
            if (carried != null) carried.gameObject.SetActive(false);
            carried = item;
            Transform hand = animator != null ? animator.RightHand : null;
            if (hand == null) hand = player.transform;
            item.SetParent(hand, true);
            // On the Player layer so the camera's obstacle avoidance ignores it.
            int layer = player.gameObject.layer;
            foreach (var t in item.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer;
            Vector3 fromPos = item.localPosition;
            Quaternion fromRot = item.localRotation;
            animator?.Carry(gift != Gift.Wine && hand != player.transform);
            var (toPos, toRot) = HandPose(gift, hand == player.transform);
            Vector3 scale = item.localScale;
            const float seconds = 0.35f;
            for (float t = 0f; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                item.localPosition = Vector3.Lerp(fromPos, toPos, k);
                item.localRotation = Quaternion.Slerp(fromRot, toRot, k);
                item.localScale = scale * (1f + 0.25f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / seconds)));
                yield return null;
            }
            item.localPosition = toPos;
            item.localRotation = toRot;
            item.localScale = scale;
        }

        /// <summary>Where each gift sits in the right hand (or in front of the body when there is no hand
        /// socket). The socket is the grip: +Y up and +Z forward with the arm hanging; gifts pivot at their base.
        /// Flowers and pizza ride on the bent forearm (<see cref="PlayerAnimator.Carry"/>), so their poses are
        /// written for a level hand and turned by the bend.</summary>
        static (Vector3, Quaternion) HandPose(Gift gift, bool body)
        {
            if (body) return (new Vector3(0.3f, 1.0f, 0.3f), Quaternion.identity);
            var level = Quaternion.Euler(PlayerAnimator.CarryBend, 0f, 0f);
            switch (gift)
            {
                // Held up in front, stems in the fist, leaning a little toward the viewer.
                case Gift.Flowers: return (level * new Vector3(0f, -0.1f, 0.03f), level * Quaternion.Euler(10f, 0f, 0f));
                // Flat, gripped by its right edge, across the front of his waist.
                case Gift.Pizza: return (level * new Vector3(-0.17f, -0.04f, 0.06f), level);
                // Hanging at his side, held round the label.
                default: return (new Vector3(0f, -0.13f, 0f), Quaternion.identity);
            }
        }

        // ---------- helpers ----------

        public static string SummaryText(string time, Outcome outcome, int giftCount) =>
            $"{time}  ·  {(outcome == Outcome.OnTime ? "Made it for sunset" : "Fashionably late")}  ·  " +
            (giftCount == 3 ? "Brought all 3 gifts" : $"Brought {giftCount} of 3 gifts");

        void Text(string body)
        {
            EveningSounds.PhoneBuzz();
            UI.ShowText("MARA", body);
        }

        public static void Restart()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            SceneManager.LoadScene(0);
        }
    }
}
