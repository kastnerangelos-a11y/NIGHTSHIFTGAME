using NightShift.Audio;
using UnityEngine;

namespace NightShift.Interaction
{
    /// <summary>Toggles a set of lights (and optional emissive renderers, e.g. the tube mesh).</summary>
    public class LightSwitch : Interactable
    {
        [SerializeField] private Light[] lights;
        [SerializeField] private Renderer[] emissiveRenderers;
        [SerializeField] private AudioSource humSource;
        [SerializeField] private bool isOn = true;

        public bool IsOn => isOn;
        public override string Prompt => $"Turn {(isOn ? "off" : "on")} {displayName}";

        private void Start() => Apply();

        public override void Interact(PlayerInteractor interactor)
        {
            SetOn(!isOn);
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.7f);
        }

        public void SetOn(bool on) { isOn = on; Apply(); }

        private void Apply()
        {
            foreach (var l in lights) if (l) l.enabled = isOn;
            foreach (var r in emissiveRenderers)
            {
                if (!r) continue;
                if (isOn) r.material.EnableKeyword("_EMISSION"); else r.material.DisableKeyword("_EMISSION");
            }
            if (humSource) { if (isOn && !humSource.isPlaying) humSource.Play(); else if (!isOn) humSource.Stop(); }
        }
    }
}
