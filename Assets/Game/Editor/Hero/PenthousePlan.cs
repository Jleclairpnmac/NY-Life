using System.Collections.Generic;
using NycGame.Story;
using UnityEngine;
using L = NycGame.EditorTools.HeroLayout;

namespace NycGame.EditorTools
{
    public enum PieceKind { Prop, Chandelier, Piano, FloorLamp, Bookcase, BackBar, CoffeeTable, Lantern, Topiary, Rug }

    /// <summary>
    /// One placed piece. <see cref="position"/> is world X and Z with Y measured up from the penthouse
    /// floor; <see cref="size"/> is the footprint before turning (local X by local Z).
    /// </summary>
    public readonly struct PlanItem
    {
        public readonly PieceKind kind;
        public readonly Prop prop;
        public readonly Vector3 position;
        public readonly float yaw;
        public readonly Vector2 size;
        public readonly float height;

        public PlanItem(PieceKind kind, Prop prop, Vector3 position, float yaw, Vector2 size, float height)
        {
            this.kind = kind;
            this.prop = prop;
            this.position = position;
            this.yaw = yaw;
            this.size = size;
            this.height = height;
        }

        /// <summary>Takes floor space and blocks walking. Rugs, chandeliers, rail lanterns, the back bar (on its cabinet) and wall art do not.</summary>
        public bool Solid => kind != PieceKind.Rug && kind != PieceKind.Chandelier && kind != PieceKind.Lantern
            && kind != PieceKind.BackBar && position.y < 0.3f;

        /// <summary>Floor rectangle; yaws are multiples of 90 degrees, so a quarter turn swaps the sides.</summary>
        public Rect Footprint
        {
            get
            {
                bool turned = Mathf.Abs(Mathf.DeltaAngle(yaw, 90f)) < 1f || Mathf.Abs(Mathf.DeltaAngle(yaw, -90f)) < 1f;
                var s = turned ? new Vector2(size.y, size.x) : size;
                return new Rect(position.x - s.x * 0.5f, position.z - s.y * 0.5f, s.x, s.y);
            }
        }
    }

    /// <summary>
    /// Every placement in the Art Deco penthouse and on its terrace, as data, so tests can check the
    /// layout without building a scene. <see cref="PenthouseBuilder"/> turns it into objects.
    /// </summary>
    public static class PenthousePlan
    {
        public static Rect Room => L.PenthouseRect;
        public static Rect Terrace => L.TierRect;
        public static readonly Rect Core = Rect.MinMaxRect(413.2f, 307.7f, 416.8f, 311.3f);
        public static readonly Rect[] BarBlocks = { Rect.MinMaxRect(408.5f, 316.2f, 421.5f, 317.1f), Rect.MinMaxRect(409f, 319.1f, 421f, 319.8f) };
        public static readonly Rect ArrivalFloor = Rect.MinMaxRect(412f, 301.5f, 418f, 307.7f);
        public static readonly Vector2 LiftDoor = new Vector2(415f, 307.2f);

        /// <summary>The glass walls between the terrace openings, 0.12 m thick.</summary>
        public static readonly Rect[] GlassWalls =
        {
            Rect.MinMaxRect(405f, 299.94f, 412f, 300.06f), Rect.MinMaxRect(418f, 299.94f, 425f, 300.06f),
            Rect.MinMaxRect(405f, 319.94f, 421f, 320.06f), Rect.MinMaxRect(423.5f, 319.94f, 425f, 320.06f),
            Rect.MinMaxRect(404.94f, 300f, 405.06f, 308.5f), Rect.MinMaxRect(404.94f, 311.5f, 405.06f, 320f),
            Rect.MinMaxRect(424.94f, 300f, 425.06f, 308.5f), Rect.MinMaxRect(424.94f, 311.5f, 425.06f, 320f),
        };

        /// <summary>Bouquet on the bar, pizza on the sunset-lounge table, bottle by the stools (Y above the floor).</summary>
        public static readonly (Gift gift, Vector3 position, float yaw)[] GiftSpots =
        {
            (Gift.Flowers, new Vector3(416.5f, 1.1f, 316.65f), 20f),
            (Gift.Pizza, new Vector3(407.5f, 0.4f, 312f), 12f),
            (Gift.Wine, new Vector3(411.6f, 1.1f, 316.6f), 0f),
        };

