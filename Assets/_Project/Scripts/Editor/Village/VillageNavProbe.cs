using System.Collections.Generic;
using NightShift.Shift;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.EditorTools.Village
{
    public static partial class VillageBuilder
    {
        /// <summary>Diagnostics: what stands at a navigation point, and what the bake saw there.</summary>
        public static void NavProbe()
        {
            EditorSceneManager.OpenScene(ScenePath);
            Physics.SyncTransforms();
            var nav = Object.FindFirstObjectByType<ShopNav>();
            var holder = Object.FindFirstObjectByType<NightShift.World.NavMeshHolder>();
            var hso = new SerializedObject(holder); var arr = hso.FindProperty("data");
            for (int i = 0; i < arr.arraySize; i++) NavMesh.AddNavMeshData((NavMeshData)arr.GetArrayElementAtIndex(i).objectReferenceValue);
            foreach (var n in new[] { "X" })
            {
                var p = new Vector3(57.1f, 15.81f, -514.41f);
                Debug.Log($"[NavProbe] navmesh there: {NavMesh.SamplePosition(p, out var nh, 0.5f, NavMesh.AllAreas)} at {nh.position}; terrain y {terrain?.SampleHeight(p)}");
                foreach (var b in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (b.name == "Building_166762159_yes") { Debug.Log($"[NavProbe] building at {b.position} children {b.childCount}"); foreach (var c in b.GetComponentsInChildren<Collider>()) Debug.Log($"[NavProbe]    its collider {c.GetType().Name} on {c.name} bounds {c.bounds.center} size {c.bounds.size} enabled {c.enabled}"); foreach (var mr in b.GetComponentsInChildren<Renderer>()) Debug.Log($"[NavProbe]    its renderer {mr.name} bounds {mr.bounds.center} size {mr.bounds.size}"); }
                Debug.Log($"[NavProbe] {n} at {p}");
                foreach (var c in Physics.OverlapSphere(p + Vector3.up, 2.5f, ~0, QueryTriggerInteraction.Collide))
                {
                    var mc = c as MeshCollider;
                    Debug.Log($"[NavProbe]   collider '{c.name}' {c.GetType().Name} layer {c.gameObject.layer} trigger {c.isTrigger} bounds {c.bounds.center} size {c.bounds.size}" +
                              (mc ? $" convex {mc.convex} mesh {(mc.sharedMesh ? mc.sharedMesh.name + " tris " + mc.sharedMesh.triangles.Length / 3 + " readable " + mc.sharedMesh.isReadable : "NULL")}" : ""));
                }
                var src = new List<NavMeshBuildSource>();
                NavMeshBuilder.CollectSources(new Bounds(p, new Vector3(6, 8, 6)), ~((1 << 2) | (1 << 5) | (1 << 30)), NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), src);
                foreach (var s in src) Debug.Log($"[NavProbe]   source {s.shape} component {(s.component ? s.component.name : "-")} size {s.size}");
            }
            var rain = Object.FindObjectsByType<ParticleSystem>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            foreach (var ps in rain)
                Debug.Log($"[NavProbe] particles '{ps.name}' active {ps.gameObject.activeInHierarchy} parent {(ps.transform.parent ? ps.transform.parent.name : "-")} rate {ps.emission.rateOverTime.constant} max {ps.main.maxParticles} playOnAwake {ps.main.playOnAwake} loop {ps.main.loop} pos {ps.transform.position}");
        }
    }
}
