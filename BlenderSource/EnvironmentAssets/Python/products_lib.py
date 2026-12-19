"""
Product shapes and packaging artwork shared by the product assets and by everything that is stocked with them
(shelves, refrigerators, the kitchen at home).

A product is defined once:  product("cola_can", "can330", wrap(...))  and can then be stamped anywhere:
    put("cola_can", at=(x, y, z), seg=10)
Each product uses exactly one material (an atlas page): plain parts (caps, liquid, foil) sample colour swatches
in the same atlas, so a stocked shelf is drawn with one or two materials.

seg > 12 builds the detailed single-product version (pull tabs, crown caps, crimped seams ...), seg <= 12 the cheap
shelf version (about 100-350 triangles).

All brands, logos and texts are invented for this game.
"""
import math
import numpy as np
import bmesh
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK, CREAM

PRODUCTS = {}       # id -> dict(shape, label, opts, size=(w, d, h), name)


def dark(c, f=0.6):
    return tuple(v * f for v in c)


def light(c, f=0.5):
    return tuple(v + (1 - v) * f for v in c)


def mix(a, b, t):
    return tuple(a[i] * (1 - t) + b[i] * t for i in range(3))


MAKER = "Rigiblick Handels AG, 6402 Merlischachen"


# ------------------------------------------------------------------------------------------------ artwork

def _front(brand, sub, base, accent, ink, icon, style, font, tag=None):
    """Front panel artwork in a 0..1 view."""
    el = []
    if style == "band":
        el += [("grad", dark(base, 0.72), base), ("rect", -0.02, 0.30, 1.04, 0.40, accent),
               ("rect", -0.02, 0.285, 1.04, 0.012, ink), ("rect", -0.02, 0.703, 1.04, 0.012, ink),
               ("text", brand, 0.5, 0.52, 0.17, ink, font, "c", 0.9)]
        if icon:
            el.append(("icon", icon, 0.5, 0.84, 0.09, accent, base))
        el.append(("text", sub, 0.5, 0.17, 0.075, ink, "bold", "c", 0.86))
    elif style == "badge":
        el += [("grad", dark(base, 0.7), light(base, 0.12)), ("ellipse", 0.5, 0.56, 0.47, 0.25, dark(accent, 0.75)),
               ("ellipse", 0.5, 0.57, 0.45, 0.23, accent), ("text", brand, 0.5, 0.57, 0.15, ink, font, "c", 0.78)]
        if icon:
            el.append(("icon", icon, 0.5, 0.88, 0.075, ink, accent))
        el.append(("text", sub, 0.5, 0.2, 0.08, ink, "bold", "c", 0.86))
    elif style == "bar":         # long thin bars and lollies: the brand fills the full height, flavour wedge on the right
        el += [("grad", dark(base, 0.72), base), ("poly", [(0.70, -0.02), (1.02, -0.02), (1.02, 1.02), (0.78, 1.02)], accent),
               ("poly", [(0.68, -0.02), (0.70, -0.02), (0.78, 1.02), (0.76, 1.02)], ink),
               ("text", brand, 0.36, 0.53, 0.32, ink, font, "c", 0.64), ("text", sub, 0.36, 0.21, 0.15, ink, "bold", "c", 0.62)]
        if icon:
            el.append(("icon", icon, 0.88, 0.50, 0.26, ink, accent))
    elif style == "diag":
        el += [("fill", base), ("poly", [(-0.02, -0.02), (1.02, -0.02), (1.02, 0.30), (-0.02, 0.62)], accent),
               ("poly", [(-0.02, 0.62), (1.02, 0.30), (1.02, 0.34), (-0.02, 0.66)], ink),
               ("text", brand, 0.5, 0.80, 0.15, ink, font, "c", 0.9)]
        if icon:
            el.append(("icon", icon, 0.5, 0.36, 0.15, ink, accent))
        el.append(("text", sub, 0.5, 0.09, 0.07, ink, "bold", "c", 0.86))
    elif style == "window":      # light label with a coloured field - dairy, bakery, tea
        el += [("fill", CREAM), ("rect", 0.06, 0.40, 0.88, 0.50, base, 0.06), ("text", brand, 0.5, 0.70, 0.15, ink, font, "c", 0.8)]
        if icon:
            el.append(("icon", icon, 0.5, 0.50, 0.07, accent, base))
        el += [("text", sub, 0.5, 0.26, 0.08, dark(base, 0.7), "bold", "c", 0.86), ("rect", 0.2, 0.15, 0.6, 0.012, accent)]
    elif style == "stripe":      # vertical stripes - retro soda, sweets
        el += [("fill", base), ("stripes", -0.02, -0.02, 1.04, 1.04, 7, dark(base, 0.82)),
               ("rect", -0.02, 0.36, 1.04, 0.36, accent), ("text", brand, 0.5, 0.55, 0.17, ink, font, "c", 0.92)]
        if icon:
            el.append(("icon", icon, 0.5, 0.86, 0.08, ink, accent))
        el.append(("text", sub, 0.5, 0.2, 0.075, ink, "bold", "c", 0.86))
    elif style == "dark":        # premium: dark with a thin frame
        el += [("grad", dark(base, 0.5), base), ("rect", 0.05, 0.05, 0.90, 0.006, accent), ("rect", 0.05, 0.944, 0.90, 0.006, accent),
               ("text", brand, 0.5, 0.60, 0.14, accent, font, "c", 0.86)]
        if icon:
            el.append(("icon", icon, 0.5, 0.82, 0.07, accent, base))
        el += [("rect", 0.3, 0.46, 0.4, 0.006, accent), ("text", sub, 0.5, 0.33, 0.07, ink, "regular", "c", 0.82)]
    elif style == "sandwich":    # brand strip above a film window (the window itself is modelled)
        el += [("fill", base), ("rect", -0.02, 0.63, 1.04, 0.39, accent), ("text", brand, 0.34, 0.83, 0.17, ink, font, "c", 0.5),
               ("text", sub, 0.34, 0.69, 0.07, ink, "bold", "c", 0.56), ("rect", 0.70, 0.69, 0.26, 0.26, CREAM, 0.03),
               ("text", "FRISCH", 0.83, 0.86, 0.05, accent, "black", "c", 0.22), ("text", "täglich", 0.83, 0.77, 0.045, accent, "script", "c", 0.22)]
        if icon:
            el.append(("icon", icon, 0.06, 0.82, 0.07, ink, accent))
    elif style == "sticker":     # paper label stuck on a plain coloured container
        el += [("fill", base), ("rect", 0.10, 0.16, 0.80, 0.60, accent, 0.03), ("rect", 0.10, 0.60, 0.80, 0.16, dark(base, 0.55), 0.03),
               ("rect", 0.10, 0.60, 0.80, 0.05, dark(base, 0.55)), ("text", brand, 0.5, 0.675, 0.085, accent, font, "c", 0.72),
               ("text", sub, 0.5, 0.47, 0.085, ink, "black", "c", 0.72), ("rect", 0.18, 0.395, 0.64, 0.008, ink)]
        if icon:
            el.append(("icon", icon, 0.5, 0.285, 0.065, ink, accent))
    elif style == "kraft":       # paper bag: big type, coloured foot
        el += [("fill", base), ("rect", -0.02, -0.02, 1.04, 0.24, accent), ("rect", -0.02, 0.22, 1.04, 0.012, ink),
               ("rect", 0.08, 0.86, 0.84, 0.008, ink), ("text", brand, 0.5, 0.74, 0.12, ink, font, "c", 0.84),
               ("text", sub, 0.5, 0.10, 0.075, WHITE, "bold", "c", 0.86)]
        if icon:
            el.append(("icon", icon, 0.5, 0.46, 0.14, accent, base))
    else:                         # "plain"
        el += [("fill", base), ("text", brand, 0.5, 0.62, 0.17, ink, font, "c", 0.9), ("text", sub, 0.5, 0.3, 0.08, accent, "bold", "c", 0.86)]
        if icon:
            el.append(("icon", icon, 0.5, 0.86, 0.08, accent, base))
    if tag:
        el += [("circle", 0.82, 0.86, 0.085, (0.92, 0.80, 0.10)), ("text", tag, 0.82, 0.86, 0.05, BLACK, "black", "c", 0.2, 12)]
    return el


def _back(brand, base, ink, weight, text=None):
    paper = light(base, 0.86)
    return [("fill", dark(base, 0.85)), ("text", brand, 0.5, 0.92, 0.055, ink, "bold", "c", 0.86),
            ("nutri", 0.07, 0.36, 0.86, 0.46, BLACK, paper),
            ("text", text or "Zutaten / Ingrédients: siehe Aufdruck.", 0.5, 0.30, 0.026, ink, "regular", "c", 0.86),
            ("text", MAKER, 0.5, 0.255, 0.024, ink, "regular", "c", 0.86),
            ("barcode", 0.08, 0.04, 0.46, 0.18), ("text", weight, 0.78, 0.13, 0.055, ink, "bold", "c", 0.36)]


def _back_plain(brand, base, ink, weight, text=None):
    """Back of a non-food pack: instructions instead of a nutrition table."""
    paper = light(base, 0.86)
    rows = (text or "Gebrauchsanweisung beachten.|Ausser Reichweite von Kindern aufbewahren.|Mode d'emploi: voir emballage.").split("|")
    el = [("fill", dark(base, 0.85)), ("text", brand, 0.5, 0.92, 0.055, ink, "bold", "c", 0.86), ("rect", 0.07, 0.36, 0.86, 0.46, paper)]
    for i, row in enumerate(rows[:6]):
        el.append(("text", row, 0.11, 0.77 - i * 0.07, 0.028, BLACK, "regular", "l", 0.78))
    el += [("text", MAKER, 0.5, 0.29, 0.024, ink, "regular", "c", 0.86),
           ("barcode", 0.08, 0.04, 0.46, 0.18), ("text", weight, 0.78, 0.13, 0.055, ink, "bold", "c", 0.36)]
    return el


def wrap(lid, brand, sub, base, accent, ink=WHITE, icon=None, style="band", font="black", px=(560, 240), smooth=0.62,
         weight="50 cl", atlas="Drinks", tag=None):
    """Label that wraps once around a bottle or can: front in the middle, nutrition and barcode at the back."""
    el = [("fill", base)]
    if style in ("band", "stripe"):
        el += [("grad", dark(base, 0.72), base)]
    # the front may only use about a third of the circumference, or the brand wraps out of sight
    fr = [(e[:8] + (e[8] * 0.62,) + e[9:]) if e[0] == "text" and len(e) > 8 else e for e in _front(brand, sub, base, accent, ink, icon, style, font, tag)]
    el += [("view", 0.26, 0, 0.74, 1)] + fr
    paper = light(base, 0.86)
    el += [("view", 0.0, 0, 0.26, 1), ("fill", dark(base, 0.8)), ("barcode", 0.14, 0.1, 0.72, 0.3),
           ("text", weight, 0.5, 0.56, 0.085, ink, "bold", "c", 0.8), ("text", brand, 0.5, 0.80, 0.07, ink, font, "c", 0.8),
           ("view", 0.74, 0, 1.0, 1), ("fill", dark(base, 0.8)), ("nutri", 0.08, 0.26, 0.84, 0.64, BLACK, paper),
           ("text", MAKER, 0.5, 0.14, 0.035, ink, "regular", "c", 0.86)]
    return LP.label(lid, px[0], px[1], el, smooth, atlas)


def pack(lid, brand, sub, base, accent, ink=WHITE, icon=None, style="band", font="black", px=(300, 400), smooth=0.45,
         weight="150 g", atlas="Food", tag=None, side=0.25, text=None, food=True):
    """Front | back | side artwork of a bag, box or bar. `side` = side width relative to the front width."""
    wf = 1.0 / (2.0 + side)
    el = [("view", 0, 0, wf, 1)] + _front(brand, sub, base, accent, ink, icon, style, font, tag)
    el += [("view", wf, 0, 2 * wf, 1)] + (_back if food else _back_plain)(brand, base, ink, weight, text)
    el += [("view", 2 * wf, 0, 1, 1), ("fill", dark(base, 0.78)), ("text", brand, 0.5, 0.5, 0.09, ink, font, "c", 0.86, 90)]
    return LP.label(lid, int(px[0] * (2 + side)), px[1], el, smooth, atlas)


def art(lid, front, back=None, px=(300, 400), smooth=0.45, atlas="Kiosk", side=0.0, side_el=None):
    """Free artwork laid out like pack(): front | back | side element lists (each in its own 0..1 view)."""
    wf = 1.0 / (2.0 + side)
    el = [("view", 0, 0, wf, 1)] + list(front) + [("view", wf, 0, 2 * wf, 1)] + list(back if back is not None else front)
    if side > 0:
        el += [("view", 2 * wf, 0, 1, 1)] + list(side_el or [("fill", (0.5, 0.5, 0.5))])
    return LP.label(lid, int(px[0] * (2 + side)), px[1], el, smooth, atlas)


def parts_of(lid, side=0.25):
    """(front, back, side) rectangles of a pack label."""
    r = LP.rect(lid)
    wf = 1.0 / (2.0 + side)
    return LP.sub(r, 0, 0, wf, 1), LP.sub(r, wf, 0, 2 * wf, 1), LP.sub(r, 2 * wf, 0, 1, 1)


# ------------------------------------------------------------------------------------------------ colours
# every shape: fn(label, at, rot, seg, part, **opts) builds geometry standing on `at`, front towards -Y

def _sw(color, smooth, atlas):
    """Plain colour of a product part. Swatches are declared when the product is defined (see product())."""
    return LP.flat(color, 0.7, atlas)[1]


# colours the shapes use when a product does not override them
DEFAULTS = [(0.1, 0.05, 0.02), (0.8, 0.1, 0.1), (0.72, 0.73, 0.74), (0.66, 0.67, 0.68), (0.4, 0.1, 0.05), (0.75, 0.6, 0.2),
            (0.8, 0.8, 0.82), (0.9, 0.9, 0.9)]

# named plain colours every product may use: name -> (colour, smoothness)
PAL = {
    "white": ((0.93, 0.93, 0.92), 0.55), "black": ((0.035, 0.035, 0.04), 0.55), "grey": ((0.50, 0.51, 0.52), 0.5),
    "dgrey": ((0.20, 0.21, 0.22), 0.5), "lgrey": ((0.76, 0.77, 0.78), 0.5),
    "alu": ((0.74, 0.75, 0.76), 0.85), "alu_dark": ((0.52, 0.53, 0.55), 0.8), "steel": ((0.66, 0.67, 0.68), 0.8),
    "foil": ((0.82, 0.83, 0.85), 0.9), "foilgold": ((0.83, 0.68, 0.30), 0.9), "gold": ((0.78, 0.60, 0.22), 0.8),
    "copper": ((0.72, 0.42, 0.22), 0.8), "clear": ((0.84, 0.89, 0.91), 0.96), "film": ((0.88, 0.90, 0.92), 0.93),
    "kraft": ((0.70, 0.54, 0.36), 0.12), "paper": ((0.92, 0.90, 0.85), 0.15), "newsprint": ((0.80, 0.79, 0.74), 0.08),
    "card": ((0.62, 0.55, 0.45), 0.1), "pulp": ((0.70, 0.66, 0.56), 0.04), "score": ((0.86, 0.68, 0.42), 0.15), "tissue": ((0.96, 0.96, 0.95), 0.03),
    "crumb": ((0.93, 0.86, 0.68), 0.08), "bread": ((0.78, 0.56, 0.28), 0.2), "crust": ((0.52, 0.30, 0.12), 0.3),
    "ham": ((0.88, 0.52, 0.50), 0.35), "salad": ((0.42, 0.66, 0.20), 0.3), "cheese": ((0.96, 0.78, 0.28), 0.35),
    "egg": ((0.97, 0.95, 0.86), 0.3), "yolk": ((0.96, 0.72, 0.14), 0.3), "cucumber": ((0.66, 0.82, 0.48), 0.4),
    "salami": ((0.56, 0.13, 0.11), 0.4), "fat": ((0.93, 0.86, 0.82), 0.35), "casing": ((0.30, 0.10, 0.07), 0.5), "choc": ((0.26, 0.14, 0.08), 0.45),
    "wafer": ((0.86, 0.66, 0.36), 0.15), "wood": ((0.82, 0.68, 0.46), 0.15), "stem": ((0.30, 0.20, 0.10), 0.2),
    "red": ((0.78, 0.09, 0.09), 0.6), "blue": ((0.10, 0.30, 0.68), 0.6), "green": ((0.12, 0.50, 0.22), 0.6),
    "yellow": ((0.95, 0.78, 0.10), 0.6), "orange": ((0.93, 0.47, 0.06), 0.6), "pink": ((0.90, 0.36, 0.54), 0.6),
    "purple": ((0.42, 0.18, 0.52), 0.6), "navy": ((0.06, 0.12, 0.30), 0.6), "teal": ((0.05, 0.45, 0.46), 0.6),
    "rubber": ((0.06, 0.06, 0.065), 0.25), "amber": ((0.42, 0.20, 0.04), 0.9), "flame": ((0.95, 0.45, 0.10), 0.5),
}


