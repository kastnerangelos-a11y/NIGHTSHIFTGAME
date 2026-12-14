using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Big green container behind the shop. Throw trash bags in.</summary>
    public class TrashContainer : Interactable
    {
        [SerializeField] private Transform lid;

        public override string Prompt
        {
            get
            {
                var p = FindFirstObjectByType<PlayerInteractor>();
                return Carryable.IsHolding(p, "trash") ? "Throw the bag in" : "Container";
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            if (!Carryable.IsHolding(interactor, "trash"))
            {
                HUD.Notify("The container. It smells of wet cardboard and something worse.");
                return;
            }
            interactor.Held.ConsumeFromHand();
            SFX.Play(ProceduralAudio.Knock(), transform.position, 0.5f, 0.1f);
            if (lid) StartCoroutine(Flap());
            ShiftManager.Instance?.Progress("trash");
        }

        private System.Collections.IEnumerator Flap()
        {
            var part = lid.GetComponent<NightShift.World.EnvPart>();
            if (part != null) { part.SetOpen(true); yield return new WaitForSeconds(0.65f); part.SetOpen(false); yield break; }
            var closed = lid.localRotation;
            var open = closed * Quaternion.Euler(-70f, 0, 0);
            for (float t = 0; t < 0.25f; t += Time.deltaTime) { lid.localRotation = Quaternion.Slerp(closed, open, t / 0.25f); yield return null; }
            yield return new WaitForSeconds(0.4f);
            for (float t = 0; t < 0.2f; t += Time.deltaTime) { lid.localRotation = Quaternion.Slerp(open, closed, t / 0.2f); yield return null; }
            lid.localRotation = closed;
        }
    }
}
