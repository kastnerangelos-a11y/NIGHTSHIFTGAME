using System.Collections;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    /// <summary>
    /// The Rigiblick fleece and the dark work trousers, folded on the desk chair. Getting dressed is a short fade.
    /// On "wet_jacket" nights the fleece is soaking wet, indoors, and smells of the lake.
    /// </summary>
    public class WorkClothes : Interactable
    {
        [SerializeField] private GameObject foldedVisual;
        [SerializeField] private GameObject wetVisual;        // puddle + darker cloth, only on wet nights
        [SerializeField] private Renderer fleeceRenderer;
        private bool busy;

        private bool Wet => DailyChanges.IsActive("wet_jacket");

        public override string Prompt => Belongings.Dressed ? "Change out of your work clothes" : (Wet ? "Get dressed (the fleece is wet)" : "Get dressed for work");
        public override bool CanInteract(PlayerInteractor interactor) => !busy;

        private void Start() => Refresh();

        public void Refresh()
        {
            bool dressed = Belongings.Dressed;
            if (foldedVisual) foldedVisual.SetActive(!dressed);
            if (wetVisual) wetVisual.SetActive(Wet && !dressed);
            if (fleeceRenderer && Wet)
            {
                var mpb = new MaterialPropertyBlock();
                mpb.SetColor("_Color", new Color(0.35f, 0.4f, 0.38f));
                mpb.SetFloat("_Glossiness", 0.85f);
                fleeceRenderer.SetPropertyBlock(mpb);
            }
        }

        public override void Interact(PlayerInteractor interactor) => StartCoroutine(Dress(interactor, !Belongings.Dressed));

        private IEnumerator Dress(PlayerInteractor interactor, bool on)
        {
            busy = true;
            interactor.Controller.SetInputEnabled(false);
            SFX.Play(ProceduralAudio.Cloth(), transform.position, 0.8f);
            yield return HUD.Fade(1f, 0.6f);
            Belongings.SetDressed(on);
            Refresh();
            yield return new WaitForSeconds(0.9f);
            yield return HUD.Fade(0f, 0.6f);
            interactor.Controller.SetInputEnabled(true);
            if (on)
            {
                if (Wet)
                {
                    HUD.Notify("The fleece is soaking wet. Cold, heavy, it smells of the lake. It hasn't rained in here. You put it on anyway.");
                    NightShift.Horror.Fear.Add(0.15f);
                    SaveSystem.SaveManager.SetFlag($"wore_wet_fleece_d{Belongings.Night}");
                }
                else HUD.Notify("Dark trousers, the green Rigiblick fleece. The name tag with the worn-off letters. Ready.");
            }
            else HUD.Notify("You hang the fleece over the chair. It smells of the shop: coffee, petrol, floor cleaner.");
            busy = false;
        }
    }
}
