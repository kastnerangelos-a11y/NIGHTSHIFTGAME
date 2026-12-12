using System;
using System.Collections.Generic;
using System.Text;
using NightShift.Core;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    public class ShiftTask
    {
        public string id, title;
        public int target = 1, progress;
        public bool hidden;          // revealed later in the night
        public bool Done => progress >= target;
    }

    /// <summary>
    /// The night shift at the Rigiblick station (22:00-06:00): clock-in/out, task list, customer tally,
    /// timed messages from the boss. Progress lives in static state for the session so it survives
    /// walking home and back; clock-in/out are also written to the save file as story flags.
    /// </summary>
    public class ShiftManager : MonoBehaviour
    {
        public static ShiftManager Instance { get; private set; }

        public const int ShiftStartMinute = 22 * 60;
        public const int ShiftLengthMinutes = 8 * 60;

        // Session state (keyed by day so a new night starts fresh)
        private static int stateDay = -1, stateSession = -1;
        private static List<ShiftTask> tasks;
        private static bool clockedIn, clockedOut, arrived;
        private static int served, walkedOut, customerTotal;
        private static readonly HashSet<string> firedMessages = new HashSet<string>();

        public event Action<string> TaskCompleted;

        public bool ClockedIn => clockedIn;
        public bool ClockedOut => clockedOut;
        public int Served => served;
        public int WalkedOut => walkedOut;
        public int Day => GameClock.Instance != null ? GameClock.Instance.Day : 1;

        /// <summary>Minutes since 22:00 (negative before the shift, 480 = 06:00).</summary>
        public static float ShiftMinutes
        {
            get
            {
                float m = GameClock.Instance != null ? GameClock.Instance.Minutes : 18 * 60;
                return m >= 12 * 60 ? m - ShiftStartMinute : m + 24 * 60 - ShiftStartMinute;
            }
        }

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            if (GameClock.Instance != null) GameClock.Instance.MinuteChanged -= OnMinute;
        }

        private void Start()
        {
            // Start (not Awake): GameBootstrap has loaded the save by now, so Day is correct.
            if (stateDay != Day || tasks == null || stateSession != SaveManager.SessionId) ResetForNight();
            if (GameClock.Instance != null) GameClock.Instance.MinuteChanged += OnMinute;
            RefreshHud();
        }

        private void ResetForNight()
        {
            stateDay = Day;
            stateSession = SaveManager.SessionId;
            clockedIn = SaveManager.HasFlag($"night{Day}_clockin");
            clockedOut = SaveManager.HasFlag($"night{Day}_clockout");
            arrived = clockedIn;
            served = walkedOut = 0;
            firedMessages.Clear();
            customerTotal = CustomerSpawner.ScheduleCount(Day);
            tasks = new List<ShiftTask>
            {
                new ShiftTask { id = "arrive",   title = "Walk to the Rigiblick station (west on Luzernerstrasse)" },
                new ShiftTask { id = "clockin",  title = "Clock in at the time clock in the office" },
                new ShiftTask { id = "handover", title = "Read the handover note on the office desk" },
                new ShiftTask { id = "restock",  title = "Restock the empty shelf sections", target = 4 },
                new ShiftTask { id = "coffee",   title = "Refill the coffee machine (beans in storage)" },
                new ShiftTask { id = "spill",    title = "Mop up the spill by the drinks fridges" },
                new ShiftTask { id = "trash",    title = "Empty the forecourt bins into the container", target = 2 },
                new ShiftTask { id = "serve",    title = "Serve customers", target = Mathf.Max(1, customerTotal) },
                new ShiftTask { id = "count",    title = "Count the till (after 03:00, no customers in the shop)", hidden = true },
                new ShiftTask { id = "clockout", title = "Clock out at 06:00", hidden = true },
            };
            if (clockedIn) { Get("arrive").progress = 1; Get("clockin").progress = 1; }
        }

        public ShiftTask Get(string id) => tasks.Find(t => t.id == id);
        public IReadOnlyList<ShiftTask> Tasks => (IReadOnlyList<ShiftTask>)tasks ?? Array.Empty<ShiftTask>();
        public bool IsDone(string id) { var t = Get(id); return t != null && t.Done; }

        public void Progress(string id, int amount = 1)
        {
            var t = Get(id);
            if (t == null || t.Done) return;
            t.progress = Mathf.Min(t.target, t.progress + amount);
            t.hidden = false;
            if (t.Done)
            {
                TaskCompleted?.Invoke(id);
                SaveManager.CompleteTask($"night{Day}_{id}");
            }
            RefreshHud();
        }

        // ---------------------------------------------------------------- shift events

        public void PlayerArrived()
        {
            if (arrived) return;
            arrived = true;
            Progress("arrive");
            if (!clockedIn) HUD.Notify("The Rigiblick. Fluorescent white, humming. Go behind the counter, through the staff door, and clock in at the office.");
        }

        public bool CanClockIn => !clockedIn && ShiftMinutes >= -60 && ShiftMinutes < ShiftLengthMinutes;
        public bool CanClockOut => clockedIn && !clockedOut && ShiftMinutes >= ShiftLengthMinutes;

        public void ClockIn()
        {
            if (clockedIn) return;
            clockedIn = true;
            if (!arrived) PlayerArrived();
            SaveManager.SetFlag($"night{Day}_clockin");
            Progress("clockin");
            if (ShiftMinutes > 10) HUD.Notify($"Clocked in at {GameClock.Instance?.TimeString}. Late. Marco will see it on the printout.");
            else HUD.Notify($"Clocked in at {GameClock.Instance?.TimeString}. Shift started: 22:00 to 06:00. Read Sandra's handover note on the desk.");
            SaveManager.Save();
        }

        public void ClockOut()
        {
            if (!CanClockOut) return;
            clockedOut = true;
            Progress("clockout");
            SaveManager.SetFlag($"night{Day}_clockout");
            int open = 0;
            foreach (var t in tasks) if (!t.Done && !t.hidden && t.id != "clockout") open++;
            string summary = $"Shift over. {served} served" + (walkedOut > 0 ? $", {walkedOut} walked out" : "") + (open > 0 ? $", {open} task(s) left for the day shift." : ". Everything done.");
            HUD.Notify(summary);
            SaveManager.Save();
            if (ClockedOutAt != null) ClockedOutAt(Day);   // the last night ends here (EndingDirector)
            else HUD.Notify("Go home. Sleep.");
        }

        /// <summary>Raised when the player clocks out (night number). If anyone listens, they decide what happens next.</summary>
        public static event System.Action<int> ClockedOutAt;

        public void CustomerServed() { served++; Progress("serve"); }

        public void CustomerWalkedOut()
        {
            walkedOut++;
            var t = Get("serve");
            if (t != null && !t.Done) { t.progress = Mathf.Min(t.target, t.progress + 1); if (t.Done) TaskCompleted?.Invoke("serve"); }
            RefreshHud();
        }

        private void OnMinute(int h, int m)
        {
            float sm = ShiftMinutes;
            // Marco's "where are you?" texts come through the phone now (StoryDatabase: marco_late / marco_late2)
            if (sm >= 300) Once("reveal_count", () => { var t = Get("count"); if (t != null) { t.hidden = false; HUD.Notify("03:00. Time to count the till."); } });
            if (sm >= ShiftLengthMinutes && clockedIn) Once("reveal_out", () => { var t = Get("clockout"); if (t != null) { t.hidden = false; HUD.Notify("06:00. The sky over the Rigi is turning grey. You can clock out."); } });
            RefreshHud();
        }

        private static void Once(string key, Action a) { if (firedMessages.Add(key)) a(); }

        /// <summary>First open task (what the HUD objective line shows during the shift).</summary>
        public ShiftTask CurrentTask
        {
            get
            {
                if (tasks == null || clockedOut) return null;
                foreach (var t in tasks)
                {
                    if (t.hidden || t.Done) continue;
                    if (t.id == "arrive" && clockedIn) continue;
                    if (t.id == "serve") continue;          // customers come when they come
                    return t;
                }
                return null;
            }
        }

        public string CurrentTaskLine
        {
            get
            {
                var t = CurrentTask;
                if (t == null) return clockedIn && !clockedOut ? "Mind the counter until 06:00" : "";
                return t.target > 1 ? $"{t.title}  ({t.progress}/{t.target})" : t.title;
            }
        }

        /// <summary>Full task list for the phone's "Schicht" app.</summary>
        public string TaskText { get; private set; } = "";

        public void RefreshHud()
        {
            if (tasks == null) return;
            if (clockedOut) { TaskText = $"<b>Night {Day} · done</b>\n\n{served} served" + (walkedOut > 0 ? $", {walkedOut} left without being served" : "") + ".\n\nGo home. Sleep."; return; }
            var sb = new StringBuilder();
            sb.Append("<b>Rigiblick · Night ").Append(Day).Append("</b>\n<color=#8a8f86>22:00 – 06:00").Append(clockedIn ? "  ·  clocked in" : "").Append("</color>\n\n");
            foreach (var t in tasks)
            {
                if (t.hidden) continue;
                if (t.id == "arrive" && clockedIn) continue;
                string box = t.Done ? "<color=#7f9a72>[x]</color>  " : "[  ]  ";
                string col = t.Done ? "<color=#7d7f78>" : "<color=#d8d6cc>";
                sb.Append(box).Append(col).Append(t.title);
                if (t.target > 1) sb.Append($"  ({t.progress}/{t.target})");
                if (t.id == "serve" && walkedOut > 0) sb.Append($"  - {walkedOut} walked out");
                sb.Append("</color>\n");
            }
            TaskText = sb.ToString();
        }
    }
}
