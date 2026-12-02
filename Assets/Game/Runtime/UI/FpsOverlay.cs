using NycGame.Life;
using UnityEngine;

namespace NycGame.UI
{
    /// <summary>
    /// Frame rate and city sim readout, enabled by "fps" in the page URL (WebGL) or -fps on the command
    /// line. Also logs a line every few seconds so a headless browser can scrape it from the console.
    /// </summary>
    public class FpsOverlay : MonoBehaviour
    {
        const float SmoothTime = 0.5f;
        const float LogInterval = 5f;
        const float TextInterval = 0.25f;

        static readonly Color Panel = new Color(0.04f, 0.04f, 0.05f, 0.78f);
        static readonly Color TextColor = new Color(0.95f, 0.93f, 0.89f);

        [SerializeField] CityLife life;

        float fps, logTimer = LogInterval, textTimer;
        string text = "";
        GUIStyle style;
        Texture2D background;

        void Awake()
        {
            if (!Requested()) { enabled = false; return; }
            if (life == null) life = FindAnyObjectByType<CityLife>();
        }

        static bool Requested()
        {
            if ((Application.absoluteURL ?? "").ToLowerInvariant().Contains("fps")) return true;
            if (Application.platform == RuntimePlatform.WebGLPlayer) return false;
            foreach (var arg in System.Environment.GetCommandLineArgs())
                if (arg == "-fps") return true;
            return false;
        }

        void OnDestroy()
        {
            if (background != null) Destroy(background);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f) return;
            fps = fps <= 0f ? 1f / dt : Mathf.Lerp(fps, 1f / dt, 1f - Mathf.Exp(-dt / SmoothTime));

            int cars = life != null ? life.CarCount : 0;
            int people = life != null ? life.PeopleCount : 0;
            float sim = life != null ? life.SimMilliseconds : 0f;

            if ((textTimer -= dt) <= 0f)
            {
                textTimer = TextInterval;
                text = $"FPS {fps:F1}\nCars {cars}\nPeople {people}\nSim {sim:F2} ms";
            }
            if ((logTimer -= dt) <= 0f)
            {
                logTimer = LogInterval;
                Debug.Log($"[fps] {fps:F1} cars={cars} people={people} sim={sim:F2}ms");
            }
        }

        void OnGUI()
        {
            if (style == null)
            {
                background = new Texture2D(1, 1);
                background.SetPixel(0, 0, Panel);
                background.Apply();
                style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    padding = new RectOffset(10, 10, 8, 8),
                };
                style.normal.background = background;
                style.normal.textColor = TextColor;
            }
            GUI.Label(new Rect(10f, 10f, 180f, 96f), text, style);
        }
    }
}
