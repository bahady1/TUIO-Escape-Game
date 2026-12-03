using System.Collections;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EscapeRoom
{
    /// <summary>
    /// Story before the game, read out loud. Each line types itself out while its narration clip plays.
    /// The text is shown twice - plain text, no boxes - once for each long side of the table (the top copy is
    /// turned around), so both players can read it. A tap anywhere first finishes the line, the next tap goes on;
    /// the BACK button (on both sides) goes to the previous line. After the last line the tutorial starts.
    /// Narration clips: Resources/StoryAudio/{audioKey}_01, _02, ... (one per line).
    /// </summary>
    public class IntroDialogue : MonoBehaviour
    {
        [System.Serializable]
        public struct DialogueLine
        {
            [Tooltip("Label above the text (place / time, or who is speaking). Empty = 'Default Speaker'.")]
            public string speaker;
            [TextArea(2, 4)] public string text;
            [Tooltip("Shown as a red system alert.")]
            public bool alert;
            [Tooltip("The power fails when this line appears.")]
            public bool cutsPower;

            public DialogueLine(string speaker, string text, bool alert = false, bool cutsPower = false)
            {
                this.speaker = speaker;
                this.text = text;
                this.alert = alert;
                this.cutsPower = cutsPower;
            }
        }

        [Tooltip("Pick a ready-made story (see StoryLibrary.cs and STORIES.md), or 'Inspector' to use the lines below.")]
        public StoryChoice storyChoice = StoryChoice.StormWarning;

        public DialogueLine[] story =
        {
            new("LAB 24  ·  07:42",
                "Exam day. You and your teammate slipped into Lab 24 early to squeeze in one last review. The building is empty. Only the servers are humming."),
            new("LAB 24  ·  07:43",
                "One of you settles in at the workbenches of the main lab. The other ducks into the server room next door to grab the backup drive with your whole project on it."),
            new("LAB 24  ·  07:44",
                "Then the lights flicker. Once. Twice. A sharp crack runs through the walls... and everything goes dark.",
                cutsPower: true),
            new("SECURITY SYSTEM",
                "POWER FAILURE DETECTED.  LOCKDOWN PROTOCOL ACTIVE.  ALL INTERNAL DOORS SEALED.",
                alert: true),
            new("LAB 24  ·  07:45",
                "A red emergency glow is all that's left. You can hear each other through the locked door, but you can't get through it. The exam starts in 15 minutes. Bring the power back. Find a way out. Together."),
        };
        [Tooltip("Label used when a line has no speaker.")]
        public string defaultSpeaker = "LAB 24";
        [Tooltip("Narration clips in Resources/StoryAudio/{key}_01... Set by the chosen story; empty = no narration.")]
        public string audioKey = "";
        [Range(0f, 1f)] public float voiceVolume = 1f;
        [Tooltip("Typing speed without narration. With narration the text types along with the voice.")]
        public float charactersPerSecond = 45f;
        public float startDelay = 0.6f;

        [Header("Look")]
        public int textSize = 46;
        public int speakerSize = 30;
        [Range(0f, 1f)] public float backgroundDim = 0.6f;
        public Color speakerColor = new(0.6f, 0.85f, 1f, 1f);
        public Color alertColor = new(1f, 0.32f, 0.26f, 1f);

        public bool IsShowing { get; private set; }

        /// <summary>One reader's copy of the text (bottom side, or the turned-around top side).</summary>
        sealed class Side
        {
            public Text speaker, text, hint, counter, back;
            public RectTransform backRect;
        }

        Font _font;
        GameObject _root;
        CanvasGroup _group;
        Side[] _sides;
        AudioSource _voice;
        AudioClip[] _clips;
        int _line = -1;
        bool _typing;
        Coroutine _typer;
        float _shownAt;

        void Awake()
        {
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            ApplyStory();
            LoadClips();
            _voice = gameObject.AddComponent<AudioSource>();
            _voice.playOnAwake = false;
            _voice.spatialBlend = 0f;
            _voice.volume = voiceVolume;
            BuildUI();
        }

        IEnumerator Start()
        {
            if (TangibleInput.Instance != null) TangibleInput.Instance.Tapped += OnTap;
            IsShowing = true;
            _group.alpha = 0f;
            yield return new WaitForSeconds(startDelay);
            for (float t = 0f; t < 1f; t += Time.deltaTime * 3f)
            {
                _group.alpha = t;
                yield return null;
            }
            _group.alpha = 1f;
            ShowLine(0);
        }

        void OnDestroy()
        {
            if (TangibleInput.Instance != null) TangibleInput.Instance.Tapped -= OnTap;
        }

        void Update()
        {
            if (!IsShowing) return;
            float a = _typing ? 0f : 0.4f + 0.5f * Mathf.PingPong(Time.time * 1.5f, 1f);
            foreach (var s in _sides) s.hint.color = new Color(1f, 1f, 1f, a);
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) Advance();
            if (kb != null && (kb.backspaceKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)) Back();
#else
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.RightArrow)) Advance();
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.LeftArrow)) Back();
#endif
        }

        void OnTap(Vector2 screen)
        {
            if (!IsShowing) return;
            foreach (var s in _sides)
                if (s.backRect.gameObject.activeSelf && RectTransformUtility.RectangleContainsScreenPoint(s.backRect, screen, null))
                {
                    Back();
                    return;
                }
            Advance();
        }

        /// <summary>Same as a tap: finish typing, or go to the next line.</summary>
        public void Advance()
        {
            if (!IsShowing || _line < 0) return;
            if (Time.unscaledTime - _shownAt < 0.15f) return; // ignore the tap that opened the line
            if (_typing)
            {
                if (_typer != null) StopCoroutine(_typer);
                SetText(story[_line].text);
                _typing = false;
                return;
            }
            ShowLine(_line + 1);
        }

        /// <summary>Goes back to the previous line (the BACK button).</summary>
        public void Back()
        {
            if (!IsShowing || _line <= 0) return;
            if (Time.unscaledTime - _shownAt < 0.15f) return;
            int target = _line - 1;
            // Back before the blackout: the lights come on again, so the blackout can happen again.
            if (PowerController.Instance != null && !PowerController.Instance.PowerOn && !CutBefore(target))
                PowerController.Instance.RestorePower(false);
            ShowLine(target);
        }

        bool CutBefore(int index)
        {
            for (int i = 0; i <= index && i < story.Length; i++) if (story[i].cutsPower) return true;
            return false;
        }

        void ShowLine(int index)
        {
            if (_typer != null) StopCoroutine(_typer);
            _voice.Stop();
            _line = index;
            if (_line >= story.Length)
            {
                StartCoroutine(Finish());
                return;
            }
            var line = story[_line];
            _shownAt = Time.unscaledTime;

            foreach (var s in _sides)
            {
                s.counter.text = $"{_line + 1} / {story.Length}";
                s.speaker.text = string.IsNullOrEmpty(line.speaker) ? defaultSpeaker : line.speaker;
                s.speaker.color = line.alert ? alertColor : speakerColor;
                s.text.color = line.alert ? Color.Lerp(alertColor, Color.white, 0.3f) : Color.white;
                s.text.fontStyle = line.alert ? FontStyle.Bold : FontStyle.Normal;
                s.backRect.gameObject.SetActive(_line > 0);
                s.hint.text = _line == story.Length - 1 ? "Tap to start" : "Tap to continue";
            }

            if (line.cutsPower && PowerController.Instance != null && PowerController.Instance.PowerOn) PowerController.Instance.CutPower();

            // Narration: the text types along with the voice.
            float cps = charactersPerSecond * (line.alert ? 1.6f : 1f);
            var clip = _clips != null && _line < _clips.Length ? _clips[_line] : null;
            if (clip != null)
            {
                _voice.volume = voiceVolume;
                _voice.clip = clip;
                _voice.Play();
                cps = Mathf.Max(8f, line.text.Length / Mathf.Max(0.5f, clip.length * 0.92f));
            }
            _typer = StartCoroutine(Type(line.text, cps));
        }

        IEnumerator Type(string line, float cps)
        {
            _typing = true;
            SetText("");
            float shown = 0f;
            while (shown < line.Length)
            {
                shown += Time.deltaTime * cps;
                SetText(line.Substring(0, Mathf.Min(line.Length, Mathf.FloorToInt(shown))));
                yield return null;
            }
            SetText(line);
            _typing = false;
        }

        void SetText(string t)
        {
            foreach (var s in _sides) s.text.text = t;
        }

        IEnumerator Finish()
        {
            IsShowing = false;
            for (float t = 1f; t > 0f; t -= Time.deltaTime * 3f)
            {
                _group.alpha = t;
                _voice.volume = voiceVolume * t;
                yield return null;
            }
            _voice.Stop();
            _root.SetActive(false);
            // Safety net: if a line cut the power but it was skipped very fast, make sure it is off.
            bool anyCut = false;
            foreach (var l in story) anyCut |= l.cutsPower;
            if (anyCut && PowerController.Instance != null && PowerController.Instance.PowerOn)
                PowerController.Instance.CutPower(false);
            if (Tutorial.Instance != null) Tutorial.Instance.Begin();
            else if (GameHUD.Instance != null) GameHUD.Instance.BeginGame();
        }

        /// <summary>Puts the chosen story's script, narration, hints and end texts into the game.</summary>
        void ApplyStory()
        {
            var s = Story.Get(storyChoice);
            if (s == null) return;
            story = s.intro;
            audioKey = s.audioKey ?? "";
            bool hints = s.hints != null && s.hints.Length > 0;
            var hud = GameHUD.Instance != null ? GameHUD.Instance : FindAnyObjectByType<GameHUD>();
            if (hud != null)
            {
                hud.hints = s.hints;
                hud.hintsEnabled = hints;
                hud.winMessage = s.winMessage;
                hud.timeUpMessage = s.timeUpMessage;
            }
            var tutorial = FindAnyObjectByType<Tutorial>();
            if (tutorial != null)
            {
                tutorial.readyText = s.readyText;
                tutorial.includeHintStep = hints;
            }
            Debug.Log($"[EscapeRoom] Story: {s.title}{(hints ? "" : " (no hints)")}");
        }

        void LoadClips()
        {
            _clips = new AudioClip[story.Length];
            if (string.IsNullOrEmpty(audioKey)) return;
            int found = 0;
            for (int i = 0; i < story.Length; i++)
            {
                _clips[i] = Resources.Load<AudioClip>($"StoryAudio/{audioKey}_{i + 1:00}");
                if (_clips[i] != null) found++;
            }
            if (found < story.Length)
                Debug.LogWarning($"[EscapeRoom] Narration: {found} of {story.Length} clips found (Resources/StoryAudio/{audioKey}_01...).");
        }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            _root = new GameObject("Intro Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 300;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameHUD.ReferenceWidth, GameHUD.ReferenceHeight);
            scaler.matchWidthOrHeight = 1f;
            _group = _root.GetComponent<CanvasGroup>();
            _group.blocksRaycasts = false;
            var root = (RectTransform)_root.transform;

            // Just a darker room behind the text - no boxes.
            var dim = Rect("Dim", root);
            Stretch(dim);
            var img = dim.gameObject.AddComponent<Image>();
            img.color = new Color(0f, 0f, 0f, backgroundDim);
            img.raycastTarget = false;

            // Thin divider in the middle of the table.
            var mid = Rect("Middle Line", root);
            mid.anchorMin = new Vector2(0.2f, 0.5f);
            mid.anchorMax = new Vector2(0.8f, 0.5f);
            mid.sizeDelta = new Vector2(0f, 2f);
            var midImg = mid.gameObject.AddComponent<Image>();
            midImg.color = new Color(1f, 1f, 1f, 0.15f);
            midImg.raycastTarget = false;

            _sides = new[] { BuildSide(root, false), BuildSide(root, true) };
        }

        /// <summary>One half of the table: the bottom half reads from the bottom edge, the top half is turned
        /// around 180° so it reads from the top edge (the player across the table).</summary>
        Side BuildSide(RectTransform root, bool top)
        {
            var half = Rect(top ? "Top Side" : "Bottom Side", root);
            half.anchorMin = new Vector2(0f, top ? 0.5f : 0f);
            half.anchorMax = new Vector2(1f, top ? 1f : 0.5f);
            half.offsetMin = half.offsetMax = Vector2.zero;
            half.localRotation = top ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;

            var s = new Side();

            // Seen from that player: speaker label near the middle, text below it, controls at their edge.
            var speaker = Rect("Speaker", half);
            speaker.anchorMin = new Vector2(0.12f, 1f);
            speaker.anchorMax = new Vector2(0.88f, 1f);
            speaker.pivot = new Vector2(0.5f, 1f);
            speaker.anchoredPosition = new Vector2(0f, -70f);
            speaker.sizeDelta = new Vector2(0f, 50f);
            s.speaker = Txt(speaker, speakerSize, TextAnchor.MiddleLeft, speakerColor);
            s.speaker.fontStyle = FontStyle.Bold;

            var text = Rect("Text", half);
            text.anchorMin = new Vector2(0.12f, 0f);
            text.anchorMax = new Vector2(0.88f, 1f);
            text.offsetMin = new Vector2(0f, 150f);
            text.offsetMax = new Vector2(0f, -130f);
            s.text = Txt(text, textSize, TextAnchor.UpperLeft, Color.white);
            s.text.horizontalOverflow = HorizontalWrapMode.Wrap;
            s.text.lineSpacing = 1.15f;
            var shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);

            var counter = Rect("Counter", half);
            counter.anchorMin = counter.anchorMax = new Vector2(0.88f, 1f);
            counter.pivot = new Vector2(1f, 1f);
            counter.anchoredPosition = new Vector2(0f, -70f);
            counter.sizeDelta = new Vector2(200f, 50f);
            s.counter = Txt(counter, 24, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.45f));

            // BACK button: plain text with an arrow, at this player's edge on the left.
            var back = Rect("Back Button", half);
            back.anchorMin = back.anchorMax = new Vector2(0.12f, 0f);
            back.pivot = new Vector2(0f, 0f);
            back.anchoredPosition = new Vector2(-20f, 40f);
            back.sizeDelta = new Vector2(320f, 90f);
            s.back = Txt(back, 34, TextAnchor.MiddleLeft, new Color(1f, 1f, 1f, 0.8f));
            s.back.text = "◀  BACK";
            s.backRect = back;

            var hint = Rect("Continue", half);
            hint.anchorMin = hint.anchorMax = new Vector2(0.88f, 0f);
            hint.pivot = new Vector2(1f, 0f);
            hint.anchoredPosition = new Vector2(0f, 40f);
            hint.sizeDelta = new Vector2(600f, 90f);
            s.hint = Txt(hint, 30, TextAnchor.MiddleRight, Color.white);
            s.hint.text = "Tap to continue";

            return s;
        }

        static RectTransform Rect(string n, Transform parent)
        {
            var go = new GameObject(n, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            return (RectTransform)go.transform;
        }

        static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        Text Txt(RectTransform rt, int size, TextAnchor anchor, Color color)
        {
            var t = rt.gameObject.AddComponent<Text>();
            t.font = _font;
            t.fontSize = size;
            t.alignment = anchor;
            t.color = color;
            t.raycastTarget = false;
            t.supportRichText = true;
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }
    }
}
