using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace NightShift.EditorTools.Village
{
    /// <summary>
    /// Accumulates geometry into one mesh with one submesh per material. Besides flat quads/boxes it builds
    /// real modelled shapes: bevelled (rounded) boxes, lathe/revolved profiles (bottles, cans, cups, knobs),
    /// swept tubes (hoses, cables, handles, rails), extruded outlines (keys, brackets, signs) and pillow bags
    /// (chips packets). Smooth shapes share vertices and carry explicit normals.
    /// </summary>
    public class MeshBuilder
    {
        public readonly List<Vector3> V = new List<Vector3>();
        public readonly List<Vector2> UV = new List<Vector2>();
        public readonly List<Vector3> N = new List<Vector3>();   // zero = recalculated
        private readonly Dictionary<Material, List<int>> tris = new Dictionary<Material, List<int>>();
        private readonly List<Material> order = new List<Material>();

        public int VertexCount => V.Count;

        /// <summary>Optional transform applied to everything added afterwards (local modelling space → mesh space).</summary>
        public Matrix4x4 Xf = Matrix4x4.identity;
        public void Push(Vector3 pos, Quaternion rot) => Xf = Xf * Matrix4x4.TRS(pos, rot, Vector3.one);
        public void ResetXf() => Xf = Matrix4x4.identity;

        private List<int> T(Material m)
        {
            if (!tris.TryGetValue(m, out var l)) { l = new List<int>(); tris[m] = l; order.Add(m); }
            return l;
        }

        public int Vert(Vector3 p, Vector2 uv, Vector3 n = default)
        {
            V.Add(Xf.MultiplyPoint3x4(p)); UV.Add(uv);
            N.Add(n == Vector3.zero ? Vector3.zero : Xf.MultiplyVector(n).normalized);
            return V.Count - 1;
        }

        public void Tri(Material m, int a, int b, int c) { var t = T(m); t.Add(a); t.Add(b); t.Add(c); }

        /// <summary>Quad with corners in clockwise order as seen from the visible side.</summary>
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = Vert(a, ua); Vert(b, ub); Vert(c, uc); Vert(d, ud);
            var t = T(m);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// <summary>Quad (clockwise from the visible side) with explicit per-corner normals (smooth shading across quads).</summary>
        public void QuadN(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 na, Vector3 nb, Vector3 nc, Vector3 nd, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            int i = Vert(a, ua, na); Vert(b, ub, nb); Vert(c, uc, nc); Vert(d, ud, nd);
            var t = T(m);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
            t.Add(i); t.Add(i + 2); t.Add(i + 3);
        }

        /// <summary>Triangle that faces up (+Y) whatever order the corners come in.</summary>
        public void TriUp(Material m, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc, Vector3 na, Vector3 nb, Vector3 nc)
        {
            if (Vector3.Cross(b - a, c - a).y < 0) { (b, c) = (c, b); (ub, uc) = (uc, ub); (nb, nc) = (nc, nb); }
            int i = Vert(a, ua, na); Vert(b, ub, nb); Vert(c, uc, nc);
            var t = T(m);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Quad that faces <paramref name="normal"/> whatever order the corners come in (a,b,c,d still go around the quad).</summary>
        public void QuadFacing(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 normal, Vector2 ua, Vector2 ub, Vector2 uc, Vector2 ud)
        {
            var xa = Xf.MultiplyPoint3x4(a); var xb = Xf.MultiplyPoint3x4(b); var xc = Xf.MultiplyPoint3x4(c);
            if (Vector3.Dot(Vector3.Cross(xb - xa, xc - xa), Xf.MultiplyVector(normal)) >= 0f) Quad(m, a, b, c, d, ua, ub, uc, ud);
            else Quad(m, d, c, b, a, ud, uc, ub, ua);
        }

        public void Tri(Material m, Vector3 a, Vector3 b, Vector3 c, Vector2 ua, Vector2 ub, Vector2 uc)
        {
            int i = Vert(a, ua); Vert(b, ub); Vert(c, uc);
            var t = T(m);
            t.Add(i); t.Add(i + 1); t.Add(i + 2);
        }

        /// <summary>Axis box rotated by yaw (degrees) around its centre. UVs scaled to metres / uvScale.</summary>
        public void Box(Material m, Vector3 center, Vector3 size, float yaw, float uvScale = 1f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + q * new Vector3(x * h.x, y * h.y, z * h.z);
            Vector2 U(float a, float b) => new Vector2(a / uvScale, b / uvScale);
            Quad(m, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), U(0, 0), U(0, size.y), U(size.z, size.y), U(size.z, 0));
            Quad(m, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), U(0, 0), U(0, size.y), U(size.z, size.y), U(size.z, 0));
            Quad(m, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), U(0, 0), U(0, size.y), U(size.x, size.y), U(size.x, 0));
            Quad(m, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), U(0, 0), U(0, size.y), U(size.x, size.y), U(size.x, 0));
            Quad(m, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), U(0, 0), U(0, size.z), U(size.x, size.z), U(size.x, 0));
            Quad(m, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), U(0, 0), U(0, size.z), U(size.x, size.z), U(size.x, 0));
        }

        /// <summary>Axis box with every face mapped 0..1 (packaging labels). Front (+Z) shows the full label.</summary>
        public void BoxUnit(Material m, Vector3 center, Vector3 size, float yaw = 0f)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            Vector3 h = size * 0.5f;
            Vector3 P(float x, float y, float z) => center + q * new Vector3(x * h.x, y * h.y, z * h.z);
            Vector2 a = new Vector2(0, 0), b = new Vector2(0, 1), c = new Vector2(1, 1), d = new Vector2(1, 0);
            Quad(m, P(1, -1, -1), P(1, 1, -1), P(1, 1, 1), P(1, -1, 1), a, b, c, d);
            Quad(m, P(-1, -1, 1), P(-1, 1, 1), P(-1, 1, -1), P(-1, -1, -1), a, b, c, d);
            Quad(m, P(1, -1, 1), P(1, 1, 1), P(-1, 1, 1), P(-1, -1, 1), a, b, c, d);
            Quad(m, P(-1, -1, -1), P(-1, 1, -1), P(1, 1, -1), P(1, -1, -1), a, b, c, d);
            Vector2 t0 = new Vector2(0, 0.95f), t1 = new Vector2(1, 1);
            Quad(m, P(-1, 1, -1), P(-1, 1, 1), P(1, 1, 1), P(1, 1, -1), t0, new Vector2(0, 1), t1, new Vector2(1, 0.95f));
            Quad(m, P(-1, -1, 1), P(-1, -1, -1), P(1, -1, -1), P(1, -1, 1), t0, new Vector2(0, 1), t1, new Vector2(1, 0.95f));
        }

        // ------------------------------------------------------------------ modelled shapes

        /// <summary>
        /// Box with rounded edges and corners (radius r). seg = subdivisions per rounded edge.
        /// unitUV: every face maps 0..1 (labels, panels); otherwise UVs are metres / uvScale.
        /// </summary>
        public void RoundedBox(Material m, Vector3 center, Vector3 size, float r, Quaternion rot, int seg = 3, bool unitUV = false, float uvScale = 1f)
        {
            Vector3 h = size * 0.5f;
            r = Mathf.Min(r, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.999f);
            var inner = h - Vector3.one * r;
            float[] Coords(float half, float inn)
            {
                var l = new List<float>();
                for (int k = 0; k <= seg; k++) l.Add(-half + (half - inn) * (1f - Mathf.Cos(k / (float)seg * Mathf.PI * 0.5f)));
                if (inn > 1e-4f) l.Add(inn);
                for (int k = seg - 1; k >= 0; k--) l.Add(half - (half - inn) * (1f - Mathf.Cos(k / (float)seg * Mathf.PI * 0.5f)));
                if (inn <= 1e-4f) l.RemoveAt(seg); // centre duplicated when the face is all bevel
                return l.ToArray();
            }
            var cx = Coords(h.x, inner.x); var cy = Coords(h.y, inner.y); var cz = Coords(h.z, inner.z);
            // each face: (normal axis, sign, u axis, v axis)
            void Face(int axis, float sign)
            {
                int ua = axis == 0 ? 2 : 0, va = axis == 1 ? 2 : 1;
                float[] cu = ua == 0 ? cx : cz, cv = va == 1 ? cy : cz;
                int nu = cu.Length, nv = cv.Length, baseI = V.Count;
                float hu = ua == 0 ? h.x : h.z, hv = va == 1 ? h.y : h.z;
                for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    var p = Vector3.zero;
                    p[axis] = sign * h[axis]; p[ua] = cu[i]; p[va] = cv[j];
                    var c = new Vector3(Mathf.Clamp(p.x, -inner.x, inner.x), Mathf.Clamp(p.y, -inner.y, inner.y), Mathf.Clamp(p.z, -inner.z, inner.z));
                    var n = (p - c); n = n.sqrMagnitude > 1e-10f ? n.normalized : Vector3.zero; if (n == Vector3.zero) n[axis] = sign;
                    var pos = c + n * r;
                    float u = unitUV ? (cu[i] + hu) / (2 * hu) : (cu[i] + hu) / uvScale;
                    float v = unitUV ? (cv[j] + hv) / (2 * hv) : (cv[j] + hv) / uvScale;
                    // keep text/labels readable: mirror u on faces seen from the "negative" side
                    bool flip = (axis == 0 && sign < 0) || (axis == 2 && sign > 0) || (axis == 1 && sign < 0);
                    if (flip) u = unitUV ? 1f - u : -u;
                    Vert(center + rot * pos, new Vector2(u, v), rot * n);
                }
                // winding: clockwise from outside
                // on +X, +Y and -Z the u axis runs to the viewer's right → (a,b,c) is clockwise; mirrored on the others
                bool keep = (axis == 0 && sign > 0) || (axis == 1 && sign > 0) || (axis == 2 && sign < 0);
                for (int j = 0; j < nv - 1; j++)
                for (int i = 0; i < nu - 1; i++)
                {
                    int a = baseI + j * nu + i, b = a + nu, c = b + 1, d = a + 1;
                    if (keep) { Tri(m, a, b, c); Tri(m, a, c, d); }
                    else { Tri(m, a, c, b); Tri(m, a, d, c); }
                }
            }
            Face(0, 1); Face(0, -1); Face(1, 1); Face(1, -1); Face(2, 1); Face(2, -1);
        }

        /// <summary>
        /// Revolves a profile (x = radius, y = height) around +Y. Repeat a profile point to get a sharp crease.
        /// Caps close the shape at the first/last point if their radius > 0. UV: u around, v along the profile (0..1).
        /// </summary>
        public void Lathe(Material m, Vector3 origin, Quaternion rot, IList<Vector2> profile, int segs = 20, bool capBottom = true, bool capTop = true, float uRepeat = 1f, float startAngle = 0f)
        {
            int n = profile.Count;
            var len = new float[n];
            for (int i = 1; i < n; i++) len[i] = len[i - 1] + Vector2.Distance(profile[i - 1], profile[i]);
            float total = Mathf.Max(len[n - 1], 1e-5f);
            int baseI = V.Count;
            for (int i = 0; i < n; i++)
            {
                // profile tangent for normals (crease-aware)
                Vector2 tan;
                bool creaseBefore = i > 0 && (profile[i] - profile[i - 1]).sqrMagnitude < 1e-10f;
                bool creaseAfter = i < n - 1 && (profile[i + 1] - profile[i]).sqrMagnitude < 1e-10f;
                if (creaseAfter && i > 0) tan = profile[i] - profile[i - 1];
                else if (creaseBefore && i < n - 1) tan = profile[i + 1] - profile[i];
                else tan = profile[Mathf.Min(i + 1, n - 1)] - profile[Mathf.Max(i - 1, 0)];
                var pn = new Vector2(tan.y, -tan.x).normalized; // outward for a bottom→top profile
                for (int j = 0; j <= segs; j++)
                {
                    float a = startAngle + j / (float)segs * Mathf.PI * 2f;
                    float c = Mathf.Cos(a), s = Mathf.Sin(a);
                    var p = new Vector3(profile[i].x * c, profile[i].y, profile[i].x * s);
                    var nn = new Vector3(pn.x * c, pn.y, pn.x * s);
                    Vert(origin + rot * p, new Vector2(j / (float)segs * uRepeat, len[i] / total), rot * nn);
                }
            }
            int row = segs + 1;
            for (int i = 0; i < n - 1; i++)
            {
                if ((profile[i + 1] - profile[i]).sqrMagnitude < 1e-10f) continue;
                for (int j = 0; j < segs; j++)
                {
                    int a = baseI + i * row + j, b = a + row, c = b + 1, d = a + 1;
                    Tri(m, a, b, c); Tri(m, a, c, d);
                }
            }
            void Cap(int pi, bool top)
            {
                if (profile[pi].x <= 1e-5f) return;
                var nrm = rot * (top ? Vector3.up : Vector3.down);
                int ci = Vert(origin + rot * new Vector3(0, profile[pi].y, 0), new Vector2(0.5f, 0.5f), nrm);
                int first = V.Count;
                for (int j = 0; j <= segs; j++)
                {
                    float a = startAngle + j / (float)segs * Mathf.PI * 2f;
                    Vert(origin + rot * new Vector3(profile[pi].x * Mathf.Cos(a), profile[pi].y, profile[pi].x * Mathf.Sin(a)), new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f), nrm);
                }
                for (int j = 0; j < segs; j++)
                    if (top) Tri(m, ci, first + j + 1, first + j); else Tri(m, ci, first + j, first + j + 1);
            }
            if (capBottom) Cap(0, false);
            if (capTop) Cap(n - 1, true);
        }

        /// <summary>Circle of radius r swept along a path (hoses, cables, rails, handles). Ends capped if cap.</summary>
        public void Tube(Material m, IList<Vector3> path, float r, int segs = 10, bool cap = true, float uvPerMetre = 1f)
        {
            int n = path.Count;
            if (n < 2) return;
            var tangents = new Vector3[n];
            for (int i = 0; i < n; i++) tangents[i] = (path[Mathf.Min(i + 1, n - 1)] - path[Mathf.Max(i - 1, 0)]).normalized;
            var normal = Vector3.Cross(tangents[0], Mathf.Abs(tangents[0].y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            int baseI = V.Count; float along = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    along += Vector3.Distance(path[i - 1], path[i]);
                    var q = Quaternion.FromToRotation(tangents[i - 1], tangents[i]);   // parallel transport
                    normal = (q * normal).normalized;
                }
                var bin = Vector3.Cross(tangents[i], normal).normalized;
                for (int j = 0; j <= segs; j++)
                {
                    float a = j / (float)segs * Mathf.PI * 2f;
                    var d = normal * Mathf.Cos(a) + bin * Mathf.Sin(a);
                    Vert(path[i] + d * r, new Vector2(j / (float)segs, along * uvPerMetre), d);
                }
            }
            int row = segs + 1;
            for (int i = 0; i < n - 1; i++)
            for (int j = 0; j < segs; j++)
            {
                int a = baseI + i * row + j, b = a + row, c = b + 1, d = a + 1;
                Tri(m, a, c, b); Tri(m, a, d, c);
            }
            if (!cap) return;
            foreach (var (pi, sign) in new[] { (0, -1f), (n - 1, 1f) })
            {
                var t = tangents[pi] * sign;
                int ci = Vert(path[pi], new Vector2(0.5f, 0.5f), t);
                int first = baseI + pi * row;
                for (int j = 0; j < segs; j++)
                    if (sign > 0) Tri(m, ci, first + j, first + j + 1); else Tri(m, ci, first + j + 1, first + j);
            }
        }

        /// <summary>Smooth Catmull-Rom curve through control points (for hoses, cables).</summary>
        public static List<Vector3> Curve(IList<Vector3> ctrl, int perSpan = 8)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < ctrl.Count - 1; i++)
            {
                var p0 = ctrl[Mathf.Max(i - 1, 0)]; var p1 = ctrl[i]; var p2 = ctrl[i + 1]; var p3 = ctrl[Mathf.Min(i + 2, ctrl.Count - 1)];
                for (int k = 0; k < perSpan; k++)
                {
                    float t = k / (float)perSpan, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(ctrl[ctrl.Count - 1]);
            return o;
        }

        /// <summary>
        /// Extrudes a 2D outline (XY, any winding, no holes) along local Z from -depth/2 to +depth/2.
        /// capMat (optional) for the front/back faces, m for the sides. Front face (+Z) UVs map the outline bounds 0..1.
        /// </summary>
        public void Extrude(Material m, IList<Vector2> outline, float depth, Vector3 center, Quaternion rot, Material capMat = null)
        {
            var pts = new List<Vector2>(outline);
            if (SignedArea(pts) < 0) pts.Reverse();   // CCW
            capMat = capMat ?? m;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (var p in pts) { minX = Mathf.Min(minX, p.x); minY = Mathf.Min(minY, p.y); maxX = Mathf.Max(maxX, p.x); maxY = Mathf.Max(maxY, p.y); }
            Vector2 UVof(Vector2 p) => new Vector2((p.x - minX) / Mathf.Max(maxX - minX, 1e-5f), (p.y - minY) / Mathf.Max(maxY - minY, 1e-5f));
            var tri = Triangulate(pts);
            float hz = depth / 2f;
            // front (+Z) and back (-Z)
            int f0 = V.Count;
            // seen from +Z the X axis runs to the viewer's left, so a CCW outline appears clockwise there (Unity front face)
            foreach (var p in pts) { var uv = UVof(p); Vert(center + rot * new Vector3(p.x, p.y, hz), new Vector2(1f - uv.x, uv.y), rot * Vector3.forward); }
            int b0 = V.Count;
            foreach (var p in pts) Vert(center + rot * new Vector3(p.x, p.y, -hz), UVof(p), rot * Vector3.back);
            for (int i = 0; i < tri.Count; i += 3)
            {
                Tri(capMat, f0 + tri[i], f0 + tri[i + 1], f0 + tri[i + 2]);
                Tri(capMat, b0 + tri[i], b0 + tri[i + 2], b0 + tri[i + 1]);
            }
            // sides: separate verts per edge for crisp edges
            float run = 0f;
            for (int i = 0; i < pts.Count; i++)
            {
                var a = pts[i]; var b = pts[(i + 1) % pts.Count];
                float l = Vector2.Distance(a, b);
                var A0 = new Vector3(a.x, a.y, -hz); var A1 = new Vector3(a.x, a.y, hz); var B1 = new Vector3(b.x, b.y, hz); var B0 = new Vector3(b.x, b.y, -hz);
                // outward for CCW outline: right-hand normal of the edge
                Quad(m, center + rot * B0, center + rot * B1, center + rot * A1, center + rot * A0,
                    new Vector2(run + l, 0), new Vector2(run + l, depth), new Vector2(run, depth), new Vector2(run, 0));
                run += l;
            }
        }

        /// <summary>Chips-bag style pillow: puffed front/back that pinch to a crimped seal at top and bottom.</summary>
        public void Pillow(Material m, Vector3 center, Vector3 size, Quaternion rot, int res = 8, float crimp = 0.08f)
        {
            float hw = size.x / 2, hh = size.y / 2, hd = size.z / 2;
            float sealH = size.y * crimp;
            foreach (float side in new[] { 1f, -1f })
            {
                int baseI = V.Count;
                for (int j = 0; j <= res; j++)
                for (int i = 0; i <= res; i++)
                {
                    float u = i / (float)res, v = j / (float)res;
                    float x = (u * 2 - 1) * hw, y = (v * 2 - 1) * (hh - sealH);
                    float fx = 1f - Mathf.Pow(Mathf.Abs(u * 2 - 1), 3f), fy = 1f - Mathf.Pow(Mathf.Abs(v * 2 - 1), 4f);
                    float z = side * hd * Mathf.Sqrt(Mathf.Max(0, fx * fy));
                    float uu = side > 0 ? 1f - u : u;   // label reads correctly on both faces
                    Vert(center + rot * new Vector3(x, y, z), new Vector2(uu, 0.06f + v * 0.88f));
                }
                int row = res + 1;
                for (int j = 0; j < res; j++)
                for (int i = 0; i < res; i++)
                {
                    int a = baseI + j * row + i, b = a + row, c = b + 1, d = a + 1;
                    if (side > 0) { Tri(m, a, c, b); Tri(m, a, d, c); } else { Tri(m, a, b, c); Tri(m, a, c, d); }
                }
            }
            // crimped seals (thin flat strips with a zig-zag edge feel)
            foreach (float s in new[] { 1f, -1f })
            {
                float y0 = s * (hh - sealH), y1 = s * hh;
                var thick = new Vector3(size.x, Mathf.Abs(y1 - y0), 0.003f);
                Box(m, center + rot * new Vector3(0, (y0 + y1) / 2, 0), thick, rot.eulerAngles.y, 10f);
            }
        }

        // ------------------------------------------------------------------ helpers

        public static float SignedArea(List<Vector2> p)
        {
            float a = 0; for (int i = 0, j = p.Count - 1; i < p.Count; j = i++) a += (p[j].x * p[i].y - p[i].x * p[j].y); return a * 0.5f;
        }

        /// <summary>Ear clipping for a simple CCW polygon. Returns index triples (CCW).</summary>
        public static List<int> Triangulate(List<Vector2> p)
        {
            var idx = new List<int>(); for (int i = 0; i < p.Count; i++) idx.Add(i);
            var res = new List<int>();
            int guard = 0;
            while (idx.Count > 3 && guard++ < 10000)
            {
                bool clipped = false;
                for (int k = 0; k < idx.Count; k++)
                {
                    int i0 = idx[(k + idx.Count - 1) % idx.Count], i1 = idx[k], i2 = idx[(k + 1) % idx.Count];
                    Vector2 a = p[i0], b = p[i1], c = p[i2];
                    if ((b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x) <= 1e-9f) continue; // reflex
                    bool inside = false;
                    foreach (int o in idx)
                    {
                        if (o == i0 || o == i1 || o == i2) continue;
                        if (PointInTri(p[o], a, b, c)) { inside = true; break; }
                    }
                    if (inside) continue;
                    res.Add(i0); res.Add(i1); res.Add(i2);
                    idx.RemoveAt(k); clipped = true; break;
                }
                if (!clipped) break;
            }
            if (idx.Count == 3) { res.Add(idx[0]); res.Add(idx[1]); res.Add(idx[2]); }
            return res;
        }

        private static bool PointInTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y);
            float d2 = (p.x - c.x) * (b.y - c.y) - (b.x - c.x) * (p.y - c.y);
            float d3 = (p.x - a.x) * (c.y - a.y) - (c.x - a.x) * (p.y - a.y);
            bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
            return !(neg && pos);
        }

        public bool IsEmpty => V.Count == 0;

        public Mesh ToMesh(string name, out Material[] materials)
        {
            var mesh = new Mesh { name = name };
            if (V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(V);
            mesh.SetUVs(0, UV);
            mesh.subMeshCount = order.Count;
            for (int i = 0; i < order.Count; i++) mesh.SetTriangles(tris[order[i]], i);
            mesh.RecalculateNormals();
            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) if (N[i] != Vector3.zero) normals[i] = N[i];
            mesh.normals = normals;
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            materials = order.ToArray();
            return mesh;
        }
    }
}
