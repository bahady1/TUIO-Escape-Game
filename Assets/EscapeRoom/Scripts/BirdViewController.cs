using System;
using System.Collections;
using UnityEngine;

namespace EscapeRoom
{
    /// <summary>
    /// "Looking into a box": the table is the open top of the building and the players look down inside it.
    ///   - Lab + server tokens -> a joystick for your "head": turning them slides the spot you look at along the
    ///                            walls (lab = towards the east / west wall, server = towards the north / south
    ///                            wall). The head leans back a little, comes down and turns to that spot, so the
    ///                            wall and what hangs on it are seen nearly face-on. Turning past a full lean
    ///                            ("deep lean") brings the head even lower, for a flatter look at the wall.
    ///                            Lifting a token glides back.
    ///   - Ring turned         -> the camera really travels towards the thing under the ring (it is not a lens
    ///                            zoom); that thing stays under the ring and grows. Turning back travels back.
    ///   - Room mode           -> once the ring has moved the camera into one room (Room Zoom, about 1.2x
    ///                            closer), leaning happens INSIDE that room: the head is above that room and the
    ///                            joystick looks at that room's own four walls.
    /// The picture is always cropped to lie inside the opening of the building, so its outside is never shown.
    /// Puzzles can take the camera for a close-up with FlyTo() and give it back with FlyBack().
    /// </summary>
    public class BirdViewController : MonoBehaviour
    {
        public static BirdViewController Instance { get; private set; }

        public Camera viewCamera;

        [Header("Tokens (overridden by StreamingAssets/tokens.json)")]
        public int labTokenId = 3;
        public int serverTokenId = 13;
        public int ringTokenId = 1;

        [Header("The box (world metres; set by the builder)")]
        [Tooltip("Outer edges of the building on the floor plan (x, z). The rim of the box.")]
        public Vector2 boxMin = new(-6.2f, -3.2f);
        public Vector2 boxMax = new(6.2f, 3.2f);
        [Tooltip("Height of the rim (top of the walls).")]
        public float boxTop = 3.2f;
        [Tooltip("Inside faces of the outer walls - the camera never goes past them once it is inside the box.")]
        public Vector2 innerMin = new(-5.8f, -2.8f);
        public Vector2 innerMax = new(5.8f, 2.8f);
        [Tooltip("Inside of each room on the floor plan (x, z, width, depth). Used for room mode.")]
        public Rect[] rooms =
        {
            new Rect(-5.8f, -2.8f, 5.6f, 5.6f),   // Main Lab
            new Rect(0.2f, -2.8f, 5.6f, 5.6f),    // Server Room
        };

        [Header("Looking around (lab = left / right, server = up / down)")]
        [Tooltip("Token turning (degrees) to lean from the middle to a full lean. Bigger = calmer.")]
        public float degreesForFullLean = 220f;
        [Tooltip("How far the tokens can be turned, in full leans. Past 1 is a 'deep lean': the head comes even lower for a flatter look at the wall.")]
        [Range(1f, 2.5f)] public float leanLimit = 1.8f;
        [Tooltip("How far the head moves to a side, as a share of the half box (or room) width. Small = the head stays near the middle and turns.")]
        [Range(0f, 1.5f)] public float maxLean = 0.35f;
        [Tooltip("How much the camera turns to face the wall at full lean (0 = keeps looking straight down, 1 = looks right at the wall).")]
        [Range(0f, 1f)] public float turnToWall = 1f;
        [Tooltip("Height on the wall (metres) the camera aims at when leaning.")]
        public float wallAimHeight = 1.0f;
        [Tooltip("At full lean the head comes down to this share of its normal height (leaning over the box).")]
        [Range(0.1f, 1f)] public float leanHeight = 0.55f;
        [Tooltip("At the deepest lean (Lean Limit) the head comes down to this share of its normal height.")]
        [Range(0.05f, 1f)] public float deepLeanHeight = 0.25f;
        [Tooltip("At full lean, how far the picture may move away from the spot it aims at (0 = spot in the middle, closer view; 1 = more of the room).")]
        [Range(0f, 1f)] public float wallFocus = 0.6f;
        [Tooltip("When a lean token is lifted off the table, the view glides back to looking straight down.")]
        public bool returnWhenLifted = true;
        [Tooltip("Seconds the glide back takes (roughly).")]
        public float returnSeconds = 1.2f;
        [Tooltip("How high above the rim the eye is in the overview. Higher = flatter, less stretched picture; smaller = wide-angle look.")]
        public float eyeDistance = 9f;
        public bool invertX;
        public bool invertY;

