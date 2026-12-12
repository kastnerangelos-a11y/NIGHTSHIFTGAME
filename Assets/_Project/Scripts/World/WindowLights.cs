using NightShift.Story;
using UnityEngine;

namespace NightShift.World
{
    /// <summary>
    /// Lit windows in the village that follow people's evenings: most go dark between half past nine and
    /// half past one, a few TVs flicker blue until late, one or two night owls never sleep, and from five
    /// the early risers switch on their kitchens. Every window has its own seeded habits that vary a
    /// little from night to night. The glow quads are baked by the village builder onto real dark windows.
    /// </summary>
    public class WindowLights : MonoBehaviour
    {
        [SerializeField] private Renderer[] windows;
        [SerializeField] private Material warm, cool, tvA, tvB, dim;

        private enum Habit { Evening, Tv, NightOwl, EarlyRiser, LateReturn }
        private Habit[] habit;
        private int[] onAt, offAt;
        private int lastDay = -1;
        private float next;
        private Color tvBase;

        public int LitCount { get; private set; }

        private void Start()
        {
            int n = windows != null ? windows.Length : 0;
            habit = new Habit[n]; onAt = new int[n]; offAt = new int[n];
            if (tvA) tvBase = tvA.GetColor("_EmissionColor");
            Plan(StoryClock.Day);
            Apply();
        }

        private void Plan(int day)
        {
            lastDay = day;
            for (int i = 0; i < habit.Length; i++)
            {
                var r = new System.Random(i * 7919 + 17);
                double h = r.NextDouble();
                habit[i] = h < 0.56 ? Habit.Evening : h < 0.72 ? Habit.Tv : h < 0.755 ? Habit.NightOwl : h < 0.93 ? Habit.EarlyRiser : Habit.LateReturn;
                int baseOn = 360 - 30 + r.Next(60), baseOff;
                switch (habit[i])
                {
                    case Habit.Evening: baseOff = 570 + r.Next(240); break;               // 21:30 – 01:30
                    case Habit.Tv: baseOff = 600 + r.Next(170); break;                    // 22:00 – 00:50
                    case Habit.NightOwl: baseOff = 1140; break;                            // all night
                    case Habit.EarlyRiser: baseOn = 1020 + r.Next(90); baseOff = 1170; break; // 05:00 – 07:30
                    default: baseOn = 660 + r.Next(120); baseOff = baseOn + 20 + r.Next(40); break; // somebody coming home late
                }
                // a little different every night; some nights nobody is home at all
                var d = new System.Random(i * 104729 + day * 31);
                int jitter = d.Next(-25, 26);
                bool away = d.NextDouble() < 0.12;
                onAt[i] = away ? 9999 : baseOn + jitter;
                offAt[i] = away ? 0 : baseOff + jitter;
            }
        }

        private void Update()
        {
            // TV flicker: two out-of-phase shared materials
            float t = Time.time;
            if (tvA) tvA.SetColor("_EmissionColor", tvBase * (0.55f + 0.45f * Mathf.PerlinNoise(t * 2.3f, 0.3f)));
            if (tvB) tvB.SetColor("_EmissionColor", tvBase * (0.5f + 0.5f * Mathf.PerlinNoise(t * 3.1f, 7.7f)));
            if (t < next) return;
            next = t + 2f;
            if (StoryClock.Day != lastDay) Plan(StoryClock.Day);
            Apply();
        }

        private void Apply()
        {
            int dm = StoryClock.NowDayMinute;
            int lit = 0;
            for (int i = 0; i < windows.Length; i++)
            {
                var w = windows[i];
                if (w == null) continue;
                bool on = dm >= onAt[i] && dm < offAt[i];
                if (on != w.enabled) w.enabled = on;
                if (!on) continue;
                lit++;
                Material m;
                switch (habit[i])
                {
                    case Habit.Tv: m = dm > 540 ? (i % 2 == 0 ? tvA : tvB) : warm; break;       // TV on after 21:00
                    case Habit.NightOwl: m = dm > 720 ? cool : warm; break;
                    case Habit.EarlyRiser: m = cool; break;
                    case Habit.LateReturn: m = dim; break;
                    default: m = dm > offAt[i] - 40 ? dim : warm; break;                         // bedside lamp before sleep
                }
                if (m && w.sharedMaterial != m) w.sharedMaterial = m;
            }
            LitCount = lit;
        }
    }
}
