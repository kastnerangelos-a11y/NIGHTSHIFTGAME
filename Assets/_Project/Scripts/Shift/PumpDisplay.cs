using System.Collections;
using NightShift.Audio;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// Segment-style display on a fuel pump. Normally shows the idle readout; the horror director can make it
    /// say other things. ("Säule 2 Display spinnt manchmal. Einfach ignorieren." - Sandra)
    /// </summary>
    public class PumpDisplay : MonoBehaviour
    {
        [SerializeField] private TextMesh[] faces;
        [SerializeField] private int pumpNumber = 2;

        public static PumpDisplay Find(int pump)
        {
            foreach (var d in FindObjectsByType<PumpDisplay>(FindObjectsSortMode.None)) if (d.pumpNumber == pump) return d;
            return null;
        }

        public string Current { get; private set; }
        private Coroutine routine;

        private string Idle => $"PUMP {pumpNumber}\n  0.00 L\nCHF 0.00";

        private void Start() => Show(Idle);

        private void Show(string text)
        {
            Current = text;
            if (faces == null) return;
            foreach (var f in faces) if (f) f.text = text;
        }

        /// <summary>Shows text for seconds (garbled in and out), beeping to get attention.</summary>
        public void Message(string text, float seconds, bool beep = true)
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(text, seconds, beep));
        }

        private IEnumerator Run(string text, float seconds, bool beep)
        {
            const string junk = "#8%&0-=|_?[]";
            for (int i = 0; i < 6; i++)
            {
                var chars = text.ToCharArray();
                for (int c = 0; c < chars.Length; c++) if (chars[c] != '\n' && Random.value < 0.6f - i * 0.1f) chars[c] = junk[Random.Range(0, junk.Length)];
                Show(new string(chars));
                yield return new WaitForSeconds(0.08f);
            }
            Show(text);
            if (beep)
                for (int i = 0; i < 3; i++) { SFX.PlayFar(ProceduralAudio.Beep(), transform.position, 0.8f, 30f, 0.55f); yield return new WaitForSeconds(0.35f); }
            yield return new WaitForSeconds(Mathf.Max(0f, seconds - 1f));
            Show(Idle);
            routine = null;
        }
    }
}
