using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.Shift;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Employee side of the Rigiblick (overhaul 2). Plan, shop-local:
    ///   partition z -14.075 with the customer storage door (x -6.3..-5.3) and the STAFF door behind the till (x 6.4..7.4)
    ///   corridor  x -0.5..8, z -14.15..-15.55   (coat hooks, notices, fire extinguisher, fuse box)
    ///   corridor wall z -15.625 with doors: stockroom (x 0.1..1.0), WC (x 2.0..2.8), office (x 4.0..5.0)
    ///   stockroom x -8..-0.5 full depth + x -0.5..1.6 behind the corridor (cleaning corner, racks, emergency exit)
    ///   WC x 1.735..3.615, office x 3.735..8, both z -15.69..-18
    /// The till area is entered through a waist-high saloon gate between the counter return and the partition.
    /// Every door: hinge-side pivot, frame with architraves, lever handles both sides, hinges, kick plates.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const float PZ = -14.075f, CZ = -15.625f, WallT = 0.12f, FloorY = 0.04f;

        private static Material WallIntMat => Mat("ShopWallInterior", new Color(0.86f, 0.86f, 0.83f), 0.2f, 0.25f, 0.25f);

        private static void WallX(string name, float x0, float x1, float z, float t, Material m)
            => C(name, new Vector3((x0 + x1) / 2, CeilY / 2, z), new Vector3(x1 - x0, CeilY, t), m);
        private static void WallZ(string name, float x, float z0, float z1, Material m)
            => C(name, new Vector3(x, CeilY / 2, (z0 + z1) / 2), new Vector3(WallT, CeilY, Mathf.Abs(z1 - z0)), m);
        private static void LintelX(string name, float x0, float x1, float z, float t, Material m)
            => C(name, new Vector3((x0 + x1) / 2, (2.1f + CeilY) / 2, z), new Vector3(x1 - x0, CeilY - 2.1f, t), m);

        // ------------------------------------------------------------------ shell, doors, floors, lights

        private static void BuildBackOfHouse()
        {
            var wall = WallIntMat;
            WallX("Partition_A", -8f, -6.3f, PZ, 0.15f, wall);
            WallX("Partition_B", -5.3f, 6.4f, PZ, 0.15f, wall);
            WallX("Partition_C", 7.4f, 8f, PZ, 0.15f, wall);
            LintelX("Lintel_Storage", -6.3f, -5.3f, PZ, 0.15f, wall);
            LintelX("Lintel_Staff", 6.4f, 7.4f, PZ, 0.15f, wall);

            WallX("CorridorWall_1", -0.5f, 0.1f, CZ, WallT, wall);
            WallX("CorridorWall_2", 1.0f, 2.0f, CZ, WallT, wall);
            WallX("CorridorWall_3", 2.8f, 4.0f, CZ, WallT, wall);
            WallX("CorridorWall_4", 5.0f, 7.99f, CZ, WallT, wall);
            LintelX("Lintel_StoreBack", 0.1f, 1.0f, CZ, WallT, wall);
            LintelX("Lintel_WC", 2.0f, 2.8f, CZ, WallT, wall);
            LintelX("Lintel_Office", 4.0f, 5.0f, CZ, WallT, wall);
            WallZ("CorridorEnd_W", -0.44f, PZ - 0.075f, CZ + 0.06f, wall);
            WallZ("Wall_StorageWC", 1.675f, CZ - 0.06f, -17.99f, wall);
            WallZ("Wall_WCOffice", 3.675f, CZ - 0.06f, -17.99f, wall);

            // floors: grey vinyl in corridor + office, small tiles in the WC (the concrete slab underneath collides)
            var vinyl = GridTex("OfficeVinyl", new Color(0.5f, 0.49f, 0.46f), new Color(0.44f, 0.43f, 0.4f), 2, 0.35f, new Vector2(4f, 4f), 0.06f);
            var vinylCorr = GridTex("OfficeVinylCorridor", new Color(0.5f, 0.49f, 0.46f), new Color(0.44f, 0.43f, 0.4f), 2, 0.35f, new Vector2(8.5f, 1.4f), 0.06f);
            C("Floor_Corridor", new Vector3(3.75f, FloorY + 0.002f, -14.85f), new Vector3(8.5f, 0.004f, 1.4f), vinylCorr, false);
            C("Floor_Office", new Vector3(5.86f, FloorY + 0.002f, -16.84f), new Vector3(4.25f, 0.004f, 2.3f), vinyl, false);
            var wcFloor = GridTex("WCFloorTiles", new Color(0.62f, 0.62f, 0.6f), new Color(0.35f, 0.35f, 0.34f), 4, 0.5f, new Vector2(1.9f / 1.2f, 2.3f / 1.2f));
            C("Floor_WC", new Vector3(2.675f, FloorY + 0.002f, -16.84f), new Vector3(1.88f, 0.004f, 2.3f), wcFloor, false);

            // skirting boards along the corridor and office
            var skirt = Mat("SkirtingGrey", new Color(0.3f, 0.3f, 0.3f), 0.3f, 0.3f);
            C("Skirting_CorrS", new Vector3(3.75f, FloorY + 0.04f, -14.16f), new Vector3(8.5f, 0.08f, 0.012f), skirt, false);
            C("Skirting_CorrN1", new Vector3(5.0f + 1.5f, FloorY + 0.04f, -15.56f), new Vector3(3f, 0.08f, 0.012f), skirt, false);
            C("Skirting_OffBack", new Vector3(5.86f, FloorY + 0.04f, -17.98f), new Vector3(4.25f, 0.08f, 0.012f), skirt, false);

            // doors
            var grey = Mat("StaffDoorGrey", new Color(0.58f, 0.6f, 0.6f), 0.25f, 0.35f, 0.25f);
            var oak = Mat("DoorOakVeneer", new Color(0.62f, 0.48f, 0.32f), 0.2f, 0.35f, 0.15f);
            var frame = ModelKit.Metal("DoorFrameSteel", new Color(0.66f, 0.67f, 0.66f), 0.45f, 0.5f);
            DetailedDoor("Door_Storage", new Vector3(-6.3f, 0, PZ), 1.0f, -100f, grey, frame, "stockroom door", "STOCKROOM\nSTAFF ONLY", 0.15f);
            DetailedDoor("Door_Staff", new Vector3(6.4f, 0, PZ), 1.0f, -100f, grey, frame, "staff door", "STAFF ONLY", 0.15f);
            DetailedDoor("Door_StorageBack", new Vector3(1.0f, 0, CZ), 0.9f, -100f, grey, frame, "stockroom door", "STOCKROOM", WallT, true);
            DetailedDoor("Door_WC", new Vector3(2.0f, 0, CZ), 0.8f, 100f, oak, frame, "WC door", "WC  STAFF", WallT);
            var office = DetailedDoor("Door_Office", new Vector3(4.0f, 0, CZ), 1.0f, 100f, oak, frame, "office door", "OFFICE", WallT);
            // the office (time clock, lockers, cash protocol) is locked: your key is on your keyring
            Set(office, "lockable", true); Set(office, "locked", true);
            Set(office, "requiresBelonging", "keys");
            Set(office, "needKeyMessage", "Locked. The office key is on your keyring - and your keyring is at home, in the bowl by the door.");
            Set(office, "unlockedFlag", "office_open_d{d}");
            Set(office, "alsoUnlockedIfFlag", "night{d}_clockin");

            // lights: corridor tube, office twin-tube, WC dome
            var tube = Mat("OfficeTube", new Color(0.95f, 1f, 0.95f), 0.02f, 0.3f, 0f, new Color(1.7f, 1.8f, 1.7f));
            var housing = ModelKit.Plastic("LuminaireWhite", new Color(0.88f, 0.88f, 0.86f), 0.35f);
            ModelKit.Make("CorridorTube", shop, new Vector3(3.6f, CeilY - 0.005f, -14.85f), Q0, mb => LuminaireMesh(mb, housing, tube, 1.25f, 1), false);
            var cl = PointLight("CorridorLight", Vector3.zero, new Color(0.93f, 1f, 0.95f), 0.75f, 6.5f, shop, LightShadows.None);
            cl.transform.localPosition = new Vector3(3.6f, CeilY - 0.3f, -14.85f);
            ModelKit.Make("OfficeTube", shop, new Vector3(5.85f, CeilY - 0.005f, -16.85f), Q0, mb => LuminaireMesh(mb, housing, tube, 1.25f, 2), false);
            var ol = PointLight("OfficeLight", Vector3.zero, new Color(0.95f, 1f, 0.96f), 1.0f, 6f, shop, LightShadows.Soft);
            ol.transform.localPosition = new Vector3(5.85f, CeilY - 0.35f, -16.85f);
            var opal = Mat("WCLampOpal", new Color(0.95f, 0.93f, 0.88f), 0.02f, 0.3f, 0f, new Color(1.4f, 1.3f, 1.1f));
            ModelKit.Make("WCLamp", shop, new Vector3(2.675f, CeilY, -16.85f), Q0, mb =>
            {
                mb.Lathe(housing, Vector3.zero, Quaternion.Euler(180, 0, 0), ModelKit.P(0.16f, 0, 0.16f, 0.02f, 0, 0.02f), 24);
                mb.Lathe(opal, new Vector3(0, -0.02f, 0), Quaternion.Euler(180, 0, 0), ModelKit.P(0.15f, 0, 0.14f, 0.04f, 0.1f, 0.075f, 0, 0.09f), 24);
            }, false);
            var wl = PointLight("WCLight", Vector3.zero, new Color(1f, 0.92f, 0.8f), 0.6f, 3.5f, shop, LightShadows.None);
            wl.transform.localPosition = new Vector3(2.675f, CeilY - 0.3f, -16.85f);

            BuildCounterGate();
            BuildCorridor();
            BuildWC();
            BuildCleaningCorner();
        }

        /// <summary>Door in a wall running along x. hingeRight: hinge on the +x jamb (leaf built toward -x), sign still faces +z.</summary>
        private static Door DetailedDoor(string name, Vector3 hinge, float w, float openAngle, Material leaf, Material frame, string label, string sign, float wallT, bool hingeRight = false)
        {
            PropKit.DoorFrame(shop, new Vector3(hinge.x + (hingeRight ? -w / 2 : w / 2), FloorY, hinge.z), 0f, w, 2.06f, frame, wallT);
            var pivot = new GameObject(name).transform;
            pivot.SetParent(shop, false);
            pivot.localPosition = new Vector3(hinge.x, FloorY, hinge.z);
            if (hingeRight) pivot.localEulerAngles = new Vector3(0, 180f, 0);
            ModelKit.Make($"DoorLeaf_{w:F2}_{leaf.name}", pivot, Vector3.zero, Q0, mb => DoorLeafMesh(mb, w, 2.04f, leaf), false, false);
            var col = new GameObject("LeafCollider"); col.transform.SetParent(pivot, false);
            var bc = col.AddComponent<BoxCollider>(); bc.center = new Vector3(w / 2, 1.02f, 0); bc.size = new Vector3(w - 0.02f, 2.04f, 0.045f);
            if (!string.IsNullOrEmpty(sign))
            {
                float sz = hingeRight ? -1f : 1f;   // the +z world face is local -z on a flipped leaf
                C("SignPlate", new Vector3(w / 2, 1.58f, sz * 0.0245f), new Vector3(0.36f, sign.Contains("\n") ? 0.13f : 0.09f, 0.003f), PropKit.WhitePlastic, false, pivot);
                LocalText(sign, new Vector3(w / 2, 1.58f, sz * 0.0265f), hingeRight ? 0f : 180f, 0.03f, new Color(0.12f, 0.12f, 0.12f), pivot);
            }
            foreach (var r in pivot.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            var d = pivot.gameObject.AddComponent<Door>();
            Set(d, "displayName", label); Set(d, "lockable", false); Set(d, "locked", false);
            Set(d, "openAngle", openAngle); Set(d, "creak", false);
            return d;
        }

        private static void DoorLeafMesh(MeshBuilder mb, float w, float h, Material leaf)
        {
            var steel = MSteel;
            mb.RoundedBox(leaf, new Vector3(w / 2, h / 2, 0), new Vector3(w - 0.012f, h, 0.044f), 0.006f, Q0, 2);
            // three butt hinges on the hinge edge
            foreach (var y in new[] { 0.22f, h * 0.55f, h - 0.22f })
            {
                mb.Lathe(steel, new Vector3(-0.004f, y - 0.055f, 0f), Q0, ModelKit.P(0.007f, 0, 0.0095f, 0.004f, 0.0095f, 0.106f, 0.007f, 0.11f), 10);
                mb.Lathe(steel, new Vector3(-0.004f, y + 0.055f, 0f), Q0, ModelKit.P(0.004f, 0, 0.004f, 0.01f, 0f, 0.014f), 8);
                foreach (float s in new[] { 1f, -1f }) mb.Box(steel, new Vector3(0.012f, y, s * 0.0225f), new Vector3(0.026f, 0.1f, 0.0015f), 0f);
            }
            // lever handles on roses, euro cylinder below, kick plates - both faces
            float hx = w - 0.075f, hy = 1.02f;
            foreach (float s in new[] { 1f, -1f })
            {
                var rot = Quaternion.Euler(s * 90f, 0, 0);
                float z0 = s * 0.022f;
                mb.Lathe(steel, new Vector3(hx, hy, z0), rot, ModelKit.P(0.026f, 0, 0.026f, 0.004f, 0.022f, 0.009f, 0.011f, 0.011f, 0f, 0.011f), 18);
                mb.Lathe(steel, new Vector3(hx, hy - 0.13f, z0), rot, ModelKit.P(0.02f, 0, 0.02f, 0.005f, 0.016f, 0.008f, 0f, 0.008f), 16);
                mb.Box(MBlack, new Vector3(hx, hy - 0.13f, z0 + s * 0.0085f), new Vector3(0.0025f, 0.012f, 0.002f), 0f);
                mb.Tube(steel, MeshBuilder.Curve(new[] { new Vector3(hx, hy, z0 + s * 0.008f), new Vector3(hx, hy, z0 + s * 0.05f), new Vector3(hx - 0.025f, hy, z0 + s * 0.063f), new Vector3(hx - 0.135f, hy - 0.006f, z0 + s * 0.063f) }, 5), 0.0085f, 10);
                mb.Box(steel, new Vector3(w / 2, 0.11f, s * 0.0232f), new Vector3(w - 0.08f, 0.18f, 0.0015f), 0f);
            }
        }

        private static void LuminaireMesh(MeshBuilder mb, Material housing, Material tube, float len, int tubes)
        {
            mb.RoundedBox(housing, new Vector3(0, -0.035f, 0), new Vector3(len, 0.06f, tubes == 1 ? 0.12f : 0.24f), 0.01f, Q0, 2);
            for (int i = 0; i < tubes; i++)
            {
                float z = tubes == 1 ? 0 : (i == 0 ? -0.06f : 0.06f);
                mb.Tube(tube, new List<Vector3> { new Vector3(-len / 2 + 0.06f, -0.08f, z), new Vector3(len / 2 - 0.06f, -0.08f, z) }, 0.0135f, 12);
                foreach (float s in new[] { -1f, 1f }) mb.Box(housing, new Vector3(s * (len / 2 - 0.04f), -0.075f, z), new Vector3(0.04f, 0.04f, 0.04f), 0f);
            }
        }

        // ------------------------------------------------------------------ till-area gate

        private static void BuildCounterGate()
        {
            var root = new GameObject("StaffGate").transform;
            root.SetParent(shop, false);
            root.localPosition = new Vector3(3.35f, FloorY, -13.3f);
            var green = Mat("CounterFrontGreen", new Color(0.1f, 0.3f, 0.2f), 0.25f, 0.4f, 0.2f);
            var top = Mat("CounterTopLaminate", new Color(0.62f, 0.55f, 0.45f), 0.25f, 0.45f, 0.3f);
            const float L = 0.68f;
            Transform Leaf(string n, Vector3 hingeLocal, float yaw, float textYaw, float textZ)
            {
                var p = new GameObject(n).transform; p.SetParent(root, false);
                p.localPosition = hingeLocal; p.localEulerAngles = new Vector3(0, yaw, 0);
                ModelKit.Make("GateLeaf", p, Vector3.zero, Q0, mb =>
                {
                    mb.Lathe(MSteel, new Vector3(0, 0, 0), Q0, ModelKit.P(0.018f, 0, 0.018f, 1.0f, 0.012f, 1.01f), 12);       // hinge post
                    mb.RoundedBox(green, new Vector3(L / 2 + 0.01f, 0.56f, 0), new Vector3(L - 0.02f, 0.72f, 0.028f), 0.006f, Q0, 2);
                    mb.RoundedBox(top, new Vector3(L / 2 + 0.005f, 0.955f, 0), new Vector3(L - 0.01f, 0.035f, 0.07f), 0.008f, Q0, 2);
                    mb.Box(MSteel, new Vector3(L / 2, 0.19f, 0), new Vector3(L - 0.04f, 0.03f, 0.032f), 0f);
                }, false, false);
                C("StaffOnlyPlate", new Vector3(L / 2, 0.72f, textZ * 0.9f), new Vector3(0.42f, 0.09f, 0.003f), PropKit.WhitePlastic, false, p);
                LocalText("STAFF ONLY", new Vector3(L / 2, 0.72f, textZ), textYaw, 0.032f, new Color(0.7f, 0.1f, 0.1f), p);
                return p;
            }
            // leaf A hangs on the end of the counter return and points -z; leaf B hangs on the partition and points +z.
            // Both swing into the till area (+x). Sales-side faces: A local -z, B local +z.
            var a = Leaf("LeafA", new Vector3(0, 0, 0.68f), 90f, 0f, -0.0175f);
            var b = Leaf("LeafB", new Vector3(0, 0, -0.69f), -90f, 180f, 0.0175f);
            foreach (var r in root.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            var g = root.gameObject.AddComponent<SwingGate>();
            Set(g, "leaves", new[] { a, b });
            Set(g, "openAngles", new[] { -88f, 88f });
        }

        // ------------------------------------------------------------------ corridor

        private static void BuildCorridor()
        {
            // coat rail with employee jackets on the back of the partition (faces the corridor, -z)
            var rail = new GameObject("CoatRail").transform; rail.SetParent(shop, false); rail.localPosition = new Vector3(2.4f, 1.72f, -14.17f);
            ModelKit.Make("CoatRailModel", rail, Vector3.zero, Q0, mb =>
            {
                mb.RoundedBox(PropKit.Wood, new Vector3(0, 0, -0.012f), new Vector3(1.3f, 0.09f, 0.022f), 0.006f, Q0, 2);
                for (int i = 0; i < 5; i++)
                {
                    float x = -0.52f + i * 0.26f;
                    mb.Tube(PropKit.Chrome, MeshBuilder.Curve(new[] { new Vector3(x, 0, -0.02f), new Vector3(x, 0.0f, -0.07f), new Vector3(x, 0.035f, -0.09f) }, 4), 0.006f, 8);
                    mb.Lathe(PropKit.Chrome, new Vector3(x, 0, -0.022f), Quaternion.Euler(-90, 0, 0), ModelKit.P(0.012f, 0, 0.01f, 0.006f, 0, 0.006f), 10);
                }
            }, false);
            PropKit.Jacket(shop, new Vector3(1.88f, 1.74f, -14.27f), 180f, new Color(0.1f, 0.14f, 0.22f));
            PropKit.Jacket(shop, new Vector3(2.66f, 1.74f, -14.27f), 180f, new Color(0.62f, 0.5f, 0.15f));
            // spare high-vis vest
            ModelKit.Make("HiVisVest", shop, new Vector3(2.14f, 1.72f, -14.25f), Quaternion.Euler(0, 180, 0), mb =>
            {
                var hv = Mat("HiVisYellow", new Color(0.85f, 0.95f, 0.15f), 0.2f, 0.3f, 0f, new Color(0.15f, 0.18f, 0.02f));
                var refl = ModelKit.Metal("ReflectiveTape", new Color(0.8f, 0.8f, 0.8f), 0.7f, 0.4f);
                mb.RoundedBox(hv, new Vector3(0, -0.33f, 0.03f), new Vector3(0.42f, 0.56f, 0.04f), 0.03f, Q0, 2);
                mb.Box(refl, new Vector3(0, -0.4f, 0.052f), new Vector3(0.42f, 0.04f, 0.004f), 0f);
                mb.Box(refl, new Vector3(0, -0.52f, 0.052f), new Vector3(0.42f, 0.04f, 0.004f), 0f);
            }, false);
            // boots on a tray under the coats
            var shoeUp = Mat("WorkBootLeather", new Color(0.12f, 0.1f, 0.08f), 0.4f, 0.3f);
            ModelKit.Make("BootTray", shop, new Vector3(2.4f, FloorY, -14.4f), Q0, mb =>
            {
                mb.RoundedBox(MBlack, new Vector3(0, 0.01f, 0), new Vector3(0.8f, 0.02f, 0.36f), 0.008f, Q0, 1);
                PropModels.Shoe(mb, shoeUp, MRubber, new Vector3(-0.2f, 0.02f, 0), 95f);
                PropModels.Shoe(mb, shoeUp, MRubber, new Vector3(-0.08f, 0.02f, 0.02f), 85f);
            }, false);

            // fire extinguisher on the east end wall
            ModelKit.Make("FireExtinguisher", shop, new Vector3(7.86f, FloorY + 0.55f, -15.25f), Quaternion.Euler(0, -90, 0), mb =>
            {
                var red = Mat("ExtinguisherRed", new Color(0.72f, 0.06f, 0.05f), 0.15f, 0.6f, 0.1f);
                mb.Lathe(red, Vector3.zero, Q0, ModelKit.P(0.075f, 0, 0.08f, 0.01f, 0.08f, 0.44f, 0.06f, 0.5f, 0.025f, 0.52f, 0.025f, 0.56f), 20);
                mb.Box(MBlack, new Vector3(0, 0.59f, 0), new Vector3(0.03f, 0.05f, 0.05f), 0f);
                mb.Box(MSteel, new Vector3(0, 0.62f, 0.03f), new Vector3(0.025f, 0.012f, 0.12f), 8f);
                mb.Tube(MRubber, MeshBuilder.Curve(new[] { new Vector3(0, 0.58f, -0.03f), new Vector3(0, 0.55f, -0.1f), new Vector3(0.06f, 0.3f, -0.09f), new Vector3(0.07f, 0.12f, -0.07f) }, 6), 0.009f, 8);
                mb.Box(PropKit.WhitePlastic, new Vector3(0, 0.24f, 0.0805f), new Vector3(0.09f, 0.14f, 0.002f), 0f);
                mb.Box(MDark, new Vector3(0, 0.45f, -0.09f), new Vector3(0.05f, 0.18f, 0.03f), 0f);   // wall bracket
            }, true);
            C("ExtinguisherSign", new Vector3(7.975f, 1.55f, -15.25f), new Vector3(0.004f, 0.2f, 0.2f), Mat("SafetySignRed", new Color(0.75f, 0.08f, 0.06f), 0.1f, 0.3f), false);
            LocalText("FIRE\nEXT.", new Vector3(7.972f, 1.55f, -15.25f), 90f, 0.03f, Color.white);

            // fuse box on the corridor's west end wall (faces +x)
            ModelKit.Make("FuseBox", shop, new Vector3(-0.37f, 1.5f, -14.85f), Quaternion.Euler(0, 90, 0), mb =>
            {
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0.04f), new Vector3(0.5f, 0.62f, 0.08f), 0.01f, Q0, 2);
                mb.RoundedBox(MDark, new Vector3(0, 0.1f, 0.082f), new Vector3(0.4f, 0.08f, 0.004f), 0.002f, Q0, 1);
                for (int i = 0; i < 10; i++) mb.Box(PropKit.WhitePlastic, new Vector3(-0.18f + i * 0.04f, 0.1f, 0.088f), new Vector3(0.016f, 0.03f, 0.01f), 0f);
                mb.Box(MSteel, new Vector3(0.2f, -0.15f, 0.083f), new Vector3(0.02f, 0.06f, 0.006f), 0f);
            }, false);

            // staff notices on the corridor side of the partition
            var cork = Mat("Cork", new Color(0.62f, 0.45f, 0.28f), 0.6f, 0.05f, 0.3f);
            NoticeBoard("CorridorBoard", new Vector3(5.45f, 1.5f, -14.16f), 0f, new Vector2(1.2f, 0.8f), cork, 5);
            // first aid box
            ModelKit.Make("FirstAid", shop, new Vector3(0.6f, 1.55f, -14.16f), Quaternion.Euler(0, 180, 0), mb =>
            {
                var g = Mat("FirstAidGreen", new Color(0.1f, 0.55f, 0.3f), 0.15f, 0.3f);
                mb.RoundedBox(g, new Vector3(0, 0, 0.05f), new Vector3(0.35f, 0.3f, 0.1f), 0.012f, Q0, 2);
                mb.Box(PropKit.WhitePlastic, new Vector3(0, 0, 0.1005f), new Vector3(0.12f, 0.035f, 0.002f), 0f);
                mb.Box(PropKit.WhitePlastic, new Vector3(0, 0, 0.1005f), new Vector3(0.035f, 0.12f, 0.002f), 0f);
            }, false);
            // CCTV dome in the corridor
            ModelKit.Make("CorridorDome", shop, new Vector3(7.5f, CeilY, -14.5f), Q0, mb =>
            {
                mb.Lathe(PropKit.WhitePlastic, Vector3.zero, Quaternion.Euler(180, 0, 0), ModelKit.P(0.075f, 0, 0.075f, 0.02f, 0, 0.02f), 16);
                mb.Lathe(MBlack, new Vector3(0, -0.02f, 0), Quaternion.Euler(180, 0, 0), ModelKit.P(0.06f, 0, 0.05f, 0.03f, 0, 0.055f), 16);
            }, false);
        }

        private static void NoticeBoard(string name, Vector3 pos, float yaw, Vector2 size, Material cork, int sheets)
        {
            // board front faces local -z (yaw 0 = faces -z, i.e. into the corridor/office side of a z-wall)
            var rnd = new System.Random(name.GetHashCode());
            float Rr(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var pinCols = new[] { new Color(0.8f, 0.1f, 0.1f), new Color(0.1f, 0.3f, 0.8f), new Color(0.95f, 0.8f, 0.1f), new Color(0.1f, 0.6f, 0.2f) };
            ModelKit.Make(name, shop, pos, Quaternion.Euler(0, yaw, 0), mb =>
            {
                mb.RoundedBox(PropKit.Chrome, new Vector3(0, 0, -0.012f), new Vector3(size.x, size.y, 0.024f), 0.004f, Q0, 1);
                mb.Box(cork, new Vector3(0, 0, -0.0245f), new Vector3(size.x - 0.04f, size.y - 0.04f, 0.002f), 0f);
                for (int i = 0; i < sheets; i++)
                {
                    var c = new Vector3(Rr(-size.x / 2 + 0.16f, size.x / 2 - 0.16f), Rr(-size.y / 2 + 0.17f, size.y / 2 - 0.17f), -0.0265f - i * 0.0006f);
                    var paper = i % 3 == 2 ? Mat("NoticeYellow", new Color(0.92f, 0.86f, 0.45f), 0.15f, 0.05f, 0.2f) : PropKit.Paper;
                    float w = Rr(0.15f, 0.24f), h = w * 1.41f;
                    mb.Push(c, Quaternion.Euler(0, 0, Rr(-6f, 6f)));
                    mb.Box(paper, Vector3.zero, new Vector3(w, h, 0.001f), 0f);
                    for (int l = 0; l < 7; l++) mb.Box(MDark, new Vector3(Rr(-0.02f, 0.01f), h / 2 - 0.035f - l * h / 9f, -0.0006f), new Vector3(w * Rr(0.5f, 0.8f), 0.004f, 0.0004f), 0f);
                    mb.ResetXf();
                    var pin = ModelKit.Plastic("Pin" + (i % 4), pinCols[i % 4], 0.6f);
                    mb.Lathe(pin, c + new Vector3(0, h / 2 - 0.015f, -0.001f), Quaternion.Euler(-90, 0, 0), ModelKit.P(0.006f, 0, 0.006f, 0.008f, 0.004f, 0.01f, 0, 0.012f), 8);
                }
            }, false);
        }

        // ------------------------------------------------------------------ WC

        private static void BuildWC()
        {
            var ceramic = PropKit.Ceramic;
            var tiles = GridTex("WCWallTiles", new Color(0.86f, 0.87f, 0.86f), new Color(0.62f, 0.62f, 0.6f), 4, 0.75f, new Vector2(2.3f / 0.6f, 1.4f / 0.6f));
            var tilesW = GridTex("WCWallTilesNarrow", new Color(0.86f, 0.87f, 0.86f), new Color(0.62f, 0.62f, 0.6f), 4, 0.75f, new Vector2(1.88f / 0.6f, 1.4f / 0.6f));
            C("WCTiles_W", new Vector3(1.742f, FloorY + 0.7f, -16.84f), new Vector3(0.006f, 1.4f, 2.28f), tiles, false);
            C("WCTiles_E", new Vector3(3.608f, FloorY + 0.7f, -16.84f), new Vector3(0.006f, 1.4f, 2.28f), tiles, false);
            C("WCTiles_N", new Vector3(2.675f, FloorY + 0.7f, -17.983f), new Vector3(1.86f, 1.4f, 0.006f), tilesW, false);

            // wall-hung toilet with concealed cistern + flush plate (Swiss standard)
            var wc = new GameObject("Toilet").transform; wc.SetParent(shop, false); wc.localPosition = new Vector3(3.05f, FloorY, -17.98f);
            ModelKit.Make("ToiletModel", wc, Vector3.zero, Q0, mb =>
            {
                var water = MakeTransparent(Mat("ToiletWater", new Color(0.55f, 0.65f, 0.65f), 0.02f, 0.95f), 0.6f);
                mb.RoundedBox(ceramic, new Vector3(0, 0.3f, 0.12f), new Vector3(0.36f, 0.24f, 0.24f), 0.07f, Q0, 3);      // body against the wall
                mb.Push(new Vector3(0, 0.22f, 0.33f), Q0);
                mb.Lathe(ceramic, Vector3.zero, Q0, ModelKit.P(0.1f, 0, 0.13f, 0.06f, 0.17f, 0.15f, 0.18f, 0.2f, 0.165f, 0.2f, 0.12f, 0.12f, 0.05f, 0.07f, 0, 0.07f), 28);
                mb.Lathe(water, new Vector3(0, 0.1f, 0), Q0, ModelKit.P(0.085f, 0, 0, 0.001f), 16, false, false);
                // seat + raised lid
                mb.Lathe(PropKit.WhitePlastic, new Vector3(0, 0.2f, 0), Q0, ModelKit.P(0.18f, 0, 0.185f, 0.012f, 0.17f, 0.022f, 0.125f, 0.022f, 0.115f, 0.01f, 0.12f, 0), 28);
                mb.ResetXf();
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0.6f, 0.07f), new Vector3(0.36f, 0.42f, 0.025f), 0.08f, Quaternion.Euler(-8, 0, 0), 3);
                // flush plate on the wall
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 1.05f, 0.006f), new Vector3(0.24f, 0.16f, 0.012f), 0.008f, Q0, 2);
                mb.RoundedBox(PropKit.Chrome, new Vector3(-0.05f, 1.05f, 0.014f), new Vector3(0.08f, 0.11f, 0.006f), 0.006f, Q0, 1);
                mb.RoundedBox(PropKit.Chrome, new Vector3(0.05f, 1.05f, 0.014f), new Vector3(0.08f, 0.11f, 0.006f), 0.006f, Q0, 1);
            }, false);
            ModelKit.Box(wc.gameObject, new Vector3(0, 0.25f, 0.27f), new Vector3(0.4f, 0.5f, 0.54f));
            wc.gameObject.AddComponent<ExamineInteractable>().Configure("toilet", "Look at", "Clean enough. Sandra's doing. Someone has scratched a small house with an open door into the tiles above the flush plate.");

            // basin + tap + mirror on the west wall
            var basin = new GameObject("Basin").transform; basin.SetParent(shop, false); basin.localPosition = new Vector3(1.745f, FloorY + 0.82f, -17.15f); basin.localEulerAngles = new Vector3(0, 90, 0);
            ModelKit.Make("BasinModel", basin, Vector3.zero, Q0, mb =>
            {
                mb.Push(new Vector3(0, -0.14f, 0.2f), Q0);
                mb.Lathe(ceramic, Vector3.zero, Q0, ModelKit.P(0.06f, 0, 0.16f, 0.05f, 0.2f, 0.12f, 0.2f, 0.14f, 0.18f, 0.14f, 0.16f, 0.08f, 0.05f, 0.045f, 0, 0.045f), 28);
                mb.Lathe(PropKit.Chrome, new Vector3(0, 0.046f, 0), Q0, ModelKit.P(0.018f, 0, 0.018f, 0.002f, 0, 0.002f), 12, false);
                mb.ResetXf();
                mb.Lathe(PropKit.Chrome, new Vector3(0, 0.0f, 0.04f), Q0, ModelKit.P(0.025f, 0, 0.022f, 0.02f, 0.016f, 0.18f, 0.0f, 0.19f), 14);
                mb.Tube(PropKit.Chrome, MeshBuilder.Curve(new[] { new Vector3(0, 0.15f, 0.04f), new Vector3(0, 0.17f, 0.12f), new Vector3(0, 0.12f, 0.17f) }, 6), 0.01f, 10);
                mb.Box(PropKit.Chrome, new Vector3(0, 0.2f, 0.02f), new Vector3(0.012f, 0.012f, 0.1f), 0f);       // mixer lever
                mb.Tube(PropKit.Chrome, new List<Vector3> { new Vector3(0, -0.15f, 0.12f), new Vector3(0, -0.4f, 0.12f), new Vector3(0, -0.45f, 0.0f) }, 0.016f, 10);   // trap
            }, false);
            ModelKit.Box(basin.gameObject, new Vector3(0, -0.05f, 0.2f), new Vector3(0.42f, 0.2f, 0.4f));
            var mirrorMat = ModelKit.Metal("MirrorGlass", new Color(0.82f, 0.85f, 0.86f), 0.97f, 1f, 0.02f);
            C("Mirror", new Vector3(1.75f, FloorY + 1.45f, -17.15f), new Vector3(0.008f, 0.6f, 0.45f), mirrorMat, false);
            C("MirrorFrame", new Vector3(1.746f, FloorY + 1.45f, -17.15f), new Vector3(0.006f, 0.63f, 0.48f), PropKit.Chrome, false);
            // soap, towel dispenser, paper holder, bin
            ModelKit.Make("TowelDispenser", shop, new Vector3(1.745f, FloorY + 1.25f, -16.5f), Quaternion.Euler(0, 90, 0), mb =>
            {
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0.06f), new Vector3(0.28f, 0.36f, 0.12f), 0.02f, Q0, 2);
                mb.Box(MakeTransparent(Mat("DispenserWindow", new Color(0.3f, 0.35f, 0.4f), 0.05f, 0.9f), 0.5f), new Vector3(0, 0.08f, 0.121f), new Vector3(0.12f, 0.05f, 0.002f), 0f);
                mb.Box(PropKit.Paper, new Vector3(0, -0.17f, 0.08f), new Vector3(0.2f, 0.03f, 0.004f), 0f);
            }, false);
            ModelKit.Make("SoapDispenser", shop, new Vector3(1.745f, FloorY + 1.1f, -16.85f), Quaternion.Euler(0, 90, 0), mb =>
            {
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0.04f), new Vector3(0.1f, 0.18f, 0.08f), 0.015f, Q0, 2);
                mb.Box(PropKit.Chrome, new Vector3(0, -0.06f, 0.082f), new Vector3(0.05f, 0.03f, 0.008f), 0f);
            }, false);
            ModelKit.Make("PaperHolder", shop, new Vector3(3.6f, FloorY + 0.7f, -17.55f), Quaternion.Euler(0, -90, 0), mb =>
            {
                mb.Box(PropKit.Chrome, new Vector3(0, 0, 0.01f), new Vector3(0.14f, 0.05f, 0.02f), 0f);
                mb.Tube(PropKit.Chrome, new List<Vector3> { new Vector3(-0.06f, 0, 0.02f), new Vector3(-0.06f, 0, 0.08f), new Vector3(0.07f, 0, 0.08f) }, 0.005f, 8, true);
                mb.Lathe(PropKit.Paper, new Vector3(0.0f, 0, 0.08f), Quaternion.Euler(0, 0, 90), ModelKit.P(0.055f, -0.05f, 0.055f, 0.05f), 18);
            }, false);
            ModelKit.Make("WCBin", shop, new Vector3(2.0f, FloorY, -17.75f), Q0, mb =>
                mb.Lathe(PropKit.Chrome, Vector3.zero, Q0, ModelKit.P(0.1f, 0, 0.11f, 0.28f, 0.105f, 0.28f, 0.095f, 0.01f, 0, 0.01f), 18), false);
        }

        // ------------------------------------------------------------------ stockroom cleaning corner

        private static void BuildCleaningCorner()
        {
            // corner just inside the back stockroom door (clear of the open leaf, which lies along x 1.0..1.16): mop bucket + mop (carryable), broom, chemicals shelf
            var yellow = Mat("BucketYellow", new Color(0.9f, 0.75f, 0.1f), 0.3f, 0.4f, 0.3f);
            var bucket = new GameObject("MopBucket").transform; bucket.SetParent(shop, false); bucket.localPosition = new Vector3(1.27f, FloorY, -16.98f);
            ModelKit.Make("MopBucketModel", bucket, Vector3.zero, Q0, mb =>
            {
                var dirty = Mat("DirtyWater", new Color(0.25f, 0.24f, 0.18f), 0.1f, 0.9f);
                mb.RoundedBox(yellow, new Vector3(0, 0.2f, 0), new Vector3(0.44f, 0.3f, 0.34f), 0.05f, Q0, 3);
                mb.Box(dirty, new Vector3(0, 0.33f, 0.03f), new Vector3(0.38f, 0.004f, 0.22f), 0f);
                mb.RoundedBox(MDark, new Vector3(0, 0.42f, -0.1f), new Vector3(0.3f, 0.16f, 0.12f), 0.02f, Q0, 2);    // wringer
                mb.Tube(MDark, MeshBuilder.Curve(new[] { new Vector3(0.12f, 0.5f, -0.1f), new Vector3(0.12f, 0.8f, -0.12f), new Vector3(0.12f, 0.95f, -0.05f) }, 6), 0.012f, 8);
                mb.Tube(MSteel, MeshBuilder.Curve(new[] { new Vector3(-0.2f, 0.32f, 0), new Vector3(0, 0.45f, 0), new Vector3(0.2f, 0.32f, 0) }, 6), 0.005f, 6);
                foreach (var x in new[] { -0.17f, 0.17f }) foreach (var z in new[] { -0.13f, 0.13f })
                    mb.Lathe(MBlack, new Vector3(x + 0.012f, 0.025f, z), Quaternion.Euler(0, 0, 90), ModelKit.P(0.025f, 0, 0.025f, 0.024f), 12);
            }, false);
            ModelKit.Box(bucket.gameObject, new Vector3(0, 0.25f, 0), new Vector3(0.46f, 0.5f, 0.36f));

            var mop = new GameObject("Mop").transform; mop.SetParent(shop, false);
            mop.localPosition = new Vector3(1.48f, FloorY + 0.72f, -16.42f); mop.localEulerAngles = new Vector3(6f, 0, -6f);
            ModelKit.Make("MopModel", mop, Vector3.zero, Q0, mb =>
            {
                var handle = Mat("MopHandleBlue", new Color(0.2f, 0.35f, 0.7f), 0.2f, 0.4f);
                var strand = Mat("MopHead", new Color(0.75f, 0.72f, 0.65f), 0.5f, 0.05f, 0.6f);
                mb.Lathe(handle, new Vector3(0, -0.62f, 0), Q0, ModelKit.P(0.014f, 0, 0.014f, 1.32f, 0.01f, 1.34f), 10);
                mb.Lathe(MDark, new Vector3(0, -0.66f, 0), Q0, ModelKit.P(0.03f, 0, 0.025f, 0.06f, 0.015f, 0.08f), 12);
                var rnd = new System.Random(7);
                for (int i = 0; i < 26; i++)
                {
                    float a = i * 0.9f, r = 0.012f + (float)rnd.NextDouble() * 0.02f;
                    var top = new Vector3(Mathf.Cos(a) * r, -0.66f, Mathf.Sin(a) * r);
                    var bot = new Vector3(Mathf.Cos(a) * (r + 0.06f), -0.71f - (float)rnd.NextDouble() * 0.03f, Mathf.Sin(a) * (r + 0.06f));
                    mb.Tube(strand, MeshBuilder.Curve(new[] { top, (top + bot) / 2 + new Vector3(0, -0.01f, 0), bot }, 3), 0.007f, 5);
                }
            }, false, false);
            var mcol = mop.gameObject.AddComponent<BoxCollider>(); mcol.center = new Vector3(0, -0.05f, 0); mcol.size = new Vector3(0.14f, 1.4f, 0.14f);
            mop.gameObject.AddComponent<Rigidbody>().mass = 1.5f;
            var mc = mop.gameObject.AddComponent<Carryable>();
            Set(mc, "displayName", "mop"); Set(mc, "itemTag", "mop"); Set(mc, "holdOffset", new Vector3(0.35f, -0.55f, 0.6f));
            GameObjectUtility.SetStaticEditorFlags(mop.GetComponentInChildren<MeshRenderer>().gameObject, 0);

            ModelKit.Make("Broom", shop, new Vector3(0.72f, FloorY + 0.75f, -17.15f), Quaternion.Euler(4, 30, -5), mb =>
            {
                mb.Lathe(PropKit.Wood, new Vector3(0, -0.7f, 0), Q0, ModelKit.P(0.012f, 0, 0.012f, 1.4f), 8);
                mb.RoundedBox(Mat("BroomRed", new Color(0.7f, 0.15f, 0.1f), 0.2f, 0.3f), new Vector3(0, -0.7f, 0), new Vector3(0.3f, 0.04f, 0.06f), 0.01f, Q0, 1);
                mb.Box(MDark, new Vector3(0, -0.75f, 0), new Vector3(0.29f, 0.06f, 0.05f), 0f);
            }, false);

            // wall shelf with cleaning chemicals on the stockroom side of the WC wall (faces -x)
            ModelKit.Make("ChemShelf", shop, new Vector3(1.6f, FloorY + 1.62f, -16.3f), Quaternion.Euler(0, -90, 0), mb =>
            {
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0.12f), new Vector3(0.8f, 0.02f, 0.24f), 0.004f, Q0, 1);
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0.4f, 0.12f), new Vector3(0.8f, 0.02f, 0.24f), 0.004f, Q0, 1);
                var cols = new[] { new Color(0.2f, 0.5f, 0.9f), new Color(0.95f, 0.6f, 0.1f), new Color(0.3f, 0.75f, 0.3f), new Color(0.85f, 0.2f, 0.5f) };
                for (int i = 0; i < 6; i++)
                {
                    var m = ModelKit.Plastic("CleanerBottle" + (i % 4), cols[i % 4], 0.5f);
                    float x = -0.32f + i * 0.12f;
                    mb.Lathe(m, new Vector3(x, 0.01f, 0.12f), Q0, ModelKit.P(0.035f, 0, 0.037f, 0.02f, 0.037f, 0.2f, 0.02f, 0.23f, 0.012f, 0.26f), 12);
                    mb.Box(PropKit.WhitePlastic, new Vector3(x, 0.29f, 0.13f), new Vector3(0.02f, 0.05f, 0.05f), 0f);  // trigger head
                    mb.Box(PropKit.Paper, new Vector3(x, 0.11f, 0.157f), new Vector3(0.05f, 0.08f, 0.002f), 0f);
                }
                for (int i = 0; i < 3; i++) mb.RoundedBox(PropKit.Paper, new Vector3(-0.25f + i * 0.25f, 0.53f, 0.12f), new Vector3(0.2f, 0.24f, 0.2f), 0.03f, Q0, 2);   // toilet roll packs
            }, false);
            LocalText("CLEANING", new Vector3(1.6f, 2.5f, -16.3f), -90f, 0.05f, new Color(0.15f, 0.15f, 0.15f));
        }

        // ------------------------------------------------------------------ office

        private static void BuildOffice()
        {
            var deskTop = Mat("DeskBeechLaminate", new Color(0.7f, 0.58f, 0.42f), 0.2f, 0.35f, 0.2f);
            float dy = FloorY + 0.75f;   // desk surface
            PropKit.Table(shop, new Vector3(5.9f, FloorY, -17.6f), 0f, new Vector3(2.2f, 0.75f, 0.75f), deskTop);
            // drawer pedestal under the desk (left)
            ModelKit.Make("DeskPedestal", shop, new Vector3(5.1f, FloorY, -17.62f), Q0, mb =>
            {
                var grey = Mat("PedestalGrey", new Color(0.55f, 0.56f, 0.56f), 0.25f, 0.3f);
                mb.RoundedBox(grey, new Vector3(0, 0.32f, 0), new Vector3(0.42f, 0.6f, 0.6f), 0.008f, Q0, 1);
                for (int i = 0; i < 3; i++)
                {
                    mb.RoundedBox(grey, new Vector3(0, 0.1f + i * 0.19f + 0.06f, 0.303f), new Vector3(0.4f, 0.17f, 0.012f), 0.004f, Q0, 1);
                    mb.Box(MSteel, new Vector3(0, 0.1f + i * 0.19f + 0.12f, 0.312f), new Vector3(0.14f, 0.012f, 0.008f), 0f);
                }
                foreach (var x in new[] { -0.17f, 0.17f }) foreach (var z in new[] { -0.25f, 0.25f })
                    mb.Lathe(MBlack, new Vector3(x, 0, z), Q0, ModelKit.P(0.02f, 0, 0.02f, 0.02f), 8);
            }, true);

            // office chair, pulled out
            var fabric = Mat("ChairFabricCharcoal", new Color(0.16f, 0.17f, 0.19f), 0.5f, 0.1f, 0.3f);
            var chair = ModelKit.Make("OfficeChair", shop, new Vector3(6.05f, FloorY, -16.8f), Quaternion.Euler(0, 200f, 0), mb => OfficeChairMesh(mb, fabric), false, false);
            ModelKit.Box(chair, new Vector3(0, 0.45f, 0), new Vector3(0.55f, 0.9f, 0.55f));

            // CCTV monitor (live render texture) on the left of the desk
            var mon = new GameObject("CCTVMonitor").transform; mon.SetParent(shop, false); mon.localPosition = new Vector3(5.3f, dy, -17.72f);
            ModelKit.Make("CCTVMonitorModel", mon, Vector3.zero, Q0, mb =>
            {
                mb.Lathe(MBlack, Vector3.zero, Q0, ModelKit.P(0.13f, 0, 0.13f, 0.01f, 0.11f, 0.018f, 0.04f, 0.022f, 0, 0.022f), 24);
                mb.RoundedBox(MBlack, new Vector3(0, 0.1f, -0.03f), new Vector3(0.07f, 0.18f, 0.03f), 0.01f, Quaternion.Euler(-6, 0, 0), 2);
                mb.RoundedBox(MBlack, new Vector3(0, 0.38f, 0), new Vector3(0.62f, 0.46f, 0.08f), 0.014f, Q0, 2);
                mb.RoundedBox(MBlack, new Vector3(0, 0.38f, -0.07f), new Vector3(0.46f, 0.34f, 0.08f), 0.03f, Q0, 2);
                for (int i = 0; i < 5; i++) mb.Box(MDark, new Vector3(0.1f + i * 0.03f, 0.172f, 0.041f), new Vector3(0.018f, 0.008f, 0.002f), 0f);
                mb.Box(ModelKit.Plastic("LedGreen", new Color(0.2f, 0.9f, 0.3f), 0.6f), new Vector3(0.27f, 0.172f, 0.041f), new Vector3(0.006f, 0.006f, 0.002f), 0f);
            }, false);
            var mcol = mon.gameObject.AddComponent<BoxCollider>(); mcol.center = new Vector3(0, 0.38f, 0); mcol.size = new Vector3(0.62f, 0.5f, 0.12f);
            var screenMat = Mat("CCTVScreen", new Color(0.05f, 0.06f, 0.05f), 0.02f, 0.6f, 0f, new Color(0.9f, 1f, 0.9f));
            var screen = C("Screen", new Vector3(0, 0.38f, 0.042f), new Vector3(0.56f, 0.4f, 0.002f), screenMat, false, mon);
            screen.transform.localEulerAngles = new Vector3(0, 180f, 0); // cube face UVs: show the RT the right way round
            var overlay = LocalText("", new Vector3(0, 0.21f, 0.046f), 180f, 0.016f, new Color(1f, 1f, 1f), mon);
            var monitorGlow = PointLight("MonitorGlow", Vector3.zero, new Color(0.7f, 0.85f, 0.75f), 0.3f, 1.8f, mon, LightShadows.None);
            monitorGlow.transform.localPosition = new Vector3(0, 0.4f, 0.35f);
            var cams = new List<Object>();
            Camera MakeCam(string n, Vector3 pos, Vector3 lookAt)
            {
                var go = new GameObject(n);
                go.transform.SetParent(shop, false);
                go.transform.localPosition = pos;
                go.transform.rotation = Quaternion.LookRotation(shop.TransformPoint(lookAt) - shop.TransformPoint(pos));
                var c = go.AddComponent<Camera>();
                c.enabled = false; c.fieldOfView = 78f; c.nearClipPlane = 0.1f; c.farClipPlane = 70f;
                c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = new Color(0.02f, 0.02f, 0.025f);
                ModelKit.Make("CCTVCamHousing", go.transform, new Vector3(0, 0.02f, -0.05f), Q0, mb =>
                {
                    mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0), new Vector3(0.09f, 0.08f, 0.2f), 0.02f, Q0, 2);
                    mb.Lathe(MBlack, new Vector3(0, 0, 0.1f), Quaternion.Euler(90, 0, 0), ModelKit.P(0.028f, 0, 0.026f, 0.02f, 0.018f, 0.022f, 0, 0.022f), 14);
                    mb.Box(PropKit.WhitePlastic, new Vector3(0, 0.06f, 0.02f), new Vector3(0.09f, 0.008f, 0.26f), 0f);    // sun visor
                }, false, false);
                cams.Add(c);
                return c;
            }
            MakeCam("CCTV_Verkauf", new Vector3(7.5f, CeilY - 0.2f, -7.4f), new Vector3(-4f, 0.4f, -13f));
            MakeCam("CCTV_Kasse", new Vector3(-0.5f, CeilY - 0.2f, -13.7f), new Vector3(5.5f, 0.8f, -9.5f));
            MakeCam("CCTV_Zapfsaeulen", new Vector3(6.4f, 4.7f, -6.4f), new Vector3(-1f, 0f, 6f));
            MakeCam("CCTV_Lager", new Vector3(1.3f, CeilY - 0.2f, -15.9f), new Vector3(-6f, 0.3f, -17.5f));
            var sm = mon.gameObject.AddComponent<SecurityMonitor>();
            Set(sm, "cameras", cams.ToArray());
            Set(sm, "labels", new[] { "CAM 1  SALES FLOOR", "CAM 2  TILL", "CAM 3  PUMPS", "CAM 4  STOCKROOM" });
            Set(sm, "screen", screen.GetComponent<Renderer>());
            Set(sm, "overlay", overlay);
            mon.gameObject.AddComponent<ExamineInteractable>().Configure("CCTV monitor", "Watch",
                "Four cameras, six frames a second. Sales floor, till, pumps, stockroom. The timestamp runs a little behind the clock on the wall.");

            // back-office PC
            var shell = ModelKit.Plastic("MonitorShellBlack", new Color(0.06f, 0.06f, 0.065f), 0.45f);
            var pcMon = ModelKit.Make("OfficePCMonitor", shop, new Vector3(6.4f, dy, -17.75f), Q0, mb => PropModels.Monitor(mb, shell), false);
            var pcScreen = Mat("OfficePCScreen", new Color(0.05f, 0.08f, 0.14f), 0.02f, 0.5f, 0f, new Color(0.12f, 0.2f, 0.35f));
            C("PCScreen", new Vector3(0, 0.25f, 0.0148f), new Vector3(0.39f, 0.285f, 0.002f), pcScreen, false, pcMon.transform);
            var pcText = LocalText("RIGIBLICK BACKOFFICE\n\nShift report  ·  Stock  ·  Staff  ·  Archive\n\n> Night shift: not clocked in", new Vector3(0, 0.27f, 0.017f), 180f, 0.0075f, new Color(0.7f, 0.85f, 1f), pcMon.transform);
            var pcCol = pcMon.AddComponent<BoxCollider>(); pcCol.center = new Vector3(0, 0.25f, 0); pcCol.size = new Vector3(0.5f, 0.4f, 0.12f);
            var pc = pcMon.AddComponent<NightShift.Shift.OfficeComputer>();
            Set(pc, "screenText", pcText);
            var keysM = ModelKit.Plastic("KeycapGrey", new Color(0.2f, 0.2f, 0.21f), 0.3f);
            ModelKit.Make("OfficeKeyboard", shop, new Vector3(6.4f, dy, -17.42f), Q0, mb => PropModels.Keyboard(mb, shell, keysM), false);
            ModelKit.Make("OfficeMouse", shop, new Vector3(6.75f, dy, -17.42f), Quaternion.Euler(0, 8, 0), mb => PropModels.Mouse(mb, shell), false);
            ModelKit.Make("OfficeTower", shop, new Vector3(6.75f, FloorY, -17.62f), Quaternion.Euler(0, 0, 0), mb => PropModels.Tower(mb, shell), true);

            // desk phone
            ModelKit.Make("DeskPhone", shop, new Vector3(5.85f, dy, -17.72f), Quaternion.Euler(0, -10, 0), mb => DeskPhoneMesh(mb), false);

            // binders on a wall shelf over the desk
            ModelKit.Make("BinderShelf", shop, new Vector3(5.9f, FloorY + 1.55f, -17.87f), Q0, mb =>
            {
                mb.RoundedBox(PropKit.WhitePlastic, new Vector3(0, 0, 0), new Vector3(1.6f, 0.025f, 0.26f), 0.004f, Q0, 1);
                foreach (float x in new[] { -0.7f, 0.7f }) mb.Box(MSteel, new Vector3(x, -0.06f, -0.08f), new Vector3(0.02f, 0.12f, 0.1f), 0f);
                var rnd = new System.Random(448);
                var cols = new[] { new Color(0.15f, 0.25f, 0.55f), new Color(0.55f, 0.1f, 0.1f), new Color(0.15f, 0.4f, 0.2f), new Color(0.2f, 0.2f, 0.22f), new Color(0.75f, 0.6f, 0.1f) };
                float x0 = -0.75f;
                for (int i = 0; i < 12; i++)
                {
                    var m = ModelKit.Plastic("Binder" + (i % 5), cols[rnd.Next(cols.Length)], 0.3f);
                    float w = 0.075f;
                    float tilt = i == 11 ? 12f : 0f;
                    mb.RoundedBox(m, new Vector3(x0 + w / 2, 0.17f, 0), new Vector3(w - 0.004f, 0.31f, 0.24f), 0.006f, Quaternion.Euler(0, 0, tilt), 1);
                    mb.Box(PropKit.Paper, new Vector3(x0 + w / 2, 0.2f, 0.121f), new Vector3(0.05f, 0.12f, 0.002f), 0f);
                    mb.Lathe(MSteel, new Vector3(x0 + w / 2, 0.06f, 0.121f), Quaternion.Euler(90, 0, 0), ModelKit.P(0.012f, 0, 0.012f, 0.002f, 0, 0.002f), 10);
                    x0 += w + (i == 6 ? 0.18f : 0f);
                }
            }, false);

            // waste bin under the desk
            ModelKit.Make("OfficeBin", shop, new Vector3(5.55f, FloorY, -17.55f), Q0, mb =>
                mb.Lathe(MDark, Vector3.zero, Q0, ModelKit.P(0.11f, 0, 0.13f, 0.32f, 0.125f, 0.32f, 0.105f, 0.012f, 0, 0.012f), 20), false);
            ModelKit.Make("CrumpledPaper", shop, new Vector3(5.55f, FloorY + 0.03f, -17.55f), Q0, mb =>
            {
                for (int i = 0; i < 3; i++) PropModels.SoftBox(mb, PropKit.Paper, new Vector3(-0.03f + i * 0.03f, 0.04f * i, 0.01f * i), new Vector3(0.07f, 0.06f, 0.07f), Quaternion.Euler(i * 30, i * 50, 0));
            }, false);

            // lockers on the east wall (doors face -x)
            var lockerBody = Mat("LockerGrey", new Color(0.5f, 0.52f, 0.52f), 0.3f, 0.35f, 0.3f);
            var lockerDoor = Mat("LockerDoorBlue", new Color(0.22f, 0.33f, 0.48f), 0.25f, 0.4f, 0.25f);
            for (int i = 0; i < 3; i++)
                ModelKit.Make("Locker", shop, new Vector3(7.74f, FloorY, -15.97f - i * 0.47f), Quaternion.Euler(0, -90, 0), mb => LockerMesh(mb, lockerBody, lockerDoor), true);
            string[] names = { "S. BRUNNER", "M. RÜEGG", "" };
            for (int i = 0; i < 3; i++)
                LocalText(names[i], new Vector3(7.497f, FloorY + 1.58f, -15.97f - i * 0.47f), -90f, 0.012f, new Color(0.1f, 0.1f, 0.1f));
            var myLocker = new GameObject("MyLocker").transform; myLocker.SetParent(shop, false); myLocker.localPosition = new Vector3(7.5f, FloorY + 0.95f, -16.91f);
            var lbc = myLocker.gameObject.AddComponent<BoxCollider>(); lbc.size = new Vector3(0.06f, 1.8f, 0.44f);
            myLocker.gameObject.AddComponent<ExamineInteractable>().Configure("your locker", "Open",
                "Your locker. No name on it yet. A spare vest, a deodorant, a phone charger. Taped inside the door, a photo of the forecourt at night. You don't remember taking it.");

            // filing cabinet + mini fridge + microwave in the back-left corner
            ModelKit.Make("FilingCabinet", shop, new Vector3(4.05f, FloorY, -17.66f), Q0, mb => FilingCabinetMesh(mb), true);
            ModelKit.Make("MiniFridge", shop, new Vector3(4.56f, FloorY, -17.72f), Q0, mb => MiniFridgeMesh(mb), true);
            ModelKit.Make("Microwave", shop, new Vector3(4.56f, FloorY + 0.84f, -17.76f), Q0, mb => MicrowaveMesh(mb), true);

            // time clock + card rack on the corridor wall, inside the office (faces -z), right of the door
            var tc = new GameObject("TimeClock").transform; tc.SetParent(shop, false); tc.localPosition = new Vector3(5.55f, FloorY + 1.4f, -15.74f);
            ModelKit.Make("TimeClockModel", tc, Vector3.zero, Q0, mb =>
            {
                var beige = Mat("TimeClockBeige", new Color(0.8f, 0.76f, 0.66f), 0.3f, 0.3f);
                mb.RoundedBox(beige, new Vector3(0, 0, 0.0f), new Vector3(0.26f, 0.32f, 0.1f), 0.02f, Q0, 3);
                mb.RoundedBox(MDark, new Vector3(0, 0.07f, -0.05f), new Vector3(0.2f, 0.09f, 0.006f), 0.006f, Q0, 1);
                mb.RoundedBox(MBlack, new Vector3(0, -0.07f, -0.05f), new Vector3(0.14f, 0.025f, 0.008f), 0.004f, Q0, 1);
                mb.Box(MBlack, new Vector3(0, -0.07f, -0.054f), new Vector3(0.11f, 0.006f, 0.002f), 0f);
                mb.Lathe(ModelKit.Plastic("LedRed", new Color(0.9f, 0.15f, 0.1f), 0.6f), new Vector3(0.1f, -0.12f, -0.05f), Quaternion.Euler(-90, 0, 0), ModelKit.P(0.006f, 0, 0.005f, 0.004f, 0, 0.005f), 8);
                mb.Box(beige, new Vector3(0, 0.16f, 0.04f), new Vector3(0.18f, 0.03f, 0.04f), 0f);
            }, false);
            ModelKit.Box(tc.gameObject, Vector3.zero, new Vector3(0.28f, 0.34f, 0.12f));
            C("Display", new Vector3(0, 0.07f, -0.054f), new Vector3(0.18f, 0.075f, 0.002f), Mat("TimeClockLCD", new Color(0.3f, 0.35f, 0.25f), 0.02f, 0.4f, 0f, new Color(0.25f, 0.3f, 0.15f)), false, tc);
            var tcText = LocalText("", new Vector3(0, 0.07f, -0.056f), 0f, 0.022f, new Color(0.08f, 0.1f, 0.05f), tc);
            var tcc = tc.gameObject.AddComponent<TimeClock>();
            Set(tcc, "displayName", "time clock"); Set(tcc, "display", tcText);
            C("TimeClockSign", new Vector3(5.55f, FloorY + 1.75f, -15.69f), new Vector3(0.36f, 0.08f, 0.004f), Mat("SafetySignGreen", new Color(0.1f, 0.45f, 0.25f), 0.1f, 0.3f), false);
            LocalText("CLOCK IN / OUT", new Vector3(5.55f, FloorY + 1.75f, -15.693f), 0f, 0.028f, Color.white);
            ModelKit.Make("TimeCardRack", shop, new Vector3(6.05f, FloorY + 1.38f, -15.69f), Q0, mb =>
            {
                mb.RoundedBox(MSteel, new Vector3(0, 0, -0.012f), new Vector3(0.3f, 0.42f, 0.024f), 0.004f, Q0, 1);
                var stripe = new[] { new Color(0.2f, 0.4f, 0.8f), new Color(0.8f, 0.2f, 0.2f), new Color(0.2f, 0.6f, 0.3f) };
                for (int i = 0; i < 6; i++)
                {
                    float x = -0.09f + (i % 3) * 0.09f, y = 0.1f - (i / 3) * 0.2f;
                    mb.Box(PropKit.Paper, new Vector3(x, y + 0.03f, -0.028f), new Vector3(0.075f, 0.17f, 0.002f), 0f);
                    mb.Box(ModelKit.Plastic("CardStripe" + (i % 3), stripe[i % 3], 0.2f), new Vector3(x, y + 0.1f, -0.0295f), new Vector3(0.075f, 0.02f, 0.001f), 0f);
                    mb.Box(MSteel, new Vector3(x, y - 0.03f, -0.032f), new Vector3(0.085f, 0.06f, 0.004f), 0f);
                }
            }, false);

            // shift plan (story readable) next to the card rack
            C("ShiftPlan", new Vector3(6.7f, FloorY + 1.45f, -15.69f), new Vector3(0.42f, 0.6f, 0.004f), PropKit.Paper, false);
            LocalText("ROTA DEC.\nDay: Sandra\nNight: YOU\nNight: YOU\nNight: YOU", new Vector3(6.7f, FloorY + 1.45f, -15.693f), 0f, 0.03f, new Color(0.1f, 0.1f, 0.15f));

            // west wall: cork noticeboard (cleaning plan, emergency numbers) + wall calendar (face +x)
            var cork = Mat("Cork", new Color(0.62f, 0.45f, 0.28f), 0.6f, 0.05f, 0.3f);
            NoticeBoard("OfficeBoard", new Vector3(3.745f, FloorY + 1.45f, -16.95f), -90f, new Vector2(1.0f, 0.7f), cork, 3);
            C("EmergencyNumbers", new Vector3(3.776f, FloorY + 1.3f, -17.22f), new Vector3(0.003f, 0.3f, 0.21f), PropKit.Paper, false);
            LocalText("EMERGENCY\nPolice 117\nFire 118\nAmbulance 144\nMarco 079 ...", new Vector3(3.779f, FloorY + 1.3f, -17.22f), -90f, 0.02f, new Color(0.15f, 0.1f, 0.1f));
            ModelKit.Make("WallCalendar", shop, new Vector3(3.74f, FloorY + 1.55f, -16.15f), Quaternion.Euler(0, -90, 0), mb =>
            {
                mb.Box(PropKit.Paper, new Vector3(0, 0, -0.002f), new Vector3(0.3f, 0.45f, 0.003f), 0f);
                mb.Box(Mat("CalendarPhoto", new Color(0.35f, 0.5f, 0.6f), 0.1f, 0.2f), new Vector3(0, 0.12f, -0.0045f), new Vector3(0.28f, 0.18f, 0.001f), 0f);
                mb.Box(Mat("CalendarRed", new Color(0.75f, 0.1f, 0.1f), 0.1f, 0.2f), new Vector3(0, 0.0f, -0.0045f), new Vector3(0.28f, 0.03f, 0.001f), 0f);
                for (int r = 0; r < 5; r++) for (int c = 0; c < 7; c++)
                    mb.Box(MDark, new Vector3(-0.12f + c * 0.04f, -0.04f - r * 0.035f, -0.0045f), new Vector3(0.012f, 0.008f, 0.0005f), 0f);
                mb.Lathe(MSteel, new Vector3(0, 0.23f, -0.004f), Quaternion.Euler(-90, 0, 0), ModelKit.P(0.006f, 0, 0.006f, 0.004f, 0, 0.004f), 8);
            }, false);
            LocalText("DECEMBER", new Vector3(3.747f, FloorY + 1.55f, -16.15f), -90f, 0.012f, Color.white);

            // wall clock over the door
            ModelKit.Make("OfficeWallClock", shop, new Vector3(4.5f, FloorY + 2.45f, -15.69f), Quaternion.Euler(0, 180, 0), mb => WallClockMesh(mb), false);

            // desk clutter + handover note
            PropKit.Mug(shop, new Vector3(6.95f, dy, -17.35f));
            C("PaperStack", new Vector3(4.98f, dy + 0.015f, -17.45f), new Vector3(0.22f, 0.03f, 0.3f), PropKit.Paper, false);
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

        // ------------------------------------------------------------------ office models

        private static void OfficeChairMesh(MeshBuilder mb, Material fabric)
        {
            var chromeM = PropKit.Chrome;
            for (int i = 0; i < 5; i++)
            {
                float a = i * Mathf.PI * 2 / 5 + 0.3f;
                var tip = new Vector3(Mathf.Cos(a) * 0.3f, 0.07f, Mathf.Sin(a) * 0.3f);
                mb.Tube(MBlack, new List<Vector3> { new Vector3(0, 0.1f, 0), new Vector3(tip.x * 0.5f, 0.09f, tip.z * 0.5f), tip }, 0.018f, 8);
                var side = new Vector3(-Mathf.Sin(a), 0, Mathf.Cos(a)) * 0.013f;
                mb.Lathe(MBlack, tip + new Vector3(0, -0.04f, 0) + side, Quaternion.LookRotation(Vector3.up, Vector3.forward) * Quaternion.Euler(0, 0, 0), ModelKit.P(0.025f, 0, 0.025f, 0.012f), 12);
                mb.Lathe(MBlack, tip + new Vector3(0, -0.04f, 0) - side, Quaternion.LookRotation(Vector3.up, Vector3.forward), ModelKit.P(0.025f, 0, 0.025f, 0.012f), 12);
            }
            mb.Lathe(MBlack, new Vector3(0, 0.07f, 0), Q0, ModelKit.P(0.05f, 0, 0.045f, 0.05f, 0.035f, 0.2f, 0.03f, 0.21f), 14);
            mb.Lathe(chromeM, new Vector3(0, 0.27f, 0), Q0, ModelKit.P(0.02f, 0, 0.02f, 0.15f), 12, false, false);
            mb.RoundedBox(MBlack, new Vector3(0, 0.43f, 0), new Vector3(0.24f, 0.05f, 0.22f), 0.01f, Q0, 1);
            mb.Box(MBlack, new Vector3(0.14f, 0.41f, 0.05f), new Vector3(0.12f, 0.012f, 0.02f), 0f);   // lever
            mb.RoundedBox(fabric, new Vector3(0, 0.5f, 0.02f), new Vector3(0.48f, 0.08f, 0.47f), 0.035f, Q0, 3);
            mb.Tube(MBlack, MeshBuilder.Curve(new[] { new Vector3(0, 0.44f, -0.1f), new Vector3(0, 0.46f, -0.25f), new Vector3(0, 0.62f, -0.27f) }, 5), 0.022f, 8);
            mb.RoundedBox(fabric, new Vector3(0, 0.86f, -0.27f), new Vector3(0.45f, 0.52f, 0.07f), 0.03f, Quaternion.Euler(-8, 0, 0), 3);
            mb.RoundedBox(MBlack, new Vector3(0, 0.86f, -0.31f), new Vector3(0.4f, 0.46f, 0.02f), 0.02f, Quaternion.Euler(-8, 0, 0), 2);
            foreach (float s in new[] { -1f, 1f })
            {
                mb.Tube(MBlack, MeshBuilder.Curve(new[] { new Vector3(s * 0.12f, 0.45f, -0.02f), new Vector3(s * 0.25f, 0.5f, -0.02f), new Vector3(s * 0.26f, 0.66f, 0.0f) }, 5), 0.014f, 8);
                mb.RoundedBox(MBlack, new Vector3(s * 0.26f, 0.68f, 0.02f), new Vector3(0.07f, 0.03f, 0.25f), 0.012f, Q0, 2);
            }
        }

        private static void LockerMesh(MeshBuilder mb, Material body, Material door)
        {
            const float w = 0.45f, h = 1.85f, d = 0.45f;
            mb.RoundedBox(body, new Vector3(0, h / 2, 0), new Vector3(w, h, d), 0.006f, Q0, 1);
            mb.Box(MDark, new Vector3(0, 0.04f, d / 2 - 0.03f), new Vector3(w - 0.02f, 0.08f, 0.02f), 0f);   // plinth
            mb.RoundedBox(door, new Vector3(0, h / 2 + 0.07f, d / 2 + 0.006f), new Vector3(w - 0.03f, h - 0.1f, 0.012f), 0.005f, Q0, 1);
            for (int i = 0; i < 6; i++)
            {
                mb.Box(MBlack, new Vector3(0, h - 0.08f - i * 0.025f, d / 2 + 0.0125f), new Vector3(w * 0.5f, 0.008f, 0.0015f), 0f);
                mb.Box(MBlack, new Vector3(0, 0.3f - i * 0.025f, d / 2 + 0.0125f), new Vector3(w * 0.5f, 0.008f, 0.0015f), 0f);
            }
            mb.RoundedBox(MSteel, new Vector3(w / 2 - 0.06f, h * 0.55f, d / 2 + 0.022f), new Vector3(0.025f, 0.13f, 0.02f), 0.006f, Q0, 1);
            mb.Lathe(MSteel, new Vector3(w / 2 - 0.06f, h * 0.55f - 0.1f, d / 2 + 0.012f), Quaternion.Euler(90, 0, 0), ModelKit.P(0.012f, 0, 0.012f, 0.006f, 0, 0.006f), 10);
            mb.Box(MSteel, new Vector3(0, h - 0.27f, d / 2 + 0.013f), new Vector3(0.14f, 0.045f, 0.002f), 0f);
            mb.Box(PropKit.Paper, new Vector3(0, h - 0.27f, d / 2 + 0.0145f), new Vector3(0.12f, 0.032f, 0.001f), 0f);
        }

        private static void FilingCabinetMesh(MeshBuilder mb)
        {
            var grey = Mat("FilingGrey", new Color(0.6f, 0.61f, 0.6f), 0.3f, 0.35f, 0.2f);
            mb.RoundedBox(grey, new Vector3(0, 0.51f, 0), new Vector3(0.47f, 1.02f, 0.62f), 0.008f, Q0, 1);
            for (int i = 0; i < 4; i++)
            {
                float y = 0.13f + i * 0.245f;
                mb.RoundedBox(grey, new Vector3(0, y, 0.313f), new Vector3(0.44f, 0.225f, 0.012f), 0.005f, Q0, 1);
                mb.RoundedBox(MSteel, new Vector3(0, y + 0.04f, 0.325f), new Vector3(0.16f, 0.02f, 0.016f), 0.006f, Q0, 1);
                mb.Box(MSteel, new Vector3(0, y + 0.075f, 0.32f), new Vector3(0.09f, 0.035f, 0.002f), 0f);
                mb.Box(PropKit.Paper, new Vector3(0, y + 0.075f, 0.3215f), new Vector3(0.08f, 0.026f, 0.001f), 0f);
            }
        }

        private static void MiniFridgeMesh(MeshBuilder mb)
        {
            var white = ModelKit.Plastic("FridgeWhite", new Color(0.88f, 0.88f, 0.86f), 0.45f);
            mb.RoundedBox(white, new Vector3(0, 0.42f, 0), new Vector3(0.48f, 0.84f, 0.5f), 0.025f, Q0, 2);
            mb.RoundedBox(white, new Vector3(0, 0.43f, 0.256f), new Vector3(0.46f, 0.8f, 0.016f), 0.012f, Q0, 2);
            mb.Box(MDark, new Vector3(0, 0.43f, 0.249f), new Vector3(0.465f, 0.81f, 0.002f), 0f);
            mb.RoundedBox(MDark, new Vector3(-0.19f, 0.58f, 0.27f), new Vector3(0.025f, 0.22f, 0.02f), 0.008f, Q0, 1);
            mb.Box(MBlack, new Vector3(0, 0.02f, 0.2f), new Vector3(0.44f, 0.04f, 0.1f), 0f);
        }

        private static void MicrowaveMesh(MeshBuilder mb)
        {
            var body = ModelKit.Plastic("MicrowaveSilver", new Color(0.55f, 0.56f, 0.57f), 0.5f);
            var glass = MakeTransparent(Mat("MicrowaveGlass", new Color(0.05f, 0.05f, 0.06f), 0.02f, 0.9f), 0.85f);
            mb.RoundedBox(body, new Vector3(0, 0.135f, 0), new Vector3(0.46f, 0.27f, 0.34f), 0.015f, Q0, 2);
            mb.RoundedBox(MBlack, new Vector3(-0.05f, 0.135f, 0.171f), new Vector3(0.33f, 0.23f, 0.006f), 0.01f, Q0, 1);
            mb.Box(glass, new Vector3(-0.05f, 0.135f, 0.175f), new Vector3(0.26f, 0.16f, 0.002f), 0f);
            mb.RoundedBox(MDark, new Vector3(0.17f, 0.135f, 0.171f), new Vector3(0.1f, 0.23f, 0.006f), 0.006f, Q0, 1);
            mb.Box(Mat("MicrowaveLCD", new Color(0.1f, 0.3f, 0.2f), 0.02f, 0.4f, 0f, new Color(0.1f, 0.5f, 0.3f)), new Vector3(0.17f, 0.21f, 0.175f), new Vector3(0.07f, 0.025f, 0.002f), 0f);
            for (int i = 0; i < 2; i++) mb.Lathe(MSteel, new Vector3(0.17f, 0.14f - i * 0.07f, 0.174f), Quaternion.Euler(90, 0, 0), ModelKit.P(0.02f, 0, 0.02f, 0.012f, 0.016f, 0.016f, 0, 0.016f), 14);
            mb.Box(MSteel, new Vector3(0.105f, 0.135f, 0.18f), new Vector3(0.015f, 0.19f, 0.012f), 0f);
        }

        private static void DeskPhoneMesh(MeshBuilder mb)
        {
            var phone = ModelKit.Plastic("PhoneDarkGrey", new Color(0.12f, 0.12f, 0.13f), 0.4f);
            mb.RoundedBox(phone, new Vector3(0, 0.03f, 0), new Vector3(0.2f, 0.05f, 0.22f), 0.012f, Quaternion.Euler(10, 0, 0), 2);
            mb.RoundedBox(phone, new Vector3(-0.055f, 0.07f, -0.01f), new Vector3(0.055f, 0.03f, 0.21f), 0.014f, Quaternion.Euler(10, 0, 0), 2);   // handset
            mb.Lathe(phone, new Vector3(-0.055f, 0.08f, 0.085f), Q0, ModelKit.P(0.024f, 0, 0.022f, 0.02f, 0, 0.022f), 12);
            mb.Lathe(phone, new Vector3(-0.055f, 0.06f, -0.1f), Q0, ModelKit.P(0.024f, 0, 0.022f, 0.02f, 0, 0.022f), 12);
            mb.Box(Mat("PhoneLCD", new Color(0.4f, 0.5f, 0.35f), 0.05f, 0.4f, 0f, new Color(0.1f, 0.15f, 0.08f)), new Vector3(0.045f, 0.063f, -0.07f), new Vector3(0.08f, 0.004f, 0.035f), 10f);
            for (int r = 0; r < 4; r++) for (int c = 0; c < 3; c++)
                mb.RoundedBox(MDark, new Vector3(0.02f + c * 0.025f, 0.058f + r * 0.0045f, -0.025f + r * 0.025f), new Vector3(0.018f, 0.006f, 0.016f), 0.003f, Quaternion.Euler(10, 0, 0), 1);
            mb.Tube(MBlack, MeshBuilder.Curve(new[] { new Vector3(-0.09f, 0.03f, 0.05f), new Vector3(-0.13f, 0.01f, 0.08f), new Vector3(-0.1f, 0.01f, 0.13f), new Vector3(-0.07f, 0.04f, 0.1f) }, 6), 0.004f, 6);
        }

        private static void WallClockMesh(MeshBuilder mb)
        {
            // faces local +z
            var rot = Quaternion.Euler(90, 0, 0);
            mb.Lathe(MBlack, Vector3.zero, rot, ModelKit.P(0.15f, 0, 0.16f, 0.008f, 0.16f, 0.035f, 0.148f, 0.04f, 0.145f, 0.02f), 32);
            mb.Lathe(PropKit.WhitePlastic, new Vector3(0, 0, 0.02f), rot, ModelKit.P(0.146f, 0, 0, 0.001f), 32, false);
            for (int i = 0; i < 12; i++)
            {
                float a = i * Mathf.PI / 6;
                var p = new Vector3(Mathf.Sin(a) * 0.125f, Mathf.Cos(a) * 0.125f, 0.022f);
                mb.Push(p, Quaternion.Euler(0, 0, -i * 30f));
                mb.Box(MBlack, Vector3.zero, new Vector3(i % 3 == 0 ? 0.008f : 0.004f, 0.025f, 0.001f), 0f);
                mb.ResetXf();
            }
            mb.Push(new Vector3(0, 0, 0.024f), Quaternion.Euler(0, 0, -305f)); mb.Box(MBlack, new Vector3(0, 0.04f, 0), new Vector3(0.008f, 0.09f, 0.002f), 0f); mb.ResetXf();
            mb.Push(new Vector3(0, 0, 0.026f), Quaternion.Euler(0, 0, -60f)); mb.Box(MBlack, new Vector3(0, 0.055f, 0), new Vector3(0.005f, 0.12f, 0.002f), 0f); mb.ResetXf();
            mb.Push(new Vector3(0, 0, 0.028f), Quaternion.Euler(0, 0, -200f)); mb.Box(Mat("ClockRed", new Color(0.8f, 0.1f, 0.1f), 0.1f, 0.4f), new Vector3(0, 0.05f, 0), new Vector3(0.002f, 0.13f, 0.001f), 0f); mb.ResetXf();
            mb.Lathe(MBlack, new Vector3(0, 0, 0.022f), rot, ModelKit.P(0.008f, 0, 0.008f, 0.008f, 0, 0.008f), 10);
            mb.Lathe(MakeTransparent(Mat("ClockGlass", new Color(0.8f, 0.85f, 0.85f), 0.02f, 0.95f), 0.12f), new Vector3(0, 0, 0.03f), rot, ModelKit.P(0.148f, 0, 0, 0.004f), 32, false);
        }
    }
}
