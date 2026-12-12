using NightShift.Audio;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>
    /// Hinged door (also used for fridge doors and cupboards). Place this on the hinge pivot;
    /// the door mesh + collider are children. Optional lock toggled from inside.
    /// </summary>
    public class Door : Interactable
    {
        [SerializeField] private float openAngle = 95f;
        [SerializeField] private float speed = 4f;
        [SerializeField] private bool startOpen;
        [SerializeField] private bool lockable;
        [SerializeField] private bool locked;
        [SerializeField] private string verbOpen = "Open";
        [SerializeField] private string verbClose = "Close";
        [SerializeField] private bool creak = true;
        [Tooltip("Optional light that turns on while open (fridge).")]
        [SerializeField] private Light interiorLight;
        [Tooltip("Belonging needed to unlock (e.g. 'keys' for the shop office). Empty = anyone can unlock.")]
        [SerializeField] private string requiresBelonging = "";
        [SerializeField, TextArea] private string needKeyMessage = "";
        [Tooltip("Save flag that marks it unlocked tonight ({d} = night). Set when unlocked; checked on load.")]
        [SerializeField] private string unlockedFlag = "";
        [SerializeField] private string alsoUnlockedIfFlag = "";

        public bool IsOpen { get; private set; }
        public bool IsLocked => locked;

        private Quaternion closedRot;
        private float t;

        /// <summary>Every door in the scene (people on the navmesh ask them whether they are open).</summary>
        public static readonly System.Collections.Generic.List<Door> All = new System.Collections.Generic.List<Door>();
        /// <summary>World bounds of the closed leaf.</summary>
        public Bounds ClosedBounds { get; private set; }
        /// <summary>0 closed .. 1 fully open.</summary>
        public float OpenAmount => t;
        private UnityEngine.AI.NavMeshObstacle navBlock;

        private void Awake()
        {
            closedRot = transform.localRotation;
            // bounds of the closed leaf, measured before the door may start open
            bool any = false; var cb = new Bounds(transform.position, Vector3.zero);
            foreach (var c in GetComponentsInChildren<Collider>(true))
            {
                if (c.isTrigger) continue;
                if (!any) { cb = c.bounds; any = true; } else cb.Encapsulate(c.bounds);
            }
            if (!any) cb = new Bounds(transform.position + Vector3.up, new Vector3(1f, 2f, 1f));
            ClosedBounds = cb;
            IsOpen = startOpen;
            t = IsOpen ? 1f : 0f;
            Apply();
            All.Add(this);
        }

        private void OnDestroy() => All.Remove(this);

        private void Start()
        {
            // a locked door is a wall to the navmesh: paths are planned around it, not through it
            var go = new GameObject("NavBlock");
            go.transform.SetParent(transform.parent, true);
            go.transform.position = ClosedBounds.center; go.transform.rotation = Quaternion.identity;
            navBlock = go.AddComponent<UnityEngine.AI.NavMeshObstacle>();
            navBlock.shape = UnityEngine.AI.NavMeshObstacleShape.Box;
            var ls = go.transform.lossyScale;
            navBlock.size = new Vector3((ClosedBounds.size.x + 0.3f) / Mathf.Max(0.01f, ls.x), ClosedBounds.size.y / Mathf.Max(0.01f, ls.y), (ClosedBounds.size.z + 0.3f) / Mathf.Max(0.01f, ls.z));
            navBlock.carving = true;
            navBlock.enabled = locked;
            // remembered per night (office stays open once you unlocked it, even after walking home and back)
            if (locked && (FlagSet(unlockedFlag) || FlagSet(alsoUnlockedIfFlag))) locked = false;
        }

        private static string Expand(string f) => f.Replace("{d}", (Core.GameClock.Instance != null ? Core.GameClock.Instance.Day : 1).ToString());
        private static bool FlagSet(string f) => !string.IsNullOrEmpty(f) && SaveSystem.SaveManager.HasFlag(Expand(f));

        public override string Prompt
        {
            get
            {
                if (locked) return $"Unlock {displayName}";
                string p = $"{(IsOpen ? verbClose : verbOpen)} {displayName}";
                if (lockable && !IsOpen && string.IsNullOrEmpty(requiresBelonging)) p += "   [L] Lock";
                return p;
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (locked)
            {
                if (!string.IsNullOrEmpty(requiresBelonging) && !Story.Belongings.Has(requiresBelonging))
                {
                    SFX.Play(ProceduralAudio.Click(), transform.position, 0.4f);
                    HUD.Notify(string.IsNullOrEmpty(needKeyMessage) ? $"The {displayName} is locked." : needKeyMessage);
                    return;
                }
                if (!string.IsNullOrEmpty(requiresBelonging)) SFX.Play(ProceduralAudio.Keys(), transform.position, 0.6f);
                SetLocked(false);
                if (!string.IsNullOrEmpty(unlockedFlag)) SaveSystem.SaveManager.SetFlag(Expand(unlockedFlag));
                return;
            }
            SetOpen(!IsOpen);
        }

        private void Update()
        {
            // Lock key while looking at a closed lockable door.
            if (lockable && !IsOpen && !locked && string.IsNullOrEmpty(requiresBelonging) && Input.GetKeyDown(KeyCode.L))
            {
                var pi = FindFocusedBy();
                if (pi) SetLocked(true);
            }

            if (navBlock && navBlock.enabled != locked) navBlock.enabled = locked;
            float target = IsOpen ? 1f : 0f;
            if (!Mathf.Approximately(t, target))
            {
                t = Mathf.MoveTowards(t, target, speed * Time.deltaTime * 0.5f);
                Apply();
                SetSolid(false);            // a swinging leaf never shoves or traps the player
            }
            else if (!solid) TrySolid();
        }

        // ---- leaf collision: off while swinging, back on once it has settled and nobody stands in it
        private Collider[] leafColliders;
        private bool solid = true;
        private CharacterController playerCC;

        private void SetSolid(bool on)
        {
            if (solid == on) return;
            if (leafColliders == null) CollectColliders();
            foreach (var c in leafColliders) if (c) c.enabled = on;
            solid = on;
        }

        private void CollectColliders()
        {
            var list = new System.Collections.Generic.List<Collider>();
            foreach (var c in GetComponentsInChildren<Collider>(true)) if (!c.isTrigger && c.GetComponent<Interactable>() == null) list.Add(c);
            leafColliders = list.ToArray();
        }

        private void TrySolid()
        {
            if (leafColliders == null) CollectColliders();
            if (playerCC == null) { var p = FindFirstObjectByType<Player.FirstPersonController>(); if (p) playerCC = p.GetComponent<CharacterController>(); }
            if (playerCC != null)
            {
                var pb = playerCC.bounds; pb.Expand(0.05f);
                foreach (var c in leafColliders)
                {
                    if (!c) continue;
                    c.enabled = true; var b = c.bounds; c.enabled = false;
                    if (b.Intersects(pb)) return;   // still standing in the doorway: wait
                }
            }
            SetSolid(true);
        }

        private bool FindFocusedBy()
        {
            var pi = FindFirstObjectByType<PlayerInteractor>();
            return pi != null && pi.Focused == this;
        }

        private void Apply()
        {
            float eased = t * t * (3f - 2f * t);
            transform.localRotation = closedRot * Quaternion.Euler(0f, openAngle * eased, 0f);
            if (interiorLight) interiorLight.enabled = t > 0.05f;
        }

        public void SetOpen(bool open)
        {
            if (locked && open) return;
            if (open == IsOpen) return;
            IsOpen = open;
            SFX.Play(creak ? ProceduralAudio.DoorCreak() : ProceduralAudio.Click(), transform.position, creak ? 0.5f : 0.6f, 0.15f);
        }

        public void SetLocked(bool value)
        {
            if (!lockable) return;
            locked = value;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.8f);
            HUD.Notify(value ? $"You locked the {displayName}." : $"You unlocked the {displayName}.");
        }

        /// <summary>For horror/story scripts: silently unlock (player later finds it unlocked).</summary>
        public void ForceUnlockSilently() => locked = false;
    }
}
