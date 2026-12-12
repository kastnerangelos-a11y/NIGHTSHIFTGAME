using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>An empty shelf section. Bring a stock box from storage and use it here to fill the gap.</summary>
    public class RestockSpot : Interactable
    {
        [SerializeField] private GameObject filledProducts;   // inactive until restocked
        [SerializeField] private GameObject priceTagEmpty;    // "AUSVERKAUFT" tag hidden once filled
        [SerializeField] private string category = "chips";
        private bool filled;

        public override string Prompt
        {
            get
            {
                var p = FindFirstObjectByType<PlayerInteractor>();
                return Carryable.IsHolding(p, "stockbox") ? $"Restock {category}" : $"Empty shelf: {category}";
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) => !filled;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!Carryable.IsHolding(interactor, "stockbox"))
            {
                HUD.Notify($"Empty. The {category} are sold out. Stock boxes are in the storage room.");
                return;
            }
            interactor.Held.ConsumeFromHand();
            filled = true;
            if (filledProducts) filledProducts.SetActive(true);
            if (priceTagEmpty) priceTagEmpty.SetActive(false);
            SFX.Play(ProceduralAudio.Footstep(3), transform.position, 0.5f);
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.3f);
            ShiftManager.Instance?.Progress("restock");
            var col = GetComponent<Collider>();
            if (col) col.enabled = false;
        }
    }
}
