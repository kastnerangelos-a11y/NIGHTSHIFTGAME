using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NightShift.Phone;
using NightShift.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// World validation for the generated village: holes in the road surface (terrain or nothing where asphalt
    /// should be), broken road meshes, missing colliders, objects standing on roads / paths / inside buildings,
    /// floating, buried and overlapping objects, obstacles on the commute and disconnected roads.
    /// Runs automatically at the end of every village build (with auto-fix) and on its own from the menu.
    /// Report + screenshots: NightShiftGame/Screenshots/WorldValidation.
    /// </summary>
    public static partial class VillageBuilder
    {
        private class WorldIssue { public string kind, what; public Vector3 p; public bool fixedIt; }

        private static readonly string[] GroundObjects =
        {
            "StreetLamp", "StreetLamp_OSM", "Bench", "WasteBasket", "VendingMachine", "Dorfbrunnen", "ATM", "RecyclingStation",
            "Bookcase", "SignPole", "StationSignPole", "BusStopPole", "RobidogPost", "SignPost", "ParkedCar", "Bike",
            "KehrichtBags", "Bench_LakeView", "PlayerScooter", "CourtyardLampPost",
        };

        private static string ValidationDir => System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "../../Screenshots/WorldValidation"));

        [MenuItem("Night Shift/Validate Village (report only)")]
        public static void ValidateVillageMenu() => ValidateStandalone("check", false, true);

        /// <summary>Batch: measures the saved scene as it is (scene built before corner rounding: raw centrelines).</summary>
        public static void ValidateBefore() => ValidateStandalone("before", false, false);
        /// <summary>Batch: measures the saved scene built with the current generator.</summary>
        public static void ValidateAfter() => ValidateStandalone("after", false, true);

        private static void ValidateStandalone(string tag, bool fix, bool rounded)
        {
            var scene = EditorSceneManager.OpenScene(ScenePath);
            map = OsmMap.Load();
            terrain = Object.FindFirstObjectByType<Terrain>();
            root = GameObject.Find("Merlischachen").transform;
            var gas = GameObject.Find("Rigiblick_Tankstelle");
            if (gas) { gasSite = new Vector2(gas.transform.position.x, gas.transform.position.z); var f = gas.transform.forward; gasToRoad = new Vector2(f.x, f.z).normalized; gasSiteFound = true; }
            var info = AssetDatabase.LoadAssetAtPath<PhoneMapInfo>(MapDir + "/PhoneMapInfo.asset");
            homeDoorXZ = info != null ? info.home : (Vector2?)null;
            roundRoadCorners = rounded; vehicularDegree = null; rawVehicular = null;
            BuildSpace();
            CollectRoadSegments();
            if (info != null && info.route != null && info.route.Length > 1) bakedRoute = new List<Vector2>(info.route);
            else if (info != null && gasSiteFound)
            {
                bakedRoute = WalkingRoute(info.home, gasSite + gasToRoad * 16f, out _);
                bakedRoute.Insert(0, info.home); bakedRoute.Add(gasSite);
            }
            ValidateWorld(fix, tag);
            if (fix) EditorSceneManager.SaveScene(scene);
            if (SystemInfo.graphicsDeviceType != UnityEngine.Rendering.GraphicsDeviceType.Null) ShootWorld(tag);
            roundRoadCorners = true;
        }

        /// <summary>Runs every check; with autoFix moves / removes invalid objects and adds missing colliders.</summary>
        private static string ValidateWorld(bool autoFix, string tag)
        {
            Physics.SyncTransforms();
            var issues = new List<WorldIssue>();
            var sb = new StringBuilder();
            void Issue(string kind, string what, Vector3 p, bool fixedIt) => issues.Add(new WorldIssue { kind = kind, what = what, p = p, fixedIt = fixedIt });

            // ---------------------------------------------------------------- 1. road meshes
            int meshes = 0, tris = 0, degenerate = 0, downFacing = 0, noCollider = 0;
            var roadObjects = new List<MeshFilter>();
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
                if (mf.name.StartsWith("Roads_")) roadObjects.Add(mf);
            foreach (var mf in roadObjects)
            {
                meshes++;
                var m = mf.sharedMesh; if (m == null) { Issue("mesh", mf.name + " has no mesh", mf.transform.position, false); continue; }
                var v = m.vertices;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        tris++;
                        var n = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
                        if (n.magnitude < 2e-5f) { degenerate++; continue; }
                        if (n.normalized.y < -0.3f && n.magnitude * 0.5f > 0.15f && !IsBoxBottom(v, t, i)) { downFacing++; if (downFacing <= 20) Issue("mesh", $"{mf.name}: road triangle faces down (invisible from above)", mf.transform.TransformPoint(v[t[i]]), false); }
                    }
                }
                if (!IsRoadDecor(mf.name) && mf.GetComponent<MeshCollider>() == null)
                {
                    noCollider++;
                    if (autoFix) mf.gameObject.AddComponent<MeshCollider>().sharedMesh = m;
                    Issue("collider", mf.name + " has no MeshCollider", mf.transform.position, autoFix);
                }
            }
            // Right after generation the big road MeshColliders are not always registered with the physics scene
            // in batch mode (the saved scene is fine): re-assign the meshes so the probes see what the player will see.
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                if (mc.name.StartsWith("Roads_") || mc.name.StartsWith("Railway")) { var sm = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = sm; mc.enabled = false; mc.enabled = true; }   // SupportY reads both
            Physics.SyncTransforms();

            // ---------------------------------------------------------------- 2. holes: cast down onto every road
            var bridgeWays = new HashSet<long>();
            foreach (var w in map.Ways) if (w.Tag("bridge") != null || w.Tag("tunnel") != null || w.Tag("layer") != null && w.Tag("layer") != "0") bridgeWays.Add(w.id);
            var inner = map.DemRect; inner.xMin += 30; inner.yMin += 30; inner.xMax -= 30; inner.yMax -= 30;
            int probes = 0, holes = 0, bumps = 0, narrowed = 0;
            var holeSpots = new List<(float depth, Vector3 p, string kind)>();
            var hitBuf = new RaycastHit[24];
            float? RoadHit(Vector2 xz, out bool terrainFirst, out float depth)
            {
                terrainFirst = false; depth = 0f;
                float top = GroundY(xz) + 6f;
                int n = Physics.RaycastNonAlloc(new Vector3(xz.x, top, xz.y), Vector3.down, hitBuf, 14f, ~0, QueryTriggerInteraction.Ignore);
                float bestD = float.MaxValue; Collider best = null; float y = 0;
                float roadY = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    var c = hitBuf[i].collider;
                    bool isTerrain = c is TerrainCollider, isRoad = c.name.StartsWith("Roads_");
                    if (!isTerrain && !isRoad) continue;
                    if (isRoad) roadY = Mathf.Max(roadY, hitBuf[i].point.y);
                    if (hitBuf[i].distance < bestD) { bestD = hitBuf[i].distance; best = c; y = hitBuf[i].point.y; }
                }
                if (best == null) return null;
                if (best is TerrainCollider) { terrainFirst = true; depth = roadY > float.MinValue ? y - roadY : 1f; }
                return y;
            }
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || RoadWidth(hw) <= 0f || bridgeWays.Contains(w.id)) continue;
                float half = RoadWidth(hw) / 2f;
                var line = ResampleEven(WayLine(w), 2f);     // even 2 m steps: the second difference is a true pitch change
                float[] offs = IsVehicular(hw) || hw == "track" ? new[] { -0.8f, -0.4f, 0f, 0.4f, 0.8f } : new[] { 0f };
                bool foot = !IsVehicular(hw) && hw != "track";
                float prevY = 0, prevD = 0; Vector2 prevP = default; bool havePrev = false, havePrev2 = false;
                for (int i = 0; i < line.Count; i++)
                {
                    var c = line[i];
                    if (!inner.Contains(c) || InReserved(c, 1.5f) || GroundY(c) < LakeY + 0.5f) { havePrev = havePrev2 = false; continue; }
                    var nrm = Normal(line, i);
                    var tdir = (line[Mathf.Min(i + 1, line.Count - 1)] - line[Mathf.Max(i - 1, 0)]).normalized;
                    if (foot && (FootOnMainSidewalk(c, tdir) || FootOnMainSidewalk(c + tdir * 2.5f, tdir) || FootOnMainSidewalk(c - tdir * 2.5f, tdir))) { havePrev = havePrev2 = false; continue; }
                    foreach (var o in offs)
                    {
                        var p = c + nrm * (o * half);
                        // only where the road model actually puts a surface: next to a house the carriageway is
                        // narrower than its nominal width, and a path inside a building is not built at all
                        if (Fields(p).Any > -0.05f) { narrowed++; if (o == 0f) havePrev = havePrev2 = false; continue; }
                        var y = RoadHit(p, out bool terr, out float depth);
                        probes++;
                        if (y == null) continue;
                        if (terr && depth > 0.01f)
                        {
                            holes++;
                            holeSpots.Add((depth, new Vector3(p.x, y.Value, p.y), hw));
                        }
                        if (o == 0f && !(terr && depth > 0.01f) && IsVehicular(hw))
                        {
                            float run = Vector2.Distance(p, prevP);
                            if (havePrev && run < 0.5f) continue;          // the short last step of a way: no usable gradient
                            if (havePrev)
                            {
                                float d = (y.Value - prevY) * 2f / run;     // rise per 2 m, whatever the step really was
                                if (havePrev2 && Mathf.Abs(d - prevD) > 0.16f) { bumps++; if (bumps <= 25) Issue("bump", $"sudden height change on {hw} ({Mathf.Abs(d - prevD):F2} m)", new Vector3(p.x, y.Value, p.y), false); }
                                prevD = d; havePrev2 = true;
                            }
                            prevY = y.Value; prevP = p; havePrev = true;
                        }
                    }
                }
            }
            holeSpots.Sort((a, b) => b.depth.CompareTo(a.depth));
            {
                var picked = new List<Vector3>();
                foreach (var h in holeSpots)
                {
                    if (picked.Any(q => (q - h.p).sqrMagnitude < 15f * 15f)) continue;
                    picked.Add(h.p);
                    Issue("hole", $"ground shows through the {h.kind} surface ({h.depth:F2} m)", h.p, false);
                    if (picked.Count >= 40) break;
                }
            }

            // ---------------------------------------------------------------- 3. terrain through road surfaces (mesh sampling)
            int samples = 0, buriedS = 0, floatS = 0; var offSpots = new List<(float g, Vector3 p)>();
            foreach (var mf in roadObjects)
            {
                if (IsRoadDecor(mf.name) || mf.sharedMesh == null) continue;
                var m = mf.sharedMesh; var v = m.vertices; var tr = mf.transform;
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        Vector3 a = tr.TransformPoint(v[t[i]]), b = tr.TransformPoint(v[t[i + 1]]), c = tr.TransformPoint(v[t[i + 2]]);
                        var n = Vector3.Cross(b - a, c - a);
                        if (n.sqrMagnitude < 1e-8f || n.normalized.y < 0.7f) continue;
                        var p = (a + b + c) / 3f;
                        float g = p.y - (terrain.SampleHeight(p) + terrain.transform.position.y);
                        samples++;
                        if (g < -0.03f) buriedS++;
                        if (g > 0.6f) floatS++;
                        if (g < -0.03f || g > 0.6f) offSpots.Add((g, p));
                    }
                }
            }
            {
                offSpots.Sort((a, b) => Mathf.Abs(b.g).CompareTo(Mathf.Abs(a.g)));
                var pickedOff = new List<Vector3>();
                foreach (var o in offSpots)
                {
                    if (pickedOff.Any(q => (q - o.p).sqrMagnitude < 25f * 25f)) continue;
                    pickedOff.Add(o.p);
                    var of = Fields(new Vector2(o.p.x, o.p.z));
                    Issue("terrainfit", $"road surface {(o.g > 0 ? "above" : "below")} the terrain by {Mathf.Abs(o.g):F2} m (paved {of.paved:F1} walk {of.Walk:F1} lakeY {LakeY:F1})", o.p, false);
                    if (pickedOff.Count >= 12) break;
                }
            }

            // ---------------------------------------------------------------- 4. objects: on roads, in buildings, floating, buried, overlapping
            var gasT = GameObject.Find("Rigiblick_Tankstelle")?.transform;
            var homeT = GameObject.Find("HomeEntrance")?.transform;
            var candidates = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!GroundObjects.Contains(t.name)) continue;
                if (gasT && t.IsChildOf(gasT)) continue;
                candidates.Add(t);
            }
            int objOnRoad = 0, objFloating = 0, objBuried = 0, objOverlap = 0, moved = 0, removed = 0;
            var toRemove = new HashSet<GameObject>();
            (Spot kind, float r, float sink) Kind(Transform t)
            {
                switch (t.name)
                {
                    case "StreetLamp": case "StreetLamp_OSM": return (Spot.Pole, 0.15f, 0.32f);
                    case "SignPole": case "StationSignPole": case "BusStopPole": case "RobidogPost": case "SignPost": case "CourtyardLampPost": return (Spot.Pole, 0.12f, 0f);
                    case "ParkedCar": return (Spot.Vehicle, 0.95f, 0f);
                    case "PlayerScooter": return (Spot.Vehicle, 0.45f, 0f);
                    case "RecyclingStation": return (Spot.Furniture, 1.0f, 0f);
                    case "Bench": case "Bench_LakeView": case "Dorfbrunnen": return (Spot.Furniture, 0.8f, 0f);
                    default: return (Spot.Furniture, 0.35f, 0f);
                }
            }
            Bounds WorldBounds(Transform t)
            {
                var rs = t.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) return new Bounds(t.position, Vector3.one * 0.2f);
                var b = rs[0].bounds; foreach (var r in rs) if (!(r is ParticleSystemRenderer)) b.Encapsulate(r.bounds);
                return b;
            }
            List<Vector2> Footprint(Transform t, float r)
            {
                // centre + along the long axis for long objects (cars, recycling rows)
                var b = WorldBounds(t);
                // posts stand at their pivot (a lamp's bounds lean out over the road with the arm)
                var c = Kind(t).kind == Spot.Pole ? new Vector2(t.position.x, t.position.z) : new Vector2(b.center.x, b.center.z);
                var pts = new List<Vector2> { c };
                if (Kind(t).kind == Spot.Pole) return pts;
                var f = new Vector2(t.forward.x, t.forward.z);
                if (f.sqrMagnitude > 0.01f)
                {
                    f.Normalize();
                    float halfLen = Mathf.Abs(f.x) * b.extents.x + Mathf.Abs(f.y) * b.extents.z;
                    float along = Mathf.Max(0f, Mathf.Min(halfLen, t.name == "ParkedCar" ? 2.1f : t.name == "RecyclingStation" ? 3.1f : halfLen) - r);
                    if (along > 0.2f) { pts.Add(c + f * along); pts.Add(c - f * along); }
                }
                return pts;
            }
            float SupportY(Vector2 xz, Transform self, float fromY)
            {
                int n = Physics.RaycastNonAlloc(new Vector3(xz.x, fromY + 3f, xz.y), Vector3.down, hitBuf, 12f, ~0, QueryTriggerInteraction.Ignore);
                float best = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    var c = hitBuf[i].collider;
                    if (self != null && c.transform.IsChildOf(self)) continue;
                    if (!(c is TerrainCollider) && !c.name.StartsWith("Roads_") && hitBuf[i].normal.y < 0.7f) continue;
                    if (!(c is TerrainCollider) && !c.name.StartsWith("Roads_") && !c.name.StartsWith("Railway")) continue;
                    best = Mathf.Max(best, hitBuf[i].point.y);
                }
                return best > float.MinValue ? best : GroundY(xz);
            }
            bool IsHome(Transform t) => t.name == "PlayerScooter" || t.name == "CourtyardLampPost";
            foreach (var t in candidates)
            {
                var (kind, r, sink) = Kind(t);
                var fp = Footprint(t, r);
                string why = null; bool bad = false;
                foreach (var p in fp)
                {
                    if (SpotValid(p, r, kind, out why)) continue;
                    if (IsHome(t) && why.StartsWith("in a reserved")) continue;
                    bad = true; break;
                }
                if (bad)
                {
                    objOnRoad++;
                    bool done = false;
                    if (autoFix && !IsHome(t))
                    {
                        var c = fp[0];
                        if (FindSpot(c, r, kind, out var q) && Vector2.Distance(c, q) < 7f)
                        {
                            var d = q - c;
                            bool allOk = fp.All(p => SpotValid(p + d, r, kind, out _));
                            if (allOk)
                            {
                                t.position += new Vector3(d.x, 0, d.y);
                                if (kind == Spot.Pole && t.name.StartsWith("StreetLamp"))
                                {
                                    var rp = NearestDriveEdgePoint(q);
                                    var to = rp - q; if (to.sqrMagnitude > 0.01f) t.rotation = Quaternion.LookRotation(new Vector3(to.x, 0, to.y));
                                }
                                done = true; moved++;
                            }
                        }
                        if (!done) { toRemove.Add(t.gameObject); done = true; removed++; }
                    }
                    Issue("placement", $"{t.name} {why}", t.position, done);
                }
            }
            Physics.SyncTransforms();
            foreach (var t in candidates)
            {
                if (toRemove.Contains(t.gameObject)) continue;
                var (kind, r, sink) = Kind(t);
                var b = WorldBounds(t);
                var c = kind == Spot.Pole ? new Vector2(t.position.x, t.position.z) : new Vector2(b.center.x, b.center.z);
                float bottom = kind == Spot.Pole ? t.position.y + (t.name.StartsWith("StreetLamp") ? 0.02f : -(b.extents.y)) + (t.name.StartsWith("StreetLamp") ? 0f : 0f) : b.min.y + sink;
                if (kind == Spot.Pole && !t.name.StartsWith("StreetLamp")) bottom = b.min.y;
                float gmin = float.MaxValue, gmax = float.MinValue;
                var probesXZ = new List<Vector2> { c };
                if (kind == Spot.Vehicle || r > 0.5f) { probesXZ.Add(new Vector2(b.min.x + 0.2f, b.min.z + 0.2f)); probesXZ.Add(new Vector2(b.max.x - 0.2f, b.max.z - 0.2f)); }
                foreach (var p in probesXZ) { float g = SupportY(p, t, b.max.y); gmin = Mathf.Min(gmin, g); gmax = Mathf.Max(gmax, g); }
                if (bottom > gmax + 0.12f)
                {
                    objFloating++;
                    if (autoFix) t.position += Vector3.up * (gmin - 0.02f - bottom);
                    Issue("floating", $"{t.name} floats {bottom - gmax:F2} m above the ground", t.position, autoFix);
                }
                else if (bottom < gmin - 0.25f)
                {
                    objBuried++;
                    if (autoFix) t.position += Vector3.up * (gmin - 0.02f - bottom);
                    Issue("buried", $"{t.name} is {gmin - bottom:F2} m under the ground", t.position, autoFix);
                }
                if (Mathf.Abs(Vector3.Angle(t.up, Vector3.up)) > 12f && t.name != "Bike")
                {
                    if (autoFix) t.rotation = Quaternion.Euler(0, t.eulerAngles.y, 0);
                    Issue("tilted", $"{t.name} is not upright", t.position, autoFix);
                }
            }
            // overlaps / duplicates
            var alive = candidates.Where(t => !toRemove.Contains(t.gameObject)).ToList();
            for (int i = 0; i < alive.Count; i++)
            for (int j = i + 1; j < alive.Count; j++)
            {
                var a = alive[i]; var b = alive[j];
                if (toRemove.Contains(a.gameObject) || toRemove.Contains(b.gameObject)) continue;
                var pa = new Vector2(a.position.x, a.position.z); var pb = new Vector2(b.position.x, b.position.z);
                float d = Vector2.Distance(pa, pb);
                bool lamps = a.name.StartsWith("StreetLamp") && b.name.StartsWith("StreetLamp");
                float ra = Kind(a).r, rb = Kind(b).r;
                if (a.name == "ParkedCar") ra = 1.4f; if (b.name == "ParkedCar") rb = 1.4f;
                bool overlap = lamps ? d < 7f : d < ra + rb - 0.05f;
                if (!overlap) continue;
                objOverlap++;
                // keep the real (OSM) lamp / the larger object
                var drop = lamps ? (a.name == "StreetLamp_OSM" ? b : a) : (ra >= rb ? b : a);
                if (IsHome(drop)) drop = drop == a ? b : a;
                if (autoFix && !IsHome(drop)) { toRemove.Add(drop.gameObject); removed++; }
                Issue("overlap", lamps ? $"two street lamps {d:F1} m apart" : $"{a.name} overlaps {b.name}", drop.position, autoFix && !IsHome(drop));
            }

            // ---------------------------------------------------------------- 5. the commute: anything in the way?
            int routeBlocks = 0; float routeLen = 0f;
            if (bakedRoute != null && bakedRoute.Count > 1)
            {
                var line = Resample(bakedRoute, 0.75f);
                var seen = new HashSet<Collider>();
                for (int i = 1; i < line.Count; i++) routeLen += Vector2.Distance(line[i - 1], line[i]);
                float acc = 0f;
                for (int i = 0; i < line.Count; i++)
                {
                    if (i > 0) acc += Vector2.Distance(line[i - 1], line[i]);
                    if (acc < 5f || InReserved(line[i], 0f) && gasSiteFound && Vector2.Distance(line[i], gasSite) < 20f) continue;
                    if (homeDoorXZ.HasValue && Vector2.Distance(line[i], homeDoorXZ.Value) < 3f) continue;
                    float gy = SupportY(line[i], null, GroundY(line[i]) + 1f);
                    var p = new Vector3(line[i].x, gy, line[i].y);
                    foreach (var c in Physics.OverlapCapsule(p + Vector3.up * 0.55f, p + Vector3.up * 1.6f, 0.32f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (c is TerrainCollider || c.name.StartsWith("Roads_") || c.name.StartsWith("Railway") || c.name == "LakeBlocker") continue;
                        if (!seen.Add(c)) continue;
                        routeBlocks++;
                        Transform cand = null;
                        foreach (var ct in alive) if (c.transform.IsChildOf(ct)) { cand = ct; break; }
                        bool fixedIt = false;
                        if (autoFix && cand != null && !IsHome(cand) && !toRemove.Contains(cand.gameObject)) { toRemove.Add(cand.gameObject); removed++; fixedIt = true; }
                        Issue("route", $"commute blocked by {ObjPath(c.transform)} at {acc:F0} m", p, fixedIt);
                    }
                }
            }

            // ---------------------------------------------------------------- 6. road network connectivity
            var parent = new Dictionary<long, long>();
            long Find(long x) { while (parent[x] != x) { parent[x] = parent[parent[x]]; x = parent[x]; } return x; }
            var wayNodes = new List<(long way, List<long> nodes)>();
            foreach (var w in map.Ways)
            {
                if (!IsVehicular(w.Tag("highway") ?? "") || w.Tag("area") == "yes") continue;
                wayNodes.Add((w.id, w.nodes));
                foreach (var n in w.nodes) if (!parent.ContainsKey(n)) parent[n] = n;
                for (int i = 1; i < w.nodes.Count; i++) { long a = Find(w.nodes[i - 1]), b = Find(w.nodes[i]); if (a != b) parent[a] = b; }
            }
            var compSize = new Dictionary<long, int>();
            foreach (var (way, nodes) in wayNodes) { long c = Find(nodes[0]); compSize[c] = compSize.TryGetValue(c, out var k) ? k + 1 : 1; }
            int components = compSize.Count;
            // dead ends that stop just short of another road (a visible gap between road meshes)
            int nearMiss = 0;
            var degree = new Dictionary<long, int>();
            foreach (var (way, nodes) in wayNodes) foreach (var n in nodes) degree[n] = degree.TryGetValue(n, out var k) ? k + 1 : 1;
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway") ?? "";
                if (!IsVehicular(hw) || w.Tag("area") == "yes") continue;
                foreach (var end in new[] { w.nodes[0], w.nodes[w.nodes.Count - 1] })
                {
                    if (degree.TryGetValue(end, out var dg) && dg > 1) continue;
                    if (!map.TryNodeXZ(end, out var ep) || !inner.Contains(ep)) continue;
                    foreach (var s in SurfsNear(ep))
                    {
                        if (!s.Drive || s.way == w.id) continue;
                        float d = SegDist(s.a, s.b, ep, out var onOther) - s.half;
                        // a gap only if some ground between the two really has no road surface (the end of a road is
                        // as wide as the road, and the surfaces of two ways that touch are built as one)
                        bool strip = false;
                        for (int k = 0; k <= 12 && !strip; k++) strip = Fields(Vector2.Lerp(ep, onOther, k / 12f)).Any > 0.02f;
                        if (d > 0.05f && d < 2.5f && strip) { nearMiss++; Issue("network", $"{hw} ends {d:F1} m short of a {s.kind} (not connected in OSM)", new Vector3(ep.x, GroundY(ep), ep.y), false); break; }
                    }
                }
            }

            // ---------------------------------------------------------------- apply removals, fix DailyVariant lists
            if (autoFix && toRemove.Count > 0)
            {
                foreach (var go in toRemove) if (go) Object.DestroyImmediate(go);
                foreach (var dv in Object.FindObjectsByType<DailyVariant>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    var so = new SerializedObject(dv); var arr = so.FindProperty("items");
                    if (arr == null) continue;
                    for (int i = arr.arraySize - 1; i >= 0; i--) if (arr.GetArrayElementAtIndex(i).objectReferenceValue == null) arr.DeleteArrayElementAtIndex(i);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }

            // ---------------------------------------------------------------- report
            int fixedCount = issues.Count(i => i.fixedIt);
            sb.AppendLine($"# World validation ({tag}) - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine();
            sb.AppendLine("| Check | Result |");
            sb.AppendLine("|---|---|");
            sb.AppendLine($"| Road meshes | {meshes} meshes, {tris} triangles, {degenerate} degenerate, {downFacing} facing down |");
            sb.AppendLine($"| Road colliders missing | {noCollider}{(autoFix && noCollider > 0 ? " (added)" : "")} |");
            sb.AppendLine($"| Surface probes (cast down onto every road, 2 m steps, 5 across) | {probes} probes, **{holes} holes** (ground where asphalt should be) = {100f * holes / Mathf.Max(1, probes):F2}%; {narrowed} nominal-width points skipped because the road is narrowed or not built there by design |");
            sb.AppendLine($"| Sudden height changes on vehicle roads | {bumps} |");
            sb.AppendLine($"| Road surface below the terrain (triangle centres) | {buriedS} of {samples} ({100f * buriedS / Mathf.Max(1, samples):F2}%), floating > 0.6 m: {floatS} |");
            sb.AppendLine($"| Objects checked | {candidates.Count} |");
            sb.AppendLine($"| Objects on a road / path / in a building / reserved area | {objOnRoad} ({moved} moved, rest removed) |");
            sb.AppendLine($"| Objects floating / buried | {objFloating} / {objBuried} |");
            sb.AppendLine($"| Overlapping objects / duplicate lamps | {objOverlap} |");
            sb.AppendLine($"| Obstacles on the {routeLen:F0} m commute | {routeBlocks} |");
            sb.AppendLine($"| Removed objects | {removed} |");
            sb.AppendLine($"| Road network | {components} connected parts (OSM extract), {nearMiss} road ends stopping just short of another road |");
            sb.AppendLine();
            sb.AppendLine($"{issues.Count} issues, {fixedCount} fixed automatically, {issues.Count - fixedCount} remaining.");
            sb.AppendLine();
            foreach (var g in issues.GroupBy(i => i.kind))
            {
                sb.AppendLine($"## {g.Key} ({g.Count()})");
                foreach (var r in g.GroupBy(i => System.Text.RegularExpressions.Regex.Replace(i.what, @"[0-9]+(\.[0-9]+)?", "#")).OrderByDescending(x => x.Count()).Take(12))
                    sb.AppendLine($"  - {r.Count()} x {r.Key}{(r.Any(i => i.fixedIt) ? $" ({r.Count(i => i.fixedIt)} fixed)" : "")}");
                foreach (var i in g.Take(60)) sb.AppendLine($"- {(i.fixedIt ? "FIXED " : "")}{i.what} @ ({i.p.x:F1}, {i.p.y:F1}, {i.p.z:F1})");
                if (g.Count() > 60) sb.AppendLine($"- ... {g.Count() - 60} more");
                sb.AppendLine();
            }
            Directory.CreateDirectory(ValidationDir);
            File.WriteAllText(System.IO.Path.Combine(ValidationDir, $"report_{tag}.md"), sb.ToString());
            // issue spots for the before/after screenshots
            var spots = new StringBuilder();
            var order = new[] { "hole", "placement", "route", "overlap", "bump", "floating", "buried", "mesh", "network", "collider", "tilted" };
            foreach (var g in issues.Where(i => !i.fixedIt || tag == "before").GroupBy(i => i.kind).OrderBy(g => System.Array.IndexOf(order, g.Key)))
                foreach (var i in g.Take(g.Key == "hole" || g.Key == "placement" ? 4 : 2)) spots.AppendLine($"{i.kind}\t{i.p.x:F2}\t{i.p.y:F2}\t{i.p.z:F2}");
            File.WriteAllText(System.IO.Path.Combine(ValidationDir, $"spots_{tag}.tsv"), spots.ToString());
            string summary = $"[WorldCheck:{tag}] holes {holes}/{probes} ({100f * holes / Mathf.Max(1, probes):F2}%), bumps {bumps}, buried tris {100f * buriedS / Mathf.Max(1, samples):F2}%, " +
                             $"objects bad {objOnRoad} (moved {moved}), floating {objFloating}, buried {objBuried}, overlaps {objOverlap}, route blocks {routeBlocks}, removed {removed}, " +
                             $"mesh degenerate {degenerate}, down-facing {downFacing}, colliders missing {noCollider}, network parts {components}, near-miss ends {nearMiss}";
            Debug.Log(summary);
            return summary;
        }

        /// <summary>Bottom face of a box (drain grates etc.): its opposite top face sits right above it.</summary>
        private static bool IsBoxBottom(Vector3[] v, int[] t, int i)
        {
            var a = v[t[i]]; float minY = Mathf.Min(a.y, v[t[i + 1]].y, v[t[i + 2]].y), maxY = Mathf.Max(a.y, v[t[i + 1]].y, v[t[i + 2]].y);
            var n = Vector3.Cross(v[t[i + 1]] - a, v[t[i + 2]] - a);
            return maxY - minY < 0.02f && n.magnitude * 0.5f < 0.5f;
        }

        private static string ObjPath(Transform t) => t.parent ? (t.parent.parent ? t.parent.name + "/" : "") + t.name : t.name;

        private static Vector2 NearestDriveEdgePoint(Vector2 p)
        {
            RoadClear(p, -1f, out var s, out var q);
            if (s == null) return p + Vector2.right;
            var d = p - q; if (d.sqrMagnitude < 1e-4f) return q;
            return q + d.normalized * s.half;
        }

        // ------------------------------------------------------------------ screenshots (fixed viewpoints for before / after)

        private static void ShootWorld(string tag)
        {
            string dir = System.IO.Path.Combine(ValidationDir, tag);
            Directory.CreateDirectory(dir);
            var cam = Object.FindFirstObjectByType<Camera>();
            if (cam == null || bakedRoute == null || bakedRoute.Count < 2) return;
            var route = Resample(bakedRoute, 1f);
            float total = 0; var cum = new float[route.Count];
            for (int i = 1; i < route.Count; i++) { total += Vector2.Distance(route[i - 1], route[i]); cum[i] = total; }
            int At(float m) { for (int i = 0; i < cum.Length; i++) if (cum[i] >= m) return i; return cum.Length - 1; }
            Vector2 Dir(int i) => (route[Mathf.Min(i + 4, route.Count - 1)] - route[Mathf.Max(i - 4, 0)]).normalized;
            float Sup(Vector2 xz)
            {
                var hits = Physics.RaycastAll(new Vector3(xz.x, GroundY(xz) + 8f, xz.y), Vector3.down, 16f, ~0, QueryTriggerInteraction.Ignore);
                float best = GroundY(xz);
                foreach (var h in hits) if (h.collider.name.StartsWith("Roads_")) best = Mathf.Max(best, h.point.y);
                return best;
            }
            void Shoot(string name, Vector3 eye, Vector3 look) => SceneShotsAccess.Shot(cam, eye, Quaternion.LookRotation(look - eye), dir, name);

            var restore = SceneShotsAccess.Bright();
            // ground level along the walk
            float[] walk = { 40f, 160f, 300f, 450f, 600f, 750f };
            for (int k = 0; k < walk.Length; k++)
            {
                if (walk[k] > total - 30f) continue;
                int i = At(walk[k]); var p = route[i]; var d = Dir(i);
                var eye = new Vector3(p.x, Sup(p) + 1.7f, p.y);
                var tgt = p + d * 14f;
                Shoot($"walk_{walk[k]:000}m", eye, new Vector3(tgt.x, Sup(tgt) + 0.6f, tgt.y));
            }
            // above the main road and intersections
            var junctions = new List<Vector2>();
            {
                var count = new Dictionary<long, int>();
                foreach (var w in map.Ways)
                {
                    if (!IsVehicular(w.Tag("highway") ?? "") || w.Tag("area") == "yes") continue;
                    var seenW = new HashSet<long>();
                    foreach (var n in w.nodes) if (seenW.Add(n)) count[n] = count.TryGetValue(n, out var c) ? c + 1 : 1;
                }
                var near = new List<(float d, Vector2 p)>();
                foreach (var kv in count)
                {
                    if (kv.Value < 2 || !map.TryNodeXZ(kv.Key, out var p)) continue;
                    float dr = DistToRoute(p);
                    if (dr < 25f) near.Add((dr, p));
                }
                near.Sort((a, b) => a.d.CompareTo(b.d));
                foreach (var (dd, p) in near) { if (junctions.Any(q => (q - p).sqrMagnitude < 60f * 60f)) continue; junctions.Add(p); if (junctions.Count >= 4) break; }
            }
            for (int k = 0; k < junctions.Count; k++)
            {
                var p = junctions[k]; float y = Sup(p);
                Shoot($"junction_{k}", new Vector3(p.x - 9f, y + 15f, p.y - 9f), new Vector3(p.x, y, p.y));
            }
            float[] above = { 250f, 520f, 700f };
            for (int k = 0; k < above.Length; k++)
            {
                if (above[k] > total - 20f) continue;
                int i = At(above[k]); var p = route[i]; var d = Dir(i); float y = Sup(p);
                var eye = new Vector3(p.x - d.x * 20f, y + 22f, p.y - d.y * 20f);
                Shoot($"above_road_{k}", eye, new Vector3(p.x + d.x * 10f, y, p.y + d.y * 10f));
            }
            // gas station entrance
            if (gasSiteFound)
            {
                var side = new Vector2(gasToRoad.y, -gasToRoad.x);
                var a = gasSite + gasToRoad * 24f - side * 14f; var la = gasSite + gasToRoad * 6f;
                Shoot("station_entrance", new Vector3(a.x, Sup(a) + 1.7f, a.y), new Vector3(la.x, Sup(la) + 0.5f, la.y));
                var b = gasSite + gasToRoad * 34f;
                Shoot("station_entrance_above", new Vector3(b.x, Sup(b) + 18f, b.y), new Vector3(gasSite.x + gasToRoad.x * 8f, Sup(gasSite), gasSite.y + gasToRoad.y * 8f));
                var c = gasSite + gasToRoad * 15f + side * 22f; var lc = gasSite + gasToRoad * 15f - side * 10f;
                Shoot("station_roadside", new Vector3(c.x, Sup(c) + 1.7f, c.y), new Vector3(lc.x, Sup(lc) + 0.4f, lc.y));
            }
            // scooter riding perspective: put the scooter on the route and look from the seat
            var scooter = GameObject.Find("PlayerScooter");
            if (scooter)
            {
                var st = scooter.transform; var oldP = st.position; var oldR = st.rotation;
                float[] ride = { 120f, 420f, 680f };
                for (int k = 0; k < ride.Length; k++)
                {
                    if (ride[k] > total - 30f) continue;
                    int i = At(ride[k]); var p = route[i]; var d = Dir(i);
                    st.SetPositionAndRotation(new Vector3(p.x, Sup(p), p.y), Quaternion.LookRotation(new Vector3(d.x, 0, d.y)));
                    var eye = st.TransformPoint(new Vector3(0, 1.55f, -0.25f));
                    SceneShotsAccess.Shot(cam, eye, st.rotation * Quaternion.Euler(9f, 0, 0), dir, $"scooter_view_{k}");
                }
                st.SetPositionAndRotation(oldP, oldR);
            }
            // issue spots found by the "before" check, re-shot at the same places afterwards
            foreach (var (file, prefix) in new[] { ("spots_before.tsv", "spot"), ($"spots_{tag}.tsv", "remaining") })
            {
                if (prefix == "remaining" && tag == "before") continue;
                string spotsFile = System.IO.Path.Combine(ValidationDir, file);
                if (!File.Exists(spotsFile)) continue;
                int k = 0;
                foreach (var ln in File.ReadAllLines(spotsFile))
                {
                    var f = ln.Split('\t'); if (f.Length < 4) continue;
                    var p = new Vector3(float.Parse(f[1], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[2], System.Globalization.CultureInfo.InvariantCulture), float.Parse(f[3], System.Globalization.CultureInfo.InvariantCulture));
                    var eye = p + new Vector3(4f, 2.6f, -4f);
                    Shoot($"{prefix}_{k:00}_{f[0]}", eye, p);
                    if (++k >= 16) break;
                }
            }
            restore();
            // two night views of the walk for mood (the game is played at night)
            foreach (var m in new[] { 160f, 600f })
            {
                if (m > total - 30f) continue;
                int i = At(m); var p = route[i]; var d = Dir(i);
                var eye = new Vector3(p.x, Sup(p) + 1.7f, p.y); var tgt = p + d * 14f;
                Shoot($"night_walk_{m:000}m", eye, new Vector3(tgt.x, Sup(tgt) + 0.8f, tgt.y));
            }
            Debug.Log($"[WorldCheck:{tag}] screenshots -> {dir}");
        }
    }
}
