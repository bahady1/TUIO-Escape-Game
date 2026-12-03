using System;
using System.Collections.Generic;
using TuioNet.Tuio11;
using TuioNet.Tuio20;
using TuioUnity.Common;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace EscapeRoom
{
    /// <summary>
    /// Single entry point for everything the table sends:
    ///   - tangibles (by marker / symbol id): rotation deltas + screen position
    ///   - finger touches (TUIO cursors) and the mouse: Tapped, and PointerDown / PointerMoved / PointerUp for drags
    ///
    /// Simulation without the table:
    ///   A / D            turn the lab token     (look west / east)
    ///   Left / Right     turn the server token  (look north / south)
    ///   mouse wheel      turn the ring at the mouse position (zoom)
    ///   R                place / remove the ring at the mouse (it follows the mouse); Q / E turn it
    ///   G                place / remove the hand token at the mouse (it follows the mouse)
    ///   T                place / remove the hint token at the mouse (shows the next hint)
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class TangibleInput : MonoBehaviour
    {
        public static TangibleInput Instance { get; private set; }

        /// <summary>Pointer id used for the mouse in the Pointer events.</summary>
        public const int MousePointerId = -1;

        [Tooltip("TUIO session in the scene. Found automatically when empty.")]
        public TuioSessionBehaviour session;

        [Tooltip("Angle changes smaller than this (degrees) are treated as tracker jitter.")]
        public float jitterThreshold = 0.5f;

        [Tooltip("Log every tangible that is placed on / removed from the table (handy to find the marker ids).")]
        public bool logObjects = true;

        [Header("Taps")]
        [Tooltip("Mouse clicks also count as taps (the table's touch screen usually sends mouse clicks too).")]
        public bool mouseClicksAsTaps = true;
        [Tooltip("A TUIO touch and the matching OS click arrive together; taps this close in time and space count once.")]
        public float tapDedupeSeconds = 0.25f;
        public float tapDedupePixels = 90f;
        [Tooltip("The mouse is ignored for drags while (and shortly after) TUIO touches are active, so a touch is not counted twice.")]
        public float mouseIgnoreAfterTouchSeconds = 0.5f;

        [Header("Simulation (keyboard / mouse, no table needed)")]
        public bool enableSimulation = true;
        // Overridden at start by StreamingAssets/tokens.json ("lab", "server", "ring", "hand", "hint").
        public int leftSimulatedId = 3;
        public int rightSimulatedId = 13;
        public int ringSimulatedId = 1;
        public int handSimulatedId = 15;
        public int hintSimulatedId = 20;
        public float simulatedKeyStep = 30f;
        public float simulatedWheelStep = 20f;
        public float simulatedRingStep = 90f;

        /// <summary>(symbolId, deltaDegrees). Positive = clockwise.</summary>
        public event Action<int, float> Rotated;
        public event Action<int> ObjectAdded;
        public event Action<int> ObjectRemoved;
        /// <summary>Finger touch or click, in screen pixels.</summary>
        public event Action<Vector2> Tapped;
        /// <summary>(pointerId, screen position). Finger down / mouse button down.</summary>
        public event Action<int, Vector2> PointerDown;
        /// <summary>(pointerId, screen position). Finger / mouse moved while down.</summary>
        public event Action<int, Vector2> PointerMoved;
        /// <summary>(pointerId, last screen position). Finger lifted / mouse button released.</summary>
        public event Action<int, Vector2> PointerUp;

        sealed class Tracked
        {
            public int Id;
            public Func<float> AngleRadians;
            public Func<Vector2> Position; // TUIO normalised, y down
            public float LastDegrees;
        }

        sealed class Pointer
        {
            public int Id;
            public Func<Vector2> Position; // TUIO normalised, y down
            public Vector2 Last;           // screen
        }

        readonly Dictionary<uint, Tracked> _tracked = new();
        readonly Dictionary<uint, Pointer> _pointers = new();
        readonly Dictionary<int, Vector2> _simulated = new();
        Tuio11Dispatcher _d11;
        Tuio20Dispatcher _d20;
        float _lastTapTime = -10f;
        Vector2 _lastTapPos;
        float _lastTouchTime = -10f;
        bool _mouseDown;
        Vector2 _mouseLast;

        void Awake()
        {
            Instance = this;
            if (session == null) session = FindAnyObjectByType<TuioSessionBehaviour>();
            if (session == null)
                Debug.LogWarning("[EscapeRoom] No TuioSessionBehaviour in the scene - only keyboard/mouse simulation is active.");
        }

        void OnEnable()
        {
            if (session == null) return;
            var dispatcher = session.TuioDispatcher;
            if (dispatcher is Tuio11Dispatcher d11)
            {
                _d11 = d11;
                _d11.OnObjectAdd += Add11;
                _d11.OnObjectRemove += Remove11;
                _d11.OnCursorAdd += CursorAdd11;
                _d11.OnCursorRemove += CursorRemove11;
            }
            else if (dispatcher is Tuio20Dispatcher d20)
            {
                _d20 = d20;
                _d20.OnObjectAdd += Add20;
                _d20.OnObjectRemove += Remove20;
            }
        }

        void OnDisable()
        {
            if (_d11 != null)
            {
                _d11.OnObjectAdd -= Add11;
                _d11.OnObjectRemove -= Remove11;
                _d11.OnCursorAdd -= CursorAdd11;
                _d11.OnCursorRemove -= CursorRemove11;
                _d11 = null;
            }
            if (_d20 != null)
            {
                _d20.OnObjectAdd -= Add20;
                _d20.OnObjectRemove -= Remove20;
                _d20 = null;
            }
            _tracked.Clear();
            _pointers.Clear();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        // ---------- TUIO 1.1 ----------
        void Add11(object sender, Tuio11Object obj) =>
            Track(obj.SessionId, (int)obj.SymbolId, () => obj.Angle, () => new Vector2(obj.Position.X, obj.Position.Y));

        void Remove11(object sender, Tuio11Object obj) => Untrack(obj.SessionId);

        void CursorAdd11(object sender, Tuio11Cursor cursor) =>
            AddPointer(cursor.SessionId, () => new Vector2(cursor.Position.X, cursor.Position.Y));

        void CursorRemove11(object sender, Tuio11Cursor cursor) => RemovePointer(cursor.SessionId);

        // ---------- TUIO 2.0 ----------
        void Add20(object sender, Tuio20Object obj)
        {
            if (obj.ContainsNewTuioToken())
            {
                var token = obj.Token;
                Track(obj.SessionId, (int)token.ComponentId, () => token.Angle, () => new Vector2(token.Position.X, token.Position.Y));
            }
            else if (obj.ContainsNewTuioPointer())
            {
                var p = obj.Pointer;
                AddPointer(obj.SessionId, () => new Vector2(p.Position.X, p.Position.Y));
            }
        }

        void Remove20(object sender, Tuio20Object obj)
        {
            Untrack(obj.SessionId);
            RemovePointer(obj.SessionId);
        }

        // ---------- tokens ----------
        void Track(uint sessionId, int symbolId, Func<float> angle, Func<Vector2> position)
        {
            _tracked[sessionId] = new Tracked
            {
                Id = symbolId,
                AngleRadians = angle,
                Position = position,
                LastDegrees = angle() * Mathf.Rad2Deg
            };
            if (logObjects) Debug.Log($"[EscapeRoom] Tangible {symbolId} placed on the table.");
            ObjectAdded?.Invoke(symbolId);
        }

        void Untrack(uint sessionId)
        {
            if (!_tracked.Remove(sessionId, out var t)) return;
            if (logObjects) Debug.Log($"[EscapeRoom] Tangible {t.Id} removed from the table.");
            ObjectRemoved?.Invoke(t.Id);
        }

        // ---------- touches ----------
        void AddPointer(uint sessionId, Func<Vector2> position)
        {
            var screen = ToScreen(position());
            _pointers[sessionId] = new Pointer { Id = (int)sessionId, Position = position, Last = screen };
            _lastTouchTime = Time.unscaledTime;
            Tap(screen);
            PointerDown?.Invoke((int)sessionId, screen);
        }

        void RemovePointer(uint sessionId)
        {
            if (!_pointers.Remove(sessionId, out var p)) return;
            _lastTouchTime = Time.unscaledTime;
            PointerUp?.Invoke(p.Id, p.Last);
        }

        static Vector2 ToScreen(Vector2 tuio) => new(tuio.x * Screen.width, (1f - tuio.y) * Screen.height);

        /// <summary>Is the tangible with this marker id on the table right now?</summary>
        public bool IsPresent(int symbolId) => TryGetScreenPosition(symbolId, out _);

        /// <summary>Screen position (pixels) of a tangible that is on the table.</summary>
        public bool TryGetScreenPosition(int symbolId, out Vector2 screen)
        {
            foreach (var t in _tracked.Values)
            {
                if (t.Id != symbolId) continue;
                screen = ToScreen(t.Position());
                return true;
            }
            return _simulated.TryGetValue(symbolId, out screen);
        }

        void Tap(Vector2 screen)
        {
            if (Time.unscaledTime - _lastTapTime < tapDedupeSeconds && Vector2.Distance(screen, _lastTapPos) < tapDedupePixels) return;
            _lastTapTime = Time.unscaledTime;
            _lastTapPos = screen;
            Tapped?.Invoke(screen);
        }

        void Update()
        {
            foreach (var t in _tracked.Values)
            {
                float degrees = t.AngleRadians() * Mathf.Rad2Deg;
                float delta = Mathf.DeltaAngle(t.LastDegrees, degrees);
                if (Mathf.Abs(delta) < jitterThreshold) continue;
                t.LastDegrees = degrees;
                Rotated?.Invoke(t.Id, delta);
            }

            foreach (var p in _pointers.Values)
            {
                var screen = ToScreen(p.Position());
                if ((screen - p.Last).sqrMagnitude < 0.25f) continue;
                p.Last = screen;
                _lastTouchTime = Time.unscaledTime;
                PointerMoved?.Invoke(p.Id, screen);
            }

            UpdateMouseAndKeys();
        }

        // ---------- simulation API (also used by tests) ----------

        /// <summary>Feed a rotation as if it came from the table.</summary>
        public void Simulate(int symbolId, float deltaDegrees) => Rotated?.Invoke(symbolId, deltaDegrees);

        /// <summary>Place (or move) a simulated tangible at a screen position.</summary>
        public void SimulatePlace(int symbolId, Vector2 screen)
        {
            bool isNew = !_simulated.ContainsKey(symbolId);
            _simulated[symbolId] = screen;
            if (isNew) ObjectAdded?.Invoke(symbolId);
        }

        public void SimulateRemove(int symbolId)
        {
            if (_simulated.Remove(symbolId)) ObjectRemoved?.Invoke(symbolId);
        }

        /// <summary>Feed a tap as if it came from the table.</summary>
        public void SimulateTap(Vector2 screen) => Tap(screen);

        /// <summary>Feed a finger drag step as if it came from the table (phase 0 = down, 1 = move, 2 = up).</summary>
        public void SimulatePointer(int pointerId, Vector2 screen, int phase)
        {
            if (phase == 0) PointerDown?.Invoke(pointerId, screen);
            else if (phase == 1) PointerMoved?.Invoke(pointerId, screen);
            else PointerUp?.Invoke(pointerId, screen);
        }

        void UpdateMouseAndKeys()
        {
            bool click = false, held = false, rKey = false, gKey = false, tKey = false, qKey = false, eKey = false;
            bool aKey = false, dKey = false, left = false, right = false;
            Vector2 mousePos = Vector2.zero;
            float scroll = 0f;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                rKey = kb.rKey.wasPressedThisFrame; gKey = kb.gKey.wasPressedThisFrame; tKey = kb.tKey.wasPressedThisFrame;
                qKey = kb.qKey.wasPressedThisFrame; eKey = kb.eKey.wasPressedThisFrame;
                aKey = kb.aKey.wasPressedThisFrame; dKey = kb.dKey.wasPressedThisFrame;
                left = kb.leftArrowKey.wasPressedThisFrame; right = kb.rightArrowKey.wasPressedThisFrame;
            }
            var mouse = Mouse.current;
            if (mouse != null)
            {
                mousePos = mouse.position.ReadValue();
                click = mouse.leftButton.wasPressedThisFrame;
                held = mouse.leftButton.isPressed;
                scroll = mouse.scroll.ReadValue().y;
            }
#else
            rKey = Input.GetKeyDown(KeyCode.R); gKey = Input.GetKeyDown(KeyCode.G); tKey = Input.GetKeyDown(KeyCode.T);
            qKey = Input.GetKeyDown(KeyCode.Q); eKey = Input.GetKeyDown(KeyCode.E);
            aKey = Input.GetKeyDown(KeyCode.A); dKey = Input.GetKeyDown(KeyCode.D);
            left = Input.GetKeyDown(KeyCode.LeftArrow); right = Input.GetKeyDown(KeyCode.RightArrow);
            mousePos = Input.mousePosition;
            click = Input.GetMouseButtonDown(0);
            held = Input.GetMouseButton(0);
            scroll = Input.mouseScrollDelta.y;
#endif
            // Mouse as a pointer, unless TUIO touches are (or just were) active - the table also emulates the mouse.
            bool touchActive = _pointers.Count > 0 || Time.unscaledTime - _lastTouchTime < mouseIgnoreAfterTouchSeconds;
            if (mouseClicksAsTaps && click) Tap(mousePos);
            if (!touchActive && click && !_mouseDown)
            {
                _mouseDown = true;
                _mouseLast = mousePos;
                PointerDown?.Invoke(MousePointerId, mousePos);
            }
            else if (_mouseDown && held)
            {
                if ((mousePos - _mouseLast).sqrMagnitude >= 0.25f)
                {
                    _mouseLast = mousePos;
                    PointerMoved?.Invoke(MousePointerId, mousePos);
                }
            }
            else if (_mouseDown && !held)
            {
                _mouseDown = false;
                PointerUp?.Invoke(MousePointerId, mousePos);
            }

            if (!enableSimulation) return;

            if (dKey) Simulate(leftSimulatedId, simulatedKeyStep);
            if (aKey) Simulate(leftSimulatedId, -simulatedKeyStep);
            if (right) Simulate(rightSimulatedId, simulatedKeyStep);
            if (left) Simulate(rightSimulatedId, -simulatedKeyStep);

            // Simulated ring: R places it at the mouse (it follows the mouse), R again removes it.
            if (rKey)
            {
                if (_simulated.ContainsKey(ringSimulatedId)) SimulateRemove(ringSimulatedId);
                else SimulatePlace(ringSimulatedId, mousePos);
            }
            // Simulated hand: G places it at the mouse (it follows the mouse), G again removes it.
            if (gKey)
            {
                if (_simulated.ContainsKey(handSimulatedId)) SimulateRemove(handSimulatedId);
                else SimulatePlace(handSimulatedId, mousePos);
            }
            // Simulated hint token: T places it at the mouse (it stays there), T again removes it.
            if (tKey)
            {
                if (_simulated.ContainsKey(hintSimulatedId)) SimulateRemove(hintSimulatedId);
                else SimulatePlace(hintSimulatedId, mousePos);
            }
            // Mouse wheel = turning the ring where the mouse is (zoom towards the mouse).
            if (Mathf.Abs(scroll) > 0.01f)
            {
                SimulatePlace(ringSimulatedId, mousePos);
                Simulate(ringSimulatedId, Mathf.Sign(scroll) * simulatedWheelStep);
            }
            if (_simulated.ContainsKey(ringSimulatedId)) _simulated[ringSimulatedId] = mousePos;
            if (_simulated.ContainsKey(handSimulatedId)) _simulated[handSimulatedId] = mousePos;
            if (eKey) Simulate(ringSimulatedId, simulatedRingStep);
            if (qKey) Simulate(ringSimulatedId, -simulatedRingStep);
        }
    }
}
