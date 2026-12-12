using System.Collections.Generic;
using NightShift.SaveSystem;
using NightShift.Story;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace NightShift.Phone
{
    /// <summary>
    /// Delivers the StoryDatabase messages when their conditions hold (night, time, flags, scene).
    /// One per scene in [Managers]; state lives in the save file so nothing arrives twice.
    /// </summary>
    public class MessageDirector : MonoBehaviour
    {
        public static MessageDirector Instance { get; private set; }

        private static readonly Dictionary<string, float> pendingSince = new Dictionary<string, float>();
        private float nextCheck;
        private string scene;

        private void Awake() => Instance = this;
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            scene = SceneManager.GetActiveScene().name;
            EnsureHistory();
        }

        /// <summary>Old conversations that are already on the phone when the game starts.</summary>
        public static void EnsureHistory()
        {
            var db = StoryDatabase.Instance;
            foreach (var m in db.messages)
                if (m.history && !PhoneInbox.Has(m.id)) PhoneInbox.Add(m, false);
        }

        private void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + 0.5f;
            var db = StoryDatabase.Instance;
            int day = StoryClock.Day, now = StoryClock.NowDayMinute;
            foreach (var m in db.messages)
            {
                if (m.history || PhoneInbox.Has(LogId(m, day))) continue;
                if (!Due(m, day, now)) { pendingSince.Remove(m.id); continue; }
                if (!pendingSince.TryGetValue(m.id, out float since)) { pendingSince[m.id] = Time.time; since = Time.time; }
                if (Time.time - since < m.delay) continue;
                pendingSince.Remove(m.id);
                Deliver(m);
                break; // one per tick, so a burst doesn't stack notifications
            }
        }

        private bool Due(PhoneMessage m, int day, int now)
        {
            if (m.day > 0 ? day != m.day : day < m.minDay || day > m.maxDay) return false;
            if (m.dayMinute >= 0 && now < m.dayMinute) return false;
            if (now > m.untilMinute) return false;
            if (!string.IsNullOrEmpty(m.scene) && m.scene != scene) return false;
            if (!string.IsNullOrEmpty(m.requireFlag) && !SaveManager.HasFlag(StoryClock.Expand(m.requireFlag, day))) return false;
            if (!string.IsNullOrEmpty(m.requireFlag2) && !SaveManager.HasFlag(StoryClock.Expand(m.requireFlag2, day))) return false;
            if (!string.IsNullOrEmpty(m.forbidFlag) && SaveManager.HasFlag(StoryClock.Expand(m.forbidFlag, day))) return false;
            return true;
        }

        /// <summary>"Any night" messages repeat every night, so they are logged under a per-night id.</summary>
        private static bool Repeats(PhoneMessage m) => m.day == 0 && m.maxDay > m.minDay;
        private static string LogId(PhoneMessage m, int day) => Repeats(m) ? $"{m.id}@{day}" : m.id;

        private static void Deliver(PhoneMessage m)
        {
            int day = StoryClock.Day;
            if (Repeats(m))
            {
                var copy = JsonUtility.FromJson<PhoneMessage>(JsonUtility.ToJson(m));
                copy.id = LogId(m, day);
                PhoneInbox.Add(copy, true);
            }
            else PhoneInbox.Add(m, true);
            SaveManager.SetFlag($"msg_{LogId(m, day)}");
        }

        /// <summary>True while a message from this contact is "being typed" (conditions hold, delay running).</summary>
        public static bool IsTyping(string contact)
        {
            var db = StoryDatabase.Instance;
            foreach (var id in pendingSince.Keys)
            {
                var m = db.Get(id);
                if (m != null && m.contact == contact && m.delay > 1.5f) return true;
            }
            return false;
        }

        /// <summary>Delivers a message right now regardless of its conditions (story/horror scripts, tests).</summary>
        public static bool Send(string id)
        {
            var m = StoryDatabase.Instance.Get(id);
            if (m == null || PhoneInbox.Has(id)) return false;
            PhoneInbox.Add(m, true);
            SaveManager.SetFlag($"msg_{m.id}");
            return true;
        }
    }
}
