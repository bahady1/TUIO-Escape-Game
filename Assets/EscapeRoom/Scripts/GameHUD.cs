using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EscapeRoom
{
    /// <summary>
    /// Minimal interface on top of the full-screen bird's-eye view:
    ///   - a small 15-minute timer at the bottom centre
    ///   - NO hint text while playing: a hint card appears only while the HINT token is on the table
    ///     (next to the token; every time it is placed, the next hint is shown)
    ///   - end banners (TIME'S UP / YOU ESCAPED)
    /// The UI is created at runtime, so nothing has to be wired by hand.
    ///
    /// From other scripts:  GameHUD.Instance.Win();  GameHUD.Instance.TimeUp += ...;
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public class GameHUD : MonoBehaviour
    {
        public const float ReferenceWidth = 2560f;   // QHD
        public const float ReferenceHeight = 1440f;

        public static GameHUD Instance { get; private set; }

        [Header("Camera (one bird's-eye view, full screen)")]
        public BirdViewController birdView;

        [Header("Timer")]
        public float timeLimitMinutes = 15f;
        [Tooltip("Off when the intro / tutorial starts the game.")]
        public bool startTimerOnPlay = true;
        [Tooltip("Below this many seconds the timer turns red and pulses.")]
        public float warningSeconds = 60f;
        public bool showTimer = true;

        [Header("Hints (only shown while the hint token is on the table)")]
        [Tooltip("Off = no hints at all: the hint token and the H key do nothing (set by the chosen story).")]
        public bool hintsEnabled = true;
        [Tooltip("Overridden at start by StreamingAssets/tokens.json (\"hint\").")]
        public int hintTokenId = 20;
        [TextArea(1, 3)] public string[] hints =
        {
            "The switchbox in the server room controls the power. The lab has the clue.",
            "Zoom in with the ring to read the old circuit poster in the lab.",
            "Zoom in, then put the hand token right in front of the switchbox to open it.",
            "Slide each knob up or down with your finger - up, middle or down.",
        };
        [Header("End texts (set by the chosen story)")]
        public string winMessage = "YOU ESCAPED!";
        public string timeUpMessage = "TIME'S UP!";

        [Tooltip("H shows the next hint in the middle of the table for a few seconds (game master).")]
        public bool hintHotkey = true;
        public float hotkeyHintSeconds = 6f;

        [Header("Look")]
        [Tooltip("Hide the mouse pointer on the table (the table emulates a mouse for touches).")]
        public bool hideCursor = true;
        public Color panelColor = new(0.04f, 0.05f, 0.07f, 0.88f);
        public Color accentColor = new(0.25f, 0.85f, 1f, 1f);
        public Color warningColor = new(1f, 0.3f, 0.25f, 1f);

        public event Action TimeUp;
        public event Action<string> HintShown;

        public float RemainingSeconds { get; private set; }
        public bool IsRunning { get; private set; }
        /// <summary>True once the game (and timer) has started.</summary>
        public bool GameStarted { get; private set; }
        /// <summary>True when the tokens may move / zoom the camera (tutorial or game).</summary>
        public bool ControlsEnabled { get; private set; }
        public bool IsFinished { get; private set; }
        public int HintsUsed { get; private set; }

        Font _font;
        Canvas _canvas;
        Text _timerText, _hintText, _bannerText;
        RectTransform _timerBox, _hintCard;
        GameObject _banner;
        int _nextHint;
        bool _hintTokenOnTable;
        float _hotkeyHintUntil = -1f;
        TangibleInput _input;

        void Awake()
        {
            Instance = this;
            RemainingSeconds = timeLimitMinutes * 60f;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            ApplyViewports();
            if (hideCursor) Cursor.visible = false;
        }

        void OnApplicationFocus(bool focused)
        {
            // Windows shows the cursor again after switching windows - hide it whenever the game is in front.
            if (focused && hideCursor) Cursor.visible = false;
        }

        void Start()
        {
            _input = TangibleInput.Instance != null ? TangibleInput.Instance : FindAnyObjectByType<TangibleInput>();
            if (startTimerOnPlay) BeginGame();
            UpdateTimerText();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void ApplyViewports()
        {
            if (birdView != null && birdView.viewCamera != null) birdView.viewCamera.rect = new Rect(0f, 0f, 1f, 1f);
        }

        /// <summary>Lets the tokens move the camera (used by the tutorial before the timer starts).</summary>
        public void EnableControls() => ControlsEnabled = true;

        /// <summary>Starts the game: controls on, timer running.</summary>
        public void BeginGame()
        {
            if (GameStarted) return;
            GameStarted = true;
            ControlsEnabled = true;
            StartTimer();
        }

        // ------------------------------------------------------------------ timer

        public void StartTimer()
        {
            if (IsFinished) return;
            GameStarted = true;
            ControlsEnabled = true;
            IsRunning = true;
        }

        public void PauseTimer() => IsRunning = false;

        public void ResetTimer()
        {
            RemainingSeconds = timeLimitMinutes * 60f;
            IsFinished = false;
            if (_banner != null) _banner.SetActive(false);
            UpdateTimerText();
        }

        public void AddTime(float seconds)
        {
            RemainingSeconds = Mathf.Max(0f, RemainingSeconds + seconds);
            UpdateTimerText();
        }

        /// <summary>Call when the players solved the room.</summary>
        public void Win(string message = null)
        {
            if (IsFinished) return;
            message ??= winMessage;
            IsRunning = false;
            IsFinished = true;
            float used = timeLimitMinutes * 60f - RemainingSeconds;
            ShowBanner(hintsEnabled ? $"{message}\n<size=48>Time: {Format(used)}   Hints used: {HintsUsed}</size>"
                                    : $"{message}\n<size=48>Time: {Format(used)}</size>", accentColor);
        }

        void Update()
        {
            if (IsRunning)
            {
                RemainingSeconds -= Time.deltaTime;
                if (RemainingSeconds <= 0f)
                {
                    RemainingSeconds = 0f;
                    IsRunning = false;
                    IsFinished = true;
                    ShowBanner(timeUpMessage, warningColor);
                    TimeUp?.Invoke();
                }
            }
            UpdateTimerText();
            UpdateHintToken();

#if ENABLE_INPUT_SYSTEM
            bool hKey = Keyboard.current != null && Keyboard.current.hKey.wasPressedThisFrame;
#else
            bool hKey = Input.GetKeyDown(KeyCode.H);
#endif
            if (hintsEnabled && hintHotkey && hKey && GameStarted)
            {
                ShowNextHint(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
                _hotkeyHintUntil = Time.unscaledTime + hotkeyHintSeconds;
            }
        }

        void UpdateTimerText()
        {
            if (_timerText == null) return;
            _timerBox.gameObject.SetActive(showTimer && GameStarted);
            _timerText.text = Format(RemainingSeconds);
            bool warn = RemainingSeconds <= warningSeconds;
            _timerText.color = warn
                ? Color.Lerp(warningColor, Color.white, IsRunning ? Mathf.PingPong(Time.time * 2f, 1f) * 0.6f : 0f)
                : Color.white;
        }

        static string Format(float seconds)
        {
            int s = Mathf.Max(0, Mathf.CeilToInt(seconds));
            return $"{s / 60:00}:{s % 60:00}";
        }

        // ------------------------------------------------------------------ hints (hint token)

        void UpdateHintToken()
        {
            bool onTable = hintsEnabled && GameStarted && !IsFinished && _input != null && _input.TryGetScreenPosition(hintTokenId, out var pos);
            if (onTable)
            {
                _input.TryGetScreenPosition(hintTokenId, out pos);
                if (!_hintTokenOnTable) ShowNextHint(pos);   // placed: next hint
                PlaceCard(pos);
                _hotkeyHintUntil = -1f;
            }
            else if (_hintTokenOnTable || (_hotkeyHintUntil > 0f && Time.unscaledTime > _hotkeyHintUntil))
            {
                ClearHint();
                _hotkeyHintUntil = -1f;
            }
            _hintTokenOnTable = onTable;
        }

        /// <summary>Shows a hint card at a screen position (next to the hint token).</summary>
        public void ShowHint(string text, bool countAsHint = true, Vector2? screenPos = null)
        {
            if (_hintCard == null || string.IsNullOrEmpty(text)) return;
            if (countAsHint) HintsUsed++;
            _hintText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(accentColor)}><b>HINT</b></color>\n{text}";
            _hintCard.gameObject.SetActive(true);
            PlaceCard(screenPos ?? new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            HintShown?.Invoke(text);
        }

        /// <summary>Shows the next hint from the 'hints' list.</summary>
        public void ShowNextHint(Vector2? screenPos = null)
        {
            if (hints == null || hints.Length == 0) return;
            ShowHint(hints[_nextHint % hints.Length], true, screenPos);
            _nextHint++;
        }

        public void ClearHint()
        {
            if (_hintCard != null) _hintCard.gameObject.SetActive(false);
        }

        /// <summary>Puts the card above the token (or below it near the top edge), inside the screen.</summary>
        void PlaceCard(Vector2 tokenScreen)
        {
            float sf = _canvas.scaleFactor;
            Vector2 size = _hintCard.sizeDelta * sf;
            float gap = 110f * sf;
            float y = tokenScreen.y + gap + size.y * 0.5f;
            if (y + size.y * 0.5f > Screen.height) y = tokenScreen.y - gap - size.y * 0.5f;
            float x = Mathf.Clamp(tokenScreen.x, size.x * 0.5f, Screen.width - size.x * 0.5f);
            y = Mathf.Clamp(y, size.y * 0.5f, Screen.height - size.y * 0.5f);
            _hintCard.position = new Vector2(x, y);
        }

        // ------------------------------------------------------------------ UI construction

        void ShowBanner(string text, Color color)
        {
            if (_banner == null) return;
            ClearHint();
            _bannerText.text = text;
            _bannerText.color = color;
            _banner.SetActive(true);
        }

        void BuildUI()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.GetComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 100;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 1f;
            var root = (RectTransform)canvasGo.transform;

            // Small timer, bottom centre.
            _timerBox = NewRect("Timer", root);
            _timerBox.anchorMin = _timerBox.anchorMax = new Vector2(0.5f, 0f);
            _timerBox.pivot = new Vector2(0.5f, 0f);
            _timerBox.anchoredPosition = new Vector2(0f, 18f);
            _timerBox.sizeDelta = new Vector2(230f, 72f);
            AddImage(_timerBox, panelColor);
            var timerLine = NewRect("Accent", _timerBox);
            timerLine.anchorMin = new Vector2(0f, 1f);
            timerLine.anchorMax = new Vector2(1f, 1f);
            timerLine.pivot = new Vector2(0.5f, 1f);
            timerLine.sizeDelta = new Vector2(0f, 3f);
            AddImage(timerLine, accentColor);
            var timerText = NewRect("Time", _timerBox);
            Stretch(timerText);
            _timerText = AddText(timerText, 46, TextAnchor.MiddleCenter, Color.white);
            _timerText.fontStyle = FontStyle.Bold;
            _timerBox.gameObject.SetActive(false);

            // Hint card (hidden until the hint token is placed).
            _hintCard = NewRect("Hint Card", root);
            _hintCard.anchorMin = _hintCard.anchorMax = Vector2.zero;
            _hintCard.pivot = new Vector2(0.5f, 0.5f);
            _hintCard.sizeDelta = new Vector2(900f, 170f);
            AddImage(_hintCard, panelColor);
            var cardLine = NewRect("Accent", _hintCard);
            cardLine.anchorMin = new Vector2(0f, 0f);
            cardLine.anchorMax = new Vector2(0f, 1f);
            cardLine.pivot = new Vector2(0f, 0.5f);
            cardLine.sizeDelta = new Vector2(6f, 0f);
            AddImage(cardLine, accentColor);
            var hintText = NewRect("Text", _hintCard);
            Stretch(hintText);
            hintText.offsetMin = new Vector2(34f, 14f);
            hintText.offsetMax = new Vector2(-26f, -14f);
            _hintText = AddText(hintText, 32, TextAnchor.MiddleLeft, Color.white);
            _hintText.horizontalOverflow = HorizontalWrapMode.Wrap;
            _hintText.verticalOverflow = VerticalWrapMode.Truncate;
            _hintText.resizeTextForBestFit = true;
            _hintText.resizeTextMinSize = 20;
            _hintText.resizeTextMaxSize = 32;
            _hintCard.gameObject.SetActive(false);

            // End-of-game banner (hidden).
            var banner = NewRect("Banner", root);
            banner.anchorMin = banner.anchorMax = new Vector2(0.5f, 0.5f);
            banner.sizeDelta = new Vector2(1500f, 320f);
            AddImage(banner, new Color(0f, 0f, 0f, 0.85f));
            var bannerText = NewRect("Text", banner);
            Stretch(bannerText);
            _bannerText = AddText(bannerText, 110, TextAnchor.MiddleCenter, Color.white);
            _bannerText.fontStyle = FontStyle.Bold;
            _banner = banner.gameObject;
            _banner.SetActive(false);
        }

        static RectTransform NewRect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        static void AddImage(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
        }

        Text AddText(RectTransform rt, int size, TextAnchor anchor, Color color)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.supportRichText = true;
            t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
