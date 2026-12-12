using NightShift.Audio;
using UnityEngine;

namespace NightShift.Player
{
    /// <summary>
    /// Grounded first-person controller: walk / run / crouch, stamina, subtle head bob, footsteps.
    /// Uses the legacy Input Manager axes (Horizontal, Vertical, Mouse X, Mouse Y) so it works in any new project.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class FirstPersonController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraRoot;   // pivot for pitch + bob
        [SerializeField] private Camera playerCamera;

        [Header("Look")]
        public float mouseSensitivity = 2f;
        [SerializeField] private float pitchLimit = 85f;
        [SerializeField] private float lookSmoothing = 18f;

        [Header("Movement")]
        [SerializeField] private float walkSpeed = 2.2f;
        [SerializeField] private float runSpeed = 4.2f;
        [SerializeField] private float crouchSpeed = 1.2f;
        [SerializeField] private float acceleration = 10f;
        [SerializeField] private float gravity = -18f;

        [Header("Crouch")]
        [SerializeField] private float standHeight = 1.75f;
        [SerializeField] private float crouchHeight = 1.05f;
        [SerializeField] private float crouchTransitionSpeed = 7f;

        [Header("Stamina")]
        [SerializeField] private float maxStamina = 5f;       // seconds of sprint
        [SerializeField] private float staminaRegen = 0.8f;   // per second
        [SerializeField] private float staminaRegenDelay = 1.2f;

        [Header("Head bob")]
        [SerializeField] private float bobFrequencyWalk = 1.8f;
        [SerializeField] private float bobAmplitude = 0.035f;

        [Header("Footsteps")]
        [SerializeField] private AudioClip[] footstepClips;
        [SerializeField] private float stepDistance = 0.75f;
        [SerializeField] private float footstepVolume = 0.35f;

        public float Stamina01 => stamina / maxStamina;
        public bool IsCrouching { get; private set; }
        public bool IsRunning { get; private set; }
        public float CurrentSpeed => new Vector3(velocity.x, 0, velocity.z).magnitude;

        /// <summary>When false, movement and look are frozen (menus, reading notes, sleeping).</summary>
        public bool InputEnabled { get; private set; } = true;

        /// <summary>Mouse look frozen while you can still walk (phone in hand).</summary>
        public bool LookLocked { get; private set; }
        /// <summary>Developer test runs drive the camera themselves: a mouse moved over the window must not turn it.</summary>
        public static bool AutomatedRun;

        /// <summary>Scales walking speed (horror: the walk home that takes too long).</summary>
        public float SpeedMultiplier = 1f;
        /// <summary>Lowers the camera (sitting in the armchair, on the scooter). 0 = standing.</summary>
        [System.NonSerialized] public float SeatedOffset;
        /// <summary>World-space walk direction set by the automated walk test (null = normal input).</summary>
        [System.NonSerialized] public Vector3? ScriptedWish;

        public void SetLookLocked(bool locked)
        {
            LookLocked = locked;
            if (!InputEnabled) return;
            Cursor.lockState = locked ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = locked;
        }

        private CharacterController controller;
        private AudioSource footstepSource;
        private Vector3 velocity;
        private float yaw, pitch, targetYaw, targetPitch;
        private float stamina;
        private float lastSprintTime;
        private bool exhausted;
        private float bobTimer, stepAccumulator;
        private float camBaseY;

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            if (playerCamera == null) playerCamera = GetComponentInChildren<Camera>();
            if (cameraRoot == null && playerCamera != null) cameraRoot = playerCamera.transform.parent;

            footstepSource = gameObject.AddComponent<AudioSource>();
            footstepSource.playOnAwake = false;
            footstepSource.spatialBlend = 0f;

            if (footstepClips == null || footstepClips.Length == 0)
                footstepClips = new[] { ProceduralAudio.Footstep(0), ProceduralAudio.Footstep(1), ProceduralAudio.Footstep(2), ProceduralAudio.Footstep(3) };

            stamina = maxStamina;
            yaw = targetYaw = transform.eulerAngles.y;
            controller.height = standHeight;
            controller.center = Vector3.up * standHeight * 0.5f;
            camBaseY = standHeight - 0.12f;

