using NightShift.Core;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>Tiny code-built uGUI kit shared by the main menu and the pause menu (no prefabs).</summary>
    public static class UIKit
    {
        public static readonly Color Paper = new Color(0.86f, 0.84f, 0.76f);
        public static readonly Color Dim = new Color(0.55f, 0.56f, 0.5f);
        public static readonly Color ButtonBg = new Color(0.1f, 0.11f, 0.09f, 0.0f);
        public static readonly Color ButtonHover = new Color(0.55f, 0.6f, 0.45f, 0.22f);

        private static Font font;
        public static Font Font => font ? font : font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        public static Canvas Canvas(Transform parent, string name, int order)
        {
            var go = new GameObject(name, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            go.transform.SetParent(parent, false);
            var c = go.GetComponent<Canvas>();
            c.renderMode = RenderMode.ScreenSpaceOverlay; c.sortingOrder = order;
            var s = go.GetComponent<CanvasScaler>();
            s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1920, 1080); s.matchWidthOrHeight = 0.5f;
            if (Object.FindFirstObjectByType<EventSystem>() == null)
                new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            return c;
        }

        /// <summary>Vertical stack anchored at anchor (0..1), pivot = anchor.</summary>
        public static RectTransform Column(Transform parent, string name, Vector2 anchor, Vector2 offset, float width, TextAnchor align, float spacing = 10f)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor; rt.anchoredPosition = offset; rt.sizeDelta = new Vector2(width, 100);
            var l = go.GetComponent<VerticalLayoutGroup>();
            l.childAlignment = align; l.spacing = spacing;
            l.childControlHeight = false; l.childControlWidth = false; l.childForceExpandHeight = false; l.childForceExpandWidth = false;
            go.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return rt;
        }

        public static Text Label(Transform parent, string s, int size, float width = 500f, TextAnchor align = TextAnchor.MiddleCenter, Color? color = null)
        {
            var go = new GameObject("Label", typeof(RectTransform), typeof(Text), typeof(Shadow));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, size + 14);
            var t = go.GetComponent<Text>();
            t.font = Font; t.text = s; t.fontSize = size; t.alignment = align; t.color = color ?? Paper;
            t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            go.GetComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.8f);
            return t;
        }

        /// <summary>Flat text button that lights up on hover. Returns its label so callers can change the text.</summary>
        public static Text Button(Transform parent, string label, UnityAction onClick, float width = 340f, int size = 22, TextAnchor align = TextAnchor.MiddleCenter)
        {
            var go = new GameObject("Button_" + label, typeof(RectTransform), typeof(Image), typeof(Button));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, size + 22);
            var img = go.GetComponent<Image>(); img.color = Color.white;
            var b = go.GetComponent<Button>(); b.onClick.AddListener(onClick);
            var colors = b.colors;
            colors.normalColor = ButtonBg; colors.highlightedColor = ButtonHover; colors.selectedColor = ButtonBg;
            colors.pressedColor = new Color(0.7f, 0.75f, 0.6f, 0.35f); colors.disabledColor = new Color(0, 0, 0, 0);
            colors.fadeDuration = 0.08f;
            b.colors = colors;
            var text = Label(go.transform, label, size, width - 24, align);
            var trt = (RectTransform)text.transform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = new Vector2(12, 0); trt.offsetMax = new Vector2(-12, 0);
            return text;
        }

        public static Slider Slider(Transform parent, float min, float max, float value, UnityAction<float> onChange, float width = 340f)
        {
            var go = new GameObject("Slider", typeof(RectTransform), typeof(Slider));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(width, 20);
            var bg = Child(go.transform, "Background", new Color(0.15f, 0.15f, 0.13f, 0.9f)); Stretch(bg, 0.4f, 0.6f);
            var fillArea = new GameObject("Fill Area", typeof(RectTransform)).GetComponent<RectTransform>();
            fillArea.SetParent(go.transform, false); Stretch(fillArea, 0.4f, 0.6f);
            var fill = Child(fillArea, "Fill", new Color(0.55f, 0.6f, 0.45f)); Stretch(fill, 0, 1);
            var handleArea = new GameObject("Handle Slide Area", typeof(RectTransform)).GetComponent<RectTransform>();
            handleArea.SetParent(go.transform, false); Stretch(handleArea, 0, 1);
            var handle = Child(handleArea, "Handle", Paper);
            handle.sizeDelta = new Vector2(10, 0); handle.anchorMin = new Vector2(0, 0); handle.anchorMax = new Vector2(0, 1);
            var s = go.GetComponent<Slider>();
            s.fillRect = fill; s.handleRect = handle; s.targetGraphic = handle.GetComponent<Image>();
            s.minValue = min; s.maxValue = max; s.value = value;
            s.onValueChanged.AddListener(onChange);
            return s;
        }

        public static Image Rect(Transform parent, string name, Color c, Vector2 anchorMin, Vector2 anchorMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform; rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.color = c; img.raycastTarget = false;
            return img;
        }

        public static void Spacer(Transform parent, float h)
        {
            var go = new GameObject("Spacer", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            ((RectTransform)go.transform).sizeDelta = new Vector2(10, h);
        }

        private static RectTransform Child(Transform parent, string name, Color c)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = c;
            return (RectTransform)go.transform;
        }

        private static void Stretch(RectTransform rt, float yMin, float yMax)
        {
            rt.anchorMin = new Vector2(0, yMin); rt.anchorMax = new Vector2(1, yMax);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
        }

        // ------------------------------------------------------------------ shared settings block

        /// <summary>Sensitivity, volume, brightness, film grain, FOV and quality. Applies live, stores in PlayerPrefs.</summary>
        public static void SettingsControls(Transform col, System.Action<float> onSensitivity)
        {
            Label(col, "Mouse sensitivity", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0.2f, 6f, GameSettings.Sensitivity, v => { GameSettings.Sensitivity = v; onSensitivity?.Invoke(v); });
            Label(col, "Volume", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0f, 1f, GameSettings.Volume, v => GameSettings.Volume = v);
            Label(col, "Brightness", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0.6f, 1.8f, GameSettings.Brightness, v => GameSettings.Brightness = v);
            Label(col, "Film grain", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0f, 1f, GameSettings.Grain, v => GameSettings.Grain = v);
            Label(col, "Field of view", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 55f, 90f, GameSettings.Fov, v => GameSettings.Fov = v);
            Toggle(col, "Fullscreen  (F11)", () => GameSettings.Fullscreen, v => GameSettings.Fullscreen = v);
            Text q = null;
            q = Button(col, QualityText(), () =>
            {
                int lvl = (QualitySettings.GetQualityLevel() + 1) % QualitySettings.names.Length;
                QualitySettings.SetQualityLevel(lvl, true);
                PlayerPrefs.SetInt("settings.quality", lvl);
                q.text = QualityText();
            }, 400, 18);
        }

        /// <summary>On/off button: "Label: On".</summary>
        public static Text Toggle(Transform parent, string label, System.Func<bool> get, System.Action<bool> set, float width = 400f, int size = 18)
        {
            Text t = null;
            string Line() => $"{label}:  <color=#e9dfbf>{(get() ? "On" : "Off")}</color>";
            t = Button(parent, Line(), () => { set(!get()); t.text = Line(); }, width, size);
            return t;
        }

        /// <summary>Subtitles, text size, subtitle background, motion, flashing, voice volume.</summary>
        public static void AccessibilityControls(Transform col)
        {
            Toggle(col, "Subtitles", () => Dialect.SubtitlesOn, v => { Dialect.SubtitlesOn = v; PlayerPrefs.SetInt("settings.subtitles", v ? 1 : 0); });
            Label(col, "Subtitle size", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0.8f, 1.6f, GameSettings.SubtitleScale, v => GameSettings.SubtitleScale = v);
            Label(col, "Subtitle background", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0f, 0.9f, GameSettings.SubtitleBackground, v => GameSettings.SubtitleBackground = v);
            Label(col, "Voices", 18, 400, TextAnchor.MiddleCenter, Dim);
            Slider(col, 0f, 1f, GameSettings.VoiceVolume, v => GameSettings.VoiceVolume = v);
            Toggle(col, "Reduced motion", () => GameSettings.ReducedMotion, v => GameSettings.ReducedMotion = v);
            Toggle(col, "Reduced flashing", () => GameSettings.ReducedFlashing, v => GameSettings.ReducedFlashing = v);
        }

        private static string QualityText() => $"Graphics: {QualitySettings.names[QualitySettings.GetQualityLevel()]}   (click to change)";
    }
}
