using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Forecourt bin. Emptying it puts a full bag in your hand; carry it to the container behind the shop.</summary>
    public class TrashBin : Interactable
    {
        [SerializeField] private GameObject bagTemplate;   // inactive Carryable (tag "trash")
        [SerializeField] private GameObject fullContents;  // visible rubbish poking out of the bin
        private bool emptied;

        public override string Prompt => "Empty the bin";
        public override bool CanInteract(PlayerInteractor interactor) => !emptied;

        public override void Interact(PlayerInteractor interactor)
        {
            if (interactor.Held != null) { HUD.Notify("Your hands are full. [G] to put it down."); return; }
            emptied = true;
            if (fullContents) fullContents.SetActive(false);
            var bag = Instantiate(bagTemplate, transform.position + Vector3.up, Quaternion.identity);
            bag.SetActive(true);
            var c = bag.GetComponent<Carryable>();
            c.Interact(interactor);
            SFX.Play(ProceduralAudio.Static(), transform.position, 0.25f);
        }
    }
}
