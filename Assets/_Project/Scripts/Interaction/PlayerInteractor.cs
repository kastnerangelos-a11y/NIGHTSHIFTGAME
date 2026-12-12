using NightShift.Player;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>Raycasts from the camera, shows the prompt for the focused Interactable and fires it on E.</summary>
    public class PlayerInteractor : MonoBehaviour
    {
        [SerializeField] private Camera cam;
        [SerializeField] private float maxDistance = 3f;
        [SerializeField] private LayerMask mask = ~0;
        [SerializeField] private KeyCode interactKey = KeyCode.E;

        public FirstPersonController Controller { get; private set; }
        public Camera Cam => cam;
        public Interactable Focused { get; private set; }

        /// <summary>Object currently held in hand (e.g. a food item), null if empty-handed.</summary>
        public Carryable Held { get; set; }

        private void Awake()
        {
            Controller = GetComponent<FirstPersonController>();
            if (cam == null) cam = GetComponentInChildren<Camera>();
        }

        private void Update()
        {
            if ((Controller != null && !Controller.InputEnabled) || Phone.PhoneUI.IsOpen) { SetFocus(null); return; }

            Interactable hit = null;
            Ray ray = new Ray(cam.transform.position, cam.transform.forward);
            if (Physics.Raycast(ray, out RaycastHit info, maxDistance, mask, QueryTriggerInteraction.Collide))
            {
                var candidate = info.collider.GetComponentInParent<Interactable>();
                if (candidate != null && candidate.isActiveAndEnabled && info.distance <= candidate.InteractDistance && candidate.CanInteract(this))
                    hit = candidate;
            }
            SetFocus(hit);

            if (Time.frameCount == HUD.LastReaderCloseFrame || PauseMenu.IsPaused) return;

            if (Focused != null && Input.GetKeyDown(interactKey))
            {
                Focused.Interact(this);
                HUD.SetPrompt(Focused != null && Focused.CanInteract(this) ? Focused.Prompt : null);
            }
            else if (Held != null && Input.GetKeyDown(KeyCode.G))
            {
                Held.Drop(this);
            }
        }

        private void SetFocus(Interactable target)
        {
            if (target == Focused)
            {
                if (Focused != null) HUD.SetPrompt(Focused.Prompt); // prompts can change (open/close)
                return;
            }
            if (Focused != null) Focused.OnFocus(false);
            Focused = target;
            if (Focused != null) Focused.OnFocus(true);
            HUD.SetPrompt(Focused != null ? Focused.Prompt : null);
        }
    }
}
