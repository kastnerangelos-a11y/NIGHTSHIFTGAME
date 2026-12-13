using NightShift.Audio;
using NightShift.Interaction;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// Lets the player open and close a movable part of an environment asset (cabinet door, drawer, fridge door,
    /// lid). Sits on the part itself; the part's collider is the thing the crosshair hits.
    /// </summary>
    [RequireComponent(typeof(EnvPart))]
    public class EnvPartUse : Interactable
    {
        [SerializeField] private string verbOpen = "Open";
        [SerializeField] private string verbClose = "Close";
        [SerializeField] private bool quiet;
        [Tooltip("Optional light that is on while the part is open (refrigerator).")]
        [SerializeField] private Light interiorLight;

        private EnvPart part;

        private void Awake()
        {
            part = GetComponent<EnvPart>();
            if (interiorLight) interiorLight.enabled = false;
        }

        public override string Prompt => $"{(part != null && part.IsOpen ? verbClose : verbOpen)} {displayName}";

        public override void Interact(PlayerInteractor interactor)
        {
            if (part == null) return;
            part.Toggle();
            if (interiorLight) interiorLight.enabled = part.IsOpen;
            if (!quiet) SFX.Play(ProceduralAudio.Click(), transform.position, 0.35f);
        }
    }
}
