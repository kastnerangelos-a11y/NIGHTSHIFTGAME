using System.Collections;
using NightShift.SaveSystem;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Teaches controls by doing: a quiet key hint appears the first time it is useful
    /// (first prompt → [E], first journal entry → [J], first message → [Tab] ...) and never again in this save.
    /// </summary>
    public class ControlHints : MonoBehaviour
    {
        public static ControlHints Instance { get; private set; }

        private Text text;
        private CanvasGroup group;
        private Coroutine routine;
        private string current;
        private float runTimer;

        private void Awake()
        {
            Instance = this;
            var canvas = UIKit.Canvas(transform, "Hints Canvas", 12);
            text = UIKit.Label(canvas.transform, "", 21, 1000, TextAnchor.MiddleCenter, new Color(0.86f, 0.84f, 0.76f, 0.95f));
            var rt = text.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f); rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(0, 310);
            group = text.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            NightShift.Story.Journal.Discovered += OnJournal;
        }

        private void OnDestroy()
        {
            NightShift.Story.Journal.Discovered -= OnJournal;
            if (Instance == this) Instance = null;
        }

        private void OnJournal(NightShift.Story.JournalEntry e) => Show("journal", Key("J") + "  Open your journal");

        private void Update()
        {
            if (NightShift.Story.StoryFlow.InIntro && !NightShift.Story.OpeningSequence.Running) return;
            group.gameObject.SetActive(!DialogueUI.Blocking && !JournalUI.IsOpen && !PauseMenu.IsPaused);
            if (DialogueUI.Blocking || JournalUI.IsOpen) return;
            if (HUD.PromptVisible && NightShift.World.ScooterRide.Active == null) Show("interact", Key("E") + "  Interact");
            if (NightShift.Phone.PhoneInbox.Unread() > 0 && !NightShift.Phone.PhoneUI.IsOpen
                && NightShift.Story.Belongings.Has(NightShift.Story.Belongings.Phone)) Show("phone", Key("Tab") + "  Take out your phone");
            // after walking a while: running, then crouching
            if (Input.GetKey(KeyCode.W)) runTimer += Time.deltaTime;
            if (runTimer > 20f) Show("run", Key("Shift") + "  Hurry      " + Key("C") + "  Crouch");
            if (current != null && Satisfied(current)) Hide();
        }

        private static bool Satisfied(string id)
        {
            switch (id)
            {
                case "look": return Mathf.Abs(Input.GetAxisRaw("Mouse X")) + Mathf.Abs(Input.GetAxisRaw("Mouse Y")) > 0.5f;
                case "move": return Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.D);
                case "interact": return Input.GetKeyDown(KeyCode.E);
                case "phone": return NightShift.Phone.PhoneUI.IsOpen;
                case "journal": return JournalUI.IsOpen;
                case "run": return Input.GetKey(KeyCode.LeftShift);
            }
            return false;
        }

        public static string Key(string k) => $"<color=#e9dfbf><b>[{k}]</b></color>";

        /// <summary>Shows a hint once per save. Returns false if it was already shown.</summary>
        public static bool Show(string id, string line, float seconds = 7f)
        {
            if (Instance == null || SaveManager.HasFlag("hint_" + id)) return false;
            if (Instance.current != null && Instance.current != id) return false; // one at a time
            if (Instance.current == id) return true;
            SaveManager.SetFlag("hint_" + id);
            Instance.current = id;
            Instance.text.text = line;
            if (Instance.routine != null) Instance.StopCoroutine(Instance.routine);
            Instance.routine = Instance.StartCoroutine(Instance.Run(seconds));
            return true;
        }

        private void Hide()
        {
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(FadeOut());
        }

        private IEnumerator Run(float seconds)
        {
            for (float t = 0; t < 0.5f; t += Time.unscaledDeltaTime) { group.alpha = t / 0.5f; yield return null; }
            group.alpha = 1f;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime) yield return null;
            yield return FadeOut();
        }

        private IEnumerator FadeOut()
        {
            float a = group.alpha;
            for (float t = 0; t < 0.8f; t += Time.unscaledDeltaTime) { group.alpha = Mathf.Lerp(a, 0f, t / 0.8f); yield return null; }
            group.alpha = 0f;
            current = null;
            routine = null;
        }
    }
}
