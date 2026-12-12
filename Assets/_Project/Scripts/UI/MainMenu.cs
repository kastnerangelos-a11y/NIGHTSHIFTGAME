using System.Collections;
using System.Collections.Generic;
using NightShift.Core;
using NightShift.SaveSystem;
using NightShift.Story;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Title screen: save slot, Continue (shows where you saved), New game (asks before erasing), Chapters
    /// (replay any night you have reached in this slot), Extras (endings found, case notes), Settings
    /// (general + accessibility), Quit. The scene behind it is a rainy street corner in Merlischachen.
    /// </summary>
    public class MainMenu : MonoBehaviour
    {
        public static MainMenu Instance { get; private set; }

        private Transform root;
        private RectTransform mainCol, panelCol;
        private Image fade;
        private Text newGameLabel;
        private bool confirmNew, starting;
        private readonly List<GameObject> built = new List<GameObject>();

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            GameSettings.ApplyEngine();
            Cursor.lockState = CursorLockMode.None; Cursor.visible = true;
            var canvas = UIKit.Canvas(transform, "Menu Canvas", 20);
            root = canvas.transform;
            var shade = UIKit.Rect(root, "Shade", Color.white, Vector2.zero, new Vector2(0.7f, 1f));
            shade.sprite = Sprite.Create(GradientTex(), new Rect(0, 0, 64, 4), new Vector2(0.5f, 0.5f));
            Footer();
            fade = UIKit.Rect(root, "Fade", Color.black, Vector2.zero, Vector2.one);
            BuildMain();
            StartCoroutine(FadeTo(0f, 2.5f));
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && panelCol != null) BuildMain();
        }

        // ------------------------------------------------------------------ actions (public for the smoke test)

        public void NewGame()
        {
            if (starting) return;
            if (mainCol == null) BuildMain();       // called from another page
            if (SaveManager.HasSave && !confirmNew)
            {
                confirmNew = true;
                newGameLabel.text = $"<color=#d8a070>Start over in slot {SaveManager.Slot + 1}? This save will be erased.  Click again.</color>";
                return;
            }
            SaveManager.StartNewGame();
            StartCoroutine(Begin("Apartment"));
        }

        public void Continue()
        {
            if (starting || !SaveManager.HasSave) return;
            StartCoroutine(Begin(SaveManager.BeginContinue()));
        }

        public void PlayChapter(int night)
        {
            if (starting) return;
            var scene = SaveManager.BeginChapter(night);
            if (scene != null) StartCoroutine(Begin(scene));
        }

        private IEnumerator Begin(string scene)
        {
            starting = true;
            Audio.SFX.Play2D(Audio.ProceduralAudio.DoorCreak(), 0.4f);
            yield return FadeTo(1f, 1.4f);
            if (Application.CanStreamedLevelBeLoaded(scene)) SceneManager.LoadScene(scene);
            else SceneManager.LoadScene("Apartment");
        }

        // ------------------------------------------------------------------ pages

        private void Clear()
        {
            foreach (var g in built) if (g) Destroy(g);
            built.Clear();
            mainCol = panelCol = null;
            confirmNew = false;
        }

        private RectTransform Col(string name, float width, float spacing = 6)
        {
            var c = UIKit.Column(root, name, new Vector2(0f, 0.5f), new Vector2(150, 20), width, TextAnchor.MiddleLeft, spacing);
            c.SetSiblingIndex(root.childCount - 2); // under the fade
            built.Add(c.gameObject);
            return c;
        }

        private void BuildMain()
        {
            Clear();
            mainCol = Col("Main", 760);
            var title = UIKit.Label(mainCol, "NIGHT SHIFT", 104, 760, TextAnchor.MiddleLeft);
            ((RectTransform)title.transform).sizeDelta = new Vector2(760, 120);
            UIKit.Label(mainCol, "Merlischachen  ·  Rigiblick Tankstelle & Shop  ·  22:00 – 06:00", 22, 760, TextAnchor.MiddleLeft, UIKit.Dim);
            UIKit.Spacer(mainCol, 36);

            var save = SaveManager.Peek();
            if (save != null)
            {
                int h = Mathf.FloorToInt(save.minutes / 60f) % 24, m = Mathf.FloorToInt(save.minutes) % 60;
                string where = save.scene == "Village" ? "outside" : "at home";
                UIKit.Button(mainCol, $"Continue   <size=18><color=#8a8c80>Night {save.day} · {ChapterCard.Title(save.day)} · {h:00}:{m:00}, {where}</color></size>", Continue, 700, 30, TextAnchor.MiddleLeft);
            }
            newGameLabel = UIKit.Button(mainCol, "New game", NewGame, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Chapters", BuildChapters, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Extras", BuildExtras, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Settings", BuildSettings, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Controls", BuildControls, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Credits", BuildCredits, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Button(mainCol, "Quit", Quit, 700, 30, TextAnchor.MiddleLeft);
            UIKit.Spacer(mainCol, 24);
            UIKit.Button(mainCol, SlotLine(), BuildSlots, 700, 18, TextAnchor.MiddleLeft).color = UIKit.Dim;
        }

        private static string SlotLine()
        {
            var d = SaveManager.Peek();
            return $"Save slot {SaveManager.Slot + 1}   <color=#6e7066>{(d == null ? "empty" : $"Night {d.day}")}   (change)</color>";
        }

        private void BuildSlots()
        {
            Clear();
            panelCol = Col("Slots", 760);
            UIKit.Label(panelCol, "SAVE SLOTS", 40, 760, TextAnchor.MiddleLeft);
            UIKit.Spacer(panelCol, 12);
            for (int i = 0; i < SaveManager.SlotCount; i++)
            {
                int slot = i;
                var d = SaveManager.PeekSlot(i);
                string info = d == null ? "<color=#6e7066>empty</color>"
                    : $"<color=#8a8c80>Night {d.day} · {ChapterCard.Title(d.day)} · {(d.journal != null ? d.journal.Count : 0)} notes · {Saved(d)}</color>";
                string mark = slot == SaveManager.Slot ? "› " : "   ";
                UIKit.Button(panelCol, $"{mark}Slot {slot + 1}    <size=18>{info}</size>", () => { SaveManager.Slot = slot; BuildMain(); }, 740, 26, TextAnchor.MiddleLeft);
            }
            UIKit.Spacer(panelCol, 12);
            Text del = null;
            bool armed = false;
            del = UIKit.Button(panelCol, $"Delete slot {SaveManager.Slot + 1}", () =>
            {
                if (!armed) { armed = true; del.text = $"<color=#d8a070>Really delete slot {SaveManager.Slot + 1}? Click again.</color>"; return; }
                SaveManager.DeleteSlot(SaveManager.Slot); BuildSlots();
            }, 740, 20, TextAnchor.MiddleLeft);
            del.color = UIKit.Dim;
            Back(panelCol);
        }

        private static string Saved(SaveData d)
        {
            if (string.IsNullOrEmpty(d.savedAtUtc) || !System.DateTime.TryParse(d.savedAtUtc, null, System.Globalization.DateTimeStyles.RoundtripKind, out var t)) return "";
            return t.ToLocalTime().ToString("dd.MM. HH:mm");
        }

        private void BuildChapters()
        {
            Clear();
            panelCol = Col("Chapters", 860, 4);
            UIKit.Label(panelCol, "CHAPTERS", 40, 760, TextAnchor.MiddleLeft);
            UIKit.Label(panelCol, $"Replay a night from its beginning (slot {SaveManager.Slot + 1}). Your later progress is kept.", 18, 860, TextAnchor.MiddleLeft, UIKit.Dim);
            UIKit.Spacer(panelCol, 12);
            for (int n = 1; n <= StoryFlow.LastNight; n++)
            {
                int night = n;
                var date = StoryClock.NightDate(n);
                bool open = SaveManager.HasChapter(n);
                string line = $"Night {n}    {ChapterCard.Title(n)}   <size=17><color=#6e7066>{StoryClock.LongDate(date)}</color></size>";
                var b = UIKit.Button(panelCol, open ? line : $"<color=#55574f>Night {n}    — — —</color>", () => { if (open) PlayChapter(night); }, 820, 26, TextAnchor.MiddleLeft);
                if (!open) b.transform.parent.GetComponent<Button>().interactable = false;
            }
            Back(panelCol);
        }

        private void BuildExtras()
        {
            Clear();
            panelCol = Col("Extras", 980, 3);
            UIKit.Label(panelCol, "ENDINGS", 34, 760, TextAnchor.MiddleLeft);
            foreach (var e in EndingInfo.All)
            {
                bool seen = SaveManager.EndingSeen(e.id);
                UIKit.Label(panelCol, seen ? $"<color=#e9dfbf>{e.title}</color>   <size=17><color=#8a8c80>{e.summary}</color></size>"
                                           : $"<color=#55574f>? ? ?</color>   <size=17><color=#6e7066>{e.hint}</color></size>", 22, 960, TextAnchor.MiddleLeft);
            }
            UIKit.Spacer(panelCol, 18);
            UIKit.Label(panelCol, $"CASE NOTES  <size=18><color=#6e7066>slot {SaveManager.Slot + 1}</color></size>", 34, 760, TextAnchor.MiddleLeft);
            var d = SaveManager.Peek();
            var known = d != null && d.journal != null ? d.journal : new List<string>();
            int[] per = new int[4], total = new int[4];
            int ev = 0, evTotal = 0;
            foreach (var e in JournalContent.All.Values)
            {
                total[(int)e.category]++;
                if (e.evidence) evTotal++;
                if (known.Contains(e.id)) { per[(int)e.category]++; if (e.evidence) ev++; }
            }
            for (int i = 0; i < 4; i++)
                UIKit.Label(panelCol, $"{(JournalCategory)i}   <color=#8a8c80>{per[i]} / {total[i]}</color>", 20, 960, TextAnchor.MiddleLeft);
            UIKit.Label(panelCol, $"Key evidence   <color=#8a8c80>{ev} / {evTotal}</color>", 20, 960, TextAnchor.MiddleLeft);
            Back(panelCol);
        }

        private void BuildSettings()
        {
            Clear();
            panelCol = Col("Settings", 1100, 4);
            UIKit.Label(panelCol, "SETTINGS", 40, 760, TextAnchor.MiddleLeft);
            var row = new GameObject("Row", typeof(RectTransform), typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter)).GetComponent<RectTransform>();
            row.SetParent(panelCol, false);
            var hl = row.GetComponent<HorizontalLayoutGroup>(); hl.spacing = 60; hl.childControlWidth = hl.childControlHeight = false; hl.childForceExpandWidth = hl.childForceExpandHeight = false;
            row.GetComponent<ContentSizeFitter>().horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            row.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var left = UIKit.Column(row, "General", new Vector2(0, 1), Vector2.zero, 420, TextAnchor.UpperCenter, 5);
            UIKit.Label(left, "General", 24, 400, TextAnchor.MiddleCenter);
            UIKit.SettingsControls(left, null);
            var right = UIKit.Column(row, "Accessibility", new Vector2(0, 1), Vector2.zero, 420, TextAnchor.UpperCenter, 5);
            UIKit.Label(right, "Accessibility", 24, 400, TextAnchor.MiddleCenter);
            UIKit.AccessibilityControls(right);
            Back(panelCol);
        }

        /// <summary>Which page is open ("" on the main list). For the smoke test.</summary>
        public string Page => panelCol != null ? panelCol.name : "";
        public int PageLines => panelCol != null ? panelCol.GetComponentsInChildren<Text>().Length : 0;

        public void BuildControls()
        {
            Clear();
            panelCol = Col("Controls", 900, 2);
            UIKit.Label(panelCol, "CONTROLS", 40, 760, TextAnchor.MiddleLeft);
            UIKit.Label(panelCol, "Keyboard and mouse. Mouse sensitivity is under Settings.", 18, 860, TextAnchor.MiddleLeft, UIKit.Dim);
            ControlsPage.Fill(panelCol, 860, TextAnchor.MiddleLeft);
            Back(panelCol);
        }

        public void BuildCredits()
        {
            Clear();
            panelCol = Col("Credits", 1000, 3);
            UIKit.Label(panelCol, "CREDITS", 40, 760, TextAnchor.MiddleLeft);
            void Head(string s) { UIKit.Spacer(panelCol, 10); UIKit.Label(panelCol, s, 20, 960, TextAnchor.MiddleLeft, UIKit.Dim); }
            void Line(string s) => UIKit.Label(panelCol, s, 19, 960, TextAnchor.MiddleLeft, new Color(0.91f, 0.87f, 0.75f));
            Head("THE VILLAGE");
            Line("Streets, buildings and paths of Merlischachen: © OpenStreetMap contributors, Open Database Licence (ODbL).");
            Line("Terrain heights: EU-DEM, Copernicus Land Monitoring Service.");
            Head("MODELS, PICTURES AND SOUND");
            Line("Characters, their animations and the station's pump, till and coffee machine are modelled in Blender.");
            Line("Everything else you see is built by the game's own generators: buildings, roads, props, every texture.");
            Line("Every sound is synthesised in code. No recordings, no music library, no asset packs.");
            Head("MADE WITH");
            Line("Unity 6  ·  Blender");
            Head("A WORK OF FICTION");
            Line("The Rigiblick Tankstelle & Shop does not exist. All people, brands and events are invented.");
            Line("The village is real. The flat you live in, its house number and everyone you meet are invented.");
            UIKit.Spacer(panelCol, 6);
            UIKit.Label(panelCol, "Headphones recommended.", 18, 960, TextAnchor.MiddleLeft, UIKit.Dim);
            Back(panelCol);
        }

        private void Back(Transform col)
        {
            UIKit.Spacer(col, 16);
            UIKit.Button(col, "Back", BuildMain, 300, 22, TextAnchor.MiddleLeft);
        }

        private void Footer()
        {
            var foot = UIKit.Label(root, "Map data © OpenStreetMap contributors (ODbL) · Elevation: EU-DEM · All characters and events are fictional · Headphones recommended.",
                15, 1600, TextAnchor.LowerLeft, new Color(0.5f, 0.5f, 0.46f));
            var frt = (RectTransform)foot.transform; frt.anchorMin = frt.anchorMax = frt.pivot = new Vector2(0, 0); frt.anchoredPosition = new Vector2(40, 28);
            var ver = UIKit.Label(root, "v0.7", 15, 200, TextAnchor.LowerRight, new Color(0.5f, 0.5f, 0.46f));
            var vrt = (RectTransform)ver.transform; vrt.anchorMin = vrt.anchorMax = vrt.pivot = new Vector2(1, 0); vrt.anchoredPosition = new Vector2(-40, 28);
        }

        private static Texture2D GradientTex()
        {
            var t = new Texture2D(64, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int x = 0; x < 64; x++)
            {
                float a = Mathf.Lerp(0.82f, 0f, Mathf.SmoothStep(0, 1, x / 63f));
                for (int y = 0; y < 4; y++) t.SetPixel(x, y, new Color(0.0f, 0.005f, 0.01f, a));
            }
            t.Apply();
            return t;
        }

        private IEnumerator FadeTo(float target, float seconds)
        {
            float start = fade.color.a;
            fade.raycastTarget = true;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                fade.color = new Color(0, 0, 0, Mathf.Lerp(start, target, t / seconds));
                yield return null;
            }
            fade.color = new Color(0, 0, 0, target);
            fade.raycastTarget = target > 0.5f;
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
