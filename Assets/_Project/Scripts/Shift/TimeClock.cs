using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>Stempeluhr in the office. Clock in from 21:30, clock out from 06:00. Shows the time on its display.</summary>
    public class TimeClock : Interactable
    {
        [SerializeField] private TextMesh display;

        public override string Prompt
        {
            get
            {
                var s = ShiftManager.Instance;
                if (s == null) return "Time clock";
                if (s.CanClockIn) return "Clock in";
                if (s.CanClockOut) return "Clock out";
                if (s.ClockedOut) return "Time clock (shift over)";
                return s.ClockedIn ? "Time clock (clocked in)" : "Clock in (from 21:30)";
            }
        }

        public override void Interact(PlayerInteractor interactor)
        {
            var s = ShiftManager.Instance;
            if (s == null) return;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.7f, 0f);
            if (s.CanClockIn) { SFX.Play(ProceduralAudio.Beep(), transform.position, 0.5f, 0f); s.ClockIn(); }
            else if (s.CanClockOut) { SFX.Play(ProceduralAudio.Beep(), transform.position, 0.5f, 0f); s.ClockOut(); }
            else if (s.ClockedOut) HUD.Notify("You already clocked out. Go home.");
            else if (s.ClockedIn) HUD.Notify($"Clocked in. {Mathf.CeilToInt((ShiftManager.ShiftLengthMinutes - ShiftManager.ShiftMinutes) / 60f)} hour(s) to go.");
            else HUD.Notify("The display just blinks: --:--. Too early. You can clock in from 21:30.");
        }

        private void Update()
        {
            if (display == null || GameClock.Instance == null) return;
            var s = ShiftManager.Instance;
            string state = s == null ? "" : s.ClockedOut ? "OUT" : s.ClockedIn ? "IN" : "---";
            display.text = $"{GameClock.Instance.TimeString}\n{state}";
        }
    }
}
