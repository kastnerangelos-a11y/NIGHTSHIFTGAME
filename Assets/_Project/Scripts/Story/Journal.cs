using System.Collections.Generic;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Story
{
    public enum JournalCategory { People, Documents, Incidents, Questions }

    public class JournalEntry
    {
        public string id;
        public JournalCategory category;
        public string title;
        public string body;
        public string supersedes;       // an earlier entry this one replaces in the list (e.g. "man in the raincoat" -> "Walter Odermatt")
        public bool evidence;           // part of the key-evidence set for the Investigation ending
    }

    /// <summary>
    /// Robin's notebook: everything important the player has seen, read or heard, written in Robin's own words.
    /// Entries are discovered by gameplay (Journal.Discover) and saved. The journal records; it never explains.
    /// </summary>
    public static class Journal
    {
        public static event System.Action<JournalEntry> Discovered;

        public static bool Has(string id) => SaveManager.Data.journal != null && SaveManager.Data.journal.Contains(id);

        /// <summary>Adds the entry (once). Shows a quiet notification unless silent. Returns true if it was new.</summary>
        public static bool Discover(string id, bool silent = false)
        {
            if (!JournalContent.All.TryGetValue(id, out var e)) { Debug.LogWarning("[Journal] unknown entry " + id); return false; }
            if (SaveManager.Data.journal == null) SaveManager.Data.journal = new List<string>();
            if (SaveManager.Data.journal.Contains(id)) return false;
            SaveManager.Data.journal.Add(id);
            SaveManager.SetFlag("journal_" + id);
            if (e.evidence) SaveManager.SetFlag("evidence_" + id);
            if (!silent) HUD.Notify($"<size=16><color=#b9a978>JOURNAL</color></size>   {e.title}   <size=15><color=#8f9186>[J]</color></size>");
            NightShift.Audio.SFX.Play2D(NightShift.Audio.ProceduralAudio.Click(), 0.12f);
            Discovered?.Invoke(e);
            return true;
        }

        /// <summary>Discovered entries of a category, newest first, without superseded ones.</summary>
        public static List<JournalEntry> Entries(JournalCategory cat)
        {
            var list = new List<JournalEntry>();
            var known = SaveManager.Data.journal ?? new List<string>();
            var superseded = new HashSet<string>();
            foreach (var id in known) if (JournalContent.All.TryGetValue(id, out var e) && !string.IsNullOrEmpty(e.supersedes)) superseded.Add(e.supersedes);
            for (int i = known.Count - 1; i >= 0; i--)
                if (JournalContent.All.TryGetValue(known[i], out var e) && e.category == cat && !superseded.Contains(e.id)) list.Add(e);
            return list;
        }

        public static int Count => SaveManager.Data.journal != null ? SaveManager.Data.journal.Count : 0;

        public static int EvidenceCount
        {
            get
            {
                int n = 0;
                foreach (var id in SaveManager.Data.journal ?? new List<string>())
                    if (JournalContent.All.TryGetValue(id, out var e) && e.evidence) n++;
                return n;
            }
        }
    }

    /// <summary>All journal text (English, the game's language).</summary>
    public static class JournalContent
    {
        private static Dictionary<string, JournalEntry> all;
        public static Dictionary<string, JournalEntry> All => all ?? (all = Build());

        private static void Add(Dictionary<string, JournalEntry> d, string id, JournalCategory c, string title, string body, string supersedes = null, bool evidence = false)
            => d[id] = new JournalEntry { id = id, category = c, title = title, body = body, supersedes = supersedes, evidence = evidence };

        private static Dictionary<string, JournalEntry> Build()
        {
            var d = new Dictionary<string, JournalEntry>();
            const JournalCategory P = JournalCategory.People, D = JournalCategory.Documents, I = JournalCategory.Incidents, Q = JournalCategory.Questions;

            // ---------------------------------------------------------------- people
            Add(d, "p_marco", P, "Marco Achermann",
                "My manager at the Rigiblick. Has run the place since 2015.\n\nCares about three things: the till balancing, the floor being clean, and nobody under 18 buying cigarettes. Texts when everything is fine, calls when something isn't.\n\nHe seems decent. Tired, like everyone.");
            Add(d, "p_marco_2", P, "Marco Achermann",
                "My manager at the Rigiblick since 2015.\n\nHe was the manager in 2019, when Lea worked here. He told me \"things happen in December\" and that the other night workers \"weren't made for nights\".\n\nHe answers questions about that year very quickly. Or not at all.", "p_marco");
            Add(d, "p_sandra", P, "Sandra Brunner",
                "Early shift, 05:30 to 14:00. Has been at the Rigiblick since 2012. Lives in Greppen, drives a red Panda.\n\nTalks a lot, laughs a lot, touches wood when she says something bad could happen. Her handover notes have more exclamation marks than words.\n\nShe said: \"The back door stays shut. No matter what.\" She didn't laugh when she said it.");
            Add(d, "p_sandra_2", P, "Sandra Brunner",
                "Early shift since 2012. She trained Lea Imhof in 2019.\n\nShe doesn't sleep in the second week of December. Some nights she drives to the Rigiblick and sits in her car on the forecourt, around three.\n\nShe told me about the others: Patrick (2021), Mirjam (2023), Yusuf (2025). All night workers. All this week. \"It's always this week, Schatz.\"", "p_sandra");
            Add(d, "p_raincoat", P, "The man in the green raincoat",
                "Old man, long green raincoat, always wet. Comes in once a night for a coffee. Pays with exact change.\n\nHe talks slowly, very politely, with long pauses. Then he says something about me that he shouldn't know.");
            Add(d, "p_walter", P, "Walter Odermatt",
                "The man in the green raincoat. Retired SBB signalman, widower. Lives on the top floor of my building. Kleinmatt 17.\n\nHe used to be the caretaker there. Caretakers have keys.\n\nHe said there was a girl who worked the nights before me. \"She also had cold hands.\"", "p_raincoat");
            Add(d, "p_lea", P, "Lea Imhof",
                "19 in 2019. Worked nights at the Rigiblick to save money for a trip to Iceland.\n\nOn the night of 8 to 9 December 2019 she disappeared during her shift. Grey hoodie, barefoot. Never found.\n\nHer parents still live in my building. Third floor. I have walked past their door every day for a year.");
            Add(d, "p_imhofs", P, "Ruth and Beat Imhof",
                "Lea's parents. Third floor, Kleinmatt 17. There's an old Advent wreath on their door that nobody has changed in years.\n\nEvery 8 December there is a candle in their window.");
            Add(d, "p_dome", P, "Dome",
                "Dominik. Best friend since school in Hochdorf. Works at a warehouse in Root. Keeps inviting me to things. I keep saying no.");
            Add(d, "p_mami", P, "Mami",
                "Calls every Sunday. I don't always pick up. Wants me home for Christmas.\n\nShe reminded me that I used to sleepwalk as a kid. The Rigi trip. They found me outside the hut, barefoot, in the snow.");
            Add(d, "p_kaelin", P, "Frau Kälin",
                "Regular. 78, beige coat, walking stick. Every night at ten past ten: the newspaper and Mailänderli. Calls me \"Liebs\". Asks about the weather as if I'd know more than she does.");
            Add(d, "p_reto", P, "Reto (SBB)",
                "Railway worker, orange jacket. Comes in after the last train with an energy drink and a sandwich. Complains about delays. Doesn't say much else.");

            // ---------------------------------------------------------------- documents
            Add(d, "d_handover1", D, "Handover note (Sandra), Mon 7.12.",
                "Sandra's first note to me. Coffee machine, ID checks, the back door.\n\n\"The back door stays SHUT!!! Even if someone knocks. Especially then.\" (underlined twice)\n\nA little smiley holding a mop in the corner.");
            Add(d, "d_hygiene", D, "Hygiene log",
                "The cleaning log in the office. Every shift signs.\n\nOn my nights, 7, 8 and 9 December, the signature says L.I.\n\nI never signed it. There is nobody at the Rigiblick with the initials L.I.");
            Add(d, "d_newspaper", D, "Newspaper: police renew appeal",
                "\"Seven years after a young woman from the region disappeared, the Schwyz cantonal police are once again asking the public for help.\"\n\n19 years old. Last seen on the night of 8 to 9 December 2019 on Luzernerstrasse, near a petrol station. Grey hooded jumper. Barefoot.\n\nSomeone circled the date.");
            Add(d, "d_receipt", D, "Receipt in Sandra's cardigan",
                "In the pocket of Sandra's grey cardigan: a receipt from our till. Two coffees. 03:14.\n\nSandra works the early shift. She is never here at three.");
            Add(d, "d_delivery", D, "Delivery note, Tue 8.12.",
                "The bakery delivery. The driver wrote that the back door was locked and nobody answered, so he left everything by the bins.\n\nThe recipient's signature is mine. My handwriting. On a night I was standing at the counter the whole time.");
            Add(d, "d_lea1", D, "Lea's note — Wed 4.12.2019",
                "Found in the archive folder. Neat, lower-case handwriting, a little drawing of the lake in the corner.\n\n\"quiet night. door chimed at 2 and nobody was there. sensor? told marco. coffee machine leaks again.\"");
            Add(d, "d_lea2", D, "Lea's note — Thu 5.12.2019",
                "\"someone knocked on the back door at 2. three times. then nothing. marco says it's a lorry driver looking for the toilet. there are no lorries out there.\"");
            Add(d, "d_lea3", D, "Lea's note — Fri 6.12.2019",
                "\"pump 2 showed letters instead of numbers. reset it, fine now. old man in a green coat came in, very polite. i can't sleep in the day anymore. dr. says it's the nights.\"");
            Add(d, "d_lea4", D, "Lea's note — Sat 7.12.2019",
                "\"power flickered at 4. there was a girl outside the glass. barefoot. i went to the door and it was my reflection. it was my reflection, right?\"");
            Add(d, "d_lea5", D, "Lea's note — Sun 8.12.2019",
                "Only one line, the handwriting different. Bigger. As if written with eyes closed.\n\n\"she wants to go down to the water.\"");
            Add(d, "d_stafflist", D, "Staff list (archive)",
                "The old staff list on the office computer.\n\n\"L. Imhof — night temp — resigned 09.12.2019 (M.A.)\"\n\nShe disappeared at 03:14 on the night of the 8th. Nobody resigns after they have disappeared. M.A. is Marco.", null, true);
            Add(d, "d_timecard", D, "Time card: L. IMHOF",
                "Behind the current time cards, in the rack, an old one.\n\n\"L. IMHOF   08.12.19   IN 21:58   OUT 06:00\"\n\nShe walked out of the back door at 03:14. Someone clocked her out at six.", null, true);
            Add(d, "d_maintenance", D, "Maintenance request: back camera",
                "On the office computer.\n\n\"Camera 5 (back door) defective since 14.08.2019. Repair quote CHF 640.-. Status: postponed (M.A.)\"\n\nThe back door had no camera for four months. Including that night.", null, true);
            Add(d, "d_yusuf", D, "Letter from Yusuf (Dec 2025)",
                "A folded letter in the archive drawer, addressed to \"whoever has the nights in December\".\n\n\"It's the same five nights. The door, the knocking, the pump, the lights. On the fifth night she walks to the lake. I followed her. There was nobody. Don't open the back door. Or do. I don't know anymore. — Yusuf\"");
            Add(d, "d_usb", D, "USB stick: \"CCTV 08.12.19 ORIGINAL\"",
                "From the office safe. The full recording, not the version the police got.\n\n03:11 to 03:17, the six minutes that were missing: Lea puts down the mop. She walks to the back door, barefoot, eyes closed. She opens it and walks out into the rain. Nobody else is there.\n\nNobody took her.", null, true);
            Add(d, "d_piernotice", D, "Notice at the Schiffstation",
                "Boat company notice board at the pier.\n\n\"This landing stage is under video surveillance. Recordings are kept for 7 years.\"\n\nSeven years. December 2019 ends this December.");
            Add(d, "d_walterletter", D, "Walter's letter",
                "An envelope addressed to Ruth and Beat Imhof, never sent. The stamp is from 2019.\n\n\"I saw her. At twenty past three, on the landing stage. I thought she had been drinking. I went home. I have gone home every night since.\"");

            // ---------------------------------------------------------------- incidents
            Add(d, "i_chime", I, "The door chimed — nobody there",
                "Night 1, around two. The entrance door chimed and slid open. Nobody outside, nobody on the forecourt camera. Probably the sensor. Probably.");
            Add(d, "i_cctv_date", I, "CCTV showed the wrong date",
                "Night 1. For two seconds the date stamp on the CCTV monitor read 04.12.2019. Then it was back to today.\n\nFour years before I even moved here.");
            Add(d, "i_knock", I, "Knocking at the back door",
                "Night 2, around two. Three knocks on the back door. When I got there, nothing. The alarm light was green.");
            Add(d, "i_radio", I, "The radio bulletin",
                "Night 2. The shop radio switched itself on and read the news. A missing nineteen-year-old from Merlischachen, \"missing for three weeks\".\n\nThat's the 2019 bulletin. The weather at the end was right for tonight.");
            Add(d, "i_pump", I, "Pump 2: \"HILF MIR\"",
                "Night 3. Instead of litres and francs, the display on pump 2 said HILF MIR. Help me. Then it went back to 0.00.");
            Add(d, "i_blackout", I, "Power flicker — the girl at the glass",
                "Night 4. The lights went out for a few seconds. Outside the glass: a barefoot girl in a grey hoodie, in the rain. When the lights came back, there was nobody.");
            Add(d, "i_keys", I, "Keys in the fridge",
                "My keys were in the fridge. Next to the milk. I don't remember putting them there. The man in the raincoat asked me about it before I told anyone.");
            Add(d, "i_candle", I, "A candle in the Imhofs' window",
                "8 December. A candle in a window on the third floor, across the courtyard. It burned all night.");
            Add(d, "i_message", I, "A message I don't remember sending",
                "Dome sent me a screenshot. A message from my phone, yesterday at 03:00: \"she's still standing outside the door.\"\n\nI was at work. I don't remember writing it.");
            Add(d, "i_clocks", I, "The clocks disagree",
                "Night 4. The shop clock, the till and my phone all show different times. The office clock stopped at 03:14.");

            // ---------------------------------------------------------------- questions
            Add(d, "q_li", Q, "Who signs the hygiene log as L.I.?", "On my nights. In ink that is still wet.");
            Add(d, "q_2019", Q, "Why does the CCTV show December 2019?", "04.12.2019 on my first night.");
            Add(d, "q_backdoor", Q, "Why must the back door stay shut?", "Sandra didn't laugh when she said it. Marco wrote it on a sign.");
            Add(d, "q_raincoat", Q, "How does the man in the raincoat know about my flat?", "The keys. The jacket. The photo.");
            Add(d, "q_resigned", Q, "Why does the staff list say Lea resigned?", "Resigned 09.12.2019 — the morning after she disappeared. Signed M.A.");
            Add(d, "q_0314", Q, "What happens at 03:14?", "The receipt. Lea's last minutes. The office clock.");
            Add(d, "q_sleep", Q, "Am I doing these things myself?", "The message to Dome. The delivery note. The keys. Mami says I used to sleepwalk.");
            return d;
        }
    }
}
