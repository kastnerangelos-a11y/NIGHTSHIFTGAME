"""
NIGHT SHIFT - hair, clothing, shoes and accessories as real geometry.

Garments are shells grown from the body surface (region mask -> offset along the normal), with modelled fold fields
at elbows / knees / waist, solidified hems, collars, hoods, zips, pockets, seams and reflective bands. Hair is a
scalp shell with strand grooves plus clumps / buns / tails. Everything is UV-unwrapped and textured with tileable
procedural fabric maps (albedo + normal).
"""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree
from ns_common import *


# ======================================================================================== helpers

def copy_region(src_ob, keep, name):
    """New object with the faces of src whose vertices all satisfy keep(co)."""
    bm = bm_from_obj(src_ob)
    bm.normal_update()
    dead = [f for f in bm.faces if not all(keep(v.co) for v in f.verts)]
    bmesh.ops.delete(bm, geom=dead, context='FACES')
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    return bm


def straighten_edges(bm, rules):
    """Snap the zig-zag boundary left by a face selection onto clean cut lines.
    rules: list of (test(co) -> bool, axis index, value(co) -> float)."""
    ring = [v for v in bm.verts if v.is_boundary]
    for v in ring:
        for test, axis, val in rules:
            if test(v.co):
                co = v.co.copy()
                co[axis] = val(co)
                v.co = co
                break


def offset_shell(bm, amount_fn, smooth=2):
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * amount_fn(v.co, v.normal)
    for _ in range(smooth):
        bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=0.35, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()


def thin_shell(ob, ratio):
    """Reduce an open, single-layer shell before it gets thickness (decimating a solidified shell
    collapses inner and outer layers into spikes)."""
    if ratio >= 1.0:
        return ob
    m = ob.modifiers.new("Thin", 'DECIMATE')
    m.decimate_type = 'COLLAPSE'
    m.ratio = ratio
    m.use_collapse_triangulate = False
    apply_modifiers(ob)
    return ob


def solidify(ob, t, offset=-1.0, rim=True):
    m = ob.modifiers.new("Solid", 'SOLIDIFY')
    m.thickness = t
    m.offset = offset
    m.use_rim = rim
    # even offset divides by the corner angle: one degenerate face becomes a metre-long spike
    m.use_even_offset = False
    return m


def subsurf(ob, lv=1):
    m = ob.modifiers.new("Sub", 'SUBSURF')
    m.levels = lv
    m.render_levels = lv
    return m


def bvh_of(ob):
    bm = bm_from_obj(ob)
    bm.transform(ob.matrix_world)
    t = BVHTree.FromBMesh(bm)
    bm.free()
    return t


def surface_strip(bvh, pts_dirs, width, offset, name, thick=0.0015, side=None):
    """Strip that follows a surface: for each (origin, direction) ray, hit the surface and lay a quad row."""
    hits = []
    for o, d in pts_dirs:
        loc, nrm, _, _ = bvh.ray_cast(Vector(o), Vector(d))
        if loc is not None:
            hits.append((loc, nrm))
    if len(hits) < 2:
        return None
    bm = bmesh.new()
    prev = None
    for i, (p, n) in enumerate(hits):
        t = (hits[min(i + 1, len(hits) - 1)][0] - hits[max(i - 1, 0)][0]).normalized()
        b = n.cross(t).normalized() if side is None else Vector(side)
        a = bm.verts.new(p + n * offset - b * width * 0.5)
        c = bm.verts.new(p + n * offset + b * width * 0.5)
        if prev:
            bm.faces.new((prev[0], prev[1], c, a))
        prev = (a, c)
    ob = obj_from_bmesh(name, bm)
    if thick > 0:
        solidify(ob, thick, 1.0)
        apply_modifiers(ob)
    return ob


def patch(bvh, center, size, normal_dir, offset, name, thick=0.0025, cols=6, rows=5, up=(0, 0, 1)):
    """Rectangular patch (pocket, flap, logo, tag) projected onto a surface along -normal_dir."""
    nd = Vector(normal_dir).normalized()
    upv = Vector(up)
    right = upv.cross(nd).normalized()
    upv = nd.cross(right).normalized()
    bm = bmesh.new()
    grid = []
    c0 = Vector(center) + nd * 0.3
    hit0 = bvh.ray_cast(c0, -nd)
    if hit0[0] is None:
        hit0 = bvh.find_nearest(Vector(center))
        if hit0[0] is None:
            return None
    depth0 = (hit0[0] - c0).dot(-nd)
    for j in range(rows + 1):
        row = []
        for i in range(cols + 1):
            o = Vector(center) + right * ((i / cols - 0.5) * size[0]) + upv * ((j / rows - 0.5) * size[1]) + nd * 0.3
            loc, nrm, _, dist = bvh.ray_cast(o, -nd)
            ok = loc is not None and abs(dist - depth0) < 0.05
            if not ok:
                loc, nrm = o - nd * depth0, nd
            row.append((bm.verts.new(loc + nrm * offset), ok))
        grid.append(row)
    uvl = bm.loops.layers.uv.new("UVMap")
    for j in range(rows):
        for i in range(cols):
            q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
            if not all(ok for _, ok in q):
                continue            # this cell hangs off the edge of the garment
            f = bm.faces.new([v for v, _ in q])
            for lo, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                lo[uvl].uv = (a / cols, b / rows)
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    if not bm.faces:
        bm.free()
        return None
    ob = obj_from_bmesh(name, bm)
    if thick:
        solidify(ob, thick, 1.0)
        apply_modifiers(ob)
    return ob


# ======================================================================================== fabric textures

FABRICS = {}