class _Ctx:
    """What a shape builder gets: the product's material and label, colour swatches and painted modelling tools.
    Everything is built at the origin and moved to its place afterwards."""

    def __init__(s, lid, seg, part):
        s.lid = lid
        s.m, s.r = LP.use(lid)
        s.atlas = LP.LABELS[lid]["atlas"]
        s.seg = seg
        s.part = part
        s.hero = seg > 12

    def sw(s, c):
        """Atlas point of a plain colour: a PAL name or an rgb tuple declared by the product."""
        if isinstance(c, str):
            col, sm = PAL[c]
            return LP.flat(col, sm, s.atlas)[1]
        return LP.flat(c, 0.7, s.atlas)[1]

    def paint(s, obs, c):
        _uvmap(obs, None, s.sw(c))
        return obs

    def box(s, size, at, c, bevel=0.0015, rot=(0, 0, 0), bseg=1, cheap_bevel=False):
        b = bevel if (s.hero or cheap_bevel) else 0
        return s.paint(T.box(size, at, s.m, bevel=b, seg=bseg, rot=rot, part=s.part, name="p"), c)

    def cyl(s, r, h, at, c, seg=None, axis='z', r2=None, bevel=0.001, rot=(0, 0, 0)):
        return s.paint(T.cyl(r, h, at, s.m, seg=seg or s.seg, bevel=bevel if s.hero else 0, r2=r2, axis=axis, rot=rot, part=s.part,
                             bseg=1, name="p"), c)

    def lathe(s, prof, c, bands=(), at=(0, 0, 0), rot=(0, 0, 0), seg=None, scale=(1, 1, 1)):
        """bands = [(z0, z1, atlas rectangle | colour)]"""
        bl = [(a, b, sp if (isinstance(sp, tuple) and len(sp) == 4) else s.sw(sp)) for a, b, sp in bands]
        return T.lathe(prof, at, s.m, seg=seg or s.seg, rot=rot, part=s.part, flat=s.sw(c), bands=bl, scale=scale, name="p")

    def tube(s, pts, r, c, seg=6, at=(0, 0, 0), rot=(0, 0, 0), smooth=4, closed=False, radii=None):
        return s.paint(T.tube(pts, r, at, s.m, seg=seg, rot=rot, part=s.part, closed=closed, smooth=smooth, radii=radii, name="p"), c)

    def extrude(s, outline, depth, at, c, bevel=0.001, rot=(0, 0, 0)):
        return s.paint(T.extrude(outline, depth, at, s.m, bevel=bevel if s.hero else 0, seg=1, rot=rot, part=s.part, name="p"), c)

    def proj(s, obs, front=None, back=None, c="white", axis="y", thr=0.5, ext=None):
        """Planar print: faces looking to the front (-Y, or up with axis='z') show `front`, the opposite ones `back`,
        everything else the plain colour c. The rectangles span the bounding box of the pieces (or ext=(lo, hi))."""
        obs = obs if isinstance(obs, (list, tuple)) else [obs]
        if ext is None:
            co = np.array([v.co[:] for ob in obs for v in ob.data.vertices])
            lo, hi = co.min(0), co.max(0)
        else:
            lo, hi = np.array(ext[0], float), np.array(ext[1], float)
        d = np.maximum(hi - lo, 1e-9)
        ia, ib = (0, 2) if axis == "y" else (0, 1)

        def fn(n, f):
            k = -n.y if axis == "y" else n.z
            if k > thr and front:
                return front, lambda co: ((co[ia] - lo[ia]) / d[ia], (co[ib] - lo[ib]) / d[ib])
            if k < -thr and back:
                if axis == "y":
                    return back, lambda co: (1 - (co[ia] - lo[ia]) / d[ia], (co[ib] - lo[ib]) / d[ib])
                return back, lambda co: ((co[ia] - lo[ia]) / d[ia], 1 - (co[ib] - lo[ib]) / d[ib])
            return None
        _uvmap(obs, fn, s.sw(c))
        return obs


def _uvmap(obs, fn, pt):
    """fn(normal, face) -> (rect, st(co) -> (s, t)) or None for the plain colour at atlas point pt."""
    for ob in (obs if isinstance(obs, (list, tuple)) else [obs]):
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        uv = T._uv(bm)
        lay = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
        bm.normal_update()
        for f in bm.faces:
            f[lay] = 1
            r = fn(f.normal, f) if fn else None
            for l in f.loops:
                if r is None:
                    l[uv].uv = pt
                else:
                    rect, st = r
                    a, b = st(l.vert.co)
                    a, b = min(1.0, max(0.0, a)), min(1.0, max(0.0, b))
                    l[uv].uv = (rect[0] + (rect[2] - rect[0]) * a, rect[1] + (rect[3] - rect[1]) * b)
        bm.to_mesh(ob.data)
        bm.free()


def _wrapfn(build, **defaults):
    """Turns build(ctx, **opts) into a shape function fn(label, at, rot, seg, part, **opts)."""
    def fn(lid, at, rot, seg, part, **kw):
        mk = T.mark()
        build(_Ctx(lid, seg, part), **{**defaults, **kw})
        obs = T.since(mk)
        if tuple(at) != (0, 0, 0) or tuple(rot) != (0, 0, 0):
            T.move(obs, by=at, rot=rot)
        return obs
    return fn


def _fluted(c, r, z0, z1, col, n=21, amp=0.08, rtop=0.80):
    """Skirt with n flutes and a flat top: crown caps, knurled lids."""
    bm = bmesh.new()
    seg = 2 * n
    hh = z1 - z0

    def ring(rad, z, a):
        return [bm.verts.new((-rad * (1 + (a if i % 2 else -a * 0.35)) * math.sin(2 * math.pi * i / seg),
                              rad * (1 + (a if i % 2 else -a * 0.35)) * math.cos(2 * math.pi * i / seg), z)) for i in range(seg)]
    rings = [ring(r, z0, amp), ring(r * 0.985, z0 + hh * 0.55, amp * 0.5), ring(r * 0.97, z1 - hh * 0.14, 0), ring(r * rtop, z1, 0)]
    for a, b in zip(rings, rings[1:]):
        for i in range(seg):
            j = (i + 1) % seg
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(rings[-1])
    ob = T._emit("flute", bm, c.m, (0, 0, 0), (0, 0, 0), c.part, lock=True)
    return c.paint(ob, col)


def _loft(c, st, n=8, e=0.6, name="loft"):
    """Skin along X through stations (x, half depth, half height, centre z[, centre y]); the section is a superellipse
    (e = 1 ellipse, smaller = boxier). Both ends are closed."""
    bm = bmesh.new()
    rings = []
    for s_ in st:
        x, a, b, zc = s_[:4]
        yc = s_[4] if len(s_) > 4 else 0.0
        ring = []
        for k in range(n):
            t = 2 * math.pi * (k + 0.5) / n
            cs, sn = math.cos(t), math.sin(t)
            ring.append(bm.verts.new((x, yc + a * math.copysign(abs(cs) ** e, cs), zc + b * math.copysign(abs(sn) ** e, sn))))
        rings.append(ring)
    for a, b in zip(rings, rings[1:]):
        for k in range(n):
            j = (k + 1) % n
            bm.faces.new((a[k], b[k], b[j], a[j]))
    bm.faces.new(rings[0])
    bm.faces.new(list(reversed(rings[-1])))
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    return T._emit(name, bm, c.m, (0, 0, 0), (0, 0, 0), c.part, lock=True)


def _flowwrap(c, w, d, h, front, back, fin=0.009, col="foil", puff=1.0, zig=True):
    """Flow-wrapped bar lying along X: plump body, flat crimped fins at both ends, artwork on top."""
    n = 10 if c.hero else 6
    t = min(h * 0.9, w * 0.12)
    hz = h / 2
    xs = [(-w / 2, 0.0006), (-w / 2 + fin, 0.0007), (-w / 2 + fin + t * 0.5, hz * 0.72), (-w / 2 + fin + t, hz)]
    if c.hero:
        xs += [(-w * 0.15, hz * puff), (w * 0.15, hz * puff)]
    xs += [(w / 2 - fin - t, hz), (w / 2 - fin - t * 0.5, hz * 0.72), (w / 2 - fin, 0.0007), (w / 2, 0.0006)]
    ob = _loft(c, [(x, d / 2 * (0.97 if b < hz * 0.5 else 1.0), b, hz) for x, b in xs], n=n, e=0.55, name="flowwrap")
    if c.hero and zig:       # pinked fin edges
        me = ob.data
        for v in me.vertices:
            if abs(abs(v.co.x) - w / 2) < 1e-5:
                k = int(round((v.co.y + d / 2) / (d / 6)))
                v.co.x -= math.copysign(0.0016 if k % 2 else 0.0, v.co.x)
    c.proj(ob, front, back, col, axis="z", thr=-0.55)      # artwork wraps over the puffed sides too
    return ob


# ------------------------------------------------------------------------------------------------ classic shapes

def _bottle(profile, band, cap_z, hero=None, fill=None, extra=None):
    """Lathed bottle. hero = detailed profile for single-product renders, fill = (z0, z1) of the empty head space
    of a clear bottle, extra(ctx, opts) adds modelled details (crown cap ...) to the detailed version."""
    def build(c, liquid=(0.1, 0.05, 0.02), cap=(0.8, 0.1, 0.1), glass=None, squash=1.0, **kw):
        prof = hero if (c.hero and hero) else profile
        top = prof[-1][1]
        bands = [(band[0], band[1], c.r)]
        if fill and not glass:
            bands.append((fill[0], fill[1], light(liquid, 0.55)))
        bands.append((cap_z, top + 1, cap))
        c.lathe(prof, glass if glass else liquid, bands, scale=(1, squash, 1))
        if c.hero and extra:
            extra(c, dict(liquid=liquid, cap=cap, glass=glass))
    return _wrapfn(build)


def _can(r, h, neck=0.8):
    def build(c, **kw):
        rn = r * neck
        if c.hero:
            prof = [(0, 0.006), (r * 0.55, 0.005), (r * 0.68, 0.0015), (r * 0.74, 0.0), (r * 0.80, 0.0015), (r * 0.9, 0.006), (r, 0.016),
                    (r, h - 0.018), (rn + 0.0015, h - 0.006), (rn + 0.002, h - 0.003), (rn + 0.002, h - 0.0008), (rn + 0.001, h),
                    (rn - 0.0008, h), (rn - 0.0015, h - 0.001), (rn - 0.002, h - 0.0045), (rn - 0.006, h - 0.0045), (0, h - 0.004)]
            c.lathe(prof, "alu", [(0.016, h - 0.018, c.r)])
            z = h - 0.004
            c.cyl(rn * 0.36, 0.0006, (0, -rn * 0.42, z), "alu_dark", seg=16, bevel=0)          # scored opening
            ob = T.extrude(T.rounded_rect(0.015, 0.025, 0.0065, 4), 0.0011, (0, rn * 0.12, z + 0.0012), c.m, bevel=0, rot=(90, 0, 0),
                           part=c.part, name="tab", holes=None)
            c.paint(ob, "steel")
            c.cyl(0.0032, 0.0012, (0, -rn * 0.06, z + 0.0018), "alu", seg=10, bevel=0)           # rivet
            c.cyl(0.0042, 0.0004, (0, rn * 0.34, z + 0.0019), "alu_dark", seg=10, bevel=0)       # finger hole
        else:
            prof = [(0, 0.004), (r * 0.62, 0.004), (r * 0.74, 0.0), (r * 0.86, 0.002), (r, 0.012), (r, h - 0.016), (rn + 0.002, h - 0.004),
                    (rn + 0.002, h), (rn - 0.001, h), (rn - 0.003, h - 0.004), (0, h - 0.004)]
            c.lathe(prof, "alu", [(0.012, h - 0.016, c.r)])
    return _wrapfn(build)


def _tin(r, h):
    """Food tin with a paper label and ribbed steel ends."""
    def build(c, **kw):
        if c.hero:
            prof = [(0, 0.0025), (r * 0.35, 0.0025), (r * 0.40, 0.0015), (r * 0.62, 0.0015), (r * 0.67, 0.0025), (r * 0.88, 0.0025),
                    (r * 0.92, 0.0), (r + 0.0016, 0.0), (r + 0.0016, 0.0035), (r, 0.0048), (r, h - 0.0048), (r + 0.0016, h - 0.0035),
                    (r + 0.0016, h), (r * 0.94, h), (r * 0.92, h - 0.003), (r * 0.70, h - 0.003), (r * 0.66, h - 0.0018), (r * 0.42, h - 0.0018),
                    (r * 0.38, h - 0.003), (0, h - 0.003)]
        else:
            prof = [(0, 0.002), (r * 0.9, 0.002), (r * 0.93, 0.0), (r + 0.0015, 0.0), (r + 0.0015, 0.004), (r, 0.005), (r, h - 0.005),
                    (r + 0.0015, h - 0.004), (r + 0.0015, h), (r * 0.93, h), (r * 0.9, h - 0.003), (0, h - 0.003)]
        c.lathe(prof, "steel", [(0.0048, h - 0.0048, c.r)])
        if c.hero and kw.get("ringpull"):
            _ring_pull(c, r, h - 0.003)
    return _wrapfn(build)


def _ring_pull(c, r, z):
    """Easy-open ring on a tin lid."""
    c.paint(T.torus(r * 0.30, 0.0011, (0, -r * 0.42, z + 0.0016), c.m, seg=14, rseg=5, part=c.part), "alu")
    c.box((r * 0.2, r * 0.34, 0.001), (0, -r * 0.02, z + 0.0012), "alu", bevel=0)
    c.cyl(0.003, 0.0014, (0, r * 0.12, z + 0.0012), "alu", seg=8, bevel=0)


def _jar(r, h):
    def build(c, content=(0.4, 0.1, 0.05), lidc=(0.75, 0.6, 0.2), **kw):
        if c.hero:
            prof = [(0, 0.004), (r * 0.5, 0.003), (r * 0.8, 0.0), (r * 0.94, 0.002), (r, 0.010), (r, h * 0.15), (r * 1.0, h * 0.67),
                    (r, h * 0.70), (r * 0.97, h * 0.75), (r * 0.89, h * 0.80), (r * 0.84, h * 0.83), (r * 0.84, h * 0.85), (r * 0.87, h * 0.86),
                    (0, h * 0.86)]
            c.lathe(prof, content, [(h * 0.16, h * 0.66, c.r)])
            _fluted(c, r * 0.915, h * 0.855, h, lidc, n=18, amp=0.035, rtop=0.93)
            c.cyl(r * 0.30, 0.0008, (0, 0, h + 0.0003), lidc, seg=14, bevel=0)                    # safety button
            for k in range(6):                                                                    # lid lugs
                a = math.radians(k * 60 + 30)
                c.box((0.010, 0.0022, 0.0030), (r * 0.915 * math.sin(a), -r * 0.915 * math.cos(a), h * 0.855 + 0.0012), lidc, bevel=0.0006,
                      rot=(0, 0, math.degrees(a)))
        else:
            prof = [(0, 0), (r * 0.9, 0), (r, 0.008), (r, h * 0.72), (r * 0.86, h * 0.80), (r * 0.82, h * 0.86),
                    (r * 0.9, h * 0.86), (r * 0.9, h), (0, h)]
            c.lathe(prof, content, [(h * 0.16, h * 0.66, c.r), (h * 0.86, h + 1, lidc)])
    return _wrapfn(build)


