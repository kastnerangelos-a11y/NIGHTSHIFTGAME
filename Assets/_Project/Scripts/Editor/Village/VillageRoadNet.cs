using System.Collections.Generic;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// The road network as one model. Every drawn OSM way becomes a <see cref="RoadWay"/>: stations every 2 m along
    /// its rounded centreline, a paved half-width and a surface class. On top of that sit signed distance fields
    /// ("how far is this point from the edge of the asphalt / the sidewalk / a footpath"), with rounded corners where
    /// two different roads meet. The surface mesher, the terrain shaping, object placement and the independent road
    /// tests all ask this one model, so they cannot disagree about where a road is.
    /// </summary>
    public static partial class VillageBuilder
    {
        internal const float NetStep = 2f;
        /// <summary>Top of every road surface above the design height field.</summary>
        internal const float SurfaceLift = 0.07f;
        internal const float KerbHeight = 0.14f;
        private const int ClsAsphalt = 0, ClsOld = 1, ClsGravel = 2, ClsFoot = 3, ClsSteps = 4;
        private const float NetCell = 16f, NearCell = 8f;

        private class RoadWay
        {
            public OsmWay w; public long id; public string hw; public int rank, cls, index;
            public float half, len;
            public float[] halfAt;                    // paved half-width at each station (narrower where a building stands close)
            public List<Vector2> pts;                 // stations (2 m apart, last one at the end of the way)
            public float[] cum;                       // arc length at each station
            public bool[] dead;                       // segment i..i+1 is not built (footpath duplicating the main-road sidewalk)
            public double[] h;                        // design height at each station
            public double[] c, eC;                    // cross-fall at each station (rise per metre towards the left), and extended
            public Vector2[] ePts; public double[] eH; // stations extended beyond both ends (continuation of the street)
            public readonly Dictionary<RoadWay, List<Vector2>> hosts = new Dictionary<RoadWay, List<Vector2>>();
            public bool Paved => cls <= ClsOld;
        }

        /// <summary>All drawn ways, most important first (rank, width, length): a way's index is its priority.</summary>
        private static readonly List<RoadWay> roadNet = new List<RoadWay>();
        private static readonly Dictionary<long, RoadWay> roadWayById = new Dictionary<long, RoadWay>();
        private static readonly Dictionary<(int, int), List<int>> netGrid = new Dictionary<(int, int), List<int>>();
        private static readonly HashSet<(int, int)> netNear = new HashSet<(int, int)>();
        /// <summary>Pedestrian crossings of the main road (centre of the zebra, on the road centreline) and the main road's direction there.</summary>
        private static readonly List<(Vector2 p, Vector2 dir, RoadWay main)> zebras = new List<(Vector2, Vector2, RoadWay)>();
        /// <summary>Where a footpath or track crosses the main road's kerb line: the kerb is dropped there.</summary>
        private static readonly List<Vector2> kerbDrops = new List<Vector2>();
        /// <summary>1 = rounded junction corners; 0 = plain road widths (to measure scenes built by the old generator).</summary>
        private static float filletScale = 1f;

        private static int ClassOf(string hw)
        {
            int r = Rank(hw);
            if (r >= 3) return ClsAsphalt;
            if (r == 2) return ClsOld;
            if (hw == "track" || hw == "path") return ClsGravel;
            return hw == "steps" ? ClsSteps : ClsFoot;
        }

        private static float SStep(float e0, float e1, float x)
        {
            float t = Mathf.Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Builds the 2D network model from the OSM ways (no heights). Called at the end of BuildSpace.</summary>
        private static void BuildRoadNet()
        {
            roadNet.Clear(); roadWayById.Clear(); netGrid.Clear(); netNear.Clear(); zebras.Clear(); kerbDrops.Clear();
            foreach (var w in map.Ways)
            {
                string hw = w.Tag("highway");
                if (hw == null || w.Tag("area") == "yes" || w.Tag("tunnel") != null) continue;
                float width = RoadWidth(hw);
                if (width <= 0f) continue;
                var src = WayLine(w);
                if (src.Count < 2) continue;
                var rw = new RoadWay { w = w, id = w.id, hw = hw, rank = Rank(hw), cls = ClassOf(hw), half = width / 2f, pts = ResampleEven(src, NetStep) };
                rw.cum = new float[rw.pts.Count];
                for (int i = 1; i < rw.pts.Count; i++) rw.cum[i] = rw.cum[i - 1] + Vector2.Distance(rw.pts[i - 1], rw.pts[i]);
                rw.len = rw.cum[rw.pts.Count - 1];
                rw.dead = new bool[rw.pts.Count - 1];
                if (rw.len < 0.2f) continue;
                // Buildings come from the map too, and some stand closer to a road's centreline than half its nominal
                // width: the road narrows to pass them (never under 0.9 m; 0.5 m for footpaths), tapering 1:3 on
                // either side. A stretch whose centreline is inside a building is not built at all.
                int np = rw.pts.Count; rw.halfAt = new float[np];
                float minHalf = rw.rank >= 1 ? 0.9f : 0.5f;
                for (int i = 0; i < np; i++)
                {
                    float bd = BuildingDist(rw.pts[i], rw.half + 0.6f);
                    rw.halfAt[i] = Mathf.Clamp(bd - 0.45f, minHalf, rw.half);
                    if (bd < 0.3f) { if (i < np - 1) rw.dead[i] = true; if (i > 0) rw.dead[i - 1] = true; }
                }
                for (int i = 1; i < np; i++) rw.halfAt[i] = Mathf.Min(rw.halfAt[i], rw.halfAt[i - 1] + 0.33f * (rw.cum[i] - rw.cum[i - 1]));
                for (int i = np - 2; i >= 0; i--) rw.halfAt[i] = Mathf.Min(rw.halfAt[i], rw.halfAt[i + 1] + 0.33f * (rw.cum[i + 1] - rw.cum[i]));
                roadNet.Add(rw);
            }
            roadNet.Sort((a, b) =>
            {
                if (a.rank != b.rank) return b.rank.CompareTo(a.rank);
                if (a.half != b.half) return b.half.CompareTo(a.half);
                if (a.len != b.len) return b.len.CompareTo(a.len);
                return b.id.CompareTo(a.id);
            });
            for (int i = 0; i < roadNet.Count; i++) { roadNet[i].index = i; roadWayById[roadNet[i].id] = roadNet[i]; }

            // footpaths mapped along the main road duplicate its sidewalk: those stretches are not built
            foreach (var rw in roadNet)
            {
                if (rw.rank != 0) continue;
                for (int i = 0; i + 1 < rw.pts.Count; i++)
                {
                    var mid = (rw.pts[i] + rw.pts[i + 1]) * 0.5f; var dir = (rw.pts[i + 1] - rw.pts[i]).normalized;
                    foreach (var s in SurfsNear(mid))
                    {
                        if (s.kind != "primary" || SegDist(s.a, s.b, mid, out _) > s.half + s.side + 0.5f) continue;
                        if (Mathf.Abs(Vector2.Dot((s.b - s.a).normalized, dir)) > 0.8f) { rw.dead[i] = true; break; }
                    }
                }
            }

            foreach (var rw in roadNet)
            {
                for (int i = 0; i + 1 < rw.pts.Count; i++)
                {
                    if (rw.dead[i]) continue;
                    Vector2 a = rw.pts[i], b = rw.pts[i + 1];
                    int x0 = Mathf.FloorToInt(Mathf.Min(a.x, b.x) / NetCell), x1 = Mathf.FloorToInt(Mathf.Max(a.x, b.x) / NetCell);
                    int z0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) / NetCell), z1 = Mathf.FloorToInt(Mathf.Max(a.y, b.y) / NetCell);
                    for (int z = z0; z <= z1; z++)
                    for (int x = x0; x <= x1; x++)
                    {
                        if (!netGrid.TryGetValue((x, z), out var l)) netGrid[(x, z)] = l = new List<int>();
                        l.Add(rw.index * 4096 + i);
                    }
                    int nx = Mathf.FloorToInt(a.x / NearCell), nz = Mathf.FloorToInt(a.y / NearCell);
                    for (int z = nz - 2; z <= nz + 2; z++) for (int x = nx - 2; x <= nx + 2; x++) netNear.Add((x, z));
                }
            }

            // pedestrian crossings: where a footpath crosses the main road
            foreach (var m in roadNet)
            {
                if (m.rank != 5) continue;
                foreach (var f in roadNet)
                {
                    if (f.rank != 0) continue;
                    for (int i = 0; i + 1 < m.pts.Count; i++)
                    for (int k = 0; k + 1 < f.pts.Count; k++)
                    {
                        if ((m.pts[i] - f.pts[k]).sqrMagnitude > 64f) continue;
                        if (!SegIntersect(m.pts[i], m.pts[i + 1], f.pts[k], f.pts[k + 1], out var hit)) continue;
                        bool near = false; foreach (var z in zebras) if ((z.p - hit).sqrMagnitude < 15f * 15f) { near = true; break; }
                        if (near || ApronSdf(hit) < 8f) continue;
                        zebras.Add((hit, (m.pts[i + 1] - m.pts[i]).normalized, m));
                    }
                }
            }

            // dropped kerbs: wherever a footpath, track or flight of steps crosses the kerb line of the main road
            foreach (var f in roadNet)
            {
                if (f.Paved) continue;
                float mPrev = 0f, pPrev = 0f; bool have = false;
                for (int k = 0; k < f.pts.Count; k++)
                {
                    var ff = Fields(f.pts[k]); float m = ff.main, pv = ff.paved;
                    if (have && (mPrev < 0f) != (m < 0f) && Mathf.Abs(m - mPrev) < 6f)
                    {
                        var hit = Vector2.Lerp(f.pts[k - 1], f.pts[k], mPrev / (mPrev - m));
                        bool dup = false; foreach (var d in kerbDrops) if ((d - hit).sqrMagnitude < 1f) { dup = true; break; }
                        if (!dup) kerbDrops.Add(hit);
                    }
                    // ... and the edge of any other carriageway inside the raised band behind that kerb (a side
                    // street's mouth is level with the main road, the path beside it is not)
                    if (have && (pPrev < 0f) != (pv < 0f) && Mathf.Abs(pv - pPrev) < 6f && Mathf.Min(m, mPrev) < 3.75f)
                    {
                        var hit = Vector2.Lerp(f.pts[k - 1], f.pts[k], pPrev / (pPrev - pv));
                        bool dup = false; foreach (var d in kerbDrops) if ((d - hit).sqrMagnitude < 1f) { dup = true; break; }
                        if (!dup) kerbDrops.Add(hit);
                    }
                    mPrev = m; pPrev = pv; have = true;
                }
            }

            // junctions: a way whose centreline runs into the footprint of a more important way takes that way's
            // surface there (the meeting points are remembered, the surface is blended back over a few metres)
            foreach (var rw in roadNet)
            {
                for (int pi = 0; pi < rw.pts.Count; pi++)
                {
                    var p = rw.pts[pi];
                    int n = QueryWays(p);
                    for (int k = 0; k < n; k++)
                    {
                        var o = wayHits[k].w;
                        if (o.index >= rw.index || wayHits[k].d >= wayHits[k].half + rw.halfAt[pi]) continue;      // footprints touch
                        if (!rw.hosts.TryGetValue(o, out var js)) rw.hosts[o] = js = new List<Vector2>();
                        bool have = false; foreach (var j in js) if ((j - p).sqrMagnitude < 16f) { have = true; break; }
                        if (!have) js.Add(p);
                    }
                }
            }
        }

        // ------------------------------------------------------------------ queries

        private struct WayHit { public RoadWay w; public float d, t, half; public int seg; }
        private static readonly WayHit[] wayHits = new WayHit[96];

        /// <summary>Nearest point of every way within ~16 m of p (one entry per way) into <see cref="wayHits"/>.</summary>
        private static int QueryWays(Vector2 p)
        {
            int n = 0;
            int cx = Mathf.FloorToInt(p.x / NetCell), cz = Mathf.FloorToInt(p.y / NetCell);
            for (int z = cz - 1; z <= cz + 1; z++)
            for (int x = cx - 1; x <= cx + 1; x++)
            {
                if (!netGrid.TryGetValue((x, z), out var list)) continue;
                for (int c = 0; c < list.Count; c++)
                {
                    var way = roadNet[list[c] >> 12]; int seg = list[c] & 4095;
                    Vector2 a = way.pts[seg], ab = way.pts[seg + 1] - a;
                    float l2 = ab.sqrMagnitude;
                    float t = l2 < 1e-8f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / l2);
                    float d2 = (a + ab * t - p).sqrMagnitude;
                    int k = 0; for (; k < n; k++) if (wayHits[k].w == way) break;
                    if (k == n) { if (n >= wayHits.Length) continue; wayHits[n++] = new WayHit { w = way, d = d2, t = t, seg = seg }; }
                    else if (d2 < wayHits[k].d) { wayHits[k].d = d2; wayHits[k].t = t; wayHits[k].seg = seg; }
                }
            }
            for (int k = 0; k < n; k++)
            {
                wayHits[k].d = Mathf.Sqrt(wayHits[k].d);
                var ha = wayHits[k].w.halfAt; int sg = wayHits[k].seg;
                wayHits[k].half = ha[sg] + (ha[sg + 1] - ha[sg]) * wayHits[k].t;
            }
            return n;
        }

        /// <summary>Signed distances to the edge of each kind of surface at a point (negative = on it).</summary>
        private struct SurfF
        {
            public float hi;       // streets and the main road (new asphalt)
            public float paved;    // every carriageway incl. service roads and rounded junction corners
            public float side;     // main-road sidewalk band
            public float gravel, foot, steps;
            public float main;     // distance beyond the main road's kerb line (negative on the main road)
            public float Walk => Mathf.Min(gravel, Mathf.Min(foot, steps));
            public float Any => Mathf.Min(Mathf.Min(paved, side), Walk);
        }

        private static float FilletK(RoadWay w)
        {
            if (w.rank == 5) return 4.5f;
            if (w.rank >= 3) return 3.5f;
            if (w.rank == 2) return 2.0f;
            return w.cls == ClsGravel ? 1.2f : w.cls == ClsFoot ? 0.7f : 0.4f;
        }

        private static float EndFactor(in WayHit h)
        {
            var w = h.w;
            float arc = w.cum[h.seg] + h.t * (w.cum[h.seg + 1] - w.cum[h.seg]);
            return Mathf.Clamp01(Mathf.Min(arc, w.len - arc) / 1.5f);
        }

        /// <summary>Union of the ways of classes c0..c1 with a smooth corner where two different ways meet at an angle.</summary>
        private static float SMin(int n, int c0, int c1)
        {
            float best = 99f; int bi = -1;
            for (int k = 0; k < n; k++)
            {
                int c = wayHits[k].w.cls; if (c < c0 || c > c1) continue;
                float s = wayHits[k].d - wayHits[k].half;
                if (s < best) { best = s; bi = k; }
            }
            if (bi < 0 || filletScale <= 0f) return best;
            var wb = wayHits[bi].w; var db = (wb.pts[wayHits[bi].seg + 1] - wb.pts[wayHits[bi].seg]).normalized;
            float eb = EndFactor(wayHits[bi]), kb = FilletK(wb), bonus = 0f;
            if (eb <= 0.01f) return best;
            for (int k = 0; k < n; k++)
            {
                if (k == bi) continue;
                var w = wayHits[k].w; if (w.cls < c0 || w.cls > c1) continue;
                float s = wayHits[k].d - wayHits[k].half;
                float kmax = filletScale * Mathf.Min(kb, FilletK(w));
                if (s - best >= kmax) continue;
                var d = (w.pts[wayHits[k].seg + 1] - w.pts[wayHits[k].seg]).normalized;
                float kk = kmax * Mathf.Abs(db.x * d.y - db.y * d.x) * eb * EndFactor(wayHits[k]);
                if (kk < 0.05f || s - best >= kk) continue;
                float hh = (kk - (s - best)) / kk;
                bonus = Mathf.Max(bonus, hh * hh * kk * 0.25f);
            }
            return best - bonus;
        }

        private static SurfF Fields(Vector2 p)
        {
            int n = QueryWays(p);
            var f = new SurfF { main = 99f };
            for (int k = 0; k < n; k++) if (wayHits[k].w.rank == 5) f.main = Mathf.Min(f.main, wayHits[k].d - wayHits[k].half);
            f.hi = SMin(n, ClsAsphalt, ClsAsphalt);
            f.paved = SMin(n, ClsAsphalt, ClsOld);
            f.gravel = SMin(n, ClsGravel, ClsGravel);
            f.foot = SMin(n, ClsFoot, ClsFoot);
            f.steps = SMin(n, ClsSteps, ClsSteps);
            f.side = f.main > 90f ? 99f : Mathf.Max(f.main - SidewalkWidth, -ApronSdf(p));
            return f;
        }

        /// <summary>Distance to the edge of the asphalt (negative = on a carriageway, junction corners included).</summary>
        private static float PavedSdf(Vector2 p) => Fields(p).paved;

        /// <summary>Signed distance to the station driveway opening in the main road's sidewalk (negative inside).</summary>
        private static float ApronSdf(Vector2 p)
        {
            if (!gasSiteFound) return 99f;
            var g = p - gasSite; var gs = new Vector2(gasToRoad.y, -gasToRoad.x);
            float lx = Vector2.Dot(g, gs), lz = Vector2.Dot(g, gasToRoad);
            return Mathf.Max(Mathf.Abs(lx) - 14.2f, Mathf.Max(6f - lz, lz - 18f));
        }

        /// <summary>How far everything beside the main road's asphalt is raised above it: the 14 cm sidewalk, lowered to
        /// 2 cm at pedestrian crossings and wherever a path meets the road, and to nothing at the station driveway,
        /// fading out behind the sidewalk.</summary>
        private static float Raise(Vector2 p, float main)
        {
            if (main >= 3.75f) return 0f;
            float r = KerbHeight * (1f - SStep(SidewalkWidth, 3.75f, main));
            if (gasSiteFound) r *= SStep(0f, 1.5f, ApronSdf(p));
            float dz = 99f;
            foreach (var z in zebras) dz = Mathf.Min(dz, Vector2.Distance(z.p, p));
            if (dz < 6.5f) r *= Mathf.Lerp(0.15f, 1f, SStep(4.6f, 6.5f, dz));
            float dk = 99f;
            foreach (var k in kerbDrops) { float d = (k - p).sqrMagnitude; if (d < dk) dk = d; }
            if (dk < 2.6f * 2.6f) r *= Mathf.Lerp(0.15f, 1f, SStep(1.2f, 2.6f, Mathf.Sqrt(dk)));      // dropped kerb, 1.4 m ramps either side
            return r;
        }

        /// <summary>Distance from p to the nearest building wall (0 inside a building), or max if none is that close.</summary>
        private static float BuildingDist(Vector2 p, float max)
        {
            float best = max;
            foreach (var (poly, box) in buildingPolys)
            {
                if (p.x < box.xMin - best || p.x > box.xMax + best || p.y < box.yMin - best || p.y > box.yMax + best) continue;
                if (PointInPolygon(p, poly)) return 0f;
                for (int i = 0; i + 1 < poly.Count; i++) best = Mathf.Min(best, SegDist(poly[i], poly[i + 1], p, out _));
            }
            return best;
        }

        private static bool NearNet(Vector2 p) => netNear.Contains((Mathf.FloorToInt(p.x / NearCell), Mathf.FloorToInt(p.y / NearCell)));
    }
}
