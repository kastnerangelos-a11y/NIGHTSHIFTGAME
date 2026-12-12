using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Apartment
{
    /// <summary>Wall/alarm clock: tells the time and how long until the shift.</summary>
    public class ClockInteractable : Interactable
    {
        [SerializeField] private int shiftStartHour = 22;
        public override string Prompt => "Check the time";

        public override void Interact(PlayerInteractor interactor)
        {
            var c = GameClock.Instance;
            if (c == null) return;
            int nowMin = c.Hour * 60 + c.Minute;
            int diff = (shiftStartHour * 60 - nowMin + 1440) % 1440;
            string msg = diff <= 600
                ? $"{c.TimeString}. Shift starts in {diff / 60}h {diff % 60:00}m."
                : $"{c.TimeString}. Night {c.Day}.";
            HUD.Notify(msg);
        }
    }
}

