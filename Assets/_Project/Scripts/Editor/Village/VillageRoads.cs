using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using static NightShift.EditorTools.BuildKit;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Roads of the village. The network model lives in VillageRoadNet (where the roads are), the heights in
    /// VillageRoadProfile (one design height field), the surface mesh in VillageRoadSurface and the terrain shaping
    /// in VillageRoadTerrain. This file puts them together and adds what lies ON the surface: Swiss road markings,
    /// zebra crossings, give-way teeth, drain grates, and the railway with rails set flush into the roads it crosses.
    /// </summary>
    public static partial class VillageBuilder
    {
        private static float RoadWidth(string hw)
        {
            switch (hw)
            {
                case "primary": return 7.0f;
                case "secondary": case "tertiary": return 6.0f;
                case "residential": case "unclassified": return 4.8f;
                case "living_street": return 4.0f;
                case "service": return 3.4f;
                case "track": return 2.8f;
                case "steps": return 1.4f;
                case "footway": case "path": case "pedestrian": case "cycleway": return 1.6f;
                case "platform": return 0f;
                default: return 3f;
            }
        }

        /// <summary>Road centre segments (rounded corners, as built) for site selection / navigation. Runs before any terrain shaping.</summary>
        private static void CollectRoadSegments()
        {
            roadSegments.Clear();
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || RoadWidth(hw) <= 0f) continue;
                var pts = WayLine(w);
                for (int i = 0; i + 1 < pts.Count; i++) roadSegments.Add((pts[i], pts[i + 1], hw));
            }
        }

        private static void BuildRoads()
        {
            var asphalt = PBRKit.Get("PBR_AsphaltWet", "Asphalt", Color.white, 1f);   // the surface mesh UVs are already in tiles (3 m)
            var asphaltOld = PBRKit.Get("PBR_AsphaltPatched", "Asphalt", new Color(1.25f, 1.22f, 1.18f), 0.9f, 0.85f);
            RoadMacroDetail(asphalt); RoadMacroDetail(asphaltOld);
            var gravel = PBRKit.Get("PBR_GravelPath", "Gravel", Color.white, 2f);
            var paving = PBRKit.Get("PBR_SidewalkAsphalt", "AsphaltFine", Color.white, 1f);
            var steps = PBRKit.Get("PBR_ConcreteSteps", "Concrete", Color.white, 1f / 2f);
            var marking = PBRKit.Get("PBR_RoadMarkingWhite", "PaintedMetal", new Color(0.85f, 0.85f, 0.82f), 1f, 0.7f);
            var yellow = PBRKit.Get("PBR_RoadMarkingYellow", "PaintedMetal", new Color(0.95f, 0.75f, 0.1f), 1f, 0.7f);
            var curb = PBRKit.Get("PBR_CurbGranite", "Granite", Color.white, 1f / 0.6f);
            var soil = PBRKit.Get("PBR_RoadEdgeSoil", "Soil", Color.white, 1f);
            var grate = PBRKit.Get("PBR_DrainGrate", "PaintedMetal", new Color(0.12f, 0.12f, 0.12f), 3f, 0.6f, 0.8f);

            foreach (var old in new[] { "Main", "Streets", "Service", "Paths", "Markings", "Details" }) AssetDatabase.DeleteAsset($"{ModelDir}/Roads_{old}.asset");
            var roads = new GameObject("Roads").transform;
            roads.SetParent(root, false);
            var details = new MeshBuilder(); var marks = new MeshBuilder(); var walls = new MeshBuilder();
            var wallConcrete = PBRKit.Get("PBR_RetainingWall", "Concrete", new Color(0.82f, 0.81f, 0.78f), 1f, 0.75f);

            BuildRoadSurface(roads, new[] { asphalt, asphaltOld, curb, paving, gravel, paving, steps }, new[] { 3f, 3f, 0.6f, 2f, 2f, 2f, 2f }, curb, soil, details, wallConcrete, walls);

            int mouths = 0, grates = 0, teeth = 0;
            foreach (var m in roadNet) if (m.rank == 5) MainRoadMarkings(m, marks, details, marking, grate, soil, ref mouths, ref grates);

            // Swiss pedestrian crossings: yellow bars along the direction of travel
            foreach (var z in zebras)
            {
                var seg = new List<Vector2> { z.p - z.dir * 2f, z.p - z.dir * 1f, z.p, z.p + z.dir * 1f, z.p + z.dir * 2f };
                for (float off = -z.main.half + 0.5f; off <= z.main.half - 0.45f; off += 1.0f)
                    Ribbon(marks, yellow, seg, off, 0.5f, null, 0.014f, 1f, true);
            }

            // give-way teeth ("Kein Vortritt") where a side street meets the main road
            foreach (var b in roadNet)
            {
                if (b.rank < 2 || b.rank == 5) continue;
                float prev = Fields(b.pts[0]).main;
                for (int k = 1; k < b.pts.Count; k++)
                {
                    float cur = Fields(b.pts[k]).main;
                    const float at = 0.9f;
                    if ((prev - at) * (cur - at) < 0f && Mathf.Min(prev, cur) < 90f)
                    {
                        var c = Vector2.Lerp(b.pts[k - 1], b.pts[k], (at - prev) / (cur - prev));
                        var away = (b.pts[k] - b.pts[k - 1]).normalized * (cur > prev ? 1f : -1f);     // away from the main road
                        if (ApronSdf(c) > 3f && !InReserved(c, 2f))
                        {
                            var across = new Vector2(-away.y, away.x);
                            for (float off = -b.half + 0.45f; off <= b.half - 0.44f; off += 0.7f)
                            {
                                Vector2 p0 = c + across * (off - 0.25f), p1 = c + across * (off + 0.25f), tip = c + across * off + away * 0.7f;
                                Vector3 Up(Vector2 q) => new Vector3(q.x, DesignTop(q) + 0.012f, q.y);
                                marks.TriUp(marking, Up(p0), Up(p1), Up(tip), Vector2.zero, Vector2.right * 0.5f, Vector2.one * 0.5f, Vector3.up, Vector3.up, Vector3.up);
                                teeth++;
                            }
                        }
                    }
                    prev = cur;
                }
            }
            Debug.Log($"[Night Shift] Roads: {roadNet.Count} ways as one surface, {zebras.Count} pedestrian crossings, {mouths} side-street mouths with guide lines, {teeth} give-way teeth, {grates} drain grates.");

            foreach (var (name, mb, shadows) in new[] { ("Roads_Markings", marks, false), ("Roads_Details", details, false) })
            {
                if (mb.IsEmpty) continue;
                var mesh = mb.ToMesh(name, out var mats);
                AssetDatabase.DeleteAsset($"{ModelDir}/{name}.asset");
                AssetDatabase.CreateAsset(mesh, $"{ModelDir}/{name}.asset");
                var go = new GameObject(name);
                go.transform.SetParent(roads, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>(); mr.sharedMaterials = mats;
                if (!shadows) mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
            }
            if (!walls.IsEmpty)
            {   // not named "Roads_...": a wall is no surface to drive or walk on
                var mesh = walls.ToMesh("RetainingWalls", out var mats);
                AssetDatabase.DeleteAsset($"{ModelDir}/RetainingWalls.asset");
                AssetDatabase.CreateAsset(mesh, $"{ModelDir}/RetainingWalls.asset");
                var go = new GameObject("RetainingWalls");
                go.transform.SetParent(roads, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
            }
        }

        /// <summary>Luzernerstrasse: dashed centre line, solid edge lines along the kerb, dashed guide lines across
        /// side-street mouths, drain grates in the gutter.</summary>
        private static void MainRoadMarkings(RoadWay m, MeshBuilder marks, MeshBuilder details, Material marking, Material grate, Material soil, ref int mouths, ref int grates)
        {
            var line = ResampleEven(m.pts, 1f);
            Dashes(marks, marking, line, 0f, 0.12f, 0.012f, 3f, 6f, true);            // centre line: 3 m dash / 6 m gap
            foreach (float side in new[] { 1f, -1f })
            {
                // 0 = kerb beside the road, 1 = a side street opens here, 2 = the station driveway
                var kind = new int[line.Count];
                for (int i = 0; i < line.Count; i++)
                {
                    var q = line[i] + Normal(line, i) * side * (m.half + 0.4f);
                    kind[i] = ApronSdf(q) < 0f ? 2 : PavedSdf(q) < 0f ? 1 : 0;
                }
                int start = 0;
                for (int i = 1; i <= line.Count; i++)
                {
                    if (i < line.Count && kind[i] == kind[start]) continue;
                    var run = line.GetRange(start, Mathf.Min(i + 1, line.Count) - start);
                    if (run.Count >= 2)
                    {
                        float off = side * (m.half - 0.35f);
                        if (kind[start] == 0)
                        {
                            Ribbon(marks, marking, run, off, 0.12f, null, 0.012f, 4f, true);
                            float acc = 12f;
                            for (int k = 1; k < run.Count - 1; k++)
                            {
                                acc += Vector2.Distance(run[k - 1], run[k]);
                                if (acc < 24f) continue;
                                acc = 0f;
                                var gp = run[k] + Normal(run, k) * side * (m.half - 0.3f);
                                var d = (run[k + 1] - run[k - 1]).normalized;
                                float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg - 90f;
                                var gy = new Vector3(gp.x, DesignTop(gp) + 0.004f, gp.y);
                                details.Box(grate, gy, new Vector3(0.55f, 0.012f, 0.38f), yaw, 0.25f);
                                for (int b = -3; b <= 3; b++)
                                    details.Box(soil, gy + Quaternion.Euler(0, yaw, 0) * new Vector3(b * 0.07f, 0.004f, 0), new Vector3(0.025f, 0.006f, 0.3f), yaw, 0.25f);
                                grates++;
                            }
                        }
                        else if (kind[start] == 1) { Dashes(marks, marking, run, off, 0.15f, 0.012f, 1f, 1f, true); mouths++; }
                    }
                    start = i;
                }
            }
        }

        /// <summary>Large-scale variation on top of the 3 m asphalt tile (patched areas, darker wheel paths, wet patches) so
        /// the road does not read as one repeating texture. Uses the Standard shader's detail slot.</summary>
        private static void RoadMacroDetail(Material m)
        {
            var tex = PBRKit.MacroTexture("AsphaltMacro");
            m.SetTexture("_DetailAlbedoMap", tex);
            m.SetTextureScale("_DetailAlbedoMap", new Vector2(1f / 6f, 1f / 6f));   // in mesh UV units (3 m): one macro tile = 18 m
            m.SetTexture("_DetailMask", null);
            m.EnableKeyword("_DETAIL_MULX2");
            EditorUtility.SetDirty(m);
        }

        private static void BuildRailway()
        {
            var ballast = Mat("RailBallast", new Color(0.3f, 0.28f, 0.26f), 0.5f, 0.1f, 0.5f);
            var rail = Mat("RailSteel", new Color(0.35f, 0.32f, 0.3f), 0.3f, 0.7f);
            var sleeper = Mat("RailSleeperConcrete", new Color(0.4f, 0.4f, 0.38f), 0.4f, 0.2f);
            var platform = Mat("PlatformConcrete", new Color(0.4f, 0.4f, 0.39f), 0.45f, 0.35f, 0.5f);
            var edge = Mat("PlatformEdgeWhite", new Color(0.8f, 0.8f, 0.75f), 0.3f, 0.4f);
            var mb = new MeshBuilder();
            // Level crossings: where the track meets a road or path, the ballast and sleepers sink under the surface and
            // the rails run flush in the asphalt (grooved rail), so nothing stands up in the carriageway.
            System.Func<Vector2, float, float> railY = (v, lift) =>
            {
                float g = GroundY(v) + lift;
                if (!NearNet(v)) return g;
                float f = SStep(0.3f, 4.3f, Fields(v).Any);
                if (f >= 1f) return g;
                return Mathf.Lerp(SurfaceTop(v) + (lift > 0.3f ? 0.004f + lift * 0.01f : -0.04f), g, f);
            };
            foreach (var w in map.Ways)
            {
                string rw = w.Tag("railway");
                if (rw == null) continue;
                var pts = map.WayXZ(w);
                if (pts.Count < 2) continue;
                if (rw == "rail")
                {
                    var line = Resample(pts, 1f);
                    ribbonY = railY;
                    Ribbon(mb, ballast, line, 0, 3.4f, 0.15f, 3f);
                    Dashes(mb, sleeper, line, 0, 2.4f, 0.2f, 0.25f, 0.4f);
                    Ribbon(mb, rail, line, 0.72f, 0.08f, 0.32f, 3f);
                    Ribbon(mb, rail, line, -0.72f, 0.08f, 0.32f, 3f);
                    ribbonY = null;
                }
                else if (rw == "platform")
                {
                    // where a footpath leads onto or across the platform it ramps down to the path (no 55 cm wall in the way)
                    var line = Resample(pts, 1f);
                    ribbonY = railY;
                    Ribbon(mb, platform, line, 0, 3.2f, 0.55f, 4f);
                    Ribbon(mb, edge, line, 1.45f, 0.3f, 0.56f, 4f);
                    CurbFace(mb, platform, line, 1.6f, 0.0f, 0.55f, -1f);   // platform edges face outward
                    CurbFace(mb, platform, line, -1.6f, 0.0f, 0.55f, 1f);
                    ribbonY = null;
                }
            }
            var mesh = mb.ToMesh("Railway", out var mats);
            AssetDatabase.CreateAsset(mesh, ModelDir + "/Railway.asset");
            var go = new GameObject("Railway (SBB Luzern-Küssnacht)");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            go.AddComponent<MeshCollider>().sharedMesh = mesh;
            GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic);
        }

        // ------------------------------------------------------------------ polyline + ribbon helpers

        private static int NearestIndex(List<Vector2> l, Vector2 p)
        {
            int best = 0; float bd = float.MaxValue;
            for (int i = 0; i < l.Count; i++) { float d = (l[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        /// <summary>Points every <paramref name="step"/> metres of arc length (corners are cut by at most a few cm), plus the end point.</summary>
        public static List<Vector2> ResampleEven(List<Vector2> pts, float step)
        {
            var o = new List<Vector2> { pts[0] };
            float carry = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float len = Vector2.Distance(pts[i], pts[i + 1]);
                if (len < 1e-4f) continue;
                float t = step - carry;
                while (t <= len) { o.Add(Vector2.Lerp(pts[i], pts[i + 1], t / len)); t += step; }
                carry = len - (t - step);
            }
            var last = pts[pts.Count - 1];
            if ((o[o.Count - 1] - last).sqrMagnitude > 0.25f) o.Add(last); else o[o.Count - 1] = last;
            if (o.Count < 2) o.Add(last);
            return o;
        }

        public static List<Vector2> Resample(List<Vector2> pts, float step)
        {
            var o = new List<Vector2> { pts[0] };
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float len = Vector2.Distance(pts[i], pts[i + 1]);
                if (len < 1e-4f) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(len / step));
                for (int k = 1; k <= n; k++) o.Add(Vector2.Lerp(pts[i], pts[i + 1], (float)k / n));
            }
            return o;
        }

        private static Vector2 Normal(List<Vector2> l, int i)
        {
            Vector2 a = l[Mathf.Max(0, i - 1)], b = l[Mathf.Min(l.Count - 1, i + 1)];
            Vector2 d = (b - a).normalized;
            return new Vector2(-d.y, d.x); // left of travel direction
        }

        /// <summary>Overrides the height of ribbon vertices while set (xz, lift) -> world y.</summary>
        private static System.Func<Vector2, float, float> ribbonY;

        private static void Ribbon(MeshBuilder mb, Material m, List<Vector2> line, float offset, float width, float lift, float uvLen)
            => Ribbon(mb, m, line, offset, width, null, lift, uvLen);

        /// <summary>
        /// Strip along a polyline, laterally offset. Off the roads every vertex is draped on the terrain; with
        /// <paramref name="onRoad"/> it lies on the design surface of the road (markings). Fold guard: on the inside of a
        /// bend tighter than the strip's half-width the edge is held in place instead of running backwards.
        /// </summary>
        private static void Ribbon(MeshBuilder mb, Material m, List<Vector2> line, float offset, float width, float[] lifts, float lift, float uvLen, bool onRoad = false)
        {
            int n = line.Count; if (n < 2) return;
            var L = new Vector2[n]; var R = new Vector2[n];
            for (int i = 0; i < n; i++)
            {
                var nr = Normal(line, i); var c = line[i] + nr * offset;
                L[i] = c + nr * (width / 2); R[i] = c - nr * (width / 2);
            }
            for (int i = 1; i < n; i++)
            {
                var td = (line[Mathf.Min(i + 1, n - 1)] - line[i - 1]).normalized;
                if (Vector2.Dot(L[i] - L[i - 1], td) < 0.005f) L[i] = L[i - 1];
                if (Vector2.Dot(R[i] - R[i - 1], td) < 0.005f) R[i] = R[i - 1];
            }
            int cols = Mathf.Max(1, Mathf.CeilToInt(width / 2.5f));
            float uw = width / uvLen;
            float dist = 0f;
            Vector3 Y(Vector2 v, float lf) => new Vector3(v.x, ribbonY != null ? ribbonY(v, lf) : (onRoad ? DesignTop(v) : GroundY(v)) + lf, v.y);
            Vector3 Nrm(Vector2 v) => onRoad ? Vector3.up : GroundNormal(v);
            for (int i = 0; i + 1 < n; i++)
            {
                float seg = Vector2.Distance(line[i], line[i + 1]);
                float v0 = dist / uvLen, v1 = (dist + seg) / uvLen;
                dist += seg;
                float lf0 = lifts != null ? lifts[i] : lift, lf1 = lifts != null ? lifts[i + 1] : lift;
                for (int k = 0; k < cols; k++)
                {
                    float fa = (float)k / cols, fb = (float)(k + 1) / cols;      // 0 = left edge, 1 = right edge
                    Vector2 la = Vector2.Lerp(L[i], R[i], fa), lb = Vector2.Lerp(L[i + 1], R[i + 1], fa), ra = Vector2.Lerp(L[i], R[i], fb), rb = Vector2.Lerp(L[i + 1], R[i + 1], fb);
                    bool lSame = (la - lb).sqrMagnitude < 1e-6f, rSame = (ra - rb).sqrMagnitude < 1e-6f;
                    if (lSame && rSame) continue;
                    if (lSame || rSame)
                    {   // collapsed edge on the inside of a bend: one triangle, never a zero-area one
                        if (lSame) mb.TriUp(m, Y(ra, lf0), Y(la, lf0), Y(rb, lf1), new Vector2(uw * fb, v0), new Vector2(uw * fa, v0), new Vector2(uw * fb, v1), Nrm(ra), Nrm(la), Nrm(rb));
                        else mb.TriUp(m, Y(ra, lf0), Y(la, lf0), Y(lb, lf1), new Vector2(uw * fb, v0), new Vector2(uw * fa, v0), new Vector2(uw * fa, v1), Nrm(ra), Nrm(la), Nrm(lb));
                        continue;
                    }
                    mb.QuadN(m, Y(ra, lf0), Y(la, lf0), Y(lb, lf1), Y(rb, lf1), Nrm(ra), Nrm(la), Nrm(lb), Nrm(rb),
                        new Vector2(uw * fb, v0), new Vector2(uw * fa, v0), new Vector2(uw * fa, v1), new Vector2(uw * fb, v1));
                }
            }
        }

        private static bool SegIntersect(Vector2 p1, Vector2 p2, Vector2 q1, Vector2 q2, out Vector2 hit)
        {
            hit = default;
            Vector2 r = p2 - p1, s = q2 - q1;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-6f) return false;
            Vector2 qp = q1 - p1;
            float t = (qp.x * s.y - qp.y * s.x) / den, u = (qp.x * r.y - qp.y * r.x) / den;
            if (t < 0 || t > 1 || u < 0 || u > 1) return false;
            hit = p1 + r * t;
            return true;
        }

        private static void Dashes(MeshBuilder mb, Material m, List<Vector2> line, float offset, float width, float lift, float dash, float gap, bool onRoad = false)
        {
            float t = 0f; bool on = true; float next = dash;
            var seg = new List<Vector2>();
            for (int i = 0; i + 1 < line.Count; i++)
            {
                float len = Vector2.Distance(line[i], line[i + 1]);
                if (len < 1e-4f) continue;
                float s = 0f;
                while (s < len)
                {
                    float take = Mathf.Min(len - s, next - t);
                    if (on) seg.Add(Vector2.Lerp(line[i], line[i + 1], s / len));
                    s += take; t += take;
                    if (t >= next - 1e-4f)
                    {
                        if (on)
                        {
                            seg.Add(Vector2.Lerp(line[i], line[i + 1], s / len));
                            if (seg.Count >= 2) Ribbon(mb, m, seg, offset, width, null, lift, 1f, onRoad);
                            seg = new List<Vector2>();
                        }
                        on = !on; t = 0f; next = on ? dash : gap;
                    }
                }
            }
        }

        /// <summary>Vertical face along a polyline standing on the terrain (platform edges), facing toward -side * normal.</summary>
        private static void CurbFace(MeshBuilder mb, Material m, List<Vector2> line, float offset, float liftBottom, float liftTop, float side)
        {
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i] + Normal(line, i) * offset, b = line[i + 1] + Normal(line, i + 1) * offset;
                if (Vector2.Dot(b - a, line[i + 1] - line[i]) <= 0.001f) continue;       // inside of a tight bend: hidden, skip instead of folding
                float ga = GroundY(a), gb = GroundY(b);
                float ta = ribbonY != null ? ribbonY(a, liftTop) : ga + liftTop, tb = ribbonY != null ? ribbonY(b, liftTop) : gb + liftTop;
                if (ta - ga < 0.03f && tb - gb < 0.03f) continue;        // ramped down to a path: nothing to face
                Vector3 aB = new Vector3(a.x, Mathf.Min(ga + liftBottom, ta - 0.05f), a.y), aT = new Vector3(a.x, ta, a.y);
                Vector3 bB = new Vector3(b.x, Mathf.Min(gb + liftBottom, tb - 0.05f), b.y), bT = new Vector3(b.x, tb, b.y);
                if (side > 0) mb.Quad(m, aB, aT, bT, bB, Vector2.zero, Vector2.up * 0.1f, new Vector2(1, 0.1f), Vector2.right);
                else mb.Quad(m, bB, bT, aT, aB, Vector2.zero, Vector2.up * 0.1f, new Vector2(1, 0.1f), Vector2.right);
            }
        }

        /// <summary>Closest point on any road (optionally of given kinds) to p.</summary>
        public static Vector2 NearestRoadPoint(Vector2 p, out float distance, out Vector2 roadDir, System.Predicate<string> kindFilter = null)
        {
            distance = float.MaxValue; var best = p; roadDir = Vector2.right;
            foreach (var (a, b, kind) in roadSegments)
            {
                if (kindFilter != null && !kindFilter(kind)) continue;
                Vector2 ab = b - a; float l2 = ab.sqrMagnitude; if (l2 < 1e-6f) continue;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                var q = a + ab * t; float d = Vector2.Distance(p, q);
                if (d < distance) { distance = d; best = q; roadDir = ab.normalized; }
            }
            return best;
        }
    }
}