        /// <summary>Two groups at the west rail either side of the player's spot, two at the bar.</summary>
        public static readonly (float x, float z, float yaw)[] GuestSpots =
        {
            (402.4f, 300.6f, -70f), (403.6f, 299.4f, -40f), (404.2f, 301.4f, -100f),
            (402.6f, 314.2f, -110f), (403.9f, 315.6f, -150f), (402.5f, 316.4f, -80f),
            (411.2f, 314.4f, 20f), (413.0f, 314.2f, -20f),
        };

        /// <summary>Real-time point lights inside (Y above the floor); the fire bowl adds one more.</summary>
        public static readonly (Vector3 position, float range, float intensity)[] Lights =
        {
            (new Vector3(409f, 4.8f, 304f), 9f, 2.2f),
            (new Vector3(409f, 4.8f, 314f), 9f, 2.2f),
            (new Vector3(421f, 4.8f, 314f), 9f, 2.2f),
            (new Vector3(415f, 3.7f, 304.6f), 7f, 1.8f),
            (new Vector3(421.6f, 3.6f, 303.4f), 6f, 1.6f),
            (new Vector3(420.5f, 4.8f, 310.5f), 7f, 1.4f),
        };

        public static readonly Vector3 FireBowl = new Vector3(426.4f, 0.3f, 298.4f);
        public static readonly (float range, float intensity) FireLight = (6f, 2.2f);

        /// <summary>Walking routes from the elevator door, checked against every solid piece.</summary>
        public static readonly Vector2[][] Walks =
        {
            new[] { LiftDoor, new Vector2(412.2f, 307.2f), new Vector2(412.2f, 314.3f) },
            new[] { LiftDoor, new Vector2(406.6f, 307.2f), new Vector2(406.6f, 310f), new Vector2(402.6f, 310f) },
            new[] { LiftDoor, new Vector2(415f, 298.6f) },
            new[] { LiftDoor, new Vector2(423.6f, 307.2f), new Vector2(423.6f, 310f), new Vector2(427.2f, 310f) },
        };

        public static readonly IReadOnlyList<PlanItem> Items = BuildItems();

        static PlanItem P(Prop prop, float x, float z, float yaw, float w, float d, float h, float y = 0f) =>
            new PlanItem(PieceKind.Prop, prop, new Vector3(x, y, z), yaw, new Vector2(w, d), h);

        static PlanItem C(PieceKind kind, float x, float z, float yaw, float w, float d, float h, float y = 0f) =>
            new PlanItem(kind, Prop.StreetLamp, new Vector3(x, y, z), yaw, new Vector2(w, d), h);