        [Header("Room mode")]
        [Tooltip("From this ring level on (0..1), leaning happens inside the room the camera moved into. 0.2 = about 1.2x closer.")]
        [Range(0.05f, 1f)] public float roomZoom = 0.2f;
        [Tooltip("In room mode, how high above the rim the eye is over the middle of the room.")]
        public float roomEyeDistance = 5f;
        [Tooltip("In room mode, the widest the picture may be (vertical field of view, degrees). Smaller = less wide-angle.")]
        [Range(20f, 80f)] public float roomMaxFov = 46f;

        [Header("Moving in (ring)")]
        [Tooltip("Ring turning from the overview to the closest position (degrees).")]
        public float degreesForFullZoom = 240f;
        public bool invertZoom;
        [Tooltip("Fully moved in, this share of the distance to the thing under the ring is left (0.14 = 86 % of the way).")]
        [Range(0.02f, 1f)] public float closestShare = 0.14f;
        [Tooltip("The camera never comes closer than this (metres) to the thing under the ring.")]
        public float closestDistance = 0.9f;

        [Header("Feel")]
        public float smoothing = 0.22f;
        [Tooltip("Field of view used in close-ups (switchbox).")]
        public float fieldOfView = 50f;
        public float nearClip = 0.05f;
        public float farClip = 80f;

        /// <summary>When true the tokens do not move the camera.</summary>
        [NonSerialized] public bool inputLocked;

        public bool IsFlying { get; private set; }
        public bool InCloseUp { get; private set; }
        /// <summary>0 = overview, 1 = as close as it gets.</summary>
        public float Zoom01 => _zoom;
        /// <summary>Head lean on each axis (x = left/right, y = up/down on the table); 1 = full lean, up to Lean Limit.</summary>
        public Vector2 Lean => _lean;
        /// <summary>Index into 'rooms' of the room the view is in, or -1 for the whole building.</summary>
        public int ActiveRoom => _room;
        /// <summary>Height of the eye right now.</summary>
        public float Height => viewCamera != null ? viewCamera.transform.position.y : 0f;

        // Targets (set by the tokens). The camera glides towards the pose they give.
        // _offset = how far the ring has moved the camera from the lean position (world metres).
        Vector2 _lean;
        float _zoom;
        Vector3 _offset;
        int _room = -1;

        TangibleInput _input;
        bool _labSeen, _serverSeen;
        Coroutine _fly;

        void Awake()
        {
            Instance = this;
            if (viewCamera == null) viewCamera = GetComponentInChildren<Camera>();
            if (viewCamera != null) viewCamera.fieldOfView = fieldOfView;
            ResetView();
            Snap();
        }

        void Start()
        {
            _input = TangibleInput.Instance != null ? TangibleInput.Instance : FindAnyObjectByType<TangibleInput>();
            if (_input != null) _input.Rotated += OnRotated;
        }

        void OnDestroy()
        {
            if (_input != null) _input.Rotated -= OnRotated;
            if (Instance == this) Instance = null;
        }

        // ------------------------------------------------------------------ token input

        void OnRotated(int id, float delta)
        {
            if (inputLocked || IsFlying || InCloseUp) return;
            if (GameHUD.Instance != null && !GameHUD.Instance.ControlsEnabled) return;

            float lean = delta / Mathf.Max(1f, degreesForFullLean);
            float limit = Mathf.Max(1f, leanLimit);
            if (id == labTokenId) _lean.x = Mathf.Clamp(_lean.x + (invertX ? -lean : lean), -limit, limit);
            else if (id == serverTokenId) _lean.y = Mathf.Clamp(_lean.y + (invertY ? -lean : lean), -limit, limit);
            else if (id == ringTokenId) ZoomBy((invertZoom ? -delta : delta) / Mathf.Max(1f, degreesForFullZoom));
        }

