using System.Text;
using NightShift.Audio;
using NightShift.Core;
using NightShift.Interaction;
using NightShift.SaveSystem;
using NightShift.UI;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// The back-office PC ("RIGIBLICK BACKOFFICE"). Each use opens the next program: shift report (live tasks and
    /// tally), stock, staff records, archive. The archive grows a little every night; it is the quiet place where the
    /// story's records surface (all people and incidents fictional).
    /// </summary>
    public class OfficeComputer : Interactable
    {
        [SerializeField] private TextMesh screenText;
        private int app = -1;
        private static readonly string[] Apps = { "SHIFT REPORT", "STOCK", "STAFF", "ARCHIVE" };

        public override string Prompt => app < 0 ? "Use back-office PC" : $"Use PC (next: {Apps[(app + 1) % Apps.Length].ToLower()})";

        public override void Interact(PlayerInteractor interactor)
        {
            app = (app + 1) % Apps.Length;
            SFX.Play(ProceduralAudio.Click(), transform.position, 0.5f, 0f);
            int night = GameClock.Instance != null ? GameClock.Instance.Day : 1;
            var sb = new StringBuilder();
            for (int i = 0; i < Apps.Length; i++) sb.Append(i == app ? $"<b>[{Apps[i]}]</b>   " : $"<color=#7a8a99>{Apps[i]}</color>   ");
            sb.Append("\n\n");
            switch (app)
            {
                case 0: Report(sb, night); break;
                case 1: Stock(sb, night); break;
                case 2: Staff(sb, night); break;
                default: Archive(sb, night); break;
            }
            sb.Append("\n<size=14><color=#8a8a80>Use the PC again for the next program.</color></size>");
            if (app == 3) SaveManager.SetFlag("pc_archive_seen");
            HUD.ShowReader("RIGIBLICK BACKOFFICE  v2.3", sb.ToString(), interactor.Controller);
        }

        private static void Report(StringBuilder sb, int night)
        {
            var s = ShiftManager.Instance;
            string time = GameClock.Instance != null ? GameClock.Instance.TimeString : "--:--";
            sb.AppendLine($"Night {night}   {time}   Rigiblick Tankstelle & Shop, Merlischachen");
            if (s == null) { sb.AppendLine("No shift data."); return; }
            sb.AppendLine(s.ClockedOut ? "Status: clocked out" : s.ClockedIn ? "Status: clocked in" : "Status: NOT CLOCKED IN");
            sb.AppendLine($"Customers served: {s.Served}    walked out: {s.WalkedOut}\n");
            foreach (var t in s.Tasks)
            {
                if (t.hidden) continue;
                string prog = t.target > 1 ? $" ({Mathf.Min(t.progress, t.target)}/{t.target})" : "";
                sb.AppendLine($"{(t.Done ? "[x]" : "[ ]")} {t.title}{prog}");
            }
        }

        private static void Stock(StringBuilder sb, int night)
        {
            sb.AppendLine("ITEM                          SHELF   STOCKROOM   CHF");
            sb.AppendLine("Alpenquell Mineral 0.5 l        14        48        1.90");
            sb.AppendLine("Rigi Cola 0.5 l                  9        36        2.40");
            sb.AppendLine("Bergli Energy 0.25 l             6        24        2.90");
            sb.AppendLine("Chnusper Chips Paprika           0         4 box    3.50");
            sb.AppendLine("Seeblick Schoggi 100 g           0         4 box    2.20");
            sb.AppendLine("Nudle Cup Curry                  0         4 box    2.80");
            sb.AppendLine("Motoröl 5W-30 1 l                0         4 box   14.90");
            sb.AppendLine("Kaffeebohnen 1 kg (machine)      -         2        -");
            sb.AppendLine("Newspaper (Rigi-Bote)          12         -        3.80");
            if (night >= 3) sb.AppendLine("\nRaincoat, green, size L        1 (lost & found)   -");
        }

        private static void Staff(StringBuilder sb, int night)
        {
            sb.AppendLine("Marco Rüegg        owner / manager       079 *** ** **");
            sb.AppendLine("Sandra Brunner     early shift           since 2012");
            sb.AppendLine("(you)              night shift           since this month");
            if (night >= 2)
                sb.AppendLine("<color=#9a9a9a>Lea I.             night shift           2019   [record locked]</color>");
            if (night >= 4)
                sb.AppendLine("\nNote on the locked record, typed into the comment field:\n\"Stop opening this. -M.\"");
        }

        private static void Archive(StringBuilder sb, int night)
        {
            sb.AppendLine("/archive/timecards/2019/");
            sb.AppendLine("  card_lea_i_0612.txt   IN 21:56   OUT 06:02");
            sb.AppendLine("  card_lea_i_0712.txt   IN 21:58   OUT 06:01");
            if (night >= 2) sb.AppendLine("  card_lea_i_0812.txt   IN 21:57   OUT --:--");
            if (night >= 3)
            {
                sb.AppendLine("\n/archive/cctv/2019-12-09/");
                sb.AppendLine("  cam2_till_0300-0330.mp4      (6 min missing: 03:11 - 03:17)");
            }
            if (night >= 4)
                sb.AppendLine("\n/archive/timecards/current/\n  card_night_" + night.ToString("00") + ".txt   IN 21:57   OUT --:--");
            if (night >= 5)
                sb.AppendLine("\nThe last file has no name. Its size changes while you look at it.");
        }

        private void Update()
        {
            if (screenText == null || Time.frameCount % 15 != 0) return;
            var s = ShiftManager.Instance;
            string state = s == null ? "" : s.ClockedOut ? "Night shift: clocked out" : s.ClockedIn ? "Night shift: clocked in" : "Night shift: not clocked in";
            screenText.text = $"RIGIBLICK BACKOFFICE\n\nShift report  ·  Stock  ·  Staff  ·  Archive\n\n> {state}";
        }
    }
}
