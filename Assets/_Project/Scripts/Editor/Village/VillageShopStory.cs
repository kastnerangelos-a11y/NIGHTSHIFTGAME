using System.Text;
using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.Story;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// 3.0 workplace storytelling in the Rigiblick office: the real Dienstplan (from the story database),
    /// the cleaning plan that gains a third set of initials, the delivery note, staff notices, Sandra's
    /// cardigan and yoghurt, the break corner - and the two things from your flat that turn up here on bad nights.
    /// All positions local to the shop root (office x 3.74..8, z -15.7..-18; desk top y 0.79; corridor behind the partition).
    /// </summary>
    public static partial class VillageBuilder
    {
        private static void BuildOfficeStory()
        {
            var ink = new Color(0.1f, 0.1f, 0.15f);

            // --- Dienstplan (replaces the old one-line shift plan): readable, generated from the story schedule
            var db = AssetDatabase.LoadAssetAtPath<StoryDatabase>(StoryContent.AssetPath);
            if (db == null) { StoryContent.Build(); db = AssetDatabase.LoadAssetAtPath<StoryDatabase>(StoryContent.AssetPath); }
            var plan = shop.Find("ShiftPlan");
            if (plan != null)
            {
                var col = plan.gameObject.AddComponent<BoxCollider>(); col.size = new Vector3(1.1f, 1.2f, 20f);
                var rd = plan.gameObject.AddComponent<Readable>();
                Set(rd, "displayName", "staff rota"); Set(rd, "title", "Staff rota, December - Rigiblick Tankstelle & Shop");
                var sb = new StringBuilder();
                if (db != null)
                    foreach (var e in db.schedule)
                    {
                        if (e.day < 1 || e.day > 14) continue;
                        var d = StoryClock.NightDate(e.day);
                        sb.Append($"{StoryClock.ShortDay(d)} {d.Day,2}.12.   {(string.IsNullOrEmpty(e.mine) ? "off" : e.mine)}");
                        if (!string.IsNullOrEmpty(e.others)) sb.Append($"   ({e.others})");
                        sb.Append('\n');
                    }
                sb.Append("\nShift swaps ONLY via Marco!\nCalling in sick: by phone before 12:00. - M.R.");
                Set(rd, "body", sb.ToString());
                Set(rd, "laterBody", sb.ToString().Replace("Shift swaps ONLY", "Sat 12.12. night: YOU (instead of off). Sorry!! - M.\n\nShift swaps ONLY")
                    + "\n\nIn the margin next to every one of your nights, very small, in pencil: a tick. Next to tonight there is none yet.");
                Set(rd, "laterFromNight", 4);
                Set(rd, "storyFlag", "read_dienstplan");
            }

            // --- Reinigungsplan on the west wall: from night 3 there is a third set of initials
            var rp = C("Reinigungsplan", new Vector3(3.776f, 1.5f, -16.72f), new Vector3(0.005f, 0.42f, 0.3f), PropKit.Paper, false);
            var rpc = rp.AddComponent<BoxCollider>(); rpc.size = new Vector3(20f, 1.1f, 1.1f);
            LocalText("CLEANING", new Vector3(3.779f, 1.67f, -16.72f), -90f, 0.03f, ink);
            var rpr = rp.AddComponent<Readable>();
            Set(rpr, "displayName", "cleaning plan"); Set(rpr, "title", "Cleaning plan Shop / WC - December");
            const string rpHead = "Date     WC    Floor   Coffee m.      Initials\n";
            const string rpFoot = "Sign after EVERY shift!!! Otherwise we get trouble with the food inspector. - M.";
            Set(rpr, "body", rpHead +
                "01.12.   x     x       x              S.B.\n02.12.   x     x       x              S.B.\n03.12.   x     x       -              M.R.\n" +
                "04.12.   x     x       x              S.B.\n05.12.   x     -       x              S.B.\n06.12.   -     -       -              (closed)\n" +
                "07.12.\n08.12.\n09.12.\n\n" + rpFoot);
            Set(rpr, "laterBody", rpHead +
                "01.12.   x     x       x              S.B.\n02.12.   x     x       x              S.B.\n03.12.   x     x       -              M.R.\n" +
                "04.12.   x     x       x              S.B.\n05.12.   x     -       x              S.B.\n06.12.   -     -       -              (closed)\n" +
                "07.12.   x     x       x              L.I.\n08.12.   x     x       x              L.I.\n09.12.   x     x       x              L.I.\n\n" +
                rpFoot + "\n\n" +
                "Those were your nights. You never signed this. There is nobody at the Rigiblick with the initials L.I.\nThe ink is still wet on today's line.");
            Set(rpr, "laterFromNight", 3);
            Set(rpr, "storyFlag", "read_reinigungsplan"); Set(rpr, "journalId", "d_hygiene"); Set(rpr, "journalFromNight", 3);

            // --- delivery note on the desk paper stack
            var ls = C("Lieferschein", new Vector3(4.98f, 0.825f, -17.45f), new Vector3(0.21f, 0.004f, 0.297f), Mat("PaperCarbonPink", new Color(0.88f, 0.8f, 0.82f), 0.12f, 0.05f, 0.3f), false);
            ls.transform.localEulerAngles = new Vector3(0, -6f, 0);
            var lsc = ls.AddComponent<BoxCollider>(); lsc.size = new Vector3(1.2f, 10f, 1.2f);
            var lsr = ls.AddComponent<Readable>();
            Set(lsr, "displayName", "delivery note"); Set(lsr, "title", "Delivery note no. 448 712 - Grosshandel Zentral AG, Emmen");
            Set(lsr, "body", "Recipient: Rigiblick Tankstelle & Shop, Luzernerstrasse, 6402 Merlischachen\nDelivery: Tue 08.12., time slot 04:30 - 05:30\n\n" +
                "24  KOLA 0.5 l PET\n12  QUELLA sparkling 0.5 l\n30  Sandwich ham/cheese\n20  Croissants (frozen)\n10  Cigarettes, cartons (assorted)\n 6  Screen wash -20°C\n 4  Road salt 10 kg\n\n" +
                "Driver's note: back door was locked, nobody answered. Goods left by the bin container.\n\nRecipient's signature: ____________\n\n(Not delivered yet. Tomorrow night, between 04:30 and 05:30.)");
            Set(lsr, "laterBody", "Recipient: Rigiblick Tankstelle & Shop, Luzernerstrasse, 6402 Merlischachen\nDelivery: Tue 08.12., time slot 04:30 - 05:30\n\n" +
                "24  KOLA 0.5 l PET\n12  QUELLA sparkling 0.5 l\n30  Sandwich ham/cheese\n20  Croissants (frozen)\n10  Cigarettes, cartons (assorted)\n 6  Screen wash -20°C\n 4  Road salt 10 kg\n\n" +
                "Driver's note: back door was locked, nobody answered. Goods left by the bin container.\n\nRecipient's signature: R. Gisler\n\n" +
                "The signature line is signed. In your handwriting. On a night you are sure you were at the counter the whole time.");
            Set(lsr, "laterFromNight", 2); Set(lsr, "journalId", "d_delivery"); Set(lsr, "journalFromNight", 2);
            Set(lsr, "storyFlag", "read_lieferschein");

            // --- staff notices on the office side of the partition
            var notice = C("Notice_Alkohol", new Vector3(4.3f, 1.45f, -14.17f), new Vector3(0.3f, 0.42f, 0.005f), Mat("NoticeYellow", new Color(0.92f, 0.86f, 0.45f), 0.15f, 0.05f, 0.2f), false);
            LocalText("ALCOHOL & TOBACCO\nASK FOR ID!\nBeer/wine 16+\nSpirits 18+\nTobacco 18+\n\nFines up to CHF 1'000\nfor YOU, not for me. - M.", new Vector3(4.3f, 1.45f, -14.176f), 0f, 0.018f, ink);
            var nc = notice.AddComponent<BoxCollider>(); nc.size = new Vector3(1.1f, 1.1f, 20f);
            notice.AddComponent<ExamineInteractable>().Configure("notice", "Read", "Ask for ID. Marco checks the CCTV for it every Monday. He says.");
            var cups = C("Notice_Tassen", new Vector3(3.62f, 1.75f, -14.17f), new Vector3(0.21f, 0.15f, 0.005f), PropKit.Paper, false);
            LocalText("Wash your OWN mugs!!\nI am not your mother. -S.", new Vector3(3.62f, 1.75f, -14.176f), 0f, 0.014f, new Color(0.5f, 0.1f, 0.1f));

            // --- Sandra's cardigan on a hook by the lockers
            var cardigan = new GameObject("SandrasCardigan").transform; cardigan.SetParent(shop, false); cardigan.localPosition = new Vector3(2.92f, 1.4f, -14.24f);
            var knit = Mat("CardiganBeigeKnit", new Color(0.72f, 0.64f, 0.52f), 0.3f, 0.05f, 0.4f);
            C("Body", Vector3.zero, new Vector3(0.42f, 0.62f, 0.06f), knit, false, cardigan);
            C("SleeveL", new Vector3(-0.17f, -0.08f, 0.02f), new Vector3(0.1f, 0.55f, 0.07f), knit, false, cardigan).transform.localEulerAngles = new Vector3(0, 0, 4);
            C("SleeveR", new Vector3(0.17f, -0.08f, 0.02f), new Vector3(0.1f, 0.55f, 0.07f), knit, false, cardigan).transform.localEulerAngles = new Vector3(0, 0, -4);
            var cc = cardigan.gameObject.AddComponent<BoxCollider>(); cc.size = new Vector3(0.45f, 0.65f, 0.12f);
            cardigan.gameObject.AddComponent<ExamineInteractable>().Configure("Sandra's cardigan", "Look at",
                "Sandra's cardigan. It smells of her perfume and of the forecourt. In the pocket: a folded receipt from this till - 2 coffees, 03:14. Sandra never works nights.", "d_receipt");

            // --- the mini fridge: a post-it and a yoghurt with a name on it
            var pi = C("PostIt_Fridge", new Vector3(4.6f, 0.66f, -17.452f), new Vector3(0.08f, 0.08f, 0.003f), Mat("PostItPink", new Color(0.95f, 0.55f, 0.7f), 0.1f, 0.05f), false);
            LocalText("Who ate\nmy yoghurt??\n-S.", new Vector3(4.6f, 0.66f, -17.449f), 180f, 0.008f, new Color(0.2f, 0.05f, 0.1f));
            var pic = pi.AddComponent<BoxCollider>(); pic.size = new Vector3(2f, 2f, 10f);
            pi.AddComponent<ExamineInteractable>().Configure("post-it", "Read", "\"Who ate my yoghurt?? -S.\" Not you. You haven't eaten anything here in weeks.");

            // --- newspaper on top of the filing cabinet
            C("Newspaper", new Vector3(4.05f, 1.066f, -17.62f), new Vector3(0.3f, 0.006f, 0.42f), Mat("Newsprint", new Color(0.78f, 0.77f, 0.72f), 0.2f, 0.05f, 0.3f), false).transform.localEulerAngles = new Vector3(0, 8, 0);
            var paper = new GameObject("NewspaperRead"); paper.transform.SetParent(shop, false); paper.transform.localPosition = new Vector3(4.05f, 1.07f, -17.62f);
            paper.AddComponent<BoxCollider>().size = new Vector3(0.32f, 0.05f, 0.44f);
            var npr = paper.AddComponent<Readable>();
            Set(npr, "displayName", "newspaper"); Set(npr, "title", "Rigi-Bote - Küssnacht, 4 December (page 7)");
            Set(npr, "body", "KÜSSNACHT / MERLISCHACHEN\n\nMissing since 2019: police renew appeal for information\n\n" +
                "Seven years after a young woman from the region disappeared, the Schwyz cantonal police are once again asking the public for help. " +
                "The then 19-year-old was last seen on the night of 8 to 9 December on Luzernerstrasse in Merlischachen - " +
                "according to witnesses, near a petrol station. She was wearing a grey hooded jumper and was barefoot.\n\n" +
                "Information: any police station.\n\n(Half the article is torn out. Someone has circled the date.)");
            Set(npr, "storyFlag", "read_newspaper"); Set(npr, "journalId", "d_newspaper");

            // --- things from your flat that are here on bad nights (FamiliarityProp: only on those nights)
            var mug = new GameObject("YourMug_AtWork").transform; mug.SetParent(shop, false); mug.localPosition = new Vector3(5.62f, 0.79f, -17.36f);
            Cyl("Body", new Vector3(0, 0.05f, 0), new Vector3(0.085f, 0.05f, 0.085f), Mat("MugYellowRigi", new Color(0.85f, 0.7f, 0.2f), 0.2f, 0.6f), false, null, mug);
            C("Handle", new Vector3(0.052f, 0.05f, 0), new Vector3(0.015f, 0.05f, 0.012f), Mat("MugYellowRigi", Color.white), false, mug);
            var mc = mug.gameObject.AddComponent<BoxCollider>(); mc.center = new Vector3(0, 0.05f, 0); mc.size = new Vector3(0.12f, 0.11f, 0.12f);
            mug.gameObject.AddComponent<ExamineInteractable>().Configure("mug", "Look at",
                "\"Rigi - Königin der Berge\". Your mug. From your dish rack, at home. It's still warm. There is coffee in it, the way you take it.");
            var mf = mug.gameObject.AddComponent<FamiliarityProp>(); mf.changeKey = "mug_at_station"; mf.kind = FamiliarityProp.Kind.ShowOnlyWhenActive;

            var frame = new GameObject("YourPhoto_AtWork").transform; frame.SetParent(shop, false); frame.localPosition = new Vector3(6.9f, 0.79f, -17.8f); frame.localEulerAngles = new Vector3(0, 90, 0);
            C("Frame", new Vector3(0, 0.08f, 0), new Vector3(0.015f, 0.16f, 0.12f), PropKit.DarkWood, false, frame).transform.localEulerAngles = new Vector3(0, 0, 10);
            C("Photo", new Vector3(-0.009f, 0.08f, 0), new Vector3(0.002f, 0.13f, 0.095f), Mat("PhotoFaded", new Color(0.55f, 0.6f, 0.62f), 0.1f, 0.2f), false, frame).transform.localEulerAngles = new Vector3(0, 0, 10);
            var fc = frame.gameObject.AddComponent<BoxCollider>(); fc.center = new Vector3(0, 0.08f, 0); fc.size = new Vector3(0.1f, 0.2f, 0.16f);
            frame.gameObject.AddComponent<ExamineInteractable>().Configure("photo", "Look at",
                "The photo from your desk at home. You and Dome on the Rigi Kulm. Here, on the office desk, turned to face the chair. Your keys were in your pocket all night.");
            var ff = frame.gameObject.AddComponent<FamiliarityProp>(); ff.changeKey = "photo_at_station"; ff.kind = FamiliarityProp.Kind.ShowOnlyWhenActive;
            foreach (var r in mug.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            foreach (var r in frame.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
        }
    }
}
