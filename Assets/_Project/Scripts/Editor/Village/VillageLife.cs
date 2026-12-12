using System.Collections.Generic;
using NightShift.World;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// 3.0 living world: details along the walk to work (advance signs for the Rigiblick, bus stop poles,
    /// Robidog bins, a bench with lake view), things that differ every night (parked cars, bikes, Kehricht
    /// bags on collection night), lit windows that follow people's evenings, and the data the runtime
    /// NeighbourhoodLife needs (Luzernerstrasse polyline, bus stops, dog / TV / garage spots, the neighbour's walk).
    /// </summary>
    public static partial class VillageBuilder
    {
        private static Vector2 RouteAt(float metres)
        {
            float acc = 0f;
            for (int i = 1; i < bakedRoute.Count; i++)
            {
                float d = Vector2.Distance(bakedRoute[i - 1], bakedRoute[i]);
                if (acc + d >= metres) return Vector2.Lerp(bakedRoute[i - 1], bakedRoute[i], (metres - acc) / Mathf.Max(d, 0.001f));
                acc += d;
            }
            return bakedRoute[bakedRoute.Count - 1];
        }

        private static Vector2 RouteDir(float metres) => (RouteAt(metres + 3f) - RouteAt(metres - 3f)).normalized;

        private static float DistToRoute(Vector2 p)
        {
            float best = float.MaxValue;
            for (int i = 1; i < bakedRoute.Count; i++)
            {
                var a = bakedRoute[i - 1]; var ab = bakedRoute[i] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                best = Mathf.Min(best, (a + ab * t - p).sqrMagnitude);
            }
            return Mathf.Sqrt(best);
        }

        private static void BuildRouteDetails(HomeInfo home)
        {
            var parent = new GameObject("RouteDetails").transform; parent.SetParent(root, false);
            if (bakedRoute == null || bakedRoute.Count < 2) { Debug.LogWarning("[Night Shift] No route baked - route details skipped."); return; }
            var r = new System.Random(4099);

            // --- advance signs for the Rigiblick along the walk (seen on the way there)
            var green = Mat("SignRigiblickGreen", new Color(0.08f, 0.32f, 0.2f), 0.15f, 0.45f, 0f, new Color(0.02f, 0.07f, 0.04f));
            foreach (float left in new[] { 500f, 200f })
            {
                if (bakedRouteLen < left + 60f) continue;
                float at = bakedRouteLen - left;
                var p = RouteAt(at); var dir = RouteDir(at);
                var roadPt = NearestRoadPoint(p, out _, out _);
                var side = new Vector2(dir.y, -dir.x);   // right-hand side of the walk
                var pos = roadPt + side * 4.2f;
                if (!FindSpot(pos, 0.95f, Spot.Pole, out pos, side) || Crowded(pos, 1f)) continue;
                Reserve(pos, 1f);
                var g = new Vector3(pos.x, SurfaceY(pos), pos.y);
                var face = -dir;                          // readable for someone walking toward it
                var rot = Quaternion.LookRotation(new Vector3(-face.x, 0, -face.y));
                for (int k = -1; k <= 1; k += 2)
                    Prim(PrimitiveType.Cylinder, "SignPost", g + Vector3.up * 1.1f + rot * new Vector3(k * 0.7f, 0, 0.05f), new Vector3(0.06f, 1.1f, 0.06f), PropKit.Metal, parent);
                var b = Box("RigiblickSign", g + Vector3.up * 2.0f, new Vector3(1.8f, 0.75f, 0.04f), green, parent, false, false);
                b.transform.rotation = rot;
                var tp = g + Vector3.up * 2.0f + new Vector3(face.x, 0, face.y) * 0.03f;
                AddText(parent, "Rigiblick", tp + Vector3.up * 0.16f, rot, 0.2f, Color.white);
                AddText(parent, $"Tankstelle & Shop   {left:0} m", tp - Vector3.up * 0.14f, rot, 0.1f, new Color(0.85f, 0.95f, 0.88f));
            }

            // --- bus stop poles at the real stops near the route
            var yellow = Mat("BusStopYellow", new Color(0.95f, 0.78f, 0.1f), 0.2f, 0.4f, 0f, new Color(0.08f, 0.06f, 0f));
            var stopsDone = new List<Vector2>();
            foreach (var n in map.TaggedNodes)
            {
                if (n.Tag("highway") != "bus_stop" && n.Tag("bus") != "yes") continue;
                var p = OsmMap.Project(n.lat, n.lon);
                if (!map.DemRect.Contains(p) || DistToRoute(p) > 160f) continue;
                bool dup = false; foreach (var s in stopsDone) if ((s - p).sqrMagnitude < 30f * 30f) dup = true;
                if (dup) continue;
                stopsDone.Add(p);
                var roadPt = NearestRoadPoint(p, out _, out var rd, k => k == "primary");
                var nrm = new Vector2(-rd.y, rd.x); if (Vector2.Dot(nrm, p - roadPt) < 0) nrm = -nrm;
                if (!FindSpot(roadPt + nrm * 5.0f, 0.3f, Spot.Pole, out var stopXZ, nrm) || Crowded(stopXZ, 0.4f)) continue;
                Reserve(stopXZ, 0.5f);
                var g = new Vector3(stopXZ.x, SurfaceY(stopXZ), stopXZ.y);
                var rot = Quaternion.LookRotation(new Vector3(rd.x, 0, rd.y));
                Prim(PrimitiveType.Cylinder, "BusStopPole", g + Vector3.up * 1.3f, new Vector3(0.07f, 1.3f, 0.07f), PropKit.Metal, parent);
                var sign = Box("BusStopSign", g + Vector3.up * 2.45f, new Vector3(0.5f, 0.5f, 0.03f), yellow, parent, false, false);
                sign.transform.rotation = rot;
                AddText(parent, "H", g + Vector3.up * 2.45f + rot * new Vector3(0, 0, 0.025f), rot * Quaternion.Euler(0, 180, 0), 0.3f, new Color(0.1f, 0.35f, 0.15f));
                AddText(parent, "H", g + Vector3.up * 2.45f - rot * new Vector3(0, 0, 0.025f), rot, 0.3f, new Color(0.1f, 0.35f, 0.15f));
                var name = n.Tag("name") ?? "Merlischachen";
                var tb = Box("Timetable", g + Vector3.up * 1.45f, new Vector3(0.36f, 0.5f, 0.04f), PropKit.WhitePlastic, parent, false, false);
                tb.transform.rotation = rot;
                AddText(parent, name, g + Vector3.up * 1.62f - rot * new Vector3(0, 0, 0.03f), rot, 0.035f, Color.black);
                AddText(parent, "letzte Fahrt 00:40\nerste Fahrt 05:40", g + Vector3.up * 1.42f - rot * new Vector3(0, 0, 0.03f), rot, 0.025f, new Color(0.2f, 0.2f, 0.2f));
            }

            // --- Robidog bins and a bench along the walk
            var robiGreen = Mat("RobidogGreen", new Color(0.12f, 0.42f, 0.2f), 0.3f, 0.35f, 0.3f);
            for (float at = 140f; at < bakedRouteLen - 80f; at += 260f)
            {
                var p = RouteAt(at); var dir = RouteDir(at);
                var roadPt = NearestRoadPoint(p, out _, out var rd);
                var side = new Vector2(-rd.y, rd.x) * (((int)at / 260) % 2 == 0 ? 1 : -1);
                if (!FindSpot(roadPt + side * (RoadWidthAt(roadPt) / 2f + 1.1f), 0.3f, Spot.Pole, out var robiXZ, side) || Crowded(robiXZ, 0.4f)) continue;
                Reserve(robiXZ, 0.4f);
                var g = new Vector3(robiXZ.x, SurfaceY(robiXZ), robiXZ.y);
                var rot = Quaternion.LookRotation(new Vector3(-side.x, 0, -side.y));
                Prim(PrimitiveType.Cylinder, "RobidogPost", g + Vector3.up * 0.6f, new Vector3(0.06f, 0.6f, 0.06f), robiGreen, parent);
                var bin = Box("Robidog", g + Vector3.up * 1.0f + rot * new Vector3(0, 0, 0.1f), new Vector3(0.32f, 0.45f, 0.2f), robiGreen, parent, false, true);
                bin.transform.rotation = rot;
                var bagBox = Box("RobidogBags", g + Vector3.up * 1.32f + rot * new Vector3(0, 0, 0.1f), new Vector3(0.22f, 0.14f, 0.18f), robiGreen, parent, false, false);
                bagBox.transform.rotation = rot;
                AddText(parent, "Robidog", g + Vector3.up * 1.02f + rot * new Vector3(0, 0, 0.1f) - new Vector3(-side.x, 0, -side.y) * 0.105f, rot, 0.035f, Color.white);
            }
            // bench where the route is closest to the lake
            {
                // the lowest stretch of the route that has room for it: on the downhill (lake) side, clear of road,
                // paths, buildings and driveways. (The very lowest point has no verge; the bench used to end up on the road.)
                var cands = new List<float>();
                for (float at = 60f; at < bakedRouteLen - 60f; at += 10f) cands.Add(at);
                cands.Sort((x, y) => GroundY(RouteAt(x)).CompareTo(GroundY(RouteAt(y))));
                bool placed = false; Vector2 benchXZ = default, nrm = default;
                foreach (float at in cands)
                {
                    var roadPt = NearestRoadPoint(RouteAt(at), out _, out var rd);
                    nrm = new Vector2(-rd.y, rd.x);
                    if (GroundY(roadPt + nrm * 10f) > GroundY(roadPt - nrm * 10f)) nrm = -nrm;
                    foreach (float off in new[] { 1.6f, 2.3f, 3.0f })
                    {
                        benchXZ = roadPt + nrm * (RoadWidthAt(roadPt) / 2f + off);
                        if (!SpotValid(benchXZ, 0.95f, Spot.Furniture, out _) || Mathf.Abs(GroundY(benchXZ) - GroundY(roadPt)) > 0.6f) continue;
                        placed = true; break;
                    }
                    if (placed) break;
                }
                if (!placed) Debug.LogWarning("[Night Shift] Lake-view bench: no free spot along the route.");
                if (placed)
                {
                    Reserve(benchXZ, 1f);
                    var g = new Vector3(benchXZ.x, SurfaceY(benchXZ), benchXZ.y);
                    var rot = Quaternion.LookRotation(new Vector3(nrm.x, 0, nrm.y));
                    var bench = new GameObject("Bench_LakeView").transform; bench.SetParent(parent, false); bench.SetPositionAndRotation(g, rot);
                    var wood = PropKit.Wood;
                    Box("Seat", new Vector3(0, 0.45f, 0), new Vector3(1.7f, 0.05f, 0.42f), wood, bench, false, true);
                    Box("Back", new Vector3(0, 0.75f, -0.22f), new Vector3(1.7f, 0.35f, 0.04f), wood, bench, false, false);
                    for (int k = -1; k <= 1; k += 2) Box("Leg", new Vector3(k * 0.75f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.42f), PropKit.Metal, bench, false, false);
                    var plaque = Box("Plaque", new Vector3(0, 0.78f, -0.195f), new Vector3(0.26f, 0.06f, 0.005f), Mat("BrassPlaque", new Color(0.7f, 0.58f, 0.3f), 0.2f, 0.6f), bench, false, false);
                    AddText(bench, "Für Margrit, 1941-2019", bench.TransformPoint(new Vector3(0, 0.78f, -0.19f)), rot * Quaternion.Euler(0, 180, 0), 0.012f, new Color(0.2f, 0.15f, 0.05f));
                }
            }

            // --- things that are different every night
            var dv = new GameObject("DailyVariants").transform; dv.SetParent(parent, false);
            var carCols = new[] { new Color(0.1f, 0.1f, 0.11f), new Color(0.55f, 0.56f, 0.58f), new Color(0.82f, 0.82f, 0.8f), new Color(0.13f, 0.18f, 0.32f), new Color(0.4f, 0.06f, 0.05f), new Color(0.25f, 0.27f, 0.22f) };
            var glassM = Mat("ParkedCarGlass", new Color(0.05f, 0.06f, 0.07f), 0.1f, 0.85f);
            var tyreM = Mat("ParkedCarTyre", new Color(0.04f, 0.04f, 0.04f), 0.2f, 0.2f);
            var cars = new List<GameObject>();
            var bikes = new List<GameObject>();
            var bags = new List<GameObject>();
            var bagMat = Mat("KehrichtSack", new Color(0.12f, 0.12f, 0.13f), 0.15f, 0.55f);
            var zueriSack = Mat("GebuehrenSackWhite", new Color(0.86f, 0.86f, 0.84f), 0.15f, 0.5f);
            foreach (var w in Roads(k => k == "residential" || k == "service" || k == "unclassified" || k == "living_street"))
            {
                var line = Resample(map.WayXZ(w), 9f);
                for (int i = 1; i < line.Count - 1; i++)
                {
                    if (DistToRoute(line[i]) > 70f) continue;
                    double roll = r.NextDouble();
                    var nrm = Normal(line, i) * ((i & 1) == 0 ? 1f : -1f);
                    var dir = (line[i + 1] - line[i - 1]).normalized;
                    float off = RoadWidth(w.Tag("highway")) / 2f;
                    if (roll < 0.16)
                    {
                        // a parked car on the verge
                        var p0 = line[i] + nrm * (off + 1.0f);
                        // parked on the verge: the whole car (both ends) clear of every road, path, building and other object
                        if (!FindSpot(p0, 0.95f, Spot.Vehicle, out var p, nrm) || Vector2.Distance(p, p0) > 1.5f) continue;
                        if (!SpotValid(p + dir * 1.6f, 0.95f, Spot.Vehicle, out _) || !SpotValid(p - dir * 1.6f, 0.95f, Spot.Vehicle, out _) || Crowded(p, 2.3f)) continue;
                        Reserve(p, 2.3f);
                        var t = new GameObject("ParkedCar").transform; t.SetParent(dv, false);
                        t.SetPositionAndRotation(new Vector3(p.x, SurfaceY(p), p.y), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)));
                        var paint = Mat("ParkedCarPaint" + (cars.Count % carCols.Length), carCols[cars.Count % carCols.Length], 0.3f, 0.65f, 0.2f);
                        Box("Body", new Vector3(0, 0.68f, 0), new Vector3(1.76f, 0.72f, 4.2f), paint, t, false, true);
                        Box("Cabin", new Vector3(0, 1.32f, -0.2f), new Vector3(1.58f, 0.58f, 2.1f), glassM, t, false, false);
                        for (int x = -1; x <= 1; x += 2) for (int z = -1; z <= 1; z += 2)
                            Prim(PrimitiveType.Cylinder, "Wheel", new Vector3(x * 0.8f, 0.32f, z * 1.35f), new Vector3(0.62f, 0.11f, 0.62f), tyreM, t, new Vector3(0, 0, 90), false);
                        if (r.NextDouble() < 0.12)   // dome light left on
                            PointLight("DomeLightLeftOn", new Vector3(0, 1.45f, -0.1f), new Color(1f, 0.85f, 0.6f), 0.5f, 2.5f, t, LightShadows.None);
                        cars.Add(t.gameObject);
                    }
                    else if (roll < 0.21)
                    {
                        // a bike leaning on something
                        if (!FindSpot(line[i] + nrm * (off + 0.7f), 0.45f, Spot.Furniture, out var p, nrm) || Vector2.Distance(p, line[i] + nrm * (off + 0.7f)) > 2.5f || Crowded(p, 0.6f)) continue;
                        Reserve(p, 0.6f);
                        var t = new GameObject("Bike").transform; t.SetParent(dv, false);
                        t.SetPositionAndRotation(new Vector3(p.x, SurfaceY(p), p.y), Quaternion.LookRotation(new Vector3(dir.x, 0, dir.y)) * Quaternion.Euler(0, 0, 8));
                        for (int z = -1; z <= 1; z += 2) Prim(PrimitiveType.Cylinder, "Wheel", new Vector3(0, 0.34f, z * 0.52f), new Vector3(0.68f, 0.02f, 0.68f), tyreM, t, new Vector3(0, 0, 90), false);
                        Box("Frame", new Vector3(0, 0.55f, 0), new Vector3(0.04f, 0.04f, 0.9f), Mat("BikeFrameRed", new Color(0.55f, 0.08f, 0.06f), 0.3f, 0.5f), t, false, false).transform.localEulerAngles = new Vector3(-15, 0, 0);
                        Box("Saddle", new Vector3(0, 0.88f, -0.25f), new Vector3(0.12f, 0.05f, 0.25f), PropKit.Black, t, false, false);
                        Box("Bars", new Vector3(0, 0.95f, 0.4f), new Vector3(0.55f, 0.03f, 0.03f), PropKit.Metal, t, false, false);
                        bikes.Add(t.gameObject);
                    }
                    else if (roll < 0.3)
                    {
                        // Kehricht bags out at the kerb (collection night only)
                        if (!FindSpot(line[i] + nrm * (off + 0.5f), 0.45f, Spot.Furniture, out var p, nrm) || Vector2.Distance(p, line[i] + nrm * (off + 0.5f)) > 2.5f || Crowded(p, 0.6f)) continue;
                        Reserve(p, 0.6f);
                        var t = new GameObject("KehrichtBags").transform; t.SetParent(dv, false);
                        t.position = new Vector3(p.x, SurfaceY(p), p.y);
                        int nb = 1 + r.Next(3);
                        for (int k = 0; k < nb; k++)
                            Prim(PrimitiveType.Sphere, "Bag", new Vector3((k - (nb - 1) * 0.5f) * 0.42f, 0.28f, ((float)r.NextDouble() - 0.5f) * 0.2f), new Vector3(0.45f, 0.58f, 0.42f), k % 2 == 0 ? zueriSack : bagMat, t, null, true);   // solid: nobody walks through the rubbish
                        bags.Add(t.gameObject);
                    }
                }
            }
            DailyGroup(dv, "ParkedCars", cars, 0.62f, -1, 1);
            DailyGroup(dv, "Bikes", bikes, 0.55f, -1, 2);
            DailyGroup(dv, "KehrichtNight", bags, 0.85f, 3, 3);   // bags go out on Wednesday night for Thursday morning

            // --- window lights
            BuildWindowLights(parent);
            Debug.Log($"[Night Shift] Route details: {stopsDone.Count} bus stops, {cars.Count} parked cars, {bikes.Count} bikes, {bags.Count} bag spots.");
        }

        private static float RoadWidthAt(Vector2 p)
        {
            float best = float.MaxValue; string kind = "residential";
            foreach (var (a, b, k) in roadSegments)
            {
                var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
                float d = (a + ab * t - p).sqrMagnitude;
                if (d < best) { best = d; kind = k; }
            }
            return RoadWidth(kind);
        }

        private static List<Vector2> buildingCentresCache;
        private static bool BlockedByBuilding(Vector2 p, float radius)
        {
            if (buildingCentresCache == null || buildingCentresCache.Count == 0)
            {
                buildingCentresCache = new List<Vector2>();
                foreach (var w in map.Ways) if (w.Tag("building") != null && w.IsClosed) buildingCentresCache.Add(Centroid(map.WayXZ(w)));
            }
            foreach (var c in buildingCentresCache) if ((c - p).sqrMagnitude < (radius + 5f) * (radius + 5f)) return true;
            return false;
        }

        private static void DailyGroup(Transform parent, string name, List<GameObject> items, float chance, int weekday, int salt)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false);
            foreach (var it in items) it.transform.SetParent(g.transform, true);
            var d = g.AddComponent<DailyVariant>();
            Set(d, "items", items.ToArray()); Set(d, "chance", chance); Set(d, "onlyWeekday", weekday); Set(d, "salt", salt);
        }

        private static void BuildWindowLights(Transform parent)
        {
            var g = new GameObject("WindowLights").transform; g.SetParent(parent, false);
            var warm = Mat("WindowGlowWarm", new Color(1f, 0.78f, 0.45f), 0.05f, 0.1f, 0f, new Color(1.25f, 0.85f, 0.42f));
            var cool = Mat("WindowGlowCool", new Color(0.8f, 0.88f, 0.95f), 0.05f, 0.1f, 0f, new Color(0.75f, 0.85f, 0.95f));
            var tvA = Mat("WindowGlowTvA", new Color(0.4f, 0.55f, 0.9f), 0.05f, 0.1f, 0f, new Color(0.35f, 0.5f, 1.0f));
            var tvB = Mat("WindowGlowTvB", new Color(0.4f, 0.55f, 0.9f), 0.05f, 0.1f, 0f, new Color(0.35f, 0.5f, 1.0f));
            var dim = Mat("WindowGlowDim", new Color(0.7f, 0.5f, 0.3f), 0.05f, 0.1f, 0f, new Color(0.45f, 0.28f, 0.12f));
            var r = new System.Random(1291);
            var quads = new List<Renderer>();
            foreach (var s in SwissBuildings.Windows)
            {
                var xz = new Vector2(s.centre.x, s.centre.z);
                bool nearRoute = bakedRoute != null && DistToRoute(xz) < 110f;
                if (!(nearRoute ? r.NextDouble() < 0.6 : r.NextDouble() < 0.18)) continue;
                if (quads.Count >= 1400) break;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                Object.DestroyImmediate(q.GetComponent<Collider>());
                q.name = "WindowGlow";
                q.transform.SetParent(g, false);
                q.transform.SetPositionAndRotation(s.centre, Quaternion.LookRotation(new Vector3(-s.outward.x, 0, -s.outward.y)));
                q.transform.localScale = new Vector3(s.size.x * 0.92f, s.size.y * 0.92f, 1f);
                var mr = q.GetComponent<MeshRenderer>();
                mr.sharedMaterial = warm;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                mr.enabled = false;
                quads.Add(mr);
            }
            var wl = g.gameObject.AddComponent<WindowLights>();
            Set(wl, "windows", quads.ToArray());
            Set(wl, "warm", warm); Set(wl, "cool", cool); Set(wl, "tvA", tvA); Set(wl, "tvB", tvB); Set(wl, "dim", dim);
            Debug.Log($"[Night Shift] {quads.Count} window lights (of {SwissBuildings.Windows.Count} dark windows).");
        }

        // ------------------------------------------------------------------ runtime life data

        private static void BuildNeighbourhoodLife(HomeInfo home)
        {
            var go = new GameObject("NeighbourhoodLife"); go.transform.SetParent(root, false);
            var life = go.AddComponent<NeighbourhoodLife>();
            var rnd2 = new System.Random(77);

            // Luzernerstrasse as one polyline: chain the primary ways end to end, keep the longest chain
            var chains = new List<List<Vector2>>();
            foreach (var w in Roads(k => k == "primary")) { var l = map.WayXZ(w); if (l.Count >= 2) chains.Add(l); }
            bool merged = true;
            while (merged && chains.Count > 1)
            {
                merged = false;
                for (int i = 0; i < chains.Count && !merged; i++)
                for (int j = 0; j < chains.Count && !merged; j++)
                {
                    if (i == j) continue;
                    var a = chains[i]; var b = chains[j];
                    if ((a[a.Count - 1] - b[0]).sqrMagnitude < 1f) { a.AddRange(b.GetRange(1, b.Count - 1)); chains.RemoveAt(j); merged = true; }
                    else if ((a[a.Count - 1] - b[b.Count - 1]).sqrMagnitude < 1f) { var rb = new List<Vector2>(b); rb.Reverse(); a.AddRange(rb.GetRange(1, rb.Count - 1)); chains.RemoveAt(j); merged = true; }
                }
            }
            List<Vector2> main = null; float mainLen = 0f;
            foreach (var c in chains) { float l = 0; for (int i = 1; i < c.Count; i++) l += Vector2.Distance(c[i - 1], c[i]); if (l > mainLen) { mainLen = l; main = c; } }
            var road = new List<Vector3>();
            if (main != null)
                foreach (var p in Resample(main, 4f))
                    if (map.DemRect.Contains(p)) road.Add(new Vector3(p.x, SurfaceY(p) + 0.02f, p.y));
            Set(life, "road", road.ToArray());

            // bus stops as distance along the road
            var cum = new float[road.Count];
            for (int i = 1; i < road.Count; i++) cum[i] = cum[i - 1] + Vector3.Distance(road[i - 1], road[i]);
            var stops = new List<float>();
            foreach (var n in map.TaggedNodes)
            {
                if (n.Tag("highway") != "bus_stop" && n.Tag("bus") != "yes") continue;
                var p = OsmMap.Project(n.lat, n.lon);
                int bi = -1; float bd = 30f * 30f;
                for (int i = 0; i < road.Count; i++) { float d = (new Vector2(road[i].x, road[i].z) - p).sqrMagnitude; if (d < bd) { bd = d; bi = i; } }
                if (bi < 0) continue;
                bool dup = false; foreach (var s in stops) if (Mathf.Abs(s - cum[bi]) < 40f) dup = true;
                if (!dup) stops.Add(cum[bi]);
            }
            // this OSM extract has no stop nodes: fall back to stops every ~650 m along Luzernerstrasse
            if (stops.Count == 0 && road.Count > 1) for (float s = 380f; s < cum[cum.Length - 1] - 150f; s += 650f) stops.Add(s);
            stops.Sort();
            Set(life, "busStops", stops.ToArray());

            // dog / TV / garage spots from the buildings
            var dogs = new List<Vector3>(); var tvs = new List<Vector3>(); var garages = new List<Vector3>();
            var homeXZ = home != null ? new Vector2(home.doorPos.x, home.doorPos.z) : VillageCentre;
            foreach (var w in map.Ways)
            {
                var type = w.Tag("building");
                if (type == null || !w.IsClosed) continue;
                var pts = map.WayXZ(w); if (pts.Count < 4) continue;
                var c = Centroid(pts);
                if (!map.DemRect.Contains(c)) continue;
                bool nearRoute = bakedRoute != null && DistToRoute(c) < 140f;
                float area = Mathf.Abs(SwissBuildings.SignedArea(pts));
                if (type == "garage" || type == "garages" || type == "shed" || (area > 12f && area < 45f)) { if (garages.Count < 40) garages.Add(Ground(c, 1.2f)); continue; }
                bool house = type == "house" || type == "detached" || type == "farm" || type == "yes" || type == "residential" || type == "semidetached_house";
                if (house && dogs.Count < 90 && rnd2.NextDouble() < (nearRoute ? 0.35 : 0.08)) dogs.Add(Ground(c, 0.6f));
                if ((house || type == "apartments") && nearRoute && tvs.Count < 16 && rnd2.NextDouble() < 0.18 && (c - homeXZ).sqrMagnitude > 25f * 25f)
                {
                    // on the wall nearest the street, at first-floor height
                    var roadPt = NearestRoadPoint(c, out _, out _);
                    var toward = (roadPt - c).normalized;
                    float reach = 0f; for (; reach < 20f; reach += 0.5f) if (!PointInPoly(c + toward * reach, pts)) break;
                    tvs.Add(Ground(c + toward * Mathf.Max(0f, reach - 0.6f), 3.6f));
                }
            }
            Set(life, "dogSpots", dogs.ToArray());
            Set(life, "tvSpots", tvs.ToArray());
            Set(life, "garageSpots", garages.ToArray());

            // the neighbour's evening walk: the longest quiet street near home
            List<Vector2> walk = null; float wbest = float.MaxValue;
            foreach (var w in Roads(k => k == "residential" || k == "footway" || k == "path" || k == "living_street"))
            {
                var pts = map.WayXZ(w);
                float l = 0; for (int i = 1; i < pts.Count; i++) l += Vector2.Distance(pts[i - 1], pts[i]);
                if (l < 90f) continue;
                float d = float.MaxValue; foreach (var p in pts) d = Mathf.Min(d, (p - homeXZ).magnitude);
                if (d > 260f) continue;
                float score = d - Mathf.Min(l, 300f) * 0.3f;
                if (score < wbest) { wbest = score; walk = pts; }
            }
            var walkPts = new List<Vector3>();
            if (walk != null)
            {
                var off = 0f;
                var line = Resample(walk, 3f);
                for (int i = 0; i < line.Count; i++)
                {
                    var hw = "residential"; off = RoadWidth(hw) / 2f + 0.4f;
                    walkPts.Add(Ground(line[i] + Normal(line, i) * off, 0.02f));
                }
            }
            Set(life, "walkerPath", walkPts.ToArray());

            // time of day: drives the SkyGlow light, ambient, fog and the street-lamp Nachtabschaltung
            var tod = go.AddComponent<TimeOfDayLighting>();
            var glow = root.Find("SkyGlow");
            if (glow) Set(tod, "skyGlow", glow.GetComponent<Light>());
            Debug.Log($"[Night Shift] Neighbourhood life: road {mainLen:F0} m ({road.Count} pts), {stops.Count} bus stops, {dogs.Count} dogs, {tvs.Count} TVs, {garages.Count} garages, walker path {walkPts.Count} pts.");
        }

        private static bool PointInPoly(Vector2 p, List<Vector2> poly)
        {
            bool inside = false;
            for (int i = 0, j = poly.Count - 1; i < poly.Count; j = i++)
                if ((poly[i].y > p.y) != (poly[j].y > p.y) && p.x < (poly[j].x - poly[i].x) * (p.y - poly[i].y) / (poly[j].y - poly[i].y) + poly[i].x) inside = !inside;
            return inside;
        }
    }
}

