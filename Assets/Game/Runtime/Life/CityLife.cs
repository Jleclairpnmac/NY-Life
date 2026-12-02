using UnityEngine;

namespace NycGame.Life
{
    /// <summary>Runs the living city: signals, traffic, pedestrians and their visuals.</summary>
    public class CityLife : MonoBehaviour
    {
        public TrafficSim Traffic { get; private set; }
        public PedestrianSim People { get; private set; }
        public float SimMilliseconds { get; private set; }
        public int CarCount => Traffic?.Cars.Count ?? 0;
        public int PeopleCount => People?.People.Count ?? 0;

        /// <summary>Raised every frame after the simulations tick, while <see cref="TrafficSim.Honks"/> is valid.</summary>
        public event System.Action AfterTick;
    }
}
