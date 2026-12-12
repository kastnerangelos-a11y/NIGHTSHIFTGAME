using System;
using System.Collections;
using System.Collections.Generic;
using NightShift.Core;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.Story;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Plays a Conversation: lines at the bottom of the screen (speaker name, Swiss German in italics, English
    /// underneath), natural pauses, and numbered choices. Movement is frozen while someone is talking to you;
    /// the view turns toward the speaker. Choices set flags / trust counters / journal entries.
    /// </summary>
    public class DialogueUI : MonoBehaviour
    {
        public static DialogueUI Instance { get; private set; }
        public static bool Active { get; private set; }
        /// <summary>Id of the conversation currently running (tests / debug).</summary>
        public static string Current { get; private set; }

        /// <summary>Automated tests: pick this choice index automatically instead of waiting for input (-1 = off).</summary>
        public static int AutoChoose = -1;
        /// <summary>Automated tests: lines advance after this many seconds (0 = normal timing).</summary>
        public static float AutoAdvance;

        private GameObject panel;
        private Image box;
        private Text speakerText, lineText, englishText;
        private RectTransform choiceCol;
        private CanvasGroup group;
        private FirstPersonController player;
        private int chosen = -1;
        private static bool blocking;
        /// <summary>True while a conversation with choices holds the player.</summary>
        public static bool Blocking => Active && blocking;

        private void Awake()
        {
            Instance = this;
            Build();
            panel.SetActive(false);
        }

        private void OnDestroy() { if (Instance == this) { Instance = null; Active = false; Current = null; } }

        /// <summary>Starts a conversation by id. speaker = where to look (head height is added). Returns false if busy/unknown.</summary>
        public static bool Play(string id, Transform speaker = null, Action onDone = null)
        {
            if (Instance == null || Active) return false;
            if (!DialogueDatabase.All.TryGetValue(id, out var conv)) { Debug.LogWarning("[Dialogue] unknown conversation " + id); return false; }
            Instance.StartCoroutine(Instance.Run(conv, speaker, onDone));
            return true;
        }

        private IEnumerator Run(Conversation conv, Transform speaker, Action onDone)
        {
            Active = true; Current = conv.id;
            // conversations without choices are just people talking: you keep moving (and working)
            blocking = false;
            foreach (var n in conv.nodes.Values) if (n.choices.Count > 0) { blocking = true; break; }
            if (player == null) player = FindFirstObjectByType<FirstPersonController>();
            if (blocking)
            {
                if (JournalUI.IsOpen) JournalUI.Instance.Close();
                HUD.CloseReaderIfOpen();
                if (player) player.SetInputEnabled(false);
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                HUD.ObjectiveHidden = true;
                HUD.SetPrompt(null);
            }
            ApplyAccessibility();
            panel.SetActive(true);
            Debug.Log("[Dialogue] start " + conv.id);

            string nodeId = conv.StartNode;
            int guard = 0;
            while (!string.IsNullOrEmpty(nodeId) && guard++ < 64)
            {
                if (!conv.nodes.TryGetValue(nodeId, out var node)) { Debug.LogWarning($"[Dialogue] {conv.id}: missing node {nodeId}"); break; }
                node.onEnter?.Invoke();
                foreach (var f in node.flags) SaveManager.SetFlag(f);
                foreach (var j in node.journal) NightShift.Story.Journal.Discover(j);
                foreach (var kv in node.counters) SaveManager.AddCounter(kv.Key, kv.Value);

                foreach (var line in node.lines)
                {
                    if (line.cond != null && !line.cond()) continue;
                    if (blocking && speaker && player) player.FaceTowards(speaker.position + Vector3.up * 1.55f);
                    if (line.pause > 0f) { ClearLine(); yield return Wait(line.pause, false); }
                    yield return SpeakLine(line.speaker, line.swiss, line.english, speaker);
                }

                var options = new List<DChoice>();
                foreach (var c in node.choices) if (c.cond == null || c.cond()) options.Add(c);
                if (options.Count == 0) { nodeId = node.next; continue; }

                // choices
                yield return Choose(options);
                var pick = options[Mathf.Clamp(chosen, 0, options.Count - 1)];
                foreach (var f in pick.flags) SaveManager.SetFlag(f);
                foreach (var kv in pick.counters) SaveManager.AddCounter(kv.Key, kv.Value);
                if (!string.IsNullOrEmpty(pick.journal)) NightShift.Story.Journal.Discover(pick.journal);
                SaveManager.SetFlag($"said_{conv.id}_{node.id}_{options.IndexOf(pick)}");
                Debug.Log($"[Dialogue] {conv.id}/{node.id} -> \"{pick.label}\"");
                if (!string.IsNullOrEmpty(pick.replySwiss)) yield return SpeakLine("Robin", pick.replySwiss, pick.replyEnglish, null);
                nodeId = pick.next;
            }

            SaveManager.SetFlag("talked_" + conv.id);
            panel.SetActive(false);
            if (blocking)
            {
                if (player) player.SetInputEnabled(true);
                Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
                HUD.ObjectiveHidden = false;
            }
            Active = false; Current = null;
            Debug.Log("[Dialogue] end " + conv.id);
            onDone?.Invoke();
        }

        private IEnumerator SpeakLine(string who, string swiss, string english, Transform speaker)
        {
            bool robin = who == "Robin";
            speakerText.text = who ?? "";
            speakerText.color = robin ? new Color(0.62f, 0.66f, 0.58f) : new Color(0.79f, 0.72f, 0.54f);
            lineText.text = Dialect.SubtitlesOn ? $"<i>{swiss}</i>" : "";
            englishText.text = Dialect.SubtitlesOn && !string.IsNullOrEmpty(english) ? english : "";
            group.alpha = 1f;
            if (!robin && speaker) NightShift.Audio.SFX.PlayFar(VoiceClip(), speaker.position + Vector3.up * 1.6f, 0.22f * GameSettings.VoiceVolume, 8f, UnityEngine.Random.Range(0.85f, 1.15f));
            int len = (english ?? swiss ?? "").Length;
            float seconds = Mathf.Clamp(0.9f + len * 0.055f, 2f, 7.5f);
            yield return Wait(seconds, true);
        }

        private static AudioClip voice;
        private static AudioClip VoiceClip() => voice ? voice : voice = NightShift.Audio.ProceduralAudio.Voice();

        private void ClearLine() { speakerText.text = ""; lineText.text = ""; englishText.text = ""; }

        /// <summary>Waits; E / Space / left click skips (after a short grace so the line can be read).</summary>
        private static IEnumerator Wait(float seconds, bool skippable)
        {
            if (AutoAdvance > 0f) seconds = Mathf.Min(seconds, AutoAdvance);
            float t = 0f;
            while (t < seconds)
            {
                t += Time.deltaTime;
                if (skippable && blocking && t > 0.35f && !PauseMenu.IsPaused &&
                    (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Space) || Input.GetMouseButtonDown(0))) yield break;
                yield return null;
            }
        }

        private IEnumerator Choose(List<DChoice> options)
        {
            chosen = -1;
            foreach (Transform ch in choiceCol) { ch.gameObject.SetActive(false); Destroy(ch.gameObject); }
            for (int i = 0; i < options.Count; i++)
            {
                int idx = i;
                string hint = options[i].tone == "friendly" ? "  <size=15><color=#8a9a78>friendly</color></size>"
                            : options[i].tone == "closed" ? "  <size=15><color=#9a8070>curt</color></size>" : "";
                var t = UIKit.Button(choiceCol, $"<color=#b9a978>{i + 1}.</color>  {options[i].label}{hint}", () => chosen = idx, 900, Mathf.RoundToInt(21 * GameSettings.SubtitleScale), TextAnchor.MiddleLeft);
                t.GetComponent<Shadow>().enabled = true;
            }
            choiceCol.gameObject.SetActive(true);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            float started = Time.unscaledTime;
            while (chosen < 0)
            {
                if (AutoChoose >= 0 && Time.unscaledTime - started > 0.4f) chosen = Mathf.Min(AutoChoose, options.Count - 1);
                if (!PauseMenu.IsPaused)
                    for (int i = 0; i < options.Count && i < 9; i++)
                        if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i)) chosen = i;
                yield return null;
            }
            NightShift.Audio.SFX.Play2D(NightShift.Audio.ProceduralAudio.Click(), 0.1f);
            choiceCol.gameObject.SetActive(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
        }

        private void ApplyAccessibility()
        {
            float s = GameSettings.SubtitleScale;
            speakerText.fontSize = Mathf.RoundToInt(20 * s);
            lineText.fontSize = Mathf.RoundToInt(25 * s);
            englishText.fontSize = Mathf.RoundToInt(23 * s);
            box.color = new Color(0.02f, 0.022f, 0.02f, GameSettings.SubtitleBackground);
        }

        private void Build()
        {
            var canvas = UIKit.Canvas(transform, "Dialogue Canvas", 30);
            panel = new GameObject("Dialogue", typeof(RectTransform));
            panel.transform.SetParent(canvas.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0f); prt.pivot = new Vector2(0.5f, 0f);
            prt.anchoredPosition = new Vector2(0, 70); prt.sizeDelta = new Vector2(1240, 200);
            group = panel.AddComponent<CanvasGroup>();

            box = UIKit.Rect(panel.transform, "Box", new Color(0.02f, 0.022f, 0.02f, 0.45f), Vector2.zero, Vector2.one);
            box.sprite = Sprite.Create(SoftBox(), new Rect(0, 0, 64, 64), Vector2.one * 0.5f, 100, 0, SpriteMeshType.FullRect, new Vector4(24, 24, 24, 24));
            box.type = Image.Type.Sliced;

            speakerText = UIKit.Label(panel.transform, "", 20, 1100, TextAnchor.UpperLeft);
            Anchor(speakerText.rectTransform, new Vector2(70, -22), new Vector2(1100, 30));
            lineText = UIKit.Label(panel.transform, "", 25, 1100, TextAnchor.UpperLeft);
            Anchor(lineText.rectTransform, new Vector2(70, -58), new Vector2(1100, 60));
            englishText = UIKit.Label(panel.transform, "", 23, 1100, TextAnchor.UpperLeft, new Color(0.9f, 0.89f, 0.84f));
            Anchor(englishText.rectTransform, new Vector2(70, -118), new Vector2(1100, 60));

            choiceCol = UIKit.Column(canvas.transform, "Choices", new Vector2(0.5f, 0f), new Vector2(0, 290), 920, TextAnchor.LowerLeft, 2);
            choiceCol.pivot = new Vector2(0.5f, 0f);
            choiceCol.gameObject.SetActive(false);
        }

        private static void Anchor(RectTransform rt, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        private static Texture2D SoftBox()
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float e = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y)) / 24f;
                px[y * S + x] = new Color(1, 1, 1, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e)));
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
