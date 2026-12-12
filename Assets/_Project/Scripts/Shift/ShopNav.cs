using System.Collections.Generic;
using UnityEngine;

namespace NightShift.Shift
{
    /// <summary>
    /// Named waypoints for customers and cars around the gas station (children of this object, by name).
    /// Simple and predictable: NPCs follow hand-placed routes instead of a navmesh.
    /// </summary>
    public class ShopNav : MonoBehaviour
    {
        public static ShopNav Instance { get; private set; }
        private readonly Dictionary<string, Transform> points = new Dictionary<string, Transform>();

        private void Awake()
        {
            Instance = this;
            foreach (Transform c in transform) points[c.name] = c;
        }

        public Transform Get(string name) => points.TryGetValue(name, out var t) ? t : null;
        public Vector3 P(string name) => points.TryGetValue(name, out var t) ? t.position : transform.position;

        public List<Vector3> Route(params string[] names)
        {
            var l = new List<Vector3>(names.Length);
            foreach (var n in names) if (points.TryGetValue(n, out var t)) l.Add(t.position);
            return l;
        }

        /// <summary>All points whose name starts with prefix (e.g. "Browse").</summary>
        public List<Transform> All(string prefix)
        {
            var l = new List<Transform>();
            foreach (var kv in points) if (kv.Key.StartsWith(prefix)) l.Add(kv.Value);
            return l;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            foreach (Transform c in transform) Gizmos.DrawWireSphere(c.position + Vector3.up * 0.1f, 0.25f);
        }
    }
}
