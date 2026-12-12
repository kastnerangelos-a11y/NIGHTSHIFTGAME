using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>Forwards interaction to another Interactable (e.g. a shutter strap operating the shutter outside the glass).</summary>
    public class RedirectInteractable : Interactable
    {
        [SerializeField] private Interactable target;

        public override string Prompt => target != null ? target.Prompt : "";
        public override bool CanInteract(PlayerInteractor interactor) => target != null && target.CanInteract(interactor);
        public override void Interact(PlayerInteractor interactor) { if (target != null) target.Interact(interactor); }
    }
}