def fabric(kind, color, out_dir, cid, seed=7, size=512):
    """Tileable fabric maps covering 0.25 m x 0.25 m (uv_smart scale). Returns (albedo, normal, roughness)."""
    key = f"{cid}_{kind}_{'%.2f%.2f%.2f' % tuple(color[:3])}"
    if key in FABRICS:
        return FABRICS[key]
    rng = np.random.default_rng(seed + len(FABRICS))
    N = size
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N
    base = srgb_to_linear(color)
    h = np.zeros((N, N), np.float32)
    var = fbm(N, 6, 4, rng)
    rough = 0.75
    if kind == 'denim':
        tw = np.sin((x * 1.0 + y * 1.0) * 2 * math.pi * 170) * 0.5 + 0.5
        h = tw * 0.6 + fbm(N, 64, 2, rng) * 0.4
        weft = (rng.random((N, N)) < 0.18) * 0.25
        col = base * (0.85 + 0.25 * var)[..., None] * (0.9 + 0.15 * tw)[..., None] + weft[..., None] * 0.12
        rough = 0.85
    elif kind == 'fleece':
        h = fbm(N, 90, 3, rng)
        col = base * (0.88 + 0.2 * h)[..., None]
        rough = 0.95
    elif kind == 'knit':
        rib = np.abs(np.sin(x * 2 * math.pi * 60))
        loops = np.abs(np.sin(y * 2 * math.pi * 90 + np.sign(np.sin(x * 2 * math.pi * 60)) * 1.2))
        h = rib * 0.6 + loops * 0.3 + fbm(N, 80, 2, rng) * 0.2
        col = base * (0.8 + 0.3 * h)[..., None]
        rough = 0.95
    elif kind == 'cotton':
        wv = (np.sin(x * 2 * math.pi * 220) * np.sin(y * 2 * math.pi * 220)) * 0.5 + 0.5
        h = wv * 0.5 + fbm(N, 40, 2, rng) * 0.3
        col = base * (0.93 + 0.1 * var)[..., None]
        rough = 0.8
    elif kind == 'wool':
        h = fbm(N, 120, 3, rng) * 0.8 + fbm(N, 16, 2, rng) * 0.2
        col = base * (0.85 + 0.25 * h)[..., None]
        rough = 0.95
    elif kind == 'waxed':                     # oilskin / rubberised raincoat
        h = fbm(N, 10, 4, rng) * 0.5 + fbm(N, 140, 2, rng) * 0.15
        creases = np.clip(fbm(N, 7, 3, rng, aspect=(1, 0.4)) - 0.62, 0, 1) * 3
        col = base * (0.86 + 0.2 * var)[..., None] * (1 - 0.2 * creases)[..., None]
        h += creases * 0.4
        rough = 0.38
    elif kind == 'nylon':                     # puffer / softshell
        grid = ((np.sin(x * 2 * math.pi * 40) > 0.97) | (np.sin(y * 2 * math.pi * 40) > 0.97)).astype(np.float32)
        h = grid * 0.4 + fbm(N, 30, 2, rng) * 0.2
        col = base * (0.92 + 0.12 * var)[..., None]
        rough = 0.45
    elif kind == 'hivis':
        h = fbm(N, 80, 2, rng) * 0.3
        col = base * (0.95 + 0.08 * var)[..., None]
        rough = 0.6
    elif kind == 'reflective':
        h = (rng.random((N, N)) * 0.3).astype(np.float32)
        col = np.ones((N, N, 3)) * base * (0.9 + 0.1 * h)[..., None]
        rough = 0.35
    elif kind == 'leather':
        cells = fbm(N, 70, 2, rng)
        h = np.abs(cells - 0.5) * 2 * 0.5 + fbm(N, 200, 1, rng) * 0.2
        col = base * (0.85 + 0.25 * var)[..., None]
        rough = 0.5
    elif kind == 'rubber':
        h = fbm(N, 50, 2, rng) * 0.3
        col = base * (0.9 + 0.1 * var)[..., None]
        rough = 0.7
    elif kind == 'hair':
        strands = fbm(N, 140, 2, rng, aspect=(1.0, 0.05))
        clump = fbm(N, 18, 2, rng, aspect=(1.0, 0.1))
        h = strands * 0.7 + clump * 0.3
        col = base * (0.6 + 0.65 * h)[..., None]
        rough = 0.45
    else:
        h = fbm(N, 50, 2, rng) * 0.3
        col = base * (0.9 + 0.1 * var)[..., None]
    from ns_body import col_to_srgb
    a = f"{out_dir}/{cid}_{kind}_{len(FABRICS)}_Albedo.png"
    n = f"{out_dir}/{cid}_{kind}_{len(FABRICS)}_Normal.png"
    save_png(col_to_srgb(col), a)
    save_png(normal_from_height(h, 3.0 if kind not in ('waxed', 'nylon') else 2.0), n)
    FABRICS[key] = (a, n, rough)
    return FABRICS[key]


# ======================================================================================== hair

def hair_boundary(style, hs):
    """Hairline height (head-local z) as a function of |theta| (0 = forehead, pi = nape)."""
    s = hs
    if style in ('receding', 'bald_fringe'):
        keys = [(0, 0.085 * s), (0.6, 0.075 * s), (1.0, 0.03 * s), (1.25, 0.0), (1.5, 0.03 * s), (1.8, 0.02 * s), (2.3, -0.05 * s), (math.pi, -0.07 * s)]
    elif style in ('bun', 'ponytail'):
        # pulled back: higher, rounded front hairline, no fringe
        keys = [(0, 0.074 * s), (0.45, 0.07 * s), (0.95, 0.04 * s), (1.2, 0.0), (1.45, 0.035 * s), (1.8, 0.02 * s), (2.3, -0.05 * s), (math.pi, -0.075 * s)]
    elif style in ('long', 'bob'):
        keys = [(0, 0.058 * s), (0.5, 0.056 * s), (0.95, 0.035 * s), (1.2, 0.0), (1.45, 0.035 * s), (1.8, 0.02 * s), (2.3, -0.05 * s), (math.pi, -0.075 * s)]
    else:
        keys = [(0, 0.060 * s), (0.55, 0.067 * s), (0.95, 0.04 * s), (1.18, -0.005 * s), (1.42, 0.03 * s), (1.8, 0.025 * s), (2.3, -0.045 * s), (math.pi, -0.07 * s)]

    def f(t):
        t = abs(t)
        for i in range(len(keys) - 1):
            t0, z0 = keys[i]; t1, z1 = keys[i + 1]
            if t <= t1:
                k = (t - t0) / (t1 - t0)
                k = k * k * (3 - 2 * k)
                return z0 + (z1 - z0) * k
        return keys[-1][1]
    return f