def _cup(r0, r1, h, step=0.0):
    """Sealed cup (instant noodles, yoghurt): wrap label, rolled rim, foil lid with a pull tab."""
    def build(c, foil=(0.8, 0.8, 0.82), **kw):
        if c.hero:
            rs = r0 + (r1 - r0) * 0.80
            prof = [(0, 0.004), (r0 * 0.78, 0.004), (r0 * 0.84, 0.0), (r0, 0.0), (rs, h * 0.80)]
            if step:
                prof += [(rs + step, h * 0.815)]
            prof += [(r1, h - 0.006), (r1 + 0.0028, h - 0.0052), (r1 + 0.0045, h - 0.0034), (r1 + 0.0045, h - 0.0014), (r1 + 0.0032, h - 0.0002),
                     (r1 - 0.002, h - 0.0002), (r1 - 0.004, h - 0.0012), (0, h - 0.0008)]
            c.lathe(prof, foil, [(0.0, h - 0.006, c.r)])
            a = math.radians(35)
            c.box((0.013, 0.012, 0.0005), ((r1 + 0.008) * math.sin(a), -(r1 + 0.008) * math.cos(a), h - 0.0006), foil, bevel=0,
                  rot=(-12, 0, math.degrees(a)))
        else:
            prof = [(0, 0.003), (r0 * 0.8, 0.003), (r0 * 0.85, 0), (r0, 0), (r1, h - 0.004), (r1 + 0.004, h - 0.003), (r1 + 0.004, h), (0, h + 0.001)]
            c.lathe(prof, foil, [(0.0, h - 0.004, c.r)])
    return _wrapfn(build)


def _box(w, d, h):
    def fn(lid, at, rot, seg, part, side=0.25, **kw):
        m, _ = LP.use(lid)
        f, b, s = parts_of(lid, side)
        e = LP.sub(s, 0.02, 0.02, 0.1, 0.06)
        return T.mapped_box((w, d, h), (at[0], at[1], at[2] + h / 2), m, dict(front=f, back=b, left=s, right=s, top=e, bottom=e),
                            bevel=min(0.0015, d * 0.2), rot=rot, part=part, name="box")
    return fn


def _carton_box(w, d, h, flaps="top"):
    """Printed cardboard box with visible closing flaps (cereal, tea, biscuits) or a hinged flip-top (cigarettes)."""
    plain = _box(w, d, h)

    def build(c, side=0.25, **kw):
        plain(c.lid, (0, 0, 0), (0, 0, 0), c.seg, c.part, side=side)
        if not c.hero:
            return
        f, b, s = parts_of(c.lid, side)
        col = LP.sub(s, 0.03, 0.03, 0.09, 0.07)
        if flaps == "top":           # tuck flap: a slightly proud top panel and the thumb notch of the flap
            ob = T.box((w - 0.004, d - 0.0015, 0.0008), (0, 0.0008, h + 0.0002), c.m, bevel=0, part=c.part, name="p")
            _uvmap(ob, lambda n, fa: (col, lambda co: (0.5, 0.5)), c.sw("white"))
            c.box((min(0.03, w * 0.3), 0.0012, 0.0035), (0, -d / 2 + 0.0002, h - 0.0018), "card", bevel=0)
            c.box((w * 0.5, 0.0005, 0.0012), (0, -d / 2 - 0.0001, h - 0.0006), "card", bevel=0)      # flap edge
        else:                        # flip-top: lid seam around the pack, hinge at the back
            zl = h * 0.72
            c.box((w + 0.0006, 0.0005, 0.0008), (0, -d / 2 - 0.0001, zl), "dgrey", bevel=0)
            for sx in (-1, 1):
                c.box((0.0005, d * 1.05, 0.0008), (sx * (w / 2 + 0.0001), 0, zl + d * 0.25), "dgrey", bevel=0, rot=(sx * 0 + 27, 0, 0))
            c.box((w - 0.002, d - 0.002, 0.0006), (0, 0, h + 0.0001), "foil", bevel=0)
    return _wrapfn(build)


def _lying_box(w, d, h):
    """Flat box whose artwork faces up (chocolate bars, lying on a counter display) - built upright, laid down."""
    up = _box(w, h, d)

    def fn(lid, at, rot, seg, part, **kw):
        ob = up(lid, (0, 0, 0), (0, 0, 0), seg, part, **kw)
        T.move(ob, by=(0, 0, -d / 2))
        T.move(ob, rot=(-90, 0, 0))
        T.move(ob, by=(0, 0, h / 2))
        ob.data.transform(T.xf(at, rot))
        return ob
    return fn


def _choc_bar(w, d, h, stand=False):
    """Chocolate tablet: printed paper sleeve around a gold foil wrap whose folded ends show."""
    def build(c, side=0.15, foil="foilgold", **kw):
        f, b, s = parts_of(c.lid, side)
        sl = w * 0.86
        ob = T.box((sl, d, h), (0, 0, h / 2), c.m, bevel=0.0008 if c.hero else 0, seg=1, part=c.part, name="sleeve")
        c.proj(ob, f, b, "white", axis="z", thr=0.5, ext=((-w / 2, -d / 2, 0), (w / 2, d / 2, h)))
        inner = T.box((w, d - 0.003, h * 0.78), (0, 0, h / 2), c.m, bevel=0.0012 if c.hero else 0, seg=1, part=c.part, name="foil")
        c.paint(inner, foil)
        if c.hero:
            for sx in (-1, 1):       # folded foil ends and the squares of the tablet under the foil
                c.box((0.0006, d * 0.55, h * 0.80), (sx * (w / 2 + 0.0002), 0, h / 2), foil, bevel=0)
                for k in range(3):
                    c.box((0.0012, d * 0.26, 0.0006), (sx * (w / 2 - (w - sl) / 4), (k - 1) * d * 0.31, h * 0.89 + 0.0002), foil, bevel=0)
            c.box((sl * 0.5, 0.0006, h * 0.5), (0, d / 2 + 0.0001, h / 2), "white", bevel=0)      # glued sleeve seam (back edge)

    def fn_stand(c, **kw):
        mk = T.mark()
        build(c, **kw)
        obs = T.since(mk)
        T.move(obs, by=(0, 0, -h / 2))
        T.move(obs, rot=(90, 0, 0))
        T.move(obs, rot=(0, 90, 0))
        T.move(obs, by=(0, 0, w / 2))
    return _wrapfn(fn_stand if stand else build)


def _bag(w, h, d, crimp=0.035, stand=True, puff=1.0):
    """Pillow bag: inflated middle, flat crimped seams with a pinked (zig-zag) edge at top and bottom, pleats that
    run out of the seams, pinched sides."""
    def build(c, side=0.25, **kw):
        fr, bk, _s = parts_of(c.lid, side)
        hero = c.hero
        nx = 16 if hero else 6
        cz = crimp / h * 2
        body = list(np.linspace(-(1 - cz), 1 - cz, 15 if hero else 7))
        if hero:
            vs = [-1.0, -(1 - cz * 0.5)] + body + [1 - cz * 0.5, 1.0]
        else:
            vs = [-1.0] + body + [1.0]
        ny = len(vs) - 1
        rng = np.random.default_rng(sum(ord(ch) for ch in c.lid))
        bump = rng.normal(0, 1, (ny + 1, nx + 1))
        ph = rng.uniform(0, 6.28)
        bm = bmesh.new()
        uv = T._uv(bm)
        for sgn, rect in ((-1, fr), (1, bk)):
            grid = []
            for j, b in enumerate(vs):
                row = []
                for i in range(nx + 1):
                    a = 2 * i / nx - 1
                    z = (b + 1) / 2 * h
                    if abs(b) > 1 - cz + 1e-6:      # crimped seam
                        rib = hero and abs(b) < 1 - 1e-6
                        t = 0.0024 if rib else 0.0010
                        fz = 0.0
                        if hero and abs(b) > 1 - 1e-6 and i % 2:
                            z -= math.copysign(0.0022, b)       # pinked edge
                    else:
                        bb = b / (1 - cz)
                        fx = max(0.0, 1 - abs(a) ** 2.2) ** 0.5
                        fz = max(0.0, 1 - abs(bb) ** 2.6) ** 0.45
                        t = d / 2 * puff * fx * fz
                        pleat = math.sin(a * 8.5 + ph + sgn) * abs(bb) ** 3 * fx * (1 - abs(bb) ** 8)
                        t += d * (0.07 * pleat + 0.03 * bump[j, i] * fx * fz)
                        t = max(t, 0.0010)
                    x = a * w / 2 * (1 - 0.06 * fz * (1 - a * a))      # the bag gets narrower where it is full
                    row.append(bm.verts.new((x, sgn * t, z)))
                grid.append(row)
            for j in range(ny):
                for i in range(nx):
                    q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                    f = bm.faces.new(q if sgn < 0 else tuple(reversed(q)))
                    for l in f.loops:
                        s_ = l.vert.co.x / w + 0.5
                        if sgn > 0:
                            s_ = 1 - s_
                        t_ = l.vert.co.z / h
                        l[uv].uv = (rect[0] + (rect[2] - rect[0]) * min(1, max(0, s_)), rect[1] + (rect[3] - rect[1]) * min(1, max(0, t_)))
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0026)
        if not stand:
            bm.transform(T.xf((0, 0, d / 2), (-90, 0, 0)) @ T.xf((0, 0, -h / 2)))
        T._emit("bag", bm, c.m, (0, 0, 0), (0, 0, 0), c.part, lock=True)
    return _wrapfn(build)


def _carton(w, d, h, gable=True):
    """Drinks carton: printed box, gable top with folded-in gussets, sealed fin and a screw cap (or a flat brick
    with a foil straw hole and a straw glued to the back)."""
    def build(c, side=0.25, cap=(0.9, 0.9, 0.9), **kw):
        m = c.m
        f, b, s = parts_of(c.lid, side)
        e = LP.sub(s, 0.02, 0.02, 0.1, 0.06)
        hb = h - (d * 0.42 if gable else 0)
        T.mapped_box((w, d, hb), (0, 0, hb / 2), m, dict(front=LP.sub(f, 0, 0, 1, hb / h), back=LP.sub(b, 0, 0, 1, hb / h),
                     left=LP.sub(s, 0, 0, 1, hb / h), right=LP.sub(s, 0, 0, 1, hb / h), top=e, bottom=e), bevel=0.0012, part=c.part, name="carton")
        if gable:
            bm = bmesh.new()
            uv = T._uv(bm)
            g = h - hb
            z0 = hb - 0.0005
            gr = g * 0.70
            ind = d * 0.30 if c.hero else 0.0          # how far the side gussets fold in
            ft = 0.0009
            v = [bm.verts.new(co) for co in ((-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0),
                                             (-w / 2, 0, gr), (w / 2, 0, gr), (-w / 2, -ft, g), (w / 2, -ft, g),
                                             (-w / 2, ft, g), (w / 2, ft, g), (-w / 2 + ind, 0, gr * 0.42), (w / 2 - ind, 0, gr * 0.42))]

            def face(idx, rect, uvs):
                fa = bm.faces.new([v[i] for i in idx])
                for l, cc in zip(fa.loops, uvs):
                    l[uv].uv = (rect[0] + (rect[2] - rect[0]) * cc[0], rect[1] + (rect[3] - rect[1]) * cc[1])
            top0 = hb / h
            face((0, 1, 5, 4), f, ((0, top0), (1, top0), (1, 1), (0, 1)))
            face((2, 3, 4, 5), b, ((0, top0), (1, top0), (1, 1), (0, 1)))
            if c.hero:
                face((3, 0, 10), s, ((0, top0), (1, top0), (0.5, 0.97)))
                face((0, 4, 10), s, ((1, top0), (0.5, 1), (0.5, 0.97)))
                face((4, 3, 10), s, ((0.5, 1), (0, top0), (0.5, 0.97)))
                face((1, 2, 11), s, ((0, top0), (1, top0), (0.5, 0.97)))
                face((2, 5, 11), s, ((1, top0), (0.5, 1), (0.5, 0.97)))
                face((5, 1, 11), s, ((0.5, 1), (0, top0), (0.5, 0.97)))
            else:
                face((3, 0, 4), s, ((0, top0), (1, top0), (0.5, 1)))
                face((1, 2, 5), s, ((0, top0), (1, top0), (0.5, 1)))
            face((4, 5, 7, 6), s, ((0, 0.9), (1, 0.9), (1, 1), (0, 1)))
            face((5, 4, 8, 9), s, ((0, 0.9), (1, 0.9), (1, 1), (0, 1)))
            face((6, 7, 9, 8), s, ((0, 0.9), (1, 0.9), (1, 0.92), (0, 0.92)))
            face((4, 6, 8), s, ((0, 0.9), (0, 1), (0.02, 1)))
            face((5, 9, 7), s, ((0, 0.9), (0, 1), (0.02, 1)))
            T._emit("gable", bm, m, (0, 0, z0), (0, 0, 0), c.part, lock=True)
            if c.hero:
                cprof = [(0, 0), (0.0165, 0), (0.0165, 0.0018), (0.0142, 0.0022), (0.0142, 0.0045), (0.0148, 0.0048), (0.0148, 0.0122),
                         (0.0135, 0.0132), (0, 0.0132)]
            else:
                cprof = [(0, 0), (0.014, 0), (0.014, 0.011), (0, 0.011)]
            sl = math.degrees(math.atan2(gr, d / 2))
            c.lathe(cprof, cap, at=(0, -d * 0.26, z0 + gr * 0.44), rot=(sl, 0, 0), seg=max(8, c.seg))
        elif c.hero:
            c.cyl(0.0045, 0.0004, (w * 0.28, -d * 0.2, h + 0.0001), "foil", seg=12, bevel=0)          # straw hole
            c.box((0.008, 0.0035, 0.088), (w * 0.05, d / 2 + 0.0016, h * 0.5), "film", bevel=0.001, rot=(0, 24, 0))   # straw in its wrapper
            c.box((0.0042, 0.003, 0.080), (w * 0.05, d / 2 + 0.0022, h * 0.5), "white", bevel=0.001, rot=(0, 24, 0))
            for sx in (-1, 1):       # folded and glued ears of the brick
                c.box((0.0008, d * 0.62, 0.012), (sx * (w / 2 + 0.0003), 0, h - 0.008), "white", bevel=0)
    return _wrapfn(build)


def _wedge(w, d, h):
    """Sandwich wedge pack lying on its long side: bevelled triangular carton with a printed brand strip and a film
    window in the sloping front that shows the cut faces of the two sandwich halves."""
    def build(c, side=0.25, fill=("salad", "ham"), fill2=("cheese", "ham"), **kw):
        f, b, s = parts_of(c.lid, side)
        L = math.hypot(d, h)
        ca, sa = d / L, h / L
        ob = T.extrude([(-d / 2, 0), (d / 2, 0), (d / 2, h)], w, (0, 0, 0), c.m, bevel=0.0018 if c.hero else 0, seg=1, rot=(0, 0, 90),
                       part=c.part, name="wedge")

        def fn(n, fa):
            if n.y < -0.3 and n.z > 0.3:
                return f, lambda co: (co.x / w + 0.5, ((co.y + d / 2) * ca + co.z * sa) / L)
            if n.y > 0.7:
                return b, lambda co: (0.5 - co.x / w, co.z / h)
            if abs(n.x) > 0.7:
                return s, lambda co: (co.y / d + 0.5, co.z / h)
            return None
        _uvmap(ob, fn, c.sw("paper"))
        th = -(90 - math.degrees(math.atan2(h, d)))

        def slab(x, v0, v1, ww, col, off=0.0012, bev=0.0008):
            v = (v0 + v1) / 2 * L
            c.box((ww, 0.0024, (v1 - v0) * L), (x, -d / 2 + v * ca - off * sa, v * sa + off * ca), col, bevel=bev, rot=(th, 0, 0))
        ww = w * 0.90
        slab(0, 0.055, 0.605, ww + 0.004, "film", 0.0002, 0.001)            # film window
        layers = [("crust", 0.008), ("crumb", 0.085), (fill[0], 0.03), (fill[1], 0.045), ("crumb", 0.085), ("crust", 0.008),
                  ("black", 0.014),
                  ("crust", 0.008), ("crumb", 0.085), (fill2[0], 0.03), (fill2[1], 0.045), ("crumb", 0.085), ("crust", 0.008)]
        v = 0.07
        for col, t in layers:
            if col != "black" and (c.hero or t > 0.01):
                slab(0, v, v + t, ww, col, 0.0016 if col in ("crumb", "crust") else 0.0022)
            v += t
        if c.hero:
            slab(0, 0.615, 0.632, 0.03, "paper", 0.0006)                        # tear strip tab
            for sx in (-1, 1):                                                  # crust at the ends of the cut faces
                slab(sx * (ww / 2 - 0.001), 0.07, 0.325, 0.004, "crust", 0.0018)
                slab(sx * (ww / 2 - 0.001), 0.34, 0.60, 0.004, "crust", 0.0018)
    return _wrapfn(build)


