using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace EscapeRoom
{
    /// <summary>
    /// Puzzle 1 - the switchbox on the south wall of the server room.
    ///
    /// 1. Zoom in with the ring, then put the HAND token on the table so it touches the FRONT of the
    ///    switchbox (not just its top) and hold it there briefly -> the camera flies to the switchbox.
    /// 2. Slide a knob up or down with a finger. It follows the finger and snaps to up / middle / down.
    ///    (states: 0 up, 1 middle, 2 down)
    /// 3. Matching 'solution' restores the power (lights on); the camera flies back after a moment.
    /// 4. Turning the ring back (zoom out) flies back to the bird's-eye view at any time.
    /// </summary>
    public class SwitchPuzzle : MonoBehaviour
    {
        public const int Up = 0, Middle = 1, Down = 2;

        [Header("Solution (0 up, 1 middle, 2 down) - top row left->right, then bottom row left->right")]
        public int[] solution = { 1, 0, 1, 0, 2, 0, 1, 2 };

        [Header("Switchbox in the scene")]
        [Tooltip("Front face (quad) of the 3D switchbox.")]
        public Renderer panelFace;
        [Tooltip("The 8 knobs on the 3D switchbox.")]
        public Transform[] worldKnobs = new Transform[8];
        public float worldKnobTravel = 0.07f;

        [Header("Tokens (overridden by StreamingAssets/tokens.json)")]
        public int handTokenId = 15;
        public int ringTokenId = 1;

        [Header("Getting in with the hand")]
        [Tooltip("The camera has to be zoomed in at least this much (0 = overview, 1 = fully in).")]
        [Range(0f, 1f)] public float minZoomToEnter = 0.35f;
        [Tooltip("How far in front of the switchbox the hand may be (metres).")]
        public float frontReach = 0.7f;
        [Tooltip("How far behind the front face still counts (the hand overlapping the box).")]
        public float frontTolerance = 0.08f;
        [Tooltip("Extra width left and right of the switchbox (metres).")]
        public float sideMargin = 0.2f;
        public float holdSeconds = 0.6f;

        [Header("Close-up")]
        [Tooltip("How much of the screen height the switchbox fills (1 = exactly).")]
        public float closeUpFill = 0.85f;
        public float flySeconds = 1.4f;
        [Tooltip("Turning the ring back this far (degrees) flies out again.")]
        public float exitTurnDegrees = 45f;
        public float autoExitAfterSolveSeconds = 3f;

        [Header("Knob sliding")]
        [Tooltip("How close (relative to the knob size) a finger must start to grab a knob.")]
        public float grabRadius = 1.4f;

        [Header("Text")]
        public Color accentColor = new(0.25f, 0.85f, 1f, 1f);

        public bool Solved { get; private set; }
        public bool IsOpen { get; private set; }
        public int GetState(int slot) => _state[slot];
        public event Action OnSolved;

        // Layout of the panel picture (SwitchPanel.png, 1437 x 1972 px, measured from the top-left corner).
        static readonly Vector2 PanelPx = new(1437f, 1972f);
        static readonly Rect ScreenPx = new(710f, 190f, 370f, 245f);
        static readonly Rect IndicatorPx = new(1190f, 215f, 75f, 195f);

        readonly int[] _state = { 1, 1, 1, 1, 1, 1, 1, 1 };
        Vector3[] _knobMiddle;

        sealed class Drag { public int Knob; public float StartY; public float StartOffset; public float Offset; }
        readonly Dictionary<int, Drag> _drags = new();

        TangibleInput _input;
        BirdViewController _view;
        float _dwell, _exitAccum, _solvedAt = -1f;
        bool _busy, _needHandLeave;

        Text _display;
        Image _handRing, _handRingBack;
        Image _indicator;
        RectTransform _handLabelRect;

        void Awake()
        {
            _knobMiddle = new Vector3[worldKnobs.Length];
            for (int i = 0; i < worldKnobs.Length; i++)
                if (worldKnobs[i] != null) _knobMiddle[i] = worldKnobs[i].localPosition;
            BuildPanelDisplay();
            BuildHandLabel();
        }

        void Start()
        {
            _view = BirdViewController.Instance != null ? BirdViewController.Instance : FindAnyObjectByType<BirdViewController>();
            _input = TangibleInput.Instance != null ? TangibleInput.Instance : FindAnyObjectByType<TangibleInput>();
            if (_input != null)
            {
                _input.Rotated += OnRotated;
                _input.PointerDown += OnPointerDown;
                _input.PointerMoved += OnPointerMoved;
                _input.PointerUp += OnPointerUp;
            }
            UpdateDisplay();
        }

        void OnDestroy()
        {
            if (_input == null) return;
            _input.Rotated -= OnRotated;
            _input.PointerDown -= OnPointerDown;
            _input.PointerMoved -= OnPointerMoved;
            _input.PointerUp -= OnPointerUp;
        }

        // ------------------------------------------------------------------ entering with the hand

        void Update()
        {
            UpdateKnobVisuals();
            _handLabelRect.gameObject.SetActive(false);

            bool started = GameHUD.Instance == null || GameHUD.Instance.GameStarted;   // not during the tutorial
            if (!started || _view == null || _input == null || panelFace == null) return;

            if (IsOpen)
            {
                if (Solved && _solvedAt > 0f && Time.time - _solvedAt > autoExitAfterSolveSeconds) Leave();
                return;
            }
            if (_busy || _view.IsFlying || _view.InCloseUp) return;

            bool handHere = _input.TryGetScreenPosition(handTokenId, out var handScreen) && HandAtFront(handScreen);
            if (_needHandLeave)
            {
                if (!handHere) _needHandLeave = false;
                _dwell = 0f;
                return;
            }
            if (!handHere || _view.Zoom01 < minZoomToEnter)
            {
                _dwell = 0f;
                if (handHere) ShowHandRing(handScreen, 0f, false);
                return;
            }

            _dwell += Time.deltaTime;
            ShowHandRing(handScreen, _dwell / Mathf.Max(0.01f, holdSeconds), true);
            if (_dwell >= holdSeconds) Enter();
        }

        /// <summary>Is the hand (screen position) on the floor right in front of the switchbox?</summary>
        public bool HandAtFront(Vector2 handScreen)
        {
            if (!_view.ScreenToFloor(handScreen, out var floor)) return false;
            var face = panelFace.transform;
            Vector3 normal = -face.forward;   // the quad's visible side points into the room
            Vector3 right = Vector3.Cross(Vector3.up, normal).normalized;
            Vector3 centre = panelFace.bounds.center;
            Vector3 d = floor - new Vector3(centre.x, 0f, centre.z);
            float ahead = Vector3.Dot(d, normal);
            float side = Mathf.Abs(Vector3.Dot(d, right));
            float halfWidth = face.lossyScale.x * 0.5f;
            return ahead >= -frontTolerance && ahead <= frontReach && side <= halfWidth + sideMargin;
        }

        /// <summary>A ring around the hand token that fills while it opens the switchbox (no text).
        /// Dim and empty when the hand is in place but the camera is not zoomed in enough.</summary>
        void ShowHandRing(Vector2 screen, float progress, bool active)
        {
            _handLabelRect.gameObject.SetActive(true);
            _handLabelRect.position = screen;
            _handRing.fillAmount = Mathf.Clamp01(progress);
            _handRingBack.color = active ? new Color(1f, 1f, 1f, 0.35f) : new Color(1f, 1f, 1f, 0.12f + 0.1f * Mathf.PingPong(Time.time * 2f, 1f));
        }

        public void Enter()
        {
            if (IsOpen || _busy) return;
            _busy = true;
            _dwell = 0f;
            _exitAccum = 0f;
            _view.inputLocked = true;

            var face = panelFace.transform;
            Vector3 normal = -face.forward;
            Vector3 centre = panelFace.bounds.center;
            float height = face.lossyScale.y / Mathf.Max(0.1f, closeUpFill);
            float dist = height * 0.5f / Mathf.Tan(_view.viewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 pos = centre + normal * dist;
            Quaternion rot = Quaternion.LookRotation(-normal, Vector3.up);
            _view.FlyTo(pos, rot, flySeconds, () => { IsOpen = true; _busy = false; });
        }

        public void Leave()
        {
            if (!IsOpen || _busy) return;
            _busy = true;
            IsOpen = false;
            _drags.Clear();
            _solvedAt = -1f;
            _view.FlyBack(flySeconds * 0.85f, () =>
            {
                _view.inputLocked = false;
                _busy = false;
                _needHandLeave = true;   // lift / move the hand before it can open the box again
            });
        }

        void OnRotated(int id, float delta)
        {
            if (id != ringTokenId || !IsOpen || _busy) return;
            // Only turning back (zoom out) counts.
            _exitAccum = Mathf.Max(0f, _exitAccum - delta);
            if (_exitAccum >= exitTurnDegrees) Leave();
        }

        // ------------------------------------------------------------------ sliding the knobs

        void OnPointerDown(int pointer, Vector2 screen)
        {
            if (!IsOpen || _busy || Solved) return;
            var cam = _view.viewCamera;
            int best = -1;
            float bestDist = float.MaxValue;
            for (int i = 0; i < worldKnobs.Length; i++)
            {
                var k = worldKnobs[i];
                if (k == null) continue;
                Vector3 c = cam.WorldToScreenPoint(k.position);
                Vector3 top = cam.WorldToScreenPoint(k.position + k.up * k.lossyScale.y * 0.5f);
                Vector3 side = cam.WorldToScreenPoint(k.position + k.right * k.lossyScale.x * 0.5f);
                float rx = Mathf.Abs(side.x - c.x) * grabRadius, ry = Mathf.Abs(top.y - c.y) * grabRadius;
                float dx = (screen.x - c.x) / Mathf.Max(1f, rx), dy = (screen.y - c.y) / Mathf.Max(1f, ry);
                float dist = dx * dx + dy * dy;
                if (dist <= 1f && dist < bestDist) { best = i; bestDist = dist; }
            }
            if (best < 0) return;
            float offset = OffsetFor(_state[best]);
            _drags[pointer] = new Drag { Knob = best, StartY = screen.y, StartOffset = offset, Offset = offset };
        }

        void OnPointerMoved(int pointer, Vector2 screen)
        {
            if (!_drags.TryGetValue(pointer, out var d)) return;
            var k = worldKnobs[d.Knob];
            var cam = _view.viewCamera;
            Vector3 mid = k.parent.TransformPoint(_knobMiddle[d.Knob]);
            Vector3 up = k.parent.TransformPoint(_knobMiddle[d.Knob] + Vector3.up * worldKnobTravel);
            float pxPerTravel = cam.WorldToScreenPoint(up).y - cam.WorldToScreenPoint(mid).y;
            if (Mathf.Abs(pxPerTravel) < 1f) return;
            d.Offset = Mathf.Clamp(d.StartOffset + (screen.y - d.StartY) / pxPerTravel * worldKnobTravel,
                -worldKnobTravel, worldKnobTravel);
        }

        void OnPointerUp(int pointer, Vector2 screen)
        {
            if (!_drags.Remove(pointer, out var d)) return;
            int state = d.Offset > worldKnobTravel * 0.5f ? Up : d.Offset < -worldKnobTravel * 0.5f ? Down : Middle;
            SetState(d.Knob, state);
        }

        /// <summary>Sets a knob (used by sliding; also handy for tests).</summary>
        public void SetState(int slot, int state)
        {
            if (Solved) return;
            _state[slot] = Mathf.Clamp(state, Up, Down);
            if (IsSolved()) Solve();
        }

        float OffsetFor(int state) => state == Up ? worldKnobTravel : state == Down ? -worldKnobTravel : 0f;

        bool IsSolved()
        {
            for (int i = 0; i < 8; i++)
                if (_state[i] != solution[i]) return false;
            return true;
        }

        void Solve()
        {
            Solved = true;
            _solvedAt = Time.time;
            _drags.Clear();
            UpdateDisplay();
            if (PowerController.Instance != null) PowerController.Instance.RestorePower();
            Debug.Log("[EscapeRoom] Puzzle 1 solved - power restored.");
            OnSolved?.Invoke();
        }

        void UpdateKnobVisuals()
        {
            float k = 1f - Mathf.Exp(-16f * Time.deltaTime);
            var dragged = new Dictionary<int, float>();
            foreach (var d in _drags.Values) dragged[d.Knob] = d.Offset;
            for (int i = 0; i < worldKnobs.Length; i++)
            {
                if (worldKnobs[i] == null) continue;
                var target = _knobMiddle[i] + Vector3.up * (dragged.TryGetValue(i, out float off) ? off : OffsetFor(_state[i]));
                worldKnobs[i].localPosition = dragged.ContainsKey(i)
                    ? target
                    : Vector3.Lerp(worldKnobs[i].localPosition, target, k);
            }
        }

        // ------------------------------------------------------------------ display on the 3D switchbox

        void UpdateDisplay()
        {
            if (_display == null) return;
            _display.text = Solved ? "POWER\nON" : "POWER\nOFF";
            _display.color = Solved ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.3f, 0.25f);
            _indicator.color = Solved ? new Color(0.2f, 1f, 0.3f, 0.95f) : new Color(0f, 0f, 0f, 0f);
        }

        /// <summary>A small world-space canvas on the panel face for the screen text and indicator lamp.</summary>
        void BuildPanelDisplay()
        {
            if (panelFace == null) return;
            var face = panelFace.transform.parent != null ? panelFace.transform.parent : panelFace.transform;
            Vector2 sizeM = new(panelFace.transform.localScale.x, panelFace.transform.localScale.y);
            float metersPerPx = sizeM.x / PanelPx.x;

            var go = new GameObject("Panel Display", typeof(RectTransform), typeof(Canvas));
            go.transform.SetParent(face, false);
            go.transform.localPosition = panelFace.transform.localPosition + new Vector3(0f, 0f, -0.007f);
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * metersPerPx;
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var root = (RectTransform)go.transform;
            root.sizeDelta = PanelPx;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var screen = PanelChild(root, "Screen", ScreenPx);
            _display = screen.gameObject.AddComponent<Text>();
            _display.font = font;
            _display.fontSize = 84;
            _display.fontStyle = FontStyle.Bold;
            _display.alignment = TextAnchor.MiddleCenter;
            _display.lineSpacing = 0.9f;
            _display.horizontalOverflow = HorizontalWrapMode.Overflow;
            _display.verticalOverflow = VerticalWrapMode.Overflow;
            _display.raycastTarget = false;

            var ind = PanelChild(root, "Indicator", IndicatorPx);
            _indicator = ind.gameObject.AddComponent<Image>();
            _indicator.raycastTarget = false;
        }

        static RectTransform PanelChild(RectTransform root, string name, Rect px)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(root, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(px.x, -px.y);
            rt.sizeDelta = new Vector2(px.width, px.height);
            return rt;
        }

        /// <summary>A progress ring around the hand token while it opens the switchbox.</summary>
        void BuildHandLabel()
        {
            var go = new GameObject("Switchbox Hand Ring", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
            go.transform.SetParent(transform, false);
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 150;
            var scaler = go.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(GameHUD.ReferenceWidth, GameHUD.ReferenceHeight);
            scaler.matchWidthOrHeight = 1f;

            var sprite = RingSprite(128, 0.82f);
            var ring = new GameObject("Ring", typeof(RectTransform));
            ring.transform.SetParent(go.transform, false);
            _handLabelRect = (RectTransform)ring.transform;
            _handLabelRect.anchorMin = _handLabelRect.anchorMax = Vector2.zero;
            _handLabelRect.sizeDelta = new Vector2(220f, 220f);
            _handRingBack = ring.AddComponent<Image>();
            _handRingBack.sprite = sprite;
            _handRingBack.raycastTarget = false;

            var fill = new GameObject("Fill", typeof(RectTransform));
            fill.transform.SetParent(ring.transform, false);
            var frt = (RectTransform)fill.transform;
            frt.anchorMin = Vector2.zero; frt.anchorMax = Vector2.one;
            frt.offsetMin = frt.offsetMax = Vector2.zero;
            _handRing = fill.AddComponent<Image>();
            _handRing.sprite = sprite;
            _handRing.color = accentColor;
            _handRing.type = Image.Type.Filled;
            _handRing.fillMethod = Image.FillMethod.Radial360;
            _handRing.fillOrigin = (int)Image.Origin360.Top;
            _handRing.fillClockwise = true;
            _handRing.raycastTarget = false;
            _handLabelRect.gameObject.SetActive(false);
        }

        /// <summary>White anti-aliased ring texture (inner radius as a fraction of the outer one).</summary>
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
    }
}
