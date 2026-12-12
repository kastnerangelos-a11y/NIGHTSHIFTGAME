using System;
using System.Collections.Generic;
using NightShift.SaveSystem;
using NightShift.Story;

namespace NightShift.Phone
{
    /// <summary>Message storage on top of the save file: what has arrived, what is unread, replies.</summary>
    public static class PhoneInbox
    {
        public static event Action<PhoneLogEntry> Delivered;

        public static List<PhoneLogEntry> Log => SaveManager.Data.phoneLog;

        public static bool Has(string id)
        {
            foreach (var e in Log) if (e.id == id) return true;
            return false;
        }

        public static PhoneLogEntry Add(PhoneMessage m, bool notify)
        {
            var e = new PhoneLogEntry
            {
                id = m.id, contact = m.contact, text = m.text, fromMe = m.fromMe,
                read = m.history || m.fromMe,
                day = m.history ? 0 : StoryClock.Day, dayMinute = m.history ? 0 : StoryClock.NowDayMinute, stamp = m.historyStamp,
            };
            Log.Add(e);
            if (notify) Delivered?.Invoke(e);
            return e;
        }

        /// <summary>Message id without the per-night suffix ("marco_late@3" -> "marco_late").</summary>
        public static string BaseId(string id) { int i = id.IndexOf('@'); return i < 0 ? id : id.Substring(0, i); }

        /// <summary>Canned replies the player can still send to this message (null if none / already answered).</summary>
        public static string[] RepliesFor(PhoneLogEntry e)
        {
            if (e == null || e.fromMe || Replied(e.id)) return null;
            var m = StoryDatabase.Instance.Get(BaseId(e.id));
            return m != null && m.replies != null && m.replies.Length > 0 ? m.replies : null;
        }

        public static void Reply(PhoneLogEntry to, int index)
        {
            var m = StoryDatabase.Instance.Get(BaseId(to.id));
            if (m == null || m.replies == null || index < 0 || index >= m.replies.Length || Replied(to.id)) return;
            Log.Add(new PhoneLogEntry
            {
                id = $"{to.id}#r{index}", contact = to.contact, text = m.replies[index], fromMe = true, read = true,
                day = StoryClock.Day, dayMinute = StoryClock.NowDayMinute,
            });
            SaveManager.SetFlag($"reply_{to.id}");
            SaveManager.SetFlag($"reply_{to.id}_{index}");
        }

        public static bool Replied(string id) => SaveManager.HasFlag($"reply_{id}");

        public static int Unread(string contact = null)
        {
            int n = 0;
            foreach (var e in Log) if (!e.read && !e.fromMe && (contact == null || e.contact == contact)) n++;
            return n;
        }

        public static void MarkRead(string contact)
        {
            foreach (var e in Log) if (e.contact == contact) e.read = true;
        }

        public static List<PhoneLogEntry> Thread(string contact)
        {
            var list = new List<PhoneLogEntry>();
            foreach (var e in Log) if (e.contact == contact) list.Add(e);
            return list;
        }

        /// <summary>Contacts with at least one message, most recent conversation first.</summary>
        public static List<string> Threads()
        {
            var order = new List<string>();
            for (int i = Log.Count - 1; i >= 0; i--) if (!order.Contains(Log[i].contact)) order.Add(Log[i].contact);
            return order;
        }

        /// <summary>Time label for a message: "21:34" tonight, "Gestern", weekday, or the history stamp.</summary>
        public static string Stamp(PhoneLogEntry e)
        {
            if (e.day == 0) return string.IsNullOrEmpty(e.stamp) ? "" : e.stamp;
            int now = StoryClock.Day;
            if (e.day == now) return StoryClock.Clock(e.dayMinute);
            if (e.day == now - 1) return "Yesterday";
            return StoryClock.ShortDay(StoryClock.NightDate(e.day));
        }
    }
}
