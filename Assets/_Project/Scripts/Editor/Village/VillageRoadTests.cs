using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using NightShift.Phone;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Independent road tests. They open the saved Village scene and measure what is really there (meshes and
    /// colliders) against the 2D road model (where a surface is supposed to be); they share no code with the mesh
    /// generator's height logic. Every test reports a plain count of problems and the worst locations.
    /// Batch: Village.VillageBuilder.RunRoadTests / RunRoadTestsBefore. Report: Screenshots/WorldValidation/roadtests_*.md
    /// </summary>
    public static partial class VillageBuilder
    {
        private class RoadTestResult
        {
            public string name, detail; public int problems; public long checkedCount;
            public readonly List<(Vector3 p, string what)> spots = new List<(Vector3, string)>();
            public void Add(Vector3 p, string what) { problems++; if (spots.Count < 400) spots.Add((p, what)); }
        }

        [MenuItem("Night Shift/Run Road Tests")]
        public static void RunRoadTests() => RunRoadTestsTagged("after", 1f);
        /// <summary>Measures a scene built by the old ribbon generator (plain road widths, no rounded corners in the model).</summary>
        public static void RunRoadTestsBefore() => RunRoadTestsTagged("before", 0f);
        public static void RunRoadTestsSecond() => RunRoadTestsTagged("after_regen2", 1f);

        private static bool IsRoadDecor(string n) => n.StartsWith("Roads_Markings") || n.StartsWith("Roads_Details");
        private static bool IsRoadSurfaceName(string n) => n.StartsWith("Roads_") && !IsRoadDecor(n);

        private static readonly RaycastHit[] rtHits = new RaycastHit[32];

        /// <summary>Highest up-facing road surface and the terrain height under a point (NaN if absent).</summary>
        private static void ProbeColumn(Vector2 p, out float roadY, out float terrY)
        {
            roadY = float.NaN; terrY = float.NaN;
            float g = GroundY(p);
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, g + 9f, p.y), Vector3.down, rtHits, 22f, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = rtHits[i].collider;
                if (c is TerrainCollider) { if (float.IsNaN(terrY) || rtHits[i].point.y > terrY) terrY = rtHits[i].point.y; }
                else if (IsRoadSurfaceName(c.name) && rtHits[i].normal.y > 0.5f) { if (float.IsNaN(roadY) || rtHits[i].point.y > roadY) roadY = rtHits[i].point.y; }
            }
        }

        private static void RunRoadTestsTagged(string tag, float fillets)
        {
            EditorSceneManager.OpenScene(ScenePath);
            map = OsmMap.Load();
            terrain = Object.FindFirstObjectByType<Terrain>();
            root = GameObject.Find("Merlischachen").transform;
            var gas = GameObject.Find("Rigiblick_Tankstelle");
            if (gas) { gasSite = new Vector2(gas.transform.position.x, gas.transform.position.z); var gf = gas.transform.forward; gasToRoad = new Vector2(gf.x, gf.z).normalized; gasSiteFound = true; }
            var info = AssetDatabase.LoadAssetAtPath<PhoneMapInfo>(MapDir + "/PhoneMapInfo.asset");
            homeDoorXZ = info != null ? info.home : (Vector2?)null;
            roundRoadCorners = true; vehicularDegree = null; rawVehicular = null;
            filletScale = fillets;
            BuildSpace();
            CollectRoadSegments();
            foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsSortMode.None))
                if (mc.name.StartsWith("Roads_")) { var sm = mc.sharedMesh; mc.sharedMesh = null; mc.sharedMesh = sm; mc.enabled = false; mc.enabled = true; }
            Physics.SyncTransforms();

            var sw = System.Diagnostics.Stopwatch.StartNew();
            void Lap(string what) { Debug.Log($"[RoadTests:{tag}] phase {what}: {sw.Elapsed.TotalSeconds:F1} s"); sw.Restart(); }
            Lap("setup");
            var inner = map.DemRect; inner.xMin += 30; inner.yMin += 30; inner.xMax -= 30; inner.yMax -= 30;
            bool Skip(Vector2 p) => !inner.Contains(p) || InReserved(p, 2f) || ApronSdf(p) < 1.5f;
            var results = new List<RoadTestResult>();
            RoadTestResult T(string name) { var r = new RoadTestResult { name = name }; results.Add(r); return r; }
            Vector3 V(Vector2 p, float y) => new Vector3(p.x, float.IsNaN(y) ? GroundY(p) : y, p.y);

            // ------------------------------------------------------------ lattice over every designed surface (0.5 m)
            var tHole = T("Missing surface (designed road area with no road mesh / collider under it)");
            var tSide = T("Sidewalk gaps (sidewalk band with no surface)");
            var tClip = T("Terrain clipping (ground above the road surface)");
            var tKink = T("Surface continuity on carriageways (step or kink between neighbouring 0.5 m samples)");
            var tKinkWalk = T("Surface continuity on footpaths and tracks");
            const float L = 0.5f;
            var pavedY = new Dictionary<(int, int), float>(); var walkY = new Dictionary<(int, int), float>();
            (int, int) Key(int ix, int iz) => (ix, iz);
            var driveSamples = new List<(Vector2 p, float y)>();
            foreach (var cell in netNear)
            {
                var cc = new Vector2((cell.Item1 + 0.5f) * NearCell, (cell.Item2 + 0.5f) * NearCell);
                if (Fields(cc).Any > 7f) continue;
                int ix0 = Mathf.RoundToInt(cell.Item1 * NearCell / L), iz0 = Mathf.RoundToInt(cell.Item2 * NearCell / L), per = Mathf.RoundToInt(NearCell / L);
                for (int a = 0; a < per; a++)
                for (int b = 0; b < per; b++)
                {
                    int ix = ix0 + a, iz = iz0 + b;
                    var p = new Vector2(ix * L, iz * L);
                    if (Skip(p)) continue;
                    var f = Fields(p);
                    bool paved = f.paved < -0.15f, walk = !paved && f.paved > 0.15f && f.Walk < -0.15f, side = !paved && !walk && f.paved > 0.15f && f.side < -0.15f;
                    if (!paved && !walk && !side) continue;
                    ProbeColumn(p, out float ry, out float ty);
                    if (side) { tSide.checkedCount++; if (float.IsNaN(ry)) tSide.Add(V(p, ty), "no sidewalk surface"); continue; }
                    tHole.checkedCount++; tClip.checkedCount++;
                    if (float.IsNaN(ry)) { tHole.Add(V(p, ty), paved ? "carriageway" : "path"); continue; }
                    if (!float.IsNaN(ty) && ty > ry + 0.01f) tClip.Add(V(p, ty), $"ground {ty - ry:F2} m above the {(paved ? "asphalt" : "path")}");
                    if (f.paved < -0.25f) { pavedY[Key(ix, iz)] = ry; if (f.paved < -0.35f && (ix & 1) == 0 && (iz & 1) == 0) driveSamples.Add((p, ry)); }
                    else if (walk && f.Walk < -0.25f && f.steps > 0.3f && f.main > 4f) walkY[Key(ix, iz)] = ry;
                }
            }
            void Continuity(Dictionary<(int, int), float> ys, RoadTestResult t, float kink, float step)
            {
                foreach (var kv in ys)
                {
                    int ix = kv.Key.Item1, iz = kv.Key.Item2;
                    float y0 = kv.Value;
                    foreach (var (dx, dz) in new[] { (1, 0), (0, 1) })
                    {
                        if (!ys.TryGetValue(Key(ix + dx, iz + dz), out float yp)) continue;
                        t.checkedCount++;
                        var p = new Vector2(ix * L, iz * L);
                        if (Mathf.Abs(yp - y0) > step) { t.Add(V(p, y0), $"step of {Mathf.Abs(yp - y0):F2} m in 0.5 m"); continue; }
                        if (ys.TryGetValue(Key(ix - dx, iz - dz), out float ym) && Mathf.Abs(ym - 2 * y0 + yp) > kink)
                            t.Add(V(p, y0), $"kink of {Mathf.Abs(ym - 2 * y0 + yp):F2} m across 1 m");
                    }
                }
            }
            Lap("lattice");
            Continuity(pavedY, tKink, 0.03f, 0.125f);
            Continuity(walkY, tKinkWalk, 0.05f, 0.2f);

            // ------------------------------------------------------------ mesh integrity + seams
            var tMesh = T("Mesh integrity (degenerate / upside-down triangles, invalid vertices)");
            var tSeam = T("Open seams inside the road area (mesh edges with no neighbour triangle)");
            var tCol = T("Collider continuity (road surface mesh without an identical, enabled MeshCollider)");
            var edges = new Dictionary<(long, long), int>(); var edgeMid = new Dictionary<(long, long), Vector3>(); var edgeInfo = new Dictionary<(long, long), string>();
            long tris = 0;
            long Q(Vector3 v) => ((long)Mathf.RoundToInt(v.x * 250f) & 0x1fffff) | (((long)Mathf.RoundToInt(v.z * 250f) & 0x1fffff) << 21) | (((long)Mathf.RoundToInt(v.y * 250f) & 0x1fffff) << 42);
            foreach (var mf in Object.FindObjectsByType<MeshFilter>(FindObjectsSortMode.None))
            {
                if (!IsRoadSurfaceName(mf.name)) continue;
                var m = mf.sharedMesh;
                tCol.checkedCount++;
                var mc = mf.GetComponent<MeshCollider>();
                if (m == null) { tMesh.Add(mf.transform.position, mf.name + ": no mesh"); continue; }
                if (mc == null || !mc.enabled || mc.sharedMesh != m) tCol.Add(mf.transform.position, mf.name + (mc == null ? ": no MeshCollider" : ": collider differs from the visible mesh"));
                var v = m.vertices; var tr = mf.transform;
                for (int i = 0; i < v.Length; i++) { v[i] = tr.TransformPoint(v[i]); if (float.IsNaN(v[i].x + v[i].y + v[i].z) || float.IsInfinity(v[i].x + v[i].y + v[i].z)) tMesh.Add(tr.position, mf.name + ": invalid vertex"); }
                for (int s = 0; s < m.subMeshCount; s++)
                {
                    var t = m.GetTriangles(s);
                    for (int i = 0; i < t.Length; i += 3)
                    {
                        tris++; tMesh.checkedCount++;
                        Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                        var nrm = Vector3.Cross(b - a, c - a); float area = nrm.magnitude * 0.5f;
                        if (area < 1e-7f) { tMesh.Add(a, mf.name + ": degenerate triangle"); continue; }
                        nrm /= area * 2f;
                        if (nrm.y < -0.3f && area > 0.15f && !IsBoxBottom(v, t, i)) { tMesh.Add(a, mf.name + ": triangle faces down"); continue; }
                        if (nrm.y < 0.5f) continue;
                        long qa = Q(a), qb = Q(b), qc = Q(c);
                        foreach (var (e0, e1, pm) in new[] { (qa, qb, (a + b) * 0.5f), (qb, qc, (b + c) * 0.5f), (qc, qa, (c + a) * 0.5f) })
                        {
                            var k = e0 < e1 ? (e0, e1) : (e1, e0);
                            edges[k] = edges.TryGetValue(k, out int cnt) ? cnt + 1 : 1;
                            edgeMid[k] = pm; edgeInfo[k] = mf.name + " sub " + s;
                        }
                    }
                }
            }
            foreach (var kv in edges)
            {
                tSeam.checkedCount++;
                if (kv.Value != 1) continue;
                var pm = edgeMid[kv.Key]; var p2 = new Vector2(pm.x, pm.z);
                if (Skip(p2)) continue;
                var f = Fields(p2);
                // an open edge is only a defect if it lies well inside one surface (not on its designed outline, not at a kerb)
                bool deepPaved = f.paved < -0.3f, deepWalk = f.paved > 0.5f && f.side > 0.3f && f.Walk < -0.3f;
                if (deepPaved || deepWalk) tSeam.Add(pm, (deepPaved ? "seam inside a carriageway" : "seam inside a path") + $" [{edgeInfo[kv.Key]}; paved {f.paved:F2} side {f.side:F2} gravel {f.gravel:F2} foot {f.foot:F2} steps {f.steps:F2}]");
            }

            Lap("mesh");
            // ------------------------------------------------------------ elevation anomalies along every vehicle road
            var tBump = T("Elevation anomalies on vehicle roads (pitch change > 0.10 m over 2+2 m, or grade > 25 %)");
            int bumps16 = 0, bumps06 = 0;
            foreach (var rw in roadNet)
            {
                if (rw.rank < 2) continue;
                var line = ResampleEven(rw.pts, 1f);
                var ys = new float[line.Count];
                for (int i = 0; i < line.Count; i++)
                {
                    ys[i] = float.NaN;
                    if (Skip(line[i])) continue;
                    ProbeColumn(line[i], out float ry, out _);
                    ys[i] = ry;
                }
                for (int i = 2; i + 2 < line.Count; i++)
                {
                    if (float.IsNaN(ys[i - 2]) || float.IsNaN(ys[i]) || float.IsNaN(ys[i + 2])) continue;
                    tBump.checkedCount++;
                    float d2 = Mathf.Abs(ys[i - 2] - 2 * ys[i] + ys[i + 2]);
                    float grade = Mathf.Abs(ys[i + 2] - ys[i]) / 2f;
                    if (d2 > 0.16f) bumps16++;
                    if (d2 > 0.06f) bumps06++;
                    if (d2 > 0.10f) tBump.Add(V(line[i], ys[i]), $"{rw.hw}: pitch change {d2:F2} m");
                    else if (grade > 0.25f) tBump.Add(V(line[i], ys[i]), $"{rw.hw}: grade {grade * 100f:F0} %");
                }
            }
            tBump.detail = $"same data at other thresholds: > 0.16 m (old validator): {bumps16}; > 0.06 m: {bumps06}";

            Lap("bumps");
            // ------------------------------------------------------------ intersections
            var tJunc = T("Intersection connectivity (junctions where a road arm has a gap or a step within 6 m)");
            {
                var nodeWays = new Dictionary<long, List<RoadWay>>();
                foreach (var rw in roadNet) foreach (var nd in rw.w.nodes.Distinct()) { if (!nodeWays.TryGetValue(nd, out var l)) nodeWays[nd] = l = new List<RoadWay>(); l.Add(rw); }
                foreach (var kv in nodeWays)
                {
                    if (kv.Value.Count < 2 || !map.TryNodeXZ(kv.Key, out var J) || Skip(J)) continue;
                    if (Fields(J).Any > -0.1f) continue;
                    tJunc.checkedCount++;
                    string fail = null; Vector2 failP = J;
                    foreach (var rw in kv.Value)
                    {
                        int si = NearestIndex(rw.pts, J);
                        if ((rw.pts[si] - J).sqrMagnitude > 9f) continue;
                        float limit = rw.rank >= 2 ? 0.05f : rw.cls == ClsSteps ? 0.25f : 0.09f;
                        foreach (int dirSign in new[] { 1, -1 })
                        {
                            float prev = float.NaN; float walked = 0f; int i = si;
                            Vector2 cur = rw.pts[si];
                            while (walked < 6f)
                            {
                                int nx = i + dirSign; if (nx < 0 || nx >= rw.pts.Count) break;
                                var seg = rw.pts[nx] - rw.pts[i]; float sl = seg.magnitude; if (sl < 1e-3f) { i = nx; continue; }
                                // a stretch of this way that is not built by design (it runs through a building or
                                // duplicates the main-road sidewalk) has no surface of its own to check
                                if (rw.dead[Mathf.Min(i, nx)]) { walked += sl; prev = float.NaN; i = nx; continue; }
                                int steps = Mathf.Max(1, Mathf.CeilToInt(sl / 0.25f));
                                for (int s = 1; s <= steps && walked < 6f; s++)
                                {
                                    cur = rw.pts[i] + seg * ((float)s / steps); walked += sl / steps;
                                    if (Skip(cur) || Fields(cur).Any > -0.1f) { prev = float.NaN; continue; }
                                    ProbeColumn(cur, out float ry, out _);
                                    if (float.IsNaN(ry)) { var ff = Fields(cur); fail = fail ?? $"{rw.hw} arm: no surface {walked:F1} m from the junction [paved {ff.paved:F2} side {ff.side:F2} walk {ff.Walk:F2} steps {ff.steps:F2}]"; failP = cur; prev = float.NaN; continue; }
                                    if (!float.IsNaN(prev) && Mathf.Abs(ry - prev) > limit * (sl / steps / 0.25f)) { fail = fail ?? $"{rw.hw} arm: step of {Mathf.Abs(ry - prev):F2} m, {walked:F1} m from the junction"; failP = cur; }
                                    prev = ry;
                                }
                                i = nx;
                            }
                        }
                    }
                    if (fail != null) tJunc.Add(V(failP, float.NaN), fail);
                }
            }

            Lap("junctions");
            // ------------------------------------------------------------ street lamps
            var tLamp = T("Street lamps standing in a carriageway or on a footpath (whole base footprint)");
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "StreetLamp" && t.name != "StreetLamp_OSM") continue;
                tLamp.checkedCount++;
                var c = new Vector2(t.position.x, t.position.z);
                float worstPaved = 99f, worstWalk = 99f;
                for (int a = -1; a < 8; a++)
                {
                    var p = a < 0 ? c : c + new Vector2(Mathf.Cos(a * Mathf.PI / 4f), Mathf.Sin(a * Mathf.PI / 4f)) * 0.2f;
                    var f = Fields(p); worstPaved = Mathf.Min(worstPaved, f.paved); worstWalk = Mathf.Min(worstWalk, f.Walk);
                    if (f.side < 0f && f.main < 1.0f) worstWalk = Mathf.Min(worstWalk, -0.01f);     // front part of the sidewalk (walking space)
                }
                if (worstPaved < 0.1f) tLamp.Add(t.position, $"{t.name} {(worstPaved < 0 ? -worstPaved : 0):F2} m inside the carriageway (clearance {worstPaved:F2} m)");
                else if (worstWalk < 0f) tLamp.Add(t.position, $"{t.name} stands on a footpath / the walking part of the sidewalk");
            }

            // ------------------------------------------------------------ obstructions
            var tObs = T("Objects obstructing a carriageway (any collider in the driving space, 0.3-1.9 m above the asphalt)");
            var tObsWalk = T("Objects obstructing a footpath, track or sidewalk centre line");
            {
                var cols = new Collider[16];
                var seen = new HashSet<Transform>();
                Transform Owner(Collider c)
                {
                    var t = c.transform;
                    while (t.parent != null && t.parent != root && t.parent.parent != null && t.parent.parent != root) t = t.parent;
                    return t;
                }
                void Check(Vector2 p, float y, float r, float h0, float h1, RoadTestResult res)
                {
                    res.checkedCount++;
                    var b = new Vector3(p.x, y, p.y);
                    int n = Physics.OverlapCapsuleNonAlloc(b + Vector3.up * (h0 + r), b + Vector3.up * (h1 - r), r, cols, ~0, QueryTriggerInteraction.Ignore);
                    for (int i = 0; i < n; i++)
                    {
                        var c = cols[i];
                        if (c is TerrainCollider || c.name.StartsWith("Roads_") || c.name == "LakeBlocker") continue;
                        var o = Owner(c);
                        if (o.name == "PlayerScooter" || o.name == "Player") continue;
                        if (seen.Add(o)) res.Add(b, $"{ObjPath(c.transform)} ({o.name})");
                    }
                }
                foreach (var (p, y) in driveSamples) Check(p, y, 0.25f, 0.3f, 1.9f, tObs);
                seen.Clear();
                foreach (var rw in roadNet)
                {
                    if (rw.rank >= 2) continue;
                    var line = ResampleEven(rw.pts, 0.5f);
                    foreach (var p in line)
                    {
                        if (Skip(p)) continue;
                        var f = Fields(p); if (f.Walk > -0.1f || f.paved < 0.3f) continue;
                        ProbeColumn(p, out float ry, out _); if (float.IsNaN(ry)) continue;
                        Check(p, ry, 0.22f, 0.35f, 1.7f, tObsWalk);
                    }
                }
                foreach (var rw in roadNet)
                {
                    if (rw.rank != 5) continue;
                    var line = ResampleEven(rw.pts, 0.5f);
                    for (int i = 0; i < line.Count; i++)
                        foreach (float sd in new[] { 1f, -1f })
                        {
                            var p = line[i] + Normal(line, i) * sd * (rw.half + 0.9f);
                            if (Skip(p)) continue;
                            var f = Fields(p); if (f.side > -0.3f || f.paved < 0.3f) continue;
                            ProbeColumn(p, out float ry, out _); if (float.IsNaN(ry)) continue;
                            Check(p, ry, 0.22f, 0.35f, 1.7f, tObsWalk);
                        }
                }
            }

            Lap("lamps+obstructions");
            // ------------------------------------------------------------ scooter traversal of every vehicle road (same probes as the ride controller)
            var tRide = T("Scooter traversal of every vehicle road (wheel contact lost, wheel step > 9 cm per 0.25 m, or blocked)");
            {
                bool Wheel(Vector3 from, out float y)
                {
                    int n = Physics.RaycastNonAlloc(from, Vector3.down, rtHits, 6f, ~0, QueryTriggerInteraction.Ignore);
                    y = 0; float best = float.MaxValue; bool found = false;
                    for (int i = 0; i < n; i++)
                    {
                        if (rtHits[i].collider.name == "PlayerScooter" || rtHits[i].normal.y < 0.5f) continue;
                        if (rtHits[i].distance < best) { best = rtHits[i].distance; y = rtHits[i].point.y; found = true; }
                    }
                    return found;
                }
                int waysBad = 0;
                foreach (var rw in roadNet)
                {
                    if (rw.rank < 2) continue;
                    var line = ResampleEven(rw.pts, 0.25f);
                    float prevY = float.NaN; bool bad = false; float lastReport = -99f, arc = 0f;
                    for (int i = 1; i + 1 < line.Count; i++)
                    {
                        arc += 0.25f;
                        var p = line[i];
                        if (Skip(p) || Fields(p).paved > -0.3f) { prevY = float.NaN; continue; }
                        var d2 = (line[i + 1] - line[i - 1]).normalized; var fwd = new Vector3(d2.x, 0, d2.y);
                        ProbeColumn(p, out float ry, out _);
                        float baseY = float.IsNaN(ry) ? GroundY(p) : ry;
                        var pos = new Vector3(p.x, baseY, p.y);
                        tRide.checkedCount++;
                        string what = null;
                        bool hf = Wheel(pos + fwd * 0.66f + Vector3.up * 1.2f, out float yf), hr = Wheel(pos - fwd * 0.60f + Vector3.up * 1.2f, out float yr);
                        if (!hf || !hr) what = "no ground under a wheel";
                        else
                        {
                            float target = (yf * 0.60f + yr * 0.66f) / 1.26f;
                            if (!float.IsNaN(prevY) && Mathf.Abs(target - prevY) > 0.09f) what = $"wheel step of {Mathf.Abs(target - prevY):F2} m";
                            prevY = target;
                            int n = Physics.SphereCastNonAlloc(new Vector3(p.x, target + 0.7f, p.y), 0.28f, fwd, rtHits, 0.9f, ~0, QueryTriggerInteraction.Ignore);
                            for (int k = 0; k < n && what == null; k++)
                            {
                                if (rtHits[k].collider.name == "PlayerScooter" || rtHits[k].distance <= 0f || rtHits[k].normal.y > 0.55f) continue;
                                what = "blocked by " + ObjPath(rtHits[k].collider.transform);
                            }
                        }
                        if (what != null && arc - lastReport > 5f) { tRide.Add(pos, $"{rw.hw} way {rw.id}: {what}"); lastReport = arc; bad = true; }
                    }
                    if (bad) waysBad++;
                }
                tRide.detail = $"{waysBad} of {roadNet.Count(x => x.rank >= 2)} vehicle roads affected (events counted at most once per 5 m)";
            }

            Lap("traversal");
            // ------------------------------------------------------------ gas station entrance
            var tGas = T("Gas station entrance (sweeps from the main road onto the forecourt: gap, step > 3 cm per 10 cm, or obstacle)");
            if (gasSiteFound)
            {
                var side = new Vector2(gasToRoad.y, -gasToRoad.x);
                float maxSlope = 0f;
                for (float lx = -12f; lx <= 12.01f; lx += 1f)
                {
                    tGas.checkedCount++;
                    var from = gasSite + side * lx + gasToRoad * 9.5f;
                    NearestRoadPoint(from, out float dRoad, out _, k => k == "primary");
                    dRoad = Mathf.Min(dRoad, 40f);
                    string fail = null; Vector2 failP = from; float prev = float.NaN;
                    for (float s = 0f; s <= dRoad + 0.01f; s += 0.1f)
                    {
                        var p = from + gasToRoad * s;
                        float g = GroundY(p);
                        int n = Physics.RaycastNonAlloc(new Vector3(p.x, g + 6f, p.y), Vector3.down, rtHits, 14f, ~0, QueryTriggerInteraction.Ignore);
                        float top = float.NaN; bool terrTop = false;
                        for (int i = 0; i < n; i++)
                        {
                            if (rtHits[i].normal.y < 0.6f || rtHits[i].point.y > g + 2.5f) continue;
                            if (float.IsNaN(top) || rtHits[i].point.y > top) { top = rtHits[i].point.y; terrTop = rtHits[i].collider is TerrainCollider; }
                        }
                        if (float.IsNaN(top) || terrTop) { fail = fail ?? "bare ground (no paved surface) in the entrance"; failP = p; prev = float.NaN; continue; }
                        if (!float.IsNaN(prev))
                        {
                            maxSlope = Mathf.Max(maxSlope, Mathf.Abs(top - prev) / 0.1f);
                            if (Mathf.Abs(top - prev) > 0.03f) { fail = fail ?? $"step of {Mathf.Abs(top - prev):F2} m"; failP = p; }
                        }
                        prev = top;
                        foreach (var c in Physics.OverlapSphere(new Vector3(p.x, top + 1.15f, p.y), 0.85f, ~0, QueryTriggerInteraction.Ignore))
                        {
                            if (c is TerrainCollider || c.name.StartsWith("Roads_") || c.name == "PlayerScooter") continue;
                            fail = fail ?? "obstacle: " + ObjPath(c.transform); failP = p;
                        }
                    }
                    if (fail != null) tGas.Add(V(failP, float.NaN), $"sweep at {lx:+0;-0} m: {fail}");
                }
                tGas.detail = $"steepest 10 cm stretch in the entrance: {maxSlope * 100f:F0} %";
            }

            // ------------------------------------------------------------ report
            var sb = new StringBuilder();
            sb.AppendLine($"# Independent road tests ({tag}) - {System.DateTime.Now:yyyy-MM-dd HH:mm}");
            sb.AppendLine();
            sb.AppendLine($"{roadNet.Count} road and path ways, {tris} road triangles, junction corner model: {(fillets > 0 ? "rounded" : "plain widths")}.");
            sb.AppendLine();
            sb.AppendLine("| Test | Checked | Problems |");
            sb.AppendLine("|---|---|---|");
            foreach (var r in results) sb.AppendLine($"| {r.name} | {r.checkedCount} | **{r.problems}** |");
            sb.AppendLine();
            foreach (var r in results)
            {
                if (r.problems == 0 && r.detail == null) continue;
                sb.AppendLine($"## {r.name}: {r.problems}");
                if (r.detail != null) sb.AppendLine(r.detail);
                // group nearby spots into locations
                var locs = new List<(Vector3 p, string what, int n)>();
                foreach (var s in r.spots)
                {
                    int k = locs.FindIndex(l => (l.p - s.p).sqrMagnitude < 12f * 12f);
                    if (k < 0) locs.Add((s.p, s.what, 1)); else locs[k] = (locs[k].p, locs[k].what, locs[k].n + 1);
                }
                if (r.problems > 0) sb.AppendLine($"{locs.Count}{(r.problems > r.spots.Count ? "+" : "")} locations:");
                foreach (var l in locs.OrderByDescending(l => l.n).Take(60)) sb.AppendLine($"- ({l.p.x:F1}, {l.p.y:F1}, {l.p.z:F1}) x{l.n}: {l.what}");
                sb.AppendLine();
            }
            Directory.CreateDirectory(ValidationDir);
            File.WriteAllText(Path.Combine(ValidationDir, $"roadtests_{tag}.md"), sb.ToString());
            Debug.Log($"[RoadTests:{tag}] " + string.Join("; ", results.Select(r => $"{r.name.Split('(')[0].Trim()}: {r.problems}")));
            Debug.Log($"[RoadTests:{tag}] TOTAL {results.Sum(r => r.problems)} problems in {results.Count} tests");
            filletScale = 1f;
        }
    }
}
