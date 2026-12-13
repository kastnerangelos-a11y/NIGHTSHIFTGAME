"""
Product shapes and packaging artwork shared by the product assets and by everything that is stocked with them
(shelves, refrigerators, the kitchen at home).

A product is defined once:  product("cola_can", "can330", wrap(...))  and can then be stamped anywhere:
    put("cola_can", at=(x, y, z), seg=10)
Each product uses exactly one material (an atlas page): plain parts (caps, liquid, foil) sample colour swatches
in the same atlas, so a stocked shelf is drawn with one or two materials.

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
         weight="150 g", atlas="Food", tag=None, side=0.25, text=None):
    """Front | back | side artwork of a bag, box or bar. `side` = side width relative to the front width."""
    wf = 1.0 / (2.0 + side)
    el = [("view", 0, 0, wf, 1)] + _front(brand, sub, base, accent, ink, icon, style, font, tag)
    el += [("view", wf, 0, 2 * wf, 1)] + _back(brand, base, ink, weight, text)
    el += [("view", 2 * wf, 0, 1, 1), ("fill", dark(base, 0.78)), ("text", brand, 0.5, 0.5, 0.09, ink, font, "c", 0.86, 90)]
    return LP.label(lid, int(px[0] * (2 + side)), px[1], el, smooth, atlas)


def parts_of(lid, side=0.25):
    """(front, back, side) rectangles of a pack label."""
    r = LP.rect(lid)
    wf = 1.0 / (2.0 + side)
    return LP.sub(r, 0, 0, wf, 1), LP.sub(r, wf, 0, 2 * wf, 1), LP.sub(r, 2 * wf, 0, 1, 1)


# ------------------------------------------------------------------------------------------------ shapes
# every shape: fn(label, at, rot, seg, part, **opts) builds geometry standing on `at`, front towards -Y

def _sw(color, smooth, atlas):
    """Plain colour of a product part. Swatches are declared when the product is defined (see product())."""
    return LP.flat(color, 0.7, atlas)[1]


# colours the shapes use when a product does not override them
DEFAULTS = [(0.1, 0.05, 0.02), (0.8, 0.1, 0.1), (0.72, 0.73, 0.74), (0.66, 0.67, 0.68), (0.4, 0.1, 0.05), (0.75, 0.6, 0.2),
            (0.8, 0.8, 0.82), (0.9, 0.9, 0.9)]


def _bottle(profile, band, cap_z):
    def fn(lid, at, rot, seg, part, liquid=(0.1, 0.05, 0.02), cap=(0.8, 0.1, 0.1), glass=None, squash=1.0, **kw):
        m, r = LP.use(lid)
        atlas = LP.LABELS[lid]["atlas"]
        body = _sw(glass if glass else liquid, 0.85, atlas)
        top = profile[-1][1]
        bands = [(band[0], band[1], r), (cap_z, top + 1, _sw(cap, 0.5, atlas))]
        return T.lathe(profile, at, m, seg=seg, rot=rot, part=part, flat=body, bands=bands, scale=(1, squash, 1), name="bottle")
    return fn


def _can(r, h, neck=0.8):
    def fn(lid, at, rot, seg, part, **kw):
        m, rc = LP.use(lid)
        atlas = LP.LABELS[lid]["atlas"]
        alu = _sw((0.72, 0.73, 0.74), 0.8, atlas)
        prof = [(0, 0.004), (r * 0.62, 0.004), (r * 0.74, 0.0), (r * 0.86, 0.002), (r, 0.012), (r, h - 0.016), (r * neck + 0.002, h - 0.004),
                (r * neck + 0.002, h), (r * neck - 0.001, h), (r * neck - 0.003, h - 0.004), (0, h - 0.004)]
        return T.lathe(prof, at, m, seg=seg, rot=rot, part=part, flat=alu, bands=[(0.012, h - 0.016, rc)], name="can")
    return fn


def _tin(r, h):
    """Food tin with a paper label and ribbed steel ends."""
    def fn(lid, at, rot, seg, part, **kw):
        m, rc = LP.use(lid)
        steel = _sw((0.66, 0.67, 0.68), 0.75, LP.LABELS[lid]["atlas"])
        prof = [(0, 0.002), (r * 0.9, 0.002), (r * 0.93, 0.0), (r + 0.0015, 0.0), (r + 0.0015, 0.004), (r, 0.005), (r, h - 0.005),
                (r + 0.0015, h - 0.004), (r + 0.0015, h), (r * 0.93, h), (r * 0.9, h - 0.003), (0, h - 0.003)]
        return T.lathe(prof, at, m, seg=seg, rot=rot, part=part, flat=steel, bands=[(0.005, h - 0.005, rc)], name="tin")
    return fn


def _jar(r, h):
    def fn(lid, at, rot, seg, part, content=(0.4, 0.1, 0.05), lidc=(0.75, 0.6, 0.2), **kw):
        m, rc = LP.use(lid)
        atlas = LP.LABELS[lid]["atlas"]
        prof = [(0, 0), (r * 0.9, 0), (r, 0.008), (r, h * 0.72), (r * 0.86, h * 0.80), (r * 0.82, h * 0.86),
                (r * 0.9, h * 0.86), (r * 0.9, h), (0, h)]
        return T.lathe(prof, at, m, seg=seg, rot=rot, part=part, flat=_sw(content, 0.85, atlas),
                       bands=[(h * 0.16, h * 0.66, rc), (h * 0.86, h + 1, _sw(lidc, 0.6, atlas))], name="jar")
    return fn


def _cup(r0, r1, h):
    """Sealed cup (instant noodles, yoghurt): wrap label, foil lid."""
    def fn(lid, at, rot, seg, part, foil=(0.8, 0.8, 0.82), **kw):
        m, rc = LP.use(lid)
        atlas = LP.LABELS[lid]["atlas"]
        prof = [(0, 0.003), (r0 * 0.8, 0.003), (r0 * 0.85, 0), (r0, 0), (r1, h - 0.004), (r1 + 0.004, h - 0.003), (r1 + 0.004, h), (0, h + 0.001)]
        return T.lathe(prof, at, m, seg=seg, rot=rot, part=part, flat=_sw(foil, 0.7, atlas), bands=[(0.0, h - 0.004, rc)], name="cup")
    return fn


def _box(w, d, h):
    def fn(lid, at, rot, seg, part, side=0.25, **kw):
        m, _ = LP.use(lid)
        f, b, s = parts_of(lid, side)
        e = LP.sub(s, 0.02, 0.02, 0.1, 0.06)
        return T.mapped_box((w, d, h), (at[0], at[1], at[2] + h / 2), m, dict(front=f, back=b, left=s, right=s, top=e, bottom=e),
                            bevel=min(0.0015, d * 0.2), rot=rot, part=part, name="box")
    return fn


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


def _bag(w, h, d, crimp=0.035, stand=True):
    """Pillow bag: inflated middle, flat crimped seams at top and bottom, pinched sides."""
    def fn(lid, at, rot, seg, part, side=0.25, **kw):
        m, _ = LP.use(lid)
        fr, bk, _s = parts_of(lid, side)
        nx = 6 if seg <= 12 else 10
        ny = 8 if seg <= 12 else 14
        rng = np.random.default_rng(sum(ord(c) for c in lid))
        bm = bmesh.new()
        uv = T._uv(bm)
        bump = rng.normal(0, 1, (ny + 1, nx + 1))
        for sgn, rect in ((-1, fr), (1, bk)):
            grid = []
            for j in range(ny + 1):
                row = []
                for i in range(nx + 1):
                    u, v = i / nx, j / ny
                    a, b = 2 * u - 1, 2 * v - 1
                    cz = crimp / h * 2
                    if abs(b) > 1 - cz:         # crimped seam
                        t = 0.0012
                    else:
                        bb = b / (1 - cz)
                        t = d / 2 * max(0.0, 1 - abs(a) ** 2.4) ** 0.6 * max(0.0, 1 - abs(bb) ** 2.2) ** 0.55
                        t = max(t, 0.0012) + bump[j, i] * d * 0.035 * (1 - abs(a)) * (1 - abs(bb))
                    x = a * w / 2 * (1 - 0.05 * (1 - abs(b)) * (1 - abs(a) ** 2))   # slight waist where the bag is full
                    row.append(bm.verts.new((x, sgn * t, v * h)))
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
        return T._emit("bag", bm, m, at, rot, part, lock=True)
    return fn


def _carton(w, d, h, gable=True):
    """Drinks carton: printed box, gable top with a screw cap (or a flat brick with a straw hole)."""
    def fn(lid, at, rot, seg, part, side=0.25, cap=(0.9, 0.9, 0.9), **kw):
        m, _ = LP.use(lid)
        f, b, s = parts_of(lid, side)
        atlas = LP.LABELS[lid]["atlas"]
        e = LP.sub(s, 0.02, 0.02, 0.1, 0.06)
        hb = h - (d * 0.42 if gable else 0)
        mk = T.mark()
        T.mapped_box((w, d, hb), (at[0], at[1], at[2] + hb / 2), m, dict(front=LP.sub(f, 0, 0, 1, hb / h), back=LP.sub(b, 0, 0, 1, hb / h),
                     left=LP.sub(s, 0, 0, 1, hb / h), right=LP.sub(s, 0, 0, 1, hb / h), top=e, bottom=e), bevel=0.0012, part=part, name="carton")
        if gable:
            bm = bmesh.new()
            uv = T._uv(bm)
            g = h - hb
            z0 = at[2] + hb - 0.0005
            v = [bm.verts.new(c) for c in ((-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0),
                                           (-w / 2, 0, g * 0.72), (w / 2, 0, g * 0.72), (-w / 2, -0.0008, g), (w / 2, -0.0008, g),
                                           (-w / 2, 0.0008, g), (w / 2, 0.0008, g))]
            def face(idx, rect, uvs):
                fa = bm.faces.new([v[i] for i in idx])
                for l, c in zip(fa.loops, uvs):
                    l[uv].uv = (rect[0] + (rect[2] - rect[0]) * c[0], rect[1] + (rect[3] - rect[1]) * c[1])
            top0 = hb / h
            face((0, 1, 5, 4), f, ((0, top0), (1, top0), (1, 1), (0, 1)))
            face((2, 3, 4, 5), b, ((0, top0), (1, top0), (1, 1), (0, 1)))
            face((3, 0, 4), s, ((0, top0), (1, top0), (0.5, 1)))
            face((1, 2, 5), s, ((0, top0), (1, top0), (0.5, 1)))
            face((4, 5, 7, 6), s, ((0, 0.9), (1, 0.9), (1, 1), (0, 1)))
            face((5, 4, 8, 9), s, ((0, 0.9), (1, 0.9), (1, 1), (0, 1)))
            face((6, 7, 9, 8), s, ((0, 0.9), (1, 0.9), (1, 0.92), (0, 0.92)))
            T._emit("gable", bm, m, (at[0], at[1], z0), (0, 0, 0), part, lock=True)
            cp = _sw(cap, 0.5, atlas)
            T.lathe([(0, 0), (0.014, 0), (0.014, 0.011), (0, 0.011)], (at[0] + w * 0.0, at[1] - d * 0.26, z0 + g * 0.30), m, seg=max(8, seg),
                    rot=(38, 0, 0), part=part, flat=cp, name="cap")
        obs = T.since(mk)
        if tuple(rot) != (0, 0, 0):
            T.move(obs, rot=rot, about=at)
        return obs
    return fn


def _wedge(w, d, h):
    """Sandwich wedge pack: triangular carton, printed front, lying on its long side."""
    def fn(lid, at, rot, seg, part, side=0.25, **kw):
        m, _ = LP.use(lid)
        f, b, s = parts_of(lid, side)
        bm = bmesh.new()
        uv = T._uv(bm)
        v = [bm.verts.new(c) for c in ((-w / 2, -d / 2, 0), (w / 2, -d / 2, 0), (w / 2, d / 2, 0), (-w / 2, d / 2, 0),
                                       (-w / 2, d / 2, h), (w / 2, d / 2, h))]
        def face(idx, rect, uvs):
            fa = bm.faces.new([v[i] for i in idx])
            for l, c in zip(fa.loops, uvs):
                l[uv].uv = (rect[0] + (rect[2] - rect[0]) * c[0], rect[1] + (rect[3] - rect[1]) * c[1])
        face((0, 1, 5, 4), f, ((0, 0), (1, 0), (1, 1), (0, 1)))            # sloping printed front
        face((2, 3, 4, 5), b, ((0, 0), (1, 0), (1, 1), (0, 1)))
        face((3, 2, 1, 0), s, ((0, 0), (1, 0), (1, 1), (0, 1)))
        face((3, 0, 4), s, ((0, 0), (1, 0), (0, 1)))
        face((1, 2, 5), s, ((0, 0), (1, 0), (1, 1)))
        return T._emit("wedge", bm, m, at, rot, part, lock=True)
    return fn


# PET and glass bottle profiles: (radius, z)
def _pet(r, h, neck=0.0135, capr=0.0155, caph=0.016):
    sh = h - caph - 0.012        # shoulder top
    return [(0, 0.004), (r * 0.5, 0.004), (r * 0.72, 0.0), (r * 0.94, 0.004), (r, 0.016), (r, h * 0.24), (r * 0.93, h * 0.27), (r, h * 0.30),
            (r, h * 0.62), (r * 0.96, h * 0.66), (r * 0.80, h * 0.76), (r * 0.52, h * 0.85), (neck, sh), (neck, h - caph - 0.003),
            (neck + 0.003, h - caph - 0.002), (neck + 0.003, h - caph), (capr, h - caph), (capr, h - 0.002), (capr - 0.002, h), (0, h)]


def _glass(r, h, neck, nh, capr=None, caph=0.008):
    """Glass bottle: body, shoulder, long neck, crown cap / screw cap."""
    capr = capr or neck + 0.0025
    bh = h - nh
    return [(0, 0.005), (r * 0.6, 0.005), (r * 0.8, 0.0), (r * 0.96, 0.003), (r, 0.014), (r, bh * 0.80), (r * 0.93, bh * 0.90), (r * 0.72, bh * 0.99),
            (neck * 1.5, bh + nh * 0.22), (neck * 1.08, bh + nh * 0.5), (neck, h - caph - 0.006), (neck + 0.002, h - caph - 0.004),
            (neck + 0.002, h - caph), (capr, h - caph), (capr, h - 0.002), (capr - 0.002, h), (0, h)]


SHAPES = {
    # id: (builder, (w, d, h))
    "pet05": (_bottle(_pet(0.0325, 0.215), (0.215 * 0.31, 0.215 * 0.61), 0.215 - 0.016), (0.065, 0.065, 0.215)),
    "pet15": (_bottle(_pet(0.046, 0.335), (0.335 * 0.31, 0.335 * 0.61), 0.335 - 0.016), (0.092, 0.092, 0.335)),
    "pet033": (_bottle(_pet(0.029, 0.17), (0.17 * 0.31, 0.17 * 0.61), 0.17 - 0.016), (0.058, 0.058, 0.17)),
    "beer033": (_bottle(_glass(0.030, 0.235, 0.0125, 0.085), (0.03, 0.115), 0.235 - 0.008), (0.06, 0.06, 0.235)),
    "wine075": (_bottle(_glass(0.0375, 0.305, 0.0135, 0.105, caph=0.03), (0.04, 0.15), 0.305 - 0.03), (0.075, 0.075, 0.305)),
    "spirit07": (_bottle(_glass(0.041, 0.27, 0.015, 0.07, caph=0.022), (0.035, 0.155), 0.27 - 0.022), (0.082, 0.082, 0.27)),
    "smoothie": (_bottle([(0, 0.003), (0.02, 0.003), (0.026, 0), (0.028, 0.006), (0.028, 0.105), (0.024, 0.118), (0.016, 0.126), (0.016, 0.13),
                          (0.019, 0.13), (0.019, 0.146), (0.017, 0.148), (0, 0.148)], (0.02, 0.1), 0.13), (0.056, 0.056, 0.148)),
    "can330": (_can(0.033, 0.115), (0.066, 0.066, 0.115)),
    "can250": (_can(0.0265, 0.134, 0.86), (0.053, 0.053, 0.134)),
    "can500": (_can(0.033, 0.168), (0.066, 0.066, 0.168)),
    "tin400": (_tin(0.0375, 0.11), (0.075, 0.075, 0.11)),
    "tin200": (_tin(0.0425, 0.042), (0.085, 0.085, 0.042)),
    "jar": (_jar(0.036, 0.115), (0.072, 0.072, 0.115)),
    "jar_tall": (_jar(0.031, 0.15), (0.062, 0.062, 0.15)),
    "noodle_cup": (_cup(0.034, 0.047, 0.108), (0.102, 0.102, 0.108)),
    "yoghurt": (_cup(0.026, 0.033, 0.075), (0.074, 0.074, 0.075)),
    "bag_chips": (_bag(0.19, 0.27, 0.075), (0.19, 0.075, 0.27)),
    "bag_small": (_bag(0.13, 0.18, 0.05, 0.025), (0.13, 0.05, 0.18)),
    "bag_sweets": (_bag(0.12, 0.19, 0.035, 0.03), (0.12, 0.035, 0.19)),
    "bag_coffee": (_bag(0.11, 0.24, 0.07, 0.04), (0.11, 0.07, 0.24)),
    "bag_flat": (_bag(0.16, 0.11, 0.03, 0.018, stand=False), (0.16, 0.11, 0.03)),
    "box_cereal": (_box(0.19, 0.065, 0.28), (0.19, 0.065, 0.28)),
    "box_tea": (_box(0.13, 0.065, 0.075), (0.13, 0.065, 0.075)),
    "box_biscuit": (_box(0.16, 0.05, 0.065), (0.16, 0.05, 0.065)),
    "box_small": (_box(0.075, 0.03, 0.11), (0.075, 0.03, 0.11)),
    "box_pack": (_box(0.056, 0.023, 0.088), (0.056, 0.023, 0.088)),
    "box_pizza": (_box(0.27, 0.035, 0.27), (0.27, 0.035, 0.27)),
    "bar": (_lying_box(0.155, 0.075, 0.011), (0.155, 0.075, 0.011)),
    "bar_small": (_lying_box(0.11, 0.035, 0.016), (0.11, 0.035, 0.016)),
    "bar_stand": (_box(0.075, 0.011, 0.155), (0.075, 0.011, 0.155)),
    "carton1l": (_carton(0.071, 0.071, 0.235), (0.071, 0.071, 0.235)),
    "carton05": (_carton(0.058, 0.058, 0.175), (0.058, 0.058, 0.175)),
    "brick025": (_carton(0.063, 0.04, 0.105, gable=False), (0.063, 0.04, 0.105)),
    "wedge": (_wedge(0.165, 0.075, 0.075), (0.165, 0.075, 0.075)),
}


def product(pid, shape, lid, name=None, **opts):
    PRODUCTS[pid] = dict(shape=shape, label=lid, opts=opts, size=SHAPES[shape][1], name=name or pid)
    atlas = LP.LABELS[lid]["atlas"]
    for c in DEFAULTS + [v for v in opts.values() if isinstance(v, tuple) and len(v) == 3]:
        LP.swatch(c, 0.7, atlas)
    return pid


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
