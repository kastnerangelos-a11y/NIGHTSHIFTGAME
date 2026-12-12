using System.Collections;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>A sticky puddle on the floor. Needs the mop; scrubbing takes a few seconds.</summary>
    public class Spill : Interactable
    {
        [SerializeField] private Renderer puddle;
        private bool cleaning, clean;

        public override string Prompt
        {
            get
            {
                var p = FindFirstObjectByType<PlayerInteractor>();
                return Carryable.IsHolding(p, "mop") ? "Mop the spill" : "Sticky spill";
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) => !cleaning && !clean;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!Carryable.IsHolding(interactor, "mop"))
            {
                HUD.Notify("Something red and sugary, already going tacky. Someone dropped a bottle and left. The mop is in the storage room.");
                return;
            }
            StartCoroutine(Clean(interactor));
        }

        private IEnumerator Clean(PlayerInteractor interactor)
        {
            cleaning = true;
            interactor.Controller.SetInputEnabled(false);
            SFX.Play(ProceduralAudio.Scrub(), transform.position, 0.8f, 0.02f);
            var mop = interactor.Held != null ? interactor.Held.transform : null;
            Vector3 start = puddle ? puddle.transform.localScale : Vector3.one;
            for (float t = 0; t < 2.4f; t += Time.deltaTime)
            {
                if (mop) mop.localPosition += new Vector3(Mathf.Sin(Time.time * 11f) * 0.004f, 0, Mathf.Cos(Time.time * 11f) * 0.003f);
                if (puddle) puddle.transform.localScale = Vector3.Lerp(start, start * 0.15f, t / 2.4f);
                yield return null;
            }
            if (puddle) puddle.gameObject.SetActive(false);
            interactor.Controller.SetInputEnabled(true);
            cleaning = false; clean = true;
            HUD.Notify("Clean. The floor still smells sweet.");
            ShiftManager.Instance?.Progress("spill");
            var col = GetComponent<Collider>();
            if (col) col.enabled = false;
        }
    }
}
