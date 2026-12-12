using NightShift.Story;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// Small things on the way to work that are different every night: which cars are parked where, a bike
    /// against a fence, the Kehricht bags out on collection night, a light left on in a car. Each item is
    /// shown or hidden by a seeded roll per night, so a night always looks the same when you reload it.
    /// </summary>
    public class DailyVariant : MonoBehaviour
    {
        [SerializeField] private GameObject[] items;
        [SerializeField, Range(0, 1)] private float chance = 0.5f;
        [Tooltip("-1 = any night. Otherwise only on nights whose date is this weekday (0 = Sunday).")]
        [SerializeField] private int onlyWeekday = -1;
        [SerializeField] private int salt;

        private int day = -1;

        private void Start() => Apply();

        private void Update()
        {
            if (Time.frameCount % 60 == 0 && StoryClock.Day != day) Apply();
        }

        private void Apply()
        {
            day = StoryClock.Day;
            bool weekdayOk = onlyWeekday < 0 || (int)StoryClock.NightDate(day).DayOfWeek == onlyWeekday;
            if (items == null) return;
            for (int i = 0; i < items.Length; i++)
            {
                if (items[i] == null) continue;
                var r = new System.Random(day * 7349 + salt * 131 + i * 17);
                items[i].SetActive(weekdayOk && r.NextDouble() < chance);
            }
        }
    }
}
