"""
Modelling tools of the environment asset pipeline (Blender 5.3, bmesh).

Every tool creates real geometry with bevelled edges and adds it to the asset that is being built (see begin()).
Conventions: metres, Z up, an asset's front faces -Y, its origin is on the floor (or on the wall for mounted
things). Positions are given in asset space; `rot` is XYZ Euler in degrees.

  box / boxb      bevelled box (centre / bottom-centre origin)
  cyl             cylinder or cone with bevelled rims, any axis
  lathe           surface of revolution from a (radius, height) profile - bottles, cans, cups, lamp shades
  extrude         2D outline (in XZ) extruded along Y - brackets, panels with cut-outs, handles
  tube            round tube along a path - hoses, cables, wire baskets, chair frames
  soft            cushion / pillow / bag with seams and wrinkles
  sheet           draped cloth from a height function - blankets, towels, curtains
  quad            flat plane with atlas UVs - labels, displays, posters
  grille          row of slats
  cut             boolean difference
"""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix, Euler

CUR = None


class Asset:
    def __init__(self, aid):
        self.id = aid
        self.objs = []
        self.pivots = {}        # part -> dict(pivot, axis, angle | slide)
        self.colliders = None   # list of (centre, size) or None = automatic


def begin(aid):
    global CUR
    CUR = Asset(aid)
    return CUR


def part(name, pivot, axis=(0, 0, 1), angle=None, slide=None):
    """Declares a movable part: everything built with part=name turns about `axis` through `pivot` (degrees) or
    slides along `slide` (metres, vector)."""
    CUR.pivots[name] = dict(pivot=tuple(pivot), axis=tuple(axis), angle=angle, slide=tuple(slide) if slide else None)


def collider(center, size):
    if CUR.colliders is None:
        CUR.colliders = []
    CUR.colliders.append((tuple(center), tuple(size)))


def no_collider():
    CUR.colliders = []


def xf(at=(0, 0, 0), rot=(0, 0, 0)):
    return Matrix.Translation(at) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4()


def _emit(name, bm, mat, at, rot, part_name, lock=False, recalc=True):
    lay = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
    if lock:
        for f in bm.faces:
            f[lay] = 1
    bm.transform(xf(at, rot))
    # Recalculating normals only makes sense for connected surfaces. For loose single faces (labels, screens,
    # stickers) Blender's guess depends on position and flips them at random, so their built winding is kept.
    if recalc and any(not e.is_boundary for e in bm.edges):
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    if mat is not None:
        me.materials.append(mat)
    ob["part"] = part_name
    if CUR is not None:
        CUR.objs.append(ob)
    return ob


def _uv(bm):
    return bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")


# ------------------------------------------------------------------------------------------------ boxes

