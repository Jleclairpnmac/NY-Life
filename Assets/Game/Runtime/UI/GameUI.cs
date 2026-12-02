using NycGame.Core;
using NycGame.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace NycGame.UI
{
    /// <summary>
    /// Runtime-built HUD (interaction prompt, floor counter, messages), the click-to-play overlay and
    /// the pause menu. Owns cursor lock: playing = locked, anything else = free cursor.
    /// </summary>
    public class GameUI : MonoBehaviour
    {
        enum Mode { ClickToPlay, Playing, Paused }

        static readonly Color Panel = new Color(0.04f, 0.04f, 0.05f, 0.78f);
        static readonly Color Accent = new Color(0.86f, 0.69f, 0.38f);
        static readonly Color TextColor = new Color(0.95f, 0.93f, 0.89f);

        public static GameUI Instance { get; private set; }

        Mode mode = Mode.ClickToPlay;
        RectTransform root;
        GameObject promptBox, floorBox, messageBox, clickOverlay, pauseMenu, loadingOverlay;
        TextMeshProUGUI promptText, floorText, messageText, loadingText;
        Image loadingFill;
        float messageUntil;
        Slider sensitivitySlider, volumeSlider;
        Toggle invertToggle;
        Button[] qualityButtons;

        public bool IsPlaying => mode == Mode.Playing;

        public static void EnsureExists()
        {
            if (Instance != null) return;
            new GameObject("GameUI").AddComponent<GameUI>();
        }

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            _ = GameServices.Settings;
            GameInput.EnsureEnabled();
            Build();
            SetMode(Mode.ClickToPlay);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (messageBox.activeSelf && Time.unscaledTime > messageUntil) messageBox.SetActive(false);
            if (loadingOverlay.activeSelf) return;

            switch (mode)
            {
                case Mode.Playing:
                    if (GameInput.Pause.WasPressedThisFrame() || Cursor.lockState != CursorLockMode.Locked)
                        SetMode(Mode.Paused);
                    break;
                case Mode.Paused:
                    if (GameInput.Pause.WasPressedThisFrame()) SetMode(Mode.Playing);
                    break;
            }
        }

        void SetMode(Mode next)
        {
            mode = next;
            bool playing = next == Mode.Playing;
            Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing;
            clickOverlay.SetActive(next == Mode.ClickToPlay && !loadingOverlay.activeSelf);
            pauseMenu.SetActive(next == Mode.Paused);
            Time.timeScale = next == Mode.Paused ? 0f : 1f;
            AudioListener.pause = next == Mode.Paused;
            if (next == Mode.Paused) RefreshSettingsWidgets();
            if (!playing) SetPrompt(null);
        }

        // ---------- public HUD API ----------

        public void SetPrompt(string prompt)
        {
            bool show = !string.IsNullOrEmpty(prompt) && mode == Mode.Playing;
            promptBox.SetActive(show);
            if (show) promptText.text = $"<color=#DDB061><b>E</b></color>   {prompt}";
        }

        public void ShowFloor(int floor, bool goingUp)
        {
            floorBox.SetActive(true);
            string label = floor <= 1 ? "L" : floor >= 57 ? "PH" : floor.ToString();
            floorText.text = $"{(goingUp ? "\u25B2" : "\u25BC")}  {label}";
        }

        public void HideFloor() => floorBox.SetActive(false);

        public void ShowMessage(string text, float seconds = 4f)
        {
            messageText.text = text;
            messageBox.SetActive(true);
            messageUntil = Time.unscaledTime + seconds;
        }

        public void ShowLoading(float progress01)
        {
            loadingOverlay.SetActive(true);
            clickOverlay.SetActive(false);
            loadingFill.fillAmount = progress01;
            loadingText.text = $"LOADING  {Mathf.RoundToInt(progress01 * 100f)}%";
        }

        public void HideLoading()
        {
            loadingOverlay.SetActive(false);
            SetMode(Mode.ClickToPlay);
        }

        // ---------- construction ----------

        void Build()
        {
            var canvasGo = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            root = canvasGo.GetComponent<RectTransform>();

            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
                es.transform.SetParent(transform, false);
            }

            promptBox = Box("Prompt", new Vector2(0.5f, 0f), new Vector2(0f, 120f), new Vector2(520f, 64f), Panel);
            promptText = Label(promptBox.transform, "", 30, TextAlignmentOptions.Center);

            floorBox = Box("Floor", new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(220f, 80f), Panel);
            floorText = Label(floorBox.transform, "", 42, TextAlignmentOptions.Center);
            floorText.color = Accent;
            floorBox.SetActive(false);

            messageBox = Box("Message", new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(900f, 60f), Panel);
            messageText = Label(messageBox.transform, "", 26, TextAlignmentOptions.Center);
            messageBox.SetActive(false);

            BuildClickOverlay();
            BuildPauseMenu();
            BuildLoadingOverlay();
        }

        void BuildClickOverlay()
        {
            clickOverlay = FullScreen("ClickToPlay", new Color(0f, 0f, 0f, 0.45f));
            var title = Label(clickOverlay.transform, "NEW YORK", 110, TextAlignmentOptions.Center);
            title.characterSpacing = 30f;
            title.color = Accent;
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 140f), new Vector2(1400f, 160f));
            var sub = Label(clickOverlay.transform, "Click to explore", 40, TextAlignmentOptions.Center);
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), new Vector2(900f, 60f));
            var help = Label(clickOverlay.transform,
                "WASD  move     Mouse  look     Shift  run     Space  jump     E  interact     Wheel  zoom     Esc  pause",
                24, TextAlignmentOptions.Center);
            help.color = new Color(1f, 1f, 1f, 0.75f);
            Place(help.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -60f), new Vector2(1600f, 40f));

            var button = clickOverlay.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.onClick.AddListener(() => SetMode(Mode.Playing));
        }

        void BuildPauseMenu()
        {
            pauseMenu = FullScreen("PauseMenu", new Color(0f, 0f, 0f, 0.55f));
            var panel = Box("Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 640f), Panel, pauseMenu.transform);

            var title = Label(panel.transform, "PAUSED", 56, TextAlignmentOptions.Center);
            title.color = Accent;
            title.characterSpacing = 20f;
            Place(title.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -70f), new Vector2(560f, 80f));

            var settings = GameServices.Settings;
            sensitivitySlider = SliderRow(panel.transform, "Mouse sensitivity", -170f, 0.1f, 5f, v => settings.MouseSensitivity = v);
            volumeSlider = SliderRow(panel.transform, "Volume", -250f, 0f, 1f, v => settings.Volume = v);
            invertToggle = ToggleRow(panel.transform, "Invert mouse Y", -330f, v => settings.InvertY = v);

            var qLabel = Label(panel.transform, "Quality", 26, TextAlignmentOptions.Left);
            Place(qLabel.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, -410f), new Vector2(240f, 40f));
            string[] names = { "Low", "Medium", "High" };
            qualityButtons = new Button[3];
            for (int i = 0; i < 3; i++)
            {
                int level = i;
                qualityButtons[i] = MakeButton(panel.transform, names[i], new Vector2(40f + i * 120f, -410f), new Vector2(110f, 44f), 22,
                    () => { settings.Quality = level; RefreshSettingsWidgets(); });
            }

            MakeButton(panel.transform, "RESUME", new Vector2(0f, -540f), new Vector2(300f, 64f), 30, () =>
            {
                settings.Save();
                SetMode(Mode.Playing);
            });
        }

        void BuildLoadingOverlay()
        {
            loadingOverlay = FullScreen("Loading", new Color(0.02f, 0.02f, 0.03f, 1f));
            var title = Label(loadingOverlay.transform, "NEW YORK", 110, TextAlignmentOptions.Center);
            title.color = Accent;
            title.characterSpacing = 30f;
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), new Vector2(1400f, 160f));

            var barBg = Box("Bar", new Vector2(0.5f, 0.5f), new Vector2(0f, -40f), new Vector2(600f, 8f), new Color(1f, 1f, 1f, 0.15f), loadingOverlay.transform);
            var fillGo = new GameObject("Fill", typeof(RectTransform), typeof(Image));
            fillGo.transform.SetParent(barBg.transform, false);
            loadingFill = fillGo.GetComponent<Image>();
            loadingFill.color = Accent;
            loadingFill.type = Image.Type.Filled;
            loadingFill.fillMethod = Image.FillMethod.Horizontal;
            loadingFill.sprite = WhiteSprite();
            Stretch(loadingFill.rectTransform);

            loadingText = Label(loadingOverlay.transform, "LOADING", 24, TextAlignmentOptions.Center);
            Place(loadingText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, -90f), new Vector2(600f, 40f));
            loadingOverlay.SetActive(false);
        }

        void RefreshSettingsWidgets()
        {
            var s = GameServices.Settings;
            sensitivitySlider.SetValueWithoutNotify(s.MouseSensitivity);
            volumeSlider.SetValueWithoutNotify(s.Volume);
            invertToggle.SetIsOnWithoutNotify(s.InvertY);
            for (int i = 0; i < qualityButtons.Length; i++)
                qualityButtons[i].GetComponent<Image>().color = i == s.Quality ? Accent : new Color(1f, 1f, 1f, 0.12f);
        }

        // ---------- widget helpers ----------

        Slider SliderRow(Transform parent, string label, float y, float min, float max, System.Action<float> onChange)
        {
            var text = Label(parent, label, 26, TextAlignmentOptions.Left);
            Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, y), new Vector2(240f, 40f));

            var sliderGo = new GameObject(label, typeof(RectTransform), typeof(Slider));
            sliderGo.transform.SetParent(parent, false);
            Place((RectTransform)sliderGo.transform, new Vector2(0.5f, 1f), new Vector2(160f, y), new Vector2(300f, 24f));

            var bg = Box("Background", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 8f), new Color(1f, 1f, 1f, 0.15f), sliderGo.transform);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform));
            fillArea.transform.SetParent(sliderGo.transform, false);
            Place((RectTransform)fillArea.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(300f, 8f));
            var fill = Box("Fill", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, 8f), Accent, fillArea.transform);
            var handleArea = new GameObject("Handle Area", typeof(RectTransform));
            handleArea.transform.SetParent(sliderGo.transform, false);
            Place((RectTransform)handleArea.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(280f, 24f));
            var handle = Box("Handle", new Vector2(0f, 0.5f), Vector2.zero, new Vector2(20f, 24f), TextColor, handleArea.transform);

            var slider = sliderGo.GetComponent<Slider>();
            slider.fillRect = (RectTransform)fill.transform;
            slider.handleRect = (RectTransform)handle.transform;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.onValueChanged.AddListener(v => onChange(v));
            bg.transform.SetAsFirstSibling();
            return slider;
        }

        Toggle ToggleRow(Transform parent, string label, float y, System.Action<bool> onChange)
        {
            var text = Label(parent, label, 26, TextAlignmentOptions.Left);
            Place(text.rectTransform, new Vector2(0.5f, 1f), new Vector2(-150f, y), new Vector2(240f, 40f));

            var toggleGo = new GameObject(label, typeof(RectTransform), typeof(Toggle));
            toggleGo.transform.SetParent(parent, false);
            Place((RectTransform)toggleGo.transform, new Vector2(0.5f, 1f), new Vector2(30f, y), new Vector2(40f, 40f));
            var bg = Box("Box", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(36f, 36f), new Color(1f, 1f, 1f, 0.15f), toggleGo.transform);
            var check = Box("Check", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(22f, 22f), Accent, bg.transform);

            var toggle = toggleGo.GetComponent<Toggle>();
            toggle.targetGraphic = bg.GetComponent<Image>();
            toggle.graphic = check.GetComponent<Image>();
            toggle.onValueChanged.AddListener(v => onChange(v));
            return toggle;
        }

        Button MakeButton(Transform parent, string label, Vector2 pos, Vector2 size, int fontSize, UnityEngine.Events.UnityAction onClick)
        {
            var go = Box(label, new Vector2(0.5f, 1f), pos, size, new Color(1f, 1f, 1f, 0.12f), parent);
            var button = go.AddComponent<Button>();
            var colors = button.colors;
            colors.highlightedColor = new Color(1.3f, 1.2f, 1f);
            button.colors = colors;
            button.onClick.AddListener(onClick);
            Label(go.transform, label, fontSize, TextAlignmentOptions.Center);
            return button;
        }

        GameObject FullScreen(string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(root, false);
            go.GetComponent<Image>().color = color;
            Stretch((RectTransform)go.transform);
            return go;
        }

        GameObject Box(string name, Vector2 anchor, Vector2 pos, Vector2 size, Color color, Transform parent = null)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent != null ? parent : root, false);
            var image = go.GetComponent<Image>();
            image.color = color;
            image.sprite = WhiteSprite();
            Place((RectTransform)go.transform, anchor, pos, size);
            return go;
        }

        static TextMeshProUGUI Label(Transform parent, string text, int size, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var tmp = go.GetComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = TextColor;
            tmp.raycastTarget = false;
            Stretch(tmp.rectTransform);
            return tmp;
        }

        static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static Sprite whiteSprite;

        static Sprite WhiteSprite()
        {
            if (whiteSprite == null)
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }
    }
}
