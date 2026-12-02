using UnityEngine;

namespace NycGame.Life
{
    /// <summary>Avenue traffic moves along Z (north/south); street traffic moves along X (east/west).</summary>
    public enum Approach { Avenue, Street }

    public enum Light { Green, Yellow, Red }

    public enum WalkSignal { Walk, Flashing, DontWalk }

    public class SignalTiming
    {
        public float avenueGreen = 24f;
        public float avenueYellow = 3f;
        public float streetGreen = 16f;
        public float streetYellow = 3f;
        public float allRed = 1.5f;
        public float flashSeconds = 6f;

        public float Cycle => avenueGreen + avenueYellow + allRed + streetGreen + streetYellow + allRed;
        public float StreetGreenStart => avenueGreen + avenueYellow + allRed;
    }

    /// <summary>
    /// Two-phase signal cycle shared by every intersection, each shifted by its own offset. The walk signal for
    /// people moving parallel to a road is on during that road's green and flashes for its last seconds.
    /// </summary>
    public class SignalController
    {
        public const int VisualRows = 81;

        readonly SignalTiming timing;
        readonly float[] offsets;

        public SignalController(SignalTiming timing, float[] offsets)
        {
            this.timing = timing;
            this.offsets = offsets;
        }

        public int Count => offsets.Length;
        public float Time { get; private set; }
        public SignalTiming Timing => timing;

        public void Tick(float dt) => Time += dt;

        public float LocalTime(int intersection) => Mathf.Repeat(Time - offsets[intersection], timing.Cycle);

        public Light CarLight(int intersection, Approach approach)
        {
            float t = LocalTime(intersection);
            if (approach == Approach.Avenue)
                return t < timing.avenueGreen ? Light.Green : t < timing.avenueGreen + timing.avenueYellow ? Light.Yellow : Light.Red;
            float s = t - timing.StreetGreenStart;
            if (s < 0f) return Light.Red;
            return s < timing.streetGreen ? Light.Green : s < timing.streetGreen + timing.streetYellow ? Light.Yellow : Light.Red;
        }

        /// <summary>Signal for people walking parallel to <paramref name="parallelTo"/> traffic.</summary>
        public WalkSignal Walk(int intersection, Approach parallelTo)
        {
            float t = LocalTime(intersection);
            float start = parallelTo == Approach.Avenue ? 0f : timing.StreetGreenStart;
            float green = parallelTo == Approach.Avenue ? timing.avenueGreen : timing.streetGreen;
            float s = t - start;
            if (s < 0f || s >= green) return WalkSignal.DontWalk;
            return s < green - timing.flashSeconds ? WalkSignal.Walk : WalkSignal.Flashing;
        }

        /// <summary>Row in the bulb state atlas. Walk codes: 0 = walking man, 1 = hand lit, 2 = hand dark.</summary>
        public static int VisualRow(Light avenue, Light street, int walkAvenue, int walkStreet) =>
            (int)avenue * 27 + (int)street * 9 + walkAvenue * 3 + walkStreet;
    }
}