        /// <summary>Moves in (+) or out (-). Moving in, the camera travels in a straight line towards the thing
        /// under the ring, so that thing stays exactly under the ring and grows. Moving out, it travels back.
        /// Crossing Room Zoom switches room mode on (the room of that thing) or off.</summary>
        public void ZoomBy(float amount)
        {
            float newZoom = Mathf.Clamp01(_zoom + amount);
            if (Mathf.Approximately(newZoom, _zoom)) return;

            BasePose(_lean, _room, out var baseEye, out _, out _);
            Vector3 eye = baseEye + _offset;

            if (newZoom < _zoom)
            {
                // Back out along the way the camera came in; at 0 it is back at the lean position.
                Vector3 newEye = baseEye + _offset * (_zoom > 1e-4f ? newZoom / _zoom : 0f);
                if (_room >= 0 && newZoom < roomZoom) _room = -1;   // out of the room: the whole building again
                _zoom = newZoom;
                if (_zoom <= 1e-4f) { _offset = Vector3.zero; return; }
                BasePose(_lean, _room, out var b, out _, out _);
                _offset = newEye - b;
                return;
            }

            Vector3 target = eye;
            if (viewCamera != null)
            {
                // What the ring points at: the real thing under it (wall, rack, table...), else the floor.
                // Without a ring on the table (or outside the picture) the camera moves towards the middle of the picture.
                Vector2 screen = viewCamera.pixelRect.center;
                if (_input != null && _input.TryGetScreenPosition(ringTokenId, out var ring) && viewCamera.pixelRect.Contains(ring))
                    screen = ring;
                if (SpotUnder(screen, out var spot))
                {
                    // Shrink the distance to that spot: the camera moves along the line from the spot through itself.
                    float gBefore = Mathf.Lerp(1f, closestShare, _zoom), gAfter = Mathf.Lerp(1f, closestShare, newZoom);
                    Vector3 toEye = eye - spot;
                    float dist = toEye.magnitude;
                    float newDist = Mathf.Max(Mathf.Min(closestDistance, dist), dist * gAfter / Mathf.Max(1e-4f, gBefore));
                    target = spot + toEye.normalized * newDist;

                    // Moved far enough into one room: from now on the tokens look around inside that room.
                    // The camera stays where it is (the thing under the ring stays under it); only leaning changes.
                    if (_room < 0 && newZoom >= roomZoom) _room = RoomAt(spot);
                }
            }
            _zoom = newZoom;
            BasePose(_lean, _room, out var nb, out _, out _);
            _offset = target - nb;
        }

        int RoomAt(Vector3 p)
        {
            if (rooms == null) return -1;
            for (int i = 0; i < rooms.Length; i++)
            {
                var r = rooms[i];
                if (p.x >= r.xMin - 0.25f && p.x <= r.xMax + 0.25f && p.z >= r.yMin - 0.25f && p.z <= r.yMax + 0.25f) return i;
            }
            return -1;
        }

        /// <summary>The point of the room under a screen position (kept inside the rooms).</summary>
        bool SpotUnder(Vector2 screen, out Vector3 spot)
        {
            spot = default;
            Vector3 p;
            var ray = viewCamera.ScreenPointToRay(screen);
            if (Physics.Raycast(ray, out var hit, farClip, viewCamera.cullingMask, QueryTriggerInteraction.Ignore)) p = hit.point;
            else if (!ScreenToFloor(screen, out p, 0f)) return false;
            spot = new Vector3(Mathf.Clamp(p.x, innerMin.x, innerMax.x), Mathf.Clamp(p.y, 0f, boxTop), Mathf.Clamp(p.z, innerMin.y, innerMax.y));
            return true;
        }

