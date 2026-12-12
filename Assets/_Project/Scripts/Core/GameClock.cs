using System;
using UnityEngine;

namespace NightShift.Core
{
    /// <summary>
    /// In-game clock. Time is stored as minutes since midnight of the current day.
    /// One real second = minutesPerRealSecond in-game minutes.
    /// </summary>
    public class GameClock : MonoBehaviour
    {
        public static GameClock Instance { get; private set; }

        [SerializeField] private int day = 1;
        [SerializeField, Range(0, 1439)] private float minutes = 18 * 60 + 30; // 18:30, wake-up before the shift
        [SerializeField] private float minutesPerRealSecond = 0.5f;
        [SerializeField] private bool running = true;

        public int Day => day;
        public float Minutes => minutes;
        public int Hour => Mathf.FloorToInt(minutes / 60f) % 24;
        public int Minute => Mathf.FloorToInt(minutes) % 60;
        public string TimeString => $"{Hour:00}:{Minute:00}";

        /// <summary>Fired once per in-game minute.</summary>
        public event Action<int, int> MinuteChanged;
        public event Action<int> DayChanged;

        private int lastMinute = -1;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        private void Update()
        {
            if (!running) return;
            minutes += minutesPerRealSecond * Time.deltaTime;
            if (minutes >= 1440f) { minutes -= 1440f; }

            int m = Mathf.FloorToInt(minutes);
            if (m != lastMinute)
            {
                lastMinute = m;
                MinuteChanged?.Invoke(Hour, Minute);
            }
        }

        public void SetRunning(bool value) => running = value;

        /// <summary>Advance to the next day at the given hour (used by sleeping).</summary>
        public void SleepUntil(int hour)
        {
            day++;
            minutes = hour * 60f;
            DayChanged?.Invoke(day);
            MinuteChanged?.Invoke(Hour, Minute);
        }

        public void Load(int savedDay, float savedMinutes)
        {
            day = Mathf.Max(1, savedDay);
            minutes = Mathf.Repeat(savedMinutes, 1440f);
        }
    }
}