def hair_mask_fn(style, hs):
    bnd = hair_boundary(style, hs)
    vb = np.vectorize(bnd)

    def m(th, zz):
        b = vb(th)
        mask = smoothstep(b - 0.003, b + 0.004, zz)
        if style == 'bald_fringe':
            crown = np.exp(-((th * 0.085 / 0.07) ** 2 + ((zz - 0.11 * hs) / 0.05) ** 2))
            mask = mask * (1 - np.clip(crown * 1.6, 0, 1))
        return mask
    return m


def build_hair(P, head, c, hs, out_dir, cid):
    style = P.get('hair', 'short')
    if style == 'none':
        return []
    bnd = hair_boundary(style, hs)
    thick = {'short': 0.007, 'crop': 0.004, 'side_part': 0.014, 'receding': 0.006, 'bald_fringe': 0.005,
             'bun': 0.0045, 'ponytail': 0.0045, 'long': 0.008, 'bob': 0.012}.get(style, 0.007) * P.get('hair_volume', 1.0)
    part = P.get('part', 0.35)
    ears = [c + Vector((sx * 0.07 * hs, 0.008 * hs, -0.006 * hs)) for sx in (1, -1)]

    def th_z(co):
        q = co - c
        return math.atan2(q.x, -q.y), q.z

    def keep(co):
        if any((co - e).length < 0.03 * hs for e in ears):
            return False
        t, z = th_z(co)
        if style == 'bald_fringe' and z > 0.08 * hs and abs(t) < 1.7:
            return False
        return z > bnd(t) - 0.012

    bm = copy_region(head, keep, "Hair")

    def amount(co, n):
        t, z = th_z(co)
        b = bnd(t)
        fade = smoothstep(b - 0.003, b + 0.014, z)
        top = 0.55 + 0.45 * smoothstep(-0.03, 0.09 * hs, z)
        a = thick * fade * top
        if style == 'side_part':
            a += 0.004 * fade * smoothstep(0.0, 0.08 * hs, z) * (1.0 if t < part else 0.5)
            a -= 0.0025 * math.exp(-((t - part) / 0.05) ** 2) * smoothstep(0.03, 0.09 * hs, z)
        if style == 'bob':
            a += 0.01 * smoothstep(0.05 * hs, -0.05 * hs, z) * fade
        # strand grooves converge at the crown like a real whorl
        g = math.sin(t * 46 + noise.noise(co * 60) * 2.5) * 0.0011 + noise.noise(co * 25) * 0.0015
        # below the hairline the shell dives under the scalp: the visible edge becomes the smooth level set
        # where the shell crosses the skin instead of the zig-zag border of the face selection
        return a + g * fade - 0.0035 * (1 - smoothstep(b - 0.006, b + 0.002, z))

    offset_shell(bm, amount, smooth=1)
    hair = obj_from_bmesh("Hair", bm)
    thin_shell(hair, 0.5)
    solidify(hair, 0.0025 * hs, -1.0)
    apply_modifiers(hair)
    parts = [hair]

    hc = P.get('hair_color', (0.15, 0.1, 0.07))
    if style == 'bun':
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=20, v_segments=14, radius=1.0)
        for v in bm.verts:
            a = math.atan2(v.co.y, v.co.x)
            r = 1.0 + 0.08 * math.sin(a * 6 + v.co.z * 5)
            v.co = Vector((v.co.x * 0.034 * r, v.co.y * 0.030 * r, v.co.z * 0.028 * r)) * hs
        bm_rot = Matrix.Rotation(math.radians(-35), 4, 'X')
        bmesh.ops.transform(bm, matrix=bm_rot, verts=bm.verts)
        for v in bm.verts:
            v.co += c + Vector((0, 0.098 * hs, 0.03 * hs))
        bun = obj_from_bmesh("Bun", bm); subsurf(bun, 1); apply_modifiers(bun)
        parts.append(bun)
    if style in ('ponytail', 'long'):
        parts += hair_clumps(P, c, hs, style)
    for p in parts:
        uv_cylindrical(p, c, -0.4, 0.15)
    ob = join(parts, "Hair") if len(parts) > 1 else parts[0]
    smooth_shade(ob)
    a, n, r = fabric('hair', hc, out_dir, cid)
    assign(ob, material(f"{cid}_Hair", hc, r, albedo=a, normal=n))
    return [ob]


def hair_clumps(P, c, hs, style):
    """Long hair as clumps built with the Skin modifier (Lea: long and wet; Jasmin: ponytail)."""
    objs = []
    length = P.get('hair_len', 0.38)
    rng = np.random.default_rng(11)
    if style == 'ponytail':
        root = c + Vector((0, 0.095 * hs, 0.0))
        pts = [root, root + Vector((0, 0.03, -0.05)), root + Vector((0, 0.045, -0.13)), root + Vector((0, 0.04, -0.22)), root + Vector((0, 0.03, -0.29))]
        rad = [(0.018, 0.016), (0.026, 0.022), (0.024, 0.018), (0.016, 0.012), (0.006, 0.005)]
        objs.append(skin_chain(pts, rad, "Ponytail"))
        bm = bmesh.new()
        bmesh.ops.create_cone(bm, cap_ends=False, segments=12, radius1=0.016, radius2=0.016, depth=0.012)
        for v in bm.verts:
            v.co = Matrix.Rotation(math.radians(70), 3, 'X') @ v.co + root + Vector((0, 0.004, -0.004))
        objs.append(obj_from_bmesh("HairTie", bm))
        return objs
    # long: clumps around the back and sides, over the shoulders
    n = 14
    for i in range(n):
        a = math.radians(-160 + 320 * i / (n - 1))       # around the head, 0 = front
        if abs(a) < math.radians(55):
            continue
        side = math.sin(a)
        start = c + Vector((math.sin(a) * 0.072 * hs, -math.cos(a) * 0.09 * hs, -0.01 * hs))
        out = Vector((math.sin(a), -math.cos(a) * 0.9, 0)).normalized()
        pts = [start]
        z0 = start.z
        for k in range(1, 6):
            f = k / 5
            z = z0 - length * f
            # stay outside the neck / shoulders / back
            r_out = 0.075 + 0.11 * smoothstep(0.05, 0.35, f) * (1.0 if abs(a) > math.radians(120) else 1.4)
            if abs(a) < math.radians(110):
                r_out = 0.085 + 0.13 * smoothstep(0.1, 0.4, f)
            p = Vector((0, c.y, z)) + out * r_out + Vector((0, 0.02 * f, 0))
            p += Vector((rng.normal() * 0.006, rng.normal() * 0.006, 0))
            pts.append(p)
        rad = [(0.030, 0.008)] + [((0.034 - 0.02 * (k / 5) ** 1.5), 0.007) for k in range(1, 6)]
        objs.append(skin_chain(pts, rad, f"Clump{i}"))
    # two wet strands hanging in front of the face edges
    for sx in (1, -1):
        s0 = c + Vector((sx * 0.045 * hs, -0.075 * hs, 0.05 * hs))
        pts = [s0, s0 + Vector((sx * 0.012, -0.012, -0.05)), s0 + Vector((sx * 0.018, -0.008, -0.11)), s0 + Vector((sx * 0.02, 0.0, -0.17))]
        objs.append(skin_chain(pts, [(0.01, 0.004), (0.011, 0.004), (0.009, 0.0035), (0.004, 0.002)], "FrontStrand"))
    return objs


