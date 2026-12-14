using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Stocks shelves with the Blender product library: collects product meshes (their low "shelf" LOD) at given
    /// poses and merges them into one static mesh with one sub-mesh per atlas material. A full shop is a handful of
    /// draw calls instead of thousands of objects. Positions are in the space of the object the mesh is given to.
    /// </summary>
    public class EnvStock
    {
        class Src { public Mesh mesh; public Material[] mats; public Matrix4x4 local; public Vector3 size; }
        static readonly Dictionary<string, Src> Cache = new Dictionary<string, Src>();
        readonly Dictionary<Material, List<CombineInstance>> parts = new Dictionary<Material, List<CombineInstance>>();
        public int Count { get; private set; }

        public static void ResetCache() => Cache.Clear();

        static Src Get(string productId)
        {
            string id = productId.StartsWith("prod_") ? productId : "prod_" + productId;
            if (Cache.TryGetValue(id, out var s)) return s;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnvAssets.Dir}/Prefabs/{id}.prefab");
            if (prefab != null)
            {
                var filters = prefab.GetComponentsInChildren<MeshFilter>(true);
                var mf = filters.FirstOrDefault(f => f.name.EndsWith("_LOD1")) ?? filters.FirstOrDefault();
                if (mf != null && mf.sharedMesh != null)
                    s = new Src
                    {
                        mesh = mf.sharedMesh, mats = mf.GetComponent<MeshRenderer>().sharedMaterials,
                        local = prefab.transform.worldToLocalMatrix * mf.transform.localToWorldMatrix, size = EnvAssets.Size(id),
                    };
            }
            if (s == null) Debug.LogWarning($"[Env] product '{id}' is not imported");
            Cache[id] = s;
            return s;
        }

        public static bool Has(string productId) => Get(productId) != null;
        /// <summary>Product size: x width, y height, z depth.</summary>
        public static Vector3 Size(string productId) => Get(productId)?.size ?? Vector3.zero;

        /// <summary>Adds one product standing on pos, its front turned to yaw (degrees about Y; 0 = facing +Z).</summary>
        public void Add(string productId, Vector3 pos, float yaw, float tilt = 0f)
        {
            var s = Get(productId);
            if (s == null) return;
            var m = Matrix4x4.TRS(pos, Quaternion.Euler(tilt, yaw, 0), Vector3.one) * s.local;
            for (int i = 0; i < s.mesh.subMeshCount && i < s.mats.Length; i++)
            {
                if (!parts.TryGetValue(s.mats[i], out var l)) parts[s.mats[i]] = l = new List<CombineInstance>();
                l.Add(new CombineInstance { mesh = s.mesh, subMeshIndex = i, transform = m });
            }
            Count++;
        }

        /// <summary>
        /// Fills a shelf run. a = front-left corner on the shelf surface (seen from the aisle), along = direction of
        /// the run, back = into the shelf. Each product gets a few facings; holeChance leaves front gaps.
        /// </summary>
        public int FillRow(IList<string> ids, Vector3 a, Vector3 along, Vector3 back, float length, float depth, System.Random rng,
            int maxDeep = 3, float holeChance = 0.06f, int minFacings = 2, int maxFacings = 4, float clearHeight = 10f)
        {
            // two rows deep: the front row plus the one you see through gaps. Deeper rows cost ~half the shop's
            // triangles and are hidden behind the front (measured: gondolas 0.94M tris at 3 deep).
            maxDeep = Mathf.Min(maxDeep, 2);
            var usable = ids.Where(i => Has(i) && Size(i).y <= clearHeight).ToList();
            if (usable.Count == 0) return 0;
            float yaw = Mathf.Atan2(-back.x, -back.z) * Mathf.Rad2Deg;
            float s = 0.012f;
            int n = 0, k = rng.Next(usable.Count);
            while (true)
            {
                string id = usable[k++ % usable.Count];
                var size = Size(id);
                int facings = rng.Next(minFacings, maxFacings + 1);
                if (size.x > 0.15f) facings = Mathf.Min(facings, 2);
                bool placed = false;
                for (int f = 0; f < facings; f++)
                {
                    if (s + size.x > length - 0.008f) break;
                    int deep = Mathf.Clamp(Mathf.FloorToInt((depth - 0.02f) / (size.z + 0.006f)), 1, maxDeep);
                    int start = rng.NextDouble() < holeChance ? rng.Next(1, deep + 1) : 0;
                    for (int r = start; r < deep; r++)
                    {
                        var p = a + along * (s + size.x / 2 + Rand(rng, 0.002f)) + back * (0.018f + size.z / 2 + r * (size.z + 0.006f));
                        Add(id, p, yaw + Rand(rng, r == 0 ? 3f : 5f));
                        n++;
                    }
                    s += size.x + 0.007f;
                    placed = true;
                }
                if (!placed)
                {
                    // the next product may still be narrow enough for the remaining space
                    bool any = usable.Any(u => s + Size(u).x <= length - 0.008f);
                    if (!any) break;
                }
            }
            return n;
        }

        static float Rand(System.Random r, float amp) => ((float)r.NextDouble() * 2f - 1f) * amp;

        /// <summary>Merged mesh (one sub-mesh per material) and its materials; null when nothing was added.</summary>
        public Mesh ToMesh(string name, out Material[] materials)
        {
            materials = parts.Keys.OrderBy(m => m.name).ToArray();
            if (materials.Length == 0) return null;
            var subs = new List<CombineInstance>();
            foreach (var mat in materials)
            {
                var m = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                m.CombineMeshes(parts[mat].ToArray(), true, true);
                subs.Add(new CombineInstance { mesh = m, transform = Matrix4x4.identity });
            }
            var mesh = new Mesh { name = name, indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            mesh.CombineMeshes(subs.ToArray(), false, false);
            foreach (var c in subs) Object.DestroyImmediate(c.mesh);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
