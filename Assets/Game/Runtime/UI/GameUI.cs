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
        static readonly Color Urgent = new Color(1f, 0.42f, 0.32f);

        public static GameUI Instance { get; private set; }

        /// <summary>Fired once each time the player clicks through the title.</summary>
        public static event System.Action Began;

        const float LetterboxHeight = 118f;

        Mode mode = Mode.ClickToPlay;
        RectTransform root;
        GameObject promptBox, floorBox, messageBox, clickOverlay, pauseMenu, loadingOverlay;
        TextMeshProUGUI promptText, floorText, messageText, loadingText;
        Image loadingFill;
        float messageUntil;
        Slider sensitivitySlider, volumeSlider;
        Toggle invertToggle;
        Button[] qualityButtons;

        // Story HUD: clock, Mara's texts, gift tray, letterbox, fade and the end card.
        CanvasGroup clickGroup;
        GameObject clockBox, phoneCard, tray, endCard;
        TextMeshProUGUI clockText, phoneFrom, phoneBody, endTime, endVerdict, endGifts;
        RectTransform phoneRect, barTop, barBottom;
        Image fadeImage;
        Image[] trayIcons;
        readonly System.Collections.Generic.Queue<(string, string)> texts = new System.Collections.Generic.Queue<(string, string)>();
        Coroutine phoneRoutine, letterboxRoutine;
        bool clockUrgent, cardOpen;
        System.Action playAgain;

        /// <summary>True while a directed shot runs: the player cannot move and prompts are hidden.</summary>
        public bool Cinematic { get; set; }

        public bool IsPlaying => mode == Mode.Playing && !Cinematic && !cardOpen;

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
            if (GameInput.TouchActive) TouchControls.Create(transform);
            SetMode(Mode.ClickToPlay);
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void Update()
        {
            if (messageBox.activeSelf && Time.unscaledTime > messageUntil) messageBox.SetActive(false);
            if (clockUrgent) clockText.color = Color.Lerp(TextColor, Urgent, 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 6f));
            if (loadingOverlay.activeSelf) return;

            switch (mode)
            {
                case Mode.Playing:
                    if (cardOpen) break;
                    // Touch has no pointer lock to lose; leaving it only pauses with a mouse.
                    if (GameInput.PausePressed() || (!GameInput.TouchActive && Cursor.lockState != CursorLockMode.Locked))
                        SetMode(Mode.Paused);
                    break;
                case Mode.Paused:
                    if (GameInput.PausePressed()) SetMode(Mode.Playing);
                    break;
            }
        }

        void SetMode(Mode next)
        {
            bool began = mode == Mode.ClickToPlay && next == Mode.Playing;
            mode = next;
            bool playing = next == Mode.Playing;
            bool touch = GameInput.TouchActive;
            Cursor.lockState = playing && !touch ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !playing || touch;
            if (began && touch && !Application.isEditor) Screen.fullScreen = true;
            if (began) StartCoroutine(FadeOutTitle());
            else
            {
                clickGroup.alpha = 1f;
                clickOverlay.SetActive(next == Mode.ClickToPlay && !loadingOverlay.activeSelf);
            }
            pauseMenu.SetActive(next == Mode.Paused);
            Time.timeScale = next == Mode.Paused ? 0f : 1f;
            AudioListener.pause = next == Mode.Paused;
            if (next == Mode.Paused) RefreshSettingsWidgets();
            if (!playing) SetPrompt(null);
            if (began) Began?.Invoke();
        }

        System.Collections.IEnumerator FadeOutTitle()
        {
            clickGroup.blocksRaycasts = false;
            for (float t = 0f; t < 0.7f; t += Time.unscaledDeltaTime)
            {
                clickGroup.alpha = 1f - t / 0.7f;
                yield return null;
            }
            clickOverlay.SetActive(false);
            clickGroup.alpha = 1f;
            clickGroup.blocksRaycasts = true;
        }

        // ---------- public HUD API ----------

        public void SetPrompt(string prompt)
        {
            bool show = !string.IsNullOrEmpty(prompt) && IsPlaying;
            promptBox.SetActive(show);
            if (show) promptText.text = $"<color=#DDB061><b>{(GameInput.TouchActive ? "TAP" : "E")}</b></color>   {prompt}";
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

        // ---------- story HUD ----------

        /// <summary>Clears everything the evening put on screen; called when a new City scene starts.</summary>
        public void ResetStory()
        {
            StopAllCoroutines();
            Cinematic = false;
            cardOpen = false;
            texts.Clear();
            clockBox.SetActive(false);
            clockUrgent = false;
            phoneCard.SetActive(false);
            phoneRoutine = letterboxRoutine = null;
            tray.SetActive(false);
            for (int i = 0; i < trayIcons.Length; i++) SetGift(i, false, pop: false);
            endCard.SetActive(false);
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
            barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0f, 0f);
            clickGroup.alpha = 1f;
            clickGroup.blocksRaycasts = true;
        }

        public void SetLetterbox(bool on, float seconds = 0.8f)
        {
            if (letterboxRoutine != null) StopCoroutine(letterboxRoutine);
            letterboxRoutine = StartCoroutine(Letterbox(on ? LetterboxHeight : 0f, seconds));
        }

        System.Collections.IEnumerator Letterbox(float to, float seconds)
        {
            float from = barTop.sizeDelta.y;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                float h = Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t / seconds));
                barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0f, h);
                yield return null;
            }
            barTop.sizeDelta = barBottom.sizeDelta = new Vector2(0f, to);
            letterboxRoutine = null;
        }

        /// <summary>Fades the screen to black (1) or back (0). Yield on it from a coroutine.</summary>
        public System.Collections.IEnumerator Fade(float to, float seconds)
        {
            float from = fadeImage.color.a;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                fadeImage.color = new Color(0f, 0f, 0f, Mathf.Lerp(from, to, t / seconds));
                yield return null;
            }
            fadeImage.color = new Color(0f, 0f, 0f, to);
        }

        public void ShowClock(bool show) => clockBox.SetActive(show);

        public void SetClock(string text, bool urgent)
        {
            clockText.text = text;
            clockUrgent = urgent;
            if (!urgent) clockText.color = TextColor;
        }

        /// <summary>A text message slides in from the top for a few seconds. Messages queue.</summary>
        public void ShowText(string from, string body)
        {
            texts.Enqueue((from, body));
            if (phoneRoutine == null) phoneRoutine = StartCoroutine(PhoneQueue());
        }

        System.Collections.IEnumerator PhoneQueue()
        {
            const float hidden = 160f;
            while (texts.Count > 0)
            {
                var (from, body) = texts.Dequeue();
                phoneFrom.text = from;
                phoneBody.text = body;
                // A text that wraps grows the card downward, so the second line never runs into the name.
                float height = Mathf.Max(112f, phoneBody.GetPreferredValues(body, phoneRect.sizeDelta.x - 58f, 0f).y + 70f);
                phoneRect.sizeDelta = new Vector2(phoneRect.sizeDelta.x, height);
                float shown = -34f - height * 0.5f; // top edge 34 px down, level with the clock
                phoneCard.SetActive(true);
                for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime)
                {
                    phoneRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(hidden, shown, 1f - Mathf.Pow(1f - t / 0.35f, 3f)));
                    yield return null;
                }
                phoneRect.anchoredPosition = new Vector2(0f, shown);
                float hold = 2.2f + body.Length * 0.045f;
                for (float t = 0f; t < hold; t += Time.unscaledDeltaTime) yield return null;
                for (float t = 0f; t < 0.3f; t += Time.unscaledDeltaTime)
                {
                    phoneRect.anchoredPosition = new Vector2(0f, Mathf.Lerp(shown, hidden, (t / 0.3f) * (t / 0.3f)));
                    yield return null;
                }
                phoneCard.SetActive(false);
            }
            phoneRoutine = null;
        }

        public void ShowTray(bool show) => tray.SetActive(show);

        /// <summary>Lights (or dims) the gift icon at <paramref name="index"/> with a little pop.</summary>
        public void SetGift(int index, bool have, bool pop = true)
        {
            if (index < 0 || index >= trayIcons.Length) return;
            var icon = trayIcons[index];
            icon.color = have ? Color.white : new Color(1f, 1f, 1f, 0.22f);
            icon.transform.parent.GetComponent<Image>().color = have ? new Color(Accent.r, Accent.g, Accent.b, 0.35f) : Panel;
            if (have && pop) StartCoroutine(Pop(icon.transform.parent));
        }

        static System.Collections.IEnumerator Pop(Transform t)
        {
            for (float k = 0f; k < 0.4f; k += Time.unscaledDeltaTime)
            {
                t.localScale = Vector3.one * (1f + 0.45f * Mathf.Sin(Mathf.PI * k / 0.4f) * (1f - k / 0.4f));
                yield return null;
            }
            t.localScale = Vector3.one;
        }

        /// <summary>The closing card. Frees the cursor until the player picks an option.</summary>
        public void ShowEndCard(string time, string verdict, string gifts, System.Action onPlayAgain)
        {
            endTime.text = time;
            endVerdict.text = verdict;
            endGifts.text = gifts;
            playAgain = onPlayAgain;
            endCard.SetActive(true);
            cardOpen = true;
            SetPrompt(null);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            StartCoroutine(Pop(endCard.transform.GetChild(0)));
        }

        void CloseEndCard()
        {
            endCard.SetActive(false);
            cardOpen = false;
            if (mode == Mode.Playing && !GameInput.TouchActive)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }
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
            if (GameInput.TouchActive)
            {
                var tap = promptBox.AddComponent<Button>();
                tap.transition = Selectable.Transition.None;
                tap.onClick.AddListener(GameInput.TapInteract);
            }

            // Top left, mirroring the clock: the top centre belongs to Mara's texts, which can arrive mid-ride.
            floorBox = Box("Floor", new Vector2(0f, 1f), new Vector2(150f, -74f), new Vector2(220f, 80f), Panel);
            floorText = Label(floorBox.transform, "", 42, TextAlignmentOptions.Center);
            floorText.color = Accent;
            floorBox.SetActive(false);

            messageBox = Box("Message", new Vector2(0.5f, 0f), new Vector2(0f, 210f), new Vector2(900f, 60f), Panel);
            messageText = Label(messageBox.transform, "", 26, TextAlignmentOptions.Center);
            messageBox.SetActive(false);

            BuildStoryHud();
            BuildClickOverlay();
            BuildPauseMenu();
            BuildLoadingOverlay();
        }

        void BuildStoryHud()
        {
            // Clock, top right.
            clockBox = Box("Clock", new Vector2(1f, 1f), new Vector2(-150f, -70f), new Vector2(220f, 72f), Panel);
            clockText = Label(clockBox.transform, "7:42 PM", 38, TextAlignmentOptions.Center);
            clockText.fontStyle = FontStyles.Bold;
            clockBox.SetActive(false);

            // Gift tray, bottom left: three slots that light up as gifts are picked up.
            tray = new GameObject("GiftTray", typeof(RectTransform));
            tray.transform.SetParent(root, false);
            Place((RectTransform)tray.transform, new Vector2(0f, 0f), new Vector2(170f, 80f), new Vector2(260f, 84f));
            trayIcons = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                var slot = Box($"Slot{i}", new Vector2(0.5f, 0.5f), new Vector2(-86f + i * 86f, 0f), new Vector2(74f, 74f), Panel, tray.transform);
                var iconGo = new GameObject("Icon", typeof(RectTransform), typeof(Image));
                iconGo.transform.SetParent(slot.transform, false);
                trayIcons[i] = iconGo.GetComponent<Image>();
                trayIcons[i].sprite = StoryIcons.Get(i);
                trayIcons[i].preserveAspect = true;
                trayIcons[i].raycastTarget = false;
                Place((RectTransform)iconGo.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(58f, 58f));
            }
            tray.SetActive(false);

            // Mara's texts slide down from the top centre.
            phoneCard = Box("Phone", new Vector2(0.5f, 1f), new Vector2(0f, 140f), new Vector2(720f, 112f), new Color(0.05f, 0.05f, 0.07f, 0.9f));
            phoneRect = (RectTransform)phoneCard.transform;
            var edge = (RectTransform)Box("Edge", new Vector2(0f, 0.5f), new Vector2(3f, 0f), new Vector2(6f, 112f), Accent, phoneCard.transform).transform;
            edge.anchorMin = Vector2.zero;
            edge.anchorMax = Vector2.up;
            edge.sizeDelta = new Vector2(6f, 0f);
            phoneFrom = Label(phoneCard.transform, "MARA", 20, TextAlignmentOptions.TopLeft);
            phoneFrom.color = Accent;
            phoneFrom.characterSpacing = 12f;
            phoneFrom.fontStyle = FontStyles.Bold;
            phoneFrom.margin = new Vector4(34f, 16f, 24f, 0f);
            phoneBody = Label(phoneCard.transform, "", 31, TextAlignmentOptions.BottomLeft);
            phoneBody.margin = new Vector4(34f, 0f, 24f, 18f);
            phoneCard.SetActive(false);

            // Letterbox bars, then the fade on top of everything in the scene.
            barTop = (RectTransform)Box("LetterboxTop", new Vector2(0.5f, 1f), Vector2.zero, Vector2.zero, Color.black).transform;
            barTop.anchorMin = new Vector2(0f, 1f);
            barTop.anchorMax = new Vector2(1f, 1f);
            barTop.pivot = new Vector2(0.5f, 1f);
            barBottom = (RectTransform)Box("LetterboxBottom", new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero, Color.black).transform;
            barBottom.anchorMin = new Vector2(0f, 0f);
            barBottom.anchorMax = new Vector2(1f, 0f);
            barBottom.pivot = new Vector2(0.5f, 0f);
            barTop.anchoredPosition = barBottom.anchoredPosition = Vector2.zero;
            barTop.sizeDelta = barBottom.sizeDelta = Vector2.zero;

            var fade = FullScreen("Fade", new Color(0f, 0f, 0f, 0f));
            fadeImage = fade.GetComponent<Image>();
            fadeImage.raycastTarget = false;

            BuildEndCard();
        }

        void BuildEndCard()
        {
            endCard = FullScreen("EndCard", new Color(0f, 0f, 0f, 0.35f));
            var panel = Box("Panel", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760f, 520f), Panel, endCard.transform);
            Box("Rule", new Vector2(0.5f, 1f), new Vector2(0f, -4f), new Vector2(760f, 8f), Accent, panel.transform);

            endTime = Label(panel.transform, "", 96, TextAlignmentOptions.Center);
            endTime.color = Accent;
            endTime.fontStyle = FontStyles.Bold;
            Place(endTime.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -110f), new Vector2(700f, 120f));
            endVerdict = Label(panel.transform, "", 44, TextAlignmentOptions.Center);
            Place(endVerdict.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -210f), new Vector2(700f, 60f));
            endGifts = Label(panel.transform, "", 30, TextAlignmentOptions.Center);
            endGifts.color = new Color(1f, 1f, 1f, 0.7f);
            Place(endGifts.rectTransform, new Vector2(0.5f, 1f), new Vector2(0f, -270f), new Vector2(700f, 44f));

            MakeButton(panel.transform, "KEEP EXPLORING", new Vector2(-170f, -410f), new Vector2(310f, 72f), 28, CloseEndCard);
            MakeButton(panel.transform, "PLAY AGAIN", new Vector2(170f, -410f), new Vector2(310f, 72f), 28, () =>
            {
                CloseEndCard();
                playAgain?.Invoke();
            });
            endCard.SetActive(false);
        }

        void BuildClickOverlay()
        {
            clickOverlay = FullScreen("ClickToPlay", new Color(0f, 0f, 0f, 0.12f));
            clickGroup = clickOverlay.AddComponent<CanvasGroup>();
            // A soft dark pool behind the words keeps them legible wherever the orbit puts the tower.
            var shade = Box("Shade", new Vector2(0.5f, 0.5f), new Vector2(0f, 90f), new Vector2(1900f, 600f), new Color(0f, 0f, 0f, 0.6f), clickOverlay.transform).GetComponent<Image>();
            shade.sprite = SoftSprite();
            shade.raycastTarget = false;
            var title = Label(clickOverlay.transform, "NEW YORK", 128, TextAlignmentOptions.Center);
            title.characterSpacing = 34f;
            title.color = TextColor;
            title.fontStyle = FontStyles.Bold;
            Place(title.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1500f, 170f));
            Box("Rule", new Vector2(0.5f, 0.5f), new Vector2(0f, 62f), new Vector2(120f, 4f), Accent, clickOverlay.transform);
            bool touch = GameInput.TouchActive;
            var sub = Label(clickOverlay.transform, touch ? "Tap to begin" : "Click to begin", 40, TextAlignmentOptions.Center);
            sub.color = Accent;
            Place(sub.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), new Vector2(900f, 60f));
            var help = Label(clickOverlay.transform,
                touch
                    ? "Left thumb  move     Drag right side  look     RUN  toggle run     JUMP  jump     Tap a prompt  interact"
                    : "WASD  move     Mouse  look     Shift  run     Space  jump     E  interact     Wheel  zoom     Esc  pause",
                touch ? 30 : 22, TextAlignmentOptions.Center);
            help.color = new Color(1f, 1f, 1f, 0.7f);
            Place(help.rectTransform, new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(1600f, 40f));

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
            sensitivitySlider = SliderRow(panel.transform, GameInput.TouchActive ? "Look sensitivity" : "Mouse sensitivity", -170f, 0.1f, 5f, v => settings.MouseSensitivity = v);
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

        static Sprite whiteSprite, softSprite;

        /// <summary>White ellipse, solid to 30% of its radius, then fading smoothly to clear at its edge.</summary>
        static Sprite SoftSprite()
        {
            if (softSprite != null) return softSprite;
            const int w = 128, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float u = (x + 0.5f) / w * 2f - 1f, v = (y + 0.5f) / h * 2f - 1f;
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 1f, Mathf.Sqrt(u * u + v * v)));
                px[y * w + x] = new Color32(255, 255, 255, (byte)(a * 255f));
            }
            tex.SetPixels32(px);
            tex.Apply();
            softSprite = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f));
            return softSprite;
        }

        static Sprite WhiteSprite()
        {
            if (whiteSprite == null)
                whiteSprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            return whiteSprite;
        }
    }
}