def skin_chain(pts, radii, name):
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in pts], [(i, i + 1) for i in range(len(pts) - 1)], [])
    ob = link(bpy.data.objects.new(name, me))
    sk = ob.modifiers.new("Skin", 'SKIN')
    sv = me.skin_vertices[0].data
    for i, r in enumerate(radii):
        sv[i].radius = r
    sv[0].use_root = True
    subsurf(ob, 1)
    apply_modifiers(ob)
    return ob


def build_beard(P, head, c, hs, out_dir, cid):
    style = P.get('beard', 'none')
    if style == 'none':
        return []
    th_max = 1.3
    amt = {'short': 0.004, 'full': 0.009, 'moustache': 0.003}[style]

    def tz(co):
        q = co - c
        return math.atan2(q.x, -q.y), q.z, q

    def mouth(t, z):
        return abs(t) < 0.3 and -0.074 * hs < z < -0.046 * hs

    def keep(co):
        t, z, q = tz(co)
        if abs(t) > th_max + 0.15:
            return False
        if style == 'moustache':
            return abs(t) < 0.33 and -0.052 * hs < z < -0.038 * hs
        if mouth(t, z) and not (z > -0.05 * hs):
            return False
        upper = -0.036 * hs + 0.05 * hs * smoothstep(0.7, 1.3, abs(t))   # rises to the sideburns
        return z < upper and not (abs(t) < 0.27 and -0.071 * hs < z < -0.05 * hs)

    bm = copy_region(head, keep, "Beard")

    def amount(co, n):
        t, z, q = tz(co)
        a = amt * (0.6 + 0.4 * smoothstep(-0.03 * hs, -0.1 * hs, z))
        return a + noise.noise(co * 120) * 0.0012
    offset_shell(bm, amount, smooth=1)
    ob = obj_from_bmesh("Beard", bm)
    solidify(ob, 0.002, -1.0)
    apply_modifiers(ob)
    uv_cylindrical(ob, c, -0.4, 0.15)
    smooth_shade(ob)
    bc = P.get('beard_color', P.get('hair_color'))
    a, n, r = fabric('hair', bc, out_dir, cid)
    assign(ob, material(f"{cid}_Beard", bc, r, albedo=a, normal=n))
    return [ob]


# ======================================================================================== headwear

def build_headwear(P, head, c, hs, out_dir, cid):
    kind = P.get('headwear', 'none')
    if kind == 'none':
        return []
    col = P.get('headwear_color', (0.2, 0.2, 0.22))
    q0 = lambda co: co - c
    if kind == 'beanie':
        def keep(co):
            q = q0(co)
            return q.z > -0.012 * hs + 0.012 * hs * (1 if q.y < 0 else 0)
        bm = copy_region(head, keep, "Beanie")

        def amount(co, n):
            q = q0(co)
            cuff = smoothstep(0.03 * hs, 0.012 * hs, q.z)
            return 0.012 + 0.008 * cuff + 0.0012 * math.sin(math.atan2(q.x, -q.y) * 70) * (1 - cuff)
        offset_shell(bm, amount, smooth=1)
        ob = obj_from_bmesh("Beanie", bm)
        thin_shell(ob, 0.6)
        solidify(ob, 0.004, -1); apply_modifiers(ob)
        uv_smart(ob)
        a, n, r = fabric('knit', col, out_dir, cid)
        assign(ob, material(f"{cid}_Beanie", col, r, albedo=a, normal=n))
        smooth_shade(ob)
        return [ob]
    if kind == 'cap':
        def keep(co):
            return q0(co).z > 0.02 * hs
        bm = copy_region(head, keep, "Cap")

        def amount(co, n):
            q = q0(co)
            t = math.atan2(q.x, -q.y)
            seam = sum(math.exp(-((t - k * math.pi / 3) / 0.03) ** 2) for k in range(-3, 4))
            return 0.009 - 0.0015 * seam
        offset_shell(bm, amount, smooth=1)
        crown = obj_from_bmesh("CapCrown", bm)
        thin_shell(crown, 0.6)
        solidify(crown, 0.003, -1)
        # visor: curved plate at the front
        bm = bmesh.new()
        cols, rows = 10, 4
        grid = []
        for j in range(rows + 1):
            row = []
            for i in range(cols + 1):
                a = math.radians(-58 + 116 * i / cols)
                rr = 0.088 * hs + 0.075 * hs * (j / rows) * (0.55 + 0.45 * math.cos(a * 1.4))
                y = -math.cos(a) * rr
                x = math.sin(a) * rr * 0.95
                z = 0.028 * hs - 0.012 * (j / rows) ** 1.3 - 0.004 * abs(math.sin(a))
                row.append(bm.verts.new(c + Vector((x, y, z))))
            grid.append(row)
        for j in range(rows):
            for i in range(cols):
                bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
        visor = obj_from_bmesh("Visor", bm)
        solidify(visor, 0.004, 0)
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=10, v_segments=6, radius=0.006)
        top = max((v.co for v in head.data.vertices), key=lambda v: v.z)
        for v in bm.verts:
            v.co.z *= 0.5; v.co += top + Vector((0, 0, 0.011))
        button = obj_from_bmesh("CapButton", bm)
        subsurf(visor, 1)
        ob = join([crown, visor, button], "Cap")
        apply_modifiers(ob)
        uv_smart(ob)
        a, n, r = fabric('cotton', col, out_dir, cid)
        assign(ob, material(f"{cid}_Cap", col, r, albedo=a, normal=n))
        smooth_shade(ob)
        return [ob]
    return []