def box(size, at=(0, 0, 0), mat=None, bevel=0.003, seg=2, rot=(0, 0, 0), part="main", name="box"):
    """Bevelled box, `at` is its centre."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    b = min(bevel, min(size) * 0.45)
    if b > 1e-5:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=seg, profile=0.5, affect='EDGES')
    return _emit(name, bm, mat, at, rot, part)


def boxb(size, at=(0, 0, 0), mat=None, **kw):
    """Bevelled box standing on `at` (bottom centre)."""
    return box(size, (at[0], at[1], at[2] + size[2] / 2), mat, **kw)


def frame(outer, bar, depth, at=(0, 0, 0), mat=None, bevel=0.002, rot=(0, 0, 0), part="main", name="frame"):
    """Rectangular frame in the XZ plane (outer w x h, bar thickness, depth along Y), centred on `at`."""
    w, h = outer
    obs = []
    m = xf(at, rot)
    for x in (-(w - bar) / 2, (w - bar) / 2):
        obs.append((Vector((x, 0, 0)), (bar, depth, h)))
    for z in (-(h - bar) / 2, (h - bar) / 2):
        obs.append((Vector((0, 0, z)), (w - 2 * bar, depth, bar)))
    out = []
    for c, s in obs:
        p = m @ c
        out.append(box(s, tuple(p), mat, bevel=bevel, rot=rot, part=part, name=name))
    return out


# ------------------------------------------------------------------------------------------------ round things

def cyl(r, h, at=(0, 0, 0), mat=None, seg=24, bevel=0.002, r2=None, axis='z', rot=(0, 0, 0), part="main", name="cyl",
        bseg=2):
    """Cylinder (or cone with r2 at the top), centred on `at`, bevelled rims."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=seg, radius1=r, radius2=r if r2 is None else r2, depth=h)
    if bevel > 1e-5:
        rim = set()
        for f in bm.faces:
            if len(f.verts) == seg:
                rim.update(f.edges)
        b = min(bevel, h * 0.45, min(r, r if r2 is None else r2) * 0.45)
        if b > 1e-5:
            bmesh.ops.bevel(bm, geom=list(rim), offset=b, segments=bseg, profile=0.5, affect='EDGES')
    if axis == 'x':
        bm.transform(Matrix.Rotation(math.radians(90), 4, 'Y'))
    elif axis == 'y':
        bm.transform(Matrix.Rotation(math.radians(90), 4, 'X'))
    return _emit(name, bm, mat, at, rot, part)


def lathe(profile, at=(0, 0, 0), mat=None, seg=28, rot=(0, 0, 0), part="main", name="lathe", uvrect=None, vz=None,
          usweep=1.0, uoff=0.0, flat=None, bands=None, scale=(1, 1, 1)):
    """Revolves a profile [(radius, z), ...] about Z. Radius 0 closes the surface with a pole.
    uvrect=(u0, v0, u1, v1): atlas rectangle; u runs once around (front -Y in the middle of the rectangle),
    v follows z between vz=(z0, z1). flat=(u, v): the whole surface samples one atlas point (plain colour).
    bands=[(z0, z1, spec)]: profile segments whose middle lies in z0..z1 use spec instead - an atlas rectangle
    (4 numbers, wrapped once around) or an atlas point (2 numbers). scale squashes the result (oval bottles)."""
    bm = bmesh.new()
    uv = _uv(bm)
    rings = []
    for r, z in profile:
        if r < 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            # column 0 at the back (+Y) so the UV seam is behind
            rings.append([bm.verts.new((-r * math.sin(2 * math.pi * i / seg), r * math.cos(2 * math.pi * i / seg), z)) for i in range(seg)])
    zs = [p[1] for p in profile]
    z0, z1 = vz if vz else (min(zs), max(zs))

    cur = [uvrect, flat, z0, z1]

    def st(i, z):
        rect, fl, a0, a1 = cur
        if rect is None:
            return fl if fl else (i / seg, z)
        u0, v0, u1, v1 = rect
        t = (uoff + i / seg * usweep)
        v = min(1.0, max(0.0, (z - a0) / max(1e-6, a1 - a0)))
        return (u0 + (u1 - u0) * t, v0 + (v1 - v0) * v)
    for k in range(len(rings) - 1):
        a, b = rings[k], rings[k + 1]
        za, zb = profile[k][1], profile[k + 1][1]
        cur[:] = [uvrect, flat, z0, z1]
        for bz0, bz1, spec in bands or []:
            if bz0 - 1e-6 <= (za + zb) / 2 <= bz1 + 1e-6:
                cur[:] = [spec, None, bz0, bz1] if len(spec) == 4 else [None, spec, z0, z1]
        for i in range(seg):
            j = (i + 1) % seg
            if len(a) == 1 and len(b) == 1:
                continue
            if len(a) == 1:
                f = bm.faces.new((a[0], b[j], b[i])); uvs = [st(i + 0.5, za), st(i + 1, zb), st(i, zb)]
            elif len(b) == 1:
                f = bm.faces.new((a[i], a[j], b[0])); uvs = [st(i, za), st(i + 1, za), st(i + 0.5, zb)]
            else:
                f = bm.faces.new((a[i], a[j], b[j], b[i])); uvs = [st(i, za), st(i + 1, za), st(i + 1, zb), st(i, zb)]
            for l, c in zip(f.loops, uvs):
                l[uv].uv = c
    if tuple(scale) != (1, 1, 1):
        bmesh.ops.scale(bm, vec=scale, verts=bm.verts)
    return _emit(name, bm, mat, at, rot, part, lock=bool(uvrect or flat or bands))


