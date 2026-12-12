using System.Collections;
using NightShift.Core;
using NightShift.Player;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Story
{
    /// <summary>
    /// Chapter flow: the chapter card at the start of each night (new game, after sleeping, chapter select),
    /// chapter checkpoints, and the hand-off to the opening sequence on a new game.
    /// Lives in [Managers] of the Apartment and Village scenes.
    /// </summary>
    public class StoryFlow : MonoBehaviour
    {
        public static StoryFlow Instance { get; private set; }
        /// <summary>True while a chapter card / scripted intro owns the screen (GameBootstrap skips its greeting).</summary>
        public static bool HandlesGreeting { get; private set; }
        public static bool InIntro { get; private set; }

        public const int LastNight = 5;
        public const float WakeMinute = 21 * 60;

        /// <summary>Set by GoHome: the Apartment that loads next starts the next night (card, wake-up).</summary>
        public static bool PendingWake;

        private void Awake()
        {
            Instance = this;
            HandlesGreeting = false;
            if (SceneManager.GetActiveScene().name != "Apartment") return;
            if (PendingWake) { HandlesGreeting = true; return; }
            // decided before GameBootstrap.Start runs (Awake always precedes Start)
            var peek = SaveManager.RestorePositionPending ? null : SaveManager.Peek();
            bool newGame = peek == null || (peek.storyFlags != null && !peek.storyFlags.Contains("chapter1_card"));
            if (SaveManager.ChapterReplay > 0 || (newGame && !SaveManager.RestorePositionPending)) HandlesGreeting = true;
        }

        private void OnDestroy() { if (Instance == this) { Instance = null; HandlesGreeting = false; InIntro = false; } }

        private IEnumerator Start()
        {
            if (!HandlesGreeting) yield break;
            yield return null; // let GameBootstrap load the save and place the player

            int night = SaveManager.ChapterReplay > 0 ? SaveManager.ChapterReplay : (GameClock.Instance != null ? GameClock.Instance.Day : 1);
            bool replay = SaveManager.ChapterReplay > 0;
            bool woke = PendingWake;
            PendingWake = false;
            SaveManager.ChapterReplay = 0;
            yield return BeginNight(night, firstTime: !replay && !woke && night == 1);
        }

        /// <summary>
        /// After clocking out (nights 1-4): no walk home, no events at home. A short fade, the next evening, the flat.
        /// </summary>
        public static IEnumerator GoHome()
        {
            var player = FindFirstObjectByType<FirstPersonController>();
            if (player) player.SetInputEnabled(false);
            yield return new WaitForSeconds(2.5f);
            yield return HUD.Fade(1f, 2f);
            HUD.Notify("You ride home through the grey morning. You sleep until it is dark again.");
            yield return new WaitForSeconds(3f);
            GameClock.Instance?.SleepUntil(18);
            Belongings.Leave(Belongings.Keys);   // back in the bowl by the door
            DailyChanges.Reset();
            PendingWake = true;
            SpawnPoint.Pending = "Wake";
            SaveManager.Save();
            SceneManager.LoadSceneAsync("Apartment");
        }

        /// <summary>Called after sleeping (Bed) with the new night, and on new game / chapter select.</summary>
        public IEnumerator BeginNight(int night, bool firstTime)
        {
            InIntro = true;
            var player = FindFirstObjectByType<FirstPersonController>();
            if (player) player.SetInputEnabled(false);
            Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false;
            GameClock.Instance?.SetRunning(false);
            // every evening starts at 21:00: enough time to get to the Rigiblick, no time to kill at home
            if (GameClock.Instance != null) GameClock.Instance.Load(night, WakeMinute);
            HUD.ObjectiveHidden = true;

            SaveManager.SetFlag($"chapter{night}_card");
            SaveManager.SaveChapterCheckpoint(night);
            SaveManager.Save();

            if (night <= LastNight)
            {
                StartCoroutine(BlackUnderCard());
                yield return ChapterCard.Play(night, "21:00");
            }

            if (firstTime && OpeningSequence.Instance != null)
                yield return OpeningSequence.Instance.Play();
            else
            {
                yield return HUD.Fade(0f, 2.2f);
                if (player) player.SetInputEnabled(true);
                HUD.Notify(WakeLine(night));
            }

            GameClock.Instance?.SetRunning(true);
            HUD.ObjectiveHidden = false;
            InIntro = false;
        }

        /// <summary>The scene behind the card goes black (HUD's own fade-in from scene load may still be running).</summary>
        private static IEnumerator BlackUnderCard()
        {
            for (float t = 0; t < 3.4f; t += Time.unscaledDeltaTime) yield return null;
            yield return HUD.Fade(1f, 0.05f);
        }

        private static string WakeLine(int night)
        {
            switch (night)
            {
                case 1: return "21:00. Your shift at the Rigiblick starts at 22:00.";
                case 2: return "21:00. You slept through the whole day. Again. Keys, then go.";
                case 3: return "21:00. Your head hurts. The rain hasn't stopped. Keys, then go.";
                case 4: return "21:00. You don't remember coming home. Keys, then go.";
                default: return "21:00. The last night of the week. Keys, then go.";
            }
        }
    }
}