# ======================================================================================== garments

def classify(J):
    """Region tests on body-space coordinates."""
    sh_x = abs(J['shoulderL'][0].x) * 0.92
    arm_z = J['shoulderL'][0].z
    crotch = J['hipL'][0].z - 0.06
    return sh_x, arm_z, crotch


def build_top(P, G, body, J, out_dir, cid):
    """Jacket / hoodie / fleece / shirt / coat body + sleeves from the body surface."""
    H = P['height'] / 1.78
    sh_x, arm_z, crotch = classify(J)
    hem = G.get('hem', 0.93) * H
    sleeve = G.get('sleeve', 0.97)                 # fraction from shoulder to wrist
    wx = abs(J['wristL'][0].x)
    sx0 = abs(J['shoulderL'][0].x)
    sleeve_x = sx0 + (wx - sx0) * sleeve
    neck_z = J['neck_base'][0].z + G.get('neck', -0.005) * H
    vneck = G.get('vneck', 0.0)
    off = G.get('offset', 0.014)
    ex = abs(J['elbowL'][0].x)

    def keep(co):
        if co.z < hem:
            return False
        if abs(co.x) > sleeve_x:
            return False
        nz = neck_z - (vneck * max(0, 1 - abs(co.x) / 0.07) if co.y < 0 else 0)
        # neckline: only the neck itself is left open (an ellipse a little wider than the neck), so the collar
        # ring closes it without gaps over the shoulders
        nb = J['neck_base'][0]
        nrx, nry = J['neck_base'][1]
        if co.z > nz - 0.01 and (co.x / (nrx + 0.006)) ** 2 + ((co.y - nb.y) / (nry + 0.008)) ** 2 < 1.0:
            return False
        if co.z > nz + 0.05 and abs(co.x) < sh_x * 0.75:
            return False
        if co.z < crotch + 0.02:
            return False
        return True

    bm = copy_region(body, keep, G['name'])
    straighten_edges(bm, [
        (lambda co: abs(co.z - hem) < 0.02 and abs(co.x) < sh_x, 2, lambda co: hem),
        (lambda co: abs(abs(co.x) - sleeve_x) < 0.02, 0, lambda co: math.copysign(sleeve_x, co.x)),
    ])
    fold = G.get('folds', 1.0)
    puff = G.get('puffer', 0.0)

    def amount(co, n):
        a = off
        if abs(co.x) > sh_x * 0.95 and co.z > arm_z - 0.12:           # sleeve
            d = abs(co.x)
            a += fold * 0.0045 * math.sin(d * 2 * math.pi / 0.034 + noise.noise(co * 18) * 2) * math.exp(-((d - ex) / 0.06) ** 2)
            a += fold * 0.006 * math.exp(-((d - sleeve_x) / 0.04) ** 2) * (0.6 + 0.4 * noise.noise(co * 30))
            a += 0.003 * smoothstep(sx0, sx0 + 0.1, d)                  # sleeves are looser than the body
        else:
            wz = hem + 0.10
            a += fold * 0.004 * math.sin(co.z * 2 * math.pi / 0.055 + noise.noise(co * 10) * 2.5) * math.exp(-((co.z - wz) / 0.08) ** 2)
            a += 0.006 * smoothstep(hem + 0.15, hem, co.z) * G.get('flare', 0.5)
        if puff:
            a += puff * abs(math.sin((co.z if abs(co.x) < sh_x else abs(co.x)) * math.pi / 0.085)) * 0.012
        a += noise.noise(co * 6) * 0.003 * fold
        return a

    offset_shell(bm, amount, smooth=2)
    ob = obj_from_bmesh(G['name'], bm)
    solidify(ob, G.get('thickness', 0.006), -1.0)
    apply_modifiers(ob)
    parts = [ob]
    bvh = bvh_of(ob)
    extra_mat = []      # (object, material)

    zip_on = G.get('zip', False)
    top_z = neck_z + 0.03
    if G.get('collar') == 'stand' or zip_on:
        parts.append(collar_ring(J, neck_z, H, off + 0.004, G.get('collar_h', 0.045), 'stand'))
    elif G.get('collar') == 'shirt':
        parts.append(collar_ring(J, neck_z, H, off + 0.003, 0.03, 'shirt'))
    elif G.get('collar') == 'crew':
        parts.append(collar_ring(J, neck_z - 0.01, H, off + 0.002, 0.018, 'crew'))
    if zip_on:
        rays = [((0, -0.5, z), (0, 1, 0)) for z in np.linspace(hem + 0.012, top_z + 0.02, 40)]
        z = surface_strip(bvh, rays, 0.009, 0.0016, "Zip", thick=0.0018, side=(1, 0, 0))
        if z:
            extra_mat.append((z, 'zip'))
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        for v in bm.verts:
            v.co = Vector((v.co.x * 0.008, v.co.y * 0.003, v.co.z * 0.022))
        loc, nrm, _, _ = bvh.ray_cast(Vector((0, -0.5, neck_z - 0.04)), Vector((0, 1, 0)))
        if loc is not None:
            for v in bm.verts:
                v.co += loc + Vector((0, -0.004, 0))
            pull = obj_from_bmesh("ZipPull", bm)
            extra_mat.append((pull, 'zip'))
        else:
            bm.free()
    if G.get('buttons'):
        for z in np.linspace(hem + 0.08, neck_z - 0.05, G['buttons']):
            loc, nrm, _, _ = bvh.ray_cast(Vector((-0.012, -0.5, z)), Vector((0, 1, 0)))
            if loc is None:
                continue
            bm = bmesh.new()
            bmesh.ops.create_cone(bm, cap_ends=True, segments=10, radius1=0.008, radius2=0.007, depth=0.004)
            m = nrm.to_track_quat('Z', 'Y').to_matrix().to_4x4()
            bmesh.ops.transform(bm, matrix=Matrix.Translation(loc + nrm * 0.002) @ m, verts=bm.verts)
            extra_mat.append((obj_from_bmesh("Button", bm), 'button'))
        rays = [((-0.004, -0.5, z), (0, 1, 0)) for z in np.linspace(hem + 0.01, neck_z - 0.02, 36)]
        flap = surface_strip(bvh, rays, 0.04, 0.0025, "StormFlap", thick=0.003, side=(1, 0, 0))
        if flap:
            parts.append(flap)
    # seams: side seams and shoulder seams as slightly raised welts
    for sxs in (1, -1):
        rays = [((sxs * 0.5, 0.0, z), (-sxs, 0, 0)) for z in np.linspace(hem + 0.02, arm_z - 0.09, 24)]
        s = surface_strip(bvh, rays, 0.004, 0.0009, "SideSeam", thick=0.0008, side=(0, 1, 0))
        if s:
            extra_mat.append((s, 'seam'))
        rays = [((sxs * x, 0.0, 1.0), (0, 0, -1)) for x in np.linspace(0.07, sx0 + 0.02, 12)]
        s = surface_strip(bvh, rays, 0.004, 0.0009, "ShoulderSeam", thick=0.0008, side=(0, 1, 0))
        if s:
            extra_mat.append((s, 'seam'))
    for pk in G.get('pockets', []):
        kind, x, z, w, h = pk
        for sxs in ((1, -1) if kind in ('hip', 'chest2', 'flap') else (1,)):
            pc = Vector((sxs * x if kind != 'chest' else x, -0.4, z * H))
            p = patch(bvh, pc, (w, h), (0, -1, 0), 0.0022, "Pocket", thick=0.002)
            if p:
                parts.append(p)
            if kind in ('flap', 'chest', 'chest2'):
                f = patch(bvh, pc + Vector((0, 0, h * 0.42)), (w * 1.08, h * 0.32), (0, -1, 0), 0.0042, "Flap", thick=0.0025)
                if f:
                    parts.append(f)
        if kind == 'kangaroo':
            pass
    for band in G.get('bands', []):
        z0, z1, mat = band
        bb = copy_region(ob, lambda co, z0=z0, z1=z1: z0 * H < co.z < z1 * H, "Band")
        offset_shell(bb, lambda co, n: 0.0012, smooth=0)
        b = obj_from_bmesh("Band", bb)
        extra_mat.append((b, mat))
    if G.get('logo'):
        lg = patch(bvh, Vector((0.075 * H, -0.4, 1.34 * H)), (0.06, 0.035), (0, -1, 0), 0.0014, "Logo", thick=0.0008)
        if lg:
            extra_mat.append((lg, 'logo'))
    if G.get('nametag'):
        nt = patch(bvh, Vector((-0.08 * H, -0.4, 1.33 * H)), (0.065, 0.02), (0, -1, 0), 0.0025, "NameTag", thick=0.002)
        if nt:
            extra_mat.append((nt, 'nametag'))
    if G.get('hood') == 'down':
        parts.append(hood_down(J, H, neck_z, off))
    if G.get('drawstrings'):
        for sxs in (1, -1):
            loc, nrm, _, _ = bvh.ray_cast(Vector((sxs * 0.03, -0.5, neck_z - 0.02)), Vector((0, 1, 0)))
            if loc is not None:
                pts = [loc + Vector((0, -0.006, 0)), loc + Vector((sxs * 0.004, -0.012, -0.08)), loc + Vector((sxs * 0.006, -0.014, -0.16))]
                extra_mat.append((skin_chain(pts, [(0.003, 0.003)] * 3, "Drawstring"), 'string'))
    garment = join(parts, G['name']) if len(parts) > 1 else parts[0]
    subsurf_if = None
    uv_smart(garment)
    smooth_shade(garment)
    return garment, extra_mat


