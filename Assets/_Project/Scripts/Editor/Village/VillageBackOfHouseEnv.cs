using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.Shift;
using NightShift.World;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Corridor, WC, cleaning corner and office behind the shop, from the Blender environment library.
    /// Wall faces: corridor south z -14.15, corridor wall office/WC side z -15.685, back wall z -17.98,
    /// WC x 1.745..3.605, office west x 3.735, east x 7.99. Wall assets: back on the wall, z = lower edge.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const float CorrS = -14.15f, CorrWallIn = -15.685f, BackZ = -17.98f;

        /// <summary>Shop-local centre of a part's renderer (for text on modelled displays).</summary>
        private static Vector3 PartCentre(GameObject placed, string part)
        {
            var p = placed != null ? placed.GetComponent<EnvProp>().Part(part) : null;
            var r = p != null ? p.GetComponentInChildren<Renderer>() : null;
            return r != null ? shop.InverseTransformPoint(r.bounds.center) : Vector3.zero;
        }

        private static void BuildCorridor()
        {
            // staff coats and boots on the back of the partition
            Env("coat_hooks", new Vector3(2.15f, FloorY + 1.0f, CorrS), 180f);
            Env("work_shoes_pair", new Vector3(2.2f, FloorY, -14.42f), 175f);
            Env("noticeboard_cork", new Vector3(5.45f, FloorY + 1.06f, CorrS), 180f);
            Env("first_aid_cabinet", new Vector3(0.6f, FloorY + 1.35f, CorrS), 180f);
            Env("fire_extinguisher_wall", new Vector3(7.99f, FloorY + 0.5f, -15.25f), -90f);
            C("ExtinguisherSign", new Vector3(7.975f, 1.55f, -15.25f), new Vector3(0.004f, 0.2f, 0.2f), Mat("SafetySignRed", new Color(0.75f, 0.08f, 0.06f), 0.1f, 0.3f), false);
            LocalText("FIRE\nEXT.", new Vector3(7.972f, 1.55f, -15.25f), 90f, 0.03f, Color.white);
            Env("fuse_box", new Vector3(-0.38f, FloorY + 1.15f, -14.85f), 90f);
            EnvAssets.Place("cctv_dome", shop, new Vector3(7.5f, CeilY, -14.5f), Quaternion.identity);
        }

        // ------------------------------------------------------------------ WC

        private static void BuildWC()
        {
            var tiles = GridTex("WCWallTiles", new Color(0.86f, 0.87f, 0.86f), new Color(0.62f, 0.62f, 0.6f), 4, 0.75f, new Vector2(2.3f / 0.6f, 1.4f / 0.6f));
            var tilesW = GridTex("WCWallTilesNarrow", new Color(0.86f, 0.87f, 0.86f), new Color(0.62f, 0.62f, 0.6f), 4, 0.75f, new Vector2(1.88f / 0.6f, 1.4f / 0.6f));
            C("WCTiles_W", new Vector3(1.742f, FloorY + 0.7f, -16.84f), new Vector3(0.006f, 1.4f, 2.28f), tiles, false);
            C("WCTiles_E", new Vector3(3.608f, FloorY + 0.7f, -16.84f), new Vector3(0.006f, 1.4f, 2.28f), tiles, false);
            C("WCTiles_N", new Vector3(2.675f, FloorY + 0.7f, -17.983f), new Vector3(1.86f, 1.4f, 0.006f), tilesW, false);
            const float wW = 1.745f, wE = 3.605f, wN = -17.977f;

            var toilet = Env("wc_toilet", new Vector3(3.05f, FloorY, wN + 0.34f), 0f, false);
            if (toilet != null)
            {
                toilet.name = "Toilet";
                toilet.AddComponent<ExamineInteractable>().Configure("toilet", "Look at", "Clean enough. Sandra's doing. Someone has scratched a small house with an open door into the tiles above the flush plate.");
            }
            Env("toilet_brush_set", new Vector3(3.45f, FloorY, -17.85f));
            Env("wc_toilet_roll_holder", new Vector3(wE, FloorY + 0.62f, -17.5f), -90f);
            var basin = Env("wc_basin", new Vector3(wW + 0.235f, FloorY, -17.15f), 90f);
            if (basin != null) basin.name = "Basin";
            Env("wc_mirror", new Vector3(wW, FloorY + 1.2f, -17.15f), 90f);
            Env("towel_dispenser", new Vector3(wW, FloorY + 1.0f, -16.5f), 90f);
            Env("soap_dispenser", new Vector3(wW, FloorY + 1.1f, -17.62f), 90f);
            Env("wc_pedal_bin", new Vector3(2.45f, FloorY, -17.8f));
            Env("wc_radiator_panel", new Vector3(wE, FloorY + 0.15f, -16.6f), -90f);
            Env("cleaning_schedule_sleeve", new Vector3(wE, FloorY + 1.3f, -16.6f), -90f);
            Env("air_freshener", new Vector3(wE, FloorY + 1.75f, -17.6f), -90f);
        }

        // ------------------------------------------------------------------ stockroom cleaning corner

        private static void BuildCleaningCorner()
        {
            // just inside the back stockroom door, on the storage side of the WC wall (x 1.615)
            var bucket = Env("mop_bucket", new Vector3(1.3f, FloorY, -16.95f), 0f, false);
            if (bucket != null) bucket.name = "MopBucket";

            // the mop you carry to the spill
            var mop = Env("mop", new Vector3(1.45f, FloorY, -16.4f), 0f, false);
            if (mop != null)
            {
                mop.name = "Mop";
                if (mop.GetComponentInChildren<Collider>() == null) { var bc = mop.AddComponent<BoxCollider>(); bc.center = new Vector3(0, 0.7f, 0); bc.size = new Vector3(0.16f, 1.4f, 0.16f); }
                mop.AddComponent<Rigidbody>().mass = 1.5f;
                var mc = mop.AddComponent<Carryable>();
                Set(mc, "displayName", "mop"); Set(mc, "itemTag", "mop"); Set(mc, "holdOffset", new Vector3(0.35f, -1.25f, 0.6f));
            }
            Env("broom", new Vector3(0.75f, FloorY, -17.25f));
            Env("dustpan_brush", new Vector3(1.0f, FloorY, -16.55f), 30f);
            Env("shelf_cleaning_supplies", new Vector3(1.615f, FloorY + 1.5f, -16.3f), -90f);
            LocalText("CLEANING", new Vector3(1.6f, 2.5f, -16.3f), -90f, 0.05f, new Color(0.15f, 0.15f, 0.15f));
        }

        // ------------------------------------------------------------------ office

        private static void BuildOffice()
        {
            float dy = FloorY + 0.77f;   // desk surface
            var desk = Env("desk_office", new Vector3(5.9f, FloorY, BackZ + 0.40f));
            if (desk != null) EnvAssets.Usable(desk, "desk drawer", "Open", "Close", "drawer1", "drawer2", "drawer3");
            var chair = Env("chair_office_swivel", new Vector3(6.05f, FloorY, -16.8f), 200f, false);
            if (chair != null) chair.name = "OfficeChair";

            // CCTV: four monitors on the back wall above the desk; the live feed runs on the top-left screen
            var wall = Env("cctv_monitor_wall", new Vector3(5.35f, FloorY + 1.15f, BackZ), 0f, false);
            if (wall != null)
            {
                wall.name = "CCTVMonitor";
                var screen = wall.GetComponent<EnvProp>().Part("screen1");
                var sc = PartCentre(wall, "screen1");
                var overlay = LocalText("", sc + new Vector3(0, -0.1f, 0.012f), 180f, 0.012f, Color.white);
                overlay.transform.SetParent(wall.transform, true);
                var monitorGlow = PointLight("MonitorGlow", Vector3.zero, new Color(0.7f, 0.85f, 0.75f), 0.3f, 1.8f, wall.transform, LightShadows.None);
                monitorGlow.transform.localPosition = new Vector3(0, 0.4f, 0.4f);
                var cams = new System.Collections.Generic.List<Object>();
                Camera MakeCam(string n, Vector3 pos, Vector3 lookAt)
                {
                    var go = new GameObject(n);
                    go.transform.SetParent(shop, false);
                    go.transform.localPosition = pos;
                    go.transform.rotation = Quaternion.LookRotation(shop.TransformPoint(lookAt) - shop.TransformPoint(pos));
                    var c = go.AddComponent<Camera>();
                    c.enabled = false; c.fieldOfView = 78f; c.nearClipPlane = 0.1f; c.farClipPlane = 70f;
                    c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
                    cams.Add(c);
                    return c;
                }
                // camera housings are the cctv_dome assets in the rooms; the render cameras sit inside them
                MakeCam("CCTV_Verkauf", new Vector3(7.6f, CeilY - 0.12f, -7.4f), new Vector3(-4f, 0.4f, -13f));
                MakeCam("CCTV_Kasse", new Vector3(-0.5f, CeilY - 0.2f, -13.7f), new Vector3(5.5f, 0.8f, -9.5f));
                MakeCam("CCTV_Zapfsaeulen", new Vector3(6.4f, 4.7f, -6.4f), new Vector3(-1f, 0f, 6f));
                MakeCam("CCTV_Lager", new Vector3(1.3f, CeilY - 0.2f, -15.9f), new Vector3(-6f, 0.3f, -17.5f));
                EnvAssets.Place("cctv_dome", shop, new Vector3(-0.5f, CeilY, -13.7f), Quaternion.identity);
                EnvAssets.Place("cctv_dome", shop, new Vector3(1.3f, CeilY, -15.9f), Quaternion.identity);
                var sm = wall.AddComponent<SecurityMonitor>();
                Set(sm, "cameras", cams.ToArray());
                Set(sm, "labels", new[] { "CAM 1  SALES FLOOR", "CAM 2  TILL", "CAM 3  PUMPS", "CAM 4  STOCKROOM" });
                if (screen != null) Set(sm, "screen", screen.GetComponentInChildren<Renderer>());
                Set(sm, "overlay", overlay);
                wall.AddComponent<ExamineInteractable>().Configure("CCTV monitor", "Watch",
                    "Four cameras, six frames a second. Sales floor, till, pumps, stockroom. The timestamp runs a little behind the clock on the wall.");
            }
            Env("cctv_recorder", new Vector3(5.3f, dy, -17.8f));

            // back-office PC (screen centre from assets_benchmark.monitor)
            var pc = Env("office_pc", new Vector3(6.3f, dy, -17.5f), 0f, false);
            if (pc != null)
            {
                pc.name = "OfficePC";
                var pcText = LocalText("RIGIBLICK BACKOFFICE\n\nShift report  ·  Stock  ·  Staff  ·  Archive\n\n> Night shift: not clocked in", Vector3.zero, 180f, 0.0075f, new Color(0.7f, 0.85f, 1f), pc.transform);
                pcText.transform.localPosition = new Vector3(0.10f, 0.3237f, -0.1046f);
                pcText.transform.localEulerAngles = new Vector3(5f, 180f, 0);
                var op = pc.AddComponent<OfficeComputer>();
                Set(op, "screenText", pcText);
            }
            Env("desk_phone", new Vector3(5.75f, dy, -17.75f), -10f);
            Env("wastepaper_basket", new Vector3(6.95f, FloorY, -17.75f));

            // lockers on the east wall (doors face -x): two colleagues, yours is the empty one
            Env("locker_bank_3", new Vector3(7.99f - 0.26f, FloorY, -16.5f), -90f);
            string[] names = { "S. BRUNNER", "M. RÜEGG" };
            for (int i = 0; i < 2; i++)
                LocalText(names[i], new Vector3(7.462f, FloorY + 1.58f, -16.2f - i * 0.3f), -90f, 0.012f, new Color(0.1f, 0.1f, 0.1f));
            var myLocker = new GameObject("MyLocker").transform; myLocker.SetParent(shop, false); myLocker.localPosition = new Vector3(7.44f, FloorY + 0.95f, -16.8f);
            var lbc = myLocker.gameObject.AddComponent<BoxCollider>(); lbc.size = new Vector3(0.05f, 1.8f, 0.28f);
            myLocker.gameObject.AddComponent<ExamineInteractable>().Configure("your locker", "Open",
                "Your locker. No name on it yet. A spare vest, a deodorant, a phone charger. Taped inside the door, a photo of the forecourt at night. You don't remember taking it.");

            // filing cabinet + mini fridge with microwave in the back-left corner
            var fc = Env("filing_cabinet", new Vector3(4.05f, FloorY, BackZ + 0.32f));
            if (fc != null) EnvAssets.Usable(fc, "filing cabinet", "Open", "Close", "drawer1", "drawer2", "drawer3");
            var fridge = Env("fridge_mini", new Vector3(4.6f, FloorY, BackZ + 0.28f));
            if (fridge != null) EnvAssets.Usable(fridge, "fridge", "Open", "Close", "door");
            Env("microwave_staff", new Vector3(4.6f, FloorY + 0.84f, BackZ + 0.22f));

            // time clock + card rack on the corridor wall, inside the office (faces -z), right of the door
            var tc = Env("time_clock", new Vector3(5.55f, FloorY + 1.24f, CorrWallIn), 180f, false);
            if (tc != null)
            {
                tc.name = "TimeClock";
                var d = PartCentre(tc, "display");
                var tcText = LocalText("", d + new Vector3(0, 0, -0.004f), 0f, 0.016f, new Color(0.08f, 0.1f, 0.05f));
                tcText.transform.SetParent(tc.transform, true);
                var tcc = tc.AddComponent<TimeClock>();
                Set(tcc, "displayName", "time clock"); Set(tcc, "display", tcText);
            }
            C("TimeClockSign", new Vector3(5.55f, FloorY + 1.75f, -15.69f), new Vector3(0.36f, 0.08f, 0.004f), Mat("SafetySignGreen", new Color(0.1f, 0.45f, 0.25f), 0.1f, 0.3f), false);
            LocalText("CLOCK IN / OUT", new Vector3(5.55f, FloorY + 1.75f, -15.693f), 0f, 0.028f, Color.white);
            Env("timecard_rack", new Vector3(6.05f, FloorY + 1.1f, CorrWallIn), 180f);

            // shift plan (story readable) next to the card rack
            C("ShiftPlan", new Vector3(6.7f, FloorY + 1.45f, -15.69f), new Vector3(0.42f, 0.6f, 0.004f), PropKit.Paper, false);
            LocalText("ROTA DEC.\nDay: Sandra\nNight: YOU\nNight: YOU\nNight: YOU", new Vector3(6.7f, FloorY + 1.45f, -15.693f), 0f, 0.03f, new Color(0.1f, 0.1f, 0.15f));

            // west wall: emergency numbers + calendar (face +x); the cleaning plan is added by the story pass
            C("EmergencyNumbers", new Vector3(3.776f, FloorY + 1.3f, -17.22f), new Vector3(0.003f, 0.3f, 0.21f), PropKit.Paper, false);
            LocalText("EMERGENCY\nPolice 117\nFire 118\nAmbulance 144\nMarco 079 ...", new Vector3(3.779f, FloorY + 1.3f, -17.22f), -90f, 0.02f, new Color(0.15f, 0.1f, 0.1f));
            Env("office_calendar", new Vector3(3.735f, FloorY + 1.32f, -16.15f), 90f);

            // wall clock over the door
            Env("wall_clock_office", new Vector3(4.5f, FloorY + 2.3f, CorrWallIn), 180f);

            // desk clutter + handover note
            Env("kettle_mug_set", new Vector3(4.6f, FloorY + 0.84f + 0.26f, BackZ + 0.22f), 0f);   // on the microwave
            var note = C("HandoverNote", new Vector3(5.35f, dy + 0.003f, -17.38f), new Vector3(0.21f, 0.004f, 0.297f), PropKit.Paper, false);
            note.transform.localEulerAngles = new Vector3(0, 8f, 0);
            var nbc = note.AddComponent<BoxCollider>(); nbc.size = new Vector3(1.2f, 8f, 1.2f);
            var hn = note.AddComponent<HandoverNote>();
            Set(hn, "displayName", "handover note");
            Set(hn, "title", "Handover day → night");
            Set(hn, "body",
                "Hoi!\n\n" +
                "- Crisps, chocolate, noodles and motor oil are empty. 4 boxes in the stockroom (left).\n" +
                "- Coffee machine: beans almost empty! Bag on the shelf at the back right.\n" +
                "- A cola bottle broke by the fridge. Didn't get to it, sorry. Mop is in the stockroom (back door, cleaning corner).\n" +
                "- Bins at the pumps are full. The container is behind the shop on the right.\n" +
                "- Count the till at 3 as always. Marco wants the log.\n" +
                "- Pump 2 display acts up sometimes. Just ignore it.\n\n" +
                "- If an old man in a green raincoat comes in: he's harmless. Sell him his coffee. Be NICE to him (he has nobody).\n" +
                "- The back door stays shut. No matter who knocks.\n\n" +
                "Good night!!  - S. ♥\n(little drawing of a coffee cup with steam)");
            Set(hn, "laterBody",
                "Hoi Schatz!\n\n" +
                "- Thanks for doing the drinks crates last night!! Stacked like a picture book. You didn't have to.\n" +
                "- Shelf gaps again (stockroom, left). Beans on the shelf at the back right.\n" +
                "- Bins at the pumps. Container behind the shop on the right.\n" +
                "- Till count at 3. Marco wants the log.\n" +
                "- Pump 2 display: ignore it. I mean it.\n\n" +
                "- The back door stays shut.\n\n" +
                "Tonight is a bad night for me, I don't know why I'm telling you. Call if you need anything. I'm awake anyway.\n\n- S.");
            Set(hn, "laterFromNight", 2);
            Set(hn, "journalId", "d_handover1");
            BuildOfficeStory();
        }
    }
}
