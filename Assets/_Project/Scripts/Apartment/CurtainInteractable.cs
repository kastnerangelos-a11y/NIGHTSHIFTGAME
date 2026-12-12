using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Curtain on the window: toggles between drawn and open by scaling the cloth.</summary>
    public class CurtainInteractable : Interactable
    {
        [SerializeField] private Transform cloth;
        [SerializeField] private float openWidth = 0.25f;
        private bool open = true;
        private float closedWidth;

        private void Awake() { if (cloth) closedWidth = cloth.localScale.x; Apply(); }
        public override string Prompt => open ? "Close curtains" : "Open curtains";

        public override void Interact(PlayerInteractor interactor) { open = !open; Apply(); SFX.Play(ProceduralAudio.Static(), transform.position, 0.15f); }

        private void Apply()
        {
            if (!cloth) return;
            var s = cloth.localScale;
            s.x = open ? closedWidth * openWidth : closedWidth;
            cloth.localScale = s;
        }
    }
}