        static List<PlanItem> BuildItems()
        {
            const float ceiling = L.PenthouseCeiling - 0.1f - L.PenthouseFloor;
            var items = new List<PlanItem>
            {
                // Arrival
                C(PieceKind.Chandelier, 415f, 304.6f, 0f, 1.2f, 1.2f, 1.6f, ceiling),

                // Grand living room: sofas face each other across the rug, armchairs face the south glass
                C(PieceKind.Rug, 408.7f, 303.6f, 0f, 5.6f, 4.4f, 0.01f),
                P(Prop.SofaVelvet, 406.3f, 303.6f, 90f, 1.58f, 0.66f, 0.8f),
                P(Prop.SofaVelvet, 411.1f, 303.6f, -90f, 1.58f, 0.66f, 0.8f),
                C(PieceKind.CoffeeTable, 408.7f, 303.6f, 90f, 1.2f, 0.7f, 0.4f),
                P(Prop.ArmChairVelvet, 407.7f, 305.9f, 180f, 0.85f, 0.77f, 1.07f),
                P(Prop.ArmChairVelvet, 409.7f, 305.9f, 180f, 0.85f, 0.77f, 1.07f),
                C(PieceKind.FloorLamp, 405.75f, 305.6f, 0f, 0.4f, 0.4f, 1.6f),
                C(PieceKind.FloorLamp, 411.65f, 305.6f, 0f, 0.4f, 0.4f, 1.6f),

                // Sunset lounge, facing west
                C(PieceKind.Rug, 408.4f, 312f, 0f, 3f, 2.6f, 0.01f),
                P(Prop.SofaWine, 409.3f, 312f, -90f, 1.58f, 0.66f, 0.8f),
                C(PieceKind.CoffeeTable, 407.5f, 312f, 90f, 1.2f, 0.6f, 0.4f),
                C(PieceKind.FloorLamp, 410f, 313.7f, 0f, 0.4f, 0.4f, 1.6f),

                // Deco bar: back-bar shelving stands on the existing cabinet
                C(PieceKind.BackBar, 415f, 319.55f, 180f, 8f, 0.32f, 1.6f, 1f),

                // Library and piano
                C(PieceKind.Bookcase, 417.03f, 309.5f, 90f, 3.2f, 0.45f, 2.6f),
                C(PieceKind.Bookcase, 424.77f, 314f, -90f, 3.6f, 0.45f, 2.6f),
                C(PieceKind.Piano, 420.8f, 313.4f, 180f, 1.5f, 2.8f, 1f),
                P(Prop.ArmChairLeather, 418.65f, 308.95f, -90f, 0.85f, 0.77f, 1.07f),
                P(Prop.ArmChairLeather, 418.65f, 310.85f, -90f, 0.85f, 0.77f, 1.07f),
                P(Prop.SideTable, 418.65f, 309.9f, 0f, 0.55f, 0.45f, 0.55f),
                C(PieceKind.FloorLamp, 417.7f, 312f, 0f, 0.4f, 0.4f, 1.6f),

                // Dining for eight
                C(PieceKind.Chandelier, 421.6f, 303.4f, 0f, 1f, 1f, 1.5f, ceiling),
                P(Prop.DiningTable, 421.6f, 303.4f, 0f, 2.26f, 1.39f, 0.88f),
                P(Prop.DiningChair, 419.75f, 303.4f, 90f, 0.67f, 0.66f, 1.06f),
                P(Prop.DiningChair, 423.45f, 303.4f, -90f, 0.67f, 0.66f, 1.06f),

                // Art on the core: one by the doors, two on the west face
                P(Prop.ArtFancy, 413.75f, 307.68f, 180f, 0.6f, 0.02f, 0.46f, 1.4f),
                P(Prop.ArtTall, 413.18f, 308.6f, -90f, 0.59f, 0.02f, 0.84f, 1.3f),
                P(Prop.ArtWide, 413.18f, 310.4f, -90f, 0.75f, 0.03f, 0.5f, 1.55f),

                // Terrace
                P(Prop.LoungeChair, 413f, 297.8f, 180f, 0.75f, 0.85f, 0.95f),
                P(Prop.LoungeChair, 417f, 297.8f, 180f, 0.75f, 0.85f, 0.95f),
                P(Prop.Daybed, 427.55f, 304.5f, -90f, 1.97f, 0.85f, 1.13f),
                P(Prop.Daybed, 427.55f, 315.5f, -90f, 1.97f, 0.85f, 1.13f),
                P(Prop.FirePit, FireBowl.x, FireBowl.z, 0f, 1.45f, 1.43f, 0.39f),
            };
            for (int i = 0; i < 5; i++)
                items.Add(P(Prop.BarStool, 410f + i * 2.5f, 315.4f, 0f, 0.5f, 0.5f, 0.78f));
            foreach (float x in new[] { 420.85f, 421.6f, 422.35f })
            {
                items.Add(P(Prop.DiningChair, x, 301.95f, 0f, 0.67f, 0.66f, 1.06f));
                items.Add(P(Prop.DiningChair, x, 304.85f, 180f, 0.67f, 0.66f, 1.06f));
            }
            foreach (var (x, z) in new[] { (405.8f, 300.8f), (424.2f, 300.8f), (405.8f, 319.2f), (424.2f, 319.2f) })
                items.Add(P(Prop.PottedPlant, x, z, 0f, 0.5f, 0.5f, 1.25f));
            foreach (var (x, z) in new[] { (409.5f, 297.6f), (420.5f, 297.6f), (409.5f, 322.4f), (420.5f, 322.4f) })
                items.Add(C(PieceKind.Topiary, x, z, 0f, 0.6f, 0.6f, 1.3f));

            // Lanterns on every other rail post of the south, north and east rails (the posts HeroTowerBuilder makes).
            var t = Terrace;
            const float inset = 0.15f, post = 2.8f, rail = 1.16f;
            float rx0 = t.xMin + inset, rx1 = t.xMax - inset, rz0 = t.yMin + inset, rz1 = t.yMax - inset;
            for (int k = 2; k <= 8; k += 2)
            {
                items.Add(C(PieceKind.Lantern, rx0 + k * post, rz0, 0f, 0.2f, 0.2f, 0.45f, rail));
                items.Add(C(PieceKind.Lantern, rx0 + k * post, rz1, 0f, 0.2f, 0.2f, 0.45f, rail));
                items.Add(C(PieceKind.Lantern, rx1, rz0 + k * post, 0f, 0.2f, 0.2f, 0.45f, rail));
            }
            return items;
        }
    }
}
