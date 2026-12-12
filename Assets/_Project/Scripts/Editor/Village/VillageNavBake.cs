using System.Collections.Generic;
using System.Linq;
using NightShift.Interaction;
using NightShift.Shift;
using NightShift.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// The navigation mesh people walk on. Baked last, from the finished colliders of the generated village, so walls,
    /// shelves, counters, pumps, parked cars, hedges and tree trunks are holes in it by construction. Doors are left
    /// out of the bake (they open); a locked one cuts itself out at runtime.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const string NavDir = "Assets/_Project/Art/Models/Village/Nav";

        /// <summary>
        /// Opens the saved village and bakes the navigation mesh from it. Done on the reloaded scene on purpose: colliders
        /// made in the same editor frame as their meshes (the houses) are not all visible to the collector yet.
        /// </summary>
        [MenuItem("Night Shift/Rebake Village NavMesh")]
        public static void RebakeNavMesh()
        {
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath);
            var rootGo = GameObject.Find("Merlischachen");
            if (rootGo == null) { Debug.LogError("[NavBake] village root not found"); return; }
            root = rootGo.transform;
            terrain = Object.FindFirstObjectByType<Terrain>();
            var rig = Object.FindFirstObjectByType<NightShift.Horror.ShopHorrorRig>();
            shop = rig != null ? rig.Shop : null;
            foreach (var old in Object.FindObjectsByType<NavMeshHolder>(FindObjectsSortMode.None)) Object.DestroyImmediate(old.gameObject);
            BakeNavMesh();
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
        }

        private static void BakeNavMesh()
        {
            EnsureFolder(NavDir);
            Physics.SyncTransforms();
            var nav = Object.FindFirstObjectByType<ShopNav>();
            var regions = new List<(string name, Bounds b, float voxel)>();
            if (nav != null)
            {
                var b = new Bounds(nav.transform.GetChild(0).position, Vector3.zero);
                foreach (Transform c in nav.transform) b.Encapsulate(c.position);
                if (shop) foreach (var col in shop.GetComponentsInChildren<Collider>()) b.Encapsulate(col.bounds);
                b.Expand(new Vector3(14f, 0f, 14f));
                b.min = new Vector3(b.min.x, b.min.y - 4f, b.min.z); b.max = new Vector3(b.max.x, b.max.y + 3f, b.max.z);
                regions.Add(("Station", b, 0.1f));
            }
            var life = Object.FindFirstObjectByType<NeighbourhoodLife>();
            if (life != null)
            {
                var so = new SerializedObject(life);
                var wp = so.FindProperty("walkerPath");
                if (wp != null && wp.arraySize > 1)
                {
                    var b = new Bounds(wp.GetArrayElementAtIndex(0).vector3Value, Vector3.zero);
                    for (int i = 1; i < wp.arraySize; i++) b.Encapsulate(wp.GetArrayElementAtIndex(i).vector3Value);
                    b.Expand(new Vector3(16f, 0f, 16f));
                    b.min = new Vector3(b.min.x, b.min.y - 4f, b.min.z); b.max = new Vector3(b.max.x, b.max.y + 4f, b.max.z);
                    if (regions.Count > 0 && regions[0].b.Intersects(b))
                    {
                        var m = regions[0].b; m.Encapsulate(b); regions[0] = ("Station", m, 0.1f);     // one mesh, no doubled ground
                    }
                    else regions.Add(("Walker", b, 0.15f));
                }
            }
            if (regions.Count == 0) { Debug.LogWarning("[NavBake] nothing to bake"); return; }

            // doors open: they are not part of the static world
            var markups = new List<NavMeshBuildMarkup>();
            foreach (var d in Object.FindObjectsByType<Door>(FindObjectsSortMode.None))
                markups.Add(new NavMeshBuildMarkup { root = d.transform, ignoreFromBuild = true });
            foreach (var d in Object.FindObjectsByType<AutoDoor>(FindObjectsSortMode.None))
                markups.Add(new NavMeshBuildMarkup { root = d.transform, ignoreFromBuild = true });
            foreach (var g in Object.FindObjectsByType<SwingGate>(FindObjectsSortMode.None))
                markups.Add(new NavMeshBuildMarkup { root = g.transform, ignoreFromBuild = true });

            int mask = ~((1 << 2) | (1 << 5) | (1 << 30));
            var datas = new List<NavMeshData>(); var boxes = new List<Bounds>();
            foreach (var (name, bounds, voxel) in regions)
            {
                var sources = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(bounds, mask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
                int before = sources.Count;
                sources.RemoveAll(s =>
                {
                    var c = s.component as Collider;
                    if (c == null) return false;
                    if (c.isTrigger || c is CharacterController) return true;
                    if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return true;       // things that can be pushed around
                    return c.CompareTag("Player") || c.transform.root.CompareTag("Player");
                });
                // House walls: the bake keeps the agent's centre 0.3 m off them, minus what the mesh simplification cuts at
                // corners - too tight for shoulders. Each building is added a second time, pushed out by a hand's width.
                // (Only outdoors: inside the shop the door openings need the full width.)
                int houses = 0;
                foreach (var s in sources.ToArray())
                {
                    var mc = s.component as MeshCollider;
                    if (mc == null || mc.sharedMesh == null || !mc.name.StartsWith("Building_")) continue;
                    var src = mc.sharedMesh; var l2w = mc.transform.localToWorldMatrix;
                    var vs = src.vertices; var c = mc.bounds.center;
                    for (int i = 0; i < vs.Length; i++)
                    {
                        var w = l2w.MultiplyPoint3x4(vs[i]);
                        var o = new Vector3(w.x - c.x, 0f, w.z - c.z);
                        vs[i] = w + (o.sqrMagnitude > 1e-4f ? o.normalized * 0.25f : Vector3.zero);
                    }
                    var fat = new Mesh { name = mc.name + "_Clearance", vertices = vs, triangles = src.triangles };
                    sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.Mesh, sourceObject = fat, transform = Matrix4x4.identity, area = 0 });
                    houses++;
                }
                // tree trunks stand on the terrain without colliders of their own in the source list
                int trunks = 0;
                if (terrain != null)
                {
                    var td = terrain.terrainData; var tp = terrain.transform.position;
                    foreach (var ti in td.treeInstances)
                    {
                        var p = tp + Vector3.Scale(ti.position, td.size);
                        if (!bounds.Contains(new Vector3(p.x, bounds.center.y, p.z))) continue;
                        sources.Add(new NavMeshBuildSource
                        {
                            shape = NavMeshBuildSourceShape.ModifierBox, area = 1,                              // 1 = Not Walkable
                            transform = Matrix4x4.TRS(p + Vector3.up * 1f, Quaternion.identity, Vector3.one),
                            size = new Vector3(0.9f, 4f, 0.9f),
                        });
                        trunks++;
                    }
                }
                var st = NavMesh.GetSettingsByID(0);
                st.agentRadius = 0.3f; st.agentHeight = 1.8f; st.agentClimb = 0.3f; st.agentSlope = 35f;
                st.overrideVoxelSize = true; st.voxelSize = voxel;
                st.overrideTileSize = true; st.tileSize = 128;
                st.minRegionArea = 2f;
                foreach (var w in st.ValidationReport(bounds)) Debug.LogWarning("[NavBake] settings: " + w);
                var data = NavMeshBuilder.BuildNavMeshData(st, sources, bounds, Vector3.zero, Quaternion.identity);
                if (data == null) { Debug.LogError($"[NavBake] {name}: bake failed"); continue; }
                data.name = "Nav" + name;
                string path = $"{NavDir}/Nav{name}.asset";
                AssetDatabase.DeleteAsset(path);
                AssetDatabase.CreateAsset(data, path);
                datas.Add(data); boxes.Add(bounds);
                Debug.Log($"[NavBake] {name}: {sources.Count} sources ({before - (sources.Count - trunks - houses)} movable/trigger left out, {trunks} tree trunks blocked, {houses} houses given shoulder room), " +
                          $"bounds {bounds.size.x:F0} x {bounds.size.z:F0} m, voxel {voxel} m -> {path}");
            }

            var holder = new GameObject("NavMesh").AddComponent<NavMeshHolder>();
            holder.transform.SetParent(root, false);
            holder.regions = boxes.ToArray();
            var hso = new SerializedObject(holder);
            var arr = hso.FindProperty("data");
            arr.arraySize = datas.Count;
            for (int i = 0; i < datas.Count; i++) arr.GetArrayElementAtIndex(i).objectReferenceValue = datas[i];
            hso.ApplyModifiedPropertiesWithoutUndo();

            ValidateNavMesh(nav, datas);
            AuditColliders(regions[0].b);
        }

        /// <summary>
        /// Collider audit of the station area: everything you could bump into (wider than a hand, reaching into walking
        /// height) must have something solid where it is drawn. Lists what has not.
        /// </summary>
        private static void AuditColliders(Bounds area)
        {
            int mask = ~((1 << 2) | (1 << 5) | (1 << 30));
            int checkedCount = 0; var missing = new List<string>();
            foreach (var mr in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var b = mr.bounds;
                if (!area.Contains(new Vector3(b.center.x, area.center.y, b.center.z))) continue;
                if (b.size.y < 0.4f || Mathf.Max(b.size.x, b.size.z) < 0.35f || Mathf.Min(b.size.x, b.size.z) < 0.04f) continue;   // flat or tiny
                float ground = terrain != null ? terrain.SampleHeight(b.center) + terrain.transform.position.y : b.min.y;
                if (b.min.y > ground + 1.7f) continue;                                         // overhead: signs, lamps, ceilings
                if (b.max.y < ground + 0.25f) continue;                                        // in the ground: kerbs, markings
                if (mr.GetComponentInParent<Door>() || mr.GetComponentInParent<AutoDoor>() || mr.GetComponentInParent<SwingGate>()) continue;
                if (mr.sharedMaterial != null && mr.sharedMaterial.renderQueue >= 3000 && mr.GetComponent<Collider>() == null && b.size.y < 0.6f) continue;   // small glass, stickers
                checkedCount++;
                // solid = you cannot walk through its middle: something stands in the column under/over it at body height,
                // or the object (or the small group it belongs to: a lamp with its pole, a car with its body) has a collider
                bool solid = mr.GetComponent<Collider>() != null;
                var group = mr.transform.parent;
                if (!solid && group != null && group.childCount <= 24 && group.GetComponentInChildren<Collider>() != null) solid = true;
                if (!solid)
                    foreach (var c in Physics.OverlapBox(new Vector3(b.center.x, ground + 0.95f, b.center.z), new Vector3(b.extents.x * 0.5f, 0.75f, b.extents.z * 0.5f), Quaternion.identity, mask, QueryTriggerInteraction.Ignore))
                        if (!(c is TerrainCollider)) { solid = true; break; }
                if (!solid) missing.Add($"{mr.name} (in {(mr.transform.parent ? mr.transform.parent.name : "-")}, {b.size.x:F1} x {b.size.y:F1} x {b.size.z:F1} m)");
            }
            Debug.Log($"[ColliderAudit] station area: {checkedCount} bump-height objects checked, {missing.Count} without anything solid" +
                      (missing.Count > 0 ? ":\n   " + string.Join("\n   ", missing.GetRange(0, Mathf.Min(40, missing.Count))) : ""));
        }

        /// <summary>Checks on the baked mesh itself: every place customers are sent to is on it and reachable, and walls are holes.</summary>
        private static void ValidateNavMesh(ShopNav nav, List<NavMeshData> datas)
        {
            var inst = datas.Select(d => NavMesh.AddNavMeshData(d)).ToList();
            try
            {
                var tri = NavMesh.CalculateTriangulation();
                float area = 0f;
                for (int i = 0; i < tri.indices.Length; i += 3)
                    area += Vector3.Cross(tri.vertices[tri.indices[i + 1]] - tri.vertices[tri.indices[i]], tri.vertices[tri.indices[i + 2]] - tri.vertices[tri.indices[i]]).magnitude * 0.5f;
                Debug.Log($"[NavBake] walkable area {area:F0} m2 in {tri.indices.Length / 3} triangles");
                if (nav == null || shop == null) return;
                int bad = 0;
                Vector3 origin = default; bool haveOrigin = false;
                var names = new List<string>();
                foreach (Transform c in nav.transform) if (!c.name.StartsWith("Car")) names.Add(c.name);
                foreach (var n in names)
                {
                    var p = nav.transform.Find(n).position;
                    if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas)) { bad++; Debug.LogError($"[NavBake] point {n} is not on the navmesh ({p})"); continue; }
                    if (n == "DoorOut") { origin = hit.position; haveOrigin = true; }
                }
                if (haveOrigin)
                    foreach (var n in names)
                    {
                        var p = nav.transform.Find(n).position;
                        if (!NavMesh.SamplePosition(p, out var hit, 0.6f, NavMesh.AllAreas)) continue;
                        var path = new NavMeshPath();
                        if (!NavMesh.CalculatePath(origin, hit.position, NavMesh.AllAreas, path) || path.status != NavMeshPathStatus.PathComplete)
                        { bad++; Debug.LogError($"[NavBake] point {n} cannot be reached from the shop door ({path.status})"); }
                    }
                // walls must be holes: straight lines through them may not be walkable
                (string what, Vector3 a, Vector3 b)[] walls =
                {
                    ("front wall left of the door", new Vector3(-4f, 0, -5.6f), new Vector3(-4f, 0, -8.4f)),
                    ("front wall right of the door", new Vector3(4f, 0, -5.6f), new Vector3(4f, 0, -8.4f)),
                    ("west wall", new Vector3(-6.5f, 0, -10f), new Vector3(-10.5f, 0, -10f)),
                    ("east wall", new Vector3(6.5f, 0, -10f), new Vector3(10.5f, 0, -10f)),
                };
                foreach (var (what, a, b) in walls)
                {
                    var wa = shop.TransformPoint(a); var wb = shop.TransformPoint(b);
                    bool onA = NavMesh.SamplePosition(wa, out var ha, 1.2f, NavMesh.AllAreas);
                    bool blocked = !onA || NavMesh.Raycast(ha.position, wb, out _, NavMesh.AllAreas);
                    if (!blocked) { bad++; Debug.LogError($"[NavBake] the {what} is walkable"); }
                }
                // nobody may be able to walk into a house: the middle of every house near the station must be out of reach
                int housesChecked = 0;
                if (haveOrigin)
                    foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                    {
                        if (!mc.name.StartsWith("Building_")) continue;
                        var c = mc.bounds.center; c.y = mc.bounds.min.y;
                        if (terrain != null) c.y = terrain.SampleHeight(c) + terrain.transform.position.y;
                        if ((c - origin).magnitude > 90f) continue;
                        housesChecked++;
                        if (!NavMesh.SamplePosition(c, out var hh, 1.5f, NavMesh.AllAreas)) continue;                 // no mesh inside at all: fine
                        var hp = new NavMeshPath();
                        if (NavMesh.CalculatePath(origin, hh.position, NavMesh.AllAreas, hp) && hp.status == NavMeshPathStatus.PathComplete)
                        { bad++; Debug.LogError($"[NavBake] the inside of {mc.name} can be walked into"); }
                    }
                Debug.Log($"[NavBake] {housesChecked} houses near the station checked: none can be walked into" + (bad > 0 ? " - see errors" : ""));
                // and the door itself must be a way through
                var din = nav.transform.Find("DoorIn"); var dout = nav.transform.Find("DoorOut");
                if (din && dout && NavMesh.SamplePosition(dout.position, out var h0, 0.6f, NavMesh.AllAreas) && NavMesh.Raycast(h0.position, din.position, out _, NavMesh.AllAreas))
                { bad++; Debug.LogError("[NavBake] the shop doorway is blocked on the navmesh"); }
                Debug.Log(bad == 0 ? $"[NavBake] validation OK: {names.Count} points on the mesh and reachable, walls closed, doorway open"
                                   : $"[NavBake] validation FAILED: {bad} problem(s)");
            }
            finally { foreach (var i in inst) i.Remove(); }
        }
    }
}