# PET and glass bottle profiles: (radius, z)
def _pet(r, h, neck=0.0135, capr=0.0155, caph=0.016, hero=False):
    sh = h - caph - 0.012        # shoulder top
    if not hero:
        return [(0, 0.004), (r * 0.5, 0.004), (r * 0.72, 0.0), (r * 0.94, 0.004), (r, 0.016), (r, h * 0.24), (r * 0.93, h * 0.27), (r, h * 0.30),
                (r, h * 0.62), (r * 0.96, h * 0.66), (r * 0.80, h * 0.76), (r * 0.52, h * 0.85), (neck, sh), (neck, h - caph - 0.003),
                (neck + 0.003, h - caph - 0.002), (neck + 0.003, h - caph), (capr, h - caph), (capr, h - 0.002), (capr - 0.002, h), (0, h)]
    c0 = h - caph
    return [(0, 0.007), (r * 0.30, 0.006), (r * 0.52, 0.002), (r * 0.72, 0.0), (r * 0.90, 0.003), (r, 0.014), (r, h * 0.085),
            (r * 0.955, h * 0.10), (r, h * 0.115), (r, h * 0.165), (r * 0.955, h * 0.18), (r, h * 0.195), (r, h * 0.245),
            (r * 0.93, h * 0.268), (r * 0.975, h * 0.30), (r * 0.975, h * 0.615), (r, h * 0.632), (r * 0.99, h * 0.652),
            (r * 0.935, h * 0.672), (r * 0.955, h * 0.695), (r * 0.865, h * 0.727), (r * 0.875, h * 0.748), (r * 0.72, h * 0.795),
            (r * 0.52, h * 0.85), (neck + 0.0012, sh - 0.004), (neck, sh), (neck, c0 - 0.0068), (neck + 0.0038, c0 - 0.0062),
            (neck + 0.0038, c0 - 0.0048), (neck, c0 - 0.0042), (neck, c0 - 0.0012), (capr - 0.0003, c0 - 0.0012), (capr - 0.0003, c0 + 0.0026),
            (capr - 0.0012, c0 + 0.0030), (capr - 0.0012, c0 + 0.0036), (capr, c0 + 0.0040), (capr, h - 0.0022), (capr - 0.0022, h), (0, h)]


def _glass(r, h, neck, nh, capr=None, caph=0.008, hero=False):
    """Glass bottle: body, shoulder, long neck, crown cap / screw cap / capsule."""
    capr = capr or neck + 0.0025
    bh = h - nh
    if not hero:
        return [(0, 0.005), (r * 0.6, 0.005), (r * 0.8, 0.0), (r * 0.96, 0.003), (r, 0.014), (r, bh * 0.80), (r * 0.93, bh * 0.90), (r * 0.72, bh * 0.99),
                (neck * 1.5, bh + nh * 0.22), (neck * 1.08, bh + nh * 0.5), (neck, h - caph - 0.006), (neck + 0.002, h - caph - 0.004),
                (neck + 0.002, h - caph), (capr, h - caph), (capr, h - 0.002), (capr - 0.002, h), (0, h)]
    p = [(0, 0.009), (r * 0.40, 0.007), (r * 0.68, 0.002), (r * 0.84, 0.0), (r * 0.96, 0.003), (r, 0.012), (r, bh * 0.80)]
    z0, z1 = bh * 0.80, bh + nh * 0.34
    for k in range(1, 8):
        t = k / 7
        p.append((neck * 1.22 + (r - neck * 1.22) * (0.5 + 0.5 * math.cos(math.pi * t)), z0 + (z1 - z0) * t))
    p += [(neck * 1.06, bh + nh * 0.62), (neck, h - caph - 0.009), (neck + 0.0022, h - caph - 0.0075), (neck + 0.0022, h - caph - 0.0035),
          (neck + 0.0008, h - caph - 0.0015), (neck + 0.0008, h - caph), (capr, h - caph), (capr, h - 0.002), (capr - 0.002, h), (0, h)]
    return p


def _crown(r, h, caph=0.008):
    def extra(c, o):
        _fluted(c, r * 1.04, h - caph - 0.0006, h + 0.0006, o["cap"], n=21, amp=0.075, rtop=0.80)
    return extra


def _capsule(neck, h, caph):
    """Wine capsule: the foil's pressed rings and the flat top disc."""
    def extra(c, o):
        rr = neck + 0.0026
        for z in (h - caph + 0.004, h - 0.012, h - 0.0145):
            c.paint(T.torus(rr, 0.0005, (0, 0, z), c.m, seg=20, rseg=4, part=c.part), o["cap"])
        c.cyl(rr * 0.72, 0.0006, (0, 0, h + 0.0001), o["cap"], seg=16, bevel=0)
    return extra


def _screwcap(capr, h, caph):
    """Knurled metal screw cap with a tamper ring."""
    def extra(c, o):
        _fluted(c, capr + 0.0006, h - caph * 0.72, h + 0.0004, o["cap"], n=30, amp=0.022, rtop=0.9)
    return extra


def _petcap(capr, h, caph=0.016):
    def extra(c, o):
        _fluted(c, capr + 0.0004, h - caph + 0.0045, h - 0.0018, o["cap"], n=36, amp=0.02, rtop=0.99)
    return extra


def _pet_shape(r, h, **k):
    return _bottle(_pet(r, h, **k), (h * 0.31, h * 0.61), h - 0.016, hero=_pet(r, h, hero=True, **k), fill=(h * 0.775, h - 0.0165),
                   extra=_petcap(0.0155, h))


SHAPES = {
    # id: (builder, (w, d, h))
    "pet05": (_pet_shape(0.0325, 0.215), (0.065, 0.065, 0.215)),
    "pet15": (_pet_shape(0.046, 0.335), (0.092, 0.092, 0.335)),
    "pet033": (_pet_shape(0.029, 0.17), (0.058, 0.058, 0.17)),
    "beer033": (_bottle(_glass(0.030, 0.235, 0.0125, 0.085), (0.03, 0.115), 0.235 - 0.008, hero=_glass(0.030, 0.235, 0.0125, 0.085, hero=True),
                        extra=_crown(0.015, 0.235)), (0.06, 0.06, 0.235)),
    "wine075": (_bottle(_glass(0.0375, 0.305, 0.0135, 0.105, caph=0.03), (0.04, 0.15), 0.305 - 0.03,
                        hero=_glass(0.0375, 0.305, 0.0135, 0.105, capr=0.0157, caph=0.052, hero=True), extra=_capsule(0.0135, 0.305, 0.052)),
                (0.075, 0.075, 0.305)),
    "spirit07": (_bottle(_glass(0.041, 0.27, 0.015, 0.07, caph=0.022), (0.035, 0.155), 0.27 - 0.022,
                         hero=_glass(0.041, 0.27, 0.015, 0.07, caph=0.022, hero=True), extra=_screwcap(0.0175, 0.27, 0.022)), (0.082, 0.082, 0.27)),
    "smoothie": (_bottle([(0, 0.003), (0.02, 0.003), (0.026, 0), (0.028, 0.006), (0.028, 0.105), (0.024, 0.118), (0.016, 0.126), (0.016, 0.13),
                          (0.019, 0.13), (0.019, 0.146), (0.017, 0.148), (0, 0.148)], (0.02, 0.1), 0.13,
                         hero=[(0, 0.005), (0.012, 0.004), (0.020, 0.001), (0.0245, 0.0), (0.0272, 0.002), (0.028, 0.007), (0.028, 0.017),
                               (0.0272, 0.019), (0.0272, 0.101), (0.028, 0.103), (0.028, 0.107), (0.0265, 0.113), (0.0225, 0.120),
                               (0.0175, 0.1245), (0.016, 0.126), (0.016, 0.1285), (0.0178, 0.1288), (0.0178, 0.1298), (0.0192, 0.130),
                               (0.0192, 0.133), (0.0186, 0.1334), (0.0192, 0.1338), (0.0192, 0.146), (0.0175, 0.148), (0, 0.148)],
                         extra=lambda c, o: _fluted(c, 0.0196, 0.1345, 0.1465, o["cap"], n=30, amp=0.018, rtop=0.99)), (0.056, 0.056, 0.148)),
    "can330": (_can(0.033, 0.115), (0.066, 0.066, 0.115)),
    "can250": (_can(0.0265, 0.134, 0.86), (0.053, 0.053, 0.134)),
    "can500": (_can(0.033, 0.168), (0.066, 0.066, 0.168)),
    "tin400": (_tin(0.0375, 0.11), (0.075, 0.075, 0.11)),
    "tin200": (_tin(0.0425, 0.042), (0.085, 0.085, 0.042)),
    "jar": (_jar(0.036, 0.115), (0.072, 0.072, 0.115)),
    "jar_tall": (_jar(0.031, 0.15), (0.062, 0.062, 0.15)),
    "noodle_cup": (_cup(0.034, 0.047, 0.108, step=0.0022), (0.102, 0.102, 0.108)),
    "yoghurt": (_cup(0.026, 0.033, 0.075), (0.074, 0.074, 0.075)),
    "bag_chips": (_bag(0.19, 0.27, 0.075), (0.19, 0.075, 0.27)),
    "bag_small": (_bag(0.13, 0.18, 0.05, 0.025), (0.13, 0.05, 0.18)),
    "bag_sweets": (_bag(0.12, 0.19, 0.035, 0.03), (0.12, 0.035, 0.19)),
    "bag_coffee": (_bag(0.11, 0.24, 0.07, 0.04), (0.11, 0.07, 0.24)),
    "bag_flat": (_bag(0.16, 0.11, 0.03, 0.018, stand=False), (0.16, 0.11, 0.03)),
    "box_cereal": (_carton_box(0.19, 0.065, 0.28), (0.19, 0.065, 0.28)),
    "box_tea": (_carton_box(0.13, 0.065, 0.075), (0.13, 0.065, 0.075)),
    "box_biscuit": (_carton_box(0.16, 0.05, 0.065), (0.16, 0.05, 0.065)),
    "box_small": (_carton_box(0.075, 0.03, 0.11), (0.075, 0.03, 0.11)),
    "box_pack": (_carton_box(0.056, 0.023, 0.088, flaps="flip"), (0.056, 0.023, 0.088)),
    "box_pizza": (_carton_box(0.27, 0.035, 0.27), (0.27, 0.035, 0.27)),
    "bar": (_choc_bar(0.155, 0.075, 0.011), (0.155, 0.075, 0.011)),
    "bar_small": (_wrapfn(lambda c, side=0.45, **kw: _flowwrap(c, 0.11, 0.035, 0.016, *parts_of(c.lid, side)[:2])), (0.11, 0.035, 0.016)),
    "bar_stand": (_choc_bar(0.155, 0.075, 0.011, stand=True), (0.075, 0.011, 0.155)),
    "carton1l": (_carton(0.071, 0.071, 0.235), (0.071, 0.071, 0.235)),
    "carton05": (_carton(0.058, 0.058, 0.175), (0.058, 0.058, 0.175)),
    "brick025": (_carton(0.063, 0.04, 0.105, gable=False), (0.063, 0.04, 0.105)),
    "wedge": (_wedge(0.165, 0.075, 0.075), (0.165, 0.075, 0.075)),
    "tin_pet": (_tin(0.0365, 0.054), (0.073, 0.073, 0.054)),       # 200 g pet-food tin with ring pull
}


def shape(sid, size, **defaults):
    """Registers build(ctx, **opts) as shape `sid` with the footprint size (w, d, h)."""
    def deco(build):
        SHAPES[sid] = (_wrapfn(build, **defaults), size)
        return build
    return deco


# ------------------------------------------------------------------------------------------------ car and kiosk shapes

def _cut(c, ob, cutter):
    cutter.data.materials.append(c.m)
    return T.cut(ob, cutter)


def _card(c, w, h, t=0.0012, z0=0.0, hole=True, y=0.0):
    """Backing card of a blister / hang pack, standing in the XZ plane, with a euro hang slot."""
    ob = T.box((w, t, h), (0, y, z0 + h / 2), c.m, bevel=0.0004 if c.hero else 0, seg=1, part=c.part, name="card")
    if hole and c.hero:
        _cut(c, ob, T.cutter_box((min(0.03, w * 0.36), 0.02, 0.006), (0, y, z0 + h - 0.011)))
        _cut(c, ob, T.cutter_cyl(0.0048, 0.02, (0, y, z0 + h - 0.0095), axis='y', seg=10))
    return ob


def _bubble(c, w, h, d, at, col="clear", t=0.0012):
    """Walls of a clear blister bubble (the contents stay visible)."""
    x, y, z = at
    for sx in (-1, 1):
        c.box((t, d, h), (x + sx * (w - t) / 2, y - d / 2, z), col, bevel=0)
    for sz in (-1, 1):
        c.box((w, d, t), (x, y - d / 2, z + sz * (h - t) / 2), col, bevel=0)
    if c.hero:       # welded flange on the card
        for sx in (-1, 1):
            c.box((0.004, 0.0005, h + 0.008), (x + sx * (w / 2 + 0.002), y - 0.0002, z), col, bevel=0)
        for sz in (-1, 1):
            c.box((w + 0.008, 0.0005, 0.004), (x, y - 0.0002, z + sz * (h / 2 + 0.002)), col, bevel=0)


def _stadium(c, w, d, z0, z1, front, back, col="film", n=None, thr=0.25):
    """Printed film band with rounded ends around a group of rolls / cans (outline in XY, from z0 to z1)."""
    n = n or (5 if c.hero else 2)
    ob = T.extrude(T.rounded_rect(w, d, min(w, d) / 2 - 0.0005, n), z1 - z0, (0, 0, 0), c.m, bevel=0.002 if c.hero else 0, seg=1,
                   part=c.part, name="band")
    T.move(ob, rot=(90, 0, 0))
    T.move(ob, by=(0, 0, (z0 + z1) / 2))
    c.proj(ob, front, back, col, thr=thr)
    return ob


@shape("oil1l", (0.115, 0.062, 0.235))
def _oil(c, side=0.25, body=(0.12, 0.12, 0.13), cap=(0.8, 0.1, 0.1), **kw):
    """Motor oil bottle 1 l: flat sided, grip hole, neck offset to the left."""
    f, b, s = parts_of(c.lid, side)
    D, H = 0.062, 0.213
    o = [(-0.0515, 0), (0.0515, 0), (0.0575, 0.008), (0.0575, 0.150), (0.050, 0.168), (0.012, 0.196), (-0.016, 0.203), (-0.020, H),
         (-0.050, H), (-0.054, 0.203), (-0.0575, 0.190), (-0.0575, 0.008)]
    ob = T.extrude(o, D, (0, 0, 0), c.m, bevel=0.007 if c.hero else 0, seg=2, part=c.part, name="oil")
    if c.hero:
        _cut(c, ob, T.extrude(T.rounded_rect(0.015, 0.064, 0.007, 3), 0.2, (0.036, 0, 0.112), None, bevel=0, rot=(0, -10, 0), name="cutter"))
    c.proj(ob, f, b, body, thr=0.6, ext=((-0.0575, -D / 2, 0.0), (0.024, D / 2, 0.20)))
    c.lathe([(0, 0), (0.0125, 0), (0.0125, 0.004), (0.0152, 0.005), (0.0152, 0.020), (0.0135, 0.022), (0, 0.022)], cap, at=(-0.035, 0, H))
    if c.hero:
        _fluted(c, 0.0156, H + 0.0055, H + 0.0222, cap, n=24, amp=0.03, rtop=0.9).data.transform(T.xf((-0.035, 0, 0)))
        c.box((0.0008, 0.007, 0.105), (0.0577, 0, 0.078), "film", bevel=0)          # level view stripe


@shape("jerry5l", (0.19, 0.125, 0.30))
def _jerry(c, side=0.25, body=(0.25, 0.55, 0.85), cap=(0.1, 0.1, 0.1), **kw):
    """Screen-wash canister 5 l with a moulded handle and a screw cap at the front corner."""
    f, b, s = parts_of(c.lid, side)
    Hb = 0.245
    ob = T.extrude(T.rounded_rect(0.19, Hb, 0.024, 4 if c.hero else 2), 0.125, (0, 0, Hb / 2), c.m, bevel=0.012 if c.hero else 0, seg=2,
                   part=c.part, name="jerry")
    c.proj(ob, f, b, body, thr=0.6)
    hb = 0.006 if c.hero else 0
    c.box((0.024, 0.032, 0.050), (-0.078, 0, Hb + 0.020), body, bevel=hb, bseg=2, cheap_bevel=False)
    c.box((0.112, 0.032, 0.024), (-0.034, 0, Hb + 0.043), body, bevel=0.008, bseg=2)
    c.box((0.024, 0.032, 0.040), (0.010, 0, Hb + 0.016), body, bevel=hb, bseg=2)
    c.cyl(0.021, 0.022, (0.062, 0, Hb + 0.008), body, seg=max(8, c.seg))
    c.lathe([(0, 0), (0.026, 0), (0.026, 0.003), (0.0245, 0.004), (0.0245, 0.026), (0.022, 0.029), (0, 0.029)], cap, at=(0.062, 0, Hb + 0.018),
            seg=max(8, c.seg))
    if c.hero:
        _fluted(c, 0.0252, Hb + 0.0225, Hb + 0.0472, cap, n=28, amp=0.03, rtop=0.9).data.transform(T.xf((0.062, 0, 0)))
        for sx in (-1, 1):       # stiffening grooves on the narrow sides
            for z in (0.07, 0.12, 0.17):
                c.box((0.0012, 0.085, 0.012), (sx * 0.0951, 0, z), dark(body, 0.8), bevel=0)


