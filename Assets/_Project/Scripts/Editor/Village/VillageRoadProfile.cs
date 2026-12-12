using System.Collections.Generic;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Heights of the road network. Each way gets a smooth longitudinal profile (a smoothing spline through the
    /// terrain under its centreline); ways are solved from the most to the least important, and a way that runs into
    /// a more important one is tied to that road's surface, with matching slope where a street simply continues as
    /// another OSM way. <see cref="DesignH"/> then turns the profiles into ONE continuous height field for the whole
    /// network. Every road vertex, kerb, marking and the terrain under the roads samples that field, so two pieces
    /// of road can never meet at different heights.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const int Ext = 8;          // stations a profile is continued beyond each end (16 m)

        /// <summary>The way that carries on from an end of <paramref name="w"/> (same kind of surface, roughly straight on).</summary>
        private static RoadWay ContinuationOf(RoadWay w, bool atStart, out bool otherAtStart)
        {
            otherAtStart = false;
            int n = w.pts.Count;
            Vector2 E = atStart ? w.pts[0] : w.pts[n - 1];
            Vector2 outDir = atStart ? (w.pts[0] - w.pts[1]).normalized : (w.pts[n - 1] - w.pts[n - 2]).normalized;
            RoadWay best = null; float bestDot = 0.5f;
            int cnt = QueryWays(E);
            for (int k = 0; k < cnt; k++)
            {
                var o = wayHits[k].w;
                if (o == w || o.Paved != w.Paved || o.pts.Count < 2) continue;
                for (int e = 0; e < 2; e++)
                {
                    int m = o.pts.Count;
                    Vector2 oe = e == 0 ? o.pts[0] : o.pts[m - 1];
                    if ((oe - E).sqrMagnitude > 0.36f) continue;
                    Vector2 od = e == 0 ? (o.pts[1] - o.pts[0]).normalized : (o.pts[m - 2] - o.pts[m - 1]).normalized;
                    float d = Vector2.Dot(od, outDir);
                    if (d > bestDot) { bestDot = d; best = o; otherAtStart = e == 0; }
                }
            }
            return best;
        }

        private const byte RowFit = 0, RowCurv = 1, RowGrade = 2, RowTie = 3, RowTiltMag = 4, RowTiltCurv = 5, RowTiltDiff = 6, RowNear = 7;
        private const int ProfileSolverVersion = 9;      // bump when the solver or its limits change (invalidates the stored solution)
        private static int profileViolations;

        /// <summary>Largest change of grade between two neighbouring 2 m segments of a way (vertical curve radius).</summary>
        private static double PitchLimit(RoadWay w) => w.cls == ClsSteps ? 9.0 : w.rank >= 2 ? 0.035 : w.rank == 1 ? 0.04 : 0.06;
        /// <summary>Steepest grade a way may have; steeper terrain is cut into or filled.</summary>
        private static double GradeLimit(RoadWay w) => w.cls == ClsSteps ? 9.0 : w.rank == 5 ? 0.10 : w.rank >= 3 ? 0.15 : w.rank == 2 ? 0.17 : w.rank == 1 ? 0.20 : 0.28;
        private const double TiltLimit = 0.12;           // steepest cross-fall
        private const double TiltBendLimit = 0.015;      // change of the kerb-line grade caused by a changing cross-fall, per station

        /// <summary>Rows of the least-squares problem (sparse, up to six unknowns each).</summary>
        private sealed class RowSet
        {
            public readonly List<int> start = new List<int> { 0 }, idx = new List<int>();
            public readonly List<double> coef = new List<double>(), w = new List<double>(), rhs = new List<double>(), a = new List<double>(), b = new List<double>();
            public readonly List<byte> kind = new List<byte>(); public readonly List<RoadWay> way = new List<RoadWay>();
            public void Begin(byte k, RoadWay rw, double weight, double r = 0, double la = 0, double lb = 0) { kind.Add(k); way.Add(rw); w.Add(weight); rhs.Add(r); a.Add(la); b.Add(lb); }
            public void E(int i, double c) { idx.Add(i); coef.Add(c); }
            public void End() { start.Add(idx.Count); }
        }

        /// <summary>
        /// Heights AND cross-falls of all ways are solved TOGETHER as one least-squares problem. Every station wants
        /// to lie on the terrain and to be level across; every way resists bending and twisting; and wherever two
        /// ways share ground (junctions, a street continuing as another way, a path running along a road) their
        /// SURFACES are equated at the centre and at both edges. A junction on a slope therefore becomes one common
        /// plane that all its arms are tangent to, instead of level strips meeting at different heights. Afterwards
        /// the vertical-curve, grade and cross-fall limits are enforced by stiffening exactly the places that break
        /// them and solving again, until none is left.
        /// </summary>
        private static void SolveRoadProfiles()
        {
            foreach (var rw in roadNet) { rw.h = null; rw.c = null; rw.ePts = null; rw.eH = null; rw.eC = null; }
            var off = new int[roadNet.Count + 1];
            for (int i = 0; i < roadNet.Count; i++) off[i + 1] = off[i] + roadNet[i].pts.Count;
            int N = off[roadNet.Count];
            var x = new double[2 * N];           // heights, then cross-falls (rise per metre towards the left of the way)
            var rs = new RowSet();
            void Curv(RoadWay w, int i0, int i1, int i2, double a, double bb, double k2)
            {
                if (a < 0.05 || bb < 0.05) return;
                rs.Begin(RowCurv, w, k2, 0, a, bb);
                rs.E(i0, 8.0 / (a * (a + bb))); rs.E(i1, -8.0 / (a * bb)); rs.E(i2, 8.0 / (bb * (a + bb))); rs.End();
            }
            void Tie(RoadWay w, int i0, int i1, double c1)
            { rs.Begin(RowTie, w, TieW); rs.E(i0, 1); rs.E(i1, c1); rs.End(); }
            double K2(RoadWay w) => w.rank == 5 ? 4000.0 : w.rank >= 3 ? 800.0 : w.rank == 2 ? 600.0 : w.rank == 1 ? 150.0 : w.cls == ClsGravel ? 80.0 : w.cls == ClsSteps ? 4.0 : 50.0;
            int ties = 0, joins = 0, nearTies = 0;
            // continuations first (QueryWays is not re-entrant)
            var cont = new RoadWay[roadNet.Count, 2]; var contStart = new bool[roadNet.Count, 2];
            foreach (var rw in roadNet)
                for (int end = 0; end < 2 && rw.pts.Count >= 2; end++)
                { cont[rw.index, end] = ContinuationOf(rw, end == 0, out bool cs); contStart[rw.index, end] = cs; }

            foreach (var rw in roadNet)
            {
                int n = rw.pts.Count, o0 = off[rw.index];
                double wf = rw.cls == ClsSteps ? 4.0 : rw.rank == 5 ? 4.0 : rw.rank >= 3 ? 2.0 : rw.rank == 2 ? 1.5 : 1.0;
                double k2 = K2(rw);
                for (int k = 0; k < n; k++)
                {
                    double z = Mathf.Max(GroundY(rw.pts[k]), LakeY + 0.8f);      // never below the lake shore
                    x[o0 + k] = z;
                    rs.Begin(RowFit, rw, wf, z); rs.E(o0 + k, 1); rs.End();
                    if (rw.rank == 5 && gasSiteFound)
                    {   // along the station frontage the main road runs level with the forecourt, so the driveway is flat
                        var g = rw.pts[k] - gasSite; var gs = new Vector2(gasToRoad.y, -gasToRoad.x);
                        float lz = Vector2.Dot(g, gasToRoad);
                        if (lz > 8f && lz < 24f)
                        {
                            double wg = 60.0 * (1.0 - SStep(13f, 24f, Mathf.Abs(Vector2.Dot(g, gs))));
                            if (wg > 0)
                            {
                                rs.Begin(RowFit, rw, wg, gasPadY + 0.12f - SurfaceLift); rs.E(o0 + k, 1); rs.End();      // slab top
                                rs.Begin(RowFit, rw, wg * 40.0, 0); rs.E(N + o0 + k, 1); rs.End();                       // and level across
                            }
                        }
                    }
                    // level across unless a junction asks otherwise
                    rs.Begin(RowTiltMag, rw, rw.cls == ClsSteps ? 2000.0 : 25.0, 0, rw.halfAt[k]); rs.E(N + o0 + k, 1); rs.End();
                }
                for (int k = 1; k + 1 < n; k++)
                {
                    Curv(rw, o0 + k - 1, o0 + k, o0 + k + 1, rw.cum[k] - rw.cum[k - 1], rw.cum[k + 1] - rw.cum[k], k2);
                    rs.Begin(RowTiltCurv, rw, 1500.0, 0, rw.half); rs.E(N + o0 + k - 1, 1); rs.E(N + o0 + k, -2); rs.E(N + o0 + k + 1, 1); rs.End();
                }
                for (int k = 0; k + 1 < n; k++)
                {
                    double L = rw.cum[k + 1] - rw.cum[k]; if (L < 0.05) continue;
                    rs.Begin(RowGrade, rw, 0, 0, L); rs.E(o0 + k, -1.0 / L); rs.E(o0 + k + 1, 1.0 / L); rs.End();      // switched on only where the limit is broken
                    rs.Begin(RowTiltDiff, rw, 300.0); rs.E(N + o0 + k, -1); rs.E(N + o0 + k + 1, 1); rs.End();
                }
                // a street that continues as another way: same height, slope and cross-fall at the join
                for (int end = 0; end < 2 && n >= 2; end++)
                {
                    var c = cont[rw.index, end]; if (c == null) continue;
                    bool cStart = contStart[rw.index, end];
                    int m = c.pts.Count, oc = off[c.index];
                    int ce = cStart ? 0 : m - 1, cn = cStart ? 1 : m - 2;
                    double sc = cStart ? c.cum[1] : c.cum[m - 1] - c.cum[m - 2];
                    int k = end == 0 ? 0 : n - 1, kn = end == 0 ? 1 : n - 2;
                    double bb = end == 0 ? rw.cum[1] : rw.cum[n - 1] - rw.cum[n - 2];
                    double sameDir = (end == 1) == cStart ? 1.0 : -1.0;      // the left side swaps if the two ways run in opposite directions
                    Tie(rw, o0 + k, oc + ce, -1);
                    Tie(rw, N + o0 + k, N + oc + ce, -sameDir);
                    Curv(rw.index > c.index ? rw : c, oc + cn, o0 + k, o0 + kn, sc, bb, System.Math.Min(k2, K2(c)));
                    joins++;
                }
                // closed loops: first and last station are the same point
                if (n > 12 && (rw.pts[0] - rw.pts[n - 1]).sqrMagnitude < 0.36f)
                {
                    Tie(rw, o0, o0 + n - 1, -1); Tie(rw, N + o0, N + o0 + n - 1, -1);
                    Curv(rw, o0 + n - 2, o0, o0 + 1, rw.cum[n - 1] - rw.cum[n - 2], rw.cum[1], k2);
                }
                // shared ground: where the centre or an edge of this way lies on a more important way, both surfaces
                // have the same height there
                for (int k = 0; k < n && n >= 2; k++)
                {
                    Vector2 tan = (rw.pts[Mathf.Min(k + 1, n - 1)] - rw.pts[Mathf.Max(k - 1, 0)]).normalized;
                    Vector2 nrm = new Vector2(-tan.y, tan.x);
                    RoadWay endHost = null; int ehSeg = 0; double ehT = 0; Vector2 ehU = default; float ehLen = 0;
                    for (int sIdx = -1; sIdx <= 1; sIdx++)
                    {
                        double lat = sIdx * rw.halfAt[k];
                        Vector2 q = rw.pts[k] + nrm * (float)lat;
                        int cnt = QueryWays(q);
                        for (int h = 0; h < cnt; h++)
                        {
                            var o = wayHits[h].w;
                            // centre and edges count as soon as they come within this way's half-width of the other one:
                            // the whole junction, rounded corners included, is one surface, and this way only starts
                            // to climb, drop or level out once it has left the other one completely
                            if (o.index >= rw.index || o.pts.Count < 2) continue;
                            // ... and a way that passes close by without touching (a path a metre beside a street, a
                            // dead end stopping just short of a footpath) is drawn towards the same level, the more the
                            // closer it is, so the strip of ground between the two is not a cliff
                            float reach = wayHits[h].half + rw.halfAt[k]; bool near = false; double nearW = 0;
                            if (wayHits[h].d >= reach)
                            {
                                if (sIdx != 0 || wayHits[h].d >= reach + NearGap) continue;
                                near = true; double cl = 1.0 - (wayHits[h].d - reach) / NearGap; nearW = NearW * cl * cl;
                            }
                            int seg = wayHits[h].seg; double t = wayHits[h].t, tc = t;
                            Vector2 A = o.pts[seg], AB = o.pts[seg + 1] - A; float len = AB.magnitude; if (len < 1e-3f) continue;
                            bool atStart = seg == 0 && t <= 0.0, atEnd = seg == o.pts.Count - 2 && t >= 1.0;
                            if (atStart || atEnd)
                            {
                                double tu = Vector2.Dot(q - A, AB) / (len * len);
                                double over = (atStart ? -tu : tu - 1.0) * len;
                                if (over > 0.3)
                                {
                                    // beyond the end of the other way: if it carries on as a third way that one is the
                                    // partner; otherwise this point lies on the straight continuation of its surface
                                    if (cont[o.index, atStart ? 0 : 1] != null) continue;
                                    t = System.Math.Max(-2.0, System.Math.Min(3.0, tu));
                                }
                            }
                            Vector2 u = AB / len, foot = A + AB * (float)t;
                            double latO = Vector2.Dot(q - foot, new Vector2(-u.y, u.x));
                            int oo = off[o.index];
                            rs.Begin(near ? RowNear : RowTie, rw, near ? nearW : TieW);
                            rs.E(o0 + k, 1); if (sIdx != 0) rs.E(N + o0 + k, lat);
                            rs.E(oo + seg, -(1 - t)); rs.E(oo + seg + 1, -t);
                            rs.E(N + oo + seg, -(1 - tc) * latO); rs.E(N + oo + seg + 1, -tc * latO);
                            rs.End();
                            if (near) { nearTies++; continue; }
                            ties++;
                            if (sIdx == 0 && (endHost == null || o.index < endHost.index)) { endHost = o; ehSeg = seg; ehT = System.Math.Max(0.0, System.Math.Min(1.0, t)); ehU = u; ehLen = len; }
                        }
                    }
                    // an END of this way on a more important way (a T-junction): it also leaves along that way's
                    // surface, i.e. its first segment has the slope of the other surface in its own direction
                    if (endHost != null && (k == 0 || k == n - 1) && cont[rw.index, k == 0 ? 0 : 1] == null)
                    {
                        int kn = k == 0 ? 1 : n - 2;
                        Vector2 dv = rw.pts[kn] - rw.pts[k]; float L = dv.magnitude;
                        if (L > 0.05f)
                        {
                            dv /= L;
                            double nd = Vector2.Dot(new Vector2(-ehU.y, ehU.x), dv), ud = Vector2.Dot(ehU, dv);
                            int oo = off[endHost.index];
                            rs.Begin(RowTie, rw, 3e5 * L * L);
                            rs.E(o0 + kn, 1.0 / L); rs.E(o0 + k, -1.0 / L);
                            rs.E(N + oo + ehSeg, -(1 - ehT) * nd); rs.E(N + oo + ehSeg + 1, -ehT * nd);
                            rs.E(oo + ehSeg, ud / ehLen); rs.E(oo + ehSeg + 1, -ud / ehLen);
                            rs.End();
                        }
                    }
                }
            }

            int M = rs.kind.Count;
            int[] rStart = rs.start.ToArray(), rIdx = rs.idx.ToArray(); double[] rCoef = rs.coef.ToArray(), rW = rs.w.ToArray(), rRhs = rs.rhs.ToArray();
            // The solve takes several minutes; its result only depends on the rows, so it is kept between runs.
            ulong key = 1469598103934665603UL ^ (ulong)ProfileSolverVersion;
            void Mix(double v) { key = (key ^ (ulong)System.BitConverter.DoubleToInt64Bits(v)) * 1099511628211UL; }
            for (int i = 0; i < rIdx.Length; i++) { Mix(rIdx[i]); Mix(rCoef[i]); }
            for (int r = 0; r < M; r++) { Mix(rW[r]); Mix(rRhs[r]); Mix(rs.kind[r]); }
            string cachePath = System.IO.Path.Combine("Library", "NightShiftRoadProfiles.bin");
            bool cached = false;
            if (System.IO.File.Exists(cachePath))
            {
                var bytes = System.IO.File.ReadAllBytes(cachePath);
                if (bytes.Length == 12 + 16 * N && System.BitConverter.ToUInt64(bytes, 0) == key && System.BitConverter.ToInt32(bytes, 8) == N)
                { System.Buffer.BlockCopy(bytes, 12, x, 0, 16 * N); cached = true; }
            }
            // how far row r is over its limit (1 = at the limit; 0 for rows without one)
            double Over(int r)
            {
                int s = rStart[r];
                switch (rs.kind[r])
                {
                    case RowCurv: return System.Math.Abs((x[rIdx[s + 2]] - x[rIdx[s + 1]]) / rs.b[r] - (x[rIdx[s + 1]] - x[rIdx[s]]) / rs.a[r]) / PitchLimit(rs.way[r]);
                    case RowGrade: return System.Math.Abs((x[rIdx[s + 1]] - x[rIdx[s]]) / rs.a[r]) / GradeLimit(rs.way[r]);
                    case RowTiltMag: return System.Math.Abs(x[rIdx[s]]) / TiltLimit;
                    case RowTiltCurv: return System.Math.Abs(x[rIdx[s]] - 2 * x[rIdx[s + 1]] + x[rIdx[s + 2]]) * rs.a[r] / TiltBendLimit;
                    default: return 0;
                }
            }
            int rounds = 0, iters = 0, bad = 0, lastBad = -1, lastIters = -1;
            var sw = System.Diagnostics.Stopwatch.StartNew();
            for (; !cached && rounds < 60; rounds++)
            {
                iters += SolveRows(rStart, rIdx, rCoef, rW, rRhs, x);
                bad = 0;
                for (int r = 0; r < M; r++)
                {
                    double ov = Over(r); if (ov <= 1.0) continue;
                    bad++;
                    if (rs.kind[r] == RowGrade && rW[r] == 0)
                    {
                        int s = rStart[r];
                        rW[r] = 400.0 * rs.a[r] * rs.a[r]; rRhs[r] = (x[rIdx[s + 1]] > x[rIdx[s]] ? 1 : -1) * GradeLimit(rs.way[r]) * 0.96;
                    }
                    else rW[r] = System.Math.Min(rW[r] * System.Math.Max(3.0, System.Math.Min(30.0, 2.0 * ov * ov)), rs.kind[r] == RowTiltCurv ? 1e6 : 2e5);
                }
                var byKind = new int[8]; for (int r = 0; r < M; r++) if (Over(r) > 1.0) byKind[rs.kind[r]]++;
                Debug.Log($"[Night Shift] Road profiles: round {rounds + 1}, {iters} iterations so far, {bad} places over a limit (pitch {byKind[RowCurv]}, grade {byKind[RowGrade]}, cross-fall {byKind[RowTiltMag]}, cross-fall bend {byKind[RowTiltCurv]}) ({sw.Elapsed.TotalSeconds:F0} s).");
                if (bad == 0) break;
                if (rounds > 0 && bad == lastBad && iters == lastIters) break;      // everything left is already as stiff as allowed
                lastBad = bad; lastIters = iters;
            }
            if (cached)
            {   // verify the stored solution against the limits instead of trusting it
                for (int r = 0; r < M; r++) if (Over(r) > 1.001) bad++;
                Debug.Log("[Night Shift] Road profiles: reusing the stored solution (inputs unchanged).");
            }
            else
            {
                var bytes = new byte[12 + 16 * N];
                System.BitConverter.GetBytes(key).CopyTo(bytes, 0); System.BitConverter.GetBytes(N).CopyTo(bytes, 8);
                System.Buffer.BlockCopy(x, 0, bytes, 12, 16 * N);
                System.IO.File.WriteAllBytes(cachePath, bytes);
            }
            profileViolations = bad;
            if (bad > 0)
                for (int r = 0; r < M; r++)
                {
                    double ov = Over(r); if (ov <= 1.001) continue;
                    int vi = rIdx[rStart[r] + (rs.kind[r] == RowCurv || rs.kind[r] == RowTiltCurv ? 1 : 0)]; if (vi >= N) vi -= N;
                    int wi = 0; while (off[wi + 1] <= vi) wi++;
                    var pt = roadNet[wi].pts[vi - off[wi]];
                    Debug.LogWarning($"[Night Shift] Road profile over its limit: kind {rs.kind[r]} x{ov:F2} on way {roadNet[wi].id} ({roadNet[wi].hw}) at ({pt.x:F1}, {pt.y:F1}), weight {rW[r]:G3}");
                }
            double tieMax = 0, cut = 0, fill = 0, tiltMax = 0;
            for (int r = 0; r < M; r++)
            {
                int s = rStart[r];
                if (rs.kind[r] == RowTie) { double v = 0; for (int e = s; e < rStart[r + 1]; e++) v += rCoef[e] * x[rIdx[e]]; tieMax = System.Math.Max(tieMax, System.Math.Abs(v)); }
                else if (rs.kind[r] == RowFit && rW[r] < 20) { cut = System.Math.Max(cut, rRhs[r] - x[rIdx[s]]); fill = System.Math.Max(fill, x[rIdx[s]] - rRhs[r]); }
                else if (rs.kind[r] == RowTiltMag) tiltMax = System.Math.Max(tiltMax, System.Math.Abs(x[rIdx[s]]));
            }
            foreach (var rw in roadNet)
            {
                int n = rw.pts.Count;
                rw.h = new double[n]; rw.c = new double[n];
                System.Array.Copy(x, off[rw.index], rw.h, 0, n); System.Array.Copy(x, N + off[rw.index], rw.c, 0, n);
            }

            // extended stations: the surface carries on into the continuing way (or straight on at the end slope), so
            // the surface near the end of a way is shaped by what actually lies beyond it
            foreach (var rw in roadNet)
            {
                int n = rw.pts.Count;
                rw.ePts = new Vector2[n + 2 * Ext]; rw.eH = new double[n + 2 * Ext]; rw.eC = new double[n + 2 * Ext];
                for (int k = 0; k < n; k++) { rw.ePts[Ext + k] = rw.pts[k]; rw.eH[Ext + k] = rw.h[k]; rw.eC[Ext + k] = rw.c[k]; }
                for (int end = 0; end < 2; end++)
                {
                    var xp = new List<Vector2>(); var xh = new List<double>(); var xc = new List<double>();
                    var c = n >= 2 ? cont[rw.index, end] : null; bool cStart = n >= 2 && contStart[rw.index, end];
                    double sameDir = (end == 1) == cStart ? 1.0 : -1.0;
                    if (c != null)
                        for (int j = 1; j < c.pts.Count && xp.Count < Ext; j++) { int ci = cStart ? j : c.pts.Count - 1 - j; xp.Add(c.pts[ci]); xh.Add(c.h[ci]); xc.Add(sameDir * c.c[ci]); }
                    Vector2 E = end == 0 ? rw.pts[0] : rw.pts[n - 1]; double hE = end == 0 ? rw.h[0] : rw.h[n - 1], cE = end == 0 ? rw.c[0] : rw.c[n - 1];
                    int back = Mathf.Min(1, n - 1), bi = end == 0 ? back : n - 1 - back;
                    Vector2 lastP = xp.Count > 0 ? xp[xp.Count - 1] : E, prevP = xp.Count > 1 ? xp[xp.Count - 2] : xp.Count == 1 ? E : rw.pts[bi];
                    double lastH = xh.Count > 0 ? xh[xh.Count - 1] : hE, prevH = xh.Count > 1 ? xh[xh.Count - 2] : xh.Count == 1 ? hE : rw.h[bi];
                    double lastC = xc.Count > 0 ? xc[xc.Count - 1] : cE;
                    float run = Vector2.Distance(prevP, lastP);
                    Vector2 dir = run > 1e-3f ? (lastP - prevP) / run : Vector2.right;
                    double slope = run > 1e-3f ? System.Math.Max(-0.3, System.Math.Min(0.3, (lastH - prevH) / run)) : 0.0;
                    for (int j = 1; xp.Count < Ext; j++) { xp.Add(lastP + dir * (NetStep * j)); xh.Add(lastH + slope * NetStep * j); xc.Add(lastC); }
                    for (int j = 0; j < Ext; j++)
                    {
                        int idx = end == 0 ? Ext - 1 - j : Ext + n + j;
                        rw.ePts[idx] = xp[j]; rw.eH[idx] = xh[j]; rw.eC[idx] = xc[j];
                    }
                }
            }
            Debug.Log($"[Night Shift] Road profiles solved together: {roadNet.Count} ways, {N} stations, {ties} surface couplings between ways sharing ground, {nearTies} soft couplings between ways passing close by, {joins} way-to-way joins; {rounds + 1} rounds / {iters} CG iterations; places still over a pitch, grade or cross-fall limit: {bad}; largest coupling error {tieMax * 1000:F1} mm; deepest cutting {cut:F2} m, highest fill {fill:F2} m, steepest cross-fall {tiltMax * 100:F1} %.");
        }
        private const float NearGap = 1.6f; private const double NearW = 1500.0;   // ways passing within 1.6 m of each other
        private const double TieW = 3e6;      // couplings are effectively rigid; everything else gives way first

        /// <summary>Minimises the weighted squared residuals of the rows (preconditioned conjugate gradients, warm start from x).</summary>
        private static int SolveRows(int[] rStart, int[] rIdx, double[] rCoef, double[] rW, double[] rRhs, double[] x)
        {
            int n = x.Length, M = rW.Length;
            var diag = new double[n]; var bv = new double[n]; var r = new double[n]; var z = new double[n]; var p = new double[n]; var ap = new double[n];
            for (int q = 0; q < M; q++)
            {
                double w = rW[q]; if (w == 0) continue;
                for (int e = rStart[q]; e < rStart[q + 1]; e++) { diag[rIdx[e]] += w * rCoef[e] * rCoef[e]; bv[rIdx[e]] += w * rCoef[e] * rRhs[q]; }
            }
            for (int i = 0; i < n; i++) if (diag[i] <= 0) diag[i] = 1;
            // rows are applied on several threads, each adding into its own buffer
            int T = Mathf.Clamp(System.Environment.ProcessorCount - 1, 1, 8);
            var part = new double[T][]; for (int k = 0; k < T; k++) part[k] = new double[n];
            void Apply(double[] v, double[] y)
            {
                System.Threading.Tasks.Parallel.For(0, T, k =>
                {
                    var yk = part[k]; System.Array.Clear(yk, 0, n);
                    int q1 = (int)((long)M * (k + 1) / T);
                    for (int q = (int)((long)M * k / T); q < q1; q++)
                    {
                        double w = rW[q]; if (w == 0) continue;
                        int e0 = rStart[q], e1 = rStart[q + 1];
                        double s = 0; for (int e = e0; e < e1; e++) s += rCoef[e] * v[rIdx[e]];
                        s *= w;
                        for (int e = e0; e < e1; e++) yk[rIdx[e]] += rCoef[e] * s;
                    }
                });
                System.Threading.Tasks.Parallel.For(0, T, k =>
                {
                    int i1 = (int)((long)n * (k + 1) / T);
                    for (int i = (int)((long)n * k / T); i < i1; i++) { double s = 0; for (int j = 0; j < T; j++) s += part[j][i]; y[i] = s; }
                });
            }
            Apply(x, ap);
            double rz = 0, b2 = 0;
            for (int i = 0; i < n; i++) { r[i] = bv[i] - ap[i]; z[i] = r[i] / diag[i]; p[i] = z[i]; rz += r[i] * z[i]; b2 += bv[i] * bv[i] / diag[i]; }
            int it = 0;
            for (; it < 60000 && rz > 1e-22 * b2; it++)
            {
                Apply(p, ap);
                double pap = 0; for (int i = 0; i < n; i++) pap += p[i] * ap[i];
                if (pap <= 0) break;
                double al = rz / pap, rzN = 0;
                for (int i = 0; i < n; i++) { x[i] += al * p[i]; r[i] -= al * ap[i]; z[i] = r[i] / diag[i]; rzN += r[i] * z[i]; }
                double be = rzN / rz; rz = rzN;
                for (int i = 0; i < n; i++) p[i] = z[i] + be * p[i];
            }
            return it;
        }

        /// <summary>
        /// Height of one way's surface at p: its profile and cross-fall around the nearest station, averaged along the
        /// road with a narrow kernel (exact on the centreline, a few metres wide at the edges), which keeps it smooth
        /// on the inside of sharp bends where a plain "nearest point" would jump.
        /// </summary>
        private static float WayHeight(RoadWay w, Vector2 p, int seg)
        {
            const double eps2 = 0.08 * 0.08;
            int m = w.ePts.Length, c = seg + Ext;
            int k0 = Mathf.Max(0, c - 7), k1 = Mathf.Min(m - 2, c + 7);
            double num = 0, den = 0, latMax = w.half + 2.0;
            for (int k = k0; k <= k1; k++)
            {
                Vector2 A = w.ePts[k], AB = w.ePts[k + 1] - A;
                double L = AB.magnitude; if (L < 1e-4) continue;
                double ux = AB.x / L, uy = AB.y / L, px = A.x - p.x, py = A.y - p.y;
                double x0 = px * ux + py * uy, x1 = x0 + L;
                double a2 = px * px + py * py - x0 * x0; if (a2 < 0) a2 = 0; a2 += eps2;
                double a = System.Math.Sqrt(a2);
                double i0 = x1 / (2 * a2 * (x1 * x1 + a2)) - x0 / (2 * a2 * (x0 * x0 + a2)) + (System.Math.Atan(x1 / a) - System.Math.Atan(x0 / a)) / (2 * a2 * a);
                double i1 = -1.0 / (2 * (x1 * x1 + a2)) + 1.0 / (2 * (x0 * x0 + a2));
                double lat = px * uy - py * ux;                 // offset to the left of this segment
                lat = lat > latMax ? latMax : lat < -latMax ? -latMax : lat;
                double hA = w.eH[k] + w.eC[k] * lat, hB = w.eH[k + 1] + w.eC[k + 1] * lat;
                double slope = (hB - hA) / L;
                num += (hA - slope * x0) * i0 + slope * i1; den += i0;
            }
            return den > 0 ? (float)(num / den) : (float)w.eH[c];
        }

        private static readonly float[] dhBuf = new float[96];

        /// <summary>The design height field of the road network at p (NaN if no road within ~12 m).</summary>
        private static float DesignH(Vector2 p)
        {
            int n = QueryWays(p);
            if (n == 0) return float.NaN;
            // pass 1: every way's own surface, its weight (full inside the way, falling off smoothly - no crease at
            // its edge - within about a metre outside), and how much of p it really covers
            float cover = 0f, pavedS = 99f;
            for (int i = 0; i < n; i++) if (wayHits[i].w.Paved) pavedS = Mathf.Min(pavedS, wayHits[i].d - wayHits[i].half);
            // on a carriageway the carriageway alone decides: a path or flight of steps that crosses or joins it
            // starts its own gradient at the edge of the asphalt, not on it
            float offRoad = SStep(-0.1f, 0.5f, pavedS);
            for (int i = 0; i < n; i++)
            {
                var w = wayHits[i].w; float s = wayHits[i].d - wayHits[i].half;
                dhA[i] = 0f; dhCov[i] = 0f; dhFade[i] = 1f;
                if (s >= 12f) continue;
                if (!w.Paved && offRoad <= 0f) continue;
                dhBuf[i] = WayHeight(w, p, wayHits[i].seg);
                float so = Mathf.Max(s, 0f), q = so * so + 0.25f;
                dhA[i] = (1f - SStep(8f, 12f, s)) / (q * q);
                if (!w.Paved) dhA[i] *= offRoad;
                float inside = 1f - SStep(0f, 0.8f, s);
                int sg = wayHits[i].seg, last = w.pts.Count - 1; float tt = wayHits[i].t;
                bool beyondStart = sg == 0 && tt <= 0f, beyondEnd = sg == last - 1 && tt >= 1f;
                if (beyondStart || beyondEnd)
                {
                    Vector2 e0 = beyondStart ? w.pts[0] : w.pts[last], e1 = beyondStart ? w.pts[1] : w.pts[last - 1];
                    float over = Vector2.Dot(p - e0, (e0 - e1).normalized);
                    if (over > 0f) dhFade[i] = 1f - SStep(0f, 1.2f, over);
                }
                dhCov[i] = inside * dhFade[i];
                cover += dhCov[i];
            }
            // pass 2: beyond its own end a way hands the surface over to whatever else really lies there (the road
            // it ends on, the street it continues as); a dead end with nothing else keeps its own surface
            double num = 0, den = 0;
            for (int i = 0; i < n; i++)
            {
                float a = dhA[i]; if (a <= 0f) continue;
                if (dhFade[i] < 1f) a *= Mathf.Lerp(1f, Mathf.Max(0.002f, dhFade[i]), Mathf.Clamp01(cover - dhCov[i]));
                num += a * dhBuf[i]; den += a;
            }
            return den > 0 ? (float)(num / den) : float.NaN;
        }
        private static readonly float[] dhA = new float[96], dhCov = new float[96], dhFade = new float[96];
        /// <summary>Top of the carriageway surface at p as designed (falls back to the terrain away from roads).</summary>
        private static float DesignTop(Vector2 p)
        {
            float h = DesignH(p);
            return float.IsNaN(h) ? GroundY(p) : h + SurfaceLift;
        }

        /// <summary>Top of whatever surface is designed at p: asphalt, or the raised sidewalk / path beside the main road.</summary>
        private static float SurfaceTop(Vector2 p)
        {
            var f = Fields(p);
            float h = DesignH(p);
            if (float.IsNaN(h)) return GroundY(p);
            return h + SurfaceLift + (f.paved < 0f ? 0f : Raise(p, f.main));
        }
    }
}
