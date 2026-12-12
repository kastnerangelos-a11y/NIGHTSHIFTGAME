using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>
    /// Base class for everything the player can use with E.
    /// Subclasses override Prompt and Interact. The collider can be on this object or a child.
    /// </summary>
    public abstract class Interactable : MonoBehaviour
    {
        [SerializeField] protected string displayName = "object";
        [SerializeField] protected float interactDistance = 2.2f;

        public float InteractDistance => interactDistance;
        public string DisplayName => displayName;

        /// <summary>Verb phrase shown after "[E]", e.g. "Open door".</summary>
        public abstract string Prompt { get; }

        public virtual bool CanInteract(PlayerInteractor interactor) => true;

        public abstract void Interact(PlayerInteractor interactor);

        /// <summary>Called when the crosshair starts/stops resting on this object.</summary>
        public virtual void OnFocus(bool focused) { }
    }
}
