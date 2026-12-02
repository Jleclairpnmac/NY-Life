using UnityEngine;

namespace NycGame.EditorTools
{
    /// <summary>Shared dimensions of the hero tower ("The Meridian"), its lobby, elevator and penthouse.</summary>
    public static class HeroLayout
    {
        public const float SidewalkTop = 0.15f;

        public static Vector2 Center = new Vector2(415f, 310f);

        public const float PodiumSize = 44f;
        public const float LobbyHeight = 8f;
        public const float PodiumHeight = 30f;
        public const float ShaftSize = 34f;
        public const float ShaftTop = 200f;
        public const float TierSize = 28f;
        public const float PenthouseFloor = 224f;
        public const float PenthouseSize = 20f;
        public const float PenthouseCeiling = 229.5f;
        public const int PenthouseFloorNumber = 57;

        public static float PodiumFront => Center.y - PodiumSize / 2f;          // z = 288
        public static Rect PodiumRect => new Rect(Center.x - PodiumSize / 2f, Center.y - PodiumSize / 2f, PodiumSize, PodiumSize);
        public static Rect LobbyRect => new Rect(Center.x - 15f, PodiumFront, 30f, 20f); // back wall at z = 308
        public static Rect ShaftRect => Square(ShaftSize);
        public static Rect TierRect => Square(TierSize);
        public static Rect PenthouseRect => Square(PenthouseSize);

        // Elevator car interior; the door faces -Z onto the lobby back wall / penthouse core front.
        public static float CarDoorZ => LobbyRect.yMax + 0.2f;                  // 308.2
        public static Rect CarRect => new Rect(Center.x - 1.3f, CarDoorZ, 2.6f, 2.6f);
        public const float CarHeight = 2.8f;
        public const float DoorWidth = 1.3f;
        public const float DoorHeight = 2.3f;
        public const float DecorativeCarOffset = 4f;

        public static Vector3 PlayerSpawn => new Vector3(Center.x, SidewalkTop, 262f);

        static Rect Square(float size) => new Rect(Center.x - size / 2f, Center.y - size / 2f, size, size);
    }
}