        // ------------------------------------------------------------------ the view

        float Aspect => viewCamera != null && viewCamera.pixelHeight > 0 ? (float)viewCamera.pixelWidth / viewCamera.pixelHeight : 16f / 9f;

        /// <summary>The lean pose (no ring movement) for the whole building (room = -1) or one room.
        /// The head moves a little to the side, comes down and turns towards a spot on the walls, so the walls
        /// are seen nearly face-on (no smeared, stretched look). The picture is the biggest screen-shaped
        /// rectangle that lies inside the opening of the building, so its outside is never shown.</summary>
        void BasePose(Vector2 lean, int room, out Vector3 eye, out Quaternion rotation, out Matrix4x4 projection)
        {
            // The building opening (what may be looked through) is always the whole building.
            Vector2 bHalf = (boxMax - boxMin) * 0.5f, bCenter = (boxMin + boxMax) * 0.5f;

            // The part the head leans over and whose walls it looks at: the building or one room.
            Vector2 center, half, inMin, inMax;
            float dist, maxHalf;
            if (room >= 0 && rooms != null && room < rooms.Length)
            {
                var r = rooms[room];
                center = r.center; half = r.size * 0.5f; inMin = r.min; inMax = r.max;
                dist = roomEyeDistance;
                maxHalf = Mathf.Tan(roomMaxFov * 0.5f * Mathf.Deg2Rad);
            }
            else
            {
                center = bCenter; half = bHalf; inMin = innerMin; inMax = innerMax;
                dist = eyeDistance;
                maxHalf = 3f;
            }

            float m = Mathf.Max(Mathf.Abs(lean.x), Mathf.Abs(lean.y));   // 0..leanLimit
            float m1 = Mathf.Min(1f, m);
            float deep = leanLimit > 1f ? Mathf.Clamp01((m - 1f) / (leanLimit - 1f)) : 0f;
            float share = m <= 1f ? Mathf.Lerp(1f, leanHeight, m1) : Mathf.Lerp(leanHeight, deepLeanHeight, deep);
            float d = Mathf.Max(0.3f, dist * share);

            eye = new Vector3(center.x + Mathf.Clamp(lean.x, -1f, 1f) * maxLean * half.x, boxTop + d,
                              center.y + Mathf.Clamp(lean.y, -1f, 1f) * maxLean * half.y);

            // Turn towards a spot on the walls. The two tokens work like a joystick: together they slide that
            // spot along the walls (green = towards the east / west wall, blue = towards the north / south wall),
            // so every wall and every corner can be looked at.
            Vector3 down = Vector3.down, look = down;
            if (m > 1e-3f && turnToWall > 0f)
            {
                Vector2 q = -lean / m;   // the spot on the "square" of walls, -1..1 on each axis
                float tx = center.x + (q.x > 0f ? q.x * (inMax.x - center.x) : q.x * (center.x - inMin.x));
                float tz = center.y + (q.y > 0f ? q.y * (inMax.y - center.y) : q.y * (center.y - inMin.y));
                Vector3 wall = new Vector3(tx, Mathf.Min(wallAimHeight, boxTop - 0.05f), tz) - eye;
                if (wall.y < -1e-3f)
                {
                    // As far as wanted, but the view line must still pass through the opening.
                    float lo = 0f, hi = m1 * turnToWall;
                    for (int i = 0; i < 18; i++)
                    {
                        float mid = (lo + hi) * 0.5f;
                        if (ThroughOpening(Vector3.Slerp(down, wall.normalized, mid), eye, boxTop, bCenter, bHalf)) lo = mid; else hi = mid;
                    }
                    look = Vector3.Slerp(down, wall.normalized, lo);
                }
            }
            rotation = Quaternion.LookRotation(look, Vector3.forward);   // north stays at the top of the table

            // The opening (building rim) as four planes through the eye, in camera space.
            var inv = Quaternion.Inverse(rotation);
            Vector3 c00 = inv * (new Vector3(bCenter.x - bHalf.x, boxTop, bCenter.y - bHalf.y) - eye);
            Vector3 c10 = inv * (new Vector3(bCenter.x + bHalf.x, boxTop, bCenter.y - bHalf.y) - eye);
            Vector3 c11 = inv * (new Vector3(bCenter.x + bHalf.x, boxTop, bCenter.y + bHalf.y) - eye);
            Vector3 c01 = inv * (new Vector3(bCenter.x - bHalf.x, boxTop, bCenter.y + bHalf.y) - eye);
            FitRect(new[] { Vector3.Cross(c00, c10), Vector3.Cross(c10, c11), Vector3.Cross(c11, c01), Vector3.Cross(c01, c00) },
                    Aspect, wallFocus * m1, maxHalf, out float cx, out float cy, out float sy);

            float k = nearClip;
            float sx = sy * Aspect;
            projection = Matrix4x4.Frustum((cx - sx) * k, (cx + sx) * k, (cy - sy) * k, (cy + sy) * k, nearClip, farClip);
        }

