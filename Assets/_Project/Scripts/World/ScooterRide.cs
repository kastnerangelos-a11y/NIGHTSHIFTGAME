using NightShift.Audio;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.UI;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// The player's 50cc scooter (Blender model, BlenderSource/props/Scooter.blend). E to get on, W throttle,
    /// S brake / slow reverse, A/D steer, mouse to look around, E to get off. Arcade bicycle-model steering,
    /// both wheels follow the terrain. Where you park it is remembered for the session.
    ///
    /// Collision: the whole body (a capsule from the front wheel to the tail) is swept along every move, so nothing
    /// can be entered nose-first or tail-first; it slides along walls instead of stopping dead, and if it ever does
    /// overlap something (after turning on the spot beside a wall, or because something moved) it is pushed back
    /// out. As a last resort, holding R puts the scooter back on the nearest free piece of road; that also happens
    /// by itself if it ever loses the ground.
    /// </summary>
    public class ScooterRide : Interactable
    {
        [SerializeField] private Transform lean, steer, wheelF, wheelR;
        [SerializeField] private Light headlight;
        [SerializeField] private float wheelBase = 1.26f, wheelRadius = 0.24f, axleF = 0.66f, axleR = 0.60f;
        [Tooltip("Free spots on the roads (baked by the village builder) the scooter can be put back on.")]
        [SerializeField] private Vector3[] recoveryPoints;
        [SerializeField] private float[] recoveryYaws;

        // body capsule: centre line 0.64 m above the wheels' contact line, so kerbs and bumps pass underneath
        const float BodyR = 0.30f, BodyY = 0.64f, BodyF = 0.58f, BodyB = 0.52f, Skin = 0.05f;

        public const float MaxSpeed = 12.5f;          // 45 km/h, the Swiss limit for this class
        const float Accel = 3.6f, Brake = 8f, Coast = 1.0f, Reverse = 1.5f;

        public static ScooterRide Active { get; private set; }
        public bool Riding { get; private set; }
        public float Speed { get; private set; }
        /// <summary>Throttle is applied but the scooter has not moved for a while.</summary>
        public bool Stuck { get; private set; }
        /// <summary>How often the scooter had to be put back on the road (tests).</summary>
        public int Recoveries { get; private set; }
        /// <summary>Automated tests: overrides the throttle (-1..1) and steering (-1..1) while set.</summary>
        [System.NonSerialized] public float? AutoThrottle, AutoSteer;

        // parked position survives leaving the village (session only)
        static Vector3? parkedPos; static float parkedYaw; static string parkedScene;

        PlayerInteractor rider;
        FirstPersonController fpc;
        CharacterController cc;
        Transform camRoot;
        AudioSource engine;
        Quaternion steerBase;
        float yaw, steerAngle, lookYaw, lookPitch, vy, mountFrame, roll, pitchAngle;
        readonly RaycastHit[] hits = new RaycastHit[24];
        readonly Collider[] overlaps = new Collider[24];
        Collider[] own;
        CapsuleCollider probe;
        Vector3 stuckRef; float stuckTime, hintTime = -99f, holdR, airTime, lastGroundY;
        readonly System.Collections.Generic.List<Vector4> trail = new System.Collections.Generic.List<Vector4>();   // safe spots passed (xyz, yaw)

        public override string Prompt => "Ride scooter";
        public override bool CanInteract(PlayerInteractor interactor) => !Riding;

        void Awake()
        {
            displayName = "scooter";
            // the body shape used for push-out tests (a trigger on the Ignore Raycast layer: it blocks and receives nothing)
            var pg = new GameObject("BodyProbe");
            pg.layer = 2;
            pg.transform.SetParent(transform, false);
            probe = pg.AddComponent<CapsuleCollider>();
            probe.direction = 2; probe.radius = BodyR; probe.height = BodyF + BodyB + 2 * BodyR;
            probe.center = new Vector3(0, BodyY, (BodyF - BodyB) * 0.5f);
            probe.isTrigger = true;
            own = GetComponentsInChildren<Collider>(true);
            if (steer) steerBase = steer.localRotation;
            string scene = gameObject.scene.name;
            if (parkedPos.HasValue && parkedScene == scene)
            {
                transform.position = parkedPos.Value;
                transform.rotation = Quaternion.Euler(0, parkedYaw, 0);
            }
            yaw = transform.eulerAngles.y;
            engine = gameObject.AddComponent<AudioSource>();
            engine.clip = ProceduralAudio.Engine();
            engine.loop = true; engine.playOnAwake = false;
            engine.spatialBlend = 0.6f; engine.minDistance = 2f; engine.maxDistance = 40f;
            if (headlight) headlight.enabled = false;
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (Riding) return;
            rider = interactor;
            fpc = interactor.Controller;
            cc = fpc.GetComponent<CharacterController>();
            camRoot = interactor.Cam ? interactor.Cam.transform.parent : null;
            fpc.enabled = false;
            if (cc) cc.enabled = false;
            interactor.enabled = false;
            Riding = true; Active = this;
            Speed = 0; vy = 0; lookYaw = 0; lookPitch = 8f;
            mountFrame = Time.frameCount;
            yaw = transform.eulerAngles.y;
            stuckRef = transform.position; stuckTime = 0; Stuck = false; airTime = 0; holdR = 0; lastGroundY = transform.position.y;
            if (headlight) headlight.enabled = true;
            engine.volume = 0.5f * SFX.MasterVolume; engine.pitch = 0.8f; engine.Play();
            SFX.Play(ProceduralAudio.Keys(), transform.position, 0.5f);
            HUD.Notify("W throttle · S brake · A/D steer · E get off · hold R if stuck");
            SeatRider();
        }

        public void Dismount()
        {
            if (!Riding) return;
            Vector3 right = transform.right;
            Vector3[] tries = { -right * 0.85f, right * 0.85f, -transform.forward * 1.4f, transform.forward * 1.5f };
            Vector3 spot = transform.position + tries[0];
            foreach (var o in tries)
            {
                var p = transform.position + o;
                if (!Physics.CheckCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore) || IsOwnOverlap(p))
                { spot = p; break; }
            }
            if (Ground(spot + Vector3.up * 1.5f, out var gh)) spot.y = gh + 0.05f;
            Riding = false; Active = null;
            Speed = 0;
            fpc.enabled = true;
            fpc.Teleport(spot, transform.eulerAngles.y + lookYaw);
            rider.enabled = true;
            HUD.SetPrompt(null);
            if (headlight) headlight.enabled = false;
            engine.Stop();
            parkedPos = transform.position; parkedYaw = transform.eulerAngles.y; parkedScene = gameObject.scene.name;
            if (lean) lean.localRotation = Quaternion.identity;
            rider = null;
        }

        bool IsOwnOverlap(Vector3 p)
        {
            var cols = Physics.OverlapCapsule(p + Vector3.up * 0.45f, p + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
            foreach (var c in cols) if (!c.transform.IsChildOf(transform) && !(fpc && c.transform.IsChildOf(fpc.transform))) return false;
            return true;
        }

        void Update()
        {
            if (!Riding)
            {
                return;
            }
            float dt = Time.deltaTime;
            if (dt <= 0f) { SeatRider(); return; }

            // ---- input
            float thr = AutoThrottle ?? Input.GetAxisRaw("Vertical");
            float str = AutoSteer ?? Input.GetAxisRaw("Horizontal");
            bool inputFree = !PauseMenu.IsPaused && !DialogueUI.Blocking && !HUD.ReaderOpen;
            if (!inputFree) { thr = 0; str = 0; }

            if (thr > 0.1f) Speed += Accel * thr * (1f - Mathf.Clamp01(Speed / MaxSpeed)) * dt + (Speed < 0 ? Brake * dt : 0f);
            else if (thr < -0.1f) Speed = Speed > 0.2f ? Speed - Brake * dt : Mathf.Max(-Reverse, Speed - 1.5f * dt);
            else Speed = Mathf.MoveTowards(Speed, 0f, Coast * dt);
            Speed = Mathf.Clamp(Speed, -Reverse, MaxSpeed);

            float maxSteer = Mathf.Lerp(30f, 7f, Mathf.Abs(Speed) / MaxSpeed);
            steerAngle = Mathf.MoveTowards(steerAngle, str * maxSteer, 90f * dt);
            yaw += Speed * Mathf.Tan(steerAngle * Mathf.Deg2Rad) / wheelBase * Mathf.Rad2Deg * dt;

            // ---- move: sweep the whole body, slide along what it touches
            var fwd = Quaternion.Euler(0, yaw, 0) * Vector3.forward;
            Vector3 move = fwd * (Speed * dt);
            if (move.sqrMagnitude > 1e-10f && Sweep(transform.position, fwd, move, out float allowed, out var wallN))
            {
                Vector3 dir = move.normalized;
                Vector3 first = dir * allowed, rest = move - first;
                var flatN = new Vector3(wallN.x, 0, wallN.z);
                bool wall = flatN.sqrMagnitude > 0.04f;
                flatN.Normalize();
                float headOn = wall ? -Vector3.Dot(dir, flatN) : 1f;
                var slide = wall ? Vector3.ProjectOnPlane(rest, flatN) : Vector3.zero;
                if (headOn < 0.75f && slide.sqrMagnitude > 1e-10f)
                {
                    // glance off: keep going along the wall, lose some speed, and turn the nose away from it
                    if (Sweep(transform.position + first, fwd, slide, out float allowed2, out _)) slide = slide.normalized * allowed2;
                    move = first + slide;
                    Speed *= Mathf.Clamp01(1f - headOn * 5f * dt);
                    Vector3 along = Vector3.ProjectOnPlane(fwd, flatN);
                    if (along.sqrMagnitude > 1e-4f) yaw = Mathf.MoveTowardsAngle(yaw, Quaternion.LookRotation(along.normalized).eulerAngles.y, 60f * dt);
                }
                else
                {
                    if (Mathf.Abs(Speed) > 3f) SFX.Play(ProceduralAudio.BoxFall(), transform.position, 0.6f);
                    Speed = 0f; move = first;
                }
            }
            Vector3 pos = transform.position + move;
            bool pushed = PushOut(ref pos, yaw);       // never stay inside anything (turning on the spot, things that moved)
            if (pushed) Speed = Mathf.MoveTowards(Speed, 0f, 4f * dt);

            // ---- follow the ground under both wheels
            Vector3 pf = pos + fwd * axleF, pr = pos - fwd * axleR;
            bool hf = Ground(pf + Vector3.up * 1.2f, out float yf), hr = Ground(pr + Vector3.up * 1.2f, out float yr);
            if (hf || hr)
            {
                if (!hf) yf = yr; if (!hr) yr = yf;
                float target = (yf * axleR + yr * axleF) / (axleF + axleR);
                // forgiving suspension: over crests and small dips the wheels stay on the surface (rate-limited follow);
                // only a real drop (> 0.35 m, a wall or ledge) is a fall
                if (pos.y > target + 0.35f || vy < -0.5f) { vy -= 18f * dt; pos.y = Mathf.Max(target, pos.y + vy * dt); if (pos.y <= target + 0.01f) vy = 0f; }
                else { vy = 0; pos.y = Mathf.MoveTowards(pos.y, Mathf.Lerp(pos.y, target, 1f - Mathf.Exp(-25f * dt)), 2.5f * dt + Mathf.Abs(Speed) * 0.25f * dt); }
                pitchAngle = Mathf.Lerp(pitchAngle, -Mathf.Atan2(yf - yr, axleF + axleR) * Mathf.Rad2Deg, 1f - Mathf.Exp(-12f * dt));
            }
            else { vy -= 18f * dt; pos.y += vy * dt; }
            transform.SetPositionAndRotation(pos, Quaternion.Euler(pitchAngle, yaw, 0));

            // ---- safety net: remember good spots, notice being stuck or having lost the ground
            bool grounded = (hf || hr) && vy == 0f;
            if (grounded)
            {
                airTime = 0; lastGroundY = pos.y;
                if (!pushed && hf && hr && (trail.Count == 0 || ((Vector3)trail[trail.Count - 1] - pos).sqrMagnitude > 9f))
                {
                    trail.Add(new Vector4(pos.x, pos.y, pos.z, yaw));
                    if (trail.Count > 48) trail.RemoveAt(0);
                }
            }
            else airTime += dt;
            if (airTime > 1.5f || pos.y < lastGroundY - 25f) { Recover(); return; }
            if ((pos - stuckRef).sqrMagnitude > 0.09f) { stuckRef = pos; stuckTime = 0; Stuck = false; }
            else if (Mathf.Abs(thr) > 0.3f) stuckTime += dt;
            if (stuckTime > 1.5f)
            {
                Stuck = true;
                if (Time.unscaledTime > hintTime + 8f) { hintTime = Time.unscaledTime; HUD.Notify("Stuck? Hold R to put the scooter back on the road."); }
            }
            if (inputFree && Input.GetKey(KeyCode.R))
            {
                if (holdR >= 0f) holdR += dt;
                if (holdR > 0.8f) { holdR = -1f; Recover(); return; }      // once per press
            }
            else holdR = 0f;

            // ---- visuals: lean into turns, steer, spin wheels
            float lat = Speed * Speed * Mathf.Tan(steerAngle * Mathf.Deg2Rad) / wheelBase;  // lateral accel
            roll = Mathf.Lerp(roll, Mathf.Clamp(-Mathf.Atan(lat / 9.81f) * Mathf.Rad2Deg, -24f, 24f), 1f - Mathf.Exp(-6f * dt));
            if (lean) lean.localRotation = Quaternion.Euler(0, 0, roll);
            if (steer) steer.localRotation = steerBase * Quaternion.AngleAxis(steerAngle, Vector3.up);
            float spin = Speed / wheelRadius * Mathf.Rad2Deg * dt;
            if (wheelF) wheelF.Rotate(Vector3.right, spin, Space.Self);
            if (wheelR) wheelR.Rotate(Vector3.right, spin, Space.Self);

            // ---- sound
            float s01 = Mathf.Abs(Speed) / MaxSpeed;
            engine.pitch = Mathf.Lerp(engine.pitch, 0.8f + s01 * 1.9f + (thr > 0.1f ? 0.25f : 0f), 1f - Mathf.Exp(-5f * dt));
            engine.volume = (0.35f + s01 * 0.35f) * SFX.MasterVolume;

            // ---- look + rider
            if (inputFree)
            {
                float sens = fpc ? fpc.mouseSensitivity : 2f;
                lookYaw = Mathf.Clamp(lookYaw + Input.GetAxisRaw("Mouse X") * sens, -110f, 110f);
                lookPitch = Mathf.Clamp(lookPitch - Input.GetAxisRaw("Mouse Y") * sens, -60f, 70f);
            }
            SeatRider();
            HUD.SetPrompt(Stuck ? "Get off      hold R: back to the road" : $"Get off      {Mathf.RoundToInt(Mathf.Abs(Speed) * 3.6f)} km/h");

            if (inputFree && Input.GetKeyDown(KeyCode.E) && Time.frameCount > mountFrame + 1)
            {
                if (Mathf.Abs(Speed) > 2f) HUD.Notify("Slow down first.");
                else Dismount();
            }
        }

        void SeatRider()
        {
            if (fpc == null) return;
            // eyes ~1.55 m above the road over the seat; the controller's camera sits 1.63 m above its root
            Vector3 seat = transform.TransformPoint(new Vector3(0, 0, -0.22f));
            Vector3 lift = lean ? lean.rotation * Vector3.up : Vector3.up;
            fpc.transform.SetPositionAndRotation(new Vector3(seat.x, transform.position.y - 0.08f, seat.z) + (lift - Vector3.up) * 1.5f,
                Quaternion.Euler(0, yaw + lookYaw, 0));
            if (camRoot) camRoot.localRotation = Quaternion.Euler(lookPitch, 0, -roll * 0.5f);
        }

        bool Mine(Collider c) => c.transform.IsChildOf(transform) || (fpc && c.transform.IsChildOf(fpc.transform));

        void BodyEnds(Vector3 pos, Vector3 fwd, out Vector3 a, out Vector3 b)
        {
            Vector3 c = pos + Vector3.up * BodyY;
            a = c + fwd * BodyF; b = c - fwd * BodyB;
        }

        /// <summary>Sweeps the body along <paramref name="move"/>; returns true if something is in the way, with the distance that is free.</summary>
        bool Sweep(Vector3 pos, Vector3 fwd, Vector3 move, out float allowed, out Vector3 normal)
        {
            float len = move.magnitude; Vector3 dir = move / len;
            allowed = len; normal = Vector3.zero;
            BodyEnds(pos, fwd, out var a, out var b);
            int n = Physics.CapsuleCastNonAlloc(a, b, BodyR - Skin, dir, hits, len + 2 * Skin, ~0, QueryTriggerInteraction.Ignore);
            bool hit = false;
            for (int i = 0; i < n; i++)
            {
                if (Mine(hits[i].collider)) continue;
                if (hits[i].distance <= 0f) continue;          // already touching: PushOut deals with it
                if (hits[i].normal.y > 0.55f) continue;        // slopes and ramps are driveable
                if (Vector3.Dot(dir, hits[i].normal) > -0.02f) continue;   // moving along or away from it (sliding on a wall it already touches)
                float d = Mathf.Max(0f, hits[i].distance - Skin);
                if (d >= len) continue;                        // still ahead of this step: nothing in the way yet
                if (d < allowed || !hit) { allowed = Mathf.Min(allowed, d); normal = hits[i].normal; hit = true; }
            }
            return hit;
        }

        /// <summary>Moves <paramref name="pos"/> sideways out of anything the body overlaps. Returns true if it had to.</summary>
        bool PushOut(ref Vector3 pos, float yawDeg)
        {
            var rot = Quaternion.Euler(0, yawDeg, 0);
            bool any = false;
            for (int pass = 0; pass < 2; pass++)
            {
                BodyEnds(pos, rot * Vector3.forward, out var a, out var b);
                // (2 cm inside the swept radius: resting against a wall it slides along is contact, not overlap)
                int n = Physics.OverlapCapsuleNonAlloc(a, b, BodyR - 0.02f, overlaps, ~0, QueryTriggerInteraction.Ignore);
                Vector3 push = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    var c = overlaps[i];
                    if (Mine(c)) continue;
                    if (!Physics.ComputePenetration(probe, pos, rot, c, c.transform.position, c.transform.rotation, out var dir, out float dist)) continue;
                    if (dir.y > 0.6f) continue;                // the ground: the wheels deal with that
                    dir.y = 0f;
                    if (dir.sqrMagnitude < 1e-6f) continue;
                    push += dir.normalized * (dist + 0.01f);
                }
                if (push.sqrMagnitude < 1e-8f) break;
                pos += Vector3.ClampMagnitude(push, 0.3f);
                if (push.sqrMagnitude > 0.03f * 0.03f) any = true;      // only a real shove slows it down
            }
            return any;
        }

        bool FreeAt(ref Vector3 p, float yawDeg)
        {
            if (!Ground(p + Vector3.up * 1.5f, out float gy)) return false;
            p.y = gy;
            var f = Quaternion.Euler(0, yawDeg, 0) * Vector3.forward;
            if (!Ground(p + f * axleF + Vector3.up * 1.2f, out float yf) || !Ground(p - f * axleR + Vector3.up * 1.2f, out float yr)) return false;
            if (Mathf.Abs(yf - gy) > 0.3f || Mathf.Abs(yr - gy) > 0.3f) return false;
            BodyEnds(p, f, out var a, out var b);
            int n = Physics.OverlapCapsuleNonAlloc(a, b, BodyR + 0.08f, overlaps, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!Mine(overlaps[i])) return false;
            return true;
        }

        /// <summary>
        /// Puts the scooter back on the nearest free piece of road (or, where no road spots are baked, on the last
        /// good spot it passed). The fallback for anything the collision code cannot solve.
        /// </summary>
        public bool Recover()
        {
            Vector3 from = transform.position;
            if (trail.Count > 0 && (airTime > 1f || from.y < lastGroundY - 5f)) from = trail[trail.Count - 1];
            Vector3 spot = from; float spotYaw = yaw; bool found = false;
            if (recoveryPoints != null && recoveryPoints.Length > 0 && recoveryYaws != null && recoveryYaws.Length == recoveryPoints.Length)
            {
                var used = new System.Collections.Generic.HashSet<int>();
                for (int attempt = 0; attempt < 40 && !found; attempt++)
                {
                    int best = -1; float bd = float.MaxValue;
                    for (int i = 0; i < recoveryPoints.Length; i++)
                    {
                        if (used.Contains(i)) continue;
                        var d = recoveryPoints[i] - from; d.y *= 3f;          // prefer the road on this level
                        float m = d.sqrMagnitude;
                        if (m < bd) { bd = m; best = i; }
                    }
                    if (best < 0) break;
                    used.Add(best);
                    Vector3 p = recoveryPoints[best];
                    // face the way the scooter was facing, along the road
                    float y0 = recoveryYaws[best], y1 = y0 + 180f;
                    float ry = Mathf.Abs(Mathf.DeltaAngle(yaw, y0)) <= Mathf.Abs(Mathf.DeltaAngle(yaw, y1)) ? y0 : y1;
                    if (FreeAt(ref p, ry)) { spot = p; spotYaw = ry; found = true; }
                }
            }
            for (int i = trail.Count - 1; i >= 0 && !found; i--)
            {
                Vector3 p = trail[i];
                if ((p - transform.position).sqrMagnitude < 4f) continue;      // not the spot it is stuck at
                if (FreeAt(ref p, trail[i].w)) { spot = p; spotYaw = trail[i].w; found = true; }
            }
            if (!found) { HUD.Notify("No free spot on the road nearby."); return false; }
            yaw = spotYaw; Speed = 0; vy = 0; pitchAngle = 0; steerAngle = 0; roll = 0;
            airTime = 0; stuckTime = 0; Stuck = false; stuckRef = spot; lastGroundY = spot.y;
            transform.SetPositionAndRotation(spot, Quaternion.Euler(0, yaw, 0));
            Physics.SyncTransforms();
            Recoveries++;
            if (Riding) SeatRider();
            else { parkedPos = spot; parkedYaw = yaw; parkedScene = gameObject.scene.name; }
            SFX.Play(ProceduralAudio.Keys(), spot, 0.5f);
            HUD.Notify("Scooter put back on the road.");
            return true;
        }

        bool Ground(Vector3 from, out float y)
        {
            int n = Physics.RaycastNonAlloc(from, Vector3.down, hits, 6f, ~0, QueryTriggerInteraction.Ignore);
            y = 0; float best = float.MaxValue; bool found = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (c.transform.IsChildOf(transform) || (fpc && c.transform.IsChildOf(fpc.transform))) continue;
                if (hits[i].normal.y < 0.5f) continue;          // only things you can stand on (not lamp arms, walls, sign boards)
                if (hits[i].distance < best) { best = hits[i].distance; y = hits[i].point.y; found = true; }
            }
            return found;
        }

        void OnDestroy()
        {
            if (Riding) { parkedPos = transform.position; parkedYaw = transform.eulerAngles.y; parkedScene = gameObject.scene.name; }
            if (Active == this) Active = null;
        }
    }
}