@shape("canister10l", (0.23, 0.19, 0.325))
def _canister(c, side=0.25, body=(0.90, 0.90, 0.92), cap=(0.10, 0.30, 0.68), **kw):
    """Exhaust-fluid canister 10 l: squat body, recessed top handle, big cap, clipped-on filler spout."""
    f, b, s = parts_of(c.lid, side)
    Hb = 0.275
    ob = T.extrude(T.rounded_rect(0.23, Hb, 0.03, 4 if c.hero else 2), 0.19, (0, 0, Hb / 2), c.m, bevel=0.016 if c.hero else 0, seg=2,
                   part=c.part, name="canister")
    c.proj(ob, f, b, body, thr=0.6)
    for sx in (-1, 1):
        c.box((0.026, 0.04, 0.045), (sx * 0.052 - 0.03, 0.03, Hb + 0.018), body, bevel=0.007, bseg=2)
    c.box((0.13, 0.04, 0.024), (-0.03, 0.03, Hb + 0.038), body, bevel=0.009, bseg=2)
    c.cyl(0.027, 0.02, (0.065, -0.045, Hb + 0.006), body, seg=max(8, c.seg))
    c.lathe([(0, 0), (0.033, 0), (0.033, 0.004), (0.031, 0.005), (0.031, 0.030), (0.028, 0.034), (0, 0.034)], cap, at=(0.065, -0.045, Hb + 0.014),
            seg=max(8, c.seg))
    if c.hero:
        _fluted(c, 0.0318, Hb + 0.0195, Hb + 0.0482, cap, n=30, amp=0.03, rtop=0.9).data.transform(T.xf((0.065, -0.045, 0)))
        c.tube([(-0.09, 0.098, 0.20), (-0.06, 0.102, 0.24), (0.0, 0.102, 0.25), (0.06, 0.102, 0.22), (0.085, 0.100, 0.14)], 0.009, "black", seg=8)
        c.cyl(0.013, 0.03, (0.087, 0.100, 0.125), cap, seg=12)
        for z in (0.09, 0.14, 0.19):
            for sx in (-1, 1):
                c.box((0.0012, 0.13, 0.014), (sx * 0.1151, 0, z), dark(body, 0.8), bevel=0)


@shape("spray_can", (0.066, 0.066, 0.215))
def _spray(c, cap=(0.1, 0.3, 0.68), **kw):
    """Aerosol can (de-icer): printed body, domed shoulder, valve cup and a spray cap with a nozzle."""
    r, hb = 0.033, 0.160
    prof = [(0, 0.006), (r * 0.6, 0.004), (r * 0.9, 0.0), (r, 0.003), (r, 0.006), (r - 0.0008, 0.008), (r - 0.0008, hb), (r, hb + 0.002),
            (r * 0.96, hb + 0.006), (r * 0.72, hb + 0.016), (0.0135, hb + 0.021), (0.0135, hb + 0.024), (0, hb + 0.024)]
    c.lathe(prof if c.hero else prof[2:4] + prof[5:7] + prof[8:], "alu", [(0.008, hb, c.r)])
    cp = [(0, hb + 0.004), (r - 0.0005, hb + 0.004), (r - 0.0005, hb + 0.012), (r * 0.80, hb + 0.022), (0.016, hb + 0.050), (0.0145, hb + 0.055), (0, hb + 0.055)]
    c.lathe(cp, cap)
    if c.hero:
        c.box((0.010, 0.014, 0.010), (0, -0.012, hb + 0.046), dark(cap, 0.8), bevel=0.002)      # nozzle recess
        c.cyl(0.0018, 0.004, (0, -0.0195, hb + 0.046), "white", seg=8, axis='y', bevel=0)
        c.box((0.014, 0.018, 0.002), (0, 0.0, hb + 0.0555), dark(cap, 0.8), bevel=0.0008)        # finger pad


@shape("hang_card", (0.078, 0.006, 0.125))
def _hang_card(c, side=0.06, **kw):
    """Hanging air freshener: scalloped scented card in a film sleeve with a printed header and an elastic loop."""
    f, b, s = parts_of(c.lid, side)
    w, h = 0.078, 0.125
    ext = ((-w / 2, -0.003, 0), (w / 2, 0.003, h))
    c.box((w, 0.0012, h - 0.028), (0, 0.0012, (h - 0.028) / 2), "film", bevel=0)
    n = 22 if c.hero else 10
    o = []
    for k in range(n):       # scalloped cone outline
        a = 2 * math.pi * k / n
        rr = 1 + (0.07 * math.cos(a * 11) if c.hero else 0)
        o.append((0.031 * rr * math.cos(a), 0.047 + 0.041 * rr * math.sin(a)))
    ob = T.extrude(o, 0.0022, (0, -0.0006, 0), c.m, bevel=0.0005 if c.hero else 0, seg=1, part=c.part, name="scent")
    hd = _card(c, w, 0.028, 0.0026, z0=h - 0.028)
    c.proj([ob, hd], f, b, "paper", ext=ext)
    if c.hero:
        c.tube([(0, -0.0012, 0.084), (-0.004, -0.0016, 0.096), (0, -0.002, 0.108), (0.004, -0.0016, 0.096), (0, -0.0012, 0.084)], 0.0005, "white",
               seg=4, smooth=3)
        c.cyl(0.0022, 0.0028, (0, -0.0006, 0.083), "paper", seg=8, axis='y', bevel=0)


def _lighter(c, at, col, hero, cheap_only_body=False):
    """Pocket gas lighter standing at `at`: oval tank, metal hood, spark wheel, red gas lever."""
    x, y, z = at
    ob = T.extrude(T.rounded_rect(0.0235, 0.012, 0.0055, 3 if hero else 1), 0.062, (0, 0, 0), c.m, bevel=0.0008 if hero else 0, seg=1,
                   part=c.part, name="lighter")
    T.move(ob, rot=(90, 0, 0))
    T.move(ob, by=(x, y, z + 0.031))
    c.box((0.0215, 0.0105, 0.0125), (x, y, z + 0.0675), "alu", bevel=0.0012)
    if hero:
        c.cyl(0.0036, 0.007, (x - 0.004, y, z + 0.0755), "dgrey", seg=10, axis='y', bevel=0)
        c.box((0.0095, 0.0085, 0.0045), (x + 0.0062, y, z + 0.0755), "red", bevel=0.001)
    return ob


@shape("lighter", (0.0235, 0.012, 0.079))
def _lighter_one(c, col=(0.8, 0.1, 0.1), side=0.06, **kw):
    f, b, s = parts_of(c.lid, side)
    ob = _lighter(c, (0, 0, 0), col, c.hero)
    c.proj(ob, f, b, col, thr=0.5)


@shape("lighter_tray", (0.215, 0.15, 0.125))
def _lighter_tray(c, side=0.06, cols=("red", "blue", "green", "yellow", "orange", "pink", "purple", "black"), **kw):
    """Counter display: stepped cardboard tray with a printed header and two rows of eight lighters."""
    f, b, s = parts_of(c.lid, side)
    w, d = 0.215, 0.15
    base = c.box((w, d, 0.030), (0, 0, 0.015), "card", bevel=0.0015)
    c.proj(T.box((w + 0.0006, 0.002, 0.034), (0, -d / 2 + 0.0008, 0.017), c.m, bevel=0, part=c.part, name="lip"), LP.sub(f, 0, 0, 1, 0.27), None, "card")
    c.box((w, d * 0.5, 0.028), (0, d * 0.25, 0.044), "card", bevel=0.0015)                 # rear step
    hd = T.box((w, 0.003, 0.125), (0, d / 2 - 0.0015, 0.0625), c.m, bevel=0.0006 if c.hero else 0, seg=1, part=c.part, name="header")
    c.proj(hd, LP.sub(f, 0, 0.27, 1, 1), b, "card", ext=((-w / 2, 0, 0.055), (w / 2, 0.1, 0.125)))
    for sx in (-1, 1):
        c.box((0.003, d, 0.045), (sx * (w / 2 - 0.0015), 0, 0.0225), "card", bevel=0)
    for row_, (y, z) in enumerate(((-0.035, 0.012), (0.035, 0.040))):
        for k in range(8):
            col = cols[(k + row_ * 3) % len(cols)]
            ob = _lighter(c, (-0.0875 + k * 0.025, y, z), col, c.hero)
            c.paint(ob, col)


@shape("blister_batt", (0.085, 0.019, 0.125))
def _blister_batt(c, side=0.06, body="black", **kw):
    """Blister card with four AA cells."""
    f, b, s = parts_of(c.lid, side)
    cd = _card(c, 0.085, 0.125, y=0.0088)
    c.proj(cd, f, b, "card")
    r, hh = 0.0071, 0.050
    for k in range(4):
        x = -0.0225 + k * 0.015
        c.lathe([(0, 0), (r * 0.8, 0), (r, 0.001), (r, hh * 0.93), (r * 0.9, hh * 0.95), (r * 0.36, hh * 0.95), (r * 0.36, hh), (0, hh)], body,
                [(hh * 0.60, hh * 0.945, "copper"), (hh * 0.945, hh + 1, "alu"), (-1, 0.0008, "alu")], at=(x, 0.0008, 0.022), seg=12 if c.hero else 6)
    _bubble(c, 0.066, 0.056, 0.0165, (0, 0.0082, 0.047))


@shape("blister_cable", (0.09, 0.022, 0.17))
def _blister_cable(c, side=0.06, cable="white", **kw):
    """Blister card with a coiled phone charging cable."""
    f, b, s = parts_of(c.lid, side)
    cd = _card(c, 0.09, 0.17, y=0.0104)
    c.proj(cd, f, b, "card")
    y0 = 0.0098
    for k, (R, yy) in enumerate(((0.027, -0.006), (0.0245, -0.0115), (0.0285, -0.0105))[:3 if c.hero else 1]):
        ob = T.torus(R, 0.0021 if c.hero else 0.004, (0, y0 + yy + 0.002, 0.068), c.m, seg=24 if c.hero else 10, rseg=6 if c.hero else 4,
                     rot=(90, 0, 0), part=c.part)
        c.paint(ob, cable)
    c.box((0.0125, 0.0075, 0.024), (-0.012, y0 - 0.0045, 0.069), cable, bevel=0.002)       # USB-A grip
    c.box((0.0118, 0.0044, 0.012), (-0.012, y0 - 0.0045, 0.087), "alu", bevel=0.0006)
    c.box((0.010, 0.006, 0.020), (0.012, y0 - 0.0045, 0.069), cable, bevel=0.002)          # USB-C grip
    c.box((0.0082, 0.0026, 0.0065), (0.012, y0 - 0.0045, 0.0825), "alu", bevel=0.001)
    if c.hero:
        c.box((0.012, 0.004, 0.006), (0, y0 - 0.011, 0.094), "dgrey", bevel=0.001)         # cable tie
    _bubble(c, 0.074, 0.074, 0.019, (0, y0, 0.068))


@shape("sticker_pack", (0.10, 0.006, 0.145))
def _sticker_pack(c, side=0.06, **kw):
    """Film sleeve with a printed card and a round toll / parking sticker."""
    f, b, s = parts_of(c.lid, side)
    w, h = 0.10, 0.145
    cd = _card(c, w, h, 0.0014, y=0.0018)
    ob = T.extrude([(0.034 * math.cos(math.radians(22.5 + 45 * k)), 0.058 + 0.034 * math.sin(math.radians(22.5 + 45 * k))) for k in range(8)],
                   0.0014, (0, 0.0004, 0), c.m, bevel=0, part=c.part, name="sticker")
    c.proj([cd, ob], f, b, "paper", ext=((-w / 2, -1, 0), (w / 2, 1, h)))
    c.box((w + 0.004, 0.0008, h - 0.022), (0, 0.003, (h - 0.022) / 2), "film", bevel=0)
    if c.hero:
        ring = T.torus(0.0345, 0.0006, (0, -0.0003, 0.058), c.m, seg=8, rseg=4, rot=(90, 22.5, 0), part=c.part)
        c.paint(ring, "white")


@shape("map_folded", (0.112, 0.014, 0.20))
def _map(c, side=0.06, **kw):
    """Folded road map: accordion folds, the cover leaf slightly open."""
    f, b, s = parts_of(c.lid, side)
    w, h, n = 0.112, 0.20, 6
    t = 0.0019
    ext = ((-w / 2, -1, 0), (w / 2, 1, h))
    for k in range(n):
        y = -0.0052 + k * (t + 0.0002)
        tilt = (1.6 if k == 0 else 0.5 * (k % 2)) if c.hero else 0
        ob = T.box((w - (0.0006 if k % 2 else 0), t, h - (0.0008 if k % 2 else 0)), (0, y - (0.0016 if (k == 0 and c.hero) else 0), h / 2), c.m,
                   bevel=0.0005 if c.hero else 0, seg=1, rot=(-tilt, 0, 0), part=c.part, name="leaf")
        if k == 0:
            c.proj(ob, f, None, "paper", ext=ext)
        elif k == n - 1:
            c.proj(ob, None, b, "paper", ext=ext)
        else:
            c.paint(ob, "paper")
        if not c.hero and k == 0:
            T.move(ob, by=(0, 0.0, 0))
    if c.hero:
        for k in range(3):       # folds seen at the spine
            c.box((0.0012, 0.0035, h - 0.004), (-w / 2 - 0.0002, -0.003 + k * 0.0042, h / 2), "paper", bevel=0.0005)


@shape("newspaper", (0.32, 0.235, 0.02))
def _newspaper(c, side=0.06, **kw):
    """Folded newspaper lying flat: fold towards the front, loose page edges at the back, title page up."""
    f, b, s = parts_of(c.lid, side)
    w, d, h = 0.32, 0.235, 0.019
    o = [(-d / 2 + 0.005, 0), (d / 2 - 0.002, 0), (d / 2, 0.002), (d / 2, 0.010), (d / 2 - 0.004, 0.0125), (0, 0.0165), (-d / 2 + 0.006, h),
         (-d / 2 + 0.0015, 0.0165), (-d / 2, 0.011), (-d / 2 + 0.0012, 0.004)]
    if not c.hero:
        o = [o[0], o[1], o[3], o[6], o[8]]
    ob = T.extrude(o, w, (0, 0, 0), c.m, bevel=0.001 if c.hero else 0, seg=1, rot=(0, 0, 90), part=c.part, name="paper")
    c.proj(ob, f, b, "newsprint", axis="z", thr=0.55)
    if c.hero:
        for k in range(4):       # page edges and supplements
            c.box((w - 0.004 - k * 0.002, 0.004, 0.0011), (0.001 * (k % 2), d / 2 + 0.0008 - k * 0.0006, 0.0025 + k * 0.0026), "newsprint", bevel=0)
        for sx in (-1, 1):
            for k in range(3):
                c.box((0.0012, d - 0.02, 0.0010), (sx * (w / 2 + 0.0003), 0.004, 0.004 + k * 0.0035), "newsprint", bevel=0)


@shape("magazine", (0.21, 0.012, 0.285))
def _magazine(c, side=0.06, **kw):
    """Glossy magazine standing upright: stapled spine on the left, cover curling open at the free edge."""
    f, b, s = parts_of(c.lid, side)
    w, h = 0.21, 0.285
    ext = ((-w / 2, -1, 0), (w / 2, 1, h))
    if not c.hero:
        ob = T.box((w, 0.005, h), (0, 0, h / 2), c.m, bevel=0, part=c.part, name="mag")
        c.proj(ob, f, b, "white", ext=ext)
        return

    def curl(u, v):
        return 0.0052 * max(0.0, u * 0.5 + 0.5) ** 2.2 * (0.55 + 0.45 * v)
    cover = T.sheet(w, h, curl, (0, 0, 0), c.m, res=(8, 6), thickness=0.0005, part=c.part, name="cover")
    T.move(cover, rot=(90, 0, 0))
    T.move(cover, by=(0, -0.0032, h / 2))
    c.proj(cover, f, None, "white", ext=ext, thr=0.3)
    pages = c.box((w - 0.002, 0.0042, h - 0.002), (0.0006, -0.0005, h / 2), "white", bevel=0.0004)
    back = T.box((w, 0.0006, h), (0, 0.0019, h / 2), c.m, bevel=0, part=c.part, name="back")
    c.proj(back, None, b, "white", ext=ext)
    c.cyl(0.0032, h, (-w / 2 + 0.0006, -0.0005, h / 2), "white", seg=8, bevel=0)             # rounded spine
    for z in (h * 0.3, h * 0.7):
        c.box((0.0008, 0.0012, 0.012), (-w / 2 - 0.0026, -0.0005, z), "alu", bevel=0)          # staples


