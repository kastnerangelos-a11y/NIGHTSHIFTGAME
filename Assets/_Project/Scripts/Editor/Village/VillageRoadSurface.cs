using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Road surface mesher. The whole network (carriageways with rounded junction corners, sidewalks with granite
    /// kerbs, tracks, footpaths, steps) is cut out of ONE regular 0.75 m grid: each grid cell is clipped against the
    /// surface outlines of the road model and handed to the surface it belongs to. Neighbouring surfaces share their
    /// boundary exactly, and every vertex takes its height from the single design height field, so there are no
    /// overlapping pieces, no seams, no gaps and no steps to patch. Built in 96 m tiles, each with its own collider.
    /// </summary>
    public static partial class VillageBuilder
    {
        private const float SurfCell = 0.75f;
        private const int TileCells = 128, TileDim = TileCells + 3;
        private const int LayerCount = 7;      // 0 asphalt, 1 old asphalt, 2 kerb stone, 3 sidewalk, 4 gravel, 5 footpath, 6 steps

        private struct PV { public Vector2 p; public SurfF f; public int tag; }

        private static float LayerF(in SurfF f, int layer)
        {
            switch (layer)
            {
                case 0: return f.hi;
                case 1: return f.paved;
                case 2: return Mathf.Max(f.side, f.paved - 0.15f);
                case 3: return f.side;
                case 4: return f.gravel;
                case 5: return f.foot;
                default: return f.steps;
            }
        }

        private static float Snap0(float v) => Mathf.Abs(v) < 0.012f ? 0f : v;

        /// <summary>Fields at a point on a cut, with near-zero values snapped to exactly zero (no sliver polygons).</summary>
        private static SurfF CutFields(Vector2 p)
        {
            var f = Fields(p);
            f.hi = Snap0(f.hi); f.paved = Snap0(f.paved); f.side = Snap0(f.side); f.gravel = Snap0(f.gravel); f.foot = Snap0(f.foot); f.steps = Snap0(f.steps);
            return f;
        }

        private static readonly float[] clipVal = new float[16];

        /// <summary>Keeps the part of a convex polygon where the layer's field is negative (or non-negative). Edges created
        /// by the cut are tagged.</summary>
        private static void ClipPoly(List<PV> src, int layer, bool keepNeg, int tag, List<PV> dst)
        {
            dst.Clear();
            int n = src.Count;
            for (int i = 0; i < n; i++) clipVal[i] = LayerF(src[i].f, layer);
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                float va = clipVal[i], vb = clipVal[j];
                bool ia = keepNeg ? va < 0f : va >= 0f, ib = keepNeg ? vb < 0f : vb >= 0f;
                if (ia) dst.Add(src[i]);
                if (ia == ib) continue;
                // crossing point, computed from the lexicographically smaller end so both sides of an edge agree
                PV a = src[i], b = src[j]; float fa = va, fb = vb;
                if (b.p.x < a.p.x || (b.p.x == a.p.x && b.p.y < a.p.y)) { var tp = a; a = b; b = tp; float tf = fa; fa = fb; fb = tf; }
                float t = Mathf.Clamp(fa / (fa - fb), 0.01f, 0.99f);
                var x = new PV { p = Vector2.Lerp(a.p, b.p, t) };
                x.f = CutFields(x.p);
                x.tag = ia ? tag : src[i].tag;
                dst.Add(x);
            }
        }

        private static void BuildRoadSurface(Transform parent, Material[] layerMats, float[] layerUv, Material kerbMat, Material soilMat, MeshBuilder details, Material wallMat, MeshBuilder walls)
        {
            var rect = map.DemRect;
            int nx = Mathf.CeilToInt(rect.width / SurfCell), nz = Mathf.CeilToInt(rect.height / SurfCell);
            var fc = new SurfF[TileDim * TileDim]; var fHave = new bool[TileDim * TileDim];
            var hc = new float[TileDim * TileDim]; var hHave = new bool[TileDim * TileDim];
            var poly = new List<PV>(12); var inside = new List<PV>(12); var rest = new List<PV>(12);
            var cellPolys = new List<(List<PV> pg, int layer)>(8); var onEdge = new List<(float t, PV v)>(8);
            string assetPath = ModelDir + "/Roads_Surface.asset";
            AssetDatabase.DeleteAsset(assetPath);
            bool assetCreated = false;
            int tiles = 0, cells = 0, totalTris = 0, kerbFaces = 0, filled = 0, saddles = 0;
            float wallLen = 0f, parapetLen = 0f, wallMax = 0f;

            // Retaining walls: where the edge of a surface stands well above the ground beside it (a road built up
            // along a slope, a path running below a street, the cut of the station forecourt) the edge gets a concrete
            // wall down into the ground instead of a strip of soil, and a parapet once the drop is more than a metre.
            var groundMin = new Dictionary<(int, int), float>();
            float GroundMin(Vector2 p)
            {
                var key = (Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f));
                if (groundMin.TryGetValue(key, out float g)) return g;
                g = float.MaxValue;
                for (int a = 0; a < 8; a++)
                {
                    var dir = new Vector2(Mathf.Cos(a * Mathf.PI / 4f), Mathf.Sin(a * Mathf.PI / 4f));
                    g = Mathf.Min(g, Mathf.Min(GroundY(p + dir * 0.6f), GroundY(p + dir * 1.2f)));
                }
                groundMin[key] = g;
                return g;
            }
            bool Wall(in PV a, in PV b, float ya, float yb, Vector2 o, float len)
            {
                float ga = GroundMin(a.p), gb = GroundMin(b.p);
                float da = ya - ga, db = yb - gb;
                if (Mathf.Max(da, db) < 0.45f) return false;
                float sa = SStep(1.0f, 1.5f, da), sb = SStep(1.0f, 1.5f, db);
                var o3 = new Vector3(o.x, 0, o.y);
                Vector3 A = new Vector3(a.p.x, ya, a.p.y), B = new Vector3(b.p.x, yb, b.p.y);
                Vector3 Ao = A + o3 * (0.22f * sa), Bo = B + o3 * (0.22f * sb);
                float pa = 0.9f * sa, pb = 0.9f * sb;
                float ba = Mathf.Min(ga - 0.5f, ya - 0.45f), bb = Mathf.Min(gb - 0.5f, yb - 0.45f);
                float u = len / 2f;
                walls.QuadFacing(wallMat, new Vector3(Ao.x, ba, Ao.z), Ao + Vector3.up * pa, Bo + Vector3.up * pb, new Vector3(Bo.x, bb, Bo.z), o3,
                    new Vector2(0, 0), new Vector2(0, (ya + pa - ba) / 2f), new Vector2(u, (yb + pb - bb) / 2f), new Vector2(u, 0));
                if (pa > 0.01f || pb > 0.01f)
                {
                    walls.QuadFacing(wallMat, A, A + Vector3.up * pa, B + Vector3.up * pb, B, -o3, new Vector2(0, 0), new Vector2(0, pa / 2f), new Vector2(u, pb / 2f), new Vector2(u, 0));
                    walls.QuadFacing(wallMat, A + Vector3.up * pa, Ao + Vector3.up * pa, Bo + Vector3.up * pb, B + Vector3.up * pb, Vector3.up, new Vector2(0, 0), new Vector2(0, 0.11f), new Vector2(u, 0.11f), new Vector2(u, 0));
                    parapetLen += len;
                }
                wallLen += len; wallMax = Mathf.Max(wallMax, Mathf.Max(da, db));
                return true;
            }

            for (int tz = 0; tz * TileCells < nz; tz++)
            for (int tx = 0; tx * TileCells < nx; tx++)
            {
                // any road near this tile?
                bool any = false;
                for (int a = 0; a <= 12 && !any; a++) for (int b = 0; b <= 12 && !any; b++)
                    any = NearNet(new Vector2(rect.xMin + (tx * TileCells + a * TileCells / 12f) * SurfCell, rect.yMin + (tz * TileCells + b * TileCells / 12f) * SurfCell));
                if (!any) continue;
                System.Array.Clear(fHave, 0, fHave.Length); System.Array.Clear(hHave, 0, hHave.Length);
                int gx0 = tx * TileCells, gz0 = tz * TileCells;
                Vector2 P(int ix, int iz) => new Vector2(rect.xMin + (gx0 + ix) * SurfCell, rect.yMin + (gz0 + iz) * SurfCell);
                SurfF F(int ix, int iz)
                {
                    int k = (iz + 1) * TileDim + ix + 1;
                    if (!fHave[k]) { fc[k] = Fields(P(ix, iz)); fHave[k] = true; }
                    return fc[k];
                }
                float H(int ix, int iz)
                {
                    int k = (iz + 1) * TileDim + ix + 1;
                    if (!hHave[k]) { var p = P(ix, iz); float h = DesignH(p); hc[k] = float.IsNaN(h) ? GroundY(p) - SurfaceLift : h; hHave[k] = true; }
                    return hc[k];
                }
                var cutH = new Dictionary<(int, int), float>();
                float HAt(Vector2 p)
                {
                    float fx = (p.x - rect.xMin) / SurfCell - gx0, fz = (p.y - rect.yMin) / SurfCell - gz0;
                    int ix = Mathf.RoundToInt(fx), iz = Mathf.RoundToInt(fz);
                    if (Mathf.Abs(fx - ix) < 1e-3f && Mathf.Abs(fz - iz) < 1e-3f && ix >= -1 && iz >= -1 && ix <= TileCells + 1 && iz <= TileCells + 1) return H(ix, iz);
                    var key = (Mathf.RoundToInt(p.x * 500f), Mathf.RoundToInt(p.y * 500f));
                    if (!cutH.TryGetValue(key, out float h)) { h = DesignH(p); if (float.IsNaN(h)) h = GroundY(p) - SurfaceLift; cutH[key] = h; }
                    return h;
                }
                Vector3 NormalAt(Vector2 p)
                {
                    float fx = (p.x - rect.xMin) / SurfCell - gx0, fz = (p.y - rect.yMin) / SurfCell - gz0;
                    int ix = Mathf.RoundToInt(fx), iz = Mathf.RoundToInt(fz);
                    float dx, dz;
                    if (Mathf.Abs(fx - ix) < 1e-3f && Mathf.Abs(fz - iz) < 1e-3f && ix >= 0 && iz >= 0 && ix <= TileCells && iz <= TileCells)
                    { dx = (H(ix + 1, iz) - H(ix - 1, iz)) / (2f * SurfCell); dz = (H(ix, iz + 1) - H(ix, iz - 1)) / (2f * SurfCell); }
                    else
                    {
                        const float e = 0.5f;
                        dx = (HAt(p + new Vector2(e, 0)) - HAt(p - new Vector2(e, 0))) / (2f * e); dz = (HAt(p + new Vector2(0, e)) - HAt(p - new Vector2(0, e))) / (2f * e);
                    }
                    return new Vector3(-dx, 1f, -dz).normalized;
                }

                var mb = new MeshBuilder();
                var vmap = new Dictionary<(int, int, int), int>();
                int Vtx(in PV v, int layer)
                {
                    var key = (Mathf.RoundToInt(v.p.x * 500f), Mathf.RoundToInt(v.p.y * 500f), layer);
                    if (vmap.TryGetValue(key, out int idx)) return idx;
                    float y = HAt(v.p) + SurfaceLift + (layer >= 2 ? Raise(v.p, v.f.main) : 0f);
                    idx = mb.Vert(new Vector3(v.p.x, y, v.p.y), v.p / layerUv[layer], NormalAt(v.p));
                    vmap[key] = idx;
                    return idx;
                }
                void Emit(List<PV> pg, int layer, bool fromCentre = false)
                {
                    int n = pg.Count; if (n < 3) return;
                    float area = 0f;
                    for (int i = 0, j = n - 1; i < n; j = i++) area += pg[j].p.x * pg[i].p.y - pg[i].p.x * pg[j].p.y;
                    if (Mathf.Abs(area) < 2e-5f) return;
                    if (fromCentre)
                    {   // a polygon with extra vertices on its edges: fan from the middle so every edge piece gets a triangle
                        Vector2 mid = Vector2.zero; foreach (var v in pg) mid += v.p; mid /= n;
                        var pc = new PV { p = mid, f = Fields(mid), tag = -1 };
                        int vc = Vtx(pc, layer);
                        for (int i = 0; i < n; i++)
                        {
                            int a = Vtx(pg[i], layer), b = Vtx(pg[(i + 1) % n], layer);
                            if (a == vc || b == vc || a == b) continue;
                            if (area > 0f) mb.Tri(layerMats[layer], vc, b, a); else mb.Tri(layerMats[layer], vc, a, b);
                            totalTris++;
                        }
                    }
                    else
                    {
                        int v0 = Vtx(pg[0], layer);
                        for (int i = 1; i + 1 < n; i++)
                        {
                            int a = Vtx(pg[i], layer), b = Vtx(pg[i + 1], layer);
                            if (a == v0 || b == v0 || a == b) continue;
                            if (area > 0f) mb.Tri(layerMats[layer], v0, b, a); else mb.Tri(layerMats[layer], v0, a, b);   // clockwise seen from above
                            totalTris++;
                        }
                    }
                    // faces along the outline: kerb faces where a raised surface begins, soil skirts where the ground begins
                    Vector2 cen = Vector2.zero; foreach (var v in pg) cen += v.p; cen /= n;
                    for (int i = 0; i < n; i++)
                    {
                        if (pg[i].tag != layer || layer == 2) continue;
                        PV a = pg[i], b = pg[(i + 1) % n];
                        var ab = b.p - a.p; float len = ab.magnitude; if (len < 0.02f) continue;
                        if (layer == 0 && a.f.paved < 0f && b.f.paved < 0f) continue;       // old asphalt carries on beyond
                        var o = new Vector2(ab.y, -ab.x) / len; var mid = (a.p + b.p) * 0.5f;
                        if (Vector2.Dot(o, mid - cen) < 0f) o = -o;
                        var fq = Fields(mid + o * 0.08f);
                        float ya = HAt(a.p) + SurfaceLift, yb = HAt(b.p) + SurfaceLift;
                        var o3 = new Vector3(o.x, 0, o.y);
                        if (layer <= 1)
                        {
                            bool raisedBeyond = Mathf.Min(fq.side, fq.Walk) < 0f;
                            float ra = Raise(a.p, a.f.main), rb = Raise(b.p, b.f.main);
                            if (raisedBeyond && Mathf.Max(ra, rb) > 0.004f)
                            {
                                mb.QuadFacing(kerbMat, new Vector3(a.p.x, ya - 0.04f, a.p.y), new Vector3(a.p.x, ya + ra, a.p.y), new Vector3(b.p.x, yb + rb, b.p.y), new Vector3(b.p.x, yb - 0.04f, b.p.y), -o3,
                                    new Vector2(0, 0), new Vector2(0, 0.3f), new Vector2(len / 0.6f, 0.3f), new Vector2(len / 0.6f, 0));
                                kerbFaces++;
                            }
                            else if (!raisedBeyond && !Wall(a, b, ya, yb, o, len))
                                details.QuadFacing(soilMat, new Vector3(a.p.x, ya - 0.4f, a.p.y), new Vector3(a.p.x, ya, a.p.y), new Vector3(b.p.x, yb, b.p.y), new Vector3(b.p.x, yb - 0.4f, b.p.y), o3,
                                    Vector2.zero, Vector2.up * 0.2f, new Vector2(len, 0.2f), new Vector2(len, 0));
                        }
                        else if (fq.Any >= 0f)
                        {
                            ya += Raise(a.p, a.f.main); yb += Raise(b.p, b.f.main);
                            if (!Wall(a, b, ya, yb, o, len)) details.QuadFacing(soilMat, new Vector3(a.p.x, ya - 0.45f, a.p.y), new Vector3(a.p.x, ya, a.p.y), new Vector3(b.p.x, yb, b.p.y), new Vector3(b.p.x, yb - 0.45f, b.p.y), o3,
                                Vector2.zero, Vector2.up * 0.2f, new Vector2(len, 0.2f), new Vector2(len, 0));
                        }
                    }
                }

                // Hands a convex piece of a cell to the surfaces it belongs to, layer after layer.
                void Cut(List<PV> pg, int layer0)
                {
                    for (int layer = layer0; layer < LayerCount && pg.Count >= 3; layer++)
                    {
                        bool anyIn = false, allIn = true; int changes = 0;
                        for (int i = 0; i < pg.Count; i++)
                        {
                            bool a = LayerF(pg[i].f, layer) < 0f, b = LayerF(pg[(i + 1) % pg.Count].f, layer) < 0f;
                            if (a) anyIn = true; else allIn = false;
                            if (a != b) changes++;
                        }
                        if (!anyIn) continue;
                        if (allIn) { cellPolys.Add((pg, layer)); return; }
                        if (changes > 2)
                        {   // the outline enters and leaves more than once (two surfaces touching corner to corner): one
                            // straight cut cannot separate that, so split the piece into triangles and cut each
                            Vector2 mid = Vector2.zero; foreach (var v in pg) mid += v.p; mid /= pg.Count;
                            var pc = new PV { p = mid, f = CutFields(mid), tag = -1 };
                            for (int i = 0; i < pg.Count; i++)
                            {
                                PV a = pg[i], b = pg[(i + 1) % pg.Count]; b.tag = -1;
                                saddles++;
                                Cut(new List<PV> { a, b, pc }, layer);
                            }
                            return;
                        }
                        ClipPoly(pg, layer, true, layer, inside);
                        if (inside.Count >= 3) cellPolys.Add((new List<PV>(inside), layer));
                        ClipPoly(pg, layer, false, -2, rest);
                        pg = new List<PV>(rest);
                    }
                    // What is left belongs to no surface going by its corners. Where two surfaces merge inside the cell
                    // (a path running into steps) their straight cuts need not meet, and the model can still put a
                    // surface in between: fill those parts with whichever surface is nearest there.
                    if (pg.Count >= 3)
                    {
                        Vector2 mid = Vector2.zero; foreach (var v in pg) mid += v.p; mid /= pg.Count;
                        var pc = new PV { p = mid, f = Fields(mid), tag = -1 };
                        for (int i = 0; i < pg.Count; i++)
                        {
                            PV a = pg[i], b = pg[(i + 1) % pg.Count];
                            var fm = Fields((a.p + b.p + mid) / 3f);
                            if (fm.Any >= -0.01f) continue;
                            int bl = 0; float bv = 99f;
                            for (int l = 0; l < LayerCount; l++) { if (l == 2) continue; float lv = LayerF(fm, l); if (lv < bv) { bv = lv; bl = l; } }
                            a.tag = -1; b.tag = -1;
                            cellPolys.Add((new List<PV> { a, b, pc }, bl)); filled++;
                        }
                    }
                }

                for (int iz = 0; iz < TileCells && gz0 + iz < nz; iz++)
                for (int ix = 0; ix < TileCells && gx0 + ix < nx; ix++)
                {
                    if (!NearNet(P(ix, iz) + new Vector2(SurfCell, SurfCell) * 0.5f)) continue;
                    SurfF f00 = F(ix, iz), f01 = F(ix, iz + 1), f11 = F(ix + 1, iz + 1), f10 = F(ix + 1, iz);
                    if (f00.Any >= 0f && f01.Any >= 0f && f11.Any >= 0f && f10.Any >= 0f) continue;
                    cells++;
                    poly.Clear();
                    poly.Add(new PV { p = P(ix, iz), f = f00, tag = -1 }); poly.Add(new PV { p = P(ix, iz + 1), f = f01, tag = -1 });
                    poly.Add(new PV { p = P(ix + 1, iz + 1), f = f11, tag = -1 }); poly.Add(new PV { p = P(ix + 1, iz), f = f10, tag = -1 });
                    if (f00.hi < 0f && f01.hi < 0f && f11.hi < 0f && f10.hi < 0f) { Emit(poly, 0); continue; }
                    cellPolys.Clear();
                    Cut(new List<PV>(poly), 0);
                    // Pieces of one cell are cut one after the other, so a later cut can end ON the edge of an earlier
                    // piece. Give that edge the same vertex, otherwise the two sides would not share it (a hairline seam).
                    for (int a = 0; a < cellPolys.Count; a++)
                    {
                        var pg = cellPolys[a].pg; bool split = false;
                        for (int i = 0; cellPolys.Count > 1 && i < pg.Count; i++)
                        {
                            PV A = pg[i], B = pg[(i + 1) % pg.Count];
                            Vector2 ab = B.p - A.p; float l2 = ab.sqrMagnitude; if (l2 < 1e-5f) continue;
                            float len = Mathf.Sqrt(l2);
                            onEdge.Clear();
                            for (int b = 0; b < cellPolys.Count; b++)
                            {
                                if (b == a) continue;
                                foreach (var v in cellPolys[b].pg)
                                {
                                    float t = Vector2.Dot(v.p - A.p, ab) / l2;
                                    if (t * len < 0.003f || (1f - t) * len < 0.003f) continue;
                                    if ((A.p + ab * t - v.p).sqrMagnitude > 2.5e-7f) continue;       // 0.5 mm off the edge: not on it
                                    bool dup = false; foreach (var e in onEdge) if (Mathf.Abs(e.t - t) * len < 0.003f) { dup = true; break; }
                                    if (!dup) onEdge.Add((t, v));
                                }
                            }
                            if (onEdge.Count == 0) continue;
                            onEdge.Sort((p, q) => p.t.CompareTo(q.t));
                            for (int k = 0; k < onEdge.Count; k++) { var v = onEdge[k].v; v.tag = A.tag; pg.Insert(i + 1 + k, v); }
                            i += onEdge.Count; split = true;
                        }
                        Emit(pg, cellPolys[a].layer, split);
                    }
                }
                if (mb.IsEmpty) continue;
                string name = $"Roads_Surface_{tx}_{tz}";
                var mesh = mb.ToMesh(name, out var mats);
                if (!assetCreated) { AssetDatabase.CreateAsset(mesh, assetPath); assetCreated = true; } else AssetDatabase.AddObjectToAsset(mesh, assetPath);
                var go = new GameObject(name);
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                go.AddComponent<MeshCollider>().sharedMesh = mesh;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic);
                tiles++;
            }
            Debug.Log($"[Night Shift] Road surface: {tiles} tiles, {cells} grid cells, {totalTris} triangles, {kerbFaces} kerb faces, {filled} merge fills, {saddles} corner-to-corner splits (one continuous surface, {SurfCell} m grid). Retaining walls: {wallLen:F0} m, {parapetLen:F0} m of them with a parapet, highest {wallMax:F2} m.");
        }
    }
}