def collar_ring(J, z, H, off, h, kind):
    """Collar band around the neck base: stand-up, shirt (folded over) or crew."""
    nb = J['neck_base'][0]
    rx, ry = J['neck_base'][1]
    bm = bmesh.new()
    segs = 28
    rows = [(0, 1.0), (h * 0.6, 1.0), (h, 0.98)] if kind != 'shirt' else [(0, 1.0), (h, 1.0), (h * 1.05, 1.22), (h * 0.2, 1.55)]
    ring = []
    for zi, (dz, sc) in enumerate(rows):
        r = []
        for i in range(segs):
            a = 2 * math.pi * i / segs
            fx = math.sin(a); fy = -math.cos(a)
            front_gap = kind == 'shirt' and abs(a) < 0.25
            rr = sc * 1.0
            x = fx * (rx + off + 0.008) * rr
            y = nb.y + fy * (ry + off + 0.01) * rr
            r.append(bm.verts.new((x, y, z + dz - (0.012 if kind == 'crew' else 0) * max(0, fy))))
        ring.append(r)
    for k in range(len(ring) - 1):
        for i in range(segs):
            if kind == 'shirt' and (i == 0):
                continue
            bm.faces.new((ring[k][i], ring[k][(i + 1) % segs], ring[k + 1][(i + 1) % segs], ring[k + 1][i]))
    ob = obj_from_bmesh("Collar", bm)
    solidify(ob, 0.004, 0)
    subsurf(ob, 1)
    apply_modifiers(ob)
    return ob


def hood_down(J, H, neck_z, off):
    """A hood resting folded on the shoulders behind the neck."""
    nb = J['neck_base'][0]
    bm = bmesh.new()
    segs, rows = 20, 8
    grid = []
    for j in range(rows + 1):
        row = []
        f = j / rows
        for i in range(segs + 1):
            a = math.radians(-120 + 240 * i / segs)            # behind the neck
            r = 0.075 + 0.03 * math.sin(f * math.pi)
            x = math.sin(a) * r
            y = nb.y + math.cos(a) * r * 0.9 + 0.02 + 0.05 * f
            z = neck_z - 0.02 + 0.06 * math.sin(f * math.pi * 0.85) - 0.04 * f
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(segs):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    ob = obj_from_bmesh("HoodDown", bm)
    solidify(ob, 0.006, 0)
    subsurf(ob, 1)
    apply_modifiers(ob)
    return ob


