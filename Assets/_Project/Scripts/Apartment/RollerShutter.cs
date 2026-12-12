using System.Collections;
using NightShift.Audio;
using NightShift.Interaction;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Swiss roller shutter (Rollladen). Raises/lowers the slat panel by scaling it down from the top.</summary>
    public class RollerShutter : Interactable
    {
        [SerializeField] private Transform panel;          // pivot at top edge; child mesh hangs downward
        [SerializeField, Range(0, 1)] private float lowered = 0.35f;
        [SerializeField] private float speed = 0.5f;

        private Coroutine anim;
        public override string Prompt => lowered > 0.5f ? $"Raise {displayName}" : $"Lower {displayName}";

        private void Awake() => Apply();

        public override void Interact(PlayerInteractor interactor)
        {
            float target = lowered > 0.5f ? 0.1f : 0.95f;
            if (anim != null) StopCoroutine(anim);
            anim = StartCoroutine(Move(target));
        }

        private IEnumerator Move(float target)
        {
            var src = GetComponent<AudioSource>();
            if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.spatialBlend = 1f; src.maxDistance = 8f; src.clip = ProceduralAudio.Static(); src.loop = true; src.volume = 0.2f; }
            src.Play();
            while (!Mathf.Approximately(lowered, target))
            {
                lowered = Mathf.MoveTowards(lowered, target, speed * Time.deltaTime);
                Apply();
                yield return null;
            }
            src.Stop();
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.6f);
        }

        private void Apply()
        {
            if (!panel) return;
            var s = panel.localScale;
            s.y = Mathf.Max(0.02f, lowered);
            panel.localScale = s;
        }
    }
}
