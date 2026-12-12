using System.Collections;
using System.Collections.Generic;
using NightShift.Core;
using NightShift.Player;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Minimal diegetic-feeling HUD built entirely in code (no prefab dependencies):
    /// crosshair dot, interaction prompt, small clock, notifications, note reader, fade, title card.
    /// Static facade so gameplay scripts don't need references: HUD.Notify("...").
    /// </summary>
    public class HUD : MonoBehaviour
    {
        private static HUD instance;

        private static readonly Color TextColor = new Color(0.86f, 0.84f, 0.76f, 0.92f);   // faded paper
        private static readonly Color DimColor = new Color(0.6f, 0.62f, 0.55f, 0.7f);

        private Font font;
        private Text prompt, clock, notification, titleCard, readerTitle, readerBody, tasks, subtitle;
        private CanvasGroup tasksGroup, subtitleGroup;
        private float subtitleUntil;
        private int shownMinute = -1;
        private Image crosshair, fade, staminaBar, vignette;
        private RawImage staticImage;
        private GameObject readerPanel;
        private CanvasGroup notificationGroup, titleGroup;
        private readonly Queue<string> notifyQueue = new Queue<string>();
        private Coroutine notifyRoutine;
        private FirstPersonController readerOwner;
        private FirstPersonController player;

        public static bool ReaderOpen => instance != null && instance.readerPanel.activeSelf;
        public static Font UIFont => instance != null ? instance.font : null;

        private void Awake()
        {
            instance = this;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Build();
        }

        private void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            StartCoroutine(Fade(0f, 3f));
        }

        private void Update()
        {
            if (readerPanel.activeSelf && (Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.Escape) || Input.GetMouseButtonDown(0)))
            {
                // Ignore the same frame the reader was opened.
                if (Time.frameCount > readerOpenedFrame) CloseReader();
            }

            // one quiet line: what you'd probably do next (the full lists live on the phone)
            if (Time.unscaledTime >= nextObjective)
            {
                nextObjective = Time.unscaledTime + 0.5f;
                string o = ObjectiveProvider != null ? ObjectiveProvider() : "";
                tasks.text = string.IsNullOrEmpty(o) ? "" : "<color=#8f9186>›</color>  " + o;
            }
            tasksGroup.alpha = Mathf.MoveTowards(tasksGroup.alpha, ObjectiveHidden || ReaderOpen ? 0f : 0.85f, Time.unscaledDeltaTime * 3f);
            if (subtitleGroup.alpha > 0f && Time.time > subtitleUntil) subtitleGroup.alpha = Mathf.MoveTowards(subtitleGroup.alpha, 0f, Time.deltaTime * 1.5f);

            UpdateFlash();

            // clock: polled, so it is also right after loads, sleeping and debug time jumps
            if (GameClock.Instance != null)
            {
                int m = Mathf.FloorToInt(GameClock.Instance.Minutes);
                if (m != shownMinute) { shownMinute = m; clock.text = GameClock.Instance.TimeString; }
            }

            if (player != null)
            {
                float s = player.Stamina01;
                staminaBar.fillAmount = s;
                staminaBar.color = new Color(TextColor.r, TextColor.g, TextColor.b, s < 0.99f ? 0.35f : 0f);
            }
        }

        // ---------- static API ----------

        public static void SetPrompt(string text)
        {
            if (instance == null) return;
            bool show = !string.IsNullOrEmpty(text);
            instance.prompt.text = show ? $"[E]  {text}" : "";
            instance.crosshair.color = show ? TextColor : DimColor * new Color(1, 1, 1, 0.5f);
            instance.crosshair.rectTransform.sizeDelta = Vector2.one * (show ? 6f : 4f);
        }

        /// <summary>Supplies the objective line (top-left). Set by the routine code; polled twice a second.</summary>
        public static System.Func<string> ObjectiveProvider = NightShift.Story.Routine.Objective;
        /// <summary>Hides the objective line (phone open, cutscenes).</summary>
        public static bool ObjectiveHidden;
        private float nextObjective;

        /// <summary>Current objective text as shown (tests).</summary>
        public static string ObjectiveText => instance != null ? instance.tasks.text : "";

        /// <summary>Spoken line, bottom centre: "Speaker: line".</summary>
        public static void Subtitle(string speaker, string line, float seconds = 4f)
        {
            if (instance == null) { Debug.Log($"{speaker}: {line}"); return; }
            if (!Dialect.SubtitlesOn) return;
            var en = Dialect.English(line);
            string body = en == null ? line : $"<i>{line}</i>\n<size=20><color=#e8e4d8>{en}</color></size>";
            instance.subtitle.text = string.IsNullOrEmpty(speaker) ? body : $"<color=#c9b98a>{speaker}:</color>  {body}";
            instance.subtitleUntil = Time.time + seconds;
            instance.subtitleGroup.alpha = 1f;
        }

        /// <summary>Spoken line with an explicit English translation (TV, radio, people not in a dialogue).</summary>
        public static void Say(string speaker, string swiss, string english, float seconds = 4.5f)
        {
            if (instance == null) { Debug.Log($"{speaker}: {swiss} / {english}"); return; }
            if (!Dialect.SubtitlesOn) return;
            float s = GameSettings.SubtitleScale;
            string body = string.IsNullOrEmpty(english) ? $"<i>{swiss}</i>"
                : $"<i>{swiss}</i>\n<size={Mathf.RoundToInt(20 * s)}><color=#e8e4d8>{english}</color></size>";
            instance.subtitle.fontSize = Mathf.RoundToInt(24 * s);
            instance.subtitle.text = string.IsNullOrEmpty(speaker) ? body : $"<color=#c9b98a>{speaker}:</color>  {body}";
            instance.subtitleUntil = Time.time + seconds;
            instance.subtitleGroup.alpha = 1f;
        }

        /// <summary>True while an interaction prompt is on screen (control hints).</summary>
        public static bool PromptVisible => instance != null && !string.IsNullOrEmpty(instance.prompt.text);

        /// <summary>Fear overlay: dark, slightly red vignette that closes in (0..1).</summary>
        public static void SetFear(float fear01)
        {
            if (instance == null) return;
            float f = Mathf.Clamp01(fear01);
            float pulse = f > 0.4f ? 0.06f * Mathf.Sin(Time.time * (6f + f * 8f)) * f : 0f;
            instance.vignette.color = new Color(0.08f, 0.0f, 0.0f, Mathf.Clamp01(f * 0.9f + pulse));
            float s = Mathf.Lerp(1.35f, 0.95f, f);
            instance.vignette.rectTransform.localScale = new Vector3(s, s, 1f);
        }

        /// <summary>Burst of video static over the screen (seconds, peak alpha).</summary>
        public static void Flash(float seconds = 0.35f, float strength = 0.55f)
        {
            if (instance == null) return;
            if (GameSettings.ReducedFlashing) strength *= 0.15f;
            instance.flashUntil = Time.unscaledTime + seconds;
            instance.flashStrength = strength;
            instance.flashLength = seconds;
        }

        private float flashUntil, flashStrength, flashLength = 0.3f;

        private void UpdateFlash()
        {
            float left = flashUntil - Time.unscaledTime;
            if (left <= 0f) { if (staticImage.enabled) staticImage.enabled = false; return; }
            staticImage.enabled = true;
            float k = Mathf.Clamp01(left / Mathf.Max(0.05f, flashLength));
            staticImage.color = new Color(1, 1, 1, flashStrength * (0.5f + 0.5f * k) * Random.Range(0.6f, 1f));
            staticImage.uvRect = new Rect(Random.value, Random.value, 1.6f, 0.9f);
        }

        public static void Notify(string text)
        {
            if (instance == null) { Debug.Log(text); return; }
            instance.notifyQueue.Enqueue(text);
            if (instance.notifyRoutine == null) instance.notifyRoutine = instance.StartCoroutine(instance.NotifyLoop());
        }

        private int readerOpenedFrame;

        public static void ShowReader(string title, string body, FirstPersonController owner)
        {
            if (instance == null) return;
            instance.readerTitle.text = title;
            instance.readerBody.text = body + "\n\n<size=14><color=#8a8a80>[E] close</color></size>";
            instance.readerPanel.SetActive(true);
            instance.readerOpenedFrame = Time.frameCount;
            instance.readerOwner = owner;
            if (owner) owner.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; // reading isn't a menu
            SetPrompt(null);
        }

        /// <summary>Frame the reader was closed, so the same E press doesn't re-trigger an interaction.</summary>
        public static int LastReaderCloseFrame { get; private set; } = -1;

        /// <summary>Closes the note reader if it is open (scripts / tests).</summary>
        public static void CloseReaderIfOpen() { if (ReaderOpen) instance.CloseReader(); }

        private void CloseReader()
        {
            LastReaderCloseFrame = Time.frameCount;
            readerPanel.SetActive(false);
            if (readerOwner) readerOwner.SetInputEnabled(true);
            readerOwner = null;
        }

        /// <summary>Fade the screen to alpha (1 = black) over seconds. Yield on it from coroutines.</summary>
        public static IEnumerator Fade(float target, float seconds)
        {
            if (instance == null) yield break;
            float start = instance.fade.color.a;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                instance.fade.color = new Color(0, 0, 0, Mathf.Lerp(start, target, t / seconds));
                yield return null;
            }
            instance.fade.color = new Color(0, 0, 0, target);
        }

        public static void ShowTitleCard(string text)
        {
            if (instance == null) return;
            instance.titleCard.text = text;
            instance.StartCoroutine(instance.TitleRoutine());
        }

        // ---------- internals ----------

        private IEnumerator NotifyLoop()
        {
            while (notifyQueue.Count > 0)
            {
                notification.text = notifyQueue.Dequeue();
                yield return FadeGroup(notificationGroup, 1f, 0.3f);
                yield return new WaitForSeconds(Mathf.Clamp(notification.text.Length * 0.06f, 2.5f, 7f));
                yield return FadeGroup(notificationGroup, 0f, 0.6f);
            }
            notifyRoutine = null;
        }

        private IEnumerator TitleRoutine()
        {
            yield return FadeGroup(titleGroup, 1f, 1.5f);
            yield return new WaitForSeconds(2.5f);
            yield return FadeGroup(titleGroup, 0f, 2f);
        }

        private static IEnumerator FadeGroup(CanvasGroup g, float target, float seconds)
        {
            float start = g.alpha;
            for (float t = 0; t < seconds; t += Time.deltaTime) { g.alpha = Mathf.Lerp(start, target, t / seconds); yield return null; }
            g.alpha = target;
        }

        private void Build()
        {
            var canvasGo = new GameObject("HUD Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasGo.transform.SetParent(transform, false);
            var canvas = canvasGo.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 0.5f;
            var root = canvasGo.transform;

            // fear vignette (under everything else) + static flash layer
            vignette = MakeImage(root, "FearVignette", new Color(0, 0, 0, 0), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(2200, 1300));
            vignette.sprite = Sprite.Create(VignetteTexture(), new Rect(0, 0, 128, 128), Vector2.one * 0.5f);
            var stGo = new GameObject("Static", typeof(RectTransform), typeof(RawImage));
            stGo.transform.SetParent(root, false);
            var srt = (RectTransform)stGo.transform; srt.anchorMin = Vector2.zero; srt.anchorMax = Vector2.one; srt.offsetMin = srt.offsetMax = Vector2.zero;
            staticImage = stGo.GetComponent<RawImage>();
            staticImage.texture = NoiseTexture(); staticImage.raycastTarget = false; staticImage.enabled = false;

            crosshair = MakeImage(root, "Crosshair", DimColor, new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one * 4f);
            prompt = MakeText(root, "Prompt", 22, TextAnchor.UpperCenter, new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(900, 40));

            clock = MakeText(root, "Clock", 20, TextAnchor.UpperRight, new Vector2(1, 1), new Vector2(-40, -30), new Vector2(200, 30));
            clock.color = DimColor;

            staminaBar = MakeImage(root, "Stamina", TextColor, new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(160, 2));
            staminaBar.type = Image.Type.Filled; staminaBar.fillMethod = Image.FillMethod.Horizontal;
            staminaBar.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);

            notification = MakeText(root, "Notification", 20, TextAnchor.LowerLeft, new Vector2(0, 0), new Vector2(60, 80), new Vector2(900, 120));
            notificationGroup = notification.gameObject.AddComponent<CanvasGroup>();
            notificationGroup.alpha = 0;

            tasks = MakeText(root, "Objective", 17, TextAnchor.UpperLeft, new Vector2(0, 1), new Vector2(40, -30), new Vector2(900, 60));
            tasks.color = new Color(0.78f, 0.78f, 0.72f, 0.9f);
            tasksGroup = tasks.gameObject.AddComponent<CanvasGroup>();
            tasksGroup.alpha = 0f;

            subtitle = MakeText(root, "Subtitle", 24, TextAnchor.LowerCenter, new Vector2(0.5f, 0), new Vector2(0, 150), new Vector2(1300, 80));
            ((RectTransform)subtitle.transform).pivot = new Vector2(0.5f, 0);
            subtitleGroup = subtitle.gameObject.AddComponent<CanvasGroup>();
            subtitleGroup.alpha = 0;

            // Reader: dim paper-like panel centred on screen.
            readerPanel = new GameObject("Reader", typeof(RectTransform), typeof(Image));
            readerPanel.transform.SetParent(root, false);
            var rp = (RectTransform)readerPanel.transform;
            rp.anchorMin = rp.anchorMax = new Vector2(0.5f, 0.5f); rp.sizeDelta = new Vector2(760, 820);
            readerPanel.GetComponent<Image>().color = new Color(0.07f, 0.075f, 0.065f, 0.94f);
            readerTitle = MakeText(rp, "Title", 26, TextAnchor.UpperLeft, new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(660, 40));
            readerBody = MakeText(rp, "Body", 20, TextAnchor.UpperLeft, new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(660, 680));
            readerBody.lineSpacing = 1.15f;
            readerPanel.SetActive(false);

            titleCard = MakeText(root, "TitleCard", 54, TextAnchor.MiddleCenter, new Vector2(0.5f, 0.5f), new Vector2(0, 60), new Vector2(1200, 100));
            titleGroup = titleCard.gameObject.AddComponent<CanvasGroup>();
            titleGroup.alpha = 0;

            fade = MakeImage(root, "Fade", Color.black, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(4000, 4000));
            fade.raycastTarget = false;
        }

        private Text MakeText(Transform parent, string name, int size, TextAnchor anchor, Vector2 anchorPos, Vector2 offset, Vector2 box)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchorPos;
            rt.pivot = new Vector2(anchor == TextAnchor.UpperRight ? 1 : anchor == TextAnchor.LowerLeft || anchor == TextAnchor.UpperLeft ? 0 : 0.5f,
                                   anchor == TextAnchor.LowerLeft ? 0 : anchor == TextAnchor.MiddleCenter ? 0.5f : 1);
            if (parent is RectTransform && name != "Prompt" && anchorPos.x == 0.5f && anchorPos.y == 1) rt.pivot = new Vector2(0.5f, 1);
            rt.anchoredPosition = offset;
            rt.sizeDelta = box;
            var t = go.GetComponent<Text>();
            t.font = font; t.fontSize = size; t.alignment = anchor; t.color = TextColor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.supportRichText = true; t.raycastTarget = false;
            go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            return t;
        }

        private static Texture2D VignetteTexture()
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float dx = (x + 0.5f) / S * 2f - 1f, dy = (y + 0.5f) / S * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1.05f, r));
                px[y * S + x] = new Color(1, 1, 1, a);
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        private static Texture2D NoiseTexture()
        {
            const int W = 256, H = 144;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false) { wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Point };
            var px = new Color[W * H];
            var rnd = new System.Random(7);
            for (int y = 0; y < H; y++)
            {
                float line = (y % 3 == 0) ? 0.7f : 1f; // scanlines
                for (int x = 0; x < W; x++) { float v = (float)rnd.NextDouble() * line; px[y * W + x] = new Color(v, v, v * 1.05f); }
            }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        private static Image MakeImage(Transform parent, string name, Color c, Vector2 anchorPos, Vector2 offset, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = anchorPos; rt.anchoredPosition = offset; rt.sizeDelta = size;
            var img = go.GetComponent<Image>();
            img.color = c; img.raycastTarget = false;
            return img;
        }
    }
}
