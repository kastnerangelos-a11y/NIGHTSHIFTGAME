using System.Collections.Generic;
using System.IO;
using NightShift.Phone;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Road review screenshots of the saved Village scene, by day (evenly lit) and by night (as lit in the scene):
    /// the whole commute on foot and from the scooter seat, from above, side streets spread over the village,
    /// junction close-ups and the station entrance. Batch (needs -Graphics): Village.VillageBuilder.ShootRoads.
    /// Output: Screenshots/WorldValidation/roads_day and roads_night.
    /// </summary>
    public static partial class VillageBuilder
    {
        public static void ShootRoads()
        {
            EditorSceneManager.OpenScene(ScenePath);
            map = OsmMap.Load();
            terrain = Object.FindFirstObjectByType<Terrain>();
            root = GameObject.Find("Merlischachen").transform;
            var gas = GameObject.Find("Rigiblick_Tankstelle");
            if (gas) { gasSite = new Vector2(gas.transform.position.x, gas.transform.position.z); var gf = gas.transform.forward; gasToRoad = new Vector2(gf.x, gf.z).normalized; gasSiteFound = true; }
            var info = AssetDatabase.LoadAssetAtPath<PhoneMapInfo>(MapDir + "/PhoneMapInfo.asset");
            homeDoorXZ = info != null ? info.home : (Vector2?)null;
            roundRoadCorners = true; vehicularDegree = null; rawVehicular = null; filletScale = 1f;
            BuildSpace();
            CollectRoadSegments();
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                if (mc.name.StartsWith("Roads_")) { var sm = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = sm; }
            Physics.SyncTransforms();
            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null || info == null || info.route == null || info.route.Length < 2) { Debug.LogError("[RoadShots] no camera or no baked route"); return; }

            bakedRoute = new List<Vector2>(info.route);
            var route = Resample(new List<Vector2>(info.route), 1f);
            float Sup(Vector2 xz) { ProbeColumn(xz, out float ry, out float ty); return !float.IsNaN(ry) ? ry : !float.IsNaN(ty) ? ty : GroundY(xz); }
            Vector3 At(Vector2 xz, float up) => new Vector3(xz.x, Sup(xz) + up, xz.y);
            var inner = map.DemRect; inner.xMin += 60; inner.yMin += 60; inner.xMax -= 60; inner.yMax -= 60;

            // side streets: vehicle streets away from the commute, spread over the village
            var streets = new List<RoadWay>();
            {
                var cands = new List<RoadWay>();
                foreach (var rw in roadNet)
                {
                    if (rw.rank < 2 || rw.rank == 5 || rw.len < 70f) continue;
                    var mid = rw.pts[rw.pts.Count / 2];
                    if (!inner.Contains(mid) || DistToRoute(mid) < 40f) continue;
                    cands.Add(rw);
                }
                Vector2 seed = info.home;
                while (streets.Count < 6 && cands.Count > 0)
                {
                    RoadWay best = null; float bd = -1f;
                    foreach (var c in cands)
                    {
                        var mid = c.pts[c.pts.Count / 2];
                        float d = (mid - seed).magnitude * 0.25f;        // not only the far corners of the map
                        d = Mathf.Min(d, 150f);
                        foreach (var s in streets) d = Mathf.Min(d, (s.pts[s.pts.Count / 2] - mid).magnitude);
                        if (d > bd) { bd = d; best = c; }
                    }
                    streets.Add(best); cands.Remove(best);
                }
            }
            // junctions: where a way ends on / crosses a more important vehicle road; three by the commute, the rest spread out
            var junctions = new List<Vector2>();
            {
                var all = new List<Vector2>();
                foreach (var rw in roadNet)
                {
                    if (rw.rank < 2) continue;
                    foreach (var kv in rw.hosts) if (kv.Key.rank >= 2) foreach (var j in kv.Value) if (inner.Contains(j)) all.Add(j);
                }
                var near = all.FindAll(j => DistToRoute(j) < 12f);
                void Pick(List<Vector2> from, int count)
                {
                    while (count-- > 0 && from.Count > 0)
                    {
                        Vector2 best = from[0]; float bd = -1f;
                        foreach (var c in from)
                        {
                            float d = 400f; foreach (var s in junctions) d = Mathf.Min(d, (s - c).magnitude);
                            if (d > bd) { bd = d; best = c; }
                        }
                        if (bd < 30f) break;
                        junctions.Add(best); from.Remove(best);
                    }
                }
                Pick(near, 3); Pick(all, 4);
            }

            void Set(string tag)
            {
                string dir = Path.Combine(ValidationDir, tag);
                if (Directory.Exists(dir)) foreach (var f in Directory.GetFiles(dir, "*.png")) File.Delete(f);
                Directory.CreateDirectory(dir);
                void Shoot(string name, Vector3 eye, Vector3 look) => SceneShotsAccess.Shot(cam, eye, Quaternion.LookRotation(look - eye), dir, name);

                // the whole commute, on foot (eye height), every ~110 m, and from above
                float acc = 0, next = 30f; int shot = 0;
                for (int i = 1; i < route.Count - 20; i++)
                {
                    acc += Vector2.Distance(route[i - 1], route[i]);
                    if (acc < next) continue;
                    next += 110f;
                    var p = route[i]; var d = (route[Mathf.Min(i + 6, route.Count - 1)] - route[Mathf.Max(i - 2, 0)]).normalized;
                    Shoot($"commute_{shot:00}_walk_{acc:000}m", At(p, 1.65f), At(p + d * 14f, 0.5f));
                    if (shot % 2 == 1) Shoot($"commute_{shot:00}_above_{acc:000}m", At(p - d * 16f, 17f), At(p + d * 8f, 0f));
                    shot++;
                }
                // from the scooter seat
                var scooter = GameObject.Find("PlayerScooter");
                if (scooter)
                {
                    var st = scooter.transform; var oldP = st.position; var oldR = st.rotation;
                    float[] ride = { 0.2f, 0.5f, 0.8f };
                    for (int k = 0; k < ride.Length; k++)
                    {
                        int i = Mathf.Clamp((int)(route.Count * ride[k]), 2, route.Count - 8); var p = route[i];
                        var d = (route[i + 6] - route[i - 2]).normalized;
                        st.SetPositionAndRotation(At(p, 0f), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
                        SceneShotsAccess.Shot(cam, st.TransformPoint(new Vector3(0, 1.55f, -0.25f)), st.rotation * Quaternion.Euler(9f, 0, 0), dir, $"scooter_seat_{k}");
                        // third person, behind the scooter
                        Shoot($"scooter_behind_{k}", st.TransformPoint(new Vector3(0.6f, 2.1f, -4.2f)), st.TransformPoint(new Vector3(0, 0.6f, 3f)));
                    }
                    st.SetPositionAndRotation(oldP, oldR);
                }
                // side streets: along the street at eye height, and from above
                for (int k = 0; k < streets.Count; k++)
                {
                    var rw = streets[k]; int i = Mathf.Clamp(rw.pts.Count / 2, 1, rw.pts.Count - 2);
                    var p = rw.pts[i]; var d = (rw.pts[Mathf.Min(i + 3, rw.pts.Count - 1)] - rw.pts[Mathf.Max(i - 3, 0)]).normalized;
                    Shoot($"street_{k}_{rw.hw}_walk", At(p, 1.65f), At(p + d * 14f, 0.5f));
                    Shoot($"street_{k}_{rw.hw}_above", At(p - d * 15f, 15f), At(p + d * 8f, 0f));
                }
                // junction close-ups: low and close, and straight down
                for (int k = 0; k < junctions.Count; k++)
                {
                    var p = junctions[k];
                    Shoot($"junction_{k}_low", At(p + new Vector2(-7f, -6f), 3.2f), At(p, 0f));
                    Shoot($"junction_{k}_top", At(p, 24f) + new Vector3(0.5f, 0, 0), At(p, 0f));
                }
                // places that needed a specific repair
                var review = new[] { new Vector2(303.9f, -121.0f), new Vector2(758.8f, 647.1f), new Vector2(390.4f, -82.8f), new Vector2(354.5f, -100.0f), new Vector2(562.1f, -20.9f), new Vector2(256.7f, -128.2f), new Vector2(245.7f, -116.5f), info.home, new Vector2(39.2f, -508.6f), new Vector2(478.0f, 42.1f), new Vector2(460.2f, -130.7f), new Vector2(547.1f, -22.6f), new Vector2(798.4f, 197.9f) };
                for (int k = 0; k < review.Length; k++)
                {
                    var p = review[k];
                    Shoot($"review_{k}_low", At(p + new Vector2(6f, -7f), 3.4f), At(p, 0f));
                    Shoot($"review_{k}_top", At(p, 20f) + new Vector3(0.5f, 0, 0), At(p, 0f));
                }
                // station entrance
                if (gasSiteFound)
                {
                    var side = new Vector2(gasToRoad.y, -gasToRoad.x);
                    Shoot("station_entrance", At(gasSite + gasToRoad * 24f - side * 14f, 1.65f), At(gasSite + gasToRoad * 6f, 0.5f));
                    Shoot("station_entrance_above", At(gasSite + gasToRoad * 34f, 18f), At(gasSite + gasToRoad * 8f, 0f));
                    Shoot("station_roadside", At(gasSite + gasToRoad * 15f + side * 22f, 1.65f), At(gasSite + gasToRoad * 15f - side * 10f, 0.4f));
                    Shoot("station_driveway_low", At(gasSite + gasToRoad * 21f + side * 6f, 0.9f), At(gasSite + gasToRoad * 9f, 0.2f));
                }
            }

            Set("roads_night");
            var restore = SceneShotsAccess.Bright();
            Set("roads_day");
            restore?.Invoke();
            Debug.Log($"[RoadShots] done: {streets.Count} side streets, {junctions.Count} junctions, day and night.");
        }
    }
}
