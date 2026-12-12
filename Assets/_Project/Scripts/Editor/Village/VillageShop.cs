using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Audio;
using NightShift.Interaction;
using NightShift.Shift;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Walk-in interior of the Rigiblick shop (Phase 4): sales floor with shelves full of packaged goods,
    /// drinks fridges, counter + till, coffee/hot-dog station, storage room, office with time clock and CCTV.
    /// All coordinates are local to the gas station root (+Z points to Luzernerstrasse). Shop footprint:
    /// x -8..8, z -18..-7 (sales floor z -14..-7, storage + office behind).
    /// </summary>
    public static partial class VillageBuilder
    {
        private static Transform shop;
        private static System.Random prng;

        private const float CeilY = 3.2f;

        // ------------------------------------------------------------------ helpers

        private static GameObject C(string name, Vector3 pos, Vector3 size, Material m, bool col = true, Transform parent = null)
        {
            var g = Child(parent ?? shop, PrimitiveType.Cube, pos, size, m, col);
            g.name = name;
            return g;
        }

        private static GameObject Cyl(string name, Vector3 pos, Vector3 scale, Material m, bool col = false, Vector3? euler = null, Transform parent = null)
        {
            var g = Child(parent ?? shop, PrimitiveType.Cylinder, pos, scale, m, col);
            g.name = name;
            if (euler.HasValue) g.transform.localEulerAngles = euler.Value;
            return g;
        }

        private static TextMesh LocalText(string text, Vector3 localPos, float yawLocal, float h, Color c, Transform parent = null)
        {
            var p = parent ?? shop;
            return AddText(p, text, p.TransformPoint(localPos), p.rotation * Quaternion.Euler(0, yawLocal, 0), h, c);
        }

        private static float R(float a, float b) => a + (float)prng.NextDouble() * (b - a);

        private static Texture2D SaveTex(string name, Texture2D tex)
        {
            string path = $"{TexDir}/T_{name}.png";
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material TexMat(string name, Texture2D tex, float smooth, Vector2 tiling, Color? emission = null)
        {
            string path = $"{MatDir}/M_{name}.mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
            m.mainTexture = tex; m.mainTextureScale = tiling; m.color = Color.white;
            m.SetFloat("_Glossiness", smooth);
            m.enableInstancing = true;
            if (emission.HasValue) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emission.Value); m.SetTexture("_EmissionMap", tex); }
            EditorUtility.SetDirty(m);
            return m;
        }

        /// <summary>Procedural packaging label: 0 bag/box, 1 bottle, 2 can, 3 cigarette pack, 4 carton/jug.</summary>
        private static Material Pack(string name, Color baseC, Color accent, int style)
        {
            return PackLabel(name, baseC, accent, style);
        }

        private static Material PackOld(string name, Color baseC, Color accent, int style)
        {
            const int S = 64;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, false);
            var px = new Color[S * S];
            var rnd = new System.Random(name.GetHashCode());
            Color white = new Color(0.93f, 0.92f, 0.88f), ink = new Color(0.08f, 0.08f, 0.09f);
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                float v = y / (float)S;
                Color c = baseC * (0.85f + 0.25f * v);
                switch (style)
                {
                    case 0:
                        if (y > 52) c = accent;
                        else if (y < 6) c = accent * 0.8f;
                        float ex = (x - 32) / 21f, ey = (y - 30) / 13f;
                        if (ex * ex + ey * ey < 1f) c = white;
                        if (ex * ex + ey * ey < 1f && y > 27 && y < 34 && x > 16 && x < 48 && (x / 3) % 3 != 0) c = ink;
                        if (y > 12 && y < 18 && x > 10 && x < 30) c = accent;
                        break;
                    case 1:
                        if (y > 55) c = accent;
                        else if (y > 18 && y < 40) { c = white; if (y > 24 && y < 33 && x > 8 && x < 56 && (x / 4) % 3 != 2) c = accent; }
                        else c = baseC * (0.7f + 0.3f * Mathf.Abs(Mathf.Sin(x * 0.2f)));
                        break;
                    case 2:
                        if (y > 58 || y < 4) c = new Color(0.75f, 0.76f, 0.78f);
                        else if (Mathf.Abs((x - y * 0.6f) % 40) < 9) c = accent;
                        if ((x - 20) * (x - 20) + (y - 34) * (y - 34) < 90) c = white;
                        break;
                    case 3:
                        if (y < 30) { c = white; if (y > 4 && y < 26 && x > 4 && x < 60 && (x < 7 || x > 56 || y < 7 || y > 23)) c = ink; if (y > 10 && y < 20 && x > 10 && x < 54 && (x / 2) % 3 != 0) c = ink; }
                        else if (y > 44 && y < 50) c = accent;
                        break;
                    case 4:
                        if (y > 48) c = white;
                        if (y > 52 && y < 60 && x > 6 && x < 58 && (x / 3) % 4 != 0) c = accent;
                        if (y < 10) c = accent * 0.9f;
                        break;
                }
                float n = (float)rnd.NextDouble() * 0.05f;
                px[y * S + x] = new Color(c.r - n, c.g - n, c.b - n);
            }
            tex.SetPixels(px); tex.Apply();
            var saved = SaveTex("Pack_" + name, tex);
            return TexMat("Pack_" + name, saved, style == 1 || style == 2 ? 0.6f : 0.35f, Vector2.one);
        }

        private static Material GridTex(string name, Color tile, Color grout, int tiles, float smooth, Vector2 tiling, float noise = 0.04f)
        {
            const int S = 128;
            var tex = new Texture2D(S, S, TextureFormat.RGB24, true);
            var rnd = new System.Random(name.GetHashCode());
            int cell = S / tiles;
            var px = new Color[S * S];
            for (int y = 0; y < S; y++)
            for (int x = 0; x < S; x++)
            {
                bool g = x % cell < 2 || y % cell < 2;
                float n = ((float)rnd.NextDouble() - 0.5f) * noise;
                int cx = x / cell, cy = y / cell;
                float tileShade = ((cx * 7 + cy * 13) % 5) * 0.012f;
                var c = g ? grout : tile * (1f - tileShade);
                px[y * S + x] = new Color(c.r + n, c.g + n, c.b + n);
            }
            tex.SetPixels(px); tex.Apply();
            return TexMat(name, SaveTex(name, tex), smooth, tiling);
        }

        private struct PType
        {
            public Vector3 size;      // x = width along shelf, y = height, z = depth
            public Material[] mats;
            public float hJitter;
            public int rows;
            public int shape;         // ShapeBox / Bottle / Can / Bag / Carton / Jug / Cup (VillageModels.cs)
        }

        /// <summary>Fills a shelf run with facings of products. a = front-left corner on the shelf surface.</summary>
        private static void FillRow(MeshBuilder mb, Vector3 a, Vector3 along, Vector3 back, float length, PType p, float holeChance = 0.05f)
        {
            Vector3 outward = -back;
            float yaw = Mathf.Atan2(outward.x, outward.z) * Mathf.Rad2Deg;
            float s = 0.01f;
            Material m = p.mats[prng.Next(p.mats.Length)];
            int facingLeft = prng.Next(2, 6);
            float h = p.size.y * (1f + R(-p.hJitter, p.hJitter));
            while (s + p.size.x <= length)
            {
                if (facingLeft-- <= 0) { m = p.mats[prng.Next(p.mats.Length)]; facingLeft = prng.Next(2, 6); h = p.size.y * (1f + R(-p.hJitter, p.hJitter)); }
                bool hole = prng.NextDouble() < holeChance;
                int rows = Mathf.Max(1, p.rows);
                for (int r = hole ? 1 : 0; r < rows; r++)
                {
                    var c = a + along * (s + p.size.x / 2) + back * (0.015f + p.size.z / 2 + r * (p.size.z + 0.006f)) + Vector3.up * (h / 2 + 0.001f);
                    Product(mb, m, c, new Vector3(p.size.x * R(0.97f, 1f), h, p.size.z), yaw + R(-3f, 3f), p.shape, r == (hole ? 1 : 0));
                }
                s += p.size.x + 0.007f;
            }
        }

        private static GameObject MeshObject(string name, MeshBuilder mb, Transform parent)
        {
            var mesh = mb.ToMesh(name, out var mats);
            AssetDatabase.CreateAsset(mesh, $"{ModelDir}/{name}.asset");
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            return go;
        }

        // ------------------------------------------------------------------ main

        private static void BuildShop(Transform t)
        {
            prng = new System.Random(6402);
            shop = new GameObject("Shop").transform;
            shop.SetParent(t, false);

            var wallExt = Mat("ShopWallExterior", new Color(0.62f, 0.62f, 0.6f), 0.4f, 0.2f, 0.5f);
            var wallInt = Mat("ShopWallInterior", new Color(0.86f, 0.86f, 0.83f), 0.2f, 0.25f, 0.25f);
            var alu = Mat("WindowAlu", new Color(0.55f, 0.57f, 0.58f), 0.2f, 0.6f);
            var glass = MakeTransparent(Mat("ShopFrontGlass", new Color(0.45f, 0.5f, 0.5f), 0.05f, 0.95f), 0.22f);
            var floor = GridTex("ShopFloorTiles", new Color(0.7f, 0.69f, 0.66f), new Color(0.42f, 0.41f, 0.39f), 4, 0.55f, new Vector2(16f / 1.2f, 11f / 1.2f));
            var ceiling = GridTex("CeilingTiles", new Color(0.85f, 0.85f, 0.82f), new Color(0.6f, 0.6f, 0.58f), 2, 0.1f, new Vector2(16f / 1.2f, 11f / 1.2f), 0.08f);
            var storeFloor = Mat("StorageConcrete", new Color(0.45f, 0.45f, 0.43f), 0.5f, 0.15f, 0.6f);

            // --- shell ---
            C("Floor_Sales", new Vector3(0, 0.02f, -10.5f), new Vector3(16f, 0.04f, 7f), floor);
            C("Floor_Back", new Vector3(0, 0.02f, -16.05f), new Vector3(16f, 0.04f, 3.9f), storeFloor);
            C("Ceiling", new Vector3(0, CeilY + 0.05f, -12.5f), new Vector3(16f, 0.1f, 11f), ceiling);
            C("Roof", new Vector3(0, 3.6f, -12.5f), new Vector3(16.6f, 0.6f, 11.6f), wallExt);
            ApartmentBuilder.RoofRunoff(shop, new Vector3(-8.3f, 3.28f, -6.62f), new Vector3(8.3f, 3.28f, -6.62f), 4f);   // drips off the roof edge in front of the glass
            C("Wall_W", new Vector3(-8.1f, 1.8f, -12.5f), new Vector3(0.2f, 3.6f, 11.2f), wallExt);
            C("Wall_E", new Vector3(8.1f, 1.8f, -12.5f), new Vector3(0.2f, 3.6f, 11.2f), wallExt);
            C("Wall_N", new Vector3(0, 1.8f, -18.1f), new Vector3(16.4f, 3.6f, 0.2f), wallExt);
            C("WallIn_W", new Vector3(-7.99f, 1.6f, -12.5f), new Vector3(0.02f, 3.2f, 11f), wallInt, false);
            C("WallIn_E", new Vector3(7.99f, 1.6f, -12.5f), new Vector3(0.02f, 3.2f, 11f), wallInt, false);
            C("WallIn_N", new Vector3(0, 1.6f, -17.99f), new Vector3(16f, 3.2f, 0.02f), wallInt, false);

            // front: sill, glass, mullions, header, sliding door
            foreach (var (x0, x1) in new[] { (-8f, -1.1f), (1.1f, 8f) })
            {
                float w = x1 - x0, cx = (x0 + x1) / 2;
                C("FrontSill", new Vector3(cx, 0.2f, -6.95f), new Vector3(w, 0.4f, 0.2f), wallExt);
                C("FrontGlass", new Vector3(cx, 1.5f, -6.95f), new Vector3(w, 2.2f, 0.02f), glass);
                ApartmentBuilder.RainOnGlass(shop, new Vector3(cx, 1.5f, -6.934f), new Vector2(w, 2.2f));   // the weather side of the pane
                int panes = Mathf.RoundToInt(w / 2.3f);
                for (int i = 0; i <= panes; i++) C("Mullion", new Vector3(x0 + w * i / panes, 1.5f, -6.95f), new Vector3(0.07f, 2.2f, 0.09f), alu, false);
                C("Transom", new Vector3(cx, 2.6f, -6.95f), new Vector3(w, 0.07f, 0.09f), alu, false);
            }
            C("FrontHeader", new Vector3(0, 3.1f, -6.95f), new Vector3(16.4f, 1.0f, 0.2f), wallExt);
            C("DoorFrame_L", new Vector3(-1.13f, 1.3f, -6.95f), new Vector3(0.08f, 2.6f, 0.14f), alu, true);
            C("DoorFrame_R", new Vector3(1.13f, 1.3f, -6.95f), new Vector3(0.08f, 2.6f, 0.14f), alu, true);
            C("DoorMat", new Vector3(0, 0.045f, -7.8f), new Vector3(1.8f, 0.01f, 1.0f), Mat("DoorMatDark", new Color(0.12f, 0.12f, 0.13f), 0.5f, 0.05f, 0.4f), false);
            BuildAutoDoor(alu);
            LocalText("OPEN 24h", new Vector3(-0.55f, 1.65f, -6.74f), 180f, 0.07f, new Color(0.9f, 0.9f, 0.9f));
            LocalText("No dogs please · No alcohol sold to under-16s", new Vector3(3.5f, 2.35f, -6.92f), 180f, 0.05f, new Color(0.85f, 0.85f, 0.8f));

            // back of house: partition, staff door, corridor, office, WC, stockroom (VillageBackOfHouse.cs)
            BuildBackOfHouse();

            BuildShopLighting();
            BuildFridges();
            BuildGondolas();
            BuildWallShelf();
            BuildCounter();
            BuildCoffeeStation();
            BuildFrontDisplays();
            BuildSpill();
            BuildStorage();
            BuildOffice();
            BuildShopSystems(t);

            var zone = new GameObject("ShopZone").AddComponent<ShopZone>();
            zone.transform.SetParent(shop, false);
            zone.transform.localPosition = new Vector3(0, 0, -12.5f);
            ApartmentBuilder.AddAmbient(zone.gameObject, AmbientKind.Hum, 0.12f, 0.6f, 14f);
        }

        private static Door StaffDoor(string name, Vector3 hinge, Material m, string label, string sign)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(shop, false);
            pivot.localPosition = hinge;
            C("Panel", new Vector3(0.5f, 1.05f, 0), new Vector3(0.98f, 2.08f, 0.05f), m, true, pivot);
            C("Handle", new Vector3(0.88f, 1.0f, 0.05f), new Vector3(0.12f, 0.025f, 0.03f), PropKit.Chrome, false, pivot);
            C("Handle2", new Vector3(0.88f, 1.0f, -0.05f), new Vector3(0.12f, 0.025f, 0.03f), PropKit.Chrome, false, pivot);
            C("KickPlate", new Vector3(0.5f, 0.12f, 0.028f), new Vector3(0.9f, 0.2f, 0.005f), PropKit.Chrome, false, pivot);
            C("SignPlate", new Vector3(0.5f, 1.6f, 0.03f), new Vector3(0.5f, 0.12f, 0.005f), PropKit.WhitePlastic, false, pivot);
            LocalText(sign, new Vector3(0.5f, 1.6f, 0.036f), 180f, 0.035f, new Color(0.1f, 0.1f, 0.1f), pivot);
            var d = pivot.gameObject.AddComponent<Door>();
            Set(d, "displayName", label); Set(d, "lockable", false); Set(d, "locked", false);
            Set(d, "openAngle", -100f); Set(d, "creak", false);
            return d;
        }

        private static void BuildAutoDoor(Material alu)
        {
            var root = new GameObject("AutoDoor").transform;
            root.SetParent(shop, false);
            root.localPosition = new Vector3(0, 0, -6.78f);
            var glass = MakeTransparent(Mat("SlidingDoorGlass", new Color(0.5f, 0.55f, 0.55f), 0.05f, 0.95f), 0.25f);
            Transform Panel(string n, float x)
            {
                var p = new GameObject(n).transform; p.SetParent(root, false); p.localPosition = new Vector3(x, 0, 0);
                C("Glass", new Vector3(0, 1.3f, 0), new Vector3(1.08f, 2.56f, 0.03f), glass, true, p);
                ApartmentBuilder.RainOnGlass(p, new Vector3(0, 1.3f, 0.021f), new Vector2(1.08f, 2.5f));
                C("FrameTop", new Vector3(0, 2.56f, 0), new Vector3(1.1f, 0.06f, 0.05f), alu, false, p);
                C("FrameBottom", new Vector3(0, 0.06f, 0), new Vector3(1.1f, 0.1f, 0.05f), alu, false, p);
                C("FrameEdge", new Vector3(x < 0 ? 0.52f : -0.52f, 1.3f, 0), new Vector3(0.05f, 2.5f, 0.05f), alu, false, p);
                C("Sticker", new Vector3(0, 1.1f, 0.02f), new Vector3(0.5f, 0.06f, 0.002f), Mat("StickerRed", new Color(0.7f, 0.1f, 0.1f), 0.1f, 0.3f), false, p);
                return p;
            }
            var l = Panel("Left", -0.55f); var r = Panel("Right", 0.55f);
            C("DoorMotorBox", new Vector3(0, 2.72f, 0.02f), new Vector3(2.4f, 0.22f, 0.16f), alu, false, root);
            C("Sensor", new Vector3(0, 2.6f, 0.11f), new Vector3(0.2f, 0.05f, 0.06f), PropKit.Black, false, root);
            var ad = root.gameObject.AddComponent<AutoDoor>();
            Set(ad, "leftPanel", l); Set(ad, "rightPanel", r); Set(ad, "slide", 1.05f);
        }

        // ------------------------------------------------------------------ lighting

        private static void BuildShopLighting()
        {
            var panel = Mat("CeilingPanelLED", new Color(0.95f, 0.97f, 1f), 0.02f, 0.2f, 0f, new Color(1.9f, 2f, 2.1f));
            var frame = PropKit.WhitePlastic;
            int i = 0;
            foreach (var x in new[] { -5f, 0f, 5f })
            foreach (var z in new[] { -8.8f, -12.2f })
            {
                C("CeilingPanelFrame", new Vector3(x, CeilY - 0.01f, z), new Vector3(1.26f, 0.03f, 0.66f), frame, false);
                C("CeilingPanel", new Vector3(x, CeilY - 0.03f, z), new Vector3(1.2f, 0.01f, 0.6f), panel, false);
                var l = PointLight("ShopLight", Vector3.zero, new Color(0.93f, 0.97f, 1f), 1.15f, 7.5f, shop, i == 1 ? LightShadows.Soft : LightShadows.None);
                l.transform.localPosition = new Vector3(x, CeilY - 0.25f, z);
                if (x == -5f && z == -12.2f) { var f = l.gameObject.AddComponent<FlickerLight>(); f.Instability = 0.6f; }
                i++;
            }
            // storage: bare bulb; office: tube
            var bulb = Mat("BareBulb", new Color(1f, 0.9f, 0.7f), 0.02f, 0.3f, 0f, new Color(1.6f, 1.3f, 0.8f));
            Cyl("BulbCord", new Vector3(-2.7f, CeilY - 0.2f, -16f), new Vector3(0.01f, 0.2f, 0.01f), PropKit.Black);
            Child(shop, PrimitiveType.Sphere, new Vector3(-2.7f, CeilY - 0.45f, -16f), Vector3.one * 0.08f, bulb, false).name = "BareBulb";
            var sl = PointLight("StorageBulb", Vector3.zero, new Color(1f, 0.82f, 0.6f), 0.8f, 6.5f, shop, LightShadows.Soft);
            sl.transform.localPosition = new Vector3(-2.7f, CeilY - 0.55f, -16f);
            // light spill onto the forecourt (the glass front)
            var spill = PointLight("ShopSpill", Vector3.zero, new Color(0.92f, 0.97f, 1f), 1.1f, 9f, shop, LightShadows.None);
            spill.transform.localPosition = new Vector3(0, 2.2f, -5.8f);
        }

        // ------------------------------------------------------------------ fridges (west wall)

        private static void BuildFridges()
        {
            var body = Mat("FridgeBody", new Color(0.15f, 0.16f, 0.17f), 0.2f, 0.4f);
            var inner = Mat("FridgeInner", new Color(0.8f, 0.82f, 0.85f), 0.05f, 0.5f, 0f, new Color(0.35f, 0.4f, 0.45f));
            var led = Mat("FridgeLED", new Color(0.9f, 0.95f, 1f), 0.02f, 0.3f, 0f, new Color(2f, 2.2f, 2.5f));
            var glass = MakeTransparent(Mat("FridgeGlass", new Color(0.6f, 0.68f, 0.72f), 0.02f, 0.95f), 0.18f);
            var shelfWire = PropKit.Chrome;

            var bottleTypes = new[]
            {
                new PType { shape = ShapeBottle, size = new Vector3(0.085f, 0.3f, 0.085f), mats = new[] { Pack("Water1", new Color(0.55f, 0.75f, 0.9f), new Color(0.1f, 0.3f, 0.7f), 1), Pack("Water2", new Color(0.6f, 0.8f, 0.85f), new Color(0.1f, 0.55f, 0.3f), 1) }, rows = 3 },
                new PType { shape = ShapeBottle, size = new Vector3(0.07f, 0.24f, 0.07f), mats = new[] { Pack("Cola", new Color(0.18f, 0.06f, 0.04f), new Color(0.8f, 0.08f, 0.08f), 1), Pack("ColaZero", new Color(0.12f, 0.05f, 0.04f), new Color(0.1f, 0.1f, 0.1f), 1), Pack("Lemon", new Color(0.8f, 0.85f, 0.4f), new Color(0.2f, 0.5f, 0.15f), 1) }, rows = 3 },
                new PType { shape = ShapeCan, size = new Vector3(0.068f, 0.17f, 0.068f), mats = new[] { Pack("Energy", new Color(0.08f, 0.1f, 0.12f), new Color(0.3f, 0.9f, 0.2f), 2), Pack("Energy2", new Color(0.15f, 0.25f, 0.6f), new Color(0.8f, 0.8f, 0.85f), 2), Pack("Energy3", new Color(0.9f, 0.3f, 0.05f), new Color(0.1f, 0.1f, 0.1f), 2) }, rows = 3 },
                new PType { shape = ShapeCan, size = new Vector3(0.068f, 0.17f, 0.068f), mats = new[] { Pack("BeerCan", new Color(0.75f, 0.6f, 0.15f), new Color(0.1f, 0.25f, 0.12f), 2), Pack("BeerCan2", new Color(0.85f, 0.85f, 0.82f), new Color(0.7f, 0.1f, 0.1f), 2) }, rows = 3 },
                new PType { shape = ShapeBottle, size = new Vector3(0.075f, 0.22f, 0.075f), mats = new[] { Pack("IceTea", new Color(0.85f, 0.55f, 0.2f), new Color(0.95f, 0.85f, 0.3f), 1), Pack("Milk", new Color(0.92f, 0.92f, 0.9f), new Color(0.2f, 0.35f, 0.75f), 4) }, rows = 3 },
            };

            var mb = new MeshBuilder();
            float x0 = -7.98f, depth = 0.78f, zStart = -13.6f, doorW = 1.2f;
            // carcass, wire shelves, door frames and handles: Blender model (BlenderSource/scripts/build_shop.py);
            // the panes, light strips and header stay here (transparency, power cuts, text)
            bool modelled = PropAssets.Place("DrinksFridge", shop, new Vector3(-7.6f, 0f, zStart + 3f), Quaternion.Euler(0, 90f, 0)) != null;
            if (!modelled)
            {
                C("Fridge_Body", new Vector3(-7.6f, 1.08f, zStart + 3f), new Vector3(depth + 0.04f, 0.04f, 6.04f), body, false);
                C("Fridge_Top", new Vector3(-7.6f, 2.2f, zStart + 3f), new Vector3(depth + 0.04f, 0.22f, 6.04f), body, false);
                C("Fridge_Base", new Vector3(-7.6f, 0.07f, zStart + 3f), new Vector3(depth + 0.04f, 0.14f, 6.04f), body, false);
                C("Fridge_Back", new Vector3(x0 + 0.02f, 1.15f, zStart + 3f), new Vector3(0.02f, 2.0f, 6f), inner, false);
            }
            C("Fridge_Header", new Vector3(-7.19f, 2.2f, zStart + 3f), new Vector3(0.02f, 0.18f, 6f), Mat("FridgeHeaderBlue", new Color(0.1f, 0.2f, 0.45f), 0.1f, 0.4f, 0f, new Color(0.15f, 0.3f, 0.7f)), false);
            LocalText("DRINKS  ·  BEER  ·  ENERGY", new Vector3(-7.17f, 2.2f, zStart + 3f), -90f, 0.11f, Color.white);
            for (int d = 0; d < 5; d++)
            {
                float zc = zStart + doorW * d + doorW / 2;
                var type = bottleTypes[d];
                foreach (var y in new[] { 0.16f, 0.6f, 1.04f, 1.48f })
                {
                    if (!modelled) C("FridgeShelf", new Vector3(-7.6f, y - 0.01f, zc), new Vector3(depth - 0.06f, 0.015f, doorW - 0.06f), shelfWire, false);
                    var a = shop.InverseTransformPoint(shop.TransformPoint(new Vector3(-7.22f, y, zc - doorW / 2 + 0.04f)));
                    FillRow(mb, a, Vector3.forward, Vector3.left, doorW - 0.08f, type, 0.07f);
                }
                C("FridgeDoorGlass", new Vector3(-7.16f, 1.12f, zc), new Vector3(0.02f, 1.92f, doorW - 0.04f), glass, true);
                if (!modelled)
                {
                    C("FridgeDoorFrame", new Vector3(-7.15f, 1.12f, zc - doorW / 2 + 0.02f), new Vector3(0.04f, 1.96f, 0.04f), body, false);
                    C("FridgeHandle", new Vector3(-7.11f, 1.15f, zc + doorW / 2 - 0.1f), new Vector3(0.03f, 0.8f, 0.03f), PropKit.Chrome, false);
                }
                C("FridgeLED", new Vector3(-7.25f, 2.06f, zc), new Vector3(0.03f, 0.02f, doorW - 0.1f), led, false);
            }
            if (!modelled) C("FridgeDoorFrame", new Vector3(-7.15f, 1.12f, zStart + 6f), new Vector3(0.04f, 1.96f, 0.04f), body, false);
            MeshObject("Products_Fridges", mb, shop);
            foreach (var z in new[] { -12.4f, -8.8f })
            {
                var l = PointLight("FridgeGlow", Vector3.zero, new Color(0.85f, 0.92f, 1f), 0.7f, 3.2f, shop, LightShadows.None);
                l.transform.localPosition = new Vector3(-7.0f, 1.6f, z);
            }
            if (modelled)
                for (int d = 0; d < 5; d++)
                {   // the cabinet's own lighting, one lamp per door behind the top frame (goes out in a power cut)
                    var l = PointLight("FridgeGlow", Vector3.zero, new Color(0.85f, 0.93f, 1f), 0.55f, 2.4f, shop, LightShadows.None);
                    l.transform.localPosition = new Vector3(-7.38f, 1.85f, zStart + doorW * d + doorW / 2);
                }
            var hum = new GameObject("FridgeHum"); hum.transform.SetParent(shop, false); hum.transform.localPosition = new Vector3(-7.6f, 2.3f, -10.6f);
            ApartmentBuilder.AddAmbient(hum, AmbientKind.FridgeHum, 0.18f, 1f, 7f);
        }

        // ------------------------------------------------------------------ gondolas (centre shelving with restock gaps)

        private static void BuildGondolas()
        {
            var metal = Mat("ShelfMetalWhite", new Color(0.82f, 0.82f, 0.8f), 0.15f, 0.35f);
            var rail = Mat("PriceRailYellow", new Color(0.95f, 0.8f, 0.15f), 0.1f, 0.4f);
            var chips = new PType { shape = ShapeBag, size = new Vector3(0.2f, 0.28f, 0.09f), hJitter = 0.08f, rows = 3, mats = new[] {
                Pack("ChipsPaprika", new Color(0.85f, 0.3f, 0.08f), new Color(0.95f, 0.85f, 0.2f), 0), Pack("ChipsSalt", new Color(0.15f, 0.35f, 0.75f), new Color(0.95f, 0.95f, 0.9f), 0),
                Pack("ChipsCheese", new Color(0.9f, 0.75f, 0.1f), new Color(0.2f, 0.5f, 0.2f), 0), Pack("Nachos", new Color(0.7f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.1f), 0), Pack("Pretzels", new Color(0.45f, 0.25f, 0.1f), new Color(0.9f, 0.9f, 0.85f), 0) } };
            var choc = new PType { shape = ShapeCarton, size = new Vector3(0.1f, 0.19f, 0.025f), hJitter = 0.05f, rows = 6, mats = new[] {
                Pack("ChocMilk", new Color(0.55f, 0.35f, 0.75f), new Color(0.95f, 0.95f, 0.95f), 0), Pack("ChocDark", new Color(0.18f, 0.1f, 0.07f), new Color(0.85f, 0.7f, 0.3f), 0),
                Pack("ChocNut", new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.85f, 0.4f), 0), Pack("ChocWhite", new Color(0.92f, 0.9f, 0.85f), new Color(0.3f, 0.5f, 0.85f), 0) } };
            var bars = new PType { shape = ShapeCarton, size = new Vector3(0.045f, 0.15f, 0.03f), hJitter = 0.05f, rows = 6, mats = new[] {
                Pack("Bar1", new Color(0.1f, 0.1f, 0.12f), new Color(0.9f, 0.1f, 0.1f), 0), Pack("Bar2", new Color(0.95f, 0.75f, 0.1f), new Color(0.3f, 0.15f, 0.05f), 0), Pack("Bar3", new Color(0.2f, 0.6f, 0.3f), new Color(0.95f, 0.95f, 0.9f), 0) } };
            var noodles = new PType { shape = ShapeCup, size = new Vector3(0.11f, 0.11f, 0.11f), hJitter = 0.02f, rows = 3, mats = new[] {
                Pack("Noodles1", new Color(0.9f, 0.85f, 0.75f), new Color(0.85f, 0.15f, 0.1f), 4), Pack("Noodles2", new Color(0.9f, 0.85f, 0.75f), new Color(0.15f, 0.55f, 0.2f), 4), Pack("Soup", new Color(0.75f, 0.1f, 0.1f), new Color(0.95f, 0.9f, 0.75f), 2) } };
            var biscuits = new PType { shape = ShapeCarton, size = new Vector3(0.22f, 0.07f, 0.12f), hJitter = 0.1f, rows = 2, mats = new[] {
                Pack("Biscuit1", new Color(0.2f, 0.3f, 0.65f), new Color(0.95f, 0.8f, 0.3f), 0), Pack("Biscuit2", new Color(0.65f, 0.2f, 0.15f), new Color(0.95f, 0.95f, 0.9f), 0), Pack("Biscuit3", new Color(0.95f, 0.85f, 0.6f), new Color(0.45f, 0.25f, 0.1f), 0) } };
            var oil = new PType { shape = ShapeJug, size = new Vector3(0.16f, 0.28f, 0.08f), hJitter = 0.04f, rows = 2, mats = new[] {
                Pack("MotorOil", new Color(0.1f, 0.1f, 0.12f), new Color(0.95f, 0.75f, 0.1f), 4), Pack("MotorOil2", new Color(0.15f, 0.3f, 0.55f), new Color(0.9f, 0.1f, 0.1f), 4), Pack("Coolant", new Color(0.2f, 0.75f, 0.35f), new Color(0.95f, 0.95f, 0.9f), 4) } };
            var batteries = new PType { shape = ShapeCarton, size = new Vector3(0.08f, 0.14f, 0.02f), hJitter = 0f, rows = 5, mats = new[] {
                Pack("Batteries", new Color(0.1f, 0.1f, 0.1f), new Color(0.95f, 0.6f, 0.1f), 0), Pack("Lighters", new Color(0.85f, 0.15f, 0.15f), new Color(0.95f, 0.95f, 0.9f), 0) } };

            //  gondola layout: (centre x, left-face products by level, right-face products by level)
            var levels = new[] { 0.14f, 0.54f, 0.94f, 1.34f };
            var gaps = new List<(float x, int side, int level, float z0, float z1, string cat)>
            {
                (-5.2f, -1, 2, -12.0f, -10.9f, "chips"),
                (-5.2f, +1, 1, -9.9f, -8.95f, "chocolate"),
                (-2.2f, -1, 3, -11.6f, -10.6f, "instant noodles"),
                (-2.2f, +1, 1, -12.4f, -11.4f, "motor oil"),
            };
            var faces = new Dictionary<(float, int), PType[]>
            {
                { (-5.2f, -1), new[] { chips, chips, chips, chips } },
                { (-5.2f, +1), new[] { bars, choc, choc, bars } },
                { (-2.2f, -1), new[] { biscuits, biscuits, noodles, noodles } },
                { (-2.2f, +1), new[] { oil, oil, batteries, batteries } },
            };
            var headers = new Dictionary<float, string> { { -5.2f, "SNACKS  ·  SWEETS" }, { -2.2f, "CAR  ·  NOODLES  ·  BISCUITS" } };

            var mb = new MeshBuilder();
            float z0 = -12.7f, z1 = -8.7f, len = z1 - z0;
            foreach (var xc in new[] { -5.2f, -2.2f })
            {
                var g = new GameObject("Gondola").transform; g.SetParent(shop, false);
                // plinth, slotted uprights, back panels, shelves with lips and brackets: Blender model (build_shop.py)
                bool modelled = PropAssets.Place("Gondola", g, new Vector3(xc, 0f, (z0 + z1) / 2), Quaternion.Euler(0, 90f, 0)) != null;
                if (!modelled)
                {
                    C("Base", new Vector3(xc, 0.07f, (z0 + z1) / 2), new Vector3(0.96f, 0.1f, len), metal, false, g);
                    C("Spine", new Vector3(xc, 0.85f, (z0 + z1) / 2), new Vector3(0.05f, 1.6f, len), metal, false, g);
                    C("EndCap_S", new Vector3(xc, 0.85f, z1 + 0.02f), new Vector3(0.96f, 1.6f, 0.04f), metal, false, g);
                    C("EndCap_N", new Vector3(xc, 0.85f, z0 - 0.02f), new Vector3(0.96f, 1.6f, 0.04f), metal, false, g);
                }
                var col = g.gameObject.AddComponent<BoxCollider>();
                col.center = new Vector3(xc, 0.85f, (z0 + z1) / 2); col.size = new Vector3(0.96f, 1.7f, len + 0.08f);
                C("Header", new Vector3(xc, 1.85f, (z0 + z1) / 2), new Vector3(0.04f, 0.3f, 2.0f), Mat("HeaderGreen", new Color(0.08f, 0.35f, 0.22f), 0.1f, 0.4f), false, g);
                LocalText(headers[xc], new Vector3(xc + 0.025f, 1.85f, (z0 + z1) / 2), -90f, 0.09f, Color.white);
                LocalText(headers[xc], new Vector3(xc - 0.025f, 1.85f, (z0 + z1) / 2), 90f, 0.09f, Color.white);
                // end cap promo
                C("PromoBoard", new Vector3(xc, 1.3f, z1 + 0.045f), new Vector3(0.6f, 0.4f, 0.01f), Mat("PromoRed", new Color(0.75f, 0.08f, 0.08f), 0.1f, 0.3f), false, g);
                LocalText(xc < -4f ? "OFFER\n2 for 5.-" : "NEW\nScratch cards", new Vector3(xc, 1.3f, z1 + 0.052f), 180f, 0.08f, new Color(1f, 0.95f, 0.6f));

                foreach (var side in new[] { -1, +1 })
                {
                    var types = faces[(xc, side)];
                    for (int lv = 0; lv < levels.Length; lv++)
                    {
                        float y = levels[lv];
                        float shelfX = xc + side * 0.24f;
                        if (!modelled) C("Shelf", new Vector3(shelfX, y - 0.012f, (z0 + z1) / 2), new Vector3(0.43f, 0.02f, len), metal, false, g);
                        C("PriceRail", new Vector3(xc + side * 0.455f, y - 0.03f, (z0 + z1) / 2), new Vector3(0.01f, 0.04f, len), rail, false, g);
                        var front = new Vector3(xc + side * 0.44f, y, z0);
                        var back = new Vector3(-side, 0, 0);
                        var gap = gaps.Find(q => q.x == xc && q.side == side && q.level == lv);
                        if (gap.cat == null)
                        {
                            FillRow(mb, front, Vector3.forward, back, len, types[lv]);
                        }
                        else
                        {
                            FillRow(mb, front, Vector3.forward, back, gap.z0 - z0, types[lv]);
                            FillRow(mb, new Vector3(front.x, y, gap.z1), Vector3.forward, back, z1 - gap.z1, types[lv]);
                            var gmb = new MeshBuilder();
                            FillRow(gmb, new Vector3(front.x, y, gap.z0), Vector3.forward, back, gap.z1 - gap.z0, types[lv], 0f);
                            var filled = MeshObject($"Restock_{gap.cat.Replace(' ', '_')}", gmb, shop);
                            filled.SetActive(false);
                            var tag = C("SoldOutTag", new Vector3(xc + side * 0.462f, y - 0.03f, (gap.z0 + gap.z1) / 2), new Vector3(0.006f, 0.045f, 0.16f), Mat("SoldOutRed", new Color(0.85f, 0.1f, 0.1f), 0.05f, 0.3f), false);
                            var spot = new GameObject("RestockSpot_" + gap.cat).transform;
                            spot.SetParent(shop, false);
                            spot.localPosition = new Vector3(xc + side * 0.24f, y + 0.18f, (gap.z0 + gap.z1) / 2);
                            var bc = spot.gameObject.AddComponent<BoxCollider>();
                            bc.isTrigger = true; bc.size = new Vector3(0.44f, 0.34f, gap.z1 - gap.z0);
                            var rs = spot.gameObject.AddComponent<RestockSpot>();
                            Set(rs, "displayName", "shelf"); Set(rs, "filledProducts", filled); Set(rs, "priceTagEmpty", tag); Set(rs, "category", gap.cat);
                        }
                        // price tags every ~0.5 m
                        for (float z = z0 + 0.25f; z < z1; z += 0.5f)
                            C("PriceTag", new Vector3(xc + side * 0.461f, y - 0.03f, z), new Vector3(0.004f, 0.03f, 0.06f), PropKit.WhitePlastic, false, g);
                    }
                }
            }
            MeshObject("Products_Gondolas", mb, shop);
        }

        private static void BuildWallShelf()
        {
            // Back wall of the sales floor, between the storage door and the coffee station: household / car / kiosk
            var metal = Mat("ShelfMetalWhite", new Color(0.82f, 0.82f, 0.8f), 0.15f, 0.35f);
            var mb = new MeshBuilder();
            float x0 = -5.0f, x1 = -1.75f, zb = -13.98f;
            var washer = new PType { shape = ShapeJug, size = new Vector3(0.2f, 0.32f, 0.14f), rows = 2, mats = new[] { Pack("Washer", new Color(0.2f, 0.5f, 0.85f), new Color(0.95f, 0.95f, 0.9f), 4), Pack("WasherWinter", new Color(0.85f, 0.3f, 0.6f), new Color(0.95f, 0.95f, 0.9f), 4) } };
            var tissues = new PType { shape = ShapeCarton, size = new Vector3(0.24f, 0.12f, 0.12f), rows = 2, hJitter = 0.1f, mats = new[] { Pack("Tissues", new Color(0.92f, 0.92f, 0.95f), new Color(0.3f, 0.6f, 0.85f), 0), Pack("KitchenRoll", new Color(0.95f, 0.95f, 0.92f), new Color(0.85f, 0.3f, 0.2f), 0) } };
            var charcoal = new PType { shape = ShapeBag, size = new Vector3(0.4f, 0.45f, 0.18f), rows = 1, mats = new[] { Pack("Charcoal", new Color(0.12f, 0.12f, 0.12f), new Color(0.85f, 0.5f, 0.1f), 0), Pack("Firelighter", new Color(0.8f, 0.15f, 0.1f), new Color(0.95f, 0.85f, 0.2f), 0) } };
            var cereal = new PType { shape = ShapeCarton, size = new Vector3(0.19f, 0.28f, 0.07f), rows = 2, hJitter = 0.05f, mats = new[] { Pack("Muesli", new Color(0.85f, 0.75f, 0.45f), new Color(0.2f, 0.45f, 0.2f), 0), Pack("Cornflakes", new Color(0.95f, 0.7f, 0.1f), new Color(0.75f, 0.1f, 0.1f), 0) } };
            var types = new[] { charcoal, washer, tissues, cereal, cereal };
            float[] ys = { 0.12f, 0.6f, 1.05f, 1.45f, 1.85f };
            bool modelled = PropAssets.Place("WallShelf", shop, new Vector3((x0 + x1) / 2, 0f, zb)) != null;      // Blender model (build_shop.py)
            if (!modelled) C("WallShelf_Back", new Vector3((x0 + x1) / 2, 1.1f, zb + 0.02f), new Vector3(x1 - x0, 2.2f, 0.02f), metal, false);
            for (int i = 0; i < ys.Length; i++)
            {
                if (!modelled) C("WallShelf", new Vector3((x0 + x1) / 2, ys[i] - 0.012f, zb + 0.22f), new Vector3(x1 - x0, 0.02f, 0.42f), metal, false);
                C("WallShelfRail", new Vector3((x0 + x1) / 2, ys[i] - 0.03f, zb + 0.435f), new Vector3(x1 - x0, 0.04f, 0.01f), Mat("PriceRailYellow", new Color(0.95f, 0.8f, 0.15f), 0.1f, 0.4f), false);
                FillRow(mb, new Vector3(x1, ys[i], zb + 0.42f), Vector3.left, Vector3.back, x1 - x0, types[i]);
            }
            var col = new GameObject("WallShelfCollider").AddComponent<BoxCollider>();
            col.transform.SetParent(shop, false);
            col.center = new Vector3((x0 + x1) / 2, 1.1f, zb + 0.22f); col.size = new Vector3(x1 - x0, 2.2f, 0.44f);
            MeshObject("Products_WallShelf", mb, shop);
            C("WallShelfHeader", new Vector3((x0 + x1) / 2, 2.4f, zb + 0.03f), new Vector3(x1 - x0, 0.25f, 0.02f), Mat("HeaderGreen", new Color(0.08f, 0.35f, 0.22f), 0.1f, 0.4f), false);
            LocalText("HOUSEHOLD  ·  CAR  ·  BBQ", new Vector3((x0 + x1) / 2, 2.4f, zb + 0.045f), 180f, 0.1f, Color.white);
        }

        // ------------------------------------------------------------------ counter + till + tobacco

        private static void BuildCounter()
        {
            var front = Mat("CounterFrontGreen", new Color(0.1f, 0.3f, 0.2f), 0.25f, 0.4f, 0.2f);
            var top = Mat("CounterTopLaminate", new Color(0.62f, 0.55f, 0.45f), 0.25f, 0.45f, 0.3f);
            C("Counter_Front", new Vector3(5.3f, 0.5f, -10.55f), new Vector3(4.6f, 1.0f, 0.7f), front);
            C("Counter_Top", new Vector3(5.3f, 1.02f, -10.55f), new Vector3(4.7f, 0.04f, 0.8f), top);
            C("Counter_Return", new Vector3(3.35f, 0.5f, -11.75f), new Vector3(0.7f, 1.0f, 1.7f), front);
            C("Counter_ReturnTop", new Vector3(3.35f, 1.02f, -11.75f), new Vector3(0.8f, 0.04f, 1.8f), top);
            C("Counter_Kick", new Vector3(5.3f, 0.05f, -10.19f), new Vector3(4.6f, 0.1f, 0.02f), PropKit.Black, false);
            C("Counter_Logo", new Vector3(5.3f, 0.6f, -10.195f), new Vector3(1.6f, 0.3f, 0.01f), Mat("RigiblickGreen", new Color(0.08f, 0.35f, 0.22f), 0.2f, 0.5f, 0f, new Color(0.03f, 0.25f, 0.13f)), false);
            LocalText("RIGIBLICK", new Vector3(5.3f, 0.6f, -10.185f), 180f, 0.16f, Color.white);

            // till
            var reg = new GameObject("CashRegister").transform;
            reg.SetParent(shop, false);
            reg.localPosition = new Vector3(5.6f, 1.04f, -10.6f);
            if (PropAssets.Place("Till", reg, Vector3.zero, null, false) == null)
                ModelKit.Make("TillPOS", reg, Vector3.zero, TillMesh, false);
            var staffText = LocalText("", new Vector3(0, 0.305f, 0.04f), 0f, 0.022f, new Color(0.55f, 1f, 0.6f), reg);
            staffText.transform.localEulerAngles = new Vector3(-15f, 0, 0);
            staffText.anchor = TextAnchor.MiddleCenter;
            var custText = LocalText("", new Vector3(-0.3f, 0.45f, 0.279f), 180f, 0.025f, new Color(0.4f, 0.9f, 1f), reg);
            var drawer = ModelKit.Make("TillDrawer", reg, new Vector3(0, -0.07f, -0.05f), Q0, DrawerMesh, false, false);
            var cr = reg.gameObject.AddComponent<CashRegister>();
            Set(cr, "displayName", "till"); Set(cr, "interactDistance", 2.4f);
            Set(cr, "staffScreen", staffText); Set(cr, "customerScreen", custText); Set(cr, "drawer", drawer.transform);
            var rc = reg.gameObject.AddComponent<BoxCollider>(); rc.center = new Vector3(0, 0.2f, 0); rc.size = new Vector3(0.5f, 0.45f, 0.5f);

            // counter clutter
            ModelKit.Make("CardTerminal", shop, new Vector3(6.05f, 1.04f, -10.35f), Quaternion.Euler(0, -15f, 0), CardTerminalMesh, false);
            ModelKit.Make("BarcodeScanner", shop, new Vector3(5.15f, 1.04f, -10.62f), Quaternion.Euler(0, 150f, 0), ScannerMesh, false);
            ModelKit.Make("ReceiptPrinter", shop, new Vector3(5.98f, 1.04f, -10.8f), Quaternion.Euler(0, 180f, 0), ReceiptPrinterMesh, false);
            ModelKit.Make("TipJar", shop, new Vector3(4.6f, 1.04f, -10.3f), TipJarMesh, false);
            LocalText("Tips\nThank you!", new Vector3(4.6f, 1.12f, -10.248f), 180f, 0.014f, new Color(0.2f, 0.2f, 0.2f));
            ModelKit.Make("CharityBox", shop, new Vector3(4.3f, 1.04f, -10.3f), CharityBoxMesh, false);
            LocalText("+", new Vector3(4.3f, 1.12f, -10.247f), 180f, 0.06f, Color.white);
            LocalText("Mountain Aid", new Vector3(4.3f, 1.07f, -10.247f), 180f, 0.012f, Color.white);
            var gum = new PType { shape = ShapeCarton, size = new Vector3(0.06f, 0.09f, 0.02f), rows = 3, mats = new[] { Pack("Gum1", new Color(0.2f, 0.7f, 0.5f), new Color(0.95f, 0.95f, 0.95f), 0), Pack("Gum2", new Color(0.3f, 0.3f, 0.85f), new Color(0.95f, 0.95f, 0.95f), 0), Pack("Mints", new Color(0.9f, 0.9f, 0.95f), new Color(0.1f, 0.5f, 0.2f), 0) } };
            var mb = new MeshBuilder();
            C("ImpulseRack", new Vector3(4.2f, 0.75f, -10.13f), new Vector3(0.8f, 0.02f, 0.14f), PropKit.Chrome, false);
            C("ImpulseRack2", new Vector3(4.2f, 0.45f, -10.13f), new Vector3(0.8f, 0.02f, 0.14f), PropKit.Chrome, false);
            FillRow(mb, new Vector3(3.82f, 0.76f, -10.06f), Vector3.right, Vector3.back, 0.76f, gum);
            FillRow(mb, new Vector3(3.82f, 0.46f, -10.06f), Vector3.right, Vector3.back, 0.76f, gum);
            // lottery stand
            ModelKit.Make("LotteryStand", shop, new Vector3(6.9f, 1.04f, -10.25f), LotteryStandMesh, false);
            C("LotteryHeader", new Vector3(6.9f, 1.42f, -10.35f), new Vector3(0.34f, 0.08f, 0.006f), Mat("LotteryYellow", new Color(0.95f, 0.75f, 0.1f), 0.15f, 0.3f), false);
            LocalText("SCRATCH CARDS 5.-", new Vector3(6.9f, 1.42f, -10.346f), 180f, 0.03f, new Color(0.15f, 0.1f, 0.05f));

            // tobacco wall behind the counter (x 4.4..6.2: leaves the gate and the staff door clear)
            var cab = Mat("TobaccoCabinet", new Color(0.12f, 0.12f, 0.13f), 0.15f, 0.4f);
            C("TobaccoCabinet", new Vector3(5.3f, 1.65f, -13.82f), new Vector3(1.8f, 1.5f, 0.3f), cab, true);
            C("TobaccoUnder", new Vector3(5.3f, 0.45f, -13.75f), new Vector3(1.8f, 0.9f, 0.45f), front, true);
            var packs = new PType { shape = ShapeCarton, size = new Vector3(0.056f, 0.088f, 0.024f), rows = 2, mats = new[] {
                Pack("CigBlue", new Color(0.15f, 0.25f, 0.6f), new Color(0.85f, 0.85f, 0.9f), 3), Pack("CigRed", new Color(0.75f, 0.1f, 0.1f), new Color(0.9f, 0.9f, 0.9f), 3),
                Pack("CigGold", new Color(0.7f, 0.6f, 0.3f), new Color(0.2f, 0.15f, 0.1f), 3), Pack("CigWhite", new Color(0.88f, 0.88f, 0.86f), new Color(0.2f, 0.45f, 0.75f), 3),
                Pack("CigBlack", new Color(0.1f, 0.1f, 0.1f), new Color(0.75f, 0.65f, 0.3f), 3) } };
            for (int row = 0; row < 7; row++)
            {
                float y = 0.98f + row * 0.19f;
                C("TobaccoShelf", new Vector3(5.3f, y - 0.008f, -13.7f), new Vector3(1.7f, 0.012f, 0.2f), PropKit.Chrome, false);
                FillRow(mb, new Vector3(4.45f, y, -13.6f), Vector3.right, Vector3.back, 1.7f, packs, 0.04f);
            }
            C("TobaccoGlass", new Vector3(5.3f, 1.65f, -13.6f), new Vector3(1.8f, 1.45f, 0.01f), MakeTransparent(Mat("TobaccoGlass", new Color(0.35f, 0.35f, 0.35f), 0.02f, 0.9f), 0.25f), false);
            C("AgeSign", new Vector3(5.3f, 2.68f, -13.99f), new Vector3(0.7f, 0.22f, 0.01f), PropKit.WhitePlastic, false);
            LocalText("Tobacco & alcohol\n18+ / 16+", new Vector3(5.3f, 2.68f, -13.98f), 180f, 0.04f, new Color(0.7f, 0.1f, 0.1f));
            MeshObject("Products_Counter", mb, shop);

            // staff side clutter
            PropKit.Chair(shop, new Vector3(4.75f, 0.04f, -11.75f), 200f);
            PropKit.Mug(shop, new Vector3(6.6f, 1.04f, -10.8f));
            C("Binder", new Vector3(7.2f, 1.08f, -10.8f), new Vector3(0.3f, 0.06f, 0.24f), Mat("BinderBlue", new Color(0.15f, 0.25f, 0.55f), 0.2f, 0.2f), false);
            C("PhoneCharger", new Vector3(7.0f, 1.045f, -10.65f), new Vector3(0.07f, 0.01f, 0.14f), PropKit.Black, false);
            // floor safe under the counter end, door towards the staff side (Blender model, build_shop.py)
            var safe = PropAssets.Place("Safe", shop, new Vector3(7.3f, 0f, -11.2f), Quaternion.Euler(0, -90f, 0));
            if (safe != null) { var sc = safe.AddComponent<BoxCollider>(); sc.center = new Vector3(0, 0.3f, 0); sc.size = new Vector3(0.5f, 0.6f, 0.5f); }
            else C("Safe", new Vector3(7.3f, 0.3f, -11.2f), new Vector3(0.5f, 0.6f, 0.5f), Mat("SafeGrey", new Color(0.3f, 0.32f, 0.3f), 0.3f, 0.4f), true);
            var cam = C("CCTVDome", new Vector3(7.6f, CeilY - 0.08f, -7.4f), new Vector3(0.14f, 0.08f, 0.14f), PropKit.Black, false);
            C("MirrorConvex", new Vector3(-7.85f, 2.6f, -13.85f), new Vector3(0.05f, 0.45f, 0.45f), PropKit.Chrome, false).transform.localEulerAngles = new Vector3(0, 45f, 0);
        }

        // ------------------------------------------------------------------ coffee + hot dogs

        private static void BuildCoffeeStation()
        {
            var cab = Mat("CoffeeCabinet", new Color(0.3f, 0.2f, 0.14f), 0.25f, 0.3f);
            C("CoffeeCabinet", new Vector3(0.1f, 0.45f, -13.7f), new Vector3(2.4f, 0.9f, 0.6f), cab);
            C("CoffeeTop", new Vector3(0.1f, 0.92f, -13.7f), new Vector3(2.45f, 0.04f, 0.64f), Mat("CounterTopLaminate", new Color(0.62f, 0.55f, 0.45f), 0.25f, 0.45f, 0.3f));
            var machine = BuildCoffeeMachine(shop, new Vector3(-0.55f, 0.94f, -13.75f)).transform;
            var disp = LocalText("", new Vector3(0, 0.62f, 0.258f), 180f, 0.018f, new Color(0.6f, 0.85f, 1f), machine);
            var cm = machine.gameObject.AddComponent<CoffeeMachine>();
            Set(cm, "displayName", "coffee machine"); Set(cm, "display", disp);
            for (int i = 0; i < 3; i++) ModelKit.Make("CupStack", shop, new Vector3(-0.05f + i * 0.11f, 0.94f, -13.85f), CupStackMesh, false);
            ModelKit.Make("CupLidBox", shop, new Vector3(0.35f, 0.94f, -13.85f), mb =>
            {
                mb.RoundedBox(PropKit.Cardboard, new Vector3(0, 0.045f, 0), new Vector3(0.14f, 0.09f, 0.14f), 0.006f, Q0, 1);
                for (int k = 0; k < 4; k++) mb.Lathe(MBlack, new Vector3(-0.03f + (k % 2) * 0.06f, 0.09f + (k / 2) * 0.008f, -0.03f + (k / 2) * 0.05f), Q0, ModelKit.P(0.043f, 0, 0.043f, 0.006f, 0.03f, 0.012f, 0, 0.013f), 14);
            }, false);
            ModelKit.Make("SugarCaddy", shop, new Vector3(0.1f, 0.94f, -13.55f), mb =>
            {
                var sugar = ModelKit.Plastic("SugarSticks", new Color(0.92f, 0.9f, 0.82f), 0.2f);
                mb.RoundedBox(PropKit.Cardboard, new Vector3(0, 0.03f, 0), new Vector3(0.18f, 0.06f, 0.1f), 0.004f, Q0, 1);
                for (int k = 0; k < 14; k++) mb.Box(sugar, new Vector3(-0.075f + k * 0.0115f, 0.07f, (k % 3 - 1) * 0.012f), new Vector3(0.008f, 0.04f, 0.075f), (k % 4) * 3f);
            }, false);
            ModelKit.Make("StirrerJar", shop, new Vector3(-0.1f, 0.94f, -13.55f), mb =>
            {
                mb.Lathe(PropKit.Glass, Vector3.zero, Q0, ModelKit.P(0.03f, 0, 0.033f, 0.004f, 0.033f, 0.1f, 0.031f, 0.1f), 16, true, false);
                var wood = Mat("StirrerWood", new Color(0.78f, 0.65f, 0.45f), 0.2f, 0.2f);
                for (int k = 0; k < 9; k++) { float a = k * 0.7f; mb.Box(wood, new Vector3(Mathf.Cos(a) * 0.015f, 0.09f, Mathf.Sin(a) * 0.015f), new Vector3(0.005f, 0.16f, 0.0015f), k * 40f); }
            }, false);
            // hot dog roller
            var roller = new GameObject("HotDogRoller").transform; roller.SetParent(shop, false); roller.localPosition = new Vector3(0.85f, 0.94f, -13.7f);
            ModelKit.Make("HotDogRollerModel", roller, Vector3.zero, HotDogRollerMesh, false);
            ModelKit.Box(roller.gameObject, new Vector3(0, 0.15f, 0), new Vector3(0.5f, 0.3f, 0.4f));
            var warm = PointLight("RollerWarm", Vector3.zero, new Color(1f, 0.55f, 0.25f), 0.35f, 1.4f, roller, LightShadows.None);
            warm.transform.localPosition = new Vector3(0, 0.3f, 0);
            C("CoffeeSign", new Vector3(0.1f, 2.2f, -13.99f), new Vector3(2.2f, 0.5f, 0.02f), Mat("CoffeeSignBrown", new Color(0.3f, 0.18f, 0.1f), 0.15f, 0.3f), false);
            LocalText("COFFEE TO GO   ·   HOT DOG 4.90", new Vector3(0.1f, 2.2f, -13.975f), 180f, 0.09f, new Color(0.98f, 0.9f, 0.75f));
            ModelKit.Make("PedalBin", shop, new Vector3(-1.45f, 0.04f, -13.62f), PedalBinMesh);
        }

        // ------------------------------------------------------------------ newspapers, freezer, misc

        private static void BuildFrontDisplays()
        {
            // newspaper rack by the door, headline about the missing girl
            var rack = new GameObject("NewspaperRack").transform; rack.SetParent(shop, false); rack.localPosition = new Vector3(1.9f, 0, -7.45f);
            C("Frame", new Vector3(0, 0.6f, 0), new Vector3(0.9f, 1.2f, 0.3f), PropKit.Chrome, true, rack);
            for (int i = 0; i < 3; i++)
            {
                C("Papers", new Vector3(0, 0.35f + i * 0.33f, -0.05f), new Vector3(0.8f, 0.04f, 0.25f), PropKit.Paper, false, rack).transform.localEulerAngles = new Vector3(-20f, 0, 0);
            }
            C("Headline", new Vector3(0, 1.0f, -0.17f), new Vector3(0.42f, 0.3f, 0.005f), PropKit.Paper, false, rack);
            LocalText("RIGI ANZEIGER\nMISSING: search for\n17-year-old continues", new Vector3(0, 1.0f, -0.175f), 0f, 0.028f, new Color(0.1f, 0.1f, 0.1f), rack);
            var ex = rack.gameObject.AddComponent<ExamineInteractable>();
            ex.Configure("newspaper", "Read",
                "RIGI ANZEIGER, Küssnacht. \"Missing: search for 17-year-old continues. Last seen on Luzernerstrasse in Merlischachen, shortly after 10 p.m.\" Under it, a photo of the Rigiblick forecourt. Taken from the road. At night.");

            // ice cream chest freezer
            C("Freezer", new Vector3(6.5f, 0.42f, -7.55f), new Vector3(1.8f, 0.84f, 0.7f), PropKit.WhitePlastic);
            C("FreezerGlass", new Vector3(6.5f, 0.85f, -7.55f), new Vector3(1.7f, 0.02f, 0.6f), MakeTransparent(Mat("FreezerGlass", new Color(0.6f, 0.7f, 0.75f), 0.02f, 0.95f), 0.25f), false);
            var ice = new PType { size = new Vector3(0.12f, 0.06f, 0.18f), rows = 3, mats = new[] { Pack("IceVanilla", new Color(0.95f, 0.9f, 0.7f), new Color(0.5f, 0.3f, 0.15f), 0), Pack("IceStraw", new Color(0.95f, 0.6f, 0.7f), new Color(0.85f, 0.2f, 0.3f), 0), Pack("IceChoc", new Color(0.35f, 0.2f, 0.12f), new Color(0.95f, 0.85f, 0.6f), 0) } };
            var mb = new MeshBuilder();
            FillRow(mb, new Vector3(5.65f, 0.76f, -7.3f), Vector3.right, Vector3.back, 1.7f, ice, 0.15f);
            MeshObject("Products_Freezer", mb, shop);
            C("FreezerSign", new Vector3(6.5f, 0.6f, -7.19f), new Vector3(0.8f, 0.2f, 0.005f), Mat("IceSignBlue", new Color(0.2f, 0.45f, 0.85f), 0.1f, 0.3f), false);
            LocalText("ICE CREAM", new Vector3(6.5f, 0.6f, -7.185f), 180f, 0.09f, Color.white);

            // wet-floor sign near the spill, ATM-ish phone card rack, rubbish bin inside
            var sign = new GameObject("WetFloorSign").transform; sign.SetParent(shop, false); sign.localPosition = new Vector3(-6.0f, 0.04f, -8.3f); sign.localEulerAngles = new Vector3(0, 30f, 0);
            var yellow = Mat("WetSignYellow", new Color(0.95f, 0.8f, 0.1f), 0.2f, 0.4f);
            C("SideA", new Vector3(0, 0.32f, 0.08f), new Vector3(0.3f, 0.62f, 0.01f), yellow, false, sign).transform.localEulerAngles = new Vector3(-12f, 0, 0);
            C("SideB", new Vector3(0, 0.32f, -0.08f), new Vector3(0.3f, 0.62f, 0.01f), yellow, false, sign).transform.localEulerAngles = new Vector3(12f, 0, 0);
            LocalText("WET\nFLOOR", new Vector3(0, 0.35f, 0.097f), 180f, 0.035f, new Color(0.1f, 0.1f, 0.1f), sign);
            ModelKit.Make("PedalBin", shop, new Vector3(0.95f, 0.04f, -7.6f), Quaternion.Euler(0, 180f, 0), PedalBinMesh);
            PropKit.Poster(shop, new Vector3(-7.98f, 2.55f, -7.6f), -90f, new Vector2(0.5f, 0.35f), new Color(0.75f, 0.2f, 0.15f));
        }

        private static void BuildSpill()
        {
            var root = new GameObject("Spill").transform; root.SetParent(shop, false); root.localPosition = new Vector3(-6.45f, 0.042f, -9.3f);
            var puddleMat = Mat("SpillCola", new Color(0.25f, 0.06f, 0.04f), 0.05f, 0.95f);
            var puddle = Cyl("Puddle", Vector3.zero, new Vector3(1.0f, 0.002f, 0.7f), puddleMat, false, null, root);
            Cyl("Puddle2", new Vector3(0.35f, 0, 0.25f), new Vector3(0.45f, 0.0025f, 0.35f), puddleMat, false, null, puddle.transform.parent);
            C("BottleShard", new Vector3(0.1f, 0.01f, -0.1f), new Vector3(0.06f, 0.01f, 0.04f), PropKit.Glass, false, root).transform.localEulerAngles = new Vector3(0, 33f, 0);
            C("BottleShard2", new Vector3(-0.2f, 0.01f, 0.05f), new Vector3(0.04f, 0.01f, 0.03f), PropKit.Glass, false, root).transform.localEulerAngles = new Vector3(0, -12f, 0);
            C("CapLid", new Vector3(0.3f, 0.01f, -0.25f), new Vector3(0.03f, 0.012f, 0.03f), Mat("CapRed", new Color(0.75f, 0.1f, 0.1f), 0.1f, 0.4f), false, root);
            var bc = root.gameObject.AddComponent<BoxCollider>(); bc.isTrigger = true; bc.size = new Vector3(1.3f, 0.12f, 1.0f); bc.center = new Vector3(0.1f, 0.05f, 0.05f);
            var sp = root.gameObject.AddComponent<Spill>();
            Set(sp, "displayName", "spill"); Set(sp, "puddle", puddle.GetComponent<Renderer>()); Set(sp, "interactDistance", 2.6f);
        }

        // ------------------------------------------------------------------ storage room

        private static void BuildStorage()
        {
            var rackMat = Mat("RackBlue", new Color(0.15f, 0.25f, 0.5f), 0.3f, 0.35f, 0.2f);
            var board = Mat("RackBoard", new Color(0.55f, 0.45f, 0.32f), 0.4f, 0.1f, 0.3f);
            var card = PropKit.Cardboard;
            var tape = Mat("PackingTape", new Color(0.7f, 0.55f, 0.3f), 0.1f, 0.5f);
            foreach (var (x0, x1) in new[] { (-7.8f, -3.6f), (-3.2f, 1.5f) })
            {
                float cx = (x0 + x1) / 2, w = x1 - x0;
                foreach (var x in new[] { x0 + 0.04f, x1 - 0.04f })
                foreach (var z in new[] { -17.92f, -17.32f })
                    C("RackPost", new Vector3(x, 1.2f, z), new Vector3(0.06f, 2.4f, 0.06f), rackMat, true);
                foreach (var y in new[] { 0.15f, 0.85f, 1.55f, 2.25f })
                {
                    C("RackBeam", new Vector3(cx, y, -17.32f), new Vector3(w, 0.08f, 0.05f), Mat("RackOrange", new Color(0.85f, 0.4f, 0.08f), 0.3f, 0.35f), false);
                    C("RackShelf", new Vector3(cx, y + 0.05f, -17.62f), new Vector3(w, 0.02f, 0.62f), board, true);
                    // boxes
                    float s = x0 + 0.1f;
                    while (s < x1 - 0.5f)
                    {
                        float bw = R(0.35f, 0.65f), bh = R(0.25f, 0.55f), bd = R(0.35f, 0.55f);
                        if (y > 2f) bh = Mathf.Min(bh, 0.4f);
                        if (prng.NextDouble() < 0.85)
                        {
                            var b = C("StockBoxStatic", new Vector3(s + bw / 2, y + 0.06f + bh / 2, -17.62f + R(-0.05f, 0.05f)), new Vector3(bw, bh, bd), card, false);
                            b.transform.localEulerAngles = new Vector3(0, R(-4f, 4f), 0);
                            C("Tape", new Vector3(s + bw / 2, y + 0.061f + bh, -17.62f), new Vector3(0.05f, 0.002f, bd), tape, false);
                        }
                        s += bw + R(0.03f, 0.15f);
                    }
                }
            }


            // drink crates + pallet of water
            var crateCols = new[] { new Color(0.15f, 0.35f, 0.2f), new Color(0.7f, 0.1f, 0.1f), new Color(0.2f, 0.3f, 0.6f) };
            for (int i = 0; i < 9; i++)
                C("DrinkCrate", new Vector3(-1.6f - (i / 3) * 0.45f, 0.19f + (i % 3) * 0.32f, -16.6f), new Vector3(0.4f, 0.3f, 0.3f), Mat("Crate" + (i % 3), crateCols[i % 3], 0.3f, 0.3f), true);
            C("Pallet", new Vector3(-1.6f, 0.08f, -15.3f), new Vector3(1.2f, 0.12f, 0.8f), Mat("PalletWood", new Color(0.6f, 0.5f, 0.35f), 0.5f, 0.1f, 0.4f), true);
            C("WaterStack", new Vector3(-1.6f, 0.65f, -15.3f), new Vector3(1.1f, 1.0f, 0.75f), MakeTransparent(Mat("ShrinkWrapWater", new Color(0.55f, 0.7f, 0.85f), 0.05f, 0.85f), 0.75f), true);

            // the four stock boxes for the restock task
            for (int i = 0; i < 4; i++)
            {
                var pos = new Vector3(-5.35f + (i % 2) * 0.62f, 0.24f, -15.2f - (i / 2) * 0.55f);
                var b = C("StockBox", pos, new Vector3(0.5f, 0.36f, 0.4f), card, true);
                C("Tape", new Vector3(0, 0.505f, 0), new Vector3(0.12f, 0.01f, 1.0f), tape, false, b.transform);
                C("Label", new Vector3(0, 0.1f, 0.505f), new Vector3(0.5f, 0.3f, 0.01f), PropKit.Paper, false, b.transform);
                b.AddComponent<Rigidbody>().mass = 6f;
                var carry = b.AddComponent<Carryable>();
                Set(carry, "displayName", "stock box"); Set(carry, "itemTag", "stockbox"); Set(carry, "holdOffset", new Vector3(0f, -0.35f, 0.75f));
            }
            LocalText("RESTOCK\nSHOP", new Vector3(-5.05f, 0.75f, -14.7f), 180f, 0.06f, new Color(0.2f, 0.15f, 0.1f));

            // coffee beans (carryable) on the rack
            var beans = C("CoffeeBeans", new Vector3(1.2f, 1.08f, -17.45f), new Vector3(0.24f, 0.34f, 0.12f), Mat("BeanBag", new Color(0.3f, 0.18f, 0.1f), 0.2f, 0.3f), true);
            C("BeanLabel", new Vector3(0, 0.1f, 0.51f), new Vector3(0.7f, 0.35f, 0.02f), Mat("BeanLabel", new Color(0.85f, 0.75f, 0.5f), 0.1f, 0.2f), false, beans.transform);
            beans.AddComponent<Rigidbody>().mass = 1f;
            var bc = beans.AddComponent<Carryable>();
            Set(bc, "displayName", "coffee beans (1 kg)"); Set(bc, "itemTag", "beans");

            // emergency exit (chained) on the back wall
            C("ExitDoor", new Vector3(-6.6f, 1.05f, -17.95f), new Vector3(1.0f, 2.1f, 0.06f), Mat("ExitDoorGrey", new Color(0.4f, 0.42f, 0.42f), 0.35f, 0.3f, 0.4f), false);
            C("PanicBar", new Vector3(-6.6f, 1.0f, -17.89f), new Vector3(0.85f, 0.05f, 0.06f), PropKit.Chrome, false);
            C("Chain", new Vector3(-6.6f, 1.0f, -17.86f), new Vector3(0.95f, 0.03f, 0.02f), PropKit.Metal, false);
            C("Padlock", new Vector3(-6.3f, 0.95f, -17.85f), new Vector3(0.06f, 0.08f, 0.03f), Mat("Brass", new Color(0.7f, 0.55f, 0.2f), 0.2f, 0.6f), false);
            var exitSign = C("ExitSign", new Vector3(-6.6f, 2.35f, -17.95f), new Vector3(0.4f, 0.15f, 0.05f), Mat("ExitSignGreen", new Color(0.1f, 0.6f, 0.25f), 0.05f, 0.4f, 0f, new Color(0.1f, 0.9f, 0.3f)), false);
            LocalText("EMERGENCY EXIT", new Vector3(-6.6f, 2.35f, -17.92f), 180f, 0.05f, Color.white);
            var exitEx = new GameObject("ExitDoorExamine").transform; exitEx.SetParent(shop, false); exitEx.localPosition = new Vector3(-6.6f, 1.05f, -17.85f);
            var ebc = exitEx.gameObject.AddComponent<BoxCollider>(); ebc.size = new Vector3(1.0f, 2.1f, 0.15f);
            exitEx.gameObject.AddComponent<ExamineInteractable>().Configure("emergency exit", "Check",
                "Emergency exit. The panic bar is chained shut with a padlock, which is definitely not allowed. Someone wrote on the door in marker: DO NOT OPEN. NO MATTER WHO KNOCKS.");
            var exitLight = PointLight("ExitGlow", Vector3.zero, new Color(0.2f, 1f, 0.4f), 0.4f, 2.5f, shop, LightShadows.None);
            exitLight.transform.localPosition = new Vector3(-6.6f, 2.2f, -17.6f);
            PropKit.Poster(shop, new Vector3(-1.6f, 1.6f, -14.17f), 0f, new Vector2(0.42f, 0.6f), new Color(0.85f, 0.85f, 0.8f));
        }

        // ------------------------------------------------------------------ office

        // ------------------------------------------------------------------ systems: nav points, spawner, shift manager

        private static void BuildShopSystems(Transform t)
        {
            var navRoot = new GameObject("ShopNav").transform; navRoot.SetParent(t, false);
            void P(string name, Vector3 local, Vector3? fwd = null)
            {
                var p = new GameObject(name).transform; p.SetParent(navRoot, false);
                var w = t.TransformPoint(local);
                p.position = new Vector3(w.x, GroundY(new Vector2(w.x, w.z)), w.z);
                if (local.z < -6.9f && local.z > -18f && Mathf.Abs(local.x) < 8f) p.position = new Vector3(w.x, t.position.y + 0.04f, w.z); // inside: floor height
                else if (Mathf.Abs(local.x) <= 15f && local.z <= 16f && local.z >= -19f) p.position = new Vector3(w.x, t.position.y, w.z); // on the forecourt
                if (fwd.HasValue) p.rotation = t.rotation * Quaternion.LookRotation(fwd.Value);
            }
            P("DoorOut", new Vector3(0, 0, -5.6f));
            P("DoorIn", new Vector3(0, 0, -8.4f));
            P("Browse_Fridges", new Vector3(-6.45f, 0, -11.2f), Vector3.left);
            P("Browse_Sweets", new Vector3(-3.7f, 0, -10.8f), Vector3.left);
            P("Browse_Noodles", new Vector3(-3.7f, 0, -9.6f), Vector3.right);
            P("Browse_Auto", new Vector3(-1.0f, 0, -11.2f), Vector3.left);
            P("Browse_Coffee", new Vector3(0.1f, 0, -12.95f), Vector3.back);
            P("Browse_Paper", new Vector3(1.9f, 0, -8.3f), Vector3.forward);
            P("Queue", new Vector3(2.6f, 0, -8.9f), new Vector3(1f, 0, -0.4f));
            P("Counter", new Vector3(5.5f, 0, -9.6f), Vector3.back);
            P("PumpWalk", new Vector3(1.5f, 0, -1.2f));
            P("WalkApproach", new Vector3(-12f, 0, 10f));
            P("CarTurnIn", new Vector3(-14f, 0, 15f));
            P("CarPumpApproach", new Vector3(0f, 0, 12.5f));
            P("CarPump", new Vector3(0f, 0, 3.0f));
            P("CarPumpExit", new Vector3(0f, 0, -3.0f));
            P("CarTurnOut", new Vector3(9.5f, 0, -2.6f));
            P("CarExit", new Vector3(10.5f, 0, 11.5f));

            // points on Luzernerstrasse itself (sidewalk / driving lanes, right-hand traffic)
            var siteXZ = new Vector2(t.position.x, t.position.z);
            Vector2 RoadPoint(Vector3 local, out Vector2 dir)
            {
                var w = t.TransformPoint(local);
                return NearestRoadPoint(new Vector2(w.x, w.z), out _, out dir, k => k == "primary");
            }
            void RoadP(string name, Vector2 xz)
            {
                var p = new GameObject(name).transform; p.SetParent(navRoot, false);
                p.position = new Vector3(xz.x, GroundY(xz) + 0.1f, xz.y);
            }
            var a = RoadPoint(new Vector3(-75f, 0, 16f), out var da);
            if (Vector2.Dot(da, siteXZ - a) < 0) da = -da;                 // travel toward the station
            RoadP("CarRoadA", a + new Vector2(da.y, -da.x) * 1.8f);
            var b = RoadPoint(new Vector3(75f, 0, 16f), out var db);
            if (Vector2.Dot(db, b - siteXZ) < 0) db = -db;                 // travel away from the station
            RoadP("CarRoadB", b + new Vector2(db.y, -db.x) * 1.8f);
            var wsp = RoadPoint(new Vector3(-45f, 0, 16f), out var dw);
            var side = new Vector2(-dw.y, dw.x);
            if (Vector2.Dot(side, siteXZ - wsp) < 0) side = -side;
            RoadP("WalkSpawn", wsp + side * 5.2f);
            navRoot.gameObject.AddComponent<ShopNav>();

            // spawner + materials
            var sp = new GameObject("CustomerSpawner").AddComponent<CustomerSpawner>();
            sp.transform.SetParent(t, false);
            Set(sp, "npcMaterial", Mat("NPCCloth", Color.white, 0.18f, 0.2f, 0.1f));
            Set(sp, "carLightMaterial", Mat("CarHeadlight", Color.white, 0.02f, 0.5f, 0f, new Color(2.4f, 2.3f, 2.0f)));
            Set(sp, "carTailMaterial", Mat("CarTaillight", new Color(0.8f, 0.05f, 0.05f), 0.02f, 0.5f, 0f, new Color(1.8f, 0.08f, 0.04f)));

            var sm = new GameObject("ShiftManager").AddComponent<ShiftManager>();
            sm.transform.SetParent(root, false);

            // horror rig: what goes dark in a power cut (CCTV monitor + exit sign stay on, they're on the UPS)
            var powerNames = new HashSet<string> { "ShopLight", "StorageBulb", "OfficeLight", "CorridorLight", "WCLight", "ShopSpill", "FridgeGlow" };
            var glowNames = new HashSet<string> { "CeilingPanel", "FridgeLED", "Fridge_Header", "OfficeTube", "CorridorTube", "WCLamp", "BareBulb" };
            var lights = new List<Light>();
            foreach (var l in shop.GetComponentsInChildren<Light>(true)) if (powerNames.Contains(l.name)) lights.Add(l);
            var glows = new List<Renderer>();
            foreach (var r in shop.GetComponentsInChildren<Renderer>(true)) if (glowNames.Contains(r.name)) glows.Add(r);
            var rig = shop.gameObject.AddComponent<NightShift.Horror.ShopHorrorRig>();
            Set(rig, "shop", shop);
            Set(rig, "powerLights", lights.ToArray());
            Set(rig, "emissives", glows.ToArray());
            Set(rig, "door", t.GetComponentInChildren<AutoDoor>(true));
            Set(rig, "exitDoor", shop.Find("ExitDoorExamine"));
            Debug.Log($"[Night Shift] Horror rig: {lights.Count} lights, {glows.Count} glowing surfaces.");

            // radio on the office desk, tuned to Radio Rigi
            var radio = new GameObject("Radio").transform; radio.SetParent(shop, false); radio.localPosition = new Vector3(4.98f, 0.79f, -17.78f);
            radio.localEulerAngles = new Vector3(0, 180f + 6f, 0); // speaker grille faces into the office (+Z)
            var radioMat = Mat("RadioBody", new Color(0.55f, 0.18f, 0.12f), 0.3f, 0.35f);
            C("Body", new Vector3(0, 0.08f, 0), new Vector3(0.26f, 0.16f, 0.1f), radioMat, true, radio);
            C("Grille", new Vector3(-0.05f, 0.08f, -0.051f), new Vector3(0.12f, 0.11f, 0.004f), Mat("RadioGrille", new Color(0.12f, 0.12f, 0.12f), 0.3f, 0.4f), false, radio);
            var dialMat = Mat("RadioDial", new Color(0.9f, 0.75f, 0.4f), 0.05f, 0.4f, 0f, new Color(0.8f, 0.55f, 0.2f));
            C("Dial", new Vector3(0.07f, 0.11f, -0.051f), new Vector3(0.09f, 0.035f, 0.004f), dialMat, false, radio);
            Cyl("Knob", new Vector3(0.07f, 0.05f, -0.055f), new Vector3(0.03f, 0.008f, 0.03f), PropKit.Black, false, new Vector3(90, 0, 0), radio);
            Cyl("Antenna", new Vector3(0.1f, 0.3f, 0.03f), new Vector3(0.006f, 0.15f, 0.006f), PropKit.Chrome, false, new Vector3(0, 0, -20f), radio);
            var dial = PointLight("RadioDialGlow", Vector3.zero, new Color(1f, 0.7f, 0.35f), 0.15f, 0.8f, radio, LightShadows.None);
            dial.transform.localPosition = new Vector3(0.07f, 0.11f, -0.15f);
            var rad = radio.gameObject.AddComponent<Radio>();
            Set(rad, "displayName", "radio"); Set(rad, "dial", dial);

            // spawn point inside the office (smoke test / debugging)
            var spn = new GameObject("Spawn_ShopOffice").AddComponent<NightShift.Core.SpawnPoint>();
            spn.id = "ShopOffice";
            spn.transform.SetParent(t, false);
            spn.transform.localPosition = new Vector3(5.5f, 0.1f, -12.3f);
            spn.transform.localRotation = Quaternion.Euler(0, 0, 0);
        }
    }
}
