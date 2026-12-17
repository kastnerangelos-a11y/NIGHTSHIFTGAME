using System.Collections.Generic;
using System.Linq;
using NightShift.Shift;
using NightShift.World;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Sales floor built from the Blender environment library (BlenderSource/EnvironmentAssets): refrigerators,
    /// gondola shelving and their stock. Shelves are stocked here from the product library, so every unit differs
    /// and the restock gaps of the shift task stay real, empty shelf runs.
    /// </summary>
    public static partial class VillageBuilder
    {
        private static System.Random stockRng;

        /// <summary>Places an environment asset in shop space (yaw 0 = its front faces the street, +Z).</summary>
        private static GameObject Env(string id, Vector3 pos, float yaw = 0f, bool isStatic = true, Transform parent = null)
            => EnvAssets.Place(id, parent ?? shop, pos, Quaternion.Euler(0, yaw, 0), isStatic);

        /// <summary>Tries the ids in order and places the first one that exists.</summary>
        private static GameObject EnvAny(Vector3 pos, float yaw, params string[] ids)
        {
            foreach (var id in ids) if (EnvAssets.Has(id)) return Env(id, pos, yaw);
            Debug.LogWarning("[Env] none of these assets is imported: " + string.Join(", ", ids));
            return null;
        }

        /// <summary>
        /// Stocks one shelf run of a placed unit. Asset space: front = +Z. side = +1 for the unit's front face, -1 for
        /// the rear face of a double-sided gondola. zFront = distance of the shelf's front edge from the unit's middle.
        /// </summary>
        private static int StockRun(EnvStock st, GameObject unit, int side, float halfWidth, float y, float zFront, float depth,
            IList<string> ids, int maxDeep = 3, float hole = 0.06f, float clear = 10f, float from = 0f, float to = 1f)
        {
            var tr = unit.transform;
            var space = tr.parent;
            Vector3 Dir(Vector3 v) => space.InverseTransformDirection(tr.TransformDirection(v));
            float len = halfWidth * 2f;
            var a = EnvAssets.At(unit, new Vector3(side * (halfWidth - len * from), y, side * zFront));
            return st.FillRow(ids, a, Dir(Vector3.left * side), Dir(Vector3.back * side), len * (to - from), depth, stockRng, maxDeep, hole, 2, 4, clear);
        }

        private static GameObject StockObject(string name, EnvStock st, Transform parent)
        {
            var mesh = st.ToMesh(name, out var mats);
            if (mesh == null) return null;
            // only the channels the product materials use (no lightmap UVs: the stock is lit by probes); compressed on disk
            mesh.uv2 = null; mesh.colors32 = null;
            MeshUtility.SetMeshCompression(mesh, ModelImporterMeshCompression.High);
            MeshUtility.Optimize(mesh);
            Debug.Log($"[Night Shift] Stock mesh {name}: {mesh.vertexCount} verts, {mesh.triangles.Length / 3} tris, {mats.Length} materials");
            AssetDatabase.CreateAsset(mesh, $"{ModelDir}/{name}.asset");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            // the goods sit inside cabinets and shelves whose own meshes cast the shadows; packed products casting too
            // cost a full extra pass of ~1M triangles per shadowed light (six for a point light) for no visible change
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.isStatic = true;
            return go;
        }

        private static string[] Stock(params string[] ids) => ids.Where(EnvStock.Has).ToArray();

        // ------------------------------------------------------------------ refrigerators (west wall)

        // shelf surfaces of fridge_upright (asset space y), see FRIDGE_SHELVES in assets_benchmark.py
        private static readonly float[] FridgeShelfY = { 0.229f, 0.523f, 0.828f, 1.133f, 1.438f };

        private static void BuildFridges()
        {
            stockRng = new System.Random(7031);
            EnvStock.ResetCache();
            // what each cooler holds, bottom shelf to top shelf
            var plans = new[]
            {
                new[] { Stock("beer_bottle", "beer_dark_bottle"), Stock("beer_can", "beer_dark_can"), Stock("beer_can", "beer_dark_can", "wine_white"), Stock("beer_bottle", "beer_dark_bottle"), Stock("beer_can", "energy_shot") },
                new[] { Stock("water_still_pet", "water_sparkling_pet"), Stock("water_still_pet"), Stock("water_sparkling_pet", "sports_drink"), Stock("water_still_pet", "water_sparkling_pet"), Stock("water_still_pet") },
                new[] { Stock("cola_pet", "cola_zero_pet"), Stock("cola_can", "cola_zero_can"), Stock("cola_pet"), Stock("soda_orange_pet", "soda_lemon_pet"), Stock("soda_orange_can", "soda_lemon_can") },
                new[] { Stock("icetea_pet", "icetea_lemon_pet"), Stock("soda_lemon_pet", "soda_orange_pet"), Stock("icetea_pet"), Stock("cola_zero_pet", "icetea_lemon_pet"), Stock("soda_orange_can", "cola_can") },
                new[] { Stock("energy_can", "energy_blue_can"), Stock("energy_can"), Stock("energy_blue_can", "icecoffee_can"), Stock("icecoffee_can", "energy_can"), Stock("energy_blue_can", "energy_shot") },
                new[] { Stock("smoothie_berry", "smoothie_mango"), Stock("juice_carton", "juice_apple_carton"), Stock("smoothie_mango", "choco_milk_brick"), Stock("icecoffee_can", "smoothie_berry"), Stock("choco_milk_brick") },
                new[] { Stock("milk_carton"), Stock("yoghurt_cup", "choco_milk_brick"), Stock("milk_carton", "juice_carton"), Stock("yoghurt_cup"), Stock("butter_block", "cheese_wedge", "yoghurt_cup") },
                new[] { Stock("sandwich_ham", "sandwich_cheese"), Stock("sandwich_cheese", "sandwich_ham"), Stock("salami_sliced", "cheese_wedge", "sandwich_ham"), Stock("yoghurt_cup", "smoothie_berry"), Stock("sandwich_ham") },
            };
            const float unitW = 0.70f, wallX = -7.99f;
            float z0 = -10.6f - unitW * plans.Length / 2f;
            var chunks = new List<EnvStock>();
            for (int i = 0; i < plans.Length; i++)
            {
                if (i % 2 == 0) chunks.Add(new EnvStock());
                var st = chunks[chunks.Count - 1];
                float zc = z0 + unitW * (i + 0.5f);
                var unit = Env("fridge_upright", new Vector3(wallX + 0.36f, 0.04f, zc), 90f);
                if (unit == null) return;
                EnvAssets.Usable(unit, "fridge door", "Open", "Close", "door");
                for (int s = 0; s < FridgeShelfY.Length; s++)
                    if (plans[i][s].Length > 0)
                        StockRun(st, unit, +1, 0.295f, FridgeShelfY[s], 0.245f, 0.50f, plans[i][s], 4, 0.08f, s == 4 ? 0.255f : 0.275f);
                // the cabinet's own light (goes out in a power cut)
                var l = PointLight("FridgeGlow", Vector3.zero, new Color(0.85f, 0.93f, 1f), 0.5f, 2.2f, shop, LightShadows.None);
                l.transform.localPosition = new Vector3(wallX + 0.75f, 1.75f, zc);
            }
            // glowing parts of the cabinets (header sign, light strips) dim with the power
            foreach (var r in shop.GetComponentsInChildren<EnvProp>(true))
                if (r.id == "fridge_upright")
                    foreach (var mr in r.GetComponentsInChildren<MeshRenderer>(true)) if (mr.GetComponent<EnvPart>() == null) mr.gameObject.name = "FridgeLED";
            // one object per chunk: frustum culling drops the parts out of view (one merged mesh was always drawn whole)
            for (int c = 0; c < chunks.Count; c++) StockObject($"Products_Fridges_{c}", chunks[c], shop);
            // end panels close the bank against the wall niches
            foreach (var z in new[] { -12.4f, -8.8f })
            {
                var l = PointLight("FridgeGlow", Vector3.zero, new Color(0.85f, 0.92f, 1f), 0.6f, 3.2f, shop, LightShadows.None);
                l.transform.localPosition = new Vector3(-6.9f, 1.6f, z);
            }
            var hum = new GameObject("FridgeHum"); hum.transform.SetParent(shop, false); hum.transform.localPosition = new Vector3(-7.6f, 2.3f, -10.6f);
            ApartmentBuilder.AddAmbient(hum, NightShift.Audio.AmbientKind.FridgeHum, 0.18f, 1f, 7f);
        }

        // ------------------------------------------------------------------ gondolas (centre shelving with restock gaps)

        // shelf surfaces and depths of gondola_shelf (GONDOLA_LEVELS in assets_benchmark.py)
        private static readonly float[] GondolaY = { 0.146f, 0.50f, 0.80f, 1.08f, 1.34f };
        private static readonly float[] GondolaDepth = { 0.43f, 0.34f, 0.34f, 0.30f, 0.30f };
        private static readonly float[] GondolaClear = { 0.33f, 0.27f, 0.25f, 0.235f, 0.42f };

        private static void BuildGondolas()
        {
            stockRng = new System.Random(6402);
            var chips = Stock("chips_paprika", "chips_nature", "peanut_flips");
            var nuts = Stock("peanuts_bag", "pasta_bag", "gummy_bears", "sour_sweets", "cough_drops");
            var sweets = Stock("gummy_bears", "sour_sweets", "mints_tin", "gum_pack");
            var choc = Stock("chocolate_bar", "chocolate_bar_dark");
            var bars = Stock("candy_bar", "candy_bar_nut", "protein_bar", "gum_pack");
            var noodles = Stock("noodle_cup", "noodle_cup_hot", "soup_sachet");
            var tins = Stock("ravioli_tin", "soup_tin", "tuna_tin", "cat_food_tin");
            var biscuits = Stock("biscuits_box", "tea_box", "cereal_box");
            var breakfast = Stock("cereal_box", "jam_jar", "instant_coffee_jar", "coffee_beans_bag", "tea_box");
            var bigDrinks = Stock("cola_pet15", "water_still_pet15", "icetea_pet15", "water_sparkling_pet15");
            var wine = Stock("wine_red", "wine_white", "spirit_herb", "spirit_kirsch", "wine_bagbox");
            var oil = Stock("motor_oil", "screenwash_5l", "exhaust_fluid_10l", "deicer_spray");
            var car = Stock("deicer_spray", "air_freshener", "batteries_aa", "phone_cable", "lighter", "road_map");
            var house = Stock("toilet_paper_4", "kitchen_roll_2", "tissues_pocket", "dish_soap", "cat_food_tin", "dog_treats");
            var pantry = Stock("pasta_bag", "sugar_bag", "flour_bag", "rice_bag", "ketchup", "mustard_tube");
            string[] Or(string[] a, string[] b) => a.Length > 0 ? a : b;
            oil = Or(oil, tins); car = Or(car, bars); house = Or(house, biscuits); pantry = Or(pantry, tins);

            // run x → (west face levels bottom..top, east face levels bottom..top)
            var faces = new Dictionary<(float, int), string[][]>
            {
                { (-5.2f, -1), new[] { bigDrinks, chips, chips, nuts, sweets } },
                { (-5.2f, +1), new[] { wine, biscuits, choc, bars, sweets } },
                { (-2.2f, -1), new[] { pantry, breakfast, noodles, tins, biscuits } },
                { (-2.2f, +1), new[] { oil, oil, house, car, car } },
            };
            // the shift's restock task: (run, side, bay, level, category) - one whole shelf of one bay is sold out
            var gaps = new List<(float x, int side, int bay, int level, string cat, string[] ids)>
            {
                (-5.2f, -1, 1, 2, "chips", chips),
                (-5.2f, +1, 2, 2, "chocolate", choc),
                (-2.2f, -1, 0, 2, "instant noodles", noodles),
                (-2.2f, +1, 1, 1, "motor oil", oil),
            };
            const float bayW = 1.25f;
            const int bays = 3;
            float zMid = -10.7f;
            var chunks = new Dictionary<(float, int), EnvStock>();
            foreach (var xc in new[] { -5.2f, -2.2f })
            {
                var g = new GameObject("Gondola").transform; g.SetParent(shop, false);
                for (int b = 0; b < bays; b++)
                {
                    float zc = zMid + (b - (bays - 1) / 2f) * bayW;
                    // bay front (+Z of the asset) faces east (+X): yaw 90
                    var unit = EnvAssets.Place("gondola_shelf", g, new Vector3(xc, 0.04f, zc), Quaternion.Euler(0, 90f, 0));
                    if (unit == null) return;
                    foreach (int side in new[] { -1, +1 })
                    {
                        int assetSide = side;        // asset +Z = shop +X
                        var levels = faces[(xc, side)];
                        for (int lv = 0; lv < GondolaY.Length; lv++)
                        {
                            float zFront = 0.006f + GondolaDepth[lv] - 0.012f;
                            var gap = gaps.Find(q => q.x == xc && q.side == side && q.bay == b && q.level == lv);
                            if (gap.cat == null)
                            {
                                // neighbouring bays continue the same category with a shifted mix
                                var ids = levels[lv].Skip(b % Mathf.Max(1, levels[lv].Length)).Concat(levels[lv]).ToArray();
                                if (!chunks.TryGetValue((xc, side), out var st)) chunks[(xc, side)] = st = new EnvStock();
                                StockRun(st, unit, assetSide, 0.575f, GondolaY[lv], zFront, GondolaDepth[lv] - 0.03f, ids, 3, 0.07f, GondolaClear[lv]);
                                continue;
                            }
                            var fill = new EnvStock();
                            StockRun(fill, unit, assetSide, 0.575f, GondolaY[lv], zFront, GondolaDepth[lv] - 0.03f, gap.ids, 3, 0f, GondolaClear[lv]);
                            var filled = StockObject($"Restock_{gap.cat.Replace(' ', '_')}", fill, shop);
                            if (filled != null) { filled.isStatic = false; filled.SetActive(false); }
                            var tag = C("SoldOutTag", new Vector3(xc + side * (0.006f + GondolaDepth[lv] + 0.008f), 0.04f + GondolaY[lv] - 0.016f, zc), new Vector3(0.004f, 0.034f, 0.2f),
                                Mat("SoldOutRed", new Color(0.85f, 0.1f, 0.1f), 0.05f, 0.3f), false);
                            var spot = new GameObject("RestockSpot_" + gap.cat).transform;
                            spot.SetParent(shop, false);
                            spot.localPosition = new Vector3(xc + side * (0.006f + GondolaDepth[lv] / 2), 0.04f + GondolaY[lv] + 0.13f, zc);
                            var bc = spot.gameObject.AddComponent<BoxCollider>();
                            bc.isTrigger = true; bc.size = new Vector3(GondolaDepth[lv] + 0.04f, 0.26f, bayW - 0.1f);
                            var rs = spot.gameObject.AddComponent<RestockSpot>();
                            Set(rs, "displayName", "shelf"); Set(rs, "filledProducts", filled); Set(rs, "priceTagEmpty", tag); Set(rs, "category", gap.cat);
                        }
                    }
                }
            }
            foreach (var kv in chunks) StockObject($"Products_Gondola_{(kv.Key.Item1 < -3f ? "A" : "B")}{(kv.Key.Item2 < 0 ? "west" : "east")}", kv.Value, shop);
        }
    }
}
