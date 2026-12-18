using System.Collections.Generic;
using NightShift.Apartment;
using NightShift.Interaction;
using NightShift.Shift;
using UnityEditor;
using NightShift.World;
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
            => C(name, new Vector3((x0 + x1) / 2, (FloorY + 2.15f + CeilY) / 2, z), new Vector3(x1 - x0, CeilY - FloorY - 2.15f, t), m);

        // rough openings: the steel door frames (door_steel_fire*) sit 4.5 cm into the wall around the 2.10 m leaf opening; the head reaches 2.15 m above the floor
        private const float J = 0.045f;

        // ------------------------------------------------------------------ shell, doors, floors, lights

        private static void BuildBackOfHouse()
        {
            var wall = WallIntMat;
            WallX("Partition_A", -8f, -6.3f - J, PZ, 0.15f, wall);
            WallX("Partition_B", -5.3f + J, 6.4f - J, PZ, 0.15f, wall);
            WallX("Partition_C", 7.4f + J, 8f, PZ, 0.15f, wall);
            LintelX("Lintel_Storage", -6.3f - J, -5.3f + J, PZ, 0.15f, wall);
            LintelX("Lintel_Staff", 6.4f - J, 7.4f + J, PZ, 0.15f, wall);

            WallX("CorridorWall_1", -0.5f, 0.1f - J, CZ, WallT, wall);
            WallX("CorridorWall_2", 1.0f + J, 2.0f - J, CZ, WallT, wall);
            WallX("CorridorWall_3", 2.8f + J, 4.0f - J, CZ, WallT, wall);
            WallX("CorridorWall_4", 5.0f + J, 7.99f, CZ, WallT, wall);
            LintelX("Lintel_StoreBack", 0.1f - J, 1.0f + J, CZ, WallT, wall);
            LintelX("Lintel_WC", 2.0f - J, 2.8f + J, CZ, WallT, wall);
            LintelX("Lintel_Office", 4.0f - J, 5.0f + J, CZ, WallT, wall);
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
            // Blender fixtures; the glowing renderers keep the names the horror rig dims in a power cut
            CeilingFixture("ceiling_light_tube", new Vector3(3.6f, CeilY, -14.85f), "CorridorTube");
            var cl = PointLight("CorridorLight", Vector3.zero, new Color(0.93f, 1f, 0.95f), 0.75f, 6.5f, shop, LightShadows.None);
            cl.transform.localPosition = new Vector3(3.6f, CeilY - 0.3f, -14.85f);
            CeilingFixture("ceiling_light_office", new Vector3(5.85f, CeilY, -16.85f), "OfficeTube");
            var ol = PointLight("OfficeLight", Vector3.zero, new Color(0.95f, 1f, 0.96f), 1.0f, 6f, shop, LightShadows.Soft);
            ol.transform.localPosition = new Vector3(5.85f, CeilY - 0.35f, -16.85f);
            CeilingFixture("wc_ceiling_lamp", new Vector3(2.675f, CeilY, -16.85f), "WCLamp");
            var wl = PointLight("WCLight", Vector3.zero, new Color(1f, 0.92f, 0.8f), 0.6f, 3.5f, shop, LightShadows.None);
            wl.transform.localPosition = new Vector3(2.675f, CeilY - 0.3f, -16.85f);

            BuildCounterGate();
            BuildCorridor();
            BuildWC();
            BuildCleaningCorner();
        }

        /// <summary>
        /// Door in a wall running along x, from the Blender steel door set (frame + leaf). hinge = hinge-side jamb, the leaf
        /// covers w towards +x (towards -x when hingeRight); openAngle as for a pivot at the hinge (negative swings to +z).
        /// The asset leaf swings to its front, so the asset faces the side the door opens to and is mirrored for the other hand.
        /// The sign plate goes on the +z face of the closed leaf.
        /// </summary>
        private static Door DetailedDoor(string name, Vector3 hinge, float w, float openAngle, Material leaf, Material frame, string label, string sign, float wallT, bool hingeRight = false)
        {
            string id = w > 0.95f ? "door_steel_fire" : w > 0.85f ? "door_steel_fire_090" : "door_steel_fire_080";
            bool opensToPlusZ = hingeRight ? openAngle > 0 : openAngle < 0;
            bool yaw0 = opensToPlusZ;                       // asset front (+Z) faces where the leaf swings
            bool mirror = yaw0 != hingeRight;               // yaw 0 has the hinge on +x, yaw 180 on -x
            var set = EnvAssets.Place(id, shop, new Vector3(hinge.x + (hingeRight ? -w / 2 : w / 2), FloorY, hinge.z), yaw0 ? 0f : 180f);
            if (mirror) set.transform.localScale = new Vector3(-1f, 1f, 1f);
            Transform leafT = null;
            foreach (var part in set.GetComponentsInChildren<EnvPart>(true))
                if (part.partName == "leaf") { leafT = part.transform; Object.DestroyImmediate(part); break; }
            var pivot = new GameObject(name).transform;
            pivot.SetParent(shop, false);
            pivot.position = leafT != null ? leafT.position : shop.TransformPoint(new Vector3(hinge.x, FloorY, hinge.z));
            if (leafT != null)
            {
                leafT.SetParent(pivot, true);
                EnsureLeafCollider(leafT);
                foreach (var r in leafT.GetComponentsInChildren<Renderer>(true)) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
                if (!string.IsNullOrEmpty(sign))
                {
                    var bb = LocalMeshBounds(leafT, pivot);
                    float h = sign.Contains("\n") ? 0.13f : 0.09f;
                    C("SignPlate", new Vector3(bb.center.x, 1.40f, bb.max.z + 0.0015f), new Vector3(0.36f, h, 0.003f), PropKit.WhitePlastic, false, pivot);
                    LocalText(sign, new Vector3(bb.center.x, 1.40f, bb.max.z + 0.0035f), 180f, 0.03f, new Color(0.12f, 0.12f, 0.12f), pivot);
                }
            }
            foreach (var r in pivot.GetComponentsInChildren<Renderer>()) GameObjectUtility.SetStaticEditorFlags(r.gameObject, 0);
            var d = pivot.gameObject.AddComponent<Door>();
            Set(d, "displayName", label); Set(d, "lockable", false); Set(d, "locked", false);
            Set(d, "openAngle", openAngle); Set(d, "creak", false);
            return d;
        }

        /// <summary>Bounds of the LOD0 meshes under root, in the space of `space`.</summary>
        internal static Bounds LocalMeshBounds(Transform root, Transform space)
        {
            bool any = false; var b = new Bounds();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || mf.name.EndsWith("_LOD1")) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1));
                    var p = space.InverseTransformPoint(mf.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(p, Vector3.zero); any = true; } else b.Encapsulate(p);
                }
            }
            return b;
        }

        /// <summary>A moving leaf needs its own collider (the asset's colliders belong to the fixed frame).</summary>
        internal static void EnsureLeafCollider(Transform leaf)
        {
            if (leaf.GetComponentInChildren<Collider>(true) != null) return;
            var b = LocalMeshBounds(leaf, leaf);
            var bc = leaf.gameObject.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = b.size;
        }

        /// <summary>Ceiling light from the library, top at y; its renderers get glowName (the horror rig finds them by name).</summary>
        internal static GameObject CeilingFixture(string id, Vector3 pos, string glowName)
        {
            var go = EnvAssets.Place(id, shop, pos, 0f);
            if (go == null) return null;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.gameObject.name = glowName;
            if (go.GetComponent<Renderer>() == null) go.name = glowName + "_Fixture";
            return go;
        }
        // ------------------------------------------------------------------ till-area gate

        private static void BuildCounterGate()
        {
            var root = new GameObject("StaffGate").transform;
            root.SetParent(shop, false);
            root.localPosition = new Vector3(3.35f, FloorY, -13.3f);
            Transform Leaf(string n, Vector3 hingeLocal, float yaw, float textYaw, float textZ)
            {
                var p = new GameObject(n).transform; p.SetParent(root, false);
                p.localPosition = hingeLocal; p.localEulerAngles = new Vector3(0, yaw, 0);
                EnvAssets.Place("staff_gate_leaf", p, Vector3.zero, 0f, false);   // Blender leaf: post, panel, top rail, STAFF ONLY both sides
                // the saloon leaves swing as you pass and must not shove the player: no colliders (as before)
                foreach (var col in p.GetComponentsInChildren<Collider>(true)) Object.DestroyImmediate(col);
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
