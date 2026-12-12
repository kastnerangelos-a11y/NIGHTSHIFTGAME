using System;
using NightShift.Core;

namespace NightShift.Story
{
    /// <summary>
    /// Calendar for the story. Night 1 is Monday 7 December 2026; a "night" runs from waking up (18:00)
    /// until you sleep the next morning, so after midnight the calendar date is one day later.
    /// </summary>
    public static class StoryClock
    {
        public static readonly DateTime FirstNight = new DateTime(2026, 12, 7);

        private static readonly string[] DayNames = { "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday" };
        private static readonly string[] DayShort = { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
        private static readonly string[] Months = { "January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December" };

        public static int Day => GameClock.Instance != null ? GameClock.Instance.Day : 1;
        public static float Minutes => GameClock.Instance != null ? GameClock.Instance.Minutes : 18 * 60;

        /// <summary>Minutes since 12:00 of the night's evening (18:00 = 360, 00:00 = 720, 06:00 = 1080).</summary>
        public static int DayMinute(float minutes) => (int)(minutes >= 12 * 60 ? minutes - 12 * 60 : minutes + 12 * 60);
        public static int NowDayMinute => DayMinute(Minutes);

        /// <summary>Calendar date of night <paramref name="day"/> at the given clock time.</summary>
        public static DateTime Date(int day, float minutes)
        {
            var d = FirstNight.AddDays(day - 1);
            if (minutes < 12 * 60) d = d.AddDays(1);
            return d;
        }

        public static DateTime Today => Date(Day, Minutes);
        public static DateTime NightDate(int day) => FirstNight.AddDays(day - 1);

        public static string LongDate(DateTime d) => $"{DayNames[(int)d.DayOfWeek]}, {d.Day}. {Months[d.Month - 1]}";
        public static string ShortDay(DateTime d) => DayShort[(int)d.DayOfWeek];
        public static string ShortDate(DateTime d) => $"{DayShort[(int)d.DayOfWeek]} {d.Day}.{d.Month}.";

        public static string Clock(int dayMinute)
        {
            int m = (dayMinute + 12 * 60) % (24 * 60);
            return $"{m / 60:00}:{m % 60:00}";
        }

        public static string Expand(string flag, int day) => string.IsNullOrEmpty(flag) ? flag : flag.Replace("{d}", day.ToString());
    }
}
