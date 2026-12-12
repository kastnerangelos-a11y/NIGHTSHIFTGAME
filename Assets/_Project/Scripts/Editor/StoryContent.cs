using System.Collections.Generic;
using NightShift.Story;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Writes Resources/StoryDatabase.asset: contacts, every phone message, the work schedule and the
    /// familiarity changes per night. Text is English; Swiss flavour stays in names, places and a few words.
    /// Day minutes: 18:00 = 360, 21:00 = 540, 22:00 = 600, 00:00 = 720, 03:00 = 900, 06:00 = 1080.
    /// </summary>
    public static class StoryContent
    {
        public const string AssetPath = "Assets/_Project/Resources/StoryDatabase.asset";

        [MenuItem("Night Shift/Build Story Database")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Project/Resources")) AssetDatabase.CreateFolder("Assets/_Project", "Resources");
            var db = AssetDatabase.LoadAssetAtPath<StoryDatabase>(AssetPath);
            if (db == null) { db = ScriptableObject.CreateInstance<StoryDatabase>(); AssetDatabase.CreateAsset(db, AssetPath); }

            db.contacts = Contacts();
            db.messages = Messages();
            db.schedule = Schedule();
            // Focused restructure: the flat never changes. Everything strange happens at the Rigiblick.
            db.changes = new List<DailyChange>
            {
                new DailyChange { day = 1, keys = new string[0] },
                new DailyChange { day = 2, keys = new string[0] },
                new DailyChange { day = 3, keys = new[] { "photo_at_station" } },
                new DailyChange { day = 4, keys = new[] { "mug_at_station", "photo_at_station" } },
                new DailyChange { day = 5, keys = new[] { "mug_at_station" } },
            };
            db.randomChangePool = new List<string> { "photo_at_station", "mug_at_station" };
            EditorUtility.SetDirty(db);
            AssetDatabase.SaveAssets();
            Debug.Log($"[Night Shift] Story database: {db.contacts.Count} contacts, {db.messages.Count} messages, {db.schedule.Count} schedule days.");
        }

        private static List<Contact> Contacts() => new List<Contact>
        {
            new Contact { id = "marco", name = "Marco Achermann", subtitle = "Store manager", color = new Color(0.1f, 0.42f, 0.28f) },
            new Contact { id = "sandra", name = "Sandra (day shift)", subtitle = "Rigiblick · early shift", color = new Color(0.62f, 0.35f, 0.5f) },
            new Contact { id = "mami", name = "Mami", subtitle = "Mobile", color = new Color(0.75f, 0.45f, 0.3f) },
            new Contact { id = "dome", name = "Dome", subtitle = "Mobile", color = new Color(0.3f, 0.45f, 0.7f) },
            new Contact { id = "verwaltung", name = "Seeblick Property Mgmt", subtitle = "SMS", color = new Color(0.4f, 0.42f, 0.45f) },
            new Contact { id = "unknown", name = "Unknown number", subtitle = "No caller ID", color = new Color(0.2f, 0.2f, 0.22f) },
        };

        private static PhoneMessage H(string id, string contact, string text, bool me, string stamp) =>
            new PhoneMessage { id = id, contact = contact, text = text, fromMe = me, history = true, historyStamp = stamp };

        private static PhoneMessage M(string id, int day, int minute, string contact, string text) =>
            new PhoneMessage { id = id, day = day, dayMinute = minute, contact = contact, text = text };

        // English text (the game's language). Swiss flavour is kept in names, food and a few words people really use
        // in texts ("Merci", "gäll"); spoken Swiss German stays in the shop dialogue with English subtitles.
        private static List<PhoneMessage> Messages()
        {
            var l = new List<PhoneMessage>
            {
                // ---------------------------------------------------------- old conversations (already on the phone)
                H("h_mami1", "mami", "Sweetheart, are you coming for lunch on Sunday? Papi is making a roast.", false, "Sun"),
                H("h_mami2", "mami", "We'll see. Have to work.", true, "Sun"),
                H("h_mami3", "mami", "You always have to work.", false, "Sun"),
                H("h_dome1", "dome", "Saturday at the Sternen? Everyone's coming. Even Luki.", false, "Fri"),
                H("h_dome2", "dome", "Night shift.", true, "Fri"),
                H("h_dome3", "dome", "As always.", false, "Fri"),
                H("h_marco1", "marco", "The December schedule is online. Please check it and confirm.", false, "Thu"),
                H("h_marco2", "marco", "Ok.", true, "Thu"),
                H("h_sandra1", "sandra", "Have you seen my grey cardigan?", false, "Wed"),
                H("h_sandra2", "sandra", "It's on the chair in the office.", true, "Wed"),
                H("h_sandra3", "sandra", "Merci!! You're the best.", false, "Wed"),
                H("h_verw1", "verwaltung", "Seeblick Immobilien AG: Reminder - the November rent (CHF 1'180.-) is outstanding. Please pay by 10.12.", false, "Tue"),

                // ---------------------------------------------------------- every night
                new PhoneMessage { id = "marco_late", day = 0, minDay = 1, maxDay = 999, dayMinute = 585, untilMinute = 660, contact = "marco",
                    text = "Are you on your way? Your shift starts at 22:00.", forbidFlag = "night{d}_clockin" },
                new PhoneMessage { id = "marco_late2", day = 0, minDay = 1, maxDay = 999, dayMinute = 620, untilMinute = 720, contact = "marco",
                    text = "Nobody is at the till. Where are you??", forbidFlag = "night{d}_clockin" },

                // ---------------------------------------------------------- night 1 (Mon 7.12.)
                M("n1_marco", 1, 362, "marco", "Don't forget, you start at 22:00 tonight. Sandra has to leave on time."),
                new PhoneMessage { id = "n1_mami", day = 1, dayMinute = 395, contact = "mami",
                    text = "Did you sleep well? Give me a call sometime, gäll. Papi keeps asking about you.",
                    replies = new[] { "I will. Tomorrow.", "Tired. Working tonight." } },
                new PhoneMessage { id = "n1_mami_r", day = 1, contact = "mami", requireFlag = "reply_n1_mami", delay = 9f,
                    text = "Look after yourself. And eat something proper, not just the stuff from the petrol station." },
                new PhoneMessage { id = "n1_dome", day = 1, dayMinute = 432, contact = "dome",
                    text = "What are you even still doing at that petrol station?",
                    replies = new[] { "Earning money.", "Don't know." } },
                new PhoneMessage { id = "n1_dome_r", day = 1, contact = "dome", requireFlag = "reply_n1_dome", delay = 12f,
                    text = "Just say if you want something else. My uncle is looking for people at the warehouse. Day shift. With sunlight and everything." },
                new PhoneMessage { id = "n1_sandra", day = 1, dayMinute = 603, contact = "sandra", requireFlag = "night1_clockin", delay = 4f,
                    text = "Home now. Good luck on your first proper night! Call me if anything. And gäll: the back door stays shut. No matter what." },
                M("n1_dome2", 1, 760, "dome", "You awake? Oh right. Of course you're awake."),
                new PhoneMessage { id = "n1_marco_end", day = 1, dayMinute = 1084, contact = "marco", requireFlag = "night1_clockout",
                    text = "Thanks for tonight. Got the till report. Same time tomorrow." },

                // ---------------------------------------------------------- night 2 (Tue 8.12.)
                new PhoneMessage { id = "n2_marco", day = 2, dayMinute = 364, contact = "marco",
                    text = "Can you come in a bit earlier today? There's a problem with the delivery. 21:30 would be great.",
                    replies = new[] { "Ok, I'll come early.", "Can't, sorry." } },
                new PhoneMessage { id = "n2_marco_yes", day = 2, contact = "marco", requireFlag = "reply_n2_marco_0", delay = 8f, text = "Thank you! The delivery note will be on the table." },
                new PhoneMessage { id = "n2_marco_no", day = 2, contact = "marco", requireFlag = "reply_n2_marco_1", delay = 8f, text = "Shame. 22:00 as usual then." },
                M("n2_mami", 2, 385, "mami", "Did you see the news? The police renewed the appeal for that girl from Merlischachen. Lea Imhof. Seven years ago today. She was 19. Be careful at night, gäll."),
                new PhoneMessage { id = "n2_dome", day = 2, dayMinute = 452, contact = "dome",
                    text = "Seen the flyer at the village shop? The girl who went missing in 2019. She lived in your building, didn't she? Her parents are still there. Imhof.",
                    replies = new[] { "Don't know her.", "No idea. Never see anyone." } },
                new PhoneMessage { id = "n2_dome_r", day = 2, contact = "dome", requireFlag = "reply_n2_dome", delay = 14f, text = "Weird. She said she knows you. From the petrol station." },
                new PhoneMessage { id = "n2_unknown_till", day = 2, dayMinute = 905, contact = "unknown", horror = true, requireFlag = "night2_clockin",
                    text = "You forgot the 03:05 sale again." },
                M("n2_sandra", 2, 1092, "sandra", "Morning! Did you take the delivery from Bäckerei Ulrich? The delivery note is missing. Never mind, just tell me."),

                // ---------------------------------------------------------- night 3 (Wed 9.12.)
                M("n3_marco", 3, 363, "marco", "Cigarette stocktake tonight, the list is in the office. And please: no strangers in the office. No teenagers either."),
                new PhoneMessage { id = "n3_mami", day = 3, dayMinute = 400, contact = "mami", forbidFlag = "reply_n1_mami", text = "You never call." },
                new PhoneMessage { id = "n3_dome", day = 3, dayMinute = 450, contact = "dome",
                    text = "You ok? You sound strange in your messages.",
                    replies = new[] { "What messages?", "All good." } },
                new PhoneMessage { id = "n3_dome_r", day = 3, contact = "dome", requireFlag = "reply_n3_dome", delay = 15f,
                    text = "The one from yesterday at three. \"She's still standing outside the door.\" Is that a joke? Not funny at all." },
                new PhoneMessage { id = "n3_unknown_cam", day = 3, dayMinute = 840, contact = "unknown", horror = true, requireFlag = "night3_clockin",
                    text = "Camera 2 was facing the back door when I left. Who turned it?" },
                M("n3_verw", 3, 1100, "verwaltung", "Seeblick Immobilien AG: The property manager will visit on Fri 11.12. at 15:00 (water damage, 2nd floor). Please make sure we can get in."),

                // ---------------------------------------------------------- night 4 (Thu 10.12.)
                M("n4_marco", 4, 362, "marco", "Sandra called in sick tonight. No handover, the note is in the office. Thanks for understanding."),
                M("n4_verw", 4, 378, "verwaltung", "Seeblick Immobilien AG: Final reminder, rent Nov./Dec. (CHF 2'360.-). Deadline: 15.12."),
                new PhoneMessage { id = "n4_mami", day = 4, dayMinute = 420, contact = "mami",
                    text = "Did you get my parcel? I sent you Mailänderli. The ones you loved so much as a child.",
                    replies = new[] { "Merci Mami.", "Not yet. I'll look tomorrow." } },
                new PhoneMessage { id = "n4_mami_r", day = 4, contact = "mami", requireFlag = "reply_n4_mami", delay = 10f, text = "We miss you. Come home for Christmas." },
                new PhoneMessage { id = "n4_unknown_door", day = 4, dayMinute = 870, contact = "unknown", horror = true, requireFlag = "night4_clockin",
                    text = "Don't open the back door tomorrow. Sandra didn't either." },

                // ---------------------------------------------------------- later nights
                new PhoneMessage { id = "late_marco", day = 0, minDay = 5, maxDay = 999, dayMinute = 365, contact = "marco", text = "Same time today. Thanks." },
                new PhoneMessage { id = "late_unknown", day = 0, minDay = 5, maxDay = 999, dayMinute = 915, contact = "unknown", horror = true, text = "You're not alone in the shop." },
            };
            return l;
        }

        private static List<ScheduleEntry> Schedule()
        {
            var s = new List<ScheduleEntry>();
            for (int d = 1; d <= 14; d++)
            {
                var date = StoryClock.NightDate(d);
                bool sunday = date.DayOfWeek == System.DayOfWeek.Sunday;
                bool saturday = date.DayOfWeek == System.DayOfWeek.Saturday;
                var e = new ScheduleEntry
                {
                    day = d,
                    mine = sunday ? "Day off" : "Night 22:00 – 06:00",
                    others = d >= 4 && d <= 8 ? "Early Marco (Sandra sick) · Late temp" : "Early Sandra · Late Marco",
                };
                if (saturday) { e.mine = "Night 22:00 – 06:00"; e.note = d >= 4 ? "Changed (M.): was a day off" : ""; }
                if (d == 2) e.note = "Bakery delivery 05:30 · Drinks 21:30";
                if (d == 3) e.note = "Cigarette stocktake";
                s.Add(e);
            }
            return s;
        }
    }
}
