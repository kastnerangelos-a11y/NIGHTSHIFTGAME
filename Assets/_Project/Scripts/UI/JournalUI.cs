using System.Collections.Generic;
using NightShift.Player;
using NightShift.Story;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// [J] Robin's notebook: two paper pages in a worn cover. Left page: tabs (People / Documents / Incidents /
    /// Questions) and the entries in that tab; right page: the selected entry. Built in code like the rest of the UI.
    /// </summary>
    public class JournalUI : MonoBehaviour
    {
        public static bool IsOpen { get; private set; }
        public static int LastEscFrame { get; private set; } = -1;
        public static JournalUI Instance { get; private set; }

        private static readonly Color Cover = new Color(0.13f, 0.095f, 0.07f, 0.98f);
        private static readonly Color PaperC = new Color(0.87f, 0.84f, 0.75f, 1f);
        private static readonly Color Ink = new Color(0.17f, 0.15f, 0.13f);
        private static readonly Color InkDim = new Color(0.42f, 0.38f, 0.32f);
        private static readonly Color Accent = new Color(0.45f, 0.18f, 0.12f);

        private GameObject root;
        private RectTransform listCol;
        private Text pageTitle, pageBody, footer;
        private readonly Text[] tabs = new Text[4];
        private JournalCategory cat = JournalCategory.People;
        private string selected;
        private FirstPersonController player;

        private void Awake() { Instance = this; Build(); root.SetActive(false); }
        private void OnDestroy() { if (Instance == this) { Instance = null; IsOpen = false; } }
        private void Start() => player = FindFirstObjectByType<FirstPersonController>();

        private void Update()
        {
            bool blocked = PauseMenu.IsPaused || HUD.ReaderOpen || NightShift.Phone.PhoneUI.IsOpen || DialogueUI.Blocking;
            if (!IsOpen && Input.GetKeyDown(KeyCode.J) && !blocked) Open();
            else if (IsOpen && (Input.GetKeyDown(KeyCode.J) || Input.GetKeyDown(KeyCode.Escape)))
            {
                if (Input.GetKeyDown(KeyCode.Escape)) LastEscFrame = Time.frameCount;
                Close();
            }
        }

        public void Open()
        {
            IsOpen = true;
            root.SetActive(true);
            if (player) player.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            HUD.ObjectiveHidden = true;
            NightShift.Audio.SFX.Play2D(NightShift.Audio.ProceduralAudio.Cloth(), 0.35f);
            Refresh();
        }

        public void Close()
        {
            IsOpen = false;
            root.SetActive(false);
            if (player) player.SetInputEnabled(true);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            HUD.ObjectiveHidden = false;
        }

        private void SetCategory(JournalCategory c) { cat = c; selected = null; Refresh(); }

        private void Refresh()
        {
            for (int i = 0; i < 4; i++)
            {
                var c = (JournalCategory)i;
                int n = Journal.Entries(c).Count;
                tabs[i].text = (c == cat ? "<b>" : "") + c.ToString().ToUpperInvariant() + (n > 0 ? $"  <size=15>{n}</size>" : "") + (c == cat ? "</b>" : "");
                tabs[i].color = c == cat ? Accent : InkDim;
            }
            foreach (Transform ch in listCol) { ch.gameObject.SetActive(false); Destroy(ch.gameObject); }
            var entries = Journal.Entries(cat);
            if (entries.Count > 0 && (selected == null || !entries.Exists(e => e.id == selected))) selected = entries[0].id;
            if (entries.Count == 0)
            {
                var t = UIKit.Label(listCol, Empty(cat), 18, 520, TextAnchor.UpperLeft, InkDim);
                t.fontStyle = FontStyle.Italic;
            }
            foreach (var e in entries)
            {
                var id = e.id;
                var b = UIKit.Button(listCol, (id == selected ? "› " : "  ") + e.title, () => { selected = id; Refresh(); }, 540, 19, TextAnchor.MiddleLeft);
                b.color = id == selected ? Accent : Ink;
                b.GetComponent<Shadow>().enabled = false;
            }
            if (selected != null && JournalContent.All.TryGetValue(selected, out var sel))
            {
                pageTitle.text = sel.title;
                pageBody.text = sel.body;
            }
            else { pageTitle.text = ""; pageBody.text = ""; }
            footer.text = $"{Journal.Count} notes      [J] / [Esc] close";
        }

        private static string Empty(JournalCategory c)
        {
            switch (c)
            {
                case JournalCategory.People: return "Nobody worth writing down yet.";
                case JournalCategory.Documents: return "Nothing I've read has stuck with me yet.";
                case JournalCategory.Incidents: return "Nothing strange. A normal night.";
                default: return "No questions. Yet.";
            }
        }

        // ------------------------------------------------------------------ layout

        private void Build()
        {
            var canvas = UIKit.Canvas(transform, "Journal Canvas", 45);
            root = canvas.gameObject;
            var dim = UIKit.Rect(canvas.transform, "Dim", new Color(0, 0, 0, 0.72f), Vector2.zero, Vector2.one);
            dim.raycastTarget = true;

            var book = new GameObject("Book", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            book.SetParent(canvas.transform, false);
            book.anchorMin = book.anchorMax = new Vector2(0.5f, 0.5f); book.sizeDelta = new Vector2(1440, 860);
            book.GetComponent<Image>().color = Cover;
            book.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(8, -8);

            RectTransform Page(string name, float x)
            {
                var p = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
                p.SetParent(book, false);
                p.anchorMin = p.anchorMax = new Vector2(0.5f, 0.5f); p.sizeDelta = new Vector2(680, 800); p.anchoredPosition = new Vector2(x, 0);
                p.GetComponent<Image>().color = PaperC;
                p.GetComponent<Image>().sprite = Sprite.Create(PaperTexture(), new Rect(0, 0, 256, 256), Vector2.one * 0.5f);
                return p;
            }
            var left = Page("LeftPage", -348);
            var right = Page("RightPage", 348);
            // spine shadow
            var spine = new GameObject("Spine", typeof(RectTransform), typeof(Image)).GetComponent<RectTransform>();
            spine.SetParent(book, false); spine.anchorMin = spine.anchorMax = new Vector2(0.5f, 0.5f); spine.sizeDelta = new Vector2(18, 800);
            spine.GetComponent<Image>().color = new Color(0.07f, 0.05f, 0.04f, 0.9f);

            // left page: header + tabs + list
            var head = UIKit.Label(left, "NOTES — R. GISLER", 16, 600, TextAnchor.UpperLeft, InkDim);
            Place(head.rectTransform, new Vector2(0, 1), new Vector2(40, -34), new Vector2(600, 24));
            head.GetComponent<Shadow>().enabled = false;
            for (int i = 0; i < 4; i++)
            {
                var c = (JournalCategory)i;
                var t = UIKit.Button(left, c.ToString(), () => SetCategory(c), 150, 17);
                Place((RectTransform)t.transform.parent, new Vector2(0, 1), new Vector2(30 + i * 156, -70), new Vector2(150, 40));
                t.GetComponent<Shadow>().enabled = false;
                tabs[i] = t;
            }
            var rule = UIKit.Rect(left, "Rule", InkDim * new Color(1, 1, 1, 0.5f), new Vector2(0, 1), new Vector2(1, 1));
            rule.rectTransform.offsetMin = new Vector2(40, -118); rule.rectTransform.offsetMax = new Vector2(-40, -116);
            listCol = UIKit.Column(left, "Entries", new Vector2(0, 1), new Vector2(40, -130), 560, TextAnchor.UpperLeft, 2);

            // right page: entry
            pageTitle = UIKit.Label(right, "", 30, 600, TextAnchor.UpperLeft, Ink);
            Place(pageTitle.rectTransform, new Vector2(0, 1), new Vector2(44, -44), new Vector2(592, 80));
            pageTitle.GetComponent<Shadow>().enabled = false;
            pageTitle.fontStyle = FontStyle.Bold;
            pageBody = UIKit.Label(right, "", 21, 600, TextAnchor.UpperLeft, Ink);
            Place(pageBody.rectTransform, new Vector2(0, 1), new Vector2(44, -140), new Vector2(592, 620));
            pageBody.lineSpacing = 1.2f;
            pageBody.GetComponent<Shadow>().enabled = false;
            footer = UIKit.Label(right, "", 15, 600, TextAnchor.LowerRight, InkDim);
            Place(footer.rectTransform, new Vector2(1, 0), new Vector2(-40, 26), new Vector2(560, 24));
            footer.GetComponent<Shadow>().enabled = false;
        }

        private static void Place(RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(anchor.x, anchor.y);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }

        /// <summary>Faint ruled paper with a little grain.</summary>
        private static Texture2D PaperTexture()
        {
            const int S = 256;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            var r = new System.Random(3);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float g = 0.96f + (float)r.NextDouble() * 0.04f;
                float edge = Mathf.Min(Mathf.Min(x, S - 1 - x), Mathf.Min(y, S - 1 - y)) / 20f;
                g *= Mathf.Lerp(0.86f, 1f, Mathf.Clamp01(edge));
                bool line = y % 11 == 0 && y < S - 26 && y > 8;
                var c = new Color(g, g, g, 1f);
                if (line) c = Color.Lerp(c, new Color(0.62f, 0.7f, 0.78f), 0.22f);
                px[y * S + x] = c;
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }
    }
}
