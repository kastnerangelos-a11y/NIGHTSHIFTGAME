using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools
{
    /// <summary>
    /// Measures how well the road meshes sit on the terrain: samples points inside every road triangle and
    /// compares them with the terrain surface. Reports floating (mesh well above ground) and buried (ground
    /// pokes through) areas and renders the worst spots to Screenshots/RoadCheck. Batch, needs -Graphics for shots.
    /// </summary>
    public static class RoadDiagnostics
    {
        public static void Check()
        {
            EditorSceneManager.OpenScene("Assets/_Project/Scenes/Village.unity");
            var terrain = Object.FindFirstObjectByType<Terrain>();
            var worstFloat = new List<(float gap, Vector3 p)>();
            var worstBuried = new List<(float gap, Vector3 p)>();
            int samples = 0, floating = 0, buried = 0;
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!mf.name.StartsWith("Roads_") || mf.name == "Roads_Markings") continue;
                var m = mf.sharedMesh; var v = m.vertices; var tr = mf.transform;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var tris = m.GetTriangles(s);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        Vector3 a = tr.TransformPoint(v[tris[i]]), b = tr.TransformPoint(v[tris[i + 1]]), c = tr.TransformPoint(v[tris[i + 2]]);
                        var n = Vector3.Cross(b - a, c - a);
                        if (n.sqrMagnitude < 1e-8f || n.normalized.y < 0.7f) continue;      // road surfaces only (skip curbs/skirts)
                        foreach (var w in new[] { new Vector3(1 / 3f, 1 / 3f, 1 / 3f), new Vector3(0.6f, 0.2f, 0.2f), new Vector3(0.2f, 0.6f, 0.2f), new Vector3(0.2f, 0.2f, 0.6f) })
                        {
                            var p = a * w.x + b * w.y + c * w.z;
                            float g = p.y - (terrain.SampleHeight(p) + terrain.transform.position.y);
                            samples++;
                            if (g > 0.45f) { floating++; Keep(worstFloat, g, p); }
                            if (g < -0.03f) { buried++; Keep(worstBuried, -g, p); }
                        }
                    }
                }
            }
            Debug.Log($"[RoadCheck] {samples} surface samples: floating >0.45 m: {floating} ({100f * floating / Mathf.Max(1, samples):F2}%), " +
                      $"ground through the road: {buried} ({100f * buried / Mathf.Max(1, samples):F2}%). " +
                      $"worst float {(worstFloat.Count > 0 ? worstFloat[0].gap : 0):F2} m, worst buried {(worstBuried.Count > 0 ? worstBuried[0].gap : 0):F2} m");

            string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "../../Screenshots/RoadCheck"));
            Directory.CreateDirectory(dir);
            var cam = Object.FindFirstObjectByType<Camera>();
            int k = 0;
            foreach (var (gap, p) in Spread(worstFloat, 3))
                Shot(cam, p, dir, $"float_{k++}_{gap:F2}m");
            k = 0;
            foreach (var (gap, p) in Spread(worstBuried, 3))
                Shot(cam, p, dir, $"buried_{k++}_{gap:F2}m");
            // the two spots from the bug report: forecourt edge and the home path
            var gas = GameObject.Find("Rigiblick_Tankstelle");
            if (gas)
            {
                var e = gas.transform.TransformPoint(new Vector3(-9f, 1.7f, 16f));
                SceneShotsAccess.Shot(cam, e, Quaternion.LookRotation(gas.transform.TransformPoint(new Vector3(2f, 0.5f, 4f)) - e), dir, "station_roadside");
                var e2 = gas.transform.TransformPoint(new Vector3(-14f, 1.7f, 12f));
                SceneShotsAccess.Shot(cam, e2, Quaternion.LookRotation(gas.transform.TransformPoint(new Vector3(-30f, 0.3f, 13f)) - e2), dir, "station_sidewalk_west");
            }
        }

        static void Keep(List<(float, Vector3)> l, float g, Vector3 p)
        {
            l.Add((g, p));
            if (l.Count > 400) { l.Sort((x, y) => y.Item1.CompareTo(x.Item1)); l.RemoveRange(200, l.Count - 200); }
        }

        static IEnumerable<(float, Vector3)> Spread(List<(float, Vector3)> l, int n)
        {
            l.Sort((x, y) => y.Item1.CompareTo(x.Item1));
            var picked = new List<Vector3>();
            foreach (var e in l)
            {
                bool near = false; foreach (var q in picked) if ((q - e.Item2).sqrMagnitude < 400f) near = true;
                if (near) continue;
                picked.Add(e.Item2);
                yield return e;
                if (picked.Count >= n) yield break;
            }
        }

        static void Shot(Camera cam, Vector3 p, string dir, string name)
        {
            var eye = p + new Vector3(4f, 2.2f, -4f);
            SceneShotsAccess.Shot(cam, eye, Quaternion.LookRotation(p - eye), dir, name);
        }
    }
}