def build_hood_up(P, head, c, hs, J, out_dir, cid, col, kind):
    """Hood up around the head (Walter's raincoat): shell from the skull, open at the face, down to the collar."""
    def keep(co):
        q = co - c
        t = math.atan2(q.x, -q.y)
        face = abs(t) < 0.95 and q.z < 0.075 * hs
        return not face
    bm = copy_region(head, keep, "HoodUp")
    for v in bm.verts:
        q = v.co - c
        s = 1.32 if q.z > -0.02 else 1.32 + (abs(q.z) - 0.02) * 2.0
        v.co = c + Vector((q.x * s, q.y * 1.22 + 0.012, q.z * 1.22 + 0.012))
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * (0.002 * math.sin(math.atan2((v.co - c).x, -(v.co - c).y) * 9) + noise.noise(v.co * 20) * 0.003)
    ob = obj_from_bmesh("HoodUp", bm)
    thin_shell(ob, 0.6)
    solidify(ob, 0.005, -1)
    apply_modifiers(ob)
    uv_smart(ob)
    smooth_shade(ob)
    return ob


def build_skirt(P, G, J, out_dir, cid):
    """Long coat below the waist (raincoat, wool coat): a flared tube, open at the front."""
    H = P['height'] / 1.78
    z0 = G.get('skirt_top', 0.98) * H
    z1 = G.get('skirt_hem', 0.52) * H
    rx0 = J['pelvis'][1][0] + G.get('offset', 0.014) + 0.03
    ry0 = J['pelvis'][1][1] + G.get('offset', 0.014) + 0.03
    bm = bmesh.new()
    segs, rows = 36, 10
    grid = []
    for j in range(rows + 1):
        f = j / rows
        z = z0 + (z1 - z0) * f
        row = []
        for i in range(segs + 1):
            a = math.radians(14 + 332 * i / segs)               # gap at the front (a = 0)
            fl = 1.0 + 0.28 * f
            x = math.sin(a) * rx0 * fl * (1.0 + 0.04 * math.sin(a * 7 + f * 3) * f)
            y = -math.cos(a) * ry0 * fl + 0.01
            row.append(bm.verts.new((x, y, z)))
        grid.append(row)
    for j in range(rows):
        for i in range(segs):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    ob = obj_from_bmesh("CoatSkirt", bm)
    solidify(ob, G.get('thickness', 0.006), -1)
    subsurf(ob, 1)
    apply_modifiers(ob)
    uv_smart(ob)
    smooth_shade(ob)
    return ob


def build_pants(P, G, body, J, out_dir, cid):
    H = P['height'] / 1.78
    waist = G.get('waist', 1.02) * H
    cuff = G.get('cuff', 0.065) * H
    off = G.get('offset', 0.008)
    kz = J['kneeL'][0].z
    sh_x, arm_z, crotch = classify(J)

    def keep(co):
        return cuff < co.z < waist and abs(co.x) < sh_x * 1.6
    bm = copy_region(body, keep, G['name'])
    straighten_edges(bm, [
        (lambda co: abs(co.z - waist) < 0.02, 2, lambda co: waist),
        (lambda co: abs(co.z - cuff) < 0.02, 2, lambda co: cuff),
    ])
    fold = G.get('folds', 1.0)

    def amount(co, n):
        a = off
        a += fold * 0.004 * math.sin(co.z * 2 * math.pi / 0.04 + noise.noise(co * 14) * 2) * math.exp(-((co.z - kz) / 0.05) ** 2) * (1.0 if co.y > -0.02 else 0.5)
        a += fold * 0.007 * math.exp(-((co.z - cuff) / 0.06) ** 2) * (0.6 + 0.4 * noise.noise(co * 25))
        a += 0.01 * smoothstep(kz, cuff, co.z) * G.get('loose', 0.5)
        a += noise.noise(co * 7) * 0.002
        return a
    offset_shell(bm, amount, smooth=2)
    ob = obj_from_bmesh(G['name'], bm)
    solidify(ob, 0.005, -1)
    apply_modifiers(ob)
    parts = [ob]
    bvh = bvh_of(ob)
    extra = []
    # waistband + belt loops, fly stitching, side seams, back pockets
    wb = copy_region(ob, lambda co: co.z > waist - 0.04 * H, "Waistband")
    offset_shell(wb, lambda co, n: 0.0015, smooth=0)
    parts.append(obj_from_bmesh("Waistband", wb))
    if G.get('belt'):
        bb = copy_region(ob, lambda co: waist - 0.035 * H < co.z < waist - 0.008 * H, "Belt")
        offset_shell(bb, lambda co, n: 0.004, smooth=0)
        extra.append((obj_from_bmesh("Belt", bb), 'belt'))
    rays = [((0.012, -0.5, z), (0, 1, 0)) for z in np.linspace(waist - 0.18 * H, waist - 0.045 * H, 14)]
    s = surface_strip(bvh, rays, 0.003, 0.0008, "Fly", thick=0.0006, side=(1, 0, 0))
    if s:
        extra.append((s, 'seam'))
    for sxs in (1, -1):
        rays = [((sxs * 0.5, 0.0, z), (-sxs, 0, 0)) for z in np.linspace(cuff + 0.02, waist - 0.05, 30)]
        s = surface_strip(bvh, rays, 0.003, 0.0008, "LegSeam", thick=0.0006, side=(0, 1, 0))
        if s:
            extra.append((s, 'seam'))
        p = patch(bvh, Vector((sxs * 0.075 * H, 0.4, waist - 0.1 * H)), (0.11, 0.12), (0, 1, 0), 0.0016, "BackPocket", thick=0.0012)
        if p:
            parts.append(p)
        if G.get('cargo'):
            p = patch(bvh, Vector((sxs * 0.5, -0.01, 0.62 * H)), (0.14, 0.16), (sxs, 0, 0), 0.003, "CargoPocket", thick=0.003)
            if p:
                parts.append(p)
    garment = join(parts, G['name'])
    uv_smart(garment)
    smooth_shade(garment)
    return garment, extra


