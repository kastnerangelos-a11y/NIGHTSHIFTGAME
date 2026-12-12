using NightShift.EditorTools.Village;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Library of everyday props. Each method builds one object under the given parent at a local position/yaw and
    /// returns its root. Since the quality overhaul the props are modelled meshes (PropModels: lathe, bevelled boxes,
    /// tubes, extrusions) saved as shared assets via ModelKit - identical variants share one mesh.
    /// </summary>
    public static class PropKit
    {
        private static System.Random rnd = new System.Random(1234);
        private static int uid;
        public static void Seed(int s) { rnd = new System.Random(s); uid = 0; SceneTag = "s" + s; }
        private static float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        private static int RI(int a, int b) => rnd.Next(a, b);
        private static string U(string n) => $"{n}_{SceneTag}_{uid++}";
        /// <summary>Prefix for one-off (random) prop meshes so the scenes don't overwrite each other's assets.</summary>
        public static string SceneTag = "S";

        // Shared palette (created lazily through BuildKit.Mat so assets are reused).
        public static Material Metal => Mat("MetalWorn", new Color(0.45f, 0.46f, 0.45f), 0.4f, 0.45f, 0.3f);
        public static Material Chrome => ModelKit.Metal("ChromeDull", new Color(0.72f, 0.73f, 0.73f), 0.7f, 0.6f, 0.15f);
        public static Material Black => Mat("BlackPlastic", new Color(0.06f, 0.06f, 0.06f), 0.15f, 0.35f);
        public static Material WhitePlastic => Mat("WhitePlastic", new Color(0.82f, 0.81f, 0.76f), 0.25f, 0.3f, 0.3f);
        public static Material Paper => Mat("Paper", new Color(0.85f, 0.83f, 0.74f), 0.15f, 0.05f, 0.3f);
        public static Material Wood => Mat("WoodCheap", new Color(0.5f, 0.38f, 0.24f), 0.35f, 0.2f);
        public static Material DarkWood => Mat("WoodDark", new Color(0.28f, 0.2f, 0.14f), 0.3f, 0.25f);
        public static Material Glass => MakeTransparent(Mat("GlassBottle", new Color(0.35f, 0.5f, 0.35f), 0.1f, 0.9f), 0.45f);
        public static Material Ceramic => Mat("Ceramic", new Color(0.85f, 0.86f, 0.84f), 0.2f, 0.7f, 0.3f);
        public static Material Cardboard => Mat("Cardboard", new Color(0.55f, 0.42f, 0.28f), 0.4f, 0.05f, 0.5f);

        private static Material Tint(string id, Color c, float smooth = 0.2f) => Mat(id, c, 0.3f, smooth);
        private static Color RandomDull() => Color.HSVToRGB(R(0f, 1f), R(0.2f, 0.55f), R(0.25f, 0.6f));

        private static Transform Root(string name, Transform parent, Vector3 pos, float yaw)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = pos;
            t.localEulerAngles = new Vector3(0, yaw, 0);
            return t;
        }

        private static GameObject Model(string mesh, Transform t, System.Action<MeshBuilder> build, bool collider = false, Vector3? pos = null, Quaternion? rot = null)
            => ModelKit.Make(mesh, t, pos ?? Vector3.zero, rot ?? Quaternion.identity, build, collider);

        // -------------------------------------------------------------- architecture details

        /// <summary>Skirting board along a wall segment (from a to b, at floor level, offset into the room).</summary>
        public static void Skirting(Transform parent, Vector3 a, Vector3 b, Vector3 inward, Material m)
        {
            Vector3 mid = (a + b) * 0.5f + inward.normalized * 0.068f + Vector3.up * 0.04f;
            float len = Vector3.Distance(a, b);
            var go = Box("Skirting", mid, new Vector3(0.015f, 0.08f, len), m, parent, true, false);
            go.transform.localRotation = Quaternion.LookRotation(b - a, Vector3.up);
        }

        /// <summary>Door frame (architrave) around an opening. Center = bottom-center of opening in the wall plane; yaw = wall direction.</summary>
        public static void DoorFrame(Transform parent, Vector3 bottomCenter, float yaw, float width, float height, Material m, float wallT = 0.12f)
        {
            var t = Root("DoorFrame", parent, bottomCenter, yaw);
            float d = wallT + 0.03f;
            string key = $"DoorFrame_{width:F2}_{height:F2}_{d:F2}_{m.name}";
            Model(key, t, mb =>
            {
                var q = Quaternion.identity;
                mb.RoundedBox(m, new Vector3(-width / 2 - 0.03f, height / 2, 0), new Vector3(0.06f, height, d), 0.008f, q, 2);
                mb.RoundedBox(m, new Vector3(width / 2 + 0.03f, height / 2, 0), new Vector3(0.06f, height, d), 0.008f, q, 2);
                mb.RoundedBox(m, new Vector3(0, height + 0.03f, 0), new Vector3(width + 0.12f, 0.06f, d), 0.008f, q, 2);
                // architraves (moulding strips) on both wall faces
                foreach (float s in new[] { -1f, 1f })
                {
                    mb.RoundedBox(m, new Vector3(-width / 2 - 0.05f, height / 2, s * (d / 2 + 0.006f)), new Vector3(0.07f, height + 0.02f, 0.012f), 0.005f, q, 2);
                    mb.RoundedBox(m, new Vector3(width / 2 + 0.05f, height / 2, s * (d / 2 + 0.006f)), new Vector3(0.07f, height + 0.02f, 0.012f), 0.005f, q, 2);
                    mb.RoundedBox(m, new Vector3(0, height + 0.05f, s * (d / 2 + 0.006f)), new Vector3(width + 0.17f, 0.07f, 0.012f), 0.005f, q, 2);
                }
            }, false);
            var c = t.gameObject;
            foreach (float x in new[] { -width / 2 - 0.03f, width / 2 + 0.03f }) ModelKit.Box(c, new Vector3(x, height / 2, 0), new Vector3(0.06f, height, d));
            ModelKit.Box(c, new Vector3(0, height + 0.03f, 0), new Vector3(width + 0.12f, 0.06f, d));
        }

        /// <summary>Swiss T13 socket, facing -Z of the given yaw (wall behind).</summary>
        public static void Socket(Transform parent, Vector3 pos, float yaw, int gangs = 2)
        {
            var t = Root("Socket", parent, pos, yaw);
            Model("SocketT13_" + gangs, t, mb => PropModels.Socket(mb, gangs));
        }

        public static void Radiator(Transform parent, Vector3 pos, float yaw, float length = 1.0f)
        {
            var t = Root("Radiator", parent, pos, yaw);
            Model($"PanelRadiator_{length:F2}", t, mb => PropModels.Radiator(mb, length));
            ModelKit.Box(t.gameObject, new Vector3(0, 0.33f, 0), new Vector3(length, 0.58f, 0.08f));
        }

        /// <summary>Paper globe lamp on a cord.</summary>
        public static void CeilingCord(Transform parent, Vector3 ceilingPos, float drop, Material shade)
        {
            var t = Root("CeilingLamp", parent, ceilingPos, 0);
            Model($"RiceLamp_{drop:F2}_{shade.name}", t, mb => PropModels.RiceLamp(mb, shade, drop));
        }

        // -------------------------------------------------------------- furniture

        public static Transform Bed(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root("Bed", parent, pos, yaw);
            var frame = Mat("BedFramePine", new Color(0.62f, 0.5f, 0.34f), 0.35f, 0.25f);
            var mattress = Mat("MattressStained", new Color(0.72f, 0.72f, 0.68f), 0.35f, 0.02f, 1f);
            var sheet = Mat("SheetGrey", new Color(0.62f, 0.63f, 0.62f), 0.25f, 0.02f, 0.5f);
            var pillow = Mat("PillowGrey", new Color(0.6f, 0.62f, 0.62f), 0.3f, 0.02f, 0.6f);
            var duvet = Mat("DuvetBlue", new Color(0.3f, 0.35f, 0.45f), 0.3f, 0.02f, 0.5f);
            Model("BedModel", t, mb =>
            {
                var q = Quaternion.identity;
                foreach (float x in new[] { -0.47f, 0.47f }) mb.RoundedBox(frame, new Vector3(x, 0.17f, 0), new Vector3(0.04f, 0.16f, 2.04f), 0.01f, q, 2);
                mb.RoundedBox(frame, new Vector3(0, 0.17f, -1.0f), new Vector3(0.98f, 0.16f, 0.04f), 0.01f, q, 2);
                // headboard: posts + slats + rail
                foreach (float x in new[] { -0.47f, 0.47f }) mb.RoundedBox(frame, new Vector3(x, 0.42f, 1.0f), new Vector3(0.06f, 0.84f, 0.06f), 0.012f, q, 2);
                mb.RoundedBox(frame, new Vector3(0, 0.8f, 1.0f), new Vector3(0.9f, 0.06f, 0.04f), 0.01f, q, 2);
                for (int i = 0; i < 7; i++) mb.RoundedBox(frame, new Vector3(-0.36f + i * 0.12f, 0.55f, 1.0f), new Vector3(0.07f, 0.44f, 0.02f), 0.006f, q, 1);
                foreach (var x in new[] { -0.45f, 0.45f }) foreach (var z in new[] { -0.98f, 0.98f })
                    mb.RoundedBox(frame, new Vector3(x, 0.05f, z), new Vector3(0.05f, 0.1f, 0.05f), 0.008f, q, 1);
                mb.RoundedBox(mattress, new Vector3(0, 0.32f, 0), new Vector3(0.9f, 0.17f, 1.95f), 0.05f, q, 3);
                mb.RoundedBox(sheet, new Vector3(0, 0.3f, 0), new Vector3(0.92f, 0.12f, 1.97f), 0.04f, q, 3);
                PropModels.SoftBox(mb, pillow, new Vector3(0.05f, 0.44f, 0.72f), new Vector3(0.62f, 0.11f, 0.36f), Quaternion.Euler(0, 6, 4));
                // duvet: thick body, a turned-back fold and the side hanging down
                mb.RoundedBox(duvet, new Vector3(0.02f, 0.43f, -0.25f), new Vector3(0.96f, 0.07f, 1.3f), 0.03f, Quaternion.Euler(0, -4, 0), 3);
                PropModels.SoftBox(mb, duvet, new Vector3(0.12f, 0.48f, 0.3f), new Vector3(0.72f, 0.08f, 0.36f), Quaternion.Euler(0, 18, 3));
                mb.RoundedBox(duvet, new Vector3(0.49f, 0.27f, -0.3f), new Vector3(0.04f, 0.36f, 1.12f), 0.018f, Quaternion.Euler(0, 0, -4), 2);
            });
            var c = t.gameObject;
            ModelKit.Box(c, new Vector3(0, 0.24f, 0), new Vector3(0.98f, 0.48f, 2.04f));
            ModelKit.Box(c, new Vector3(0, 0.45f, 1.0f), new Vector3(0.98f, 0.9f, 0.08f));
            return t;
        }

        public static Transform Wardrobe(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root("Wardrobe", parent, pos, yaw);
            var m = Mat("WardrobeLaminate", new Color(0.82f, 0.8f, 0.74f), 0.35f, 0.3f, 0.4f);
            var suitcase = Tint("SuitcaseBlack", new Color(0.12f, 0.12f, 0.13f));
            Model("WardrobeModel", t, mb =>
            {
                var q = Quaternion.identity;
                mb.RoundedBox(m, new Vector3(0, 1.03f, 0.01f), new Vector3(1.0f, 1.94f, 0.56f), 0.01f, q, 2);
                mb.RoundedBox(Black, new Vector3(0, 0.04f, -0.02f), new Vector3(0.96f, 0.08f, 0.5f), 0.004f, q, 1);     // plinth
                mb.RoundedBox(m, new Vector3(-0.249f, 1.03f, -0.276f), new Vector3(0.494f, 1.9f, 0.018f), 0.005f, q, 2); // left door
                mb.RoundedBox(m, new Vector3(0.25f, 1.03f, -0.29f), new Vector3(0.494f, 1.9f, 0.018f), 0.005f, Quaternion.Euler(0, 6, 0), 2); // warped right door
                foreach (float x in new[] { -0.06f, 0.07f })
                    mb.Tube(Chrome, new[] { new Vector3(x, 0.95f, -0.29f), new Vector3(x, 0.95f, -0.315f), new Vector3(x, 1.13f, -0.315f), new Vector3(x, 1.13f, -0.29f) }, 0.006f, 8);
                mb.RoundedBox(Cardboard, new Vector3(-0.2f, 2.13f, 0), new Vector3(0.45f, 0.25f, 0.4f), 0.006f, Quaternion.Euler(0, 4, 0), 1);
                mb.RoundedBox(suitcase, new Vector3(0.25f, 2.09f, 0.02f), new Vector3(0.45f, 0.16f, 0.5f), 0.035f, Quaternion.Euler(0, -5, 0), 3);
                mb.Tube(Black, new[] { new Vector3(0.25f, 2.17f, -0.07f), new Vector3(0.25f, 2.19f, -0.05f), new Vector3(0.25f, 2.19f, 0.09f), new Vector3(0.25f, 2.17f, 0.11f) }, 0.008f, 6);
            });
            ModelKit.Box(t.gameObject, new Vector3(0, 1.0f, 0), new Vector3(1.0f, 2.0f, 0.58f));
            return t;
        }

        public static Transform Chair(Transform parent, Vector3 pos, float yaw, Material m = null)
        {
            m = m ?? Wood;
            var t = Root("Chair", parent, pos, yaw);
            Model("Chair_" + m.name, t, mb => PropModels.Chair(mb, m));
            ModelKit.Box(t.gameObject, new Vector3(0, 0.45f, 0), new Vector3(0.43f, 0.9f, 0.43f));
            return t;
        }

        public static Transform Table(Transform parent, Vector3 pos, float yaw, Vector3 size, Material top = null)
        {
            top = top ?? Wood;
            var t = Root("Table", parent, pos, yaw);
            Model($"Table_{size.x:F2}x{size.y:F2}x{size.z:F2}_{top.name}", t, mb => PropModels.Table(mb, size, top, Metal));
            ModelKit.Box(t.gameObject, new Vector3(0, size.y - 0.015f, 0), new Vector3(size.x, 0.03f, size.z));
            foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 })
                ModelKit.Box(t.gameObject, new Vector3(x * (size.x / 2 - 0.04f), size.y / 2, z * (size.z / 2 - 0.04f)), new Vector3(0.05f, size.y, 0.05f));
            return t;
        }

        /// <summary>Bookshelf filled with randomly sized books (one mesh per shelf unit), a few lying flat, some gaps and junk.</summary>
        public static Transform Bookshelf(Transform parent, Vector3 pos, float yaw, float width = 0.8f, int shelves = 5)
        {
            var t = Root("Bookshelf", parent, pos, yaw);
            var m = Mat("ShelfLaminateWhite", new Color(0.8f, 0.79f, 0.74f), 0.35f, 0.25f, 0.4f);
            float h = shelves * 0.36f + 0.05f, d = 0.28f;
            var junk = new System.Collections.Generic.List<Vector3>();
            Model(U("Bookshelf"), t, mb =>
            {
                var q = Quaternion.identity;
                mb.RoundedBox(m, new Vector3(-width / 2, h / 2, 0), new Vector3(0.02f, h, d), 0.003f, q, 1);
                mb.RoundedBox(m, new Vector3(width / 2, h / 2, 0), new Vector3(0.02f, h, d), 0.003f, q, 1);
                mb.Box(m, new Vector3(0, h / 2, d / 2), new Vector3(width, h, 0.005f), 0f);
                var band = Mat("BookBandGold", new Color(0.75f, 0.65f, 0.4f), 0.2f, 0.4f);
                for (int s = 0; s <= shelves; s++)
                {
                    float y = 0.02f + s * 0.36f;
                    mb.RoundedBox(m, new Vector3(0, y, 0), new Vector3(width - 0.02f, 0.02f, d), 0.003f, q, 1);
                    if (s == shelves) { junk.Add(new Vector3(0, y + 0.01f, 0)); continue; }
                    float x = -width / 2 + 0.02f;
                    while (x < width / 2 - 0.06f)
                    {
                        float r = R(0, 1);
                        if (r < 0.08f) { x += R(0.05f, 0.15f); continue; }
                        if (r < 0.16f)
                        {
                            float sw = R(0.14f, 0.2f); if (x + sw > width / 2 - 0.02f) break;
                            int n = RI(2, 5); float yy = y + 0.01f;
                            for (int k = 0; k < n; k++) { float th = R(0.02f, 0.04f); mb.RoundedBox(BookMat(), new Vector3(x + sw / 2, yy + th / 2, -0.02f), new Vector3(sw, th, R(0.16f, 0.22f)), 0.004f, Quaternion.Euler(0, R(-6, 6), 0), 1); yy += th; }
                            x += sw + 0.01f; continue;
                        }
                        float bw = R(0.018f, 0.045f), bh = R(0.17f, 0.31f), bd = R(0.13f, 0.22f);
                        if (x + bw > width / 2 - 0.02f) break;
                        var rot = R(0, 1) < 0.1f ? Quaternion.Euler(0, 0, R(-14, 14)) : q;
                        var c = new Vector3(x + bw / 2, y + 0.01f + bh / 2, -d / 2 + bd / 2 + 0.02f);
                        mb.RoundedBox(BookMat(), c, new Vector3(bw, bh, bd), Mathf.Min(0.006f, bw * 0.3f), rot, 1);
                        if (R(0, 1) < 0.5f) mb.Box(band, c + rot * new Vector3(0, bh * 0.32f, -bd / 2 - 0.0008f), new Vector3(bw * 0.8f, 0.008f, 0.0015f), rot.eulerAngles.y);
                        x += bw + 0.002f;
                    }
                }
            });
            ModelKit.Box(t.gameObject, new Vector3(0, h / 2, 0), new Vector3(width + 0.02f, h, d));
            foreach (var j in junk) Clutter(t, j, width - 0.1f, d - 0.05f, 3);
            return t;
        }

        private static Material BookMat()
        {
            int i = RI(0, 12);
            var hsv = new[] { 0.0f, 0.05f, 0.1f, 0.15f, 0.3f, 0.45f, 0.55f, 0.6f, 0.65f, 0.75f, 0.85f, 0.95f };
            return Mat("Book" + i, Color.HSVToRGB(hsv[i], 0.45f, 0.25f + (i % 3) * 0.12f), 0.3f, 0.15f, 0.3f);
        }

        // -------------------------------------------------------------- small objects

        public static void Bottle(Transform parent, Vector3 pos, float h = 0.28f, Material m = null, bool lyingDown = false)
        {
            var t = Root("Bottle", parent, pos, R(0, 360));
            if (lyingDown) { t.localEulerAngles = new Vector3(0, R(0, 360), 90); t.localPosition += Vector3.up * 0.034f; }
            m = m ?? Glass;
            int li = RI(0, 4);
            var label = Tint("BottleLabel" + li, Color.HSVToRGB(li * 0.23f, 0.35f, 0.75f));
            var cap = Tint("BottleCap" + (li % 2), li % 2 == 0 ? new Color(0.75f, 0.7f, 0.3f) : new Color(0.12f, 0.12f, 0.13f), 0.5f);
            float hq = Mathf.Round(h * 50f) / 50f;
            Model($"Bottle_{hq:F2}_{m.name}_{li}", t, mb => PropModels.Bottle(mb, m, label, cap, hq));
        }

        public static void Can(Transform parent, Vector3 pos, bool crushed = false)
        {
            var c = new[] { new Color(0.6f, 0.1f, 0.1f), new Color(0.75f, 0.7f, 0.2f), new Color(0.2f, 0.3f, 0.55f), new Color(0.6f, 0.6f, 0.62f) };
            int i = RI(0, c.Length);
            var t = Root("Can", parent, pos, R(0, 360));
            var m = ModelKit.Metal("Can" + i, c[i], 0.6f, 0.45f, 0.15f);
            Model($"Can_{i}_{(crushed ? "crushed" : "ok")}", t, mb => PropModels.Can(mb, m, crushed));
        }

        public static void Mug(Transform parent, Vector3 pos)
        {
            var t = Root("Mug", parent, pos, R(0, 360));
            int i = RI(0, 3);
            var m = Tint("Mug" + i, Color.Lerp(Color.HSVToRGB(i * 0.31f + 0.05f, 0.4f, 0.55f), Color.white, 0.5f), 0.6f);
            Model("Mug_" + i, t, mb => PropModels.Mug(mb, m));
        }

        public static void PaperSheet(Transform parent, Vector3 pos, float size = 0.21f)
        {
            Box("Paper", pos + Vector3.up * 0.001f, new Vector3(size, 0.002f, size * 1.41f), Paper, parent, false, false).transform.localEulerAngles = new Vector3(0, R(0, 360), 0);
        }

        public static void ClothesPile(Transform parent, Vector3 pos)
        {
            var t = Root("Clothes", parent, pos, R(0, 360));
            int n = RI(3, 7);
            var items = new System.Collections.Generic.List<(Material, Vector3, Vector3, Quaternion)>();
            for (int i = 0; i < n; i++)
                items.Add((Tint("Cloth" + RI(0, 6), RandomDull(), 0.02f), new Vector3(R(-0.15f, 0.15f), 0.02f + i * 0.032f, R(-0.15f, 0.15f)), new Vector3(R(0.25f, 0.45f), 0.045f, R(0.2f, 0.4f)), Quaternion.Euler(R(-6, 6), R(0, 360), R(-6, 6))));
            Model(U("ClothesPile"), t, mb => { foreach (var (m, c, s, q) in items) PropModels.SoftBox(mb, m, c, s, q); });
        }

        public static void Shoes(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root("Shoes", parent, pos, yaw);
            int i = RI(0, 3);
            var m = Tint("Shoe" + i, Color.HSVToRGB(i * 0.3f + 0.6f, 0.3f, 0.25f), 0.25f);
            var sole = ModelKit.Plastic("ShoeSoleOffWhite", new Color(0.82f, 0.8f, 0.74f), 0.3f, 0.15f);
            float a = R(-15, 15), b = R(-15, 15), dz = R(-0.03f, 0.03f);
            Model(U("Shoes"), t, mb => { PropModels.Shoe(mb, m, sole, new Vector3(0, 0, 0), a); PropModels.Shoe(mb, m, sole, new Vector3(0.12f, 0, dz), b); });
        }

        public static void PizzaBox(Transform parent, Vector3 pos, int stack = 1)
        {
            var t = Root("PizzaBoxes", parent, pos, 0);
            var rots = new float[stack]; for (int i = 0; i < stack; i++) rots[i] = R(-25, 25);
            var grease = Mat("PizzaGrease", new Color(0.4f, 0.3f, 0.15f), 0.4f, 0.5f);
            Model(U("PizzaBoxes"), t, mb =>
            {
                for (int i = 0; i < stack; i++)
                {
                    var q = Quaternion.Euler(0, rots[i], 0); var c = Vector3.up * (0.02f + i * 0.042f);
                    mb.RoundedBox(Cardboard, c, new Vector3(0.36f, 0.04f, 0.36f), 0.004f, q, 1);
                    mb.Box(grease, c + q * new Vector3(0.05f, 0.0205f, -0.04f), new Vector3(0.12f, 0.001f, 0.09f), rots[i] + 30f);
                }
            });
        }

        public static void PowerStrip(Transform parent, Vector3 pos, float yaw)
        {
            var t = Root("PowerStrip", parent, pos, yaw);
            Model("PowerStripCH", t, PropModels.PowerStrip);
        }

        public static void Plant(Transform parent, Vector3 pos, bool dead)
        {
            var t = Root("Plant", parent, pos, R(0, 360));
            var pot = Tint("TerracottaPot", new Color(0.55f, 0.3f, 0.2f), 0.1f);
            var soil = Mat("PotSoil", new Color(0.18f, 0.13f, 0.09f), 0.5f, 0.05f);
            var leaf = dead ? Tint("LeafDead", new Color(0.4f, 0.33f, 0.18f), 0.05f) : Tint("LeafGreen", new Color(0.2f, 0.35f, 0.15f), 0.2f);
            var tilts = new float[9]; for (int i = 0; i < 9; i++) tilts[i] = dead ? R(50, 95) : R(10, 35);
            Model(U("Plant"), t, mb =>
            {
                mb.Lathe(pot, Vector3.zero, Quaternion.identity, ModelKit.P(0.065f, 0, 0.07f, 0.005f, 0.09f, 0.13f, 0.1f, 0.135f, 0.1f, 0.16f, 0.092f, 0.16f, 0.085f, 0.14f, 0, 0.14f), 20, true, false);
                mb.Lathe(soil, new Vector3(0, 0.135f, 0), Quaternion.identity, ModelKit.P(0.086f, 0, 0, 0.004f), 16, false, false);
                for (int i = 0; i < 9; i++)
                {
                    float a = i * 40f;
                    var q = Quaternion.Euler(0, a, 0) * Quaternion.Euler(tilts[i], 0, 0);
                    PropModels.Leaf(mb, leaf, new Vector3(0, 0.14f, 0) + Quaternion.Euler(0, a, 0) * new Vector3(0, 0, 0.02f), q * Quaternion.Euler(-90, 0, 0) * Quaternion.Euler(90, 0, 0), 0.22f + (i % 3) * 0.04f, 0.06f);
                }
            });
            ModelKit.Box(t.gameObject, new Vector3(0, 0.08f, 0), new Vector3(0.2f, 0.16f, 0.2f));
        }

        public static void Jacket(Transform parent, Vector3 pos, float yaw, Color c)
        {
            var t = Root("Jacket", parent, pos, yaw);
            var m = Tint("Jacket" + c.GetHashCode(), c, 0.1f);
            Model("Jacket_" + m.name, t, mb =>
            {
                mb.RoundedBox(m, new Vector3(0, -0.37f, 0.05f), new Vector3(0.46f, 0.68f, 0.1f), 0.04f, Quaternion.Euler(4, 0, 0), 3);
                PropModels.SoftBox(mb, m, new Vector3(0, -0.01f, 0.07f), new Vector3(0.26f, 0.14f, 0.13f), Quaternion.identity);       // hood bunched at the hook
                PropModels.SoftBox(mb, m, new Vector3(0, -0.06f, 0.04f), new Vector3(0.36f, 0.08f, 0.1f), Quaternion.identity);         // shoulders
                foreach (float s in new[] { -1f, 1f })
                    mb.Tube(m, MeshBuilder.Curve(new[] { new Vector3(s * 0.2f, -0.1f, 0.04f), new Vector3(s * 0.25f, -0.35f, 0.02f), new Vector3(s * 0.22f, -0.62f, 0.03f) }, 6), 0.045f, 10);
                mb.Box(Chrome, new Vector3(0, -0.37f, -0.002f), new Vector3(0.008f, 0.62f, 0.004f), 0f);    // zip
            });
        }

        public static void Poster(Transform parent, Vector3 pos, float yaw, Vector2 size, Color c)
        {
            var t = Root("Poster", parent, pos, yaw);
            Box("Sheet", Vector3.zero, new Vector3(size.x, size.y, 0.003f), Tint("Poster" + c.GetHashCode(), c, 0.1f), t, false, false);
            Box("Corner_Peel", new Vector3(size.x / 2 - 0.05f, -size.y / 2 + 0.05f, -0.01f), new Vector3(0.1f, 0.1f, 0.002f), Paper, t, false, false).transform.localEulerAngles = new Vector3(-25, 0, 45);
        }

        public static void Ashtray(Transform parent, Vector3 pos)
        {
            var t = Root("Ashtray", parent, pos, 0);
            int n = RI(4, 9);
            var butts = new System.Collections.Generic.List<(Vector3, float)>();
            for (int i = 0; i < n; i++) butts.Add((new Vector3(R(-0.03f, 0.03f), 0.014f, R(-0.03f, 0.03f)), R(0, 360)));
            var filter = Tint("CigButt", new Color(0.8f, 0.6f, 0.35f));
            var ash = Mat("Ash", new Color(0.35f, 0.34f, 0.32f), 0.4f, 0.05f);
            Model(U("Ashtray"), t, mb =>
            {
                mb.Lathe(Glass, Vector3.zero, Quaternion.identity, ModelKit.P(0.05f, 0, 0.06f, 0.006f, 0.062f, 0.025f, 0.058f, 0.026f, 0.045f, 0.01f, 0, 0.009f), 20);
                mb.Lathe(ash, new Vector3(0, 0.01f, 0), Quaternion.identity, ModelKit.P(0.042f, 0, 0.02f, 0.004f, 0, 0.005f), 14, false, false);
                foreach (var (p, yaw) in butts)
                {
                    var q = Quaternion.Euler(0, yaw, 0);
                    mb.Tube(filter, new[] { p, p + q * new Vector3(0.018f, 0.002f, 0) }, 0.0042f, 8);
                    mb.Tube(Paper, new[] { p + q * new Vector3(0.018f, 0.002f, 0), p + q * new Vector3(0.03f, 0.003f, 0) }, 0.004f, 8);
                }
            });
        }

        /// <summary>Random small junk scattered on a surface (desk, shelf top, counter).</summary>
        public static void Clutter(Transform parent, Vector3 center, float w, float d, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var p = center + new Vector3(R(-w / 2, w / 2), 0, R(-d / 2, d / 2));
                switch (RI(0, 7))
                {
                    case 0: Bottle(parent, p, R(0.2f, 0.3f)); break;
                    case 1: Can(parent, p, R(0, 1) < 0.3f); break;
                    case 2: Mug(parent, p); break;
                    case 3: PaperSheet(parent, p); break;
                    case 4:
                    {
                        var s = new Vector3(R(0.06f, 0.15f), 0.08f, R(0.06f, 0.15f)); var m = Tint("Junk" + RI(0, 5), RandomDull());
                        var t = Root("SmallBox", parent, p, R(0, 360));
                        Model(U("SmallBox"), t, mb => mb.RoundedBox(m, new Vector3(0, s.y / 2, 0), s, 0.005f, Quaternion.identity, 1));
                        break;
                    }
                    case 5:
                    {
                        var t = Root("Jar", parent, p, R(0, 360));
                        Model("Jar", t, mb => PropModels.Jar(mb, Glass, Tint("JarLid", new Color(0.6f, 0.15f, 0.1f), 0.4f)));
                        break;
                    }
                    default:
                    {
                        int li = RI(0, 3); var m = Tint("Lighter" + li, Color.HSVToRGB(li * 0.33f, 0.6f, 0.6f), 0.5f);
                        var t = Root("Lighter", parent, p, R(0, 360));
                        Model("Lighter_" + li, t, mb =>
                        {
                            mb.RoundedBox(m, new Vector3(0, 0.01f, 0), new Vector3(0.024f, 0.02f, 0.07f), 0.006f, Quaternion.identity, 2);
                            mb.RoundedBox(Chrome, new Vector3(0, 0.01f, 0.04f), new Vector3(0.022f, 0.018f, 0.014f), 0.003f, Quaternion.identity, 1);
                        });
                        break;
                    }
                }
            }
        }

        /// <summary>Flat stain decal (slightly above a surface). Uses a darkened, smooth quad.</summary>
        public static void Stain(Transform parent, Vector3 pos, Vector3 normalEuler, float size, Color c)
        {
            var q = Prim(PrimitiveType.Quad, "Stain", pos, new Vector3(size, size * R(0.6f, 1.2f), 1), MakeTransparent(Mat("Stain" + c.GetHashCode(), c, 0.6f, 0.4f), 0.35f), parent, normalEuler, false);
            q.transform.localEulerAngles += new Vector3(0, 0, R(0, 360));
        }
    }
}
