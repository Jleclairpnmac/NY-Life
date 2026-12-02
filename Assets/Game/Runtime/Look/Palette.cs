using UnityEngine;

namespace NycGame.Look
{
    /// <summary>Single source for the game's key colors. Every generated material reads from it.</summary>
    [CreateAssetMenu(menuName = "NYC/Palette", fileName = "Palette")]
    public class Palette : ScriptableObject
    {
        [Header("Sky and light")]
        public Color sun = new Color(1f, 0.72f, 0.46f);
        public Color haze = new Color(0.86f, 0.62f, 0.5f);
        public Color windowGlow = new Color(1f, 0.74f, 0.42f);

        [Header("City")]
        public Color asphalt = new Color(0.36f, 0.36f, 0.38f);
        public Color roadPaint = new Color(0.92f, 0.91f, 0.86f);
        public Color windowGlass = new Color(0.1f, 0.13f, 0.16f);
        public Color curtainGlass = new Color(0.32f, 0.44f, 0.52f);
        public Color brass = new Color(0.83f, 0.66f, 0.36f);
        public Color waterTowerWood = new Color(0.42f, 0.3f, 0.2f);
        public Color farBrick = new Color(0.55f, 0.33f, 0.26f);
        public Color farStone = new Color(0.78f, 0.7f, 0.6f);
        public Color farGrey = new Color(0.55f, 0.55f, 0.57f);

        [Header("Suit")]
        public Color suit = new Color(0.035f, 0.035f, 0.04f);
        public Color shirt = new Color(0.93f, 0.93f, 0.92f);
        public Color tie = new Color(0.08f, 0.1f, 0.18f);
        public Color skin = new Color(0.78f, 0.6f, 0.48f);
        public Color hair = new Color(0.12f, 0.08f, 0.06f);
        public Color shoes = new Color(0.02f, 0.02f, 0.02f);
    }
}
