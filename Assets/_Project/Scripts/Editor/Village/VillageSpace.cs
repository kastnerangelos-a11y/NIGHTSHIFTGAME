using System.Collections.Generic;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Road-surface model of the village and placement rules for everything that stands beside a road.
    /// Every road is a polyline (OSM centreline with rounded corners) plus a paved half-width; the main road also
    /// has 1.75 m sidewalks. Builders ask <see cref="FindSpot"/> for a valid position instead of using fixed offsets,
    /// and <see cref="ValidateWorld"/> runs the same rules over the finished scene.
    /// </summary>
    public static partial class VillageBuilder
    {
        public const float SidewalkWidth = 1.75f;            // main road: 0.95 m offset + 1.6 m paving, incl. the granite kerb

        private class Surf
        {
            public Vector2 a, b;
            public float half;          // paved half-width
            public float side;          // extra no-go width on each side (main road sidewalks)
            public int rank;            // 0 path ... 5 main road
            public string kind;
            public long way;
            public bool Drive => rank >= 1;
        }

        public enum Spot { Pole, Furniture, Vehicle, Tree }

        private static readonly List<Surf> surfs = new List<Surf>();
        private static readonly Dictionary<long, List<Vector2>> wayLines = new Dictionary<long, List<Vector2>>();
        private static readonly Dictionary<(int, int), List<int>> surfGrid = new Dictionary<(int, int), List<int>>();
        private static readonly List<(List<Vector2> poly, Rect box)> buildingPolys = new List<(List<Vector2>, Rect)>();
        private static readonly List<(Vector2 p, float r)> placedProps = new List<(Vector2, float)>();
        private static Vector2? homeDoorXZ;
        /// <summary>false = use raw OSM centrelines (to measure scenes built before corner rounding).</summary>
        private static bool roundRoadCorners = true;
        private const float GridCell = 24f;

        public static int Rank(string hw)
        {
            switch (hw)
            {
                case "primary": return 5;
                case "secondary": case "tertiary": return 4;
                case "residential": case "unclassified": case "living_street": return 3;
                case "service": return 2;
                case "track": return 1;
                default: return 0;
            }
        }

        private static bool IsVehicular(string hw) => Rank(hw) >= 2;

        /// <summary>The polyline a road mesh is built along: the OSM centreline with its corners rounded like a real road.</summary>
        private static List<Vector2> WayLine(OsmWay w)
        {
            if (wayLines.TryGetValue(w.id, out var l)) return l;
            var raw = map.WayXZ(w);
            string hw = w.Tag("highway") ?? "";
            if (roundRoadCorners)
            {
                raw = CleanPolyline(raw);
                if (IsVehicular(hw) || hw == "track") ExtendDeadEnds(w, raw);
            }
            if (roundRoadCorners && raw.Count >= 3)
                l = RoundCorners(raw, hw == "primary" ? 10f : IsVehicular(hw) ? 5f : 2.5f);
            else l = raw;
            wayLines[w.id] = l;
            return l;
        }

        /// <summary>Drops duplicate points (&lt; 0.3 m apart) and spikes (the line doubling back at a single node).</summary>
        private static List<Vector2> CleanPolyline(List<Vector2> pts)
        {
            var o = new List<Vector2>();
            foreach (var p in pts) if (o.Count == 0 || (o[o.Count - 1] - p).sqrMagnitude > 0.09f) o.Add(p);
            bool changed = true;
            while (changed && o.Count >= 3)
            {
                changed = false;
                for (int i = 1; i < o.Count - 1; i++)
                {
                    var d0 = (o[i] - o[i - 1]).normalized; var d1 = (o[i + 1] - o[i]).normalized;
                    if (Vector2.Dot(d0, d1) < -0.77f) { o.RemoveAt(i); changed = true; break; }   // > 140 degree turn
                }
            }
            if (o.Count < 2) return pts;
            return o;
        }

        private static Dictionary<long, int> vehicularDegree;
        private static List<(Vector2 a, Vector2 b, long way)> rawVehicular;

        /// <summary>A road that ends (in OSM) just short of another road is extended onto that road's centreline,
        /// so the two meshes join instead of leaving a strip of grass between them.</summary>
        private static void ExtendDeadEnds(OsmWay w, List<Vector2> pts)
        {
            if (vehicularDegree == null)
            {
                vehicularDegree = new Dictionary<long, int>(); rawVehicular = new List<(Vector2, Vector2, long)>();
                foreach (var o in map.Ways)
                {
                    var k = o.Tag("highway") ?? "";
                    if (!(IsVehicular(k) || k == "track") || o.Tag("area") == "yes") continue;
                    foreach (var n in new HashSet<long>(o.nodes)) vehicularDegree[n] = vehicularDegree.TryGetValue(n, out var d) ? d + 1 : 1;
                    var l = map.WayXZ(o);
                    for (int i = 0; i + 1 < l.Count; i++) rawVehicular.Add((l[i], l[i + 1], o.id));
                }
            }
            for (int end = 0; end < 2; end++)
            {
                long node = end == 0 ? w.nodes[0] : w.nodes[w.nodes.Count - 1];
                if (w.nodes[0] == w.nodes[w.nodes.Count - 1]) return;
                if (vehicularDegree.TryGetValue(node, out var deg) && deg > 1) continue;
                var ep = end == 0 ? pts[0] : pts[pts.Count - 1];
                var inward = end == 0 ? (pts[1] - pts[0]).normalized : (pts[pts.Count - 2] - pts[pts.Count - 1]).normalized;
                float best = 4.5f; Vector2 target = ep; bool found = false;
                foreach (var (a, b, way) in rawVehicular)
                {
                    if (way == w.id) continue;
                    float d = SegDist(a, b, ep, out var q);
                    if (d < best && d > 0.2f && Vector2.Dot(q - ep, inward) < 0f) { best = d; target = q; found = true; }
                }
                if (!found) continue;
                if (end == 0) pts.Insert(0, target); else pts.Add(target);
            }
        }

        /// <summary>Replaces each sharp polyline corner by a quadratic curve (tangent length limited by the adjacent segments).</summary>
        public static List<Vector2> RoundCorners(List<Vector2> pts, float maxTangent)
        {
            var o = new List<Vector2> { pts[0] };
            for (int i = 1; i < pts.Count - 1; i++)
            {
                Vector2 a = pts[i - 1], b = pts[i], c = pts[i + 1];
                Vector2 d0 = b - a, d1 = c - b; float l0 = d0.magnitude, l1 = d1.magnitude;
                if (l0 < 0.05f || l1 < 0.05f) { if (l0 >= 0.05f) o.Add(b); continue; }
                d0 /= l0; d1 /= l1;
                float turn = Vector2.Angle(d0, d1);
                if (turn < 5f || turn > 150f) { o.Add(b); continue; }
                float t = Mathf.Min(maxTangent, 0.45f * l0, 0.45f * l1);
                Vector2 p0 = b - d0 * t, p2 = b + d1 * t;
                int n = Mathf.Clamp(Mathf.CeilToInt(turn / 10f), 2, 12);
                for (int k = 0; k <= n; k++) { float s = (float)k / n; o.Add((1 - s) * (1 - s) * p0 + 2 * (1 - s) * s * b + s * s * p2); }
            }
            o.Add(pts[pts.Count - 1]);
            return o;
        }

        /// <summary>Builds the surface model, building footprints and placement registry. Call after the OSM map is loaded.</summary>
        private static void BuildSpace()
        {
            surfs.Clear(); wayLines.Clear(); surfGrid.Clear(); buildingPolys.Clear(); placedProps.Clear();
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || w.Tag("tunnel") != null) continue;
                float width = RoadWidth(hw);
                if (width <= 0f) continue;
                var line = WayLine(w);
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    var s = new Surf { a = line[i], b = line[i + 1], half = width / 2f, side = hw == "primary" ? SidewalkWidth : 0f, rank = Rank(hw), kind = hw, way = w.id };
                    int idx = surfs.Count; surfs.Add(s);
                    float reach = s.half + s.side;
                    int x0 = Mathf.FloorToInt((Mathf.Min(s.a.x, s.b.x) - reach) / GridCell), x1 = Mathf.FloorToInt((Mathf.Max(s.a.x, s.b.x) + reach) / GridCell);
                    int z0 = Mathf.FloorToInt((Mathf.Min(s.a.y, s.b.y) - reach) / GridCell), z1 = Mathf.FloorToInt((Mathf.Max(s.a.y, s.b.y) + reach) / GridCell);
                    for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!surfGrid.TryGetValue((x, z), out var list)) surfGrid[(x, z)] = list = new List<int>();
                        list.Add(idx);
                    }
                }
            }
            foreach (var w in map.Ways)
            {
                if (w.Tag("building") == null || !w.IsClosed) continue;
                var pts = map.WayXZ(w);
                if (pts.Count < 4) continue;
                Vector2 mn = pts[0], mx = pts[0];
                foreach (var p in pts) { mn = Vector2.Min(mn, p); mx = Vector2.Max(mx, p); }
                buildingPolys.Add((pts, Rect.MinMaxRect(mn.x, mn.y, mx.x, mx.y)));
            }
            BuildRoadNet();
        }

        private static IEnumerable<Surf> SurfsNear(Vector2 p)
        {
            int cx = Mathf.FloorToInt(p.x / GridCell), cz = Mathf.FloorToInt(p.y / GridCell);
            var seen = new HashSet<int>();
            for (int z = cz - 1; z <= cz + 1; z++)
            for (int x = cx - 1; x <= cx + 1; x++)
                if (surfGrid.TryGetValue((x, z), out var list))
                    foreach (var i in list) if (seen.Add(i)) yield return surfs[i];
        }

        private static float SegDist(Vector2 a, Vector2 b, Vector2 p, out Vector2 q)
        {
            var ab = b - a; float l2 = ab.sqrMagnitude;
            float t = l2 < 1e-6f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
            q = a + ab * t;
            return Vector2.Distance(p, q);
        }

        /// <summary>
        /// Distance from p to the edge of the nearest drivable road (negative = on the road). With
        /// <paramref name="sidewalkBack"/> &gt;= 0 the main road's sidewalk counts as road except its outer
        /// <paramref name="sidewalkBack"/> metres (posts may stand at the back of the sidewalk).
        /// </summary>
        private static float RoadClear(Vector2 p, float sidewalkBack, out Surf nearest, out Vector2 nearestPt)
        {
            float best = float.MaxValue; nearest = null; nearestPt = p;
            foreach (var s in SurfsNear(p))
            {
                if (!s.Drive) continue;
                float d = SegDist(s.a, s.b, p, out var q);
                float keep = s.half + (sidewalkBack >= 0f ? Mathf.Max(0f, s.side - sidewalkBack) : 0f);
                if (d - keep < best) { best = d - keep; nearest = s; nearestPt = q; }
            }
            return best;
        }

        /// <summary>Distance from p to the edge of the nearest footpath / steps (negative = on it).</summary>
        private static float FootClear(Vector2 p, out Surf nearest, out Vector2 nearestPt)
        {
            float best = float.MaxValue; nearest = null; nearestPt = p;
            foreach (var s in SurfsNear(p))
            {
                if (s.Drive) continue;
                float d = SegDist(s.a, s.b, p, out var q) - s.half;
                if (d < best) { best = d; nearest = s; nearestPt = q; }
            }
            return best;
        }

        private static bool InBuilding(Vector2 p, float r)
        {
            foreach (var (poly, box) in buildingPolys)
            {
                if (p.x < box.xMin - r || p.x > box.xMax + r || p.y < box.yMin - r || p.y > box.yMax + r) continue;
                if (PointInPolygon(p, poly)) return true;
                for (int i = 0; i + 1 < poly.Count; i++) if (SegDist(poly[i], poly[i + 1], p, out _) < r) return true;
            }
            return false;
        }

        /// <summary>Areas nothing from outside may be placed in: the gas station forecourt with its driveway, the home entrance.</summary>
        private static bool InReserved(Vector2 p, float r)
        {
            if (gasSiteFound)
            {
                var d = p - gasSite; var side = new Vector2(gasToRoad.y, -gasToRoad.x);
                float lx = Vector2.Dot(d, side), lz = Vector2.Dot(d, gasToRoad);
                if (Mathf.Abs(lx) < 17.5f + r && lz > -22f - r && lz < 13f + r) return true;
            }
            if (homeDoorXZ.HasValue && Vector2.Distance(p, homeDoorXZ.Value) < 3.2f + r) return true;
            return false;
        }

        private static (float road, float sidewalkBack, float foot, float building) Rule(Spot kind, float r)
        {
            switch (kind)
            {
                case Spot.Pole: return (r + 0.35f, 0.4f, r + 0.15f, r + 0.3f);          // posts: 35 cm behind the kerb line, may use the back of the sidewalk
                case Spot.Furniture: return (r + 0.4f, 0f, r + 0.15f, r + 0.3f);        // benches, bins: off the sidewalk too
                case Spot.Vehicle: return (r + 0.1f, -1f, r + 0.2f, r + 0.5f);          // parked on the verge beside the paving
                default: return (r + 1.0f, 0f, r + 0.6f, r + 1.5f);                    // trees
            }
        }

        /// <summary>True if a round footprint of radius r at p obeys the placement rules for its kind.</summary>
        private static bool SpotValid(Vector2 p, float r, Spot kind, out string why)
        {
            var rule = Rule(kind, r);
            why = null;
            if (!map.DemRect.Contains(p)) { why = "outside the map"; return false; }
            if (RoadClear(p, rule.sidewalkBack, out _, out _) < rule.road) { why = "on or too close to the road"; return false; }
            if (FootClear(p, out _, out _) < rule.foot) { why = "blocks a footpath"; return false; }
            // the real outlines (rounded junction corners are wider than the plain road width)
            var sf = Fields(p);
            if (sf.paved < rule.road) { why = "on or too close to the road (junction corner)"; return false; }
            if (sf.Walk < rule.foot && sf.side > 0f) { why = "blocks a footpath"; return false; }
            if (InBuilding(p, rule.building)) { why = "inside a building"; return false; }
            if (InReserved(p, r)) { why = "in a reserved area (forecourt / entrance)"; return false; }
            if (GroundY(p) < LakeY + 0.3f) { why = "in the lake"; return false; }
            return true;
        }

        /// <summary>
        /// Moves p out of road surfaces (perpendicular to the offending road, keeping its side) and around buildings
        /// until the placement rules hold. Returns false if no valid spot was found within ~6 m.
        /// </summary>
        private static bool FindSpot(Vector2 p, float r, Spot kind, out Vector2 q, Vector2? preferSide = null)
        {
            q = p;
            if (SpotValid(q, r, kind, out _)) return true;
            var rule = Rule(kind, r);
            // 1) push out of roads / paths
            for (int it = 0; it < 8; it++)
            {
                float rc = RoadClear(q, rule.sidewalkBack, out var rs, out var rq);
                float fc = FootClear(q, out var fs, out var fq);
                Vector2 from; Surf s; float need;
                if (rc < rule.road) { from = rq; s = rs; need = rule.road - rc; }
                else if (fc < rule.foot) { from = fq; s = fs; need = rule.foot - fc; }
                else break;
                var dir = q - from;
                if (dir.sqrMagnitude < 1e-4f)
                {   // exactly on the centreline: pick the side with room (or the preferred side)
                    var ab = (s.b - s.a).normalized; dir = new Vector2(-ab.y, ab.x);
                    if (preferSide.HasValue ? Vector2.Dot(dir, preferSide.Value) < 0 : InBuilding(q + dir * (s.half + 2f), 1f)) dir = -dir;
                }
                q += dir.normalized * (need + 0.05f);
            }
            // ... and out of rounded junction corners (along the gradient of the asphalt outline)
            for (int it = 0; it < 6; it++)
            {
                float pv = PavedSdf(q);
                if (pv >= rule.road) break;
                var grad = new Vector2(PavedSdf(q + new Vector2(0.2f, 0)) - PavedSdf(q - new Vector2(0.2f, 0)), PavedSdf(q + new Vector2(0, 0.2f)) - PavedSdf(q - new Vector2(0, 0.2f)));
                if (grad.sqrMagnitude < 1e-6f) break;
                q += grad.normalized * (rule.road - pv + 0.05f);
            }
            if (SpotValid(q, r, kind, out _)) return true;
            // 2) slide along the nearest road (around a building corner, out of a driveway)
            RoadClear(q, -1f, out var road, out _);
            Vector2 along = road != null ? (road.b - road.a).normalized : Vector2.right;
            var start = q;
            for (int k = 1; k <= 6; k++)
                foreach (float sgn in new[] { 1f, -1f })
                {
                    var t = start + along * (sgn * k * 1.2f);
                    for (int it = 0; it < 4; it++)
                    {
                        float rc = RoadClear(t, rule.sidewalkBack, out _, out var rq);
                        if (rc >= rule.road) break;
                        var dd = t - rq; if (dd.sqrMagnitude < 1e-4f) break;
                        t += dd.normalized * (rule.road - rc + 0.05f);
                    }
                    if (SpotValid(t, r, kind, out _)) { q = t; return true; }
                }
            q = p;
            return false;
        }

        /// <summary>A footpath point that duplicates the main road's sidewalk (mapped separately in OSM, running alongside).</summary>
        private static bool FootOnMainSidewalk(Vector2 p, Vector2 dir)
        {
            foreach (var s in SurfsNear(p))
            {
                if (s.kind != "primary") continue;
                if (SegDist(s.a, s.b, p, out _) > s.half + s.side + 0.5f) continue;
                var sd = (s.b - s.a).normalized;
                if (Mathf.Abs(Vector2.Dot(sd, dir)) < 0.8f) continue;
                return !MainSidewalkOpen(p, sd, s.way);     // where the sidewalk is interrupted (junction, driveway) the path stays
            }
            return false;
        }

        /// <summary>True where the main road's sidewalk is interrupted: side-street mouths (with their kerb corners) and the station driveway.</summary>
        private static bool MainSidewalkOpen(Vector2 sp, Vector2 ld, long mainWay)
        {
            foreach (var s in SurfsNear(sp))
            {
                if (!s.Drive || s.way == mainWay) continue;
                var vd = (s.b - s.a); float vl = vd.magnitude; if (vl < 1e-3f) continue;
                if (Mathf.Abs(Vector2.Dot(vd / vl, ld)) > 0.8f) continue;   // continuation of the road itself / a parallel road
                if (SegDist(s.a, s.b, sp, out _) < s.half + 3.0f) return true;
            }
            if (gasSiteFound)
            {
                var g = sp - gasSite; var gs = new Vector2(gasToRoad.y, -gasToRoad.x);
                float lx = Vector2.Dot(g, gs), lz = Vector2.Dot(g, gasToRoad);
                if (Mathf.Abs(lx) < 13.5f && lz > 6f && lz < 15f) return true;
            }
            return false;
        }

        private static bool Crowded(Vector2 p, float r)
        {
            foreach (var (c, cr) in placedProps) if ((c - p).sqrMagnitude < (r + cr) * (r + cr)) return true;
            return false;
        }

        private static void Reserve(Vector2 p, float r) => placedProps.Add((p, r));

        /// <summary>Height of whatever the object stands on: the road / sidewalk mesh if there is one, else the terrain.</summary>
        private static float SurfaceY(Vector2 xz)
        {
            float g = GroundY(xz), best = g;
            foreach (var h in Physics.RaycastAll(new Vector3(xz.x, g + 5f, xz.y), Vector3.down, 10f, ~0, QueryTriggerInteraction.Ignore))
                if (h.collider.name.StartsWith("Roads_") && h.normal.y > 0.7f) best = Mathf.Max(best, h.point.y);
            return best;
        }
    }
}
