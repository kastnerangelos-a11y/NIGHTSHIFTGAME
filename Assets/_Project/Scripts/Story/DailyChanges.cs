using System.Collections.Generic;
using NightShift.Core;

namespace NightShift.Story
{
    /// <summary>
    /// Familiarity horror: small things that are different each night (keys moved, a wet jacket, the map...).
    /// Authored per night in the StoryDatabase; after the authored nights a seeded draw from the pool.
    /// </summary>
    public static class DailyChanges
    {
        private static int cachedDay = -1;
        private static List<string> cached;

        public static List<string> For(int day)
        {
            if (day == cachedDay && cached != null) return cached;
            var db = StoryDatabase.Instance;
            var list = new List<string>();
            bool authored = false;
            foreach (var c in db.changes)
                if (c.day == day) { authored = true; if (c.keys != null) list.AddRange(c.keys); }
            if (!authored && day > 4 && db.randomChangePool.Count > 0)
            {
                var pool = new List<string>(db.randomChangePool);
                var r = new System.Random(day * 4099);
                int n = System.Math.Min(pool.Count, 3 + (day > 7 ? 1 : 0));
                for (int i = 0; i < n; i++) { int k = r.Next(pool.Count); list.Add(pool[k]); pool.RemoveAt(k); }
            }
            cachedDay = day; cached = list;
            return list;
        }

        public static bool IsActive(string key) => For(GameClock.Instance != null ? GameClock.Instance.Day : 1).Contains(key);
        public static bool IsActive(string key, int day) => For(day).Contains(key);

        /// <summary>Forget the cache (new game, tests).</summary>
        public static void Reset() { cachedDay = -1; cached = null; }
    }
}