            mouseSensitivity = PlayerPrefs.GetFloat("settings.mouseSensitivity", mouseSensitivity);
            if (GetComponent<PlayerBody>() == null) gameObject.AddComponent<PlayerBody>();   // the visible first-person body
        }

        private void Start() => SetInputEnabled(true);

        public void SetInputEnabled(bool enabled)
        {
            InputEnabled = enabled;
            bool free = !enabled || LookLocked;
            Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = free;
        }

        /// <summary>Used by sleep/teleport so the controller doesn't fight the move.</summary>
        public void Teleport(Vector3 position, float newYaw)
        {
            controller.enabled = false;
            transform.position = position;
            yaw = targetYaw = newYaw;
            transform.rotation = Quaternion.Euler(0, yaw, 0);
            velocity = Vector3.zero;
            controller.enabled = true;
        }

        /// <summary>Turns the view (smoothly) toward a world point: conversations, scripted moments.</summary>
        public void FaceTowards(Vector3 worldPoint)
        {
            var eye = cameraRoot != null ? cameraRoot.position : transform.position + Vector3.up * 1.6f;
            var d = worldPoint - eye;
            if (d.sqrMagnitude < 0.01f) return;
            float y = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            targetYaw = yaw + Mathf.DeltaAngle(yaw, y);
            targetPitch = Mathf.Clamp(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg, -pitchLimit, pitchLimit);
        }

        private void Update()
        {
            HandleLook();
            HandleMovement();
            HandleCrouch();
            HandleBobAndFootsteps();
        }

        private void HandleLook()
        {
            if (InputEnabled && !LookLocked && !AutomatedRun)
            {
                targetYaw += Input.GetAxisRaw("Mouse X") * mouseSensitivity;
                targetPitch -= Input.GetAxisRaw("Mouse Y") * mouseSensitivity;
                targetPitch = Mathf.Clamp(targetPitch, -pitchLimit, pitchLimit);
            }
            float k = 1f - Mathf.Exp(-lookSmoothing * Time.deltaTime);
            yaw = Mathf.Lerp(yaw, targetYaw, k);
            pitch = Mathf.Lerp(pitch, targetPitch, k);
            transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            if (cameraRoot != null) cameraRoot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
        }

        private void HandleMovement()
        {
            Vector2 input = Vector2.zero;
            bool wantRun = false;
            if (InputEnabled)
            {
                input = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
                if (input.sqrMagnitude > 1f) input.Normalize();
                wantRun = Input.GetKey(KeyCode.LeftShift) && input.y > 0.1f && !IsCrouching;
            }

            // Stamina: once fully drained you must recover to 30% before sprinting again.
            if (exhausted && stamina > maxStamina * 0.3f) exhausted = false;
            IsRunning = wantRun && !exhausted && stamina > 0f;
            if (IsRunning)
            {
                stamina -= Time.deltaTime;
                lastSprintTime = Time.time;
                if (stamina <= 0f) { stamina = 0f; exhausted = true; }
            }
            else if (Time.time - lastSprintTime > staminaRegenDelay)
            {
                stamina = Mathf.Min(maxStamina, stamina + staminaRegen * Time.deltaTime);
            }

            float speed = (IsCrouching ? crouchSpeed : IsRunning ? runSpeed : walkSpeed) * SpeedMultiplier;
            if (LookLocked) speed = Mathf.Min(speed, walkSpeed * 0.75f);   // walking while reading the phone
            Vector3 wish = (transform.right * input.x + transform.forward * input.y) * speed;
            if (ScriptedWish.HasValue) wish = ScriptedWish.Value * walkSpeed;   // automated walk tests: real movement + collisions
            Vector3 horizontal = new Vector3(velocity.x, 0, velocity.z);
            horizontal = Vector3.MoveTowards(horizontal, wish, acceleration * Time.deltaTime);

            if (controller.isGrounded && velocity.y < 0f) velocity.y = -2f;
            velocity.y += gravity * Time.deltaTime;
            velocity = new Vector3(horizontal.x, velocity.y, horizontal.z);
            controller.Move(velocity * Time.deltaTime);
        }

        private void HandleCrouch()
        {
            bool wantCrouch = InputEnabled && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.C));
            // Don't stand up into a ceiling.
            if (!wantCrouch && IsCrouching)
            {
                float r = controller.radius * 0.9f;
                Vector3 bottom = transform.position + Vector3.up * (crouchHeight - r);
                if (Physics.SphereCast(bottom, r, Vector3.up, out _, standHeight - crouchHeight + 0.05f, ~0, QueryTriggerInteraction.Ignore))
                    wantCrouch = true;
            }
            IsCrouching = wantCrouch;

            float targetH = IsCrouching ? crouchHeight : standHeight;
            float h = Mathf.Lerp(controller.height, targetH, crouchTransitionSpeed * Time.deltaTime);
            controller.height = h;
            controller.center = Vector3.up * h * 0.5f;
            camBaseY = h - 0.12f;
        }

        private void HandleBobAndFootsteps()
        {
            if (cameraRoot == null) return;
            float planar = CurrentSpeed;
            bool moving = controller.isGrounded && planar > 0.3f;

            float freq = bobFrequencyWalk * (IsRunning ? 1.45f : IsCrouching ? 0.7f : 1f);
            float amp = bobAmplitude * (IsRunning ? 1.6f : IsCrouching ? 0.6f : 1f);
            if (NightShift.Core.GameSettings.ReducedMotion) amp *= 0.2f;
            Vector3 target = new Vector3(0f, camBaseY - SeatedOffset, 0f);
            if (moving)
            {
                bobTimer += Time.deltaTime * freq * Mathf.PI * 2f;
                target.y += Mathf.Sin(bobTimer) * amp;
                target.x += Mathf.Cos(bobTimer * 0.5f) * amp * 0.5f;

                stepAccumulator += planar * Time.deltaTime;
                if (stepAccumulator >= stepDistance * (IsRunning ? 1.3f : 1f)) { stepAccumulator = 0f; PlayFootstep(); }
            }
            cameraRoot.localPosition = Vector3.Lerp(cameraRoot.localPosition, target, 10f * Time.deltaTime);
        }

        private readonly AudioClip[][] groundClips = new AudioClip[5][];

        /// <summary>What the player is walking on: grass (terrain), asphalt or gravel (the road surface's material),
        /// the shop's tiles, or a floor indoors.</summary>
        private ProceduralAudio.Ground GroundUnder()
        {
            if (Soundscape.Instance == null) return ProceduralAudio.Ground.Indoor;             // the flat
            if (Shift.ShopZone.Instance && Shift.ShopZone.Instance.Contains(transform.position)) return ProceduralAudio.Ground.Tile;
            if (!Physics.Raycast(transform.position + Vector3.up * 0.4f, Vector3.down, out var hit, 1.3f, ~0, QueryTriggerInteraction.Ignore)) return ProceduralAudio.Ground.Asphalt;
            if (hit.collider is TerrainCollider) return ProceduralAudio.Ground.Grass;
            if (hit.collider is MeshCollider mc && mc.sharedMesh && hit.collider.name.StartsWith("Roads_Surface") && hit.triangleIndex >= 0)
            {
                var mr = hit.collider.GetComponent<MeshRenderer>(); var mesh = mc.sharedMesh; int idx = hit.triangleIndex * 3;
                for (int s = 0; mr && s < mesh.subMeshCount && s < mr.sharedMaterials.Length; s++)
                {
                    var d = mesh.GetSubMesh(s);
                    if (idx < d.indexStart || idx >= d.indexStart + d.indexCount) continue;
                    var m = mr.sharedMaterials[s];
                    if (m && m.name.Contains("Soil")) return ProceduralAudio.Ground.Grass;
                    return m && m.name.Contains("Gravel") ? ProceduralAudio.Ground.Gravel : ProceduralAudio.Ground.Asphalt;
                }
            }
            return ProceduralAudio.Ground.Asphalt;
        }

        /// <summary>The ground under the player right now (for the smoke test).</summary>
        public ProceduralAudio.Ground ProbeGround() => GroundUnder();

        /// <summary>Ground of the last footstep (for the smoke test).</summary>
        public ProceduralAudio.Ground LastGround { get; private set; }

        private void PlayFootstep()
        {
            var g = GroundUnder(); LastGround = g;
            var set = groundClips[(int)g];
            if (set == null)
            {
                set = g == ProceduralAudio.Ground.Indoor ? footstepClips
                    : new[] { ProceduralAudio.Step(g, 0), ProceduralAudio.Step(g, 1), ProceduralAudio.Step(g, 2), ProceduralAudio.Step(g, 3) };
                groundClips[(int)g] = set;
            }
            var clip = set[Random.Range(0, set.Length)];
            footstepSource.pitch = Random.Range(0.92f, 1.08f);
            float vol = footstepVolume * (IsCrouching ? 0.4f : IsRunning ? 1.3f : 1f) * SFX.MasterVolume;
            footstepSource.PlayOneShot(clip, vol);
        }
    }
}
