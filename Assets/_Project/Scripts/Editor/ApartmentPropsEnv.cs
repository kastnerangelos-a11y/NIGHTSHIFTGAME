using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.World;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Kitchen and bathroom of the flat, furnished with the Blender environment library
    /// (BlenderSource/EnvironmentAssets, modules apartment_wet / products). Room coordinates: south wall at z 0.06,
    /// north wall of the bathroom at z 2.94. Prefab front = +Z; yaw 0 faces north, 90 east, 180 south, -90 west.
    /// </summary>
    public static partial class ApartmentProps
    {
        private const float SouthWall = 0.06f, NorthWallBath = 2.94f;

        private static GameObject Env(string id, Vector3 pos, float yaw = 0f, bool isStatic = true)
            => EnvAssets.Place(id, Parent, pos, Quaternion.Euler(0, yaw, 0), isStatic);

        /// <summary>A product from the shop library you can pick up and eat.</summary>
        private static GameObject FoodEnv(string productId, Vector3 pos, float yaw, string label, float nutrition, string msg)
        {
            var go = Env("prod_" + productId, pos, yaw, false);
            if (go == null) return null;
            go.name = label;
            if (go.GetComponentInChildren<Collider>() == null) { var bc = go.AddComponent<BoxCollider>(); var s = EnvAssets.Size("prod_" + productId); bc.size = s; bc.center = new Vector3(0, s.y / 2, 0); }
            var rb = go.GetComponent<Rigidbody>();      // Unity objects: no ?? (fake null)
            if (rb == null) rb = go.AddComponent<Rigidbody>();
            rb.mass = 0.3f; rb.isKinematic = true; rb.interpolation = RigidbodyInterpolation.Interpolate;
            var c = go.AddComponent<Carryable>();
            Set(c, "displayName", label); Set(c, "nutrition", nutrition); Set(c, "eatMessage", msg);
            return go;
        }

        /// <summary>Lowers the main box collider of a unit to its worktop height (taps and splashbacks stay open).</summary>
        private static void WorktopCollider(GameObject unit, float top)
        {
            if (unit == null) return;
            foreach (var bc in unit.GetComponents<BoxCollider>())
            {
                if (bc.isTrigger || bc.size.y <= top + 0.01f) continue;
                var c = bc.center; var s = bc.size;
                float bottom = c.y - s.y / 2;
                s.y = top - bottom; c.y = bottom + s.y / 2;
                bc.center = c; bc.size = s;
            }
        }

        /// <summary>
        /// Replaces the solid box of a front-opening cabinet (fridge) with walls, top, bottom and shelf boards, so
        /// things inside can be seen, reached and stand on the shelves. Prefab space: front = +Z.
        /// </summary>
        private static void HollowCabinet(GameObject unit, float wall, params float[] shelves)
        {
            var size = unit.GetComponent<EnvProp>().size;
            foreach (var bc in unit.GetComponents<BoxCollider>()) Object.DestroyImmediate(bc);
            float w = size.x, h = size.y, d = size.z;
            void Box(Vector3 c, Vector3 s) { var b = unit.AddComponent<BoxCollider>(); b.center = c; b.size = s; }
            Box(new Vector3(0, h / 2, -d / 2 + wall / 2), new Vector3(w, h, wall));                 // back
            Box(new Vector3(-w / 2 + wall / 2, h / 2, 0), new Vector3(wall, h, d));                 // sides
            Box(new Vector3(w / 2 - wall / 2, h / 2, 0), new Vector3(wall, h, d));
            Box(new Vector3(0, h - wall / 2, 0), new Vector3(w, wall, d));                           // top
            foreach (var y in shelves) Box(new Vector3(0, y - 0.01f, -0.02f), new Vector3(w - 2 * wall, 0.02f, d - 0.12f));
            Box(new Vector3(0, shelves.Length > 0 ? (shelves[0] - 0.02f) / 2 : 0.05f, 0), new Vector3(w, shelves.Length > 0 ? shelves[0] - 0.02f : 0.1f, d));   // plinth
        }

        // ------------------------------------------------------------------ kitchen (along the south wall of the hall)

        private static void Kitchen()
        {
            var k = Group("Kitchen");
            var prev = Parent; Parent = k;
            float zRun = SouthWall + 0.315f;

            // base run: sink unit, cooker, drawer unit (1.7 m from x 1.8)
            var sink = Env("kitchen_sink_unit", new Vector3(2.20f, 0, zRun));
            WorktopCollider(sink, 0.95f);              // the box ends at the worktop, not at the tap
            Env("cooker_freestanding", new Vector3(2.90f, 0, zRun));
            Env("kitchen_drawer_unit", new Vector3(3.35f, 0, zRun));
            Env("kitchen_wall_cabinet", new Vector3(1.775f, 1.57f, SouthWall));
            Env("kitchen_wall_cabinet", new Vector3(2.325f, 1.57f, SouthWall));
            Env("extractor_hood", new Vector3(2.90f, 1.67f, SouthWall));

            // hob and worktops (sink unit: drainer x 1.8..2.2, bowl 2.23..2.57; drawer unit x 3.2..3.5)
            Env("frying_pan", new Vector3(2.83f, 0.912f, 0.47f), 190f);
            Env("saucepan_lidded", new Vector3(3.04f, 0.912f, 0.22f), 180f);
            Env("toaster_two_slice", new Vector3(3.35f, 0.95f, 0.22f), 90f);
            Env("kettle_electric", new Vector3(3.35f, 0.95f, 0.54f), 200f);
            Env("dish_rack", new Vector3(2.0f, 0.95f, 0.30f), 90f);
            Env("dish_soap_sponge", new Vector3(2.0f, 0.95f, 0.62f));
            Env("utensil_jar", new Vector3(2.50f, 0.95f, 0.13f));
            var dishes = Env("dirty_dishes", new Vector3(2.40f, 0.735f, 0.38f), 15f, false);
            if (dishes != null)
            {
                dishes.name = "DirtyDishes";
                dishes.AddComponent<EnvInside>().container = sink != null ? sink.transform : null;
                Examine(dishes, "dishes", "Look at", "You'll wash them tomorrow. You said that yesterday.");
            }
            Env("tea_towel_hooks", new Vector3(3.35f, 1.05f, SouthWall));
            Env("spice_rack", new Vector3(3.30f, 1.25f, SouthWall));
            Env("note_shopping_list", new Vector3(1.6f, 1.45f, SouthWall));

            // fridge against the west wall, door towards the room (+X); hollow, so the food inside can be taken
            var fridge = Env("fridge_freezer_flat", new Vector3(0.38f, 0, 1.9f), 90f);
            if (fridge != null)
            {
                fridge.name = "Fridge";
                HollowCabinet(fridge, 0.04f, 0.192f, 0.453f, 0.663f, 0.863f, 1.102f);
                var light = PointLight("FridgeLight", new Vector3(0.45f, 1.05f, 1.9f), new Color(0.9f, 0.95f, 1f), 0.8f, 1.6f, k, LightShadows.None);
                EnvAssets.Usable(fridge, "fridge", "Open", "Close", "door");
                EnvAssets.Usable(fridge, "freezer", "Open", "Close", "door_freezer");
                var door = fridge.GetComponent<EnvProp>().Part("door");
                if (door != null && door.GetComponent<EnvPartUse>() is EnvPartUse use) Set(use, "interiorLight", light);
                ApartmentBuilder.AddAmbient(fridge, AmbientKind.FridgeHum, 0.06f, 1f, 3f);
                // food you can take, on the shelves inside
                FoodEnv("sandwich_ham", new Vector3(0.36f, 0.453f, 1.80f), 90f, "sandwich", 35f, "Ham sandwich from the station shop. Best before yesterday. Tastes fine. Probably.");
                FoodEnv("yoghurt_cup", new Vector3(0.40f, 0.663f, 2.02f), 90f, "yogurt", 15f, "Strawberry. The lid was already open.");
                FoodEnv("milk_carton", new Vector3(0.36f, 0.192f, 2.0f), 90f, "milk", 10f, "Sour. You drink it anyway.");
            }
            Env("kitchen_shelf_food", new Vector3(0.06f, 1.65f, 1.9f), 90f);

            // corner: bin, rubbish, recycling
            Env("pedal_bin", new Vector3(3.33f, 0, 0.85f), -90f);
            Env("rubbish_bag_tied", new Vector3(3.30f, 0, 1.20f), 200f);
            Env("recycling_corner", new Vector3(3.10f, 0, 1.80f), -90f);

            // table with two chairs; coffee, fruit, the mug, noodles
            Env("kitchen_table_small", new Vector3(2.4f, 0, 2.2f));
            Env("chair_kitchen_wood", new Vector3(3.03f, 0, 2.36f), -90f);   // no room between table and wall
            Env("chair_folding", new Vector3(1.75f, 0, 2.2f), 95f);
            Env("coffee_maker_filter", new Vector3(2.55f, 0.74f, 2.05f), 160f);
            Env("fruit_bowl", new Vector3(2.22f, 0.74f, 2.32f));
            Env("paper_towel_holder", new Vector3(2.14f, 0.74f, 1.97f));
            var mug = Env("mug_rigi", new Vector3(2.68f, 0.74f, 2.30f), 30f);
            if (mug != null) mug.name = "MyMug_Kitchen";
            FoodEnv("noodle_cup", new Vector3(2.52f, 0.74f, 2.44f), 0f, "instant noodles", 25f, "You eat them dry, straight from the cup. It's not food so much as salt.");
            PropKit.Stain(k, new Vector3(2.6f, 0.002f, 1.0f), new Vector3(90, 0, 0), 0.5f, new Color(0.3f, 0.25f, 0.15f));

            Parent = prev;
        }

        // ------------------------------------------------------------------ bathroom (x 3.6..6, z 0..3)

        private static void Bathroom()
        {
            var b = Group("Bathroom");
            var prev = Parent; Parent = b;

            // tub along the east wall, room side facing west, mixer at the south end
            var tub = Env("bathtub_shower", new Vector3(5.55f, 0, 0.95f), -90f);
            if (tub != null)
            {
                var water = tub.GetComponent<EnvProp>().Part("water");
                Examine(water != null ? water.gameObject : tub, "bathtub", "Look at", "Grey, still water. You don't remember running a bath.");
            }
            Env("shower_curtain_rail", new Vector3(5.17f, 2.0f, 0.95f), 90f);
            Env("shampoo_bottles", new Vector3(5.85f, 0.56f, 1.55f), -90f);

            Env("toilet_wc", new Vector3(4.2f, 0, SouthWall + 0.355f));
            Env("toilet_roll_holder", new Vector3(4.65f, 0.58f, SouthWall));
            Env("toilet_brush", new Vector3(3.85f, 0, 0.20f));
            Env("toilet_paper_pack", new Vector3(4.75f, 0, 0.30f), 20f);

            Env("wash_basin_pedestal", new Vector3(4.2f, 0, NorthWallBath - 0.22f), 180f);
            var cab = Env("mirror_cabinet", new Vector3(4.2f, 1.25f, NorthWallBath), 180f);
            if (cab != null) Examine(cab, "mirror", "Look in", "You look tired. You always look tired. There's a handprint on the glass at head height - on the other side.");
            Env("cosmetics_shelf", new Vector3(4.2f, 1.0f, NorthWallBath), 180f);
            Env("bathroom_bin", new Vector3(4.62f, 0, 2.80f), 180f);
            Env("towel_rail_towels", new Vector3(4.95f, 0.75f, NorthWallBath), 180f);
            Env("washing_machine", new Vector3(5.6f, 0, NorthWallBath - 0.31f), 180f);
            Env("bath_mat", new Vector3(4.9f, 0, 1.2f), 90f);
            Env("bathroom_scales", new Vector3(3.95f, 0, 1.6f), 15f);

            var mould = new Color(0.08f, 0.1f, 0.07f);
            PropKit.Stain(b, new Vector3(5.93f, 2.2f, 0.2f), new Vector3(0, 90, 0), 0.6f, mould);
            PropKit.Stain(b, new Vector3(5.6f, ApartmentBuilder.H - 0.002f, 0.4f), new Vector3(-90, 0, 0), 0.8f, mould);
            PropKit.Stain(b, new Vector3(5.2f, 0.002f, 1.9f), new Vector3(90, 0, 0), 0.4f, new Color(0.25f, 0.2f, 0.1f));

            var amb = new GameObject("BathAmbience");
            amb.transform.SetParent(b, false); amb.transform.localPosition = new Vector3(5.5f, 0.8f, 0.95f);
            ApartmentBuilder.AddAmbient(amb, AmbientKind.Static, 0.02f, 1f, 4f);

            Parent = prev;
        }
    }
}
