using System.Collections;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>
    /// Sleep: only allowed in the morning after a shift (or when exhausted late at night).
    /// Fades out, advances the day, saves, fades in.
    /// </summary>
    public class Bed : Interactable
    {
        [SerializeField] private int wakeHour = 18;
        [SerializeField] private Transform wakePoint;
        [Tooltip("Debug: allow sleeping at any hour.")]
        [SerializeField] private bool allowAnyTime = false;

        private bool sleeping;

        public override string Prompt => CanSleepNow ? "Sleep until evening" : "Lie down (not tired yet)";

        /// <summary>After the shift (clocked out tonight), or any time between 05:00 and 12:00.</summary>
        private bool CanSleepNow
        {
            get
            {
                if (allowAnyTime) return true;
                var c = GameClock.Instance;
                if (c == null) return true;
                if (SaveManager.HasFlag($"night{c.Day}_clockout")) return true;
                return c.Hour >= 5 && c.Hour < 12;
            }
        }

        public override bool CanInteract(PlayerInteractor interactor) => !sleeping;

        public override void Interact(PlayerInteractor interactor)
        {
            if (!CanSleepNow)
            {
                var c = GameClock.Instance;
                HUD.Notify(c != null && (c.Hour >= 18 || c.Hour < 5)
                    ? "You stare at the ceiling. The shift starts at 22:00. You can't sleep now."
                    : "You lie down for a minute. Not tired. Not yet.");
                return;
            }
            StartCoroutine(Sleep(interactor));
        }

        private IEnumerator Sleep(PlayerInteractor interactor)
        {
            sleeping = true;
            interactor.Controller.SetInputEnabled(false);
            yield return HUD.Fade(1f, 1.5f);
            // the phone goes on the charger on the nightstand; the work clothes back over the chair
            if (Story.Belongings.Has(Story.Belongings.Phone))
            {
                Story.Belongings.Leave(Story.Belongings.Phone);
                foreach (var p in FindObjectsByType<Story.BelongingPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) p.Refresh();
            }
            if (Phone.PhoneUI.IsOpen) Phone.PhoneUI.Instance.Close();
            GameClock.Instance?.SleepUntil(wakeHour);
            Story.DailyChanges.Reset();
            foreach (var w in FindObjectsByType<Story.WorkClothes>(FindObjectsSortMode.None)) w.Refresh();
            foreach (var f in FindObjectsByType<Story.FamiliarityProp>(FindObjectsInactive.Include, FindObjectsSortMode.None)) f.Apply(Story.DailyChanges.IsActive(f.changeKey));
            foreach (var p in FindObjectsByType<Story.BelongingPickup>(FindObjectsInactive.Include, FindObjectsSortMode.None)) p.Refresh();
            if (wakePoint) interactor.Controller.Teleport(wakePoint.position, wakePoint.eulerAngles.y);
            SaveManager.Save();
            yield return new WaitForSeconds(1.2f);
            int day = GameClock.Instance != null ? GameClock.Instance.Day : 1;
            if (Story.StoryFlow.Instance != null)
            {
                yield return Story.StoryFlow.Instance.BeginNight(day, false);   // chapter card, checkpoint, fade in
            }
            else
            {
                HUD.ShowTitleCard($"NIGHT {day}");
                yield return HUD.Fade(0f, 2.5f);
                interactor.Controller.SetInputEnabled(true);
            }
            sleeping = false;
        }
    }
}
