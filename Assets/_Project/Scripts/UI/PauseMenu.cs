using NightShift.Core;
using NightShift.Player;
using NightShift.SaveSystem;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.UI
{
    /// <summary>
    /// Esc pause menu: resume, settings, save, back to the main menu, quit. Built in code with UIKit.
    /// </summary>
    public class PauseMenu : MonoBehaviour
    {
        public static bool IsPaused { get; private set; }
        public const string MenuScene = "MainMenu";

        private GameObject panel, mainCol, settingsCol, accessCol, controlsCol;
        private FirstPersonController player;

        private void Start()
        {
            player = FindFirstObjectByType<FirstPersonController>();
            GameSettings.ApplyEngine();
            Build();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape) && !HUD.ReaderOpen && Time.frameCount != HUD.LastReaderCloseFrame
                && !NightShift.Phone.PhoneUI.IsOpen && Time.frameCount != NightShift.Phone.PhoneUI.LastEscFrame
                && !JournalUI.IsOpen && Time.frameCount != JournalUI.LastEscFrame && !DialogueUI.Blocking)
            {
                if (IsPaused && accessCol.activeSelf) { accessCol.SetActive(false); settingsCol.SetActive(true); }
                else if (IsPaused && (settingsCol.activeSelf || controlsCol.activeSelf)) ShowSettings(false);
                else SetPaused(!IsPaused);
            }
        }

        public void SetPaused(bool paused)
        {
            IsPaused = paused;
            panel.SetActive(paused);
            if (paused) ShowSettings(false);
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            if (player) player.SetInputEnabled(!paused);
        }

        private void OnDestroy() { if (IsPaused) { Time.timeScale = 1f; AudioListener.pause = false; IsPaused = false; } }

        private void ShowSettings(bool on) { settingsCol.SetActive(on); mainCol.SetActive(!on); if (accessCol) accessCol.SetActive(false); if (controlsCol) controlsCol.SetActive(false); }

        private void Build()
        {
            var canvas = UIKit.Canvas(transform, "Pause Canvas", 50);
            panel = UIKit.Rect(canvas.transform, "Panel", new Color(0.015f, 0.018f, 0.015f, 0.88f), Vector2.zero, Vector2.one).gameObject;
            panel.GetComponent<UnityEngine.UI.Image>().raycastTarget = true;

            var col = UIKit.Column(panel.transform, "Main", new Vector2(0.5f, 0.5f), Vector2.zero, 500, TextAnchor.MiddleCenter, 8);
            mainCol = col.gameObject;
            UIKit.Label(col, "PAUSED", 44);
            UIKit.Label(col, ClockLine(), 18, 500, TextAnchor.MiddleCenter, UIKit.Dim);
            UIKit.Spacer(col, 20);
            UIKit.Button(col, "Resume", () => SetPaused(false));
            UIKit.Button(col, "Settings", () => ShowSettings(true));
            UIKit.Button(col, "Controls", () => { mainCol.SetActive(false); controlsCol.SetActive(true); });
            UIKit.Button(col, "Save", () => { SaveManager.Save(); HUD.Notify("Progress saved."); SetPaused(false); });
            UIKit.Button(col, "Save and quit to menu", () =>
            {
                SaveManager.Save();
                SetPaused(false);
                SceneManager.LoadScene(MenuScene);
            });
            UIKit.Button(col, "Save and quit to desktop", () =>
            {
                SaveManager.Save();
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
            });

            var sc = UIKit.Column(panel.transform, "Settings", new Vector2(0.5f, 0.5f), Vector2.zero, 500, TextAnchor.MiddleCenter, 6);
            settingsCol = sc.gameObject;
            UIKit.Label(sc, "SETTINGS", 36);
            UIKit.Spacer(sc, 8);
            UIKit.SettingsControls(sc, v => { if (player) player.mouseSensitivity = v; });
            UIKit.Spacer(sc, 10);
            UIKit.Button(sc, "Accessibility", () => { settingsCol.SetActive(false); accessCol.SetActive(true); });
            UIKit.Button(sc, "Back", () => ShowSettings(false));
            settingsCol.SetActive(false);

            var cc = UIKit.Column(panel.transform, "Controls", new Vector2(0.5f, 0.5f), Vector2.zero, 760, TextAnchor.MiddleCenter, 2);
            controlsCol = cc.gameObject;
            UIKit.Label(cc, "CONTROLS", 36);
            ControlsPage.Fill(cc, 760, TextAnchor.MiddleCenter, 17);
            UIKit.Spacer(cc, 10);
            UIKit.Button(cc, "Back", () => ShowSettings(false));
            controlsCol.SetActive(false);

            var ac = UIKit.Column(panel.transform, "Accessibility", new Vector2(0.5f, 0.5f), Vector2.zero, 500, TextAnchor.MiddleCenter, 6);
            accessCol = ac.gameObject;
            UIKit.Label(ac, "ACCESSIBILITY", 36);
            UIKit.Spacer(ac, 8);
            UIKit.AccessibilityControls(ac);
            UIKit.Spacer(ac, 10);
            UIKit.Button(ac, "Back", () => { accessCol.SetActive(false); settingsCol.SetActive(true); });
            accessCol.SetActive(false);
        }

        private static string ClockLine()
        {
            var c = GameClock.Instance;
            return c != null ? $"Night {c.Day}" : "";
        }
    }
}
