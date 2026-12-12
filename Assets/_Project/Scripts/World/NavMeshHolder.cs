using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace NightShift.World
{
    /// <summary>
    /// Loads the navigation mesh the village builder baked from the finished geometry and colliders
    /// (VillageNavBake.cs), and makes the player something walking people steer around.
    /// </summary>
    public class NavMeshHolder : MonoBehaviour
    {
        public static NavMeshHolder Instance { get; private set; }

        [SerializeField] private NavMeshData[] data;
        /// <summary>World-space boxes the bake covered (for the debug overlay and the tests).</summary>
        public Bounds[] regions;

        private readonly List<NavMeshDataInstance> loaded = new List<NavMeshDataInstance>();
        public bool Ready => loaded.Count > 0;

        private void OnEnable()
        {
            Instance = this;
            if (data == null) return;
            foreach (var d in data)
            {
                if (d == null) continue;
                var inst = NavMesh.AddNavMeshData(d);
                if (inst.valid) loaded.Add(inst);
            }
            NavLog.Info($"navmesh loaded: {loaded.Count} region(s)");
        }

        private void OnDisable()
        {
            foreach (var i in loaded) i.Remove();
            loaded.Clear();
            if (Instance == this) Instance = null;
        }

        private void Start()
        {
            // the player is not an agent: give them an obstacle so people walk around them, not through them
            var player = FindFirstObjectByType<Player.FirstPersonController>();
            if (player && !player.GetComponent<NavMeshObstacle>())
            {
                var ob = player.gameObject.AddComponent<NavMeshObstacle>();
                ob.shape = NavMeshObstacleShape.Capsule;
                ob.radius = 0.38f; ob.height = 1.8f; ob.center = new Vector3(0, 0.9f, 0);
                ob.carving = true; ob.carveOnlyStationary = true; ob.carvingTimeToStationary = 0.4f; ob.carvingMoveThreshold = 0.15f;
            }
        }
    }

    /// <summary>Development log of navigation problems, so their causes can be found. Kept in memory for the tests.</summary>
    public static class NavLog
    {
        public struct Entry { public float time; public string who, what; public Vector3 at; }
        public static readonly List<Entry> Failures = new List<Entry>();
        public static int Recoveries;

        public static void Info(string msg) => Debug.Log("[Nav] " + msg);

        public static void Fail(string who, string what, Vector3 at)
        {
            Failures.Add(new Entry { time = Time.time, who = who, what = what, at = at });
            if (Failures.Count > 500) Failures.RemoveAt(0);
            Debug.LogWarning($"[Nav] FAIL {who}: {what} at {at:F1}");
        }

        public static void Recover(string who, string what)
        {
            Recoveries++;
            Debug.Log($"[Nav] recover {who}: {what}");
        }
    }
}