def build_shoes(P, G, J, out_dir, cid):
    """Shoes / boots: a sole and an upper modelled from a subdivided box, laces as raised bars."""
    H = P['height'] / 1.78
    boot = G.get('boot', False)
    objs = []
    for side in ('L', 'R'):
        ank = J[f'ankle{side}'][0]
        toe = J[f'toe{side}'][0]
        sx = 1 if side == 'L' else -1
        L = (ank.y - toe.y) + 0.095 * H
        W = 0.098 * H * G.get('width', 1.0)
        top = (0.16 if boot else 0.085) * H
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=3, use_grid_fill=True)
        heel_y = ank.y + 0.075 * H
        for v in bm.verts:
            u = v.co.y + 0.5            # 0 toe .. 1 heel
            x = v.co.x * W
            z = (v.co.z + 0.5)
            hz = top * (0.55 + 0.45 * smoothstep(0.25, 0.65, u))         # toe box, higher collar
            if boot:
                hz = top * (0.38 + 0.62 * smoothstep(0.3, 0.6, u))
            x *= (0.78 + 0.22 * math.sin(min(1, u * 1.6) * math.pi * 0.5)) * (0.92 if u > 0.75 else 1.0)
            v.co = Vector((x + sx * 0.003, heel_y - (1 - u) * L, z * hz))
        bmesh.ops.translate(bm, verts=bm.verts, vec=Vector((ank.x, 0, 0)))
        upper = obj_from_bmesh("Shoe" + side, bm)
        subsurf(upper, 2)
        apply_modifiers(upper)
        # sole: slightly wider slab under the shoe
        bm = bmesh.new()
        bmesh.ops.create_cube(bm, size=1.0)
        bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
        for v in bm.verts:
            u = v.co.y + 0.5
            v.co = Vector((v.co.x * W * 1.06 * (0.8 + 0.2 * math.sin(min(1, u * 1.6) * math.pi * 0.5)) + ank.x + sx * 0.003,
                           heel_y + 0.004 - (1 - u) * (L + 0.008), (v.co.z + 0.5) * (0.028 if boot else 0.02)))
        sole = obj_from_bmesh("Sole" + side, bm)
        subsurf(sole, 1)
        apply_modifiers(sole)
        bvh = bvh_of(upper)
        laces = []
        for k in range(5 if boot else 4):
            y = heel_y - L * (0.42 + 0.075 * k) + (0.04 if boot else 0)
            loc, nrm, _, _ = bvh.ray_cast(Vector((ank.x, y, 0.5)), Vector((0, 0, -1)))
            if loc is None:
                continue
            b = bmesh.new()
            bmesh.ops.create_cube(b, size=1.0)
            for v in b.verts:
                v.co = Vector((v.co.x * W * 0.42, v.co.y * 0.006, v.co.z * 0.003)) + loc + Vector((0, 0, 0.0015))
            laces.append(obj_from_bmesh("Lace", b))
        shoe_objs = [upper] + laces
        objs.append((join(shoe_objs, "Shoe" + side), sole))
    uppers = join([o[0] for o in objs], "Shoes")
    soles = join([o[1] for o in objs], "Soles")
    uv_smart(uppers); uv_smart(soles)
    smooth_shade(uppers); smooth_shade(soles)
    return uppers, soles


def build_glasses(P, c, hs, L):
    ex, ey, ez = L['eye']
    bm = bmesh.new()
    objs = []
    for sx in (1, -1):
        b = bmesh.new()
        bmesh.ops.create_circle(b, cap_ends=False, segments=24, radius=1.0)
        for v in b.verts:
            v.co = Vector((v.co.x * 0.024 * hs + sx * ex, ey - 0.03 * hs, v.co.y * 0.016 * hs + ez - 0.002)) + c
        o = obj_from_bmesh("Rim", b)
        m = o.modifiers.new("Skin", 'SKIN')
        for d in o.data.skin_vertices[0].data:
            d.radius = (0.0012, 0.0012)
        apply_modifiers(o)
        objs.append(o)
        pts = [c + Vector((sx * (ex + 0.024 * hs), ey - 0.028 * hs, ez)), c + Vector((sx * 0.073 * hs, ey + 0.02 * hs, ez + 0.002)),
               c + Vector((sx * 0.075 * hs, 0.012 * hs, ez - 0.004))]
        objs.append(skin_chain(pts, [(0.0012, 0.0016)] * 3, "Temple"))
    pts = [c + Vector((ex - 0.024 * hs, ey - 0.03 * hs, ez + 0.002)), c + Vector((0, ey - 0.034 * hs, ez + 0.004)), c + Vector((-(ex - 0.024 * hs), ey - 0.03 * hs, ez + 0.002))]
    objs.append(skin_chain(pts, [(0.0012, 0.0012)] * 3, "Bridge"))
    bm.free()
    g = join(objs, "Glasses")
    smooth_shade(g)
    return g


def build_backpack(P, J, col, out_dir, cid):
    H = P['height'] / 1.78
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=2, use_grid_fill=True)
    cz = 1.22 * H
    for v in bm.verts:
        v.co = Vector((v.co.x * 0.30, 0.13 + (v.co.y + 0.5) * 0.15, cz + v.co.z * 0.40))
    ob = obj_from_bmesh("Backpack", bm)
    subsurf(ob, 2)
    apply_modifiers(ob)
    parts = [ob]
    for sx in (1, -1):
        pts = [Vector((sx * 0.09, 0.12, 1.40 * H)), Vector((sx * 0.11, 0.0, 1.47 * H)), Vector((sx * 0.12, -0.115, 1.38 * H)),
               Vector((sx * 0.13, -0.12, 1.2 * H)), Vector((sx * 0.13, 0.1, 1.06 * H))]
        parts.append(skin_chain(pts, [(0.025, 0.005)] * 5, "Strap"))
    g = join(parts, "Backpack")
    uv_smart(g)
    smooth_shade(g)
    return g