@shape("scratch_pad", (0.108, 0.158, 0.016))
def _scratch_pad(c, side=0.06, **kw):
    """Pad of scratch cards on a cardboard back, the top cards fanned out."""
    f, b, s = parts_of(c.lid, side)
    w, d = 0.10, 0.15
    c.box((w + 0.004, d + 0.004, 0.0015), (0, 0, 0.00075), "card", bevel=0)
    st = T.box((w, d, 0.010), (0, 0, 0.0065), c.m, bevel=0, part=c.part, name="pad")
    c.proj(st, f, b, "paper", axis="z")
    c.box((w + 0.001, 0.012, 0.0112), (0, d / 2 - 0.006, 0.0066), "red", bevel=0.001)          # glued binding strip
    for k, (a, dx) in enumerate(((2.5, 0.001), (-3.5, -0.0015), (5.0, 0.002))[:3 if c.hero else 1]):
        ob = T.box((w, d, 0.0005), (dx, -0.0015 * (k + 1), 0.0118 + k * 0.0009), c.m, bevel=0, rot=(0, 0, a), part=c.part, name="ticket")
        c.proj(ob, f, b, "paper", axis="z")


@shape("tin_flat", (0.061, 0.096, 0.021))
def _tin_flat(c, side=0.06, **kw):
    """Hinged pocket tin (mints) lying flat: printed lid with a rolled edge, two hinge knuckles at the back."""
    f, b, s = parts_of(c.lid, side)
    w, d, h = 0.06, 0.095, 0.021
    n = 5 if c.hero else 2
    base = T.extrude(T.rounded_rect(w - 0.001, d - 0.001, 0.011, n), 0.014, (0, 0, 0), c.m, bevel=0.0015 if c.hero else 0, seg=1, part=c.part, name="tin")
    T.move(base, rot=(90, 0, 0))
    T.move(base, by=(0, 0, 0.007))
    c.proj(base, None, b, "alu", axis="z")
    lid = T.extrude(T.rounded_rect(w, d, 0.0115, n), 0.008, (0, 0, 0), c.m, bevel=0.0012 if c.hero else 0, seg=1, part=c.part, name="lid")
    T.move(lid, rot=(90, 0, 0))
    T.move(lid, by=(0, 0, h - 0.004))
    c.proj(lid, f, None, "alu", axis="z", thr=0.6)
    if c.hero:
        for sx in (-1, 1):
            c.cyl(0.0016, 0.012, (sx * 0.014, d / 2 + 0.0004, 0.0125), "alu", seg=8, axis='x', bevel=0)
        c.box((0.014, 0.0012, 0.003), (0, -d / 2 - 0.0002, 0.0135), "alu", bevel=0.0005)       # thumb catch


@shape("display_box", (0.165, 0.125, 0.125))
def _display_box(c, side=0.06, pw=0.0235, pd=0.011, ph=0.072, **kw):
    """Counter display carton: printed lip and tear-open header, rows of small upright packs (label back half =
    the pack's own front)."""
    f, b, s = parts_of(c.lid, side)
    w, d = 0.165, 0.125
    c.box((w, d, 0.004), (0, 0, 0.002), "card", bevel=0)
    lip = T.box((w, 0.002, 0.032), (0, -d / 2 + 0.001, 0.016), c.m, bevel=0, part=c.part, name="lip")
    c.proj(lip, LP.sub(f, 0, 0, 1, 0.26), None, "card")
    for sx in (-1, 1):
        ob = T.extrude([(-d / 2, 0), (d / 2, 0), (d / 2, 0.075), (-d / 2, 0.032)], 0.002, (0, 0, 0), c.m, bevel=0, rot=(0, 0, 90), part=c.part, name="side")
        T.move(ob, by=(sx * (w / 2 - 0.001), 0, 0))
        c.paint(ob, "card")
    hd = T.box((w, 0.002, 0.125), (0, d / 2 - 0.001, 0.0625), c.m, bevel=0.0005 if c.hero else 0, seg=1, part=c.part, name="header")
    c.proj(hd, LP.sub(f, 0, 0.26, 1, 1), None, "card", ext=((-w / 2, -1, 0.072), (w / 2, 1, 0.125)))
    nx = int((w - 0.008) // (pw + 0.002))
    ny = 5 if c.hero else 3
    step = (d - 0.012) / ny
    for j in range(ny):
        for i in range(nx):
            x = -(nx - 1) / 2 * (pw + 0.0022) + i * (pw + 0.0022)
            y = -d / 2 + 0.008 + step * (j + 0.5) - 0.004
            ob = T.box((pw, pd, ph), (x, y, 0.004 + ph / 2 + j * 0.0015), c.m, bevel=0.0006 if c.hero else 0, seg=1, rot=(-9, 0, 0), part=c.part, name="pk")
            c.proj(ob, b, None, "foil", thr=0.5)


@shape("shot", (0.04, 0.04, 0.098))
def _shot(c, cap=(0.1, 0.1, 0.1), **kw):
    """Energy shot: small shrink-sleeved bottle with a tall ribbed cap."""
    r, h = 0.02, 0.098
    prof = [(0, 0.003), (r * 0.7, 0.002), (r * 0.9, 0.0), (r, 0.004), (r, 0.058), (r * 0.94, 0.064), (r * 0.74, 0.071), (0.0128, 0.074),
            (0.0128, 0.076), (0.0146, 0.0765), (0.0146, h - 0.002), (0.013, h), (0, h)]
    c.lathe(prof, cap, [(0.004, 0.0735, c.r)])
    if c.hero:
        _fluted(c, 0.0149, 0.079, h + 0.0002, cap, n=24, amp=0.03, rtop=0.9)


@shape("tissue_pack", (0.108, 0.054, 0.027))
def _tissues(c, side=0.3, **kw):
    """Pocket pack of paper tissues: soft film pack, sealed ends, resealable flap on top."""
    f, b, s = parts_of(c.lid, side)
    ob = _flowwrap(c, 0.108, 0.054, 0.027, f, b, fin=0.003, col="film", zig=False)
    if c.hero:
        fl = T.extrude(T.rounded_rect(0.05, 0.03, 0.008, 3), 0.0006, (0, 0, 0), c.m, bevel=0, part=c.part, name="flap")
        T.move(fl, rot=(90, 0, 0))
        T.move(fl, by=(0.0, 0.002, 0.0271))
        c.paint(fl, "white")


def _rolls(c, nx, nz, r, hr, core, band, front, back, tint="tissue"):
    """Paper rolls in a printed film wrap: nx side by side, nz layers."""
    seg = 16 if c.hero else 8
    for k in range(nz):
        for i in range(nx):
            x = (i - (nx - 1) / 2) * 2 * r
            z = k * hr
            if c.hero:
                prof = [(0, z + 0.004), (core, z + 0.004), (core, z + 0.0005), (core + 0.003, z), (r - 0.003, z), (r, z + 0.003), (r, z + hr - 0.003),
                        (r - 0.003, z + hr), (core + 0.003, z + hr), (core, z + hr - 0.0005), (core, z + hr - 0.012), (0, z + hr - 0.012)]
                c.lathe(prof, tint, [(z + hr - 0.013, z + hr - 0.0004, "card")] if k == nz - 1 else [], at=(x, 0, 0), seg=seg)
            else:
                c.lathe([(0, z), (r, z), (r, z + hr), (core, z + hr), (0, z + hr - 0.002)], tint,
                        [(z + hr - 0.003, z + hr + 1, "card")] if k == nz - 1 else [], at=(x, 0, 0), seg=seg)
    H = nz * hr
    _stadium(c, nx * 2 * r + 0.002, 2 * r + 0.002, H * band[0], H * band[1], front, back)


@shape("tp4", (0.212, 0.107, 0.196))
def _tp4(c, side=0.25, **kw):
    f, b, s = parts_of(c.lid, side)
    _rolls(c, 2, 2, 0.0525, 0.098, 0.021, (0.14, 0.86), f, b)
    if c.hero:       # carrying loop of the film
        c.tube([(-0.03, 0, 0.170), (-0.022, 0, 0.204), (0.022, 0, 0.204), (0.03, 0, 0.170)], 0.0022, "film", seg=5, smooth=3)


@shape("kroll2", (0.226, 0.114, 0.23))
def _kroll(c, side=0.25, **kw):
    f, b, s = parts_of(c.lid, side)
    _rolls(c, 2, 1, 0.056, 0.23, 0.022, (0.10, 0.90), f, b)


@shape("squeeze_dish", (0.078, 0.05, 0.245))
def _dish(c, liquid=(0.45, 0.80, 0.20), cap=(0.93, 0.93, 0.92), **kw):
    """Washing-up liquid: oval waisted bottle, push-pull cap."""
    r, h = 0.039, 0.245
    prof = [(0, 0.004), (r * 0.6, 0.003), (r * 0.88, 0.0), (r, 0.006), (r, 0.03), (r * 0.9, 0.075), (r * 0.86, 0.11), (r * 0.92, 0.15), (r * 0.98, 0.175),
            (r * 0.9, 0.193), (r * 0.6, 0.208), (0.019, 0.213), (0.019, 0.216), (0, 0.216)]
    c.lathe(prof, liquid, [(0.035, 0.17, c.r)], scale=(1, 0.64, 1))
    c.lathe([(0, 0.212), (0.0165, 0.212), (0.0165, 0.224), (0.012, 0.228), (0.006, 0.230), (0.006, 0.236), (0.0085, 0.237), (0.0085, 0.243), (0.006, h), (0, h)],
            cap, [(0.2295, h + 1, "red")], seg=max(8, c.seg))


def _pouch(w, h, d, seal=0.012, zipper=False):
    """Stand-up pouch: gusseted round bottom, flat welded sides and top (with a tear notch / zipper line)."""
    def build(c, side=0.25, **kw):
        fr, bk, _s = parts_of(c.lid, side)
        nx = 12 if c.hero else 6
        vs = list(np.linspace(0, 1 - seal / h, 9 if c.hero else 5)) + [1.0]
        bm = bmesh.new()
        uv = T._uv(bm)
        rows = {}
        for sgn, rect in ((-1, fr), (1, bk)):
            grid = []
            for v in vs:
                rw = []
                for i in range(nx + 1):
                    a = 2 * i / nx - 1
                    fx = max(0.0, 1 - abs(a) ** 2.4) ** 0.55
                    fz = 0.0 if v > 1 - seal / h + 1e-6 else math.cos(math.pi / 2 * v / (1 - seal / h)) ** 0.75
                    t = max(0.0010, d / 2 * fx * (0.12 + 0.88 * fz) * (1.0 if v > 1e-6 else 0.93))
                    if v > 1 - seal / h - 1e-6:
                        t = 0.0010
                    rw.append(bm.verts.new((a * w / 2, sgn * t, v * h)))
                grid.append(rw)
            rows[sgn] = grid[0]
            for j in range(len(vs) - 1):
                for i in range(nx):
                    q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                    fa = bm.faces.new(q if sgn < 0 else tuple(reversed(q)))
                    for l in fa.loops:
                        s_ = l.vert.co.x / w + 0.5
                        if sgn > 0:
                            s_ = 1 - s_
                        l[uv].uv = (rect[0] + (rect[2] - rect[0]) * min(1, max(0, s_)), rect[1] + (rect[3] - rect[1]) * min(1, max(0, l.vert.co.z / h)))
        for i in range(nx):       # bottom gusset
            fa = bm.faces.new((rows[-1][i + 1], rows[-1][i], rows[1][i], rows[1][i + 1]))
            for l in fa.loops:
                l[uv].uv = (fr[0] + (fr[2] - fr[0]) * 0.5, fr[1] + (fr[3] - fr[1]) * 0.004)
        bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=0.0026)
        T._emit("pouch", bm, c.m, (0, 0, 0), (0, 0, 0), c.part, lock=True)
        if c.hero and zipper:
            for sy in (-1, 1):
                c.box((w - 0.012, 0.0012, 0.003), (0, sy * 0.0014, h - seal - 0.012), "film", bevel=0.0005)
    return build


SHAPES["pouch"] = (_wrapfn(_pouch(0.095, 0.14, 0.034)), (0.095, 0.034, 0.14))
SHAPES["pouch_big"] = (_wrapfn(_pouch(0.15, 0.22, 0.06, 0.02, zipper=True)), (0.15, 0.06, 0.22))
SHAPES["flowwrap"] = (_wrapfn(lambda c, side=0.3, **kw: _flowwrap(c, 0.15, 0.045, 0.021, *parts_of(c.lid, side)[:2])), (0.15, 0.045, 0.021))


# ------------------------------------------------------------------------------------------------ food shapes
PAL.update({
    "banana": ((0.96, 0.76, 0.10), 0.35), "lye": ((0.46, 0.22, 0.07), 0.55), "salt": ((0.97, 0.97, 0.95), 0.2),
    "crate_in": ((0.16, 0.16, 0.17), 0.3), "straw": ((0.20, 0.62, 0.30), 0.6), "butterfoil": ((0.86, 0.80, 0.52), 0.85),
})

SHAPES["bag_frozen"] = (_bag(0.22, 0.30, 0.06, 0.02), (0.22, 0.06, 0.30))
SHAPES["bag_spaghetti"] = (_bag(0.072, 0.28, 0.03, 0.012), (0.072, 0.03, 0.28))
SHAPES["sachet"] = (_bag(0.11, 0.14, 0.014, 0.009), (0.11, 0.014, 0.14))
SHAPES["lolly"] = (_wrapfn(lambda c, side=0.3, **kw: _flowwrap(c, 0.17, 0.056, 0.022, *parts_of(c.lid, side)[:2], fin=0.012)), (0.17, 0.056, 0.022))


@shape("tub500", (0.118, 0.118, 0.092))
def _tub(c, lidc="white", **kw):
    """Ice-cream tub: tapered printed cup, snap-on lid with a rim and a tamper tab."""
    r0, r1, hb, h = 0.047, 0.0555, 0.078, 0.092
    c.lathe([(0, 0.004), (r0 * 0.85, 0.004), (r0 * 0.9, 0.0), (r0, 0.0), (r1, hb), (0, hb)], "white", [(0.0, hb, c.r)])
    lp = [(0, hb - 0.004), (r1 + 0.0035, hb - 0.004), (r1 + 0.0035, hb + 0.006), (r1 + 0.0015, hb + 0.009), (r1 + 0.0015, h - 0.002), (r1 - 0.001, h),
          (r1 - 0.008, h), (r1 - 0.010, h - 0.003), (0, h - 0.003)]
    c.lathe(lp if c.hero else [lp[0], lp[1], lp[2], lp[4], lp[5], (0, h)], lidc)
    if c.hero:
        c.box((0.016, 0.006, 0.012), (0, -r1 - 0.0045, hb - 0.004), lidc, bevel=0.0015)


@shape("cone_wrap", (0.175, 0.064, 0.064))
def _cone(c, lidc="white", **kw):
    """Ice-cream cone in its printed paper sleeve with a round card lid, lying on its side (tip to the left)."""
    L, r = 0.175, 0.032
    prof = [(0, 0), (0.004, 0.002), (r - 0.001, L - 0.022), (r, L - 0.020), (r, L - 0.006), (r - 0.002, L - 0.004), (r * 0.5, L), (0, L)]
    mk = T.mark()
    c.lathe(prof, lidc, [(0.0, L - 0.021, c.r)])
    if c.hero:
        c.box((0.012, 0.0008, 0.010), (0, -r - 0.0003, L - 0.010), lidc, bevel=0)           # pull tab of the lid
    obs = T.since(mk)
    T.move(obs, rot=(0, 90, 0))
    T.move(obs, by=(-L / 2, 0, r))


