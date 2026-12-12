using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Self-service coffee machine. Needs beans first; afterwards the player can make themself a coffee.</summary>
    public class CoffeeMachine : Interactable
    {
        [SerializeField] private TextMesh display;
        private bool filled;
        private float lastCoffee = -999f;

        public bool Filled => filled;

        public override string Prompt
        {
            get
            {
                var p = FindFirstObjectByType<PlayerInteractor>();
                if (!filled) return Carryable.IsHolding(p, "beans") ? "Refill beans" : "Coffee machine (empty)";
                return "Make a coffee";
            }
        }

        private void Start() => UpdateDisplay();

        public override void Interact(PlayerInteractor interactor)
        {
            if (!filled)
            {
                if (!Carryable.IsHolding(interactor, "beans")) { HUD.Notify("The display blinks BOHNEN FÜLLEN. The beans are on the rack in the storage room."); return; }
                interactor.Held.ConsumeFromHand();
                filled = true;
                SFX.Play(ProceduralAudio.Static(), transform.position, 0.3f);
                ShiftManager.Instance?.Progress("coffee");
                UpdateDisplay();
                return;
            }
            if (Time.time - lastCoffee < 30f) { HUD.Notify("Another one? Your hands are already shaking."); return; }
            lastCoffee = Time.time;
            SFX.Play(ProceduralAudio.Hum(90f, "grinder"), transform.position, 0.4f, 0.1f);
            PlayerNeeds.Instance?.Eat(4f);
            HUD.Notify("Café crème, CHF 4.20 for customers. Free for you, if nobody's counting. Burnt, but it helps.");
        }

        private void UpdateDisplay()
        {
            if (display) display.text = filled ? "BEREIT\nCafé crème  4.20" : "BOHNEN\nFÜLLEN";
        }
    }
}
