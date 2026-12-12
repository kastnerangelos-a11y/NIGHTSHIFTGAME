using System.Collections;
using NightShift.Audio;
using NightShift.Interaction;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Old CRT. On: flickering blue-white glow and static. Horror can call TurnOnByItself().</summary>
    public class Television : Interactable
    {
        [SerializeField] private Renderer screen;
        [SerializeField] private Light glow;
        [SerializeField] private AudioSource audioSource;
        [SerializeField] private Color screenColor = new Color(0.55f, 0.65f, 0.8f);

        private bool isOn;
        private Coroutine flicker;
        private Material screenMat;

        public bool IsOn => isOn;
        public override string Prompt => isOn ? "Turn off TV" : "Turn on TV";

        private void Awake()
        {
            if (screen) screenMat = screen.material;
            if (audioSource) { audioSource.clip = ProceduralAudio.Static(); audioSource.loop = true; audioSource.spatialBlend = 1f; audioSource.maxDistance = 7f; }
            Apply();
        }

        public override void Interact(PlayerInteractor interactor) => SetOn(!isOn);

        public void TurnOnByItself() { if (!isOn) SetOn(true); }

        public void SetOn(bool on)
        {
            isOn = on;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.5f);
            Apply();
        }

        private void Apply()
        {
            if (glow) glow.enabled = isOn;
            if (screenMat)
            {
                if (isOn) { screenMat.EnableKeyword("_EMISSION"); screenMat.SetColor("_EmissionColor", screenColor); }
                else screenMat.DisableKeyword("_EMISSION");
            }
            if (audioSource) { if (isOn) audioSource.Play(); else audioSource.Stop(); }
            if (flicker != null) StopCoroutine(flicker);
            if (isOn) flicker = StartCoroutine(Flicker());
        }

        private IEnumerator Flicker()
        {
            var wait = new WaitForSeconds(0.07f);
            while (true)
            {
                float k = Random.Range(0.6f, 1.1f);
                if (glow) glow.intensity = 0.9f * k;
                if (screenMat) screenMat.SetColor("_EmissionColor", screenColor * k);
                yield return wait;
            }
        }
    }
}