        /// <summary>The full pose: the lean pose plus where the ring moved the camera. Inside the box the camera
        /// stays between the walls (of its room, in room mode) and above the floor.</summary>
        void TargetPose(out Vector3 eye, out Quaternion rotation, out Matrix4x4 projection)
        {
            BasePose(_lean, _room, out eye, out rotation, out projection);
            eye += _offset;
            eye.y = Mathf.Max(0.4f, eye.y);
            if (eye.y < boxTop + 0.3f)
            {
                Vector2 lo = innerMin, hi = innerMax;
                if (_room >= 0 && rooms != null && _room < rooms.Length) { lo = rooms[_room].min; hi = rooms[_room].max; }
                eye.x = Mathf.Clamp(eye.x, lo.x + 0.15f, hi.x - 0.15f);
                eye.z = Mathf.Clamp(eye.z, lo.y + 0.15f, hi.y - 0.15f);
            }
        }

        /// <summary>Does a view line from the eye cross the opening (well inside its edges)?</summary>
        static bool ThroughOpening(Vector3 look, Vector3 eye, float plane, Vector2 center, Vector2 half)
        {
            if (look.y > -1e-4f) return false;
            float t = (plane - eye.y) / look.y;
            if (t <= 0f) return false;
            Vector3 p = eye + look * t;
            return Mathf.Abs(p.x - center.x) <= 0.9f * half.x && Mathf.Abs(p.z - center.y) <= 0.9f * half.y;
        }

        /// <summary>Biggest rectangle (half height sy, half width sy*aspect, centre cx, cy - in view-slope units)
        /// inside the region n·(x, y, 1) >= 0 of all edge planes, whose centre is at most 'keep' of its half size
        /// away from the view line (keep = 0: centred on it), and whose half height is at most maxHalf.
        /// Small linear program, solved by trying every corner (three constraints tight) and keeping the best one
        /// that breaks no constraint.</summary>
        static void FitRect(Vector3[] edges, float aspect, float keep, float maxHalf, out float cx, out float cy, out float sy)
        {
            // Constraint rows: a*cx + b*cy + c*sy <= e
            var rows = new System.Collections.Generic.List<Vector4>();
            foreach (var e in edges)
            {
                var n = e.z < 0f ? -e : e;   // the view line (0, 0, 1) goes through the opening, so it is inside
                rows.Add(new Vector4(-n.x, -n.y, Mathf.Abs(n.x) * aspect + Mathf.Abs(n.y), n.z));
            }
            rows.Add(new Vector4(0f, 0f, 1f, maxHalf));
            // Keep the view line (what the camera turned to) inside the picture.
            rows.Add(new Vector4(1f, 0f, -keep * aspect, 0f));
            rows.Add(new Vector4(-1f, 0f, -keep * aspect, 0f));
            rows.Add(new Vector4(0f, 1f, -keep, 0f));
            rows.Add(new Vector4(0f, -1f, -keep, 0f));

            cx = 0f; cy = 0f; sy = 0f;
            float best = -1f;
            for (int i = 0; i < rows.Count; i++)
            for (int j = i + 1; j < rows.Count; j++)
            for (int m = j + 1; m < rows.Count; m++)
            {
                if (!Solve3(rows[i], rows[j], rows[m], out var p)) continue;
                // Bigger wins; nearly the same size -> the one closer to the view line (no jumping picture).
                bool same = Mathf.Abs(p.z - best) <= 1e-4f * (1f + best);
                if (p.z < best - 1e-4f * (1f + best)) continue;
                if (same && Mathf.Abs(p.x) + Mathf.Abs(p.y) >= Mathf.Abs(cx) + Mathf.Abs(cy)) continue;
                bool ok = true;
                foreach (var r in rows)
                    if (r.x * p.x + r.y * p.y + r.z * p.z > r.w + 1e-4f * (1f + Mathf.Abs(r.w))) { ok = false; break; }
                if (!ok) continue;
                best = p.z; cx = p.x; cy = p.y; sy = p.z;
            }
            if (best <= 0f) { cx = 0f; cy = 0f; sy = 0.3f; }   // should not happen; a safe narrow view
        }