def torus(R, r, at=(0, 0, 0), mat=None, seg=24, rseg=8, rot=(0, 0, 0), part="main", name="torus", arc=360.0):
    closed = abs(arc - 360) < 1e-3
    pts = [(R * math.cos(math.radians(a)), R * math.sin(math.radians(a)), 0) for a in np.linspace(0, arc, seg + 1)]
    if closed:
        pts = pts[:-1]          # the ring closes itself; a point at 360 deg would duplicate the first ring
    return tube(pts, r, at, mat, seg=rseg, rot=rot, part=part, name=name, closed=closed, smooth=0)


# ------------------------------------------------------------------------------------------------ outlines

def extrude(outline, depth, at=(0, 0, 0), mat=None, bevel=0.002, seg=2, rot=(0, 0, 0), part="main", name="extrude",
            holes=None):
    """Outline [(x, z), ...] (counter-clockwise seen from the front) extruded along Y by `depth`, centred in Y."""
    bm = bmesh.new()
    vs = [bm.verts.new((x, -depth / 2, z)) for x, z in outline]
    f = bm.faces.new(vs)
    r = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(0, depth, 0), verts=[e for e in r["geom"] if isinstance(e, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if bevel > 1e-5:
        try:
            bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=seg, profile=0.5, affect='EDGES', clamp_overlap=True)
        except Exception:
            pass
    ob = _emit(name, bm, mat, at, rot, part)
    for h in holes or []:
        cut(ob, h)
    return ob


def rounded_rect(w, h, r, n=5):
    """Outline of a rounded rectangle centred on the origin (for extrude)."""
    r = min(r, w / 2 - 1e-4, h / 2 - 1e-4)
    pts = []
    for cx, cz, a0 in ((w / 2 - r, h / 2 - r, 0), (-w / 2 + r, h / 2 - r, 90), (-w / 2 + r, -h / 2 + r, 180), (w / 2 - r, -h / 2 + r, 270)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append((cx + r * math.cos(a), cz + r * math.sin(a)))
    return pts


def rbox(size, at=(0, 0, 0), mat=None, radius=0.02, bevel=0.002, rot=(0, 0, 0), part="main", name="rbox", n=5):
    """Box with rounded vertical... rounded outline seen from the front (XZ), extruded along Y."""
    return extrude(rounded_rect(size[0], size[2], radius, n), size[1], at, mat, bevel=bevel, rot=rot, part=part, name=name)


# ------------------------------------------------------------------------------------------------ tubes

def _catmull(points, per=6, closed=False):
    P = [Vector(p) for p in points]
    if per <= 0 or len(P) < 3:
        return P
    out = []
    n = len(P)
    rng = range(n) if closed else range(n - 1)
    for i in rng:
        p0 = P[(i - 1) % n] if (closed or i > 0) else P[0]
        p1, p2 = P[i], P[(i + 1) % n]
        p3 = P[(i + 2) % n] if (closed or i + 2 < n) else P[-1]
        for k in range(per):
            t = k / per
            out.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    if not closed:
        out.append(P[-1])
    return out


def tube(points, r, at=(0, 0, 0), mat=None, seg=8, rot=(0, 0, 0), part="main", name="tube", closed=False, smooth=5,
         caps=True, radii=None):
    """Round tube along a path. smooth = interpolated points per segment (0 = straight segments with mitred corners)."""
    path = _catmull(points, smooth, closed)
    n = len(path)
    bm = bmesh.new()
    rings = []
    up = Vector((0, 0, 1))
    prev_n = None
    for i, p in enumerate(path):
        a = path[(i - 1) % n] if (closed or i > 0) else p
        b = path[(i + 1) % n] if (closed or i < n - 1) else p
        t = (b - a)
        if t.length < 1e-9:
            t = Vector((0, 0, 1))
        t.normalize()
        if prev_n is None:
            ref = up if abs(t.dot(up)) < 0.95 else Vector((1, 0, 0))
            nrm = (ref - t * ref.dot(t)).normalized()
        else:
            nrm = (prev_n - t * prev_n.dot(t))
            nrm = nrm.normalized() if nrm.length > 1e-6 else prev_n
        prev_n = nrm
        bn = t.cross(nrm)
        rr = r if radii is None else radii[min(len(radii) - 1, int(i * len(radii) / n))]
        rings.append([bm.verts.new(p + (nrm * math.cos(2 * math.pi * k / seg) + bn * math.sin(2 * math.pi * k / seg)) * rr) for k in range(seg)])
    cnt = n if closed else n - 1
    for i in range(cnt):
        a, b = rings[i], rings[(i + 1) % n]
        for k in range(seg):
            j = (k + 1) % seg
            bm.faces.new((a[k], a[j], b[j], b[k]))
    if caps and not closed:
        bm.faces.new(list(reversed(rings[0])))
        bm.faces.new(rings[-1])
    return _emit(name, bm, mat, at, rot, part)


# ------------------------------------------------------------------------------------------------ soft things

def soft(size, at=(0, 0, 0), mat=None, puff=0.6, wrinkle=0.004, seed=1, res=10, rot=(0, 0, 0), part="main", name="soft",
         pinch=0.75, seam=True, uvrect=None, sag=0.0):
    """Cushion: thick in the middle, pinched towards the edges, slightly irregular. size = (w, d, thickness).
    uvrect maps the top face (and mirrored, the bottom) to an atlas rectangle - printed bags."""
    w, d, t = size
    rng = np.random.default_rng(seed)
    bm = bmesh.new()
    uv = _uv(bm)
    nx, ny = res, max(4, int(res * d / max(w, 1e-6)))
    nx = max(4, nx)

    def height(u, v):
        # u, v in -1..1
        e = 1 - (abs(u) ** 2.6) * pinch
        f = 1 - (abs(v) ** 2.6) * pinch
        return max(0.0, e) ** 0.5 * max(0.0, f) ** 0.5

    noise = rng.normal(0, 1, (ny + 1, nx + 1))
    grids = {}
    for side in (1, -1):
        grid = []
        grids[side] = grid
        for j in range(ny + 1):
            row = []
            for i in range(nx + 1):
                u, v = -1 + 2 * i / nx, -1 + 2 * j / ny
                h = height(u, v)
                z = side * (t / 2) * (puff * h + (1 - puff) * (1 if h > 0.05 else h * 20))
                z += noise[j, i] * wrinkle * h * (1 if side > 0 else 0.4)
                if side < 0:
                    z *= (1 - sag)
                row.append(bm.verts.new((u * w / 2, v * d / 2, z)))
            grid.append(row)
        for j in range(ny):
            for i in range(nx):
                q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                f = bm.faces.new(q if side > 0 else tuple(reversed(q)))
                if uvrect:
                    u0, v0, u1, v1 = uvrect
                    for l in f.loops:
                        x, y = l.vert.co.x / w + 0.5, l.vert.co.y / d + 0.5
                        if side < 0:
                            x = 1 - x
                        l[uv].uv = (u0 + (u1 - u0) * x, v0 + (v1 - v0) * y)
    if pinch < 0.999:       # side walls between the top and bottom sheet
        a, b = grids[1], grids[-1]
        ring = [(0, i) for i in range(nx)] + [(j, nx) for j in range(ny)] + [(ny, i) for i in range(nx, 0, -1)] + [(j, 0) for j in range(ny, 0, -1)]
        for k in range(len(ring)):
            (j0, i0), (j1, i1) = ring[k], ring[(k + 1) % len(ring)]
            f = bm.faces.new((b[j0][i0], b[j1][i1], a[j1][i1], a[j0][i0]))
            if uvrect:
                for l in f.loops:
                    l[uv].uv = (uvrect[0], uvrect[1])
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    return _emit(name, bm, mat, at, rot, part, lock=bool(uvrect))


def sheet(w, d, fn, at=(0, 0, 0), mat=None, res=(24, 24), thickness=0.006, rot=(0, 0, 0), part="main", name="sheet"):
    """Cloth: z = fn(u, v) with u, v in -1..1 (may also return (dx, dy, z)), given a thickness."""
    nx, ny = res
    bm = bmesh.new()
    grid = []
    for j in range(ny + 1):
        row = []
        for i in range(nx + 1):
            u, v = -1 + 2 * i / nx, -1 + 2 * j / ny
            r = fn(u, v)
            dx, dy, z = (0, 0, r) if not isinstance(r, tuple) else r
            row.append(bm.verts.new((u * w / 2 + dx, v * d / 2 + dy, z)))
        grid.append(row)
    for j in range(ny):
        for i in range(nx):
            bm.faces.new((grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    if thickness > 0:
        bmesh.ops.solidify(bm, geom=bm.faces[:], thickness=thickness)
    return _emit(name, bm, mat, at, rot, part)


# ------------------------------------------------------------------------------------------------ flat things

def quad(w, h, at=(0, 0, 0), mat=None, uvrect=(0, 0, 1, 1), rot=(0, 0, 0), part="main", name="quad", two_sided=False):
    """Plane in XZ facing -Y (the asset's front) with atlas UVs - labels, displays, posters, stickers."""
    bm = bmesh.new()
    uv = _uv(bm)
    u0, v0, u1, v1 = uvrect
    vs = [bm.verts.new(c) for c in ((-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2))]
    f = bm.faces.new(vs)
    for l, c in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
        l[uv].uv = c
    if two_sided:
        f2 = bm.faces.new(list(reversed(vs)))
        for l, c in zip(f2.loops, ((u0, v1), (u1, v1), (u1, v0), (u0, v0))):
            l[uv].uv = c
    return _emit(name, bm, mat, at, rot, part, lock=True, recalc=False)   # built winding faces -Y; keep it


def grille(w, h, n, at=(0, 0, 0), mat=None, depth=0.006, slat=None, rot=(0, 0, 0), part="main", name="grille", tilt=25,
           vertical=False):
    """n slats across a w x h opening in the XZ plane."""
    m = xf(at, rot)
    out = []
    for i in range(n):
        t = (i + 0.5) / n - 0.5
        if vertical:
            s = slat or w / n * 0.5
            p = m @ Vector((t * w, 0, 0))
            out.append(box((s, depth, h), tuple(p), mat, bevel=0.0008, seg=1, rot=rot, part=part, name=name))
        else:
            s = slat or h / n * 0.5
            p = m @ Vector((0, 0, t * h))
            out.append(box((w, depth, s), tuple(p), mat, bevel=0.0008, seg=1, rot=(rot[0] + tilt, rot[1], rot[2]), part=part, name=name))
    return out


def mapped_box(size, at, mat, rects, bevel=0.002, rot=(0, 0, 0), part="main", name="pack"):
    """Box whose faces show atlas rectangles: rects = dict(front, back, left, right, top, bottom) -> (u0, v0, u1, v1).
    Missing faces use 'front'. Used for printed packaging (cereal boxes, cartons, cigarette-free cardboard)."""
    w, d, h = size
    bm = bmesh.new()
    uv = _uv(bm)
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=size, verts=bm.verts)
    b = min(bevel, min(size) * 0.3)
    if b > 1e-5:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=b, segments=1, profile=0.5, affect='EDGES')
    bm.normal_update()
    for f in bm.faces:
        n = f.normal
        ax = max(range(3), key=lambda k: abs(n[k]))
        if ax == 1:
            key = "front" if n.y < 0 else "back"
            def st(c, s=(1 if n.y < 0 else -1)): return (s * c.x / w + 0.5, c.z / h + 0.5)
        elif ax == 0:
            key = "right" if n.x > 0 else "left"
            def st(c, s=(1 if n.x > 0 else -1)): return (s * c.y / d + 0.5, c.z / h + 0.5)
        else:
            key = "top" if n.z > 0 else "bottom"
            def st(c, s=(1 if n.z > 0 else -1)): return (c.x / w + 0.5, s * c.y / d + 0.5)
        r = rects.get(key) or rects["front"]
        for l in f.loops:
            s, t = st(l.vert.co)
            s, t = min(1, max(0, s)), min(1, max(0, t))
            l[uv].uv = (r[0] + (r[2] - r[0]) * s, r[1] + (r[3] - r[1]) * t)
    return _emit(name, bm, mat, at, rot, part, lock=True)


# ------------------------------------------------------------------------------------------------ editing

def cut(target, cutter, keep=False):
    """Boolean difference: cutter is removed from target. The cut faces get the target's first material."""
    if target.data.materials and not cutter.data.materials:
        cutter.data.materials.append(target.data.materials[0])
    m = target.modifiers.new("cut", 'BOOLEAN')
    m.operation = 'DIFFERENCE'
    m.object = cutter
    m.solver = 'EXACT'
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(target.evaluated_get(deps), preserve_all_data_layers=True, depsgraph=deps)
    old = target.data
    target.modifiers.clear()
    target.data = me
    bpy.data.meshes.remove(old)
    if not keep:
        drop(cutter)
    return target


def drop(ob):
    if CUR is not None and ob in CUR.objs:
        CUR.objs.remove(ob)
    me = ob.data
    bpy.data.objects.remove(ob)
    if me.users == 0:
        bpy.data.meshes.remove(me)


def cutter_box(size, at, rot=(0, 0, 0)):
    ob = box(size, at, None, bevel=0, rot=rot, name="cutter")
    return ob


def cutter_cyl(r, h, at, axis='y', seg=24, rot=(0, 0, 0)):
    return cyl(r, h, at, None, seg=seg, bevel=0, axis=axis, rot=rot, name="cutter")


def move(obs, by=(0, 0, 0), rot=(0, 0, 0), about=(0, 0, 0)):
    """Moves finished pieces (a list of objects, or one)."""
    obs = obs if isinstance(obs, (list, tuple)) else [obs]
    m = Matrix.Translation(by) @ Matrix.Translation(about) @ Euler([math.radians(a) for a in rot]).to_matrix().to_4x4() @ Matrix.Translation(-Vector(about))
    for ob in obs:
        ob.data.transform(m)
    return obs


def copy(obs, by=(0, 0, 0), rot=(0, 0, 0), about=(0, 0, 0), mirror_x=False, part=None):
    """Duplicates pieces (optionally mirrored across the YZ plane)."""
    obs = obs if isinstance(obs, (list, tuple)) else [obs]
    out = []
    for ob in obs:
        me = ob.data.copy()
        n = bpy.data.objects.new(ob.name, me)
        bpy.context.scene.collection.objects.link(n)
        n["part"] = part or ob["part"]
        if mirror_x:
            me.transform(Matrix.Scale(-1, 4, (1, 0, 0)))
            me.flip_normals()
        CUR.objs.append(n)
        out.append(n)
    move(out, by, rot, about)
    return out


def since(mark):
    """Objects added to the current asset after `mark` (= len(CUR.objs) taken earlier)."""
    return CUR.objs[mark:]


def mark():
    return len(CUR.objs)


def set_part(obs, name):
    for ob in (obs if isinstance(obs, (list, tuple)) else [obs]):
        ob["part"] = name
