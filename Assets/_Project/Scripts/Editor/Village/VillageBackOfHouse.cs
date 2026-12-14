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

        // corridor, WC, cleaning corner, office: VillageBackOfHouseEnv.cs (Blender environment library)
    }
}