        static bool Solve3(Vector4 a, Vector4 b, Vector4 c, out Vector3 x)
        {
            float det = a.x * (b.y * c.z - b.z * c.y) - a.y * (b.x * c.z - b.z * c.x) + a.z * (b.x * c.y - b.y * c.x);
            x = default;
            if (Mathf.Abs(det) < 1e-7f) return false;
            float dx = a.w * (b.y * c.z - b.z * c.y) - a.y * (b.w * c.z - b.z * c.w) + a.z * (b.w * c.y - b.y * c.w);
            float dy = a.x * (b.w * c.z - b.z * c.w) - a.w * (b.x * c.z - b.z * c.x) + a.z * (b.x * c.w - b.w * c.x);
            float dz = a.x * (b.y * c.w - b.w * c.y) - a.y * (b.x * c.w - b.w * c.x) + a.w * (b.x * c.y - b.y * c.x);
            x = new Vector3(dx / det, dy / det, dz / det);
            return true;
        }

        void LateUpdate()
        {
            if (IsFlying || InCloseUp || viewCamera == null) return;
            if (returnWhenLifted && _input != null && !inputLocked)
            {
                // A lean token that was on the table and has been lifted: glide back to looking straight down.
                // (Keyboard testing never "places" these tokens, so A/D and the arrows keep their lean.)
                float r = 1f - Mathf.Exp(-Time.deltaTime * 3f / Mathf.Max(0.05f, returnSeconds));
                if (_input.IsPresent(labTokenId)) _labSeen = true;
                else if (_labSeen) { _lean.x = Mathf.Lerp(_lean.x, 0f, r); if (Mathf.Abs(_lean.x) < 0.01f) { _lean.x = 0f; _labSeen = false; } }
                if (_input.IsPresent(serverTokenId)) _serverSeen = true;
                else if (_serverSeen) { _lean.y = Mathf.Lerp(_lean.y, 0f, r); if (Mathf.Abs(_lean.y) < 0.01f) { _lean.y = 0f; _serverSeen = false; } }
            }

            // The camera glides towards the pose of the targets - also across a switch into / out of a room.
            TargetPose(out var eye, out var rot, out var proj);
            float k = 1f - Mathf.Exp(-Time.deltaTime / Mathf.Max(0.01f, smoothing));
            var t = viewCamera.transform;
            t.SetPositionAndRotation(Vector3.Lerp(t.position, eye, k), Quaternion.Slerp(t.rotation, rot, k));
            viewCamera.projectionMatrix = LerpMatrix(viewCamera.projectionMatrix, proj, k);
        }

        void Snap()
        {
            if (viewCamera == null) return;
            TargetPose(out var eye, out var rot, out var proj);
            viewCamera.transform.SetPositionAndRotation(eye, rot);
            viewCamera.projectionMatrix = proj;
        }

