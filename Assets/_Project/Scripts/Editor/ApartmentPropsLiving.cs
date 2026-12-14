using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.World;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Bed-sitting room and entrance of the flat, from the Blender environment library.
    /// Room: x 0.06..5.94, z 3.06..6.94 (door x 0.6..1.45 on z 3, window x 2.3..4.1 on z 7).
    /// Hall: x 0.06..3.54, z 0.06..2.94 (flat door x 0.35..1.25 on z 0). Prefab front = +Z.
    /// </summary>
    public static partial class ApartmentProps
    {
        private const float RoomS = 3.06f, RoomN = 6.94f, RoomE = 5.94f, RoomW = 0.06f;
        private static GameObject keyBowl;   // the keyring (ApartmentRoutineProps) lies in it

        private static void LivingRoom()
        {
            var room = Group("LivingRoom");
            var prev = Parent; Parent = room;

            // --- bed in the north-west corner, foot towards the door (the sleep interaction)
            var bedGo = Env("bed_single", new Vector3(0.62f, 0, RoomN - 1.05f), 180f);
            if (bedGo != null)
            {
                bedGo.name = "Bed";
                var bed = bedGo.AddComponent<Bed>();
                Set(bed, "displayName", "bed");
                var wake = new GameObject("WakePoint").transform;
                wake.SetParent(room, false); wake.localPosition = new Vector3(1.5f, 0.05f, 5.6f); wake.localEulerAngles = new Vector3(0, 120, 0);
                Set(bed, "wakePoint", wake);
            }
            Env("bedside_table", new Vector3(1.42f, 0, RoomN - 0.2f), 180f);
            var alarm = Env("alarm_clock_radio", new Vector3(1.34f, 0.50f, RoomN - 0.17f), 200f, false);
            if (alarm != null)
            {
                alarm.name = "AlarmClock";
                if (alarm.GetComponentInChildren<Collider>() == null) { var bc = alarm.AddComponent<BoxCollider>(); bc.size = new Vector3(0.2f, 0.09f, 0.14f); bc.center = new Vector3(0, 0.045f, 0); }
                var ci = alarm.AddComponent<ClockInteractable>(); Set(ci, "displayName", "alarm clock");
            }
            Env("phone_charger_cable", new Vector3(1.5f, 0.50f, RoomN - 0.3f), 160f);
            Env("sneakers_pair", new Vector3(1.55f, 0, 6.25f), 30f);
            Env("poster_band", new Vector3(1.2f, 1.25f, RoomN), 180f);

            // --- desk with the old PC on the east wall, facing west
            Env("desk_simple", new Vector3(RoomE - 0.315f, 0, 5.4f), -90f);
            const float desk = 0.75f;
            var pc = Env("office_pc", new Vector3(5.6f, desk, 5.45f), -90f, false);
            if (pc != null)
            {
                pc.name = "Computer";
                // dark glass over the modelled screen: the computer switches it on (screen centre from assets_benchmark.monitor)
                var screen = Box("PC_Screen", Vector3.zero, new Vector3(0.525f, 0.295f, 0.002f),
                    Mat("CRTScreen", new Color(0.05f, 0.08f, 0.06f), 0.1f, 0.8f, 0f, new Color(0.08f, 0.22f, 0.12f)), pc.transform, false, false);
                screen.transform.localPosition = new Vector3(0.10f, 0.3237f, -0.1056f);
                screen.transform.localEulerAngles = new Vector3(-5f, 0, 0);
                var comp = pc.AddComponent<ComputerInteractable>();
                Set(comp, "displayName", "computer"); Set(comp, "monitor", screen.GetComponent<Renderer>());
                Set(comp, "inboxPerDay", new[]
                {
                    "INBOX (2)\n\nFrom: Rigiblick Tankstelle & Shop - Schichtleitung\nSubject: Nachtschicht / night shift\n\n22:00 to 06:00. Count the till at the start and the end. Restock the drinks fridge. Mop the shop floor before 05:00, the bakery delivery comes at 05:30.\n\nDo not leave the counter for long. If the phone in the office rings after 03:00 you do not need to answer it.\n\n- R. Achermann\n\nFrom: Verwaltung Seeblick Immobilien\nSubject: Mietzins Dezember\n\nReminder: the rent for November and December is outstanding. CHF 1'180.- each.",
                    "INBOX (3)\n\nFrom: Verwaltung Seeblick Immobilien\nSubject: Lärmklage / noise complaint\n\nAnother neighbour has complained about knocking from your flat between 02:00 and 04:00.\n\nYou work nights. Who is in your flat at 03:00?\n\nFrom: (no sender)\nSubject: (no subject)\n\n(empty message)",
                });
            }
            PointLight("PC_Glow", new Vector3(5.25f, 0.98f, 5.5f), new Color(0.3f, 0.8f, 0.45f), 0.25f, 1.6f, null, LightShadows.None);
            Env("desk_lamp", new Vector3(5.68f, desk, 6.0f), -120f);
            Env("mug_coffee", new Vector3(5.5f, desk, 6.0f), 40f);
            Env("headphones_stand", new Vector3(5.8f, desk, 4.92f), -90f);
            Env("chair_office_worn", new Vector3(4.95f, 0, 5.45f), 80f);
            Env("power_strip_tangle", new Vector3(5.55f, 0, 4.95f), -90f);
            Env("waste_paper_basket", new Vector3(5.1f, 0, 4.55f), 10f);
            var cal = Env("calendar_wall", new Vector3(RoomE, 1.15f, 4.5f), -90f);
            if (cal != null) Examine(cal, "calendar", "Read", "\"Abfuhrkalender Küssnacht\" - the bin calendar. Grey bags out on Tuesday morning, paper every second Friday. You've missed three Tuesdays.");
            Env("picture_mountain_framed", new Vector3(RoomE, 1.4f, 5.6f), -90f);

            // --- bookshelf right of the window, wardrobe against the partition wall
            Env("bookshelf_flatpack", new Vector3(4.75f, 0, RoomN - 0.14f), 180f);
            var wardrobe = Env("wardrobe_two_door", new Vector3(4.95f, 0, RoomS + 0.305f));
            if (wardrobe != null) EnvAssets.Usable(wardrobe, "wardrobe", "Open", "Close", "door_l", "door_r");

            // --- TV bench facing the room (the TV interaction on the screen)
            var tvSet = Env("tv_bench_set", new Vector3(3.2f, 0, RoomS + 0.215f), 0f, false);
            if (tvSet != null)
            {
                tvSet.name = "Television";
                var scr = tvSet.GetComponent<EnvProp>().Part("screen");
                var tvGlow = PointLight("TV_Glow", new Vector3(3.2f, 0.85f, 3.85f), new Color(0.55f, 0.65f, 0.9f), 0.9f, 4.5f, null, LightShadows.Soft);
                var tv = tvSet.AddComponent<Television>();
                var tvAudio = tvSet.AddComponent<AudioSource>(); tvAudio.playOnAwake = false;
                Set(tv, "displayName", "TV"); Set(tv, "glow", tvGlow); Set(tv, "audioSource", tvAudio);
                if (scr != null) Set(tv, "screen", scr.GetComponentInChildren<Renderer>());
                tvGlow.enabled = false;
            }

            // --- coffee table + worn armchair facing the TV (some nights it faces the bed)
            Env("coffee_table_stained", new Vector3(3.15f, 0, 4.4f));
            const float ct = 0.40f;
            Env("ashtray_full", new Vector3(3.35f, ct, 4.32f), 20f);
            var noodle = Env("prod_noodle_cup", new Vector3(2.95f, ct, 4.5f), 0f, false);
            if (noodle != null) Examine(noodle, "instant noodles", "Look at", "Three days old. The broth has grown a skin.");
            Env("plate_crumbs", new Vector3(2.85f, ct, 4.3f));
            var chair = new GameObject("Armchair").transform; chair.SetParent(room, false); chair.localPosition = new Vector3(3.1f, 0, 5.4f);
            EnvAssets.Place("armchair_worn", chair, Vector3.zero, Quaternion.Euler(0, 180f, 0), false);
            Familiar(chair, "armchair_turned", new Vector3(2.3f, 0, 5.2f), new Vector3(0, 112f, 0));
            Env("throw_blanket_folded", new Vector3(1.85f, 0, 6.0f), 15f);

            // --- laundry drying by the window, floor mess
            Env("drying_rack_laundry", new Vector3(4.0f, 0, 5.55f), 90f);
            Env("clothes_pile_floor", new Vector3(1.85f, 0, 4.5f), 15f);
            Env("pizza_box_stack", new Vector3(2.4f, 0, 6.62f), 8f);
            Env("bottles_cans_group", new Vector3(2.98f, 0, 6.54f), 0f);   // in front of the radiator
            foreach (var (x, z, yaw) in new[] { (1.85f, 3.35f, 200f), (2.32f, 3.32f, 160f) })
            {
                var bag = Env("rubbish_bag_tied", new Vector3(x, 0, z), yaw);
                if (bag != null) Examine(bag, "garbage bag", "Look at", "Official grey bag, CHF 2.- each. Collection is Tuesday. It's been here since October.");
            }
            Env("pot_plant_neglected", new Vector3(2.55f, 0.86f, 6.86f), 0f);
            Env("space_heater", new Vector3(0.3f, 0, 3.45f), 45f);

            // --- wear and tear: water stains, mould, peeling paint
            var stain = new Color(0.32f, 0.27f, 0.15f);
            PropKit.Stain(room, new Vector3(3.8f, ApartmentBuilder.H - 0.002f, 6.3f), new Vector3(-90, 0, 0), 1.1f, stain);
            PropKit.Stain(room, new Vector3(0.9f, ApartmentBuilder.H - 0.002f, 3.6f), new Vector3(-90, 0, 0), 0.7f, stain);
            PropKit.Stain(room, new Vector3(0.065f, 2.0f, 4.1f), new Vector3(0, -90, 0), 0.6f, stain);
            PropKit.Stain(room, new Vector3(5.935f, 0.4f, 3.6f), new Vector3(0, 90, 0), 0.5f, new Color(0.1f, 0.12f, 0.08f)); // mould
            PeelingPaint(new Vector3(0.07f, 2.1f, 4.8f), new Vector3(0, -90, 0));
            PeelingPaint(new Vector3(5.93f, 2.2f, 4.0f), new Vector3(0, 90, 0));

            Parent = prev;
        }

        // ------------------------------------------------------------------ entrance

        private static void Entrance()
        {
            var g = Group("Entrance");
            var prev = Parent; Parent = g;

            // console with the key bowl (the keyring itself is a BelongingPickup, see ApartmentRoutineProps), coats above
            Env("console_shelf_mail", new Vector3(RoomW + 0.165f, 0, 1.22f), 90f);
            keyBowl = Env("key_bowl", new Vector3(0.21f, 0.95f, 1.05f));
            Env("coat_rack_jackets", new Vector3(RoomW, 1.1f, 1.05f), 90f);
            var vest = Env("work_uniform_hanger", new Vector3(2.0f, 1.2f, 2.94f), 180f);
            if (vest != null) Examine(vest, "work vest", "Look at", "Rigiblick Tankstelle. Your name tag is still clipped on, but the letters have worn off.");

            // shoes: thrown down by the door, paired neatly on some nights
            Env("shoe_rack_shoes", new Vector3(RoomW + 0.145f, 0, 0.5f), 90f);
            Env("doormat_text", new Vector3(0.8f, 0, 0.3f));
            var s1 = new GameObject("Sneakers").transform; s1.SetParent(g, false); s1.localPosition = new Vector3(1.05f, 0, 0.9f); s1.localEulerAngles = new Vector3(0, -20f, 0);
            EnvAssets.Place("sneakers_pair", s1, Vector3.zero, Quaternion.identity, false);
            Familiar(s1, "shoes_paired", new Vector3(1.45f, 0, 0.22f), Vector3.zero);
            var s2 = new GameObject("WorkShoes").transform; s2.SetParent(g, false); s2.localPosition = new Vector3(0.62f, 0, 0.85f); s2.localEulerAngles = new Vector3(0, 10f, 0);
            EnvAssets.Place("work_shoes_pair", s2, Vector3.zero, Quaternion.identity, false);
            Familiar(s2, "shoes_paired", new Vector3(0.62f, 0, 0.22f), Vector3.zero);
            Env("umbrella_stand", new Vector3(0.22f, 0, 2.7f), 0f);

            // intercom and fuse box
            var intercom = Env("intercom_handset", new Vector3(1.55f, 1.2f, 0.06f), 0f, false);
            if (intercom != null) Examine(intercom, "intercom", "Use", "You lift the handset. Rain, a car passing on Luzernerstrasse. Nobody is at the door downstairs.");
            var fuse = Env("fuse_box", new Vector3(3.54f, 1.55f, 0.62f), -90f, false);
            if (fuse != null) Examine(fuse, "fuse box", "Open", "Six old fuses, neatly labelled by a previous tenant.");
            Env("hallway_mirror", new Vector3(0.33f, 1.2f, 2.94f), 180f);

            Parent = prev;
        }
    }
}
