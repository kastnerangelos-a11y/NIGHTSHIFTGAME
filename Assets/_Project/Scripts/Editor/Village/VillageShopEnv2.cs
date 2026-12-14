using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.Shift;
using NightShift.World;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Wall shelf, counter + till + tobacco wall, coffee station, front displays and storage room of the shop,
    /// built from the Blender environment library. Shop space: +Z = street; sales floor z -14..-7.
    /// Prefab front = +Z, so yaw 0 faces the street side, 180 faces the back wall.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const float BackWallZ = -13.98f;      // sales-floor face of the partition to storage/office
        private const float CounterTop = 1.0f;

        private static void BuildWallShelf()
        {
            // household / groceries between the storage door and the coffee station
            foreach (var x in new[] { -4.5f, -3.5f, -2.5f })
                Env("wall_shelf_bay_stocked", new Vector3(x, 0.04f, BackWallZ + 0.235f));
        }

        private static void BuildCounter()
        {
            // counter: corner + three straight modules along z -10.55, return towards the back
            Env("counter_corner", new Vector3(3.4f, 0.04f, -10.55f));
            foreach (var x in new[] { 4.4f, 5.6f, 6.8f }) Env("counter_straight", new Vector3(x, 0.04f, -10.55f));
            Env("counter_straight", new Vector3(3.4f, 0.04f, -11.55f), -90f);
            float top = 0.04f + CounterTop;

            // till: staff side faces the back (-Z) -> yaw 180
            var reg = new GameObject("CashRegister").transform;
            reg.SetParent(shop, false);
            reg.localPosition = new Vector3(5.6f, top, -10.6f);
            reg.localEulerAngles = new Vector3(0, 180f, 0);
            var till = EnvAssets.Place("pos_register", reg, Vector3.zero, Quaternion.identity, false);
            // screen texts sit on the modelled screens (positions from assets_benchmark.py pos_screen / customer_display)
            var staffText = LocalText("", Vector3.zero, 0f, 0.02f, new Color(0.55f, 1f, 0.6f), reg);
            staffText.transform.localPosition = new Vector3(0.02f, 0.363f, 0.024f);
            staffText.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -0.375f, -0.927f), Vector3.up);
            staffText.anchor = TextAnchor.MiddleCenter;
            var custText = LocalText("", Vector3.zero, 0f, 0.022f, new Color(0.4f, 0.9f, 1f), reg);
            custText.transform.localPosition = new Vector3(-0.16f, 0.390f, -0.182f);
            custText.transform.localRotation = Quaternion.LookRotation(new Vector3(0, -0.208f, 0.978f), Vector3.up);
            custText.anchor = TextAnchor.MiddleCenter;
            var cr = reg.gameObject.AddComponent<CashRegister>();
            Set(cr, "displayName", "till"); Set(cr, "interactDistance", 2.4f);
            Set(cr, "staffScreen", staffText); Set(cr, "customerScreen", custText);
            var drawer = till != null ? till.GetComponent<EnvProp>().Part("drawer") : null;
            if (drawer != null) { Set(cr, "drawer", drawer.transform); Set(cr, "drawerSlide", new Vector3(0, 0, 0.28f)); }

            // counter top: payment, receipts, charity, impulse
            Env("card_terminal", new Vector3(6.05f, top, -10.32f), 15f);
            Env("barcode_scanner", new Vector3(5.12f, top, -10.66f), 210f);
            Env("receipt_printer", new Vector3(6.02f, top, -10.78f), 180f);
            Env("receipt_spike", new Vector3(6.35f, top, -10.8f));
            Env("coin_tray", new Vector3(5.32f, top, -10.27f));
            Env("tip_jar", new Vector3(4.62f, top, -10.28f));
            Env("charity_box", new Vector3(4.32f, top, -10.28f));
            Env("impulse_display", new Vector3(3.95f, top, -10.35f));
            Env("lottery_stand", new Vector3(6.95f, top, -10.38f));
            Env("cctv_monitor", new Vector3(7.12f, top, -10.78f), 160f);
            Env("paper_cup_togo", new Vector3(6.6f, top, -10.82f));
            Env("clipboard_checklist", new Vector3(4.95f, top, -10.85f), 190f);
            Env("bag_dispenser_hook", new Vector3(3.0f, 0.45f, -10.55f), -90f);

            // tobacco gantry behind the counter (x 4.4..6.2: leaves the gate and the staff door clear)
            Env("tobacco_gantry", new Vector3(5.3f, 0.04f, BackWallZ + 0.23f));
            Env("age_check_sign", new Vector3(5.3f, 2.5f, BackWallZ));

            // staff side
            Env("cashier_stool", new Vector3(4.75f, 0.04f, -11.75f), 20f);
            var safe = Env("safe_office", new Vector3(7.3f, 0.04f, -11.35f), -90f);
            if (safe != null) safe.name = "Safe";
            EnvAssets.Place("cctv_dome", shop, new Vector3(7.6f, CeilY, -7.4f), Quaternion.identity);
            EnvAssets.Place("security_mirror_convex", shop, new Vector3(-7.55f, CeilY, -13.55f), Quaternion.Euler(0, 45f, 0));
        }

        private static void BuildCoffeeStation()
        {
            // two cabinets (x -1.1..1.34) against the back wall, cup waste unit at the end
            float z = BackWallZ + 0.32f;
            Env("coffee_counter_cabinet", new Vector3(-0.49f, 0.04f, z));
            Env("coffee_counter_cabinet", new Vector3(0.73f, 0.04f, z));
            Env("coffee_waste_unit", new Vector3(-1.4f, 0.04f, z));
            float top = 0.04f + 0.92f;

            var machine = EnvAssets.Place("coffee_machine", shop, new Vector3(-0.55f, top, BackWallZ + 0.3f), Quaternion.identity, false);
            if (machine != null)
            {
                machine.name = "CoffeeMachine";
                var disp = LocalText("", Vector3.zero, 0f, 0.016f, new Color(0.6f, 0.85f, 1f), machine.transform);
                disp.transform.localPosition = new Vector3(0.06f, 0.47f, 0.263f);
                disp.transform.localRotation = Quaternion.identity;
                disp.anchor = TextAnchor.MiddleCenter;
                var cm = machine.AddComponent<CoffeeMachine>();
                Set(cm, "displayName", "coffee machine"); Set(cm, "display", disp);
            }
            Env("milk_fridge_mini", new Vector3(-0.98f, top, BackWallZ + 0.24f));
            Env("cup_dispenser", new Vector3(-0.1f, top, BackWallZ + 0.1f));
            Env("lid_dispenser", new Vector3(0.35f, top, BackWallZ + 0.1f));
            Env("condiment_caddy", new Vector3(0.35f, top, -13.62f));
            Env("napkin_dispenser", new Vector3(0.62f, top, -13.6f));
            var roller = Env("hotdog_roller_grill", new Vector3(1.0f, top, -13.72f));
            if (roller != null)
            {
                roller.name = "HotDogRoller";
                var warm = PointLight("RollerWarm", Vector3.zero, new Color(1f, 0.55f, 0.25f), 0.35f, 1.4f, roller.transform, LightShadows.None);
                warm.transform.localPosition = new Vector3(0, 0.3f, 0);
            }
            Env("coffee_menu_board", new Vector3(-0.55f, 1.45f, BackWallZ));
            Env("coffee_menu_board", new Vector3(0.75f, 1.45f, BackWallZ));
        }

        private static void BuildFrontDisplays()
        {
            // newspaper rack by the door, headline about the missing girl (front towards the shop)
            var rack = Env("magazine_rack", new Vector3(1.9f, 0.04f, -7.45f), 180f);
            if (rack != null)
            {
                rack.name = "NewspaperRack";
                rack.AddComponent<ExamineInteractable>().Configure("newspaper", "Read",
                    "RIGI ANZEIGER, Küssnacht. \"Missing: search for 17-year-old continues. Last seen on Luzernerstrasse in Merlischachen, shortly after 10 p.m.\" Under it, a photo of the Rigiblick forecourt. Taken from the road. At night.");
            }
            Env("chest_freezer_stocked", new Vector3(6.5f, 0.04f, -7.6f), 180f);
            Env("wet_floor_sign", new Vector3(-6.0f, 0.04f, -8.3f), 30f);
            Env("waste_bin_swing", new Vector3(0.95f, 0.04f, -7.6f), 180f);
            Env("basket_stack_stand", new Vector3(-1.6f, 0.04f, -7.5f), 180f);
            Env("poster_promo_a", new Vector3(-7.98f, 2.0f, -7.6f), 90f);
            Env("fire_extinguisher_wall", new Vector3(7.98f, 0.15f, -8.2f), -90f);
            Env("wall_clock", new Vector3(0, 2.45f, BackWallZ));
        }

        private static void BuildStorage()
        {
            // boltless shelving along the back wall (z -18), from x -6.0 so the exit door (x -7.1..-6.1) stays clear
            float zr = -17.98f + 0.305f;
            foreach (var x in new[] { -5.29f, -3.88f, -2.47f, -1.06f, 0.35f })
                Env("shelving_boltless_stocked", new Vector3(x, 0.04f, zr));

            // drink crates + wrapped pallet of water
            for (int i = 0; i < 9; i++)
                Env("crate_bottles", new Vector3(-1.6f - (i / 3) * 0.45f, 0.04f + (i % 3) * 0.26f, -16.6f));
            Env("pallet_drinks_wrapped", new Vector3(-1.6f, 0.04f, -15.3f));
            Env("roll_cage", new Vector3(-3.3f, 0.04f, -15.4f));
            Env("boxes_flat_stack", new Vector3(-6.8f, 0.04f, -15.4f), 10f);

            // the four stock boxes for the restock task
            for (int i = 0; i < 4; i++)
            {
                var b = Env("box_closed", new Vector3(-5.35f + (i % 2) * 0.62f, 0.04f, -15.2f - (i / 2) * 0.55f), 0f, false);
                if (b == null) continue;
                b.name = "StockBox";
                b.AddComponent<Rigidbody>().mass = 6f;
                var carry = b.AddComponent<Carryable>();
                Set(carry, "displayName", "stock box"); Set(carry, "itemTag", "stockbox"); Set(carry, "holdOffset", new Vector3(0f, -0.35f, 0.75f));
            }
            LocalText("RESTOCK\nSHOP", new Vector3(-5.05f, 0.75f, -14.7f), 180f, 0.06f, new Color(0.2f, 0.15f, 0.1f));

            // coffee beans (carryable) on top of the crate stack
            var beans = Env("prod_coffee_beans_bag", new Vector3(-1.6f, 0.04f + 0.78f, -16.6f), 0f, false);
            if (beans != null)
            {
                beans.name = "CoffeeBeans";
                beans.AddComponent<Rigidbody>().mass = 1f;
                var bc = beans.AddComponent<Carryable>();
                Set(bc, "displayName", "coffee beans (1 kg)"); Set(bc, "itemTag", "beans");
            }

            // emergency exit (chained) on the back wall - kept as before: the horror rig uses ExitDoorExamine
            C("ExitDoor", new Vector3(-6.6f, 1.05f, -17.95f), new Vector3(1.0f, 2.1f, 0.06f), Mat("ExitDoorGrey", new Color(0.4f, 0.42f, 0.42f), 0.35f, 0.3f, 0.4f), false);
            C("PanicBar", new Vector3(-6.6f, 1.0f, -17.89f), new Vector3(0.85f, 0.05f, 0.06f), PropKit.Chrome, false);
            C("Chain", new Vector3(-6.6f, 1.0f, -17.86f), new Vector3(0.95f, 0.03f, 0.02f), PropKit.Metal, false);
            C("Padlock", new Vector3(-6.3f, 0.95f, -17.85f), new Vector3(0.06f, 0.08f, 0.03f), Mat("Brass", new Color(0.7f, 0.55f, 0.2f), 0.2f, 0.6f), false);
            var exitSign = EnvAssets.Place("exit_sign_lit", shop, new Vector3(-6.6f, CeilY, -17.85f), Quaternion.identity);
            if (exitSign != null) exitSign.name = "ExitSign";
            var exitEx = new GameObject("ExitDoorExamine").transform; exitEx.SetParent(shop, false); exitEx.localPosition = new Vector3(-6.6f, 1.05f, -17.85f);
            var ebc = exitEx.gameObject.AddComponent<BoxCollider>(); ebc.size = new Vector3(1.0f, 2.1f, 0.15f);
            exitEx.gameObject.AddComponent<ExamineInteractable>().Configure("emergency exit", "Check",
                "Emergency exit. The panic bar is chained shut with a padlock, which is definitely not allowed. Someone wrote on the door in marker: DO NOT OPEN. NO MATTER WHO KNOCKS.");
            var exitLight = PointLight("ExitGlow", Vector3.zero, new Color(0.2f, 1f, 0.4f), 0.4f, 2.5f, shop, LightShadows.None);
            exitLight.transform.localPosition = new Vector3(-6.6f, 2.2f, -17.6f);
        }
    }
}