        /// <summary>Floor point (y = floorY) under a screen position with the current camera.</summary>
        public bool ScreenToFloor(Vector2 screen, out Vector3 point, float floorY = 0f)
        {
            point = default;
            if (viewCamera == null) return false;
            var ray = viewCamera.ScreenPointToRay(screen);
            if (Mathf.Abs(ray.direction.y) < 1e-4f) return false;
            float d = (floorY - ray.origin.y) / ray.direction.y;
            if (d <= 0f) return false;
            point = ray.origin + ray.direction * d;
            return true;
        }

        /// <summary>Glides back to the overview: head in the middle, camera out of the box.</summary>
        public void ResetView()
        {
            _lean = Vector2.zero;
            _zoom = 0f;
            _offset = Vector3.zero;
            _room = -1;
        }

        /// <summary>Puts the camera straight into the overview (used by the editor builder).</summary>
        public void SnapToOverview()
        {
            ResetView();
            Snap();
        }

        /// <summary>Moves the camera towards a floor spot (x, z) by a zoom level - for resets and tests.</summary>
        public void JumpTo(Vector2 focus, float zoom01, bool instant = false)
        {
            _zoom = Mathf.Clamp01(zoom01);
            var spot = new Vector3(focus.x, 0f, focus.y);
            _room = _zoom >= roomZoom ? RoomAt(spot) : -1;
            BasePose(_lean, -1, out var startEye, out _, out _);
            Vector3 toEye = startEye - spot;
            float dist = Mathf.Max(closestDistance, toEye.magnitude * Mathf.Lerp(1f, closestShare, _zoom));
            BasePose(_lean, _room, out var baseEye, out _, out _);
            _offset = spot + toEye.normalized * dist - baseEye;
            if (instant) Snap();
        }

        // ------------------------------------------------------------------ close-ups

        /// <summary>Animates the camera to a close-up pose and keeps it there until FlyBack().</summary>
        public void FlyTo(Vector3 position, Quaternion rotation, float seconds = 1.4f, Action done = null)
        {
            if (_fly != null) StopCoroutine(_fly);
            var proj = Matrix4x4.Perspective(fieldOfView, Aspect, nearClip, farClip);
            _fly = StartCoroutine(Fly(position, rotation, proj, seconds, true, done));
        }

        /// <summary>Animates the camera back into the box view it left.</summary>
        public void FlyBack(float seconds = 1.2f, Action done = null)
        {
            if (_fly != null) StopCoroutine(_fly);
            TargetPose(out var eye, out var rot, out var proj);
            _fly = StartCoroutine(Fly(eye, rot, proj, seconds, false, done));
        }

        IEnumerator Fly(Vector3 toPos, Quaternion toRot, Matrix4x4 toProj, float seconds, bool intoCloseUp, Action done)
        {
            IsFlying = true;
            InCloseUp = false;
            var t0 = viewCamera.transform;
            Vector3 fromPos = t0.position; Quaternion fromRot = t0.rotation;
            Matrix4x4 fromProj = viewCamera.projectionMatrix;
            for (float t = 0f; t < 1f; t += Time.deltaTime / Mathf.Max(0.05f, seconds))
            {
                float s = Mathf.SmoothStep(0f, 1f, t);
                viewCamera.transform.SetPositionAndRotation(Vector3.Lerp(fromPos, toPos, s), Quaternion.Slerp(fromRot, toRot, s));
                viewCamera.projectionMatrix = LerpMatrix(fromProj, toProj, s);
                yield return null;
            }
            viewCamera.transform.SetPositionAndRotation(toPos, toRot);
            viewCamera.projectionMatrix = toProj;
            IsFlying = false;
            InCloseUp = intoCloseUp;
            _fly = null;
            done?.Invoke();
        }

        static Matrix4x4 LerpMatrix(Matrix4x4 a, Matrix4x4 b, float t)
        {
            var m = new Matrix4x4();
            for (int i = 0; i < 16; i++) m[i] = Mathf.Lerp(a[i], b[i], t);
            return m;
        }
    }
}