@shape("bread_bag", (0.30, 0.13, 0.11))
def _bread(c, side=0.25, **kw):
    """Loaf of bread in a printed paper bag, the scored end of the loaf showing."""
    f, b, s = parts_of(c.lid, side)
    n = 18 if c.hero else 6
    loaf = _loft(c, [(-0.135, 0.02, 0.018, 0.045), (-0.125, 0.045, 0.040, 0.047), (-0.09, 0.058, 0.050, 0.05), (0.08, 0.058, 0.050, 0.05),
                     (0.112, 0.054, 0.047, 0.049), (0.132, 0.045, 0.039, 0.047), (0.144, 0.030, 0.027, 0.045), (0.149, 0.012, 0.011, 0.044)],
                 n=n, e=0.72, name="loaf")
    c.paint(loaf, "crust")
    if c.hero:       # three flush cuts across the exposed end, pale where the crust burst open
        for x, z, a in ((0.068, 0.0978, 4), (0.090, 0.0961, 9), (0.110, 0.0927, 16)):
            c.box((0.007, 0.056, 0.0024), (x, 0, z), "score", bevel=0.0006, rot=(0, a, 24))
    bag = _loft(c, [(-0.15, 0.064, 0.0008, 0.05), (-0.138, 0.064, 0.012, 0.052), (-0.11, 0.064, 0.053, 0.055), (0.03, 0.065, 0.055, 0.055),
                    (0.055, 0.066, 0.056, 0.056)], n=n, e=0.62, name="bag")
    c.proj(bag, f, None, "kraft", axis="z", thr=0.25, ext=((-0.15, -0.065, 0), (0.055, 0.065, 0.11)))


def _crescent(c, R, a0, a1, radii, col, n=5, seg=8, z=None, flat=0.8):
    pts = [(R * math.sin(math.radians(a0 + (a1 - a0) * k / (len(radii) - 1))), R * math.cos(math.radians(a0 + (a1 - a0) * k / (len(radii) - 1))) - R * 0.82, 0)
           for k in range(len(radii))]
    ob = T.tube(pts, 0.01, (0, 0, 0), c.m, seg=seg, part=c.part, smooth=0, radii=list(radii), name="crescent")
    zr = max(radii) * flat
    ob.data.transform(T.xf((0, 0, zr)) @ __import__("mathutils").Matrix.Diagonal((1, 1, flat, 1)))
    return ob


@shape("croissant", (0.155, 0.075, 0.048))
def _croissant(c, **kw):
    """Butter croissant (Gipfeli): rolled crescent with stepped layers and pointed tips."""
    steps = [0.006, 0.011, 0.013, 0.018, 0.0195, 0.0245, 0.0255, 0.030, 0.0255, 0.0245, 0.0195, 0.018, 0.013, 0.011, 0.006]
    if not c.hero:
        steps = steps[::2]
    ob = _crescent(c, 0.080, -70, 70, steps, "bread", seg=10 if c.hero else 6)        # tips curl in like a real Gipfeli
    c.proj(ob, c.r, None, "bread", axis="z", thr=-0.2)


@shape("bread_roll", (0.098, 0.094, 0.058))
def _roll(c, **kw):
    """Bürli: rustic double-baked roll with a floury, torn crust."""
    mk = T.mark()
    for sx in (-1, 1):
        ob = c.lathe([(0, 0), (0.022, 0), (0.030, 0.005), (0.033, 0.018), (0.030, 0.036), (0.020, 0.050), (0.008, 0.057), (0, 0.058)], "crust",
                     at=(sx * 0.016, sx * 0.006, 0), seg=28 if c.hero else 7, scale=(1.0, 1.32, 1.0), rot=(0, 0, sx * 14))
        c.proj(ob, c.r, None, "crust", axis="z", thr=-0.3, ext=((-0.05, -0.048, 0), (0.05, 0.048, 0.058)))


@shape("pretzel", (0.150, 0.098, 0.030))
def _pretzel(c, **kw):
    """Laugenbrezel, the classic knot: a thick belly at the front with the split crust, two thin arms that twist over each
    other in the middle and whose ends rest on the belly; dark glossy lye crust, coarse salt."""
    P = [(-0.024, -0.030, 0.024, 0.0055), (-0.012, -0.012, 0.016, 0.006), (0.0, 0.004, 0.010, 0.006), (0.016, 0.020, 0.008, 0.0065),
         (0.034, 0.034, 0.008, 0.007), (0.054, 0.034, 0.009, 0.008), (0.066, 0.014, 0.010, 0.009), (0.062, -0.012, 0.011, 0.0105),
         (0.044, -0.032, 0.012, 0.012), (0.018, -0.042, 0.013, 0.013), (-0.018, -0.042, 0.013, 0.013), (-0.044, -0.032, 0.012, 0.012),
         (-0.062, -0.012, 0.011, 0.0105), (-0.066, 0.014, 0.010, 0.009), (-0.054, 0.034, 0.009, 0.008), (-0.034, 0.034, 0.008, 0.007),
         (-0.016, 0.020, 0.011, 0.0065), (0.0, 0.004, 0.020, 0.006), (0.012, -0.012, 0.018, 0.006), (0.024, -0.030, 0.025, 0.0055)]
    pts = [(x, y, z) for x, y, z, _ in P]
    c.tube(pts, 0.008, "lye", seg=10 if c.hero else 6, smooth=4 if c.hero else 1, radii=[r for *_, r in P])
    if c.hero:
        # the split ("Ausbund") along the top of the belly shows the pale crumb
        for k in range(5):
            x = -0.028 + k * 0.014
            c.box((0.015, 0.006, 0.003), (x, -0.042 + 0.002 * math.sin(k), 0.0245), "crumb", bevel=0.001, rot=(0, 0, 4 * math.sin(k * 1.7)))
        rng = np.random.default_rng(5)
        for k in range(46):
            x, y, z, r = P[rng.integers(1, len(P) - 1)]
            jx, jy = rng.uniform(-0.006, 0.006), rng.uniform(-0.004, 0.004)
            c.box((0.0022, 0.0022, 0.0018), (x + jx, y + jy, z + r * 0.92), "salt", bevel=0, rot=(rng.uniform(0, 40), 0, rng.uniform(0, 90)))

@shape("apple", (0.076, 0.076, 0.074))
def _apple(c, **kw):
    r = 0.038
    prof = [(0, 0.007), (r * 0.25, 0.003), (r * 0.5, 0.0), (r * 0.78, 0.006), (r * 0.95, 0.022), (r, 0.038), (r * 0.95, 0.052), (r * 0.78, 0.063),
            (r * 0.5, 0.068), (r * 0.25, 0.066), (r * 0.08, 0.060), (0, 0.059)]
    c.lathe(prof if c.hero else prof[::2] + [prof[-1]], "red", [(0.0, 0.07, c.r)], seg=40 if c.hero else None)
    c.tube([(0, 0, 0.058), (0.001, 0, 0.066), (0.004, 0.001, 0.074)], 0.0012, "stem", seg=5, smooth=2)


@shape("banana", (0.19, 0.066, 0.040))
def _banana(c, **kw):
    """Banana: five-sided (the ridges show), thick in the middle, green-brown stalk, black tip, a few sugar spots."""
    radii = [0.0045, 0.0075, 0.012, 0.016, 0.0185, 0.0195, 0.0185, 0.016, 0.012, 0.0075, 0.004]
    if not c.hero:
        radii = radii[::2]
    ob = _crescent(c, 0.15, -39, 39, radii, "banana", seg=5, flat=1.0)
    c.paint(ob, "banana")
    k = math.sin(math.radians(39)) * 0.15
    yy = 0.15 * math.cos(math.radians(39)) - 0.15 * 0.82
    c.box((0.016, 0.0075, 0.0075), (-k - 0.004, yy - 0.003, 0.019), "stem", bevel=0.002, rot=(0, 0, 38))
    c.box((0.006, 0.006, 0.006), (k + 0.001, yy - 0.001, 0.019), "black", bevel=0.002, rot=(0, 0, -38))
    if c.hero:
        rng = np.random.default_rng(9)
        for i in range(9):
            a = math.radians(rng.uniform(-30, 30))
            x, y = 0.15 * math.sin(a), 0.15 * math.cos(a) - 0.15 * 0.82
            u = (math.degrees(a) + 39) / 78
            rr = float(np.interp(u, np.linspace(0, 1, len(radii)), radii))
            c.cyl(rng.uniform(0.0022, 0.0036), 0.0008, (x, y, 0.0195 + rr * 0.84), "lye", seg=8)     # on the top ridge (pentagon: flat at 0.81 r)
    st = T.cyl(0.008, 0.0006, (0, 0.15 * 0.18, 0.0358), c.m, seg=10, bevel=0, part=c.part, name="sticker")
    c.proj(st, c.r, None, "blue", axis="z")


@shape("eggbox", (0.157, 0.107, 0.07))
def _eggbox(c, side=0.25, **kw):
    """Pulp carton for six eggs: moulded cups below, lid with six domes, a printed paper band and two lock tabs."""
    f, b, s = parts_of(c.lid, side)
    w, d = 0.155, 0.105
    n = 4 if c.hero else 1
    base = T.extrude(T.rounded_rect(w, d, 0.016, n), 0.034, (0, 0, 0), c.m, bevel=0.004 if c.hero else 0, seg=1, part=c.part, name="base")
    T.move(base, rot=(90, 0, 0)); T.move(base, by=(0, 0, 0.017))
    c.paint(base, "pulp")
    lid = T.extrude(T.rounded_rect(w - 0.004, d - 0.006, 0.02, n), 0.031, (0, 0, 0), c.m, bevel=0.008 if c.hero else 0.003, seg=2 if c.hero else 1,
                    part=c.part, name="lid")
    T.move(lid, rot=(90, 0, 0)); T.move(lid, by=(0, 0, 0.0495))
    c.paint(lid, "pulp")
    c.box((w + 0.002, d + 0.002, 0.003), (0, 0, 0.034), "pulp", bevel=0.001)                 # flange where lid and base meet
    if c.hero:
        for i in range(3):
            for j in range(2):
                c.lathe([(0.021, 0), (0.019, 0.003), (0.013, 0.0052), (0, 0.0058)], "pulp", at=((i - 1) * 0.049, (j - 0.5) * 0.048, 0.0646), seg=12)
                c.lathe([(0.0225, 0.006), (0.0205, 0.0), (0, 0.0)], "pulp", at=((i - 1) * 0.049, (j - 0.5) * 0.048, -0.0), seg=10)
        for sx in (-1, 1):
            c.box((0.02, 0.003, 0.012), (sx * 0.035, -d / 2 - 0.0005, 0.036), "pulp", bevel=0.001)
    band = T.box((0.075, d - 0.0045, 0.0318), (0, 0, 0.0497), c.m, bevel=0.0078 if c.hero else 0.003, seg=2 if c.hero else 1, part=c.part, name="band")
    c.proj(band, f, None, "paper", axis="z", thr=0.3)
    fr = T.box((0.075, 0.001, 0.02), (0, -d / 2 + 0.0022, 0.047), c.m, bevel=0, part=c.part, name="bandf")
    c.proj(fr, LP.sub(f, 0, 0, 1, 0.3), None, "paper")


@shape("cheese_wedge", (0.132, 0.078, 0.042))
def _cheese(c, side=0.25, **kw):
    """Wedge of cheese in tight film: rind at the wide end, printed label on top."""
    f, b, s = parts_of(c.lid, side)
    o = [(-0.065, 0.0), (0.058, -0.038), (0.064, -0.030), (0.066, 0.0), (0.064, 0.030), (0.058, 0.038)]
    ob = T.extrude(o, 0.04, (0, 0, 0), c.m, bevel=0.003 if c.hero else 0, seg=2, part=c.part, name="cheese")
    T.move(ob, rot=(-90, 0, 0)); T.move(ob, by=(0, 0, 0.02))
    c.paint(ob, "cheese")
    c.box((0.004, 0.07, 0.036), (0.0645, 0, 0.02), "wafer", bevel=0.0015)                    # rind
    lab = T.extrude([(-0.040, 0.0), (0.050, -0.026), (0.050, 0.026)], 0.0006, (0, 0, 0), c.m, bevel=0, part=c.part, name="label")
    T.move(lab, rot=(-90, 0, 0)); T.move(lab, by=(0, 0, 0.0402))
    c.proj(lab, f, None, "paper", axis="z", ext=((-0.042, -0.027, 0), (0.052, 0.027, 0.05)))
    if c.hero:
        for k in range(5):       # holes on the cut faces
            x = -0.03 + k * 0.02
            for sy in (-1, 1):
                yy = sy * (0.0195 * (x + 0.065) / 0.123 * 1.95 + 0.0004)
                c.cyl(0.003 + 0.001 * (k % 2), 0.001, (x, yy, 0.012 + 0.012 * ((k + (sy > 0)) % 2)), "bread", seg=8, axis='y', bevel=0,
                      rot=(0, 0, -sy * 17.2))
        c.box((0.012, 0.016, 0.0004), (-0.02, 0, 0.0408), "white", bevel=0)                   # price sticker


@shape("sliced_pack", (0.13, 0.016, 0.185))
def _sliced(c, side=0.06, meat="salami", **kw):
    """Sliced cold cuts: printed card with a euro hole, rigid tray, fanned slices."""
    f, b, s = parts_of(c.lid, side)
    cd = _card(c, 0.13, 0.185, 0.0016, y=0.0072)
    c.proj(cd, f, b, "card")
    for k in range(5 if c.hero else 3):
        z = 0.038 + k * (0.019 if c.hero else 0.036)
        cx, cy, cz = (-1) ** k * 0.012, 0.0052 - k * 0.0013, z + 0.012
        c.cyl(0.031, 0.0022, (cx, cy, cz), meat, seg=28 if c.hero else 8, axis='y', bevel=0, rot=(8, 0, 0))
        if c.hero and meat == "salami":
            c.cyl(0.0318, 0.0016, (cx, cy + 0.0004, cz), "casing", seg=28, axis='y', bevel=0, rot=(8, 0, 0))     # dark skin rim
            rng = np.random.default_rng(31 + k)
            for j in range(14):           # small white fat specks spread over the face
                a, rr = rng.uniform(0, 6.283), 0.026 * math.sqrt(rng.uniform(0.02, 1))
                c.cyl(rng.uniform(0.0011, 0.0022), 0.0023, (cx + rr * math.cos(a), cy - 0.0001, cz + rr * math.sin(a)), "fat", seg=6, axis='y', bevel=0, rot=(8, 0, 0))
    _bubble(c, 0.108, 0.125, 0.012, (0, 0.0064, 0.074), col="film")


@shape("butter", (0.102, 0.076, 0.038))
def _butter(c, side=0.25, **kw):
    """Butter block (250 g) in printed foil paper with folded ends."""
    f, b, s = parts_of(c.lid, side)
    w, d, h = 0.10, 0.075, 0.037
    ob = T.box((w, d, h), (0, 0, h / 2), c.m, bevel=0.003 if c.hero else 0, seg=2, part=c.part, name="butter")

    def fn(n, fa):
        if n.z > 0.5:
            return f, lambda co: (co.x / w + 0.5, co.y / d + 0.5)
        if n.z < -0.5:
            return b, lambda co: (co.x / w + 0.5, 0.5 - co.y / d)
        if abs(n.y) > 0.5:
            return f, lambda co: (co.x / w + 0.5, 0.02 + 0.2 * co.z / h)
        return None
    _uvmap(ob, fn, c.sw("butterfoil"))
    if c.hero:
        for sx in (-1, 1):       # envelope fold at both ends
            fl = T.extrude([(-d / 2 + 0.004, 0.003), (d / 2 - 0.004, 0.003), (0, h * 0.62)], 0.0006, (0, 0, 0), c.m, bevel=0, rot=(0, 0, 90), part=c.part, name="fold")
            T.move(fl, by=(sx * (w / 2 + 0.0003), 0, 0))
            c.paint(fl, "butterfoil")
            fl = T.extrude([(-d / 2 + 0.004, h - 0.003), (0, h * 0.50), (d / 2 - 0.004, h - 0.003)], 0.0005, (0, 0, 0), c.m, bevel=0, rot=(0, 0, 90), part=c.part, name="fold")
            T.move(fl, by=(sx * (w / 2 + 0.0007), 0, 0))
            c.paint(fl, "foil")


