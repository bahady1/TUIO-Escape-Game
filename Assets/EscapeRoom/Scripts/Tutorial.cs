using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EscapeRoom
{
    /// <summary>
    /// Hands-on training after the story, before the timer starts. For every token the room is blurred
    /// except one glowing spot that shows exactly where to put it; once the token is there the blur clears
    /// and the players try what it does:
    ///   1. X token (green) -> turn it: the view turns to the east / west walls
    ///   2. Y token (blue)  -> turn it: the view turns to the north / south walls
    ///   3. EYE on the clue poster -> turn it: the camera moves towards the poster; turn back to move away
    ///   4. HAND token   -> hold it still: a ring fills (this is how things are opened)
    ///   5. HINT token   -> a hint appears next to it; lift it to hide the hint
    /// Then a tap starts the game and the timer. Game master: Space skips the current step.
    /// </summary>
    public class Tutorial : MonoBehaviour
    {
        public static Tutorial Instance { get; private set; }

        public BirdViewController birdView;
        [Tooltip("The clue poster the players zoom into in step 3.")]
        public Renderer posterRenderer;
        [Tooltip("Step 3: how far the ring must move the camera towards the poster (0..1).")]
        [Range(0.1f, 1f)] public float ringZoomGoal = 0.6f;
        [Tooltip("Step 3: turning back counts as done below this zoom (0..1).")]
        [Range(0f, 0.5f)] public float ringBackGoal = 0.1f;

        [Header("Where the tokens go (screen, 0..1 from bottom-left)")]
        public Vector2 greenSpot = new(0.27f, 0.58f);
        public Vector2 blueSpot = new(0.73f, 0.58f);
        public Vector2 handSpot = new(0.5f, 0.6f);
        public Vector2 hintSpot = new(0.5f, 0.6f);
        [Tooltip("Radius of the clear spot (fraction of the screen height).")]
        public float spotRadius = 0.11f;

        [Header("Goals")]
        [Tooltip("How far the head must lean in steps 1 and 2 (0..1 of the way to the side).")]
        public float leanGoal = 0.35f;
        public float handHoldSeconds = 1.2f;
        public float stepDoneSeconds = 1.2f;
        [TextArea(2, 3)] public string readyText = "Get the power back and get out within 15 minutes. Keep talking!";
        [Tooltip("Include the hint-token step (switched off by a story without hints).")]
        public bool includeHintStep = true;
        [TextArea(1, 2)] public string practiceHint = "This is a hint! In the game, the next hint appears here every time you put this token down.";

        [Header("Blur")]
        [Tooltip("The blurred room is rendered at 1 / this of the screen size (bigger = blurrier).")]
        public int blurDownscale = 10;
        [Range(0f, 1f)] public float blurBrightness = 0.5f;

        [Header("Look")]
        public Color accentColor = new(0.25f, 0.85f, 1f, 1f);
        public Color greenColor = new(0.3f, 0.85f, 0.35f, 1f);
        public Color blueColor = new(0.3f, 0.55f, 1f, 1f);
        public Color yellowColor = new(1f, 0.82f, 0.2f, 1f);

        public bool IsRunning { get; private set; }
        public int Step { get; private set; }

        Font _font;
        GameObject _root;
        // The instruction text exists twice: [0] reads from the bottom edge, [1] is turned around for the top edge.
        Text[] _title = new Text[2], _body = new Text[2], _counter = new Text[2], _footer = new Text[2], _spotLabel = new Text[2];
        Image[] _bar = new Image[2];
        Image _spotRing, _holdRing;
        RectTransform _spot, _hold;
        RawImage _blur;
        Material _blurMat;
        Camera _blurCam;
        RenderTexture _blurRT;
        TangibleInput _input;
        bool _tapped;
        readonly Dictionary<int, float> _lastRotated = new();
        Vector2 _hole = new(0.5f, 0.5f);
        float _holeRadius = 1.5f, _holeTarget = 1.5f, _blurOpacity, _blurOpacityTarget;

        int LabId => birdView != null ? birdView.labTokenId : 3;
        int ServerId => birdView != null ? birdView.serverTokenId : 13;
        int RingId => birdView != null ? birdView.ringTokenId : 1;
        int HandId { get { var p = FindAnyObjectByType<SwitchPuzzle>(); return p != null ? p.handTokenId : 15; } }
        int HintId => GameHUD.Instance != null ? GameHUD.Instance.hintTokenId : 20;

        void Awake()
        {
            Instance = this;
            _font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildUI();
            _root.SetActive(false);
        }

        void Start()
        {
            if (birdView == null) birdView = BirdViewController.Instance;
            _input = TangibleInput.Instance != null ? TangibleInput.Instance : FindAnyObjectByType<TangibleInput>();
            if (_input != null)
            {
                _input.Tapped += OnTapped;
                _input.Rotated += OnRotated;
            }
        }

        void OnDestroy()
        {
            if (_input != null)
            {
                _input.Tapped -= OnTapped;
                _input.Rotated -= OnRotated;
            }
            ReleaseBlur();
            if (Instance == this) Instance = null;
        }

        void OnTapped(Vector2 _) => _tapped = true;
        void OnRotated(int id, float _) => _lastRotated[id] = Time.unscaledTime;

        /// <summary>Starts the training (called by the intro when the story is over).</summary>
        public void Begin()
        {
            if (IsRunning) return;
            StartCoroutine(Run());
        }

        // ------------------------------------------------------------------ the steps

        IEnumerator Run()
        {
            IsRunning = true;
            _root.SetActive(true);
            if (GameHUD.Instance != null) GameHUD.Instance.EnableControls();

            // 1. green token
            Step = 1;
            yield return PlaceToken(LabId, greenColor, "X", () => Spot(greenSpot), 1);
            float startX = birdView != null ? birdView.Lean.x : 0f;
            Show(1, "X TOKEN", greenColor, "Turn it to look at the east and west walls.");
            yield return WaitUntilDone(() => birdView == null ? 1f : Mathf.Abs(birdView.Lean.x - startX) / leanGoal);
            yield return Done("Nice!");

            // 2. blue token
            Step = 2;
            yield return PlaceToken(ServerId, blueColor, "Y", () => Spot(blueSpot), 2);
            float startY = birdView != null ? birdView.Lean.y : 0f;
            Show(2, "Y TOKEN", blueColor, "Turn it to look at the north and south walls.");
            yield return WaitUntilDone(() => birdView == null ? 1f : Mathf.Abs(birdView.Lean.y - startY) / leanGoal);
            yield return Done("Great!");

            // 3. ring on the clue poster
            Step = 3;
            if (birdView != null) birdView.ResetView();   // the poster is easy to find from the top view
            yield return PlaceToken(RingId, yellowColor, "EYE", PosterSpot, 3, "on the poster in the circle");
            Show(3, "EYE", yellowColor, "Turn it clockwise to move up to the poster.");
            yield return WaitUntilDone(() => birdView == null ? 1f : birdView.Zoom01 / ringZoomGoal);
            yield return Done("First clue found!");
            if (birdView != null)
            {
                Show(3, "EYE", yellowColor, "Turn it back to move away again.");
                float peak = Mathf.Max(birdView.Zoom01, ringBackGoal + 0.05f);
                yield return WaitUntilDone(() => (peak - birdView.Zoom01) / (peak - ringBackGoal));
                yield return Done("Perfect!");
            }

            // 4. hand token
            Step = 4;
            yield return PlaceToken(HandId, yellowColor, "HAND", () => Spot(handSpot), 4);
            Show(4, "HAND TOKEN", yellowColor, "Hold it still until the ring is full - that opens things.");
            float held = 0f;
            yield return WaitUntilDone(() =>
            {
                if (_input != null && _input.TryGetScreenPosition(HandId, out var p))
                {
                    held += Time.deltaTime;
                    ShowHold(p, held / handHoldSeconds);
                }
                else { held = 0f; _hold.gameObject.SetActive(false); }
                return held / handHoldSeconds;
            });
            _hold.gameObject.SetActive(false);
            yield return Done("Opened!");

            // 5. hint token (only when the game uses hints)
            if (includeHintStep)
            {
            Step = 5;
            yield return PlaceToken(HintId, yellowColor, "HINT", () => Spot(hintSpot), 5);
            Show(5, "HINT TOKEN", yellowColor, "Lift it to hide the hint.");
            yield return WaitUntilDone(() =>
            {
                if (_input != null && _input.TryGetScreenPosition(HintId, out var p))
                {
                    if (GameHUD.Instance != null) GameHUD.Instance.ShowHint(practiceHint, false, p);
                    return 0.5f;
                }
                if (GameHUD.Instance != null) GameHUD.Instance.ClearHint();
                return 1f;
            });
            if (GameHUD.Instance != null) GameHUD.Instance.ClearHint();
            yield return Done("Use it when you are stuck.");
            }

            // Ready
            Step = 6;
            SetBlur(false);
            Show(0, "READY?", accentColor, readyText);
            SetBarVisible(false);
            SetFooter("Tap to start");
            yield return new WaitForSeconds(0.6f);
            _tapped = false;
            while (!_tapped && !SkipPressed()) { Pulse(); yield return null; }

            _root.SetActive(false);
            ReleaseBlur();
            Step = 0;
            IsRunning = false;
            if (birdView != null) birdView.ResetView();
            if (GameHUD.Instance != null) GameHUD.Instance.BeginGame();
        }

        /// <summary>Blurs the room except the spot, and waits until the token is on the table.</summary>
        IEnumerator PlaceToken(int id, Color color, string name, Func<Vector2> spot, int step, string where = "in the circle")
        {
            bool ring = name == "EYE";   // "Put the EYE ..." (no "token")
            Show(step, ring ? name : name + " TOKEN", color,
                $"Put the <color=#{Hex(color)}><b>{name}</b></color>{(ring ? "" : " token")} {where}.");
            SetBarVisible(false);
            SetFooter("");
            float since = Time.unscaledTime;
            foreach (var l in _spotLabel) { l.text = name; l.color = color; }
            SetBlur(true);
            while (true)
            {
                Vector2 s = spot();
                _hole = new Vector2(s.x / Mathf.Max(1, Screen.width), s.y / Mathf.Max(1, Screen.height));
                _spot.position = s;
                float k = Mathf.PingPong(Time.unscaledTime * 1.4f, 1f);
                _spot.localScale = Vector3.one * (1f + 0.08f * k);
                var c = color; c.a = 0.6f + 0.4f * k; _spotRing.color = c;

                bool placed = (_input != null && _input.TryGetScreenPosition(id, out _)) ||
                              (_lastRotated.TryGetValue(id, out float t) && t > since);
                if (placed || SkipPressed()) break;
                yield return null;
            }
            SetBlur(false);
            SetBarVisible(true);
        }

        IEnumerator WaitUntilDone(Func<float> progress)
        {
            SetBarVisible(true);
            SetFooter("");
            foreach (var b in _bar) b.fillAmount = 0f;
            yield return null;
            while (true)
            {
                float p = Mathf.Clamp01(progress());
                foreach (var b in _bar) b.fillAmount = Mathf.Lerp(b.fillAmount, p, 1f - Mathf.Exp(-10f * Time.deltaTime));
                if (p >= 1f || SkipPressed()) break;
                yield return null;
            }
            foreach (var b in _bar) b.fillAmount = 1f;
        }

        IEnumerator Done(string text)
        {
            foreach (var t in _title) { t.text = text; t.color = accentColor; }
            foreach (var t in _body) t.text = "";
            yield return new WaitForSeconds(stepDoneSeconds);
        }

        static Vector2 Spot(Vector2 normalised) => new(normalised.x * Screen.width, normalised.y * Screen.height);

        /// <summary>Where the poster is on the screen right now (middle of the screen if it cannot be seen).</summary>
        Vector2 PosterSpot()
        {
            var cam = birdView != null ? birdView.viewCamera : null;
            if (posterRenderer == null || cam == null) return Spot(new Vector2(0.5f, 0.6f));
            var s = cam.WorldToScreenPoint(posterRenderer.bounds.center);
            return s.z > 0f ? (Vector2)s : Spot(new Vector2(0.5f, 0.6f));
        }

        void ShowHold(Vector2 screen, float progress)
        {
            _hold.gameObject.SetActive(true);
            _hold.position = screen;
            _holdRing.fillAmount = Mathf.Clamp01(progress);
        }

        void Update()
        {
            if (!IsRunning) return;
            // Animate the blur and the clear spot.
            float k = 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime);
            _holeRadius = Mathf.Lerp(_holeRadius, _holeTarget, k);
            _blurOpacity = Mathf.Lerp(_blurOpacity, _blurOpacityTarget, k);
            bool on = _blurMat != null && _blurOpacity > 0.01f;
            _blur.gameObject.SetActive(on);
            if (_blurCam != null) _blurCam.enabled = on;
            if (!on) return;
            EnsureBlurCamera();
            _blurMat.SetVector("_Hole", new Vector4(_hole.x, _hole.y, _holeRadius, spotRadius * 0.35f));
            _blurMat.SetFloat("_Aspect", (float)Screen.width / Mathf.Max(1, Screen.height));
            _blurMat.SetFloat("_Dim", blurBrightness);
            _blurMat.SetFloat("_Opacity", _blurOpacity);
        }

        /// <summary>On: blurred room with a small clear spot. Off: the spot opens up and the blur fades out.</summary>
        void SetBlur(bool on)
        {
            if (on && _blurOpacity < 0.05f) _holeRadius = 1.5f;   // start wide, then close in on the spot
            _holeTarget = on ? spotRadius : 1.5f;
            _blurOpacityTarget = on ? 1f : 0f;
            _spot.gameObject.SetActive(on);
        }

        void EnsureBlurCamera()
        {
            var main = birdView != null ? birdView.viewCamera : null;
            if (main == null) return;
            int w = Mathf.Max(32, Screen.width / Mathf.Max(2, blurDownscale));
            int h = Mathf.Max(32, Screen.height / Mathf.Max(2, blurDownscale));
            if (_blurRT == null || _blurRT.width != w || _blurRT.height != h)
            {
                if (_blurRT != null) _blurRT.Release();
                _blurRT = new RenderTexture(w, h, 16) { filterMode = FilterMode.Bilinear, name = "Tutorial Blur" };
                _blur.texture = _blurRT;
                if (_blurCam != null) _blurCam.targetTexture = _blurRT;
            }
            if (_blurCam == null)
            {
                // A second camera that follows the main one and renders the room small (= soft) for the blur.
                var go = new GameObject("Tutorial Blur Camera");
                go.transform.SetParent(main.transform, false);
                _blurCam = go.AddComponent<Camera>();
                _blurCam.CopyFrom(main);
                _blurCam.rect = new Rect(0, 0, 1, 1);
                _blurCam.depth = main.depth - 1;
                _blurCam.targetTexture = _blurRT;
            }
            _blurCam.transform.localPosition = Vector3.zero;
            _blurCam.transform.localRotation = Quaternion.identity;
            _blurCam.fieldOfView = main.fieldOfView;
            _blurCam.projectionMatrix = main.projectionMatrix;   // the box view uses an off-axis projection
        }

        void ReleaseBlur()
        {
            if (_blurCam != null) Destroy(_blurCam.gameObject);
            _blurCam = null;
            if (_blurRT != null) { _blurRT.Release(); _blurRT = null; }
            if (_blur != null) _blur.gameObject.SetActive(false);
        }

        void Pulse()
        {
            foreach (var f in _footer)
            {
                var c = f.color;
                c.a = 0.5f + 0.5f * Mathf.PingPong(Time.time * 1.5f, 1f);
                f.color = c;
            }
        }

        static bool SkipPressed()
        {
#if ENABLE_INPUT_SYSTEM
            return Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
#else
            return Input.GetKeyDown(KeyCode.Space);
#endif
        }

        static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);

        void Show(int step, string title, Color color, string body)
        {
            for (int i = 0; i < 2; i++)
            {
                _title[i].text = title;
                _title[i].color = color;
                _bar[i].color = color;
                _bar[i].fillAmount = 0f;
                _body[i].text = body;
                _counter[i].text = step > 0 ? $"{step} / {(includeHintStep ? 5 : 4)}" : "";
            }
        }

        void SetBarVisible(bool on) { foreach (var b in _bar) b.transform.parent.gameObject.SetActive(on); }
        void SetFooter(string text) { foreach (var f in _footer) f.text = text; }

        // ------------------------------------------------------------------ UI

        void BuildUI()
        {
            _root = new GameObject("Tutorial Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            _root.transform.SetParent(transform, false);
            var canvas = _root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 250;
            var scaler = _root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameHUD.ReferenceWidth, GameHUD.ReferenceHeight);
            scaler.matchWidthOrHeight = 1f;
            var root = (RectTransform)_root.transform;

            // Blurred room with a clear hole (full screen, behind everything else).
            var blur = NewRect("Blur", root);
            Stretch(blur);
            _blur = blur.gameObject.AddComponent<RawImage>();
            _blur.raycastTarget = false;
            var shader = Resources.Load<Shader>("TutorialSpotlight");
            if (shader != null && shader.isSupported) _blurMat = new Material(shader);
            else Debug.LogWarning("[EscapeRoom] TutorialSpotlight shader missing - the tutorial shows the spots without blur.");
            _blur.material = _blurMat;
            blur.gameObject.SetActive(false);

            // The glowing spot: ring + name of the token.
            var ringSprite = RingSprite(160, 0.88f);
            _spot = NewRect("Spot", root);
            _spot.anchorMin = _spot.anchorMax = Vector2.zero;
            float d = spotRadius * GameHUD.ReferenceHeight * 2f;
            _spot.sizeDelta = new Vector2(d, d);
            _spotRing = _spot.gameObject.AddComponent<Image>();
            _spotRing.sprite = ringSprite;
            _spotRing.raycastTarget = false;
            // Token name twice: above the circle for the bottom player, below it (turned around) for the top player.
            for (int i = 0; i < 2; i++)
            {
                var label = NewRect(i == 0 ? "Label" : "Label (top side)", _spot);
                label.anchorMin = label.anchorMax = new Vector2(0.5f, i == 0 ? 1f : 0f);
                label.pivot = new Vector2(0.5f, 0f);
                label.anchoredPosition = new Vector2(0f, i == 0 ? 14f : -14f);
                label.localRotation = i == 0 ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
                label.sizeDelta = new Vector2(600f, 60f);
                _spotLabel[i] = AddText(label, 40, TextAnchor.MiddleCenter, Color.white);
                _spotLabel[i].fontStyle = FontStyle.Bold;
                var outline = label.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(0f, 0f, 0f, 0.8f);
                outline.effectDistance = new Vector2(2f, -2f);
            }
            _spot.gameObject.SetActive(false);

            // Filling ring around the hand token (step 4).
            _hold = NewRect("Hold", root);
            _hold.anchorMin = _hold.anchorMax = Vector2.zero;
            _hold.sizeDelta = new Vector2(220f, 220f);
            var holdBack = _hold.gameObject.AddComponent<Image>();
            holdBack.sprite = RingSprite(128, 0.82f);
            holdBack.color = new Color(1f, 1f, 1f, 0.3f);
            holdBack.raycastTarget = false;
            var fill = NewRect("Fill", _hold);
            Stretch(fill);
            _holdRing = fill.gameObject.AddComponent<Image>();
            _holdRing.sprite = holdBack.sprite;
            _holdRing.color = yellowColor;
            _holdRing.type = Image.Type.Filled;
            _holdRing.fillMethod = Image.FillMethod.Radial360;
            _holdRing.fillOrigin = (int)Image.Origin360.Top;
            _holdRing.raycastTarget = false;
            _hold.gameObject.SetActive(false);

            // Instructions: plain text, no boxes - once at each long side of the table (the top copy is turned
            // around), so both players can read them.
            for (int i = 0; i < 2; i++) BuildSide(root, i);
        }

        void BuildSide(RectTransform root, int i)
        {
            bool top = i == 1;
            var side = NewRect(top ? "Instructions (top side)" : "Instructions (bottom side)", root);
            side.anchorMin = new Vector2(0.5f, top ? 1f : 0f);
            side.anchorMax = side.anchorMin;
            side.pivot = new Vector2(0.5f, 0f);
            side.localRotation = top ? Quaternion.Euler(0f, 0f, 180f) : Quaternion.identity;
            side.sizeDelta = new Vector2(1700f, 250f);
            side.anchoredPosition = Vector2.zero;

            // Seen from that player, from the table edge inwards: footer, progress line, instruction, title.
            var title = NewRect("Title", side);
            title.anchorMin = new Vector2(0f, 1f);
            title.anchorMax = new Vector2(1f, 1f);
            title.pivot = new Vector2(0.5f, 1f);
            title.sizeDelta = new Vector2(0f, 56f);
            title.anchoredPosition = new Vector2(0f, -10f);
            _title[i] = AddText(title, 34, TextAnchor.MiddleCenter, accentColor);
            _title[i].fontStyle = FontStyle.Bold;
            Shade(title);

            var counter = NewRect("Counter", side);
            counter.anchorMin = counter.anchorMax = new Vector2(1f, 1f);
            counter.pivot = new Vector2(1f, 1f);
            counter.sizeDelta = new Vector2(200f, 56f);
            counter.anchoredPosition = new Vector2(0f, -10f);
            _counter[i] = AddText(counter, 26, TextAnchor.MiddleRight, new Color(1f, 1f, 1f, 0.55f));
            Shade(counter);

            var body = NewRect("Text", side);
            body.anchorMin = new Vector2(0f, 1f);
            body.anchorMax = new Vector2(1f, 1f);
            body.pivot = new Vector2(0.5f, 1f);
            body.sizeDelta = new Vector2(0f, 70f);
            body.anchoredPosition = new Vector2(0f, -70f);
            _body[i] = AddText(body, 44, TextAnchor.MiddleCenter, Color.white);
            Shade(body);

            // Thin progress line (no track behind it).
            var barRoot = NewRect("Progress", side);
            barRoot.anchorMin = barRoot.anchorMax = new Vector2(0.5f, 1f);
            barRoot.pivot = new Vector2(0.5f, 1f);
            barRoot.sizeDelta = new Vector2(700f, 6f);
            barRoot.anchoredPosition = new Vector2(0f, -150f);
            var bar = NewRect("Fill", barRoot);
            Stretch(bar);
            _bar[i] = AddImage(bar, accentColor);
            _bar[i].sprite = WhiteSprite();
            _bar[i].type = Image.Type.Filled;
            _bar[i].fillMethod = Image.FillMethod.Horizontal;
            _bar[i].fillOrigin = 0;
            _bar[i].fillAmount = 0f;

            var footer = NewRect("Footer", side);
            footer.anchorMin = new Vector2(0f, 1f);
            footer.anchorMax = new Vector2(1f, 1f);
            footer.pivot = new Vector2(0.5f, 1f);
            footer.sizeDelta = new Vector2(0f, 50f);
            footer.anchoredPosition = new Vector2(0f, -172f);
            _footer[i] = AddText(footer, 30, TextAnchor.MiddleCenter, Color.white);
            Shade(footer);
        }

        /// <summary>Soft dark edge so plain text stays readable on the room behind it.</summary>
        static void Shade(RectTransform rt)
        {
            var o = rt.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.85f);
            o.effectDistance = new Vector2(2f, -2f);
        }

        static Sprite _white;
        static Sprite WhiteSprite()
        {
            if (_white != null) return _white;
            var tex = Texture2D.whiteTexture;
            _white = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f));
            return _white;
        }

        static Sprite RingSprite(int size, float inner)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float c = (size - 1) * 0.5f, outerR = size * 0.5f - 1f, innerR = outerR * inner;
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(outerR - d + 0.5f) * Mathf.Clamp01(d - innerR + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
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

        static Image AddImage(RectTransform rt, Color color)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.color = color;
            img.raycastTarget = false;
            return img;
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
