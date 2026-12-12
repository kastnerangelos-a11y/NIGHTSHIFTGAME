using System.Text;
using NightShift.Core;
using NightShift.Phone;
using NightShift.SaveSystem;
using NightShift.Shift;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Story
{
    /// <summary>
    /// The daily loop as state: what the player should probably do next (one quiet line on the HUD)
    /// and the "before the shift" checklist the phone shows.
    /// wake -> phone -> keys/wallet -> work clothes -> lights -> leave -> walk -> clock in -> shift -> walk home -> eat -> sleep
    /// </summary>
    public static class Routine
    {
        public static string Scene => SceneManager.GetActiveScene().name;
        public static int Night => GameClock.Instance != null ? GameClock.Instance.Day : 1;
        public static bool ClockedIn => SaveManager.HasFlag($"night{Night}_clockin");
        public static bool ClockedOut => SaveManager.HasFlag($"night{Night}_clockout");

        /// <summary>Set by the apartment while it is loaded: are any lights still on?</summary>
        public static System.Func<bool> AnyApartmentLightOn;

        public static float DistanceTo(Vector2 xz)
        {
            var cam = Camera.main;
            if (cam == null) return -1f;
            var p = cam.transform.position;
            return Vector2.Distance(new Vector2(p.x, p.z), xz);
        }

        public static string Objective()
        {
            string scene = Scene;
            var shift = ShiftManager.Instance;
            var map = PhoneMapInfo.Instance;

            if (ClockedOut) return scene == "Village" ? "" : "Sleep";
            if (ClockedIn)
            {
                if (shift != null && shift.CurrentTask != null) return shift.CurrentTaskLine;
                return scene == "Apartment" ? "Your shift is running. Go back to the Rigiblick." : "Shift running";
            }

            // the flat is only the way out: keys, door, go
            if (scene == "Apartment")
                return Belongings.Has(Belongings.Keys) ? "Leave for work  ·  shift at 22:00" : "Take your keys (bowl by the front door)";
            if (scene == "Village")
            {
                if (map != null)
                {
                    float d = DistanceTo(map.station);
                    if (d >= 0 && d < 35f) return "Clock in at the time clock in the office";
                    return $"Go to the Rigiblick, west on Luzernerstrasse (or take the scooter)  ·  {Metres(d)}";
                }
                return "Go to the Rigiblick, west on Luzernerstrasse";
            }
            return "";
        }

        public static string Metres(float d) => d < 0 ? "" : d < 1000f ? $"{Mathf.RoundToInt(d / 10f) * 10} m" : $"{d / 1000f:F1} km";

        /// <summary>Phone "Schicht" app: before the shift a checklist, during it the task list, after it the summary.</summary>
        public static string ChecklistText()
        {
            var sb = new StringBuilder();
            var shift = ShiftManager.Instance;
            if (ClockedIn && shift != null) return shift.TaskText;
            if (ClockedOut) return "<b>Shift over.</b>\n\nGo home. Sleep.";

            sb.Append("<b>Before the shift</b>\n<color=#8a8f86>Night ").Append(Night).Append("  ·  22:00 – 06:00</color>\n\n");
            Line(sb, Belongings.Has(Belongings.Keys), "Keys  <color=#8a8f86>(flat + office)</color>");
            Line(sb, Scene != "Apartment", "Leave the flat");
            Line(sb, false, "Clock in at the Rigiblick by 22:00");
            return sb.ToString();
        }

        private static void Line(StringBuilder sb, bool done, string text) =>
            sb.Append(done ? "<color=#7f9a72>[x]</color>  <color=#7d7f78>" : "[  ]  <color=#d8d6cc>").Append(text).Append("</color>\n");
    }
}
