using System.Collections;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.Player;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// Small kitchen radio in the office, tuned to the local station. Toggle with E. Plays a quiet voice/music
    /// texture; the horror director can make it switch itself on and read a bulletin (subtitled).
    /// </summary>
    public class Radio : Interactable
    {
        [SerializeField] private Light dial;
        [SerializeField] private string station = "Radio Rigi";

        public static Radio Instance { get; private set; }
        public bool IsOn { get; private set; }
        public bool Broadcasting { get; private set; }

        private AudioSource bed;
        private Transform player;

        public override string Prompt => IsOn ? "Turn off radio" : "Turn on radio";

        private void Awake()
        {
            Instance = this;
            bed = gameObject.AddComponent<AudioSource>();
            bed.clip = ProceduralAudio.Voice(); bed.loop = true; bed.playOnAwake = false;
            bed.spatialBlend = 1f; bed.rolloffMode = AudioRolloffMode.Linear; bed.minDistance = 1f; bed.maxDistance = 22f; bed.volume = 0.35f;
            Apply();
        }

        private void Start() { var p = FindFirstObjectByType<FirstPersonController>(); if (p) player = p.transform; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public override void Interact(PlayerInteractor interactor)
        {
            if (Broadcasting) { HUD.Notify("The knob turns. The voice keeps talking."); return; } // you don't get to turn this one off
            SetOn(!IsOn);
        }

        public void SetOn(bool on)
        {
            IsOn = on;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.5f);
            Apply();
        }

        private void Apply()
        {
            if (dial) dial.enabled = IsOn;
            if (IsOn && !bed.isPlaying) bed.Play();
            if (!IsOn && bed.isPlaying) bed.Stop();
        }

        /// <summary>Switches on by itself and reads lines (one subtitle each), then hisses and goes back to normal.</summary>
        public void Broadcast(string[] lines, float secondsPerLine = 5.5f) => StartCoroutine(Run(lines, secondsPerLine));

        private IEnumerator Run(string[] lines, float secondsPerLine)
        {
            Broadcasting = true;
            if (!IsOn) SetOn(true);
            SFX.PlayFar(ProceduralAudio.Static(), transform.position, 0.6f, 22f, 0.8f);
            yield return new WaitForSeconds(0.8f);
            SFX.PlayFar(ProceduralAudio.RadioJingle(), transform.position, 0.7f, 22f);
            yield return new WaitForSeconds(1.6f);
            foreach (var line in lines)
            {
                if (player == null || Vector3.Distance(player.position, transform.position) < 20f) HUD.Subtitle(station, line, secondsPerLine - 0.3f);
                yield return new WaitForSeconds(secondsPerLine);
            }
            bed.volume = 0.12f;
            SFX.PlayFar(ProceduralAudio.Static(), transform.position, 0.7f, 22f, 0.6f);
            yield return new WaitForSeconds(3f);
            bed.volume = 0.35f;
            Broadcasting = false;
        }
    }
}
