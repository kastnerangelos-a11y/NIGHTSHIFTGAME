using NightShift.Player;
using NightShift.SaveSystem;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// Scene entry point: applies saved settings, loads progress, places the player at the SpawnPoint requested
    /// by the SceneDoor that loaded this scene (or back where they saved, after Continue), then autosaves.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public class GameBootstrap : MonoBehaviour
    {
        [SerializeField] private bool loadSaveOnStart = true;
        [SerializeField] private int targetFrameRate = 0; // 0 = uncapped / vsync
        [SerializeField, TextArea] private string arrivalMessage = "";

        private static int greetedSession = -1;

        private void Start()
        {
            GameSettings.ApplyEngine();
            if (targetFrameRate > 0) Application.targetFrameRate = targetFrameRate;

            bool loaded = loadSaveOnStart && SaveManager.Load();
            Story.Belongings.Migrate(loaded && SaveManager.Data.storyFlags.Count > 0);
            Story.DailyChanges.Reset();
            bool restored = TryRestorePosition();
            if (!restored) PlaceAtSpawn();

            if (Story.StoryFlow.HandlesGreeting) greetedSession = SaveManager.SessionId;   // chapter card / opening greets
            else if (greetedSession != SaveManager.SessionId)
            {
                greetedSession = SaveManager.SessionId;
                if (loaded && GameClock.Instance != null)
                    UI.HUD.Notify($"Night {GameClock.Instance.Day}. {GameClock.Instance.TimeString}.");
                else
                    UI.HUD.Notify("18:30. You overslept again. Your shift at the Rigiblick station starts at 22:00.");
            }
            else if (!string.IsNullOrEmpty(arrivalMessage))
            {
                UI.HUD.Notify(arrivalMessage);
            }

            SaveManager.Save(); // autosave on arrival: Continue puts you here
        }

        private static bool TryRestorePosition()
        {
            if (!SaveManager.RestorePositionPending) return false;
            SaveManager.RestorePositionPending = false;
            var d = SaveManager.Data;
            if (!d.hasPosition || d.scene != UnityEngine.SceneManagement.SceneManager.GetActiveScene().name) return false;
            var player = FindFirstObjectByType<FirstPersonController>();
            if (player == null) return false;
            player.Teleport(new Vector3(d.px, d.py + 0.05f, d.pz), d.yaw);
            SpawnPoint.Pending = null;
            SpawnPoint.Arrived = null;
            return true;
        }

        private static void PlaceAtSpawn()
        {
            string id = SpawnPoint.Pending;
            SpawnPoint.Pending = null;
            SpawnPoint.Arrived = id;
            if (string.IsNullOrEmpty(id)) return;
            foreach (var sp in FindObjectsByType<SpawnPoint>(FindObjectsSortMode.None))
            {
                if (sp.id != id) continue;
                var player = FindFirstObjectByType<FirstPersonController>();
                if (player) player.Teleport(sp.transform.position, sp.transform.eulerAngles.y);
                return;
            }
            Debug.LogWarning($"[Bootstrap] SpawnPoint '{id}' not found in scene.");
        }
    }
}
