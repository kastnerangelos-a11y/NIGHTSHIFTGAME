using System.Collections;
using NightShift.Story;
using UnityEngine;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// Full-screen chapter card on black: "NIGHT 2" / "Familiar Faces" / "Tuesday, 8 December 2026 · 18:00".
    /// Letters fade in one line at a time; a low tone under it. Yield on Play() from a coroutine.
    /// </summary>
    public class ChapterCard : MonoBehaviour
    {
        public static ChapterCard Instance { get; private set; }
        public static bool Showing { get; private set; }

        public static readonly string[] Titles = { "The Late Shift", "Familiar Faces", "Something Missing", "Between the Hours", "Before Dawn" };

        public static string Title(int night) => night >= 1 && night <= Titles.Length ? Titles[night - 1] : "Overtime";

        private CanvasGroup root, l1, l2, l3, rule;
        private Text nightText, titleText, dateText;

        private void Awake() { Instance = this; Build(); }
        private void OnDestroy() { if (Instance == this) { Instance = null; Showing = false; } }

        public static IEnumerator Play(int night, string timeLabel = "18:00", float hold = 3.2f)
        {
            if (Instance == null) yield break;
            yield return Instance.Run(night, timeLabel, hold);
        }

        private IEnumerator Run(int night, string timeLabel, float hold)
        {
            Showing = true;
            nightText.text = $"NIGHT {night}";
            titleText.text = Title(night);
            var date = StoryClock.NightDate(night);
            dateText.text = $"{StoryClock.LongDate(date)} {date.Year}   ·   {timeLabel}   ·   Merlischachen SZ";
            l1.alpha = l2.alpha = l3.alpha = rule.alpha = 0f;
            root.gameObject.SetActive(true);
            yield return FadeGroup(root, 1f, 0.6f);
            NightShift.Audio.SFX.Play2D(NightShift.Audio.ProceduralAudio.Drone(), 0.18f);
            yield return FadeGroup(l1, 1f, 1.1f);
            yield return FadeGroup(rule, 1f, 0.5f);
            yield return FadeGroup(l2, 1f, 1.3f);
            yield return Wait(0.4f);
            yield return FadeGroup(l3, 1f, 0.9f);
            yield return Wait(hold);
            yield return FadeGroup(l1, 0f, 0.8f, l2, l3, rule);
            yield return FadeGroup(root, 0f, 1.2f);
            root.gameObject.SetActive(false);
            Showing = false;
        }

        private static IEnumerator Wait(float s) { for (float t = 0; t < s; t += Time.unscaledDeltaTime) yield return null; }

        private static IEnumerator FadeGroup(CanvasGroup g, float target, float seconds, params CanvasGroup[] more)
        {
            float start = g.alpha;
            for (float t = 0; t < seconds; t += Time.unscaledDeltaTime)
            {
                float a = Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t / seconds));
                g.alpha = a; foreach (var m in more) m.alpha = Mathf.Min(m.alpha, Mathf.Max(a, target));
                yield return null;
            }
            g.alpha = target; foreach (var m in more) m.alpha = target;
        }

        private void Build()
        {
            var canvas = UIKit.Canvas(transform, "Chapter Canvas", 70);
            var bg = UIKit.Rect(canvas.transform, "Black", Color.black, Vector2.zero, Vector2.one);
            bg.raycastTarget = true;
            root = bg.gameObject.AddComponent<CanvasGroup>();

            CanvasGroup Line(string name, Text t, float y)
            {
                var rt = t.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f); rt.pivot = new Vector2(0.5f, 0.5f);
                rt.anchoredPosition = new Vector2(0, y);
                t.gameObject.name = name;
                return t.gameObject.AddComponent<CanvasGroup>();
            }
            nightText = UIKit.Label(bg.transform, "", 24, 1200, TextAnchor.MiddleCenter, new Color(0.62f, 0.6f, 0.53f));
            l1 = Line("Night", nightText, 70);
            var r = UIKit.Rect(bg.transform, "Rule", new Color(0.55f, 0.5f, 0.4f, 0.6f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f));
            r.rectTransform.sizeDelta = new Vector2(120, 1); r.rectTransform.anchoredPosition = new Vector2(0, 42);
            rule = r.gameObject.AddComponent<CanvasGroup>();
            titleText = UIKit.Label(bg.transform, "", 62, 1600, TextAnchor.MiddleCenter, new Color(0.88f, 0.86f, 0.79f));
            titleText.rectTransform.sizeDelta = new Vector2(1600, 90);
            l2 = Line("Title", titleText, -10);
            dateText = UIKit.Label(bg.transform, "", 19, 1400, TextAnchor.MiddleCenter, new Color(0.5f, 0.5f, 0.45f));
            l3 = Line("Date", dateText, -78);
            root.gameObject.SetActive(false);
        }
    }
}
