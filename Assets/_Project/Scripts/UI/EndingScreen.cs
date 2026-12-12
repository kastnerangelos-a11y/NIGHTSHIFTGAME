using System.Collections;
using NightShift.SaveSystem;
using NightShift.Story;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace NightShift.UI
{
    /// <summary>
    /// The epilogue: black screen, short paragraphs that fade in one after another (any key speeds up),
    /// then the ending's title. Marks the ending as found and returns to the title screen.
    /// </summary>
    public class EndingScreen : MonoBehaviour
    {
        public static bool Playing { get; private set; }
        /// <summary>Tests: seconds per paragraph (0 = reading speed).</summary>
        public static float FastForward;

        public static void Play(string endingId, string[] paragraphs)
        {
            var go = new GameObject("EndingScreen");
            var s = go.AddComponent<EndingScreen>();
            s.StartCoroutine(s.Run(endingId, paragraphs));
        }

        private IEnumerator Run(string id, string[] paragraphs)
        {
            Playing = true;
            var player = FindFirstObjectByType<Player.FirstPersonController>();
            if (player) player.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            Core.GameClock.Instance?.SetRunning(false);

            var canvas = UIKit.Canvas(transform, "Ending Canvas", 90);
            var bg = UIKit.Rect(canvas.transform, "Black", Color.black, Vector2.zero, Vector2.one);
            var bgGroup = bg.gameObject.AddComponent<CanvasGroup>();
            bgGroup.alpha = 0f;
            for (float t = 0; t < 1f; t += Time.unscaledDeltaTime / 2.5f) { bgGroup.alpha = t; AudioListener.volume = Mathf.Lerp(Core.GameSettings.Volume, Core.GameSettings.Volume * 0.25f, t); yield return null; }
            bgGroup.alpha = 1f;

            var text = UIKit.Label(bg.transform, "", 26, 1100, TextAnchor.MiddleCenter, new Color(0.86f, 0.84f, 0.77f));
            text.rectTransform.sizeDelta = new Vector2(1100, 500);
            text.lineSpacing = 1.25f;
            var tg = text.gameObject.AddComponent<CanvasGroup>();
            foreach (var para in paragraphs)
            {
                text.text = para;
                yield return Fade(tg, 0f, 1f, 1.4f);
                float hold = FastForward > 0 ? FastForward : Mathf.Clamp(2.5f + para.Length * 0.045f, 3.5f, 11f);
                for (float t = 0; t < hold; t += Time.unscaledDeltaTime)
                {
                    if (t > 1f && FastForward <= 0 && (Input.anyKeyDown)) break;
                    yield return null;
                }
                yield return Fade(tg, 1f, 0f, 1.2f);
            }

            var info = System.Array.Find(EndingInfo.All, e => e.id == id);
            SaveManager.MarkEnding(id);
            SaveManager.SetFlag("ending_" + id);
            SaveManager.Save();
            text.fontSize = 22;
            text.text = $"<size=20><color=#8a8c80>ENDING</color></size>\n\n<size=58>{(info != null ? info.title : id)}</size>\n\n\n<size=17><color=#6e7066>{EndingsFoundLine()}</color></size>";
            yield return Fade(tg, 0f, 1f, 2f);
            for (float t = 0; t < (FastForward > 0 ? 1f : 7f); t += Time.unscaledDeltaTime) yield return null;
            yield return Fade(tg, 1f, 0f, 2f);
            AudioListener.volume = Core.GameSettings.Volume;
            Playing = false;
            Debug.Log($"[Ending] {id} finished");
            SceneManager.LoadScene(PauseMenu.MenuScene);
        }

        private static string EndingsFoundLine()
        {
            int n = 0;
            foreach (var e in EndingInfo.All) if (SaveManager.EndingSeen(e.id)) n++;
            return $"{n} of {EndingInfo.All.Length} endings found.   The other nights are waiting in Chapters.";
        }

        private static IEnumerator Fade(CanvasGroup g, float a, float b, float s)
        {
            for (float t = 0; t < s; t += Time.unscaledDeltaTime) { g.alpha = Mathf.Lerp(a, b, t / s); yield return null; }
            g.alpha = b;
        }
    }
}
