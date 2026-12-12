using NightShift.Audio;
using NightShift.Core;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>
    /// An object that can be picked up and held in front of the camera.
    /// While held: [E] uses it (eat if it's food), [G] drops it.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class Carryable : Interactable
    {
        [Header("Food (0 = not edible)")]
        [SerializeField] private float nutrition;
        [SerializeField] private string eatMessage = "Cold, salty, cheap. It fills the hole for a while.";
        [SerializeField] private Vector3 holdOffset = new Vector3(0.25f, -0.22f, 0.5f);
        [Tooltip("What this item is for gameplay checks, e.g. 'stockbox', 'mop', 'trash'.")]
        [SerializeField] private string itemTag = "";

        private Rigidbody rb;
        private Collider[] cols;
        private PlayerInteractor holder;

        public bool IsFood => nutrition > 0f;
        public bool IsHeld => holder != null;
        public string ItemTag => itemTag;

        private void Awake() { rb = GetComponent<Rigidbody>(); cols = GetComponentsInChildren<Collider>(); }

        /// <summary>Runtime setup for items spawned in code (e.g. a trash bag pulled from a bin).</summary>
        public void Configure(string name, string tag, Vector3 offset)
        {
            displayName = name; itemTag = tag; holdOffset = offset;
            cols = GetComponentsInChildren<Collider>();
        }

        /// <summary>Removes the item from the player's hand because it was used up (put on a shelf, into a container...).</summary>
        public void ConsumeFromHand()
        {
            if (holder != null) holder.Held = null;
            holder = null;
            gameObject.SetActive(false);
        }

        public static bool IsHolding(PlayerInteractor p, string tag) => p != null && p.Held != null && p.Held.ItemTag == tag;

        public override string Prompt => $"Pick up {displayName}";

        public override bool CanInteract(PlayerInteractor interactor) => !IsHeld && interactor.Held == null;

        public override void Interact(PlayerInteractor interactor)
        {
            holder = interactor;
            interactor.Held = this;
            rb.isKinematic = true;
            foreach (var c in cols) c.enabled = false;
            transform.SetParent(interactor.Cam.transform, true);
            HUD.Notify(IsFood ? $"{displayName}  —  [E] Eat   [G] Drop" : $"{displayName}  —  [G] Drop");
        }

        private void Update()
        {
            if (!IsHeld) return;
            transform.localPosition = Vector3.Lerp(transform.localPosition, holdOffset, 12f * Time.deltaTime);
            transform.localRotation = Quaternion.Slerp(transform.localRotation, Quaternion.identity, 12f * Time.deltaTime);

            // Use held item. PlayerInteractor handles E only when focusing something, so check here when not.
            if (IsFood && Input.GetKeyDown(KeyCode.E) && holder.Focused == null && !PauseMenu.IsPaused && !Phone.PhoneUI.IsOpen
                && !HUD.ReaderOpen && Time.frameCount != HUD.LastReaderCloseFrame) Eat();
        }

        private void Eat()
        {
            PlayerNeeds.Instance?.Eat(nutrition);
            SFX.Play(ProceduralAudio.Chew(), transform.position, 0.6f);
            HUD.Notify(eatMessage);
            holder.Held = null;
            holder = null;
            gameObject.SetActive(false); // story systems can re-enable/restock it later
        }

        public void Drop(PlayerInteractor interactor)
        {
            transform.SetParent(null, true);
            foreach (var c in cols) c.enabled = true;
            rb.isKinematic = false;
            rb.linearVelocity = interactor.Controller != null ? interactor.Cam.transform.forward * 1.2f : Vector3.zero;
            interactor.Held = null;
            holder = null;
        }
    }
}
