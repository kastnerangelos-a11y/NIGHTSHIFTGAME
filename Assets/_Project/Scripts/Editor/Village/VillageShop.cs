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

        // fridges and gondolas: VillageShopEnv.cs (Blender environment library)

        // wall shelf, counter, tobacco wall, coffee station, front displays: VillageShopEnv.cs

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

        // storage room: VillageShopEnv.cs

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
