using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NightShift.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Independent placement test for the environment assets: opens the built scenes and checks every placed
    /// EnvProp for floating (nothing under it), deep intersection with other colliders, and that the walking
    /// routes of the shop (door - shelves - queue - checkout) are free. Writes
    /// BlenderSource/EnvironmentAssets/Documentation/PLACEMENT_REPORT.md. Batch: -executeMethod ...EnvChecks.Run
    /// </summary>
    public static class EnvChecks
    {
        const float FloatTolerance = 0.03f;      // gap under a floor-standing asset
        const float SinkTolerance = 0.03f;       // penetration into anything else

        public static void Run()
        {
            var sb = new StringBuilder();
            sb.AppendLine("# Placement and collision report");
            sb.AppendLine();
            sb.AppendLine("Written by `EnvChecks.Run` (automated; no manual play test). Tolerances: gap under an asset "
                          + $"{FloatTolerance * 100:0} cm, penetration {SinkTolerance * 100:0} cm.");
            int problems = 0;
            foreach (var scene in new[] { "Assets/_Project/Scenes/Apartment.unity", "Assets/_Project/Scenes/Village.unity" })
            {
                EditorSceneManager.OpenScene(scene, OpenSceneMode.Single);
                Physics.SyncTransforms();
                // the navmesh is loaded at runtime by NavMeshHolder: load it the same way here
                NavMesh.RemoveAllNavMeshData();
                foreach (var holder in Object.FindObjectsByType<NavMeshHolder>(FindObjectsSortMode.None))
                {
                    var arr = new SerializedObject(holder).FindProperty("data");
                    for (int i = 0; i < arr.arraySize; i++)
                        if (arr.GetArrayElementAtIndex(i).objectReferenceValue is NavMeshData d) NavMesh.AddNavMeshData(d);
                }
                problems += CheckScene(Path.GetFileNameWithoutExtension(scene), sb);
            }
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "../BlenderSource/EnvironmentAssets/Documentation/PLACEMENT_REPORT.md"));
            File.WriteAllText(outPath, sb.ToString(), new UTF8Encoding(false));
            Debug.Log($"[Night Shift] EnvChecks: {problems} problems. Report: {outPath}");
        }

        static bool Own(Collider c, Transform root) => c.transform == root || c.transform.IsChildOf(root);

        /// <summary>Contact with the container an object was put in on purpose (EnvInside) does not count.</summary>
        static bool Expected(Collider other, Transform root)
        {
            var ins = root.GetComponent<EnvInside>();
            if (ins != null && ins.container != null && Own(other, ins.container)) return true;
            var oi = other.GetComponentInParent<EnvInside>();
            return oi != null && oi.container != null && Own(other, oi.transform) && root == oi.container;
        }

        static int CheckScene(string name, StringBuilder sb)
        {
            var props = Object.FindObjectsByType<EnvProp>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
            var floating = new List<string>();
            var sunk = new List<string>();
            var noCollider = 0;
            foreach (var p in props.OrderBy(q => q.id))
            {
                var cols = p.GetComponentsInChildren<Collider>().Where(c => !c.isTrigger && c.enabled).ToArray();
                Bounds b;
                if (cols.Length > 0) { b = cols[0].bounds; foreach (var c in cols) b.Encapsulate(c.bounds); }
                else
                {
                    noCollider++;
                    var rs = p.GetComponentsInChildren<Renderer>();
                    if (rs.Length == 0) continue;
                    b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds);
                }
                string where = $"`{p.id}` at ({p.transform.position.x:0.00}, {p.transform.position.y:0.00}, {p.transform.position.z:0.00}) under `{Trail(p.transform)}`";

                // --- support: something must be right under a standing asset
                if (!p.wallMounted && !p.ceilingMounted)
                {
                    float best = float.MaxValue;
                    float ix = b.extents.x * 0.6f, iz = b.extents.z * 0.6f;
                    foreach (var o in new[] { Vector3.zero, new Vector3(ix, 0, iz), new Vector3(-ix, 0, iz), new Vector3(ix, 0, -iz), new Vector3(-ix, 0, -iz) })
                    {
                        var origin = new Vector3(b.center.x + o.x, b.min.y + 0.06f, b.center.z + o.z);
                        foreach (var h in Physics.RaycastAll(origin, Vector3.down, 1.5f, ~0, QueryTriggerInteraction.Ignore))
                            if (!Own(h.collider, p.transform)) best = Mathf.Min(best, h.distance - 0.06f);
                        // standing inside a container (e.g. fridge shelf): the ray starts inside its collider
                        if (p.GetComponent<EnvInside>() != null) best = Mathf.Min(best, 0f);
                    }
                    if (best > FloatTolerance) floating.Add($"{where}: {(best > 1.4f ? "nothing within 1.4 m" : $"{best * 100:0.0} cm of air")} below");
                }

                // --- intersection with anything that is not part of the asset
                float worst = 0f; Collider with = null;
                foreach (var c in cols)
                {
                    if (c is MeshCollider mc && !mc.convex) continue;
                    foreach (var other in Physics.OverlapBox(c.bounds.center, c.bounds.extents, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (Own(other, p.transform) || other is TerrainCollider || Expected(other, p.transform)) continue;
                        if (other is MeshCollider om && !om.convex && c is MeshCollider) continue;
                        if (Physics.ComputePenetration(c, c.transform.position, c.transform.rotation, other, other.transform.position, other.transform.rotation, out _, out float d) && d > worst)
                        { worst = d; with = other; }
                    }
                }
                if (worst > SinkTolerance) sunk.Add($"{where}: {worst * 100:0.0} cm into `{Trail(with.transform)}`");
            }

            sb.AppendLine();
            sb.AppendLine($"## Scene {name}");
            sb.AppendLine();
            sb.AppendLine($"- placed environment assets: {props.Length} ({props.Select(q => q.id).Distinct().Count()} different), {noCollider} without a collider (small decoration)");
            sb.AppendLine($"- floating: {floating.Count}");
            foreach (var f in floating) sb.AppendLine($"  - {f}");
            sb.AppendLine($"- intersecting: {sunk.Count}");
            foreach (var f in sunk) sb.AppendLine($"  - {f}");
            int n = floating.Count + sunk.Count;
            if (name == "Village") n += CheckShopRoutes(sb);
            return n;
        }

        /// <summary>The customer routes of the shop must be walkable and the direct approach to the checkout free.</summary>
        static int CheckShopRoutes(StringBuilder sb)
        {
            int bad = 0;
            var nav = GameObject.Find("ShopNav");
            sb.AppendLine("- shop routes:");
            if (nav == null) { sb.AppendLine("  - ShopNav not found"); return 1; }
            Transform P(string n) => nav.transform.Find(n);
            var door = P("DoorIn");
            foreach (Transform t in nav.transform)
            {
                if (!(t.name.StartsWith("Browse_") || t.name == "Queue" || t.name == "Counter")) continue;
                var path = new NavMeshPath();
                bool ok = NavMesh.SamplePosition(door.position, out var a, 0.6f, NavMesh.AllAreas) && NavMesh.SamplePosition(t.position, out var b, 0.6f, NavMesh.AllAreas)
                          && NavMesh.CalculatePath(a.position, b.position, NavMesh.AllAreas, path) && path.status == NavMeshPathStatus.PathComplete;
                float len = 0; for (int i = 1; ok && i < path.corners.Length; i++) len += Vector3.Distance(path.corners[i - 1], path.corners[i]);
                sb.AppendLine($"  - door to {t.name}: {(ok ? $"walkable, {len:0.0} m" : "NOT WALKABLE")}");
                if (!ok) bad++;
            }
            // nothing may stand in the queue lane in front of the checkout (body-sized capsule along the lane)
            var q = P("Queue"); var c = P("Counter");
            if (q != null && c != null)
            {
                Vector3 from = q.position + Vector3.up * 0.35f, dir = c.position - q.position;
                bool blocked = Physics.CapsuleCast(from, from + Vector3.up * 1.2f, 0.28f, dir.normalized, out var hit, dir.magnitude, ~0, QueryTriggerInteraction.Ignore);
                sb.AppendLine($"  - queue lane to the checkout: {(blocked ? $"BLOCKED by `{Trail(hit.collider.transform)}`" : "free")}");
                if (blocked) bad++;
                // standing place of the customer: free of furniture and bins
                var hits = Physics.OverlapCapsule(c.position + Vector3.up * 0.4f, c.position + Vector3.up * 1.6f, 0.3f, ~0, QueryTriggerInteraction.Ignore);
                sb.AppendLine($"  - customer's place at the checkout: {(hits.Length == 0 ? "free" : "OCCUPIED by " + string.Join(", ", hits.Select(h => "`" + Trail(h.transform) + "`")))}");
                if (hits.Length > 0) bad++;
            }
            return bad;
        }

        static string Trail(Transform t)
        {
            var parts = new List<string>();
            for (int i = 0; t != null && i < 3; i++, t = t.parent) parts.Insert(0, t.name);
            return string.Join("/", parts);
        }
    }
}
