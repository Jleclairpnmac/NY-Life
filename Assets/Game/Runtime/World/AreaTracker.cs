using System;
using System.Collections.Generic;
using UnityEngine;

namespace NycGame.World
{
    /// <summary>Tracks which <see cref="AreaZone"/> the player stands in; consumers read <see cref="Current"/>.</summary>
    public class AreaTracker : MonoBehaviour
    {
        readonly List<AreaZone> inside = new List<AreaZone>();
        Area? overrideArea;

        public Area Current { get; private set; } = Area.Street;
        public event Action<Area> Changed;

        public void SetOverride(Area? area)
        {
            overrideArea = area;
            Refresh();
        }

        void OnTriggerEnter(Collider other)
        {
            var zone = other.GetComponent<AreaZone>();
            if (zone != null && !inside.Contains(zone)) { inside.Add(zone); Refresh(); }
        }

        void OnTriggerExit(Collider other)
        {
            var zone = other.GetComponent<AreaZone>();
            if (zone != null && inside.Remove(zone)) Refresh();
        }

        void Update()
        {
            if (inside.RemoveAll(z => z == null || !z.isActiveAndEnabled) > 0) Refresh();
        }

        void Refresh()
        {
            Area next = Area.Street;
            int best = int.MinValue;
            foreach (var zone in inside)
            {
                if (zone.priority > best) { best = zone.priority; next = zone.area; }
            }
            if (overrideArea.HasValue) next = overrideArea.Value;
            if (next == Current) return;
            Current = next;
            Changed?.Invoke(next);
        }
    }
}