@shape("paper_bag1kg", (0.097, 0.066, 0.167))
def _paper_bag(c, side=0.6, body=(0.93, 0.91, 0.85), **kw):
    """Paper bag of sugar / flour: block bottom, bulging sides, top folded over and glued."""
    f, b, s = parts_of(c.lid, side)
    w = 0.095
    o = [(-0.029, 0), (0.029, 0), (0.0325, 0.012), (0.033, 0.075), (0.031, 0.135), (0.014, 0.154), (0.013, 0.166), (-0.004, 0.1665), (-0.005, 0.157),
         (-0.016, 0.153), (-0.031, 0.135), (-0.033, 0.075), (-0.0325, 0.012)]
    if not c.hero:
        o = [o[0], o[1], o[3], o[4], o[5], o[6], o[7], o[9], o[10], o[11]]
    ob = T.extrude(o, w, (0, 0, 0), c.m, bevel=0.0025 if c.hero else 0, seg=1, rot=(0, 0, 90), part=c.part, name="bag")

    def fn(n, fa):
        if abs(n.x) > 0.6:
            return s, lambda co: (co.y / 0.066 + 0.5, co.z / 0.167)
        if n.y < -0.15 and n.z < 0.8:
            return f, lambda co: (co.x / w + 0.5, co.z / 0.167)
        if n.y > 0.15 and n.z < 0.8:
            return b, lambda co: (0.5 - co.x / w, co.z / 0.167)
        return None
    _uvmap(ob, fn, c.sw(body))
    if c.hero:
        c.box((w - 0.004, 0.0006, 0.012), (0, -0.0052, 0.160), body, bevel=0, rot=(-6, 0, 0))   # glued top flap


@shape("squeeze", (0.066, 0.05, 0.205))
def _squeeze(c, liquid="red", cap="white", **kw):
    """Squeeze bottle (ketchup): oval body, shoulders, wide flip cap it can stand on."""
    r, h = 0.033, 0.205
    prof = [(0, 0.004), (r * 0.6, 0.003), (r * 0.88, 0.0), (r, 0.006), (r, 0.11), (r * 0.97, 0.135), (r * 0.80, 0.158), (r * 0.62, 0.170), (0.0205, 0.174),
            (0, 0.174)]
    c.lathe(prof, liquid, [(0.02, 0.125, c.r)], scale=(1, 0.74, 1))
    cp = [(0, 0.172), (0.0215, 0.172), (0.0215, 0.176), (0.0200, 0.177), (0.0200, 0.1795), (0.0215, 0.180), (0.0215, 0.200), (0.019, h), (0, h)]
    c.lathe(cp if c.hero else [cp[0], cp[1], cp[6], cp[7], cp[8]], cap, seg=max(8, c.seg))
    if c.hero:
        c.box((0.012, 0.005, 0.004), (0, -0.0225, 0.1975), cap, bevel=0.0012)                 # thumb lip of the flip lid
        c.box((0.010, 0.004, 0.010), (0, 0.0215, 0.188), cap, bevel=0.0012)                   # hinge


@shape("tube", (0.05, 0.036, 0.168))
def _tube(c, side=0.25, cap="white", **kw):
    """Aluminium tube (mustard, mayonnaise) standing on its cap, crimped flat at the top."""
    f, b, s = parts_of(c.lid, side)
    c.lathe([(0, 0), (0.0135, 0), (0.0145, 0.0015), (0.0145, 0.020), (0.013, 0.022), (0.0075, 0.022), (0.0075, 0.026), (0.0165, 0.033), (0, 0.033)], cap,
            [(0.0255, 1, "alu")], seg=max(8, c.seg))
    if c.hero:
        _fluted(c, 0.0148, 0.002, 0.0222, cap, n=20, amp=0.035, rtop=0.9)
    ob = _loft(c, [(0.032, 0.0172, 0.0172, 0), (0.07, 0.0165, 0.019, 0), (0.115, 0.011, 0.0225, 0), (0.148, 0.003, 0.0245, 0), (0.156, 0.0009, 0.025, 0),
                   (0.168, 0.0009, 0.025, 0)], n=12 if c.hero else 8, e=1.0, name="tube")
    T.move(ob, rot=(0, -90, 0))
    c.proj(ob, f, b, "alu", thr=0.0, ext=((-0.025, -1, 0.03), (0.025, 1, 0.156)))
    if c.hero:
        for k in range(3):
            c.box((0.05, 0.0022, 0.0012), (0, 0, 0.158 + k * 0.004), "alu", bevel=0)             # crimp ribs


@shape("cup_straw", (0.088, 0.088, 0.168))
def _cup_straw(c, lidc="clear", **kw):
    """Chilled coffee cup: printed tapered cup, foil seal under a clear dome lid, straw."""
    r0, r1, hb = 0.030, 0.0405, 0.118
    c.lathe([(0, 0.004), (r0 * 0.8, 0.004), (r0 * 0.86, 0), (r0, 0), (r1, hb), (0, hb)], "white", [(0.0, hb, c.r)])
    lp = [(0, hb - 0.004), (r1 + 0.003, hb - 0.004), (r1 + 0.003, hb + 0.003), (r1 + 0.0008, hb + 0.005), (r1 * 0.93, hb + 0.016), (r1 * 0.72, hb + 0.026),
          (r1 * 0.38, hb + 0.031), (0.008, hb + 0.032), (0, hb + 0.032)]
    c.lathe(lp if c.hero else [lp[0], lp[1], lp[3], lp[5], lp[8]], lidc)
    c.cyl(0.0032, 0.062, (0.0045, 0, hb + 0.019), "straw", seg=6, bevel=0, rot=(0, 9, 0))
    if c.hero:
        c.box((0.006, 0.004, 0.0015), (0.0122, 0, hb + 0.0505), "straw", bevel=0, rot=(0, 9, 0))


@shape("pet_sport", (0.07, 0.07, 0.24))
def _sport(c, liquid=(0.2, 0.6, 0.9), cap=(0.1, 0.1, 0.1), **kw):
    """Sports drink: PET bottle with a grip waist and a push-pull sport cap under a clear dust cover."""
    r, h = 0.035, 0.24
    prof = [(0, 0.006), (r * 0.5, 0.004), (r * 0.8, 0.0), (r * 0.96, 0.004), (r, 0.014), (r, 0.05), (r * 0.86, 0.066), (r * 0.80, 0.085), (r * 0.86, 0.104),
            (r, 0.118), (r * 0.975, 0.122), (r * 0.975, 0.172), (r, 0.176), (r * 0.9, 0.188), (r * 0.62, 0.200), (0.0155, 0.206), (0.0155, 0.209), (0, 0.209)]
    if not c.hero:
        prof = prof[2:5] + prof[5:10:2] + prof[9:13] + prof[13:]
    c.lathe(prof, liquid, [(0.121, 0.173, c.r), (0.180, 0.2085, light(liquid, 0.55))])
    cp = [(0, 0.207), (0.0185, 0.207), (0.0185, 0.2185), (0.0165, 0.2205), (0.0105, 0.2215), (0.0105, 0.2265), (0.0125, 0.227), (0.0125, 0.2335),
          (0.0105, 0.2345), (0.0105, h - 0.0015), (0.009, h), (0, h)]
    c.lathe(cp if c.hero else [cp[0], cp[1], cp[3], cp[4], cp[9], cp[11]], cap, [(0.2212, h + 1, "white")], seg=max(8, c.seg))
    if c.hero:
        _fluted(c, 0.0188, 0.2085, 0.2188, cap, n=24, amp=0.03, rtop=0.9)


@shape("sixpack", (0.205, 0.138, 0.118))
def _sixpack(c, side=0.25, **kw):
    """Six 33 cl cans in printed shrink film: can tops and bottoms show, finger holes in the ends."""
    f, b, s = parts_of(c.lid, side)
    r, h = 0.033, 0.115
    rn = r * 0.8
    for i in range(3):
        for j in range(2):
            at = ((i - 1) * 0.0675, (j - 0.5) * 0.0675, 0)
            if c.hero:
                c.lathe([(0, 0.005), (r * 0.7, 0.002), (r * 0.76, 0), (r * 0.9, 0.004), (r, 0.015), (r, h - 0.018), (rn + 0.002, h - 0.004), (rn + 0.002, h),
                         (rn - 0.001, h), (rn - 0.003, h - 0.0045), (0, h - 0.004)], "alu", at=at, seg=14)
                c.box((0.012, 0.022, 0.001), (at[0], at[1] + 0.003, h - 0.003), "steel", bevel=0)
            else:
                c.lathe([(0, 0.0), (r, 0.0), (r, h - 0.016), (rn, h - 0.002), (0, h - 0.003)], "alu", at=at, seg=6)
    ob = T.extrude(T.rounded_rect(0.205, 0.138, 0.034, 4 if c.hero else 1), 0.097, (0, 0, 0), c.m, bevel=0.006 if c.hero else 0, seg=2 if c.hero else 1,
                   part=c.part, name="film")
    T.move(ob, rot=(90, 0, 0)); T.move(ob, by=(0, 0, 0.0535))

    def fn(n, fa):
        if n.y < -0.3:
            return f, lambda co: (co.x / 0.205 + 0.5, (co.z - 0.005) / 0.097)
        if n.y > 0.3:
            return b, lambda co: (0.5 - co.x / 0.205, (co.z - 0.005) / 0.097)
        if abs(n.x) > 0.5:
            return s, lambda co: (co.y / 0.138 + 0.5, (co.z - 0.005) / 0.097)
        return None
    _uvmap(ob, fn, c.sw("film"))
    if c.hero:
        for sx in (-1, 1):
            c.cyl(0.016, 0.0012, (sx * 0.1022, 0, 0.066), "alu_dark", seg=12, axis='x', bevel=0)


@shape("crate20", (0.40, 0.30, 0.262))
def _crate(c, side=0.25, col=(0.85, 0.68, 0.10), glass=(0.20, 0.09, 0.02), cap=(0.75, 0.6, 0.2), **kw):
    """Returnable beer crate with twenty 33 cl bottles: printed long sides, open upper band, grip openings,
    divider grid."""
    f, b, s = parts_of(c.lid, side)
    W, D, H = 0.40, 0.30, 0.262
    t = 0.008
    c.box((W, D, 0.012), (0, 0, 0.006), col, bevel=0.003)
    for sy, rect in ((-1, f), (1, b)):
        ob = T.box((W, t, 0.125), (0, sy * (D - t) / 2, 0.012 + 0.0625), c.m, bevel=0.002 if c.hero else 0, seg=1, part=c.part, name="wall")
        c.proj(ob, rect if sy < 0 else None, rect if sy > 0 else None, col)
        c.box((W, t + 0.004, 0.042), (0, sy * (D - t - 0.004) / 2, H - 0.021), col, bevel=0.004)
    for sx in (-1, 1):
        ob = T.box((t, D - 2 * t, 0.125), (sx * (W - t) / 2, 0, 0.012 + 0.0625), c.m, bevel=0, part=c.part, name="wall")
        _uvmap(ob, lambda n, fa: (s, lambda co: (co.y / D + 0.5, (co.z - 0.012) / 0.125)) if abs(n.x) > 0.5 else None, c.sw(col))
        rail = T.box((t + 0.004, D - 2 * t, 0.042), (sx * (W - t - 0.004) / 2, 0, H - 0.021), c.m, bevel=0.004 if c.hero else 0, seg=1, part=c.part, name="rail")
        if c.hero:
            _cut(c, rail, T.cutter_box((0.05, 0.11, 0.022), (sx * W / 2, 0, H - 0.024)))
        c.paint(rail, col)
        for sy in (-1, 1):
            c.box((0.03, 0.03, H - 0.012), (sx * (W / 2 - 0.015), sy * (D / 2 - 0.015), 0.012 + (H - 0.012) / 2), col, bevel=0.005)
        c.box((0.022, t, 0.10), (sx * 0.075, -D / 2 + t / 2, 0.137 + 0.05), col, bevel=0.002)      # mullions of the open band
        c.box((0.022, t, 0.10), (sx * 0.075, D / 2 - t / 2, 0.137 + 0.05), col, bevel=0.002)
    if c.hero:
        for i in range(4):
            c.box((0.003, D - 2 * t, 0.10), ((i - 1.5) * 0.076, 0, 0.062), "crate_in", bevel=0)
        for j in range(3):
            c.box((W - 2 * t, 0.003, 0.10), (0, (j - 1) * 0.07, 0.062), "crate_in", bevel=0)
        prof = _glass(0.029, 0.235, 0.0125, 0.085, hero=False)
    else:
        prof = [(0.029, 0.0), (0.029, 0.12), (0.0135, 0.19), (0.0125, 0.227), (0.015, 0.227), (0.015, 0.235), (0, 0.235)]
    for i in range(5):
        for j in range(4):
            c.lathe(prof, glass, [(0.2265, 1, cap)], at=((i - 2) * 0.076, (j - 1.5) * 0.07, 0.012), seg=10 if c.hero else 5)


@shape("bagbox3l", (0.19, 0.125, 0.225))
def _bagbox(c, side=0.5, **kw):
    """Bag-in-box wine, 3 l: printed carton with a carry slot and a push-button tap in its punched-out opening."""
    f, b, s = parts_of(c.lid, side)
    w, d, h = 0.19, 0.105, 0.225
    e = LP.sub(s, 0.03, 0.03, 0.1, 0.07)
    T.mapped_box((w, d, h), (0, 0.01, h / 2), c.m, dict(front=f, back=b, left=s, right=s, top=e, bottom=e), bevel=0.002, part=c.part, name="box")
    seg = 14 if c.hero else 8
    c.cyl(0.024, 0.002, (0.045, -d / 2 + 0.0094, 0.04), "card", seg=seg, axis='y', bevel=0)
    c.cyl(0.015, 0.012, (0.045, -d / 2 + 0.004, 0.04), "black", seg=seg, axis='y', bevel=0.002)
    c.box((0.012, 0.012, 0.012), (0.045, -d / 2 - 0.004, 0.034), "black", bevel=0.003)
    c.box((0.02, 0.008, 0.008), (0.045, -d / 2 - 0.002, 0.047), "red", bevel=0.002)
    if c.hero:
        c.box((0.07, 0.022, 0.0008), (0, 0.01, h + 0.0002), "black", bevel=0)                    # carry slot
        c.box((w * 0.9, 0.0006, 0.0012), (0, -d / 2 + 0.0098, h - 0.002), "card", bevel=0)


# ------------------------------------------------------------------------------------------------ products

def product(pid, shape, lid, name=None, **opts):
    PRODUCTS[pid] = dict(shape=shape, label=lid, opts=opts, size=SHAPES[shape][1], name=name or pid)
    atlas = LP.LABELS[lid]["atlas"]
    for c in DEFAULTS + [v for v in opts.values() if isinstance(v, tuple) and len(v) == 3 and not isinstance(v[0], str)]:
        LP.swatch(c, 0.7, atlas)
    for c in [v for v in opts.values() if isinstance(v, tuple) and len(v) == 3 and not isinstance(v[0], str)]:
        LP.swatch(dark(c, 0.8), 0.7, atlas)
    if "liquid" in opts and not opts.get("glass"):
        LP.swatch(light(opts["liquid"], 0.55), 0.7, atlas)
    for col, sm in PAL.values():
        LP.swatch(col, sm, atlas)
    return pid


ALIASES = {}        # alias id -> original id (ids the Unity shelf code asks for; same model, built as its own asset)


def alias(new, old):
    PRODUCTS[new] = PRODUCTS[old]
    ALIASES[new] = old
    return new


def size(pid):
    return PRODUCTS[pid]["size"]


def put(pid, at=(0, 0, 0), rot=(0, 0, 0), seg=10, part="main"):
    p = PRODUCTS[pid]
    return SHAPES[p["shape"]][0](p["label"], at, rot, seg, part, **p["opts"])


def row(pids, x0, x1, y_front, z, depth=0.3, seg=10, part="main", gap=0.006, max_deep=3, seed=0, fill=1.0, jitter=0.002):
    """Stocks a shelf run: products side by side from x0 to x1, each facing queued towards the back (+Y).
    pids is cycled; every product gets as many facings as fit. fill < 1 leaves realistic gaps at the front."""
    rng = np.random.default_rng(seed)
    x = x0
    k = 0
    n = 0
    while True:
        pid = pids[k % len(pids)]
        w, d, h = size(pid)
        facings = max(1, int(((x1 - x0) / len(pids) + gap) // (w + gap)))
        for _ in range(facings):
            if x + w > x1 + 1e-6:
                return n
            deep = min(max_deep, max(1, int(depth // (d + gap))))
            start = 0 if rng.random() < fill else int(rng.integers(1, deep + 1))
            for j in range(start, deep):
                put(pid, (x + w / 2 + rng.uniform(-jitter, jitter), y_front + d / 2 + j * (d + gap), z), (0, 0, rng.uniform(-4, 4) if jitter else 0), seg, part)
                n += 1
            x += w + gap
        k += 1
        if k > 400:
            return n
