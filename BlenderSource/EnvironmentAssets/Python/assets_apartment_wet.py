"""
The player's flat: kitchenette and bathroom ("wet rooms").
Dated Swiss rental-flat fittings (white laminate fronts, enamel appliances, tiled bathroom), lived-in and a little
tired. Atlas: AptWet. Categories: apt_kitchen, apt_bathroom.
"""
import math
import bmesh
import numpy as np
from mathutils import Vector
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog

A = "AptWet"
WHITE, BLACK, CREAM = (0.95, 0.95, 0.93), (0.06, 0.06, 0.07), (0.93, 0.90, 0.80)
RED, BLUE, GREEN, YELLOW = (0.72, 0.10, 0.08), (0.10, 0.25, 0.55), (0.10, 0.42, 0.22), (0.92, 0.74, 0.12)
INK = (0.10, 0.12, 0.30)

# ================================================================================================ artwork

LP.label("aw_menu", 300, 424, [
    ("fill", CREAM), ("rect", 0, 0.80, 1, 0.20, RED), ("text", "PIZZA KURIER", 0.5, 0.935, 0.052, WHITE, "black"),
    ("text", "SEEBLICK", 0.5, 0.855, 0.06, YELLOW, "impact"), ("icon", "flame", 0.12, 0.89, 0.09, YELLOW),
    ("text", "Hauslieferung bis 23 Uhr", 0.5, 0.765, 0.022, BLACK, "regular"),
    ("text", "1  Margherita", 0.08, 0.70, 0.024, BLACK, "bold", "l"), ("text", "14.50", 0.92, 0.70, 0.024, BLACK, "bold", "r"),
    ("text", "2  Prosciutto", 0.08, 0.65, 0.024, BLACK, "bold", "l"), ("text", "17.00", 0.92, 0.65, 0.024, BLACK, "bold", "r"),
    ("text", "3  Funghi", 0.08, 0.60, 0.024, BLACK, "bold", "l"), ("text", "16.50", 0.92, 0.60, 0.024, BLACK, "bold", "r"),
    ("text", "4  Diavola", 0.08, 0.55, 0.024, BLACK, "bold", "l"), ("text", "18.00", 0.92, 0.55, 0.024, BLACK, "bold", "r"),
    ("text", "5  Quattro Stagioni", 0.08, 0.50, 0.024, BLACK, "bold", "l"), ("text", "19.50", 0.92, 0.50, 0.024, BLACK, "bold", "r"),
    ("text", "6  Calzone", 0.08, 0.45, 0.024, BLACK, "bold", "l"), ("text", "18.50", 0.92, 0.45, 0.024, BLACK, "bold", "r"),
    ("line", 0.08, 0.41, 0.92, 0.41, 0.004, RED),
    ("text", "Kebab im Taschenbrot", 0.08, 0.37, 0.022, BLACK, "regular", "l"), ("text", "11.00", 0.92, 0.37, 0.022, BLACK, "regular", "r"),
    ("text", "Pommes frites", 0.08, 0.33, 0.022, BLACK, "regular", "l"), ("text", "7.50", 0.92, 0.33, 0.022, BLACK, "regular", "r"),
    ("text", "Tiramisu", 0.08, 0.29, 0.022, BLACK, "regular", "l"), ("text", "6.50", 0.92, 0.29, 0.022, BLACK, "regular", "r"),
    ("rect", 0.06, 0.10, 0.88, 0.13, GREEN, 0.02), ("text", "041 555 01 42", 0.5, 0.165, 0.05, WHITE, "black"),
    ("text", "Küssnacht am Rigi  -  Mo Ruhetag", 0.5, 0.05, 0.02, BLACK, "regular"),
    ("ellipse", 0.80, 0.24, 0.07, 0.05, (0.75, 0.62, 0.40)),
], smooth=0.25, atlas=A)

LP.label("aw_list", 220, 320, [
    ("fill", (0.96, 0.93, 0.62)),
    ("text", "Einkaufen", 0.5, 0.90, 0.07, INK, "hand"), ("line", 0.2, 0.845, 0.8, 0.84, 0.006, INK),
    ("text", "Milch", 0.12, 0.76, 0.055, INK, "hand", "l"), ("text", "Brot", 0.12, 0.665, 0.055, INK, "hand", "l"),
    ("text", "Kaffee !!", 0.12, 0.57, 0.06, INK, "hand", "l"), ("text", "WC-Papier", 0.12, 0.475, 0.055, INK, "hand", "l"),
    ("text", "Abwaschmittel", 0.12, 0.38, 0.05, INK, "hand", "l"), ("text", "Batterien (Lampe)", 0.12, 0.285, 0.048, INK, "hand", "l"),
    ("text", "Schlaftabl. ?", 0.12, 0.19, 0.052, (0.55, 0.10, 0.10), "hand", "l"),
    ("line", 0.10, 0.765, 0.42, 0.75, 0.007, INK), ("line", 0.10, 0.67, 0.36, 0.66, 0.007, INK),
    ("text", "Miete bis 5. !", 0.5, 0.075, 0.05, (0.55, 0.10, 0.10), "hand"),
], smooth=0.15, atlas=A)

_clock = [("fill", (0.94, 0.93, 0.88)), ("circle", 0.5, 0.5, 0.49, (0.96, 0.95, 0.91))]
for _i in range(60):
    _a = math.radians(_i * 6)
    _r0 = 0.40 if _i % 5 == 0 else 0.435
    _clock.append(("line", 0.5 + math.sin(_a) * _r0, 0.5 + math.cos(_a) * _r0, 0.5 + math.sin(_a) * 0.46, 0.5 + math.cos(_a) * 0.46,
                   0.016 if _i % 5 == 0 else 0.006, BLACK))
for _i in range(1, 13):
    _a = math.radians(_i * 30)
    _clock.append(("text", str(_i), 0.5 + math.sin(_a) * 0.33, 0.5 + math.cos(_a) * 0.33, 0.085, BLACK, "bold"))
_clock += [("text", "QUARZ", 0.5, 0.33, 0.03, (0.4, 0.4, 0.4), "regular"), ("text", "Hasler & Söhne", 0.5, 0.68, 0.032, (0.3, 0.3, 0.3), "serif")]
LP.label("aw_clock", 256, 256, _clock, smooth=0.3, atlas=A)

SPICES = (("PAPRIKA", (0.62, 0.14, 0.05)), ("CURRY", (0.80, 0.58, 0.10)), ("PFEFFER", (0.12, 0.10, 0.09)), ("OREGANO", (0.28, 0.36, 0.16)),
          ("ZIMT", (0.45, 0.25, 0.12)), ("MUSKAT", (0.50, 0.36, 0.22)), ("SALZ", (0.92, 0.92, 0.90)), ("CHILI", (0.70, 0.10, 0.04)),
          ("KÜMMEL", (0.40, 0.30, 0.16)), ("BASILIKUM", (0.20, 0.34, 0.14)))
for _n, _c in SPICES:
    LP.label("aw_spice_" + _n.lower(), 128, 72, [("fill", CREAM), ("rect", 0, 0, 1, 0.2, _c), ("rect", 0, 0.8, 1, 0.2, _c),
                                                  ("text", _n, 0.5, 0.5, 0.30, BLACK, "cond")], smooth=0.3, atlas=A)

LP.label("aw_dishsoap", 150, 190, [
    ("fill", (0.95, 0.90, 0.20)), ("ellipse", 0.5, 0.60, 0.44, 0.26, GREEN), ("text", "GLANZ", 0.5, 0.60, 0.17, WHITE, "black"),
    ("icon", "citrus", 0.5, 0.25, 0.30, (0.98, 0.85, 0.15), (0.99, 0.96, 0.6)), ("text", "Zitrone", 0.5, 0.88, 0.09, GREEN, "script"),
    ("text", "Abwaschmittel 500 ml", 0.5, 0.06, 0.05, BLACK, "regular")], smooth=0.5, atlas=A)

LP.label("aw_mug", 420, 130, [
    ("fill", (0.90, 0.72, 0.14)), ("icon", "mountain", 0.5, 0.52, 0.80, (0.25, 0.20, 0.12), WHITE),
    ("text", "RIGI", 0.5, 0.30, 0.34, (0.20, 0.14, 0.06), "black"), ("text", "1798 m ü. M.", 0.5, 0.09, 0.11, (0.20, 0.14, 0.06), "bold"),
    ("text", "Königin der Berge", 0.17, 0.5, 0.10, (0.35, 0.25, 0.08), "script"),
    ("text", "Gruss vom Vierwaldstättersee", 0.83, 0.5, 0.075, (0.35, 0.25, 0.08), "script")], smooth=0.75, atlas=A)

LP.label("aw_cooker", 512, 72, [
    ("fill", (0.90, 0.90, 0.88)), ("line", 0.02, 0.12, 0.98, 0.12, 0.03, (0.55, 0.50, 0.42)),
] + [e for i in range(5) for e in (
    ("circle", 0.12 + i * 0.165, 0.55, 0.36, (0.80, 0.80, 0.77)),
    ("text", "0", 0.12 + i * 0.165, 0.93, 0.14, BLACK, "bold"), ("text", "1", 0.12 + i * 0.165 + 0.052, 0.72, 0.12, BLACK, "bold"),
    ("text", "2", 0.12 + i * 0.165 + 0.05, 0.30, 0.12, BLACK, "bold"), ("text", "3", 0.12 + i * 0.165 - 0.05, 0.30, 0.12, BLACK, "bold"),
    ("text", "4", 0.12 + i * 0.165 - 0.052, 0.72, 0.12, BLACK, "bold"))] + [
    ("text", "ALPINA", 0.91, 0.62, 0.20, (0.45, 0.10, 0.08), "serif"), ("text", "Elektroherd", 0.91, 0.34, 0.11, BLACK, "regular")],
    smooth=0.55, atlas=A)

LP.label("aw_mw", 110, 256, [
    ("fill", (0.14, 0.14, 0.15)), ("text", "FIRNA", 0.5, 0.93, 0.045, WHITE, "bold"), ("text", "700 W", 0.5, 0.875, 0.028, (0.7, 0.7, 0.7), "regular"),
    ("circle", 0.5, 0.66, 0.15, (0.22, 0.22, 0.23)), ("text", "Leistung", 0.5, 0.80, 0.028, WHITE, "regular"),
    ("text", "min", 0.82, 0.66, 0.022, WHITE, "regular"), ("text", "max", 0.18, 0.66, 0.022, WHITE, "regular"),
    ("circle", 0.5, 0.33, 0.15, (0.22, 0.22, 0.23)), ("text", "Zeit", 0.5, 0.47, 0.028, WHITE, "regular"),
    ("text", "0", 0.5, 0.19, 0.022, WHITE, "regular"), ("text", "10", 0.85, 0.33, 0.022, WHITE, "regular"), ("text", "20", 0.15, 0.33, 0.022, WHITE, "regular"),
    ("rect", 0.15, 0.03, 0.7, 0.09, (0.30, 0.30, 0.31), 0.01)], smooth=0.6, atlas=A)

LP.label("aw_fridge_badge", 160, 40, [("fill", (0.72, 0.73, 0.74)), ("text", "GLETSCH", 0.5, 0.5, 0.5, (0.10, 0.20, 0.45), "black")],
         smooth=0.7, atlas=A)


# ================================================================================================ helpers

def lam():
    return M.paint("AptWetFrontWhite", (0.84, 0.82, 0.76), rough=0.34)


def appl():
    return M.paint("AptWetApplianceWhite", (0.83, 0.83, 0.79), rough=0.25)


def worktop():
    return M.paint("AptWetWorktop", (0.70, 0.66, 0.57), rough=0.32, tex="stone", tile=0.8, nstr=1.0)


def cut(target, cutter):
    """T.cut, but the cut faces get the target's material (a material-less cutter leaves faces without one)."""
    if not cutter.data.materials:
        cutter.data.materials.append(target.data.materials[0])
    return T.cut(target, cutter)


def rz(p, a):
    c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
    return (p[0] * c - p[1] * s, p[0] * s + p[1] * c, p[2])


def add(a, b):
    return (a[0] + b[0], a[1] + b[1], a[2] + b[2])


def lumpy(ob, amp, freq=9.0, seed=0.0, vertical=0.0):
    """Irregular bulges on a lathe-like piece (bags, fruit, cloth lumps)."""
    for v in ob.data.vertices:
        c = v.co
        n = math.sin(c.x * freq + seed) * math.cos(c.y * freq * 1.3 + seed * 2) + 0.7 * math.sin(c.z * freq * 1.7 + seed * 3)
        r = math.hypot(c.x, c.y)
        if r > 1e-6:
            c.x += c.x / r * amp * n
            c.y += c.y / r * amp * n
        c.z += vertical * amp * math.sin(c.x * freq * 1.1 + c.y * freq + seed)
    return ob


def disc_label(r, at, lid, rot=(0, 0, 0), seg=32, part="main"):
    """Round printed face in the XZ plane facing -Y, planar atlas UVs."""
    m, (u0, v0, u1, v1) = LP.use(lid)
    bm = bmesh.new()
    uv = T._uv(bm)
    vs = [bm.verts.new((r * math.cos(2 * math.pi * i / seg), 0, r * math.sin(2 * math.pi * i / seg))) for i in range(seg)]
    f = bm.faces.new(vs)
    for l in f.loops:
        l[uv].uv = (u0 + (u1 - u0) * (l.vert.co.x / r * 0.5 + 0.5), v0 + (v1 - v0) * (l.vert.co.z / r * 0.5 + 0.5))
    return T._emit("disc", bm, m, at, rot, part, lock=True)


def cloth(fn, mat, res=(16, 20), thickness=0.004, at=(0, 0, 0), rot=(0, 0, 0), part="main", bands=None):
    """Cloth from fn(U, V) -> absolute (x, y, z), U and V in 0..1. bands = [(u0, u1, material)] makes woven stripes."""
    out = []
    for u0, u1, m in (bands or [(0.0, 1.0, mat)]):
        n = max(2, int(round(res[0] * (u1 - u0))))
        out.append(T.sheet(0, 0, lambda u, v, u0=u0, u1=u1: fn(u0 + (u + 1) / 2 * (u1 - u0), (v + 1) / 2), at, m or mat, res=(n, res[1]),
                           thickness=thickness, rot=rot, part=part, name="cloth"))
    return out


def over_rail(w, lb, lf, rr, top, x0=0.0, y0=0.0, folds=5.0, amp=0.006, seed=0.0, skew=0.0):
    """fn for cloth hanging over a rail of radius rr whose axis runs along X at (y0, top): lb behind, lf in front."""
    total = lb + math.pi * rr + lf

    def fn(U, V):
        t = V * total
        x = x0 + (U - 0.5) * w
        if t < lb:
            y, z, d = rr, top - (lb - t), lb - t
        elif t < lb + math.pi * rr:
            a = (t - lb) / rr
            y, z, d = rr * math.cos(a), top + rr * math.sin(a), 0.0
        else:
            d = t - lb - math.pi * rr
            y, z = -rr, top - d
        k = min(1.0, d * 6)
        side = 1 if y > 0 else -1
        y += side * k * amp * (1 + math.sin(U * folds * math.pi + seed + side)) + side * 0.002
        x += skew * d * (1 if side < 0 else -0.5) + k * 0.004 * math.sin(d * 9 + seed)
        return (x, y0 + y, z)
    return fn


def label_band(r, z0, z1, at, lid, seg=14, scale=(1, 1, 1), rot=(0, 0, 0), part="main", sweep=1.0):
    m, rc = LP.use(lid)
    return T.lathe([(r + 0.0006, z0), (r + 0.0006, z1)], at, m, seg=seg, uvrect=rc, scale=scale, rot=rot, part=part, usweep=sweep, name="label")


def plate(at, r=0.13, mat=None, rot=(0, 0, 0), part="main", seg=20):
    return T.lathe([(0, 0), (r * 0.55, 0), (r * 0.62, 0.004), (r, 0.02), (r, 0.023), (r * 0.6, 0.008), (r * 0.5, 0.005), (0, 0.005)], at,
                   mat or M("Ceramic"), seg=seg, rot=rot, part=part, name="plate")


def bowl(at, r=0.075, h=0.065, mat=None, rot=(0, 0, 0), part="main", seg=18):
    return T.lathe([(0, 0), (r * 0.45, 0), (r * 0.5, 0.004), (r * 0.9, h * 0.6), (r, h), (r - 0.004, h), (r * 0.86, h * 0.6), (r * 0.45, 0.008), (0, 0.008)],
                   at, mat or M("Ceramic"), seg=seg, rot=rot, part=part, name="bowl")


def glass(at, r=0.033, h=0.12, rot=(0, 0, 0), part="main", seg=14, mat=None):
    return T.lathe([(0, 0), (r * 0.85, 0), (r, h), (r - 0.002, h), (r * 0.85 - 0.002, 0.008), (0, 0.008)], at, mat or M("GlassClear"), seg=seg,
                   rot=rot, part=part, name="glass")


def mug(at, mat=None, r=0.04, h=0.095, ha=0, part="main", seg=18, lid=None):
    mat = mat or M("Ceramic")
    T.lathe([(0, 0), (r * 0.9, 0), (r, 0.006), (r, h), (r - 0.004, h), (r - 0.004, 0.008), (0, 0.008)], at, mat, seg=seg, part=part, name="mug")
    pts = [(r - 0.003, 0, h * 0.82), (r + 0.022, 0, h * 0.84), (r + 0.03, 0, h * 0.5), (r + 0.022, 0, h * 0.2), (r - 0.003, 0, h * 0.22)]
    T.tube([rz(p, ha) for p in pts], 0.0055, at, mat, seg=6, part=part, name="mug_handle")
    if lid:
        label_band(r, h * 0.12, h * 0.9, at, lid, seg=seg, part=part)


def cutlery(kind, at, rot=(0, 0, 0), part="main"):
    """Knife / fork / spoon built along +Z (handle end at the origin, 0.19 long), then rotated and placed."""
    st = M("SteelBrushed")
    mk = T.mark()
    T.box((0.011, 0.003, 0.10), (0, 0, 0.05), st, bevel=0.001, seg=1, part=part, name="cutlery")
    if kind == "knife":
        T.box((0.016, 0.0018, 0.095), (0.002, 0, 0.145), st, bevel=0.0006, seg=1, part=part, name="cutlery")
    else:
        T.box((0.006, 0.003, 0.035), (0, 0, 0.115), st, bevel=0.001, seg=1, part=part, name="cutlery")
        if kind == "fork":
            T.box((0.02, 0.002, 0.018), (0, 0, 0.14), st, bevel=0.0006, seg=1, part=part, name="cutlery")
            for i in range(4):
                T.box((0.0032, 0.002, 0.042), (-0.0084 + i * 0.0056, 0, 0.168), st, bevel=0.0005, seg=1, part=part, name="cutlery")
        else:
            s = [(0, -1), (0.5, -0.87), (0.87, -0.5), (1, 0), (0.87, 0.5), (0.5, 0.87), (0, 1)]
            T.lathe(s, (0, 0, 0.16), st, seg=8, scale=(0.017, 0.004, 0.027), part=part, name="cutlery")
    obs = T.since(mk)
    T.move(obs, rot=rot)
    T.move(obs, by=at)
    return obs


def carcass(W, D, H, z0, yc, mat, top=True, shelves=(), t=0.018):
    for sx in (-1, 1):
        T.box((t, D, H), (sx * (W / 2 - t / 2), yc, z0 + H / 2), mat, bevel=0.0015)
    T.box((W - 2 * t, D, t), (0, yc, z0 + t / 2), mat, bevel=0.0015)
    if top:
        T.box((W - 2 * t, D, t), (0, yc, z0 + H - t / 2), mat, bevel=0.0015)
    T.box((W - 2 * t, 0.006, H - 0.002), (0, yc + D / 2 - 0.005, z0 + H / 2), mat, bevel=0.001)
    for z in shelves:
        T.box((W - 2 * t - 0.002, D - 0.04, t), (0, yc + 0.012, z), mat, bevel=0.0015)


def door(W, H, c, mat, part, hinge="l", angle=105, t=0.018, hz=None, handle=True):
    x, y, z = c
    sg = 1 if hinge == "r" else -1
    hx = x + sg * W / 2
    T.part(part, (hx, y, z), (0, 0, 1), angle=angle * sg)
    T.box((W - 0.004, t, H - 0.004), c, mat, bevel=0.002, part=part, name="door")
    if handle:
        hz = z + H / 2 - 0.11 if hz is None else hz
        px = x - sg * (W / 2 - 0.035)
        T.cyl(0.006, 0.13, (px, y - t / 2 - 0.027, hz), M("Aluminium"), seg=10, bevel=0.002, part=part)
        for dz in (-0.048, 0.048):
            T.cyl(0.0045, 0.027, (px, y - t / 2 - 0.0135, hz + dz), M("Aluminium"), seg=8, axis='y', bevel=0.0005, part=part)
    for dz in (-H / 2 + 0.09, H / 2 - 0.09):
        T.cyl(0.017, 0.012, (hx - sg * 0.035, y + t / 2 + 0.006, z + dz), M("ZincShelf"), seg=10, axis='y', bevel=0.001, part=part)


def base_unit(W, top=True, shelves=(0.50,), worktop=True):
    """Body of a 0.90 m high base unit: carcass, recessed plinth, worktop with front overhang."""
    carcass(W, 0.58, 0.72, 0.14, 0.01, lam(), top=top, shelves=shelves)
    T.box((W, 0.016, 0.14), (0, -0.225, 0.07), M("PlasticDark"), bevel=0.002)
    for sx in (-1, 1):
        T.box((0.016, 0.45, 0.14), (sx * (W / 2 - 0.03), 0.0, 0.07), M("PlasticDark"), bevel=0.002)
    if worktop:
        T.box((W, 0.62, 0.038), (0, -0.01, 0.881), worktop(), bevel=0.006, seg=3)
        T.box((W, 0.014, 0.05), (0, 0.293, 0.925), worktop(), bevel=0.004)          # upstand at the wall


def mixer_tap(at, reach=0.17, rise=0.19, part="lever", yaw=0, main="main"):
    """Single-lever mixer: `at` = middle of the base on the deck. The lever is a movable part."""
    x, y, z = at
    ch = M("Chrome")
    T.cyl(0.026, 0.01, (x, y, z + 0.005), ch, seg=18, bevel=0.002, part=main)
    T.cyl(0.019, 0.075, (x, y, z + 0.045), ch, seg=16, bevel=0.003, part=main)
    pts = [(0, 0, 0.05), (0, 0, rise - 0.03), (0, -0.035, rise + 0.02), (0, -reach * 0.65, rise + 0.025), (0, -reach * 0.95, rise - 0.005), (0, -reach, rise - 0.04)]
    T.tube([add(at, rz(p, yaw)) for p in pts], 0.0105, (0, 0, 0), ch, seg=10, part=main)
    T.cyl(0.0125, 0.014, add(at, rz((0, -reach, rise - 0.045), yaw)), ch, seg=12, bevel=0.002, part=main)
    T.part(part, (x, y, z + 0.085), (1, 0, 0), angle=-28)
    T.cyl(0.021, 0.03, (x, y, z + 0.095), ch, seg=16, bevel=0.006, part=part)
    T.box((0.016, 0.085, 0.009), (x, y - 0.045, z + 0.112), ch, bevel=0.004, rot=(-8, 0, 0), part=part)
    T.cyl(0.004, 0.002, (x, y - 0.0215, z + 0.097), M("PlasticRed"), seg=8, axis='y', bevel=0, part=part)


# ================================================================================================ kitchen units

@asset("kitchen_base_cabinet", "apt_kitchen", "Kitchen base unit 0.6 m, white laminate door, worktop", dims=(0.60, 0.632, 0.95), collider="box",
       interact="door opens on the left hinge (part door, -105 deg)", notes="worktop at 0.90 m, upstand to 0.95 m; back to the wall")
def kitchen_base_cabinet():
    base_unit(0.60)
    door(0.60, 0.72, (0, -0.289, 0.50), lam(), "door", "l")
    # what lives in there: pots, a salad bowl, a bag of bags
    st = M("SteelBrushed")
    T.lathe([(0, 0), (0.10, 0), (0.105, 0.004), (0.105, 0.11), (0.101, 0.11), (0.101, 0.006), (0, 0.006)], (-0.12, 0.05, 0.158), st, seg=20)
    for sx in (-1, 1):
        T.box((0.03, 0.02, 0.006), (-0.12 + sx * 0.118, 0.05, 0.255), M("PlasticBlack"), bevel=0.002)
    T.lathe([(0, 0), (0.08, 0), (0.084, 0.004), (0.084, 0.07), (0.08, 0.07), (0.08, 0.006), (0, 0.006)], (-0.12, 0.05, 0.166), st, seg=18)
    bowl((0.14, 0.0, 0.158), r=0.11, h=0.09, mat=M.plastic("AptWetBowlOrange", (0.80, 0.42, 0.10)))
    lumpy(T.soft((0.24, 0.20, 0.13), (0.12, 0.08, 0.575), M.plastic("AptWetBagWhite", (0.86, 0.86, 0.84), rough=0.3), puff=0.9, wrinkle=0.012, seed=3,
                 pinch=0.9), 0.004, 40, 1.0)
    T.box((0.20, 0.28, 0.035), (-0.12, 0.0, 0.527), M("WoodPine"), bevel=0.003)                      # baking tin / board
    T.box((0.19, 0.27, 0.03), (-0.12, 0.0, 0.56), M("SteelDark"), bevel=0.004)


@asset("kitchen_drawer_unit", "apt_kitchen", "Kitchen drawer base unit 0.3 m, three drawers", dims=(0.30, 0.632, 0.95), collider="box", maxmats=16,
       interact="drawers slide 0.40 m (parts drawer1 top .. drawer3 bottom); cutlery tray in drawer1")
def kitchen_drawer_unit():
    W = 0.30
    base_unit(W, shelves=())
    white = M("LaminateWhite")
    zs = ((0.79, 0.14), (0.595, 0.25), (0.31, 0.32))
    for i, (zc, h) in enumerate(zs):
        p = f"drawer{i + 1}"
        T.part(p, (0, -0.289, zc), slide=(0, -0.40, 0))
        T.box((W - 0.004, 0.018, h - 0.004), (0, -0.289, zc), lam(), bevel=0.002, part=p)
        T.cyl(0.006, 0.13, (0, -0.325, zc + 0.02), M("Aluminium"), seg=10, axis='x', bevel=0.002, part=p)
        for sx in (-0.048, 0.048):
            T.cyl(0.0045, 0.027, (sx, -0.3115, zc + 0.02), M("Aluminium"), seg=8, axis='y', bevel=0.0005, part=p)
        bh = h - 0.06
        zb = zc - h / 2 + 0.02
        T.box((0.25, 0.49, 0.008), (0, -0.035, zb + 0.004), white, bevel=0.001, part=p)
        for sx in (-1, 1):
            T.box((0.012, 0.49, bh), (sx * 0.119, -0.035, zb + bh / 2), white, bevel=0.0015, part=p)
            T.box((0.006, 0.45, 0.012), (sx * 0.128, -0.02, zb + 0.03), M("ZincShelf"), bevel=0.001, part=p)       # runner
        T.box((0.226, 0.012, bh), (0, 0.204, zb + bh / 2), white, bevel=0.0015, part=p)
        zf = zb + 0.008
        if i == 0:      # cutlery tray
            g = M("PlasticGrey")
            T.box((0.222, 0.36, 0.003), (0, -0.09, zf + 0.0015), g, bevel=0.001, part=p)
            T.frame((0.222, 0.36), 0.004, 0.035, (0, -0.09, zf + 0.0175), g, bevel=0.001, rot=(90, 0, 0), part=p)
            for dx in (-0.037, 0.037):
                T.box((0.003, 0.352, 0.03), (dx, -0.09, zf + 0.016), g, bevel=0.001, part=p)
            rng = np.random.default_rng(2)
            for k, kind in enumerate(("knife", "fork", "spoon")):
                for j in range(4):
                    cutlery(kind, (-0.074 + k * 0.074 + rng.uniform(-0.012, 0.012), -0.20 + rng.uniform(-0.02, 0.02), zf + 0.006 + j * 0.004),
                            (-90, 0, rng.uniform(-6, 6)), part=p)
            T.box((0.22, 0.09, 0.03), (0, 0.145, zf + 0.015), M("Cardboard"), bevel=0.002, part=p)                 # box of matches / candles
        elif i == 1:    # tea towels, foil
            T.soft((0.20, 0.24, 0.05), (0, -0.13, zf + 0.026), M.fabric("AptWetTeaTowel", (0.80, 0.78, 0.70)), puff=0.3, wrinkle=0.003, seed=4, pinch=0.3, part=p)
            T.soft((0.19, 0.22, 0.04), (0.005, -0.125, zf + 0.07), M("FabricRed"), puff=0.3, wrinkle=0.003, seed=6, pinch=0.3, part=p)
            T.box((0.05, 0.22, 0.05), (-0.07, 0.08, zf + 0.025), M("PaintBlue"), bevel=0.003, part=p)
            T.box((0.05, 0.22, 0.05), (0.0, 0.08, zf + 0.025), M("PaintRed"), bevel=0.003, part=p)
        else:           # the drawer of everything: bags, tape, a torch
            lumpy(T.soft((0.21, 0.30, 0.12), (0, -0.10, zf + 0.06), M.plastic("AptWetBagWhite", (0.86, 0.86, 0.84), rough=0.3), puff=0.9, wrinkle=0.014,
                         seed=9, pinch=0.9, part=p), 0.004, 40, 2.0)
            T.cyl(0.02, 0.15, (0.03, 0.13, zf + 0.02), M("PaintYellow"), seg=12, axis='x', bevel=0.003, part=p)
            T.cyl(0.026, 0.03, (-0.06, 0.13, zf + 0.026), M("PlasticBlack"), seg=12, axis='x', bevel=0.003, part=p)


@asset("kitchen_sink_unit", "apt_kitchen", "Sink unit 0.8 m: stainless top with bowl and drainer, mixer tap, two doors", dims=(0.80, 0.632, 1.155),
       tol=0.06, collider="box", budget=9000, maxmats=13,
       interact="tap lever (part lever, tilts -28 deg about X); doors (parts door_l -105 deg, door_r +105 deg)",
       notes="bowl 0.34 x 0.40 x 0.16 deep on the left, its floor is at z = 0.735; spout ends over the bowl at about (-0.18, 0.06, 1.05)")
def kitchen_sink_unit():
    W = 0.80
    st = M("SteelBrushed")
    base_unit(W, top=False, shelves=(), worktop=False)
    T.box((0.018, 0.56, 0.70), (0, 0.02, 0.50), lam(), bevel=0.0015)                              # centre post
    door(0.40, 0.72, (-0.20, -0.289, 0.50), lam(), "door_l", "l")
    door(0.40, 0.72, (0.20, -0.289, 0.50), lam(), "door_r", "r")
    bx, by = -0.19, -0.03
    slab = T.box((W, 0.62, 0.03), (0, -0.01, 0.885), st, bevel=0.005, seg=2)
    cut(slab, T.cutter_box((0.34, 0.40, 0.2), (bx, by, 0.885)))
    tub = T.box((0.36, 0.42, 0.175), (bx, by, 0.8125), st, bevel=0.03, seg=3, name="bowl")
    cut(tub, T.box((0.34, 0.40, 0.40), (bx, by, 0.935), None, bevel=0.035, seg=3, name="cutter"))
    T.frame((W, 0.62), 0.012, 0.005, (0, -0.01, 0.9015), st, bevel=0.002, rot=(90, 0, 0))             # raised spill rim
    T.box((W, 0.014, 0.055), (0, 0.293, 0.927), st, bevel=0.004)                                    # upstand
    for i in range(8):                                                                             # drainer ribs
        T.box((0.33, 0.007, 0.004), (0.20, -0.235 + i * 0.052, 0.9015), st, bevel=0.0015, seg=1, name="rib")
    T.cyl(0.03, 0.004, (bx, by, 0.737), M("Chrome"), seg=18, bevel=0.001)
    T.cyl(0.02, 0.005, (bx, by, 0.7375), M("PlasticBlack"), seg=14, bevel=0.001)
    for a in range(0, 180, 45):
        T.box((0.038, 0.004, 0.003), (bx, by, 0.740), M("Chrome"), bevel=0.0005, seg=1, rot=(0, 0, a))
    T.cyl(0.014, 0.004, (bx, by + 0.199, 0.85), M("Chrome"), seg=12, axis='y', bevel=0.001)        # overflow
    mixer_tap((bx + 0.10, 0.235, 0.90), reach=0.19, rise=0.20, yaw=-18)
    # trap and supply hoses under the bowl, chipboard floor with a water stain
    g = M("PlasticLight")
    T.cyl(0.022, 0.07, (bx, by, 0.69), g, seg=12, bevel=0.003)
    T.tube([(bx, by, 0.66), (bx, by, 0.60), (bx + 0.03, by + 0.05, 0.57), (bx + 0.04, by + 0.12, 0.60), (bx + 0.04, by + 0.20, 0.62), (bx + 0.04, by + 0.31, 0.62)],
           0.02, (0, 0, 0), g, seg=10)
    T.cyl(0.027, 0.03, (bx, by, 0.615), g, seg=12, bevel=0.003)
    for dx, m in ((0.07, "PlasticRed"), (0.13, "PlasticBlue")):
        T.tube([(bx + 0.10, 0.235, 0.88), (bx + dx, 0.25, 0.70), (bx + dx, 0.27, 0.45), (bx + dx, 0.285, 0.40)], 0.006, (0, 0, 0), M("ZincShelf"), seg=6)
        T.cyl(0.011, 0.02, (bx + dx, 0.285, 0.39), M(m), seg=8, axis='y', bevel=0.002)
    T.cyl(0.11, 0.0012, (0.16, 0.02, 0.1586), M.paint("AptWetWaterStain", (0.62, 0.56, 0.44), rough=0.7), seg=14, bevel=0)


def crockery_shelf(z, y, part="main"):
    for i in range(4):
        plate((-0.12, y, z + i * 0.008), 0.115, part=part)
    for i in range(2):
        bowl((0.02, y + 0.03, z + i * 0.022), 0.065, 0.055, part=part)
    for dx, dy in ((0.13, 0.05), (0.19, 0.03), (0.15, -0.04)):
        glass((dx, y + dy, z), 0.03, 0.11, part=part, seg=12)


@asset("kitchen_wall_cabinet", "apt_kitchen", "Kitchen wall cabinet 0.55 m with crockery", dims=(0.55, 0.375, 0.70), wall=True, collider="box",
       interact="door opens on the left hinge (part door, -105 deg); crockery inside", budget=9000,
       notes="z = 0 is the bottom edge; mount at 1.55 m (0.65 m above the worktop). Two side by side replace the 1.1 m upper run")
def kitchen_wall_cabinet():
    W = 0.55
    carcass(W, 0.32, 0.70, 0.0, -0.16, lam(), shelves=(0.24, 0.47))
    door(W, 0.70, (0, -0.33, 0.35), lam(), "door", "l", hz=0.11)
    crockery_shelf(0.018, -0.17)
    for i, (m, a) in enumerate((("Ceramic", 20), (None, 200), ("CeramicDark", 120))):
        mug((-0.16 + i * 0.105, -0.15, 0.249), M(m) if m else M.gloss("AptWetMugBlue", (0.12, 0.25, 0.45)), ha=a, seg=14)
    T.box((0.11, 0.07, 0.14), (0.17, -0.12, 0.319), M("Cardboard"), bevel=0.003)                    # tea / filter box
    PL.put("tea_box", (0.16, -0.21, 0.249), (0, 0, 8), seg=8)
    PL.put("instant_coffee_jar", (-0.17, -0.15, 0.479), seg=8)
    PL.put("pasta_bag", (0.0, -0.14, 0.479), (0, 0, -6), seg=8)
    PL.put("ravioli_tin", (0.16, -0.16, 0.479), seg=8)
    PL.put("ravioli_tin", (0.16, -0.16, 0.589), (0, 0, 40), seg=8)


# ================================================================================================ cooker, hood

@asset("cooker_freestanding", "apt_kitchen", "Free-standing electric cooker: four cast plates, oven with glass door", dims=(0.60, 0.645, 0.915),
       collider="box", budget=12000, maxmats=16,
       interact="oven door folds down (part oven_door, +88 deg about X at the bottom edge); knobs are parts knob1..knob5 (turn about Y)",
       notes="hob plates at z = 0.912: front-left (-0.14, -0.13), front-right (0.14, -0.13), rear-left (-0.14, 0.13), rear-right (0.14, 0.13)")
def cooker_freestanding():
    en, dark = appl(), M("CastIron")
    for sx in (-1, 1):
        T.box((0.02, 0.58, 0.84), (sx * 0.29, 0.01, 0.44), en, bevel=0.003)
        for sy in (-0.24, 0.26):
            T.cyl(0.018, 0.02, (sx * 0.26, sy, 0.01), M("PlasticBlack"), seg=10, bevel=0.003)
    T.box((0.56, 0.02, 0.84), (0, 0.29, 0.44), en, bevel=0.002)
    T.box((0.60, 0.60, 0.04), (0, 0.0, 0.88), en, bevel=0.008, seg=3)                                # hob top
    T.box((0.56, 0.56, 0.02), (0, 0.01, 0.155), en, bevel=0.002)
    T.box((0.596, 0.02, 0.125), (0, -0.289, 0.0825), en, bevel=0.004)                               # pan drawer front
    T.box((0.30, 0.012, 0.018), (0, -0.298, 0.125), M("PlasticDark"), bevel=0.004)
    # oven cavity (dark enamel), side rails, rack with a baking tray and yesterday's baking paper
    T.box((0.52, 0.004, 0.46), (0, 0.268, 0.395), dark, bevel=0.001)
    T.box((0.52, 0.52, 0.004), (0, 0.01, 0.167), dark, bevel=0.001)
    T.box((0.52, 0.52, 0.004), (0, 0.01, 0.625), dark, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.004, 0.52, 0.46), (sx * 0.268, 0.01, 0.395), dark, bevel=0.001)
        for z in (0.26, 0.36, 0.46, 0.54):
            T.box((0.008, 0.46, 0.006), (sx * 0.262, 0.01, z), M("SteelDark"), bevel=0.001, seg=1)
    T.cyl(0.02, 0.012, (0.20, 0.262, 0.58), M("LightWarm"), seg=10, axis='y', bevel=0.002)
    T.tube([(-0.25, -0.20, 0.468), (0.25, -0.20, 0.468), (0.25, 0.23, 0.468), (-0.25, 0.23, 0.468)], 0.004, (0, 0, 0), M("Chrome"), seg=6, closed=True, smooth=0)
    for i in range(11):
        T.tube([(-0.225 + i * 0.045, -0.20, 0.468), (-0.225 + i * 0.045, 0.23, 0.468)], 0.002, (0, 0, 0), M("Chrome"), seg=4, smooth=0)
    T.box((0.46, 0.37, 0.004), (0, 0.01, 0.368), M("SteelDark"), bevel=0.001)
    T.frame((0.47, 0.38), 0.006, 0.022, (0, 0.01, 0.377), M("SteelDark"), bevel=0.002, rot=(90, 0, 0))
    T.sheet(0.40, 0.33, lambda u, v: 0.004 * math.sin(u * 5 + v * 3) * (abs(u) ** 3), (0.01, 0.01, 0.372), M("PaperBrown"), res=(8, 6), thickness=0.0008)
    T.cyl(0.05, 0.0015, (0.06, 0.03, 0.3745), M.paint("AptWetBurnt", (0.16, 0.09, 0.04), rough=0.8), seg=10, bevel=0)
    # control panel with printed scale, five knobs, two pilot lamps
    T.box((0.596, 0.03, 0.11), (0, -0.285, 0.775), en, bevel=0.004)
    m, r = LP.use("aw_cooker")
    T.quad(0.56, 0.079, (0, -0.3003, 0.775), m, r)
    for i in range(5):
        p = f"knob{i + 1}"
        kx = -0.2176 + i * 0.0924
        T.part(p, (kx, -0.30, 0.782), (0, 1, 0), angle=270)
        T.cyl(0.019, 0.022, (kx, -0.312, 0.782), M("PlasticBlack"), seg=16, axis='y', bevel=0.004, part=p)
        T.box((0.005, 0.008, 0.03), (kx, -0.322, 0.786), M("PlasticWhite"), bevel=0.002, part=p)
    T.cyl(0.005, 0.004, (0.275, -0.301, 0.80), M("LedAmber"), seg=8, axis='y', bevel=0.001)
    T.cyl(0.005, 0.004, (0.275, -0.301, 0.775), M("LedRed"), seg=8, axis='y', bevel=0.001)
    # cast plates with chrome trim rings
    for x, y, rr, fast in ((-0.14, -0.13, 0.09, True), (0.14, -0.13, 0.0725, False), (-0.14, 0.13, 0.0725, False), (0.14, 0.13, 0.09, True)):
        T.cyl(rr + 0.011, 0.005, (x, y, 0.9015), M("SteelBrushed"), seg=24, bevel=0.002)
        T.lathe([(0, 0), (rr, 0), (rr, 0.01), (rr - 0.006, 0.012), (rr * 0.35, 0.012), (rr * 0.3, 0.009), (0, 0.009)], (x, y, 0.9025), dark, seg=24)
        T.torus(rr * 0.68, 0.0015, (x, y, 0.9135), M("PlasticDark"), seg=20, rseg=4)
        if fast:
            T.cyl(0.012, 0.002, (x, y, 0.912), M("PlasticRed"), seg=10, bevel=0.0005)
    T.cyl(0.035, 0.001, (0.02, -0.02, 0.9005), M.paint("AptWetBurnt", (0.16, 0.09, 0.04), rough=0.8), seg=9, bevel=0)     # boiled-over stain
    # oven door
    p = "oven_door"
    T.part(p, (0, -0.289, 0.172), (1, 0, 0), angle=88)
    T.frame((0.596, 0.54), 0.075, 0.03, (0, -0.289, 0.442), en, bevel=0.004, part=p)
    T.box((0.45, 0.01, 0.395), (0, -0.296, 0.442), M("GlassDark"), bevel=0.001, part=p, name="glass")
    T.box((0.50, 0.004, 0.44), (0, -0.276, 0.442), M("SteelDark"), bevel=0.001, part=p)
    T.cyl(0.011, 0.50, (0, -0.334, 0.665), M("Chrome"), seg=12, axis='x', bevel=0.003, part=p)
    for sx in (-0.21, 0.21):
        T.box((0.02, 0.03, 0.02), (sx, -0.318, 0.665), M("PlasticBlack"), bevel=0.004, part=p)


@asset("extractor_hood", "apt_kitchen", "Wall extractor hood 0.6 m with duct, grease filter and lamps", dims=(0.60, 0.48, 0.70), wall=True, collider="box",
       interact="slide switches on the front (fan, light) - decoration; lamps are emissive",
       notes="z = 0 is the underside; mount 0.75 m above the hob (underside at about 1.67 m). The duct reaches 0.70 m above the underside")
def extractor_hood():
    body = M.paint("AptWetHoodCream", (0.80, 0.76, 0.66), rough=0.3)
    T.extrude([(-0.48, 0.006), (0, 0.006), (0, 0.15), (-0.30, 0.15), (-0.48, 0.06)], 0.60, (0, 0, 0), body, bevel=0.006, seg=2, rot=(0, 0, 90))
    T.frame((0.60, 0.48), 0.03, 0.008, (0, -0.24, 0.004), body, bevel=0.002, rot=(90, 0, 0))
    T.box((0.24, 0.20, 0.56), (0, -0.10, 0.42), body, bevel=0.004)
    T.box((0.245, 0.205, 0.012), (0, -0.10, 0.156), M("SteelBrushed"), bevel=0.002)
    al = M("Aluminium")
    T.box((0.54, 0.31, 0.003), (0, -0.20, 0.0045), M("SteelDark"), bevel=0.0005)
    T.grille(0.53, 0.30, 22, (0, -0.20, 0.003), al, depth=0.004, rot=(90, 0, 0), tilt=0)
    for i in range(1, 4):
        T.box((0.006, 0.30, 0.005), (-0.265 + i * 0.1325, -0.20, 0.0028), al, bevel=0.001, seg=1)
    T.box((0.03, 0.012, 0.006), (0, -0.345, 0.004), M("PlasticDark"), bevel=0.002)                  # filter latch
    for sx in (-1, 1):
        T.cyl(0.03, 0.005, (sx * 0.19, -0.405, 0.0035), M("LightWarm"), seg=16, bevel=0.001)
        T.torus(0.031, 0.003, (sx * 0.19, -0.405, 0.004), M("Chrome"), seg=16, rseg=5)
    # sloping front: switch plate with two sliders
    rot = (26.6, 0, 0)
    c = (0, -0.392, 0.107)
    T.box((0.20, 0.004, 0.045), c, M("PlasticDark"), bevel=0.001, rot=rot)
    for dx, m in ((-0.05, "PlasticWhite"), (0.05, "PlasticWhite")):
        T.box((0.06, 0.003, 0.008), (dx, c[1] - 0.002, c[2] - 0.001), M("PlasticBlack"), bevel=0.0005, rot=rot)
        T.box((0.014, 0.01, 0.014), (dx - 0.015, c[1] - 0.004, c[2] - 0.002), M(m), bevel=0.002, rot=rot)
    # years of frying: a grease run on the front edge
    T.box((0.50, 0.003, 0.012), (0, -0.4805, 0.03), M.paint("AptWetGrease", (0.55, 0.42, 0.20), rough=0.15), bevel=0.001)


# ================================================================================================ fridge

@asset("fridge_freezer_flat", "apt_kitchen", "Fridge with freezer compartment (old, white), magnets, menu and shopping list on the door",
       dims=(0.55, 0.625, 1.45), collider="box", budget=30000, maxmats=24,
       interact="fridge door (part door, +110 deg, hinge on the right edge), freezer door (part door_freezer, +110 deg); food sits on the shelves",
       notes="shelf tops: floor 0.192, glass shelves 0.453 / 0.663 / 0.863, freezer floor 1.102. Interior light: top right at (0.20, 0.0, 1.03). "
             "Door racks at z = 0.25, 0.56, 0.84 (inside of the door)")
def fridge_freezer_flat():
    W, H = 0.55, 1.45
    en, lin = appl(), M("PlasticWhite")
    for sx in (-1, 1):
        T.box((0.03, 0.54, H - 0.04), (sx * (W / 2 - 0.015), 0.03, 0.04 + (H - 0.04) / 2), en, bevel=0.004)
        for sy in (-0.18, 0.26):
            T.cyl(0.016, 0.04, (sx * 0.23, sy, 0.02), M("PlasticBlack"), seg=10, bevel=0.003)
    T.box((W - 0.06, 0.54, 0.03), (0, 0.03, H - 0.015), en, bevel=0.003)
    T.box((W - 0.06, 0.03, H - 0.04), (0, 0.285, 0.04 + (H - 0.04) / 2), en, bevel=0.002)
    T.box((W - 0.06, 0.54, 0.05), (0, 0.03, 0.165), lin, bevel=0.003)                               # fridge floor
    T.box((W - 0.06, 0.54, 0.04), (0, 0.03, 1.08), lin, bevel=0.003)                                # divider fridge / freezer
    T.box((W, 0.03, 0.10), (0, -0.225, 0.09), en, bevel=0.004)                                      # plinth
    T.grille(0.40, 0.05, 6, (0, -0.2405, 0.09), M("PlasticDark"), depth=0.006)
    # condenser coil on the back
    pts = []
    for i in range(9):
        z = 0.30 + i * 0.10
        pts += [((-0.2 if i % 2 == 0 else 0.2), 0.306, z), ((0.2 if i % 2 == 0 else -0.2), 0.306, z)]
    T.tube(pts, 0.004, (0, 0, 0), M("PaintBlack"), seg=5, smooth=0)
    T.cyl(0.07, 0.16, (-0.08, 0.20, 0.09), M("PaintBlack"), seg=12, axis='x', bevel=0.03)             # compressor
    # interior
    for z in (0.45, 0.66, 0.86):
        T.box((W - 0.064, 0.36, 0.006), (0, 0.09, z), M("GlassClear"), bevel=0.001, name="glass")
        T.box((W - 0.064, 0.012, 0.012), (0, -0.092, z), lin, bevel=0.003)
    for sx in (-1, 1):
        for z in (0.45, 0.66, 0.86):
            T.box((0.008, 0.36, 0.008), (sx * (W / 2 - 0.034), 0.09, z - 0.007), lin, bevel=0.002, seg=1)
    T.box((0.07, 0.05, 0.04), (0.19, 0.0, 1.038), lin, bevel=0.006)                                 # lamp / thermostat housing
    T.box((0.03, 0.04, 0.006), (0.20, 0.0, 1.016), M("LightWarm"), bevel=0.001)
    T.cyl(0.014, 0.008, (0.17, -0.027, 1.038), M("PlasticLight"), seg=12, axis='y', bevel=0.002)
    T.box((W - 0.07, 0.006, 0.20), (0, 0.262, 0.95), M("Aluminium"), bevel=0.002)                   # evaporator plate
    lumpy(T.soft((0.44, 0.30, 0.05), (0, 0.11, 1.385), M.paint("AptWetFrost", (0.93, 0.95, 0.97), rough=0.7), puff=0.9, wrinkle=0.008, seed=5, pinch=0.8),
          0.003, 50, 1.0)                                                                           # frost that should have been defrosted
    # food: what a night worker keeps
    PL.put("beer_bottle", (-0.17, 0.12, 0.192), seg=8)
    PL.put("beer_bottle", (-0.10, 0.15, 0.192), seg=8)
    PL.put("energy_can", (0.02, 0.14, 0.192), seg=8)
    PL.put("energy_can", (0.08, 0.16, 0.192), (0, 0, 40), seg=8)
    PL.put("cola_pet", (0.17, 0.12, 0.192), seg=8)
    PL.put("sandwich_ham", (-0.10, 0.03, 0.453), (0, 0, 12), seg=8)
    PL.put("yoghurt_cup", (0.10, 0.02, 0.453), seg=8)
    PL.put("yoghurt_cup", (0.17, 0.08, 0.453), seg=8)
    PL.put("jam_jar", (-0.17, 0.10, 0.663), seg=8)
    PL.put("tuna_tin", (-0.06, 0.06, 0.663), seg=8)
    plate((0.10, 0.07, 0.663), 0.10, seg=16)                                                        # leftovers under an upturned bowl
    bowl((0.10, 0.07, 0.739), 0.07, 0.06, rot=(180, 0, 0), seg=14)
    T.box((0.10, 0.07, 0.035), (-0.12, 0.08, 0.8805), M.paint("AptWetButter", (0.85, 0.76, 0.35)), bevel=0.004)
    T.box((0.12, 0.09, 0.05), (0.08, 0.08, 0.888), M.clear("AptWetTubClear", (0.85, 0.9, 0.9), 0.4), bevel=0.008)
    T.box((0.125, 0.095, 0.008), (0.08, 0.08, 0.916), M("PlasticBlue"), bevel=0.003)
    PL.put("frozen_pizza", (-0.03, 0.06, 1.102 + 0.018 - 0.135), (90, 0, 0), seg=8)
    PL.put("frozen_pizza", (-0.01, 0.07, 1.102 + 0.054 - 0.135), (90, 0, 6), seg=8)
    # fridge door with racks
    p = "door"
    T.part(p, (W / 2 - 0.012, -0.24, 0.6), (0, 0, 1), angle=110)
    T.box((W, 0.055, 0.90), (0, -0.2675, 0.61), en, bevel=0.012, seg=3, part=p)
    T.frame((W - 0.03, 0.87), 0.022, 0.008, (0, -0.238, 0.61), M("RubberGrey"), bevel=0.002, part=p)
    T.box((W - 0.09, 0.012, 0.80), (0, -0.236, 0.61), lin, bevel=0.003, part=p)
    for z, h in ((0.25, 0.07), (0.56, 0.05), (0.84, 0.05)):
        T.box((W - 0.10, 0.085, 0.008), (0, -0.195, z - 0.004), lin, bevel=0.002, part=p)
        T.box((W - 0.10, 0.005, h), (0, -0.155, z + h / 2), M("ClearPlastic"), bevel=0.001, part=p)
        for sx in (-1, 1):
            T.box((0.006, 0.085, h), (sx * (W / 2 - 0.053), -0.195, z + h / 2), lin, bevel=0.001, part=p)
    PL.put("milk_carton", (-0.15, -0.195, 0.25), seg=8, part=p)
    PL.put("juice_carton", (-0.06, -0.195, 0.25), seg=8, part=p)
    PL.put("cola_pet", (0.10, -0.195, 0.25), seg=8, part=p)
    PL.put("choco_milk_brick", (-0.12, -0.195, 0.56), seg=8, part=p)
    T.cyl(0.022, 0.13, (0.08, -0.195, 0.625), M("PlasticRed"), seg=10, bevel=0.006, part=p)          # ketchup
    T.cyl(0.012, 0.02, (0.08, -0.195, 0.70), M("PlasticWhite"), seg=8, bevel=0.003, part=p)
    T.cyl(0.022, 0.11, (0.15, -0.195, 0.615), M("PlasticYellow"), seg=10, bevel=0.006, part=p)       # mustard
    for i in range(4):
        T.lathe([(0, -1), (0.6, -0.8), (0.95, -0.25), (0.85, 0.45), (0.45, 0.9), (0, 1)], (-0.16 + i * 0.05, -0.195, 0.868),
                M.paint("AptWetEgg", (0.80, 0.62, 0.45), rough=0.5), seg=8, scale=(0.021, 0.021, 0.027), part=p)
    # handle, badge, magnets, menu, list
    T.box((0.028, 0.03, 0.26), (-W / 2 + 0.04, -0.31, 0.90), M("PlasticLight"), bevel=0.008, seg=2, part=p)
    T.box((0.012, 0.018, 0.20), (-W / 2 + 0.04, -0.30, 0.90), M("PlasticDark"), bevel=0.002, part=p)
    m, r = LP.use("aw_fridge_badge")
    T.quad(0.08, 0.02, (0.17, -0.2955, 1.03), m, r, part=p)
    m, r = LP.use("aw_menu")
    T.quad(0.148, 0.21, (0.02, -0.2957, 0.80), m, r, rot=(0, -3, 0), part=p)
    T.cyl(0.013, 0.006, (0.02, -0.299, 0.885), M("PlasticRed"), seg=12, axis='y', bevel=0.002, part=p)
    m, r = LP.use("aw_list")
    T.quad(0.085, 0.124, (0.16, -0.2957, 0.62), m, r, rot=(0, 4, 0), part=p)
    T.box((0.03, 0.006, 0.02), (0.16, -0.299, 0.672), M("PlasticYellow"), bevel=0.003, part=p)
    T.cyl(0.012, 0.006, (-0.10, -0.299, 0.52), M("PlasticBlue"), seg=12, axis='y', bevel=0.002, part=p)
    T.box((0.045, 0.005, 0.03), (-0.14, -0.2985, 0.67), M("PlasticGreen"), bevel=0.004, part=p)       # souvenir magnet
    T.extrude([(-0.016, -0.009), (0.016, -0.009), (0.005, 0.01), (0, 0.004), (-0.006, 0.012)], 0.002, (-0.14, -0.3015, 0.67), M("PlasticWhite"), bevel=0, part=p)
    # freezer door
    p = "door_freezer"
    T.part(p, (W / 2 - 0.012, -0.24, 1.26), (0, 0, 1), angle=110)
    T.box((W, 0.055, 0.375), (0, -0.2675, 1.2575), en, bevel=0.012, seg=3, part=p)
    T.frame((W - 0.03, 0.345), 0.022, 0.008, (0, -0.238, 1.2575), M("RubberGrey"), bevel=0.002, part=p)
    T.box((0.028, 0.03, 0.14), (-W / 2 + 0.04, -0.31, 1.18), M("PlasticLight"), bevel=0.008, seg=2, part=p)
    T.box((0.012, 0.018, 0.09), (-W / 2 + 0.04, -0.30, 1.18), M("PlasticDark"), bevel=0.002, part=p)
    for i in range(3):
        T.box((0.016, 0.003, 0.016), (0.12 + i * 0.03, -0.2955, 1.40), M("PlasticBlue"), bevel=0.001, part=p)   # star rating


# ================================================================================================ microwave

@asset("microwave_oven", "apt_kitchen", "Microwave oven with dial controls", dims=(0.46, 0.41, 0.27), collider="box", budget=7000,
       interact="door opens on the left hinge (part door, -100 deg); dials are parts dial_power, dial_time (turn about Y)")
def microwave_oven():
    body, inner = appl(), M("PaintCream")
    for x in (-0.2225, 0.105, 0.2225):
        T.box((0.015, 0.33, 0.24), (x, 0.0, 0.14), body, bevel=0.002)
    T.box((0.46, 0.33, 0.015), (0, 0, 0.2625), body, bevel=0.003)
    T.box((0.46, 0.33, 0.015), (0, 0, 0.0275), body, bevel=0.003)
    T.box((0.46, 0.015, 0.25), (0, 0.1575, 0.145), body, bevel=0.002)
    T.grille(0.12, 0.08, 8, (0.12, 0.166, 0.15), M("PlasticDark"), depth=0.004, rot=(0, 0, 180))
    T.grille(0.20, 0.005, 1, (-0.06, 0.0, 0.2705), M("PlasticDark"), depth=0.14, tilt=0)
    for x in (-0.19, 0.19):
        for y in (-0.13, 0.13):
            T.cyl(0.014, 0.02, (x, y, 0.01), M("PlasticBlack"), seg=10, bevel=0.003)
    T.box((0.31, 0.31, 0.003), (-0.058, 0.0, 0.0365), inner, bevel=0.0005)
    T.cyl(0.018, 0.008, (-0.058, 0.0, 0.042), M("PlasticLight"), seg=10, bevel=0.002)
    T.torus(0.09, 0.004, (-0.058, 0.0, 0.043), M("PlasticLight"), seg=20, rseg=5)
    T.lathe([(0, 0), (0.13, 0), (0.135, 0.006), (0.132, 0.008), (0.125, 0.004), (0, 0.004)], (-0.058, 0.0, 0.048), M("GlassClear"), seg=22)
    T.box((0.004, 0.10, 0.08), (0.096, 0.0, 0.16), M("PaperBrown"), bevel=0.0005)                    # waveguide cover
    T.box((0.12, 0.012, 0.25), (0.166, -0.171, 0.145), M("PlasticBlack"), bevel=0.003)
    m, r = LP.use("aw_mw")
    T.quad(0.104, 0.242, (0.166, -0.1773, 0.145), m, r)
    for nm, z in (("dial_power", 0.184), ("dial_time", 0.104)):
        T.part(nm, (0.166, -0.177, z), (0, 1, 0), angle=270)
        T.cyl(0.021, 0.018, (0.166, -0.186, z), M("PlasticLight"), seg=16, axis='y', bevel=0.004, part=nm)
        T.box((0.005, 0.006, 0.028), (0.166, -0.196, z + 0.004), M("PlasticBlack"), bevel=0.002, part=nm)
    T.box((0.075, 0.008, 0.02), (0.166, -0.1785, 0.035), M("PlasticDark"), bevel=0.003)             # door release
    p = "door"
    T.part(p, (-0.228, -0.166, 0.145), (0, 0, 1), angle=-100)
    T.frame((0.335, 0.25), 0.042, 0.02, (-0.0625, -0.176, 0.145), body, bevel=0.004, part=p)
    T.box((0.26, 0.008, 0.17), (-0.0625, -0.178, 0.145), M("GlassDark"), bevel=0.001, part=p, name="glass")
    T.grille(0.25, 0.16, 16, (-0.0625, -0.171, 0.145), M("PlasticBlack"), depth=0.002, tilt=0, part=p)
    T.grille(0.25, 0.16, 24, (-0.0625, -0.1705, 0.145), M("PlasticBlack"), depth=0.002, tilt=0, vertical=True, part=p)
    T.tube([(0.15, 0.165, 0.06), (0.16, 0.20, 0.03), (0.10, 0.205, 0.006), (-0.02, 0.20, 0.005)], 0.004, (0, 0, 0), M("Rubber"), seg=6)
    T.cyl(0.03, 0.0015, (-0.10, 0.03, 0.039), M.paint("AptWetBurnt", (0.16, 0.09, 0.04), rough=0.8), seg=9, bevel=0)     # splash on the floor


# ================================================================================================ table and chairs

@asset("kitchen_table_small", "apt_kitchen", "Small two-person kitchen table, laminate top, beech legs", dims=(0.75, 0.75, 0.74), collider="compound",
       notes="top surface at 0.74 m")
def kitchen_table_small():
    beech = M("LaminateBeech")
    T.box((0.75, 0.75, 0.024), (0, 0, 0.728), M("LaminateWhite"), bevel=0.003)
    T.frame((0.752, 0.752), 0.008, 0.026, (0, 0, 0.728), beech, bevel=0.002, rot=(90, 0, 0))          # edge band
    T.frame((0.65, 0.65), 0.02, 0.075, (0, 0, 0.678), beech, bevel=0.002, rot=(90, 0, 0))
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.cyl(0.021, 0.71, (sx * 0.305, sy * 0.305, 0.361), beech, seg=4, r2=0.026, bevel=0.003, rot=(0, 0, 45))
            T.cyl(0.016, 0.006, (sx * 0.305, sy * 0.305, 0.003), M("PlasticDark"), seg=10, bevel=0.001)
            T.box((0.05, 0.05, 0.004), (sx * 0.295, sy * 0.295, 0.714), M("ZincShelf"), bevel=0.001, rot=(0, 0, 45))
    # a coffee ring and a wobble fix: folded beer mat under one leg
    T.torus(0.04, 0.0025, (0.18, -0.12, 0.7395), M.paint("AptWetCoffeeRing", (0.40, 0.28, 0.16), rough=0.5), seg=20, rseg=4)
    T.box((0.07, 0.07, 0.004), (0.31, -0.31, 0.002), M("Cardboard"), bevel=0.0005, rot=(0, 0, 20))
    T.collider((0, 0, 0.70), (0.75, 0.75, 0.08))
    T.collider((0, 0, 0.33), (0.66, 0.66, 0.66))


@asset("chair_kitchen_wood", "apt_kitchen", "Wooden kitchen chair with slatted back and tied seat pad", dims=(0.42, 0.47, 0.86), collider="compound",
       interact="sit", notes="seat height 0.46 m with pad")
def chair_kitchen_wood():
    w = M("WoodPine")
    T.box((0.40, 0.40, 0.025), (0, -0.02, 0.4275), w, bevel=0.008, seg=3)
    for sx in (-1, 1):
        T.box((0.034, 0.034, 0.415), (sx * 0.175, -0.19, 0.2075), w, bevel=0.005)
        T.box((0.034, 0.036, 0.86), (sx * 0.175, 0.185, 0.43), w, bevel=0.005, rot=(-4.5, 0, 0))
        T.box((0.02, 0.36, 0.03), (sx * 0.175, -0.01, 0.17), w, bevel=0.004)
    T.box((0.33, 0.02, 0.03), (0, -0.19, 0.27), w, bevel=0.004)
    T.box((0.33, 0.02, 0.05), (0, 0.172, 0.385), w, bevel=0.004)
    T.box((0.36, 0.02, 0.07), (0, 0.208, 0.80), w, bevel=0.006, rot=(-4.5, 0, 0))
    T.box((0.33, 0.016, 0.035), (0, 0.186, 0.53), w, bevel=0.004, rot=(-4.5, 0, 0))
    for i in range(4):
        T.box((0.036, 0.012, 0.25), (-0.111 + i * 0.074, 0.197, 0.665), w, bevel=0.003, rot=(-4.5, 0, 0))
    pad = M.fabric("AptWetPadCheck", (0.55, 0.20, 0.16))
    T.soft((0.37, 0.36, 0.04), (0, -0.03, 0.458), pad, puff=0.5, wrinkle=0.003, seed=2, pinch=0.6)
    for sx in (-1, 1):
        T.tube([(sx * 0.17, 0.14, 0.455), (sx * 0.178, 0.19, 0.44), (sx * 0.20, 0.21, 0.40), (sx * 0.19, 0.215, 0.34)], 0.004, (0, 0, 0), pad, seg=5)
        T.tube([(sx * 0.17, 0.14, 0.455), (sx * 0.15, 0.20, 0.445), (sx * 0.15, 0.225, 0.39), (sx * 0.16, 0.22, 0.35)], 0.004, (0, 0, 0), pad, seg=5)
    T.collider((0, -0.02, 0.24), (0.40, 0.42, 0.48))
    T.collider((0, 0.20, 0.67), (0.40, 0.07, 0.38))


@asset("chair_folding", "apt_kitchen", "Folding chair, steel tube with slatted beech seat", dims=(0.45, 0.50, 0.79), collider="compound",
       interact="sit", notes="the second, mismatched chair; seat height 0.45 m")
def chair_folding():
    st, wood = M.paint("AptWetTubeGrey", (0.30, 0.31, 0.32), rough=0.35), M("LaminateBeech")
    for sx in (-1, 1):
        x = sx * 0.20
        T.tube([(x, -0.23, 0.012), (x, 0.03, 0.44), (x, 0.20, 0.74), (x * 0.9, 0.215, 0.78)], 0.011, (0, 0, 0), st, seg=8, smooth=3)
        x2 = sx * 0.175
        T.tube([(x2, 0.24, 0.012), (x2, -0.17, 0.435)], 0.011, (0, 0, 0), st, seg=8, smooth=0)
        T.cyl(0.014, 0.024, (x, -0.232, 0.012), M("Rubber"), seg=8, bevel=0.003)
        T.cyl(0.014, 0.024, (x2, 0.242, 0.012), M("Rubber"), seg=8, bevel=0.003)
        T.cyl(0.008, 0.04, (sx * 0.1875, -0.027, 0.288), M("Chrome"), seg=8, axis='x', bevel=0.002)       # pivot rivet
        T.box((0.006, 0.30, 0.02), (sx * 0.186, 0.0, 0.43), st, bevel=0.002)
    T.tube([(-0.18, 0.215, 0.78), (0.18, 0.215, 0.78)], 0.011, (0, 0, 0), st, seg=8, smooth=0)
    T.tube([(-0.20, -0.14, 0.16), (0.20, -0.14, 0.16)], 0.008, (0, 0, 0), st, seg=6, smooth=0)
    T.tube([(-0.175, 0.16, 0.095), (0.175, 0.16, 0.095)], 0.008, (0, 0, 0), st, seg=6, smooth=0)
    T.tube([(-0.175, -0.17, 0.435), (0.175, -0.17, 0.435)], 0.009, (0, 0, 0), st, seg=6, smooth=0)
    for i in range(6):
        T.box((0.37, 0.048, 0.014), (0, -0.165 + i * 0.058, 0.447), wood, bevel=0.004)
    for z in (0.615, 0.70):
        T.box((0.385, 0.014, 0.06), (0, 0.13 + (z - 0.615) * 0.57 + 0.006, z), wood, bevel=0.005, rot=(-29, 0, 0))
    T.collider((0, -0.02, 0.23), (0.44, 0.44, 0.46))
    T.collider((0, 0.17, 0.62), (0.44, 0.10, 0.34))


# ================================================================================================ waste

@asset("pedal_bin", "apt_kitchen", "Pedal bin 20 l with hinged lid and bin liner", dims=(0.30, 0.345, 0.425), collider="box", tol=0.1,
       interact="lid opens (part lid, -75 deg about X at the rear hinge); pedal is part pedal (+12 deg)")
def pedal_bin():
    body = M.paint("AptWetBinCream", (0.82, 0.80, 0.72), rough=0.3)
    T.lathe([(0, 0.012), (0.125, 0.012), (0.13, 0.02), (0.145, 0.385), (0.14, 0.385), (0.126, 0.03), (0, 0.03)], (0, 0, 0), body, seg=28)
    T.lathe([(0, 0), (0.128, 0), (0.133, 0.006), (0.133, 0.024), (0.128, 0.03), (0, 0.03)], (0, 0, 0), M("PlasticBlack"), seg=28)
    lumpy(T.lathe([(0.139, 0.33), (0.1465, 0.34), (0.150, 0.388), (0.143, 0.392), (0.138, 0.37)], (0, 0, 0), M.plastic("AptWetLinerGrey", (0.55, 0.57, 0.60), rough=0.3),
                  seg=28), 0.0015, 60, 1.0)
    T.box((0.07, 0.03, 0.05), (0, 0.15, 0.37), M("PlasticBlack"), bevel=0.006)
    T.tube([(0, 0.155, 0.36), (0, 0.158, 0.06)], 0.004, (0, 0, 0), M("ZincShelf"), seg=6, smooth=0)
    p = "lid"
    T.part(p, (0, 0.148, 0.392), (1, 0, 0), angle=-75)
    T.lathe([(0, 0), (0.149, 0), (0.152, 0.004), (0.145, 0.014), (0.09, 0.028), (0, 0.032)], (0, 0, 0.392), body, seg=28, part=p)
    T.cyl(0.006, 0.07, (0, 0.152, 0.394), M("ZincShelf"), seg=8, axis='x', bevel=0.001, part=p)
    p = "pedal"
    T.part(p, (0, -0.11, 0.022), (1, 0, 0), angle=12)
    T.box((0.075, 0.06, 0.012), (0, -0.165, 0.024), M("PlasticBlack"), bevel=0.004, part=p)
    T.box((0.02, 0.05, 0.008), (0, -0.125, 0.02), M("PlasticBlack"), bevel=0.002, part=p)
    for i in range(3):
        T.box((0.06, 0.004, 0.003), (0, -0.18 + i * 0.014, 0.031), M("RubberGrey"), bevel=0.001, seg=1, part=p)


@asset("rubbish_bag_tied", "apt_kitchen", "Full 35 l rubbish bag, tied, waiting to go down", dims=(0.40, 0.38, 0.52), collider="box", tol=0.12,
       story="a fee bag with the municipal print - nobody wastes those", notes="stands next to the pedal bin")
def rubbish_bag_tied():
    bag = M.plastic("AptWetBagFee", (0.80, 0.82, 0.84), rough=0.28)
    ob = T.lathe([(0, 0), (0.12, 0.0), (0.17, 0.03), (0.19, 0.12), (0.185, 0.24), (0.15, 0.33), (0.08, 0.385), (0.03, 0.40), (0.028, 0.42), (0, 0.42)], (0, 0, 0), bag, seg=26)
    lumpy(ob, 0.012, 17, 0.5)
    lumpy(ob, 0.006, 45, 2.0)
    for v in ob.data.vertices:
        v.co.z = max(0.0, v.co.z)
    T.torus(0.031, 0.004, (0, 0, 0.405), M("PlasticRed"), seg=14, rseg=5)                             # drawstring
    for a, l in ((20, 0.11), (140, 0.09), (250, 0.12)):
        d = rz((1, 0, 0), a)
        T.sheet(0.06, l, lambda u, v: 0.01 * math.sin(u * 3) + 0.006 * math.sin(v * 5 + u), (d[0] * 0.045, d[1] * 0.045, 0.455), bag, res=(4, 6),
                thickness=0.002, rot=(70, 0, a - 90))
    T.tube([(0.03, 0, 0.405), (0.09, -0.02, 0.43), (0.12, -0.05, 0.38), (0.07, -0.03, 0.40), (0.03, -0.01, 0.405)], 0.003, (0, 0, 0), M("PlasticRed"), seg=5)


@asset("recycling_corner", "apt_kitchen", "Recycling: crate of empty glass bottles and a paper bag of PET", dims=(0.74, 0.30, 0.40), collider="box",
       budget=16000, maxmats=14, tol=0.1, notes="Swiss habit: glass and PET go back separately; stands on the floor by the kitchen run")
def recycling_corner():
    g = M("PlasticGreen")
    cx = -0.16
    T.box((0.40, 0.30, 0.008), (cx, 0, 0.004), g, bevel=0.002)
    for sy in (-1, 1):
        T.box((0.40, 0.008, 0.06), (cx, sy * 0.146, 0.03), g, bevel=0.002)
        T.box((0.40, 0.008, 0.05), (cx, sy * 0.146, 0.185), g, bevel=0.002)
        for i in range(6):
            T.box((0.02, 0.008, 0.21), (cx - 0.19 + i * 0.076, sy * 0.146, 0.105), g, bevel=0.002)
    for sx in (-1, 1):
        wall = T.box((0.008, 0.30, 0.21), (cx + sx * 0.196, 0, 0.105), g, bevel=0.002)
        cut(wall, T.cutter_box((0.05, 0.11, 0.03), (cx + sx * 0.196, 0, 0.165)))
    rng = np.random.default_rng(5)
    k = 0
    for ix in range(4):
        for iy in range(3):
            k += 1
            if k in (3, 8, 11):
                continue
            pid = "wine_red" if k in (1, 10) else "beer_bottle"
            PL.put(pid, (cx - 0.135 + ix * 0.09 + rng.uniform(-0.008, 0.008), -0.09 + iy * 0.09 + rng.uniform(-0.006, 0.006), 0.008), (0, 0, rng.uniform(0, 360)), seg=8)
    # paper bag
    pb = M("PaperBrown")
    bx = 0.22
    T.box((0.28, 0.17, 0.003), (bx, 0, 0.0015), pb, bevel=0.0005)
    for sy in (-1, 1):
        T.sheet(0.28, 0.33, lambda u, v, sy=sy: 0.006 * math.sin(u * 2.2 + sy) * (1 - v * v) + 0.004 * math.sin(v * 7 + u * 3), (bx, sy * 0.085, 0.165), pb,
                res=(8, 8), thickness=0.0015, rot=(90, 0, 0))
        T.tube([(bx - 0.05, sy * 0.086, 0.32), (bx - 0.04, sy * 0.10, 0.39), (bx + 0.04, sy * 0.10, 0.39), (bx + 0.05, sy * 0.086, 0.32)], 0.003, (0, 0, 0),
               pb, seg=5)
    for sx in (-1, 1):
        T.sheet(0.17, 0.33, lambda u, v, sx=sx: -0.02 * (1 - abs(u)) * (0.3 + 0.7 * (v + 1) / 2) * 1.0, (bx + sx * 0.14, 0, 0.165), pb, res=(6, 6),
                thickness=0.0015, rot=(90, 0, sx * 90))
    for i, (pid, dx, dy, rot) in enumerate((("water_still_pet15", -0.07, 0.02, (0, 0, 30)), ("cola_pet15", 0.01, -0.02, (0, 0, 200)),
                                             ("water_still_pet15", 0.07, 0.025, (0, 0, 90)), ("icetea_pet", -0.04, -0.02, (14, 8, 0)),
                                             ("cola_pet", 0.06, 0.0, (-12, 10, 50)))):
        PL.put(pid, (bx + dx, dy, 0.004 if i < 3 else 0.19), rot, seg=8)


# ================================================================================================ small appliances

@asset("kettle_electric", "apt_kitchen", "Electric jug kettle on its base, white plastic", dims=(0.24, 0.165, 0.245), collider="box", tol=0.1,
       interact="boil water (switch at the handle glows)")
def kettle_electric():
    wh = M("PlasticWhite")
    T.lathe([(0, 0), (0.078, 0), (0.082, 0.006), (0.08, 0.02), (0, 0.02)], (0, 0, 0), M("PlasticDark"), seg=24)
    T.lathe([(0, 0.02), (0.076, 0.02), (0.08, 0.03), (0.072, 0.20), (0.066, 0.215), (0, 0.215)], (0, 0, 0), wh, seg=24)
    T.lathe([(0, 0.215), (0.06, 0.215), (0.055, 0.228), (0.02, 0.236), (0, 0.236)], (0, 0, 0), M("PlasticLight"), seg=24)
    T.box((0.03, 0.022, 0.012), (0.035, 0, 0.238), M("PlasticDark"), bevel=0.004)
    T.lathe([(0, 0), (0.03, 0), (0.013, 0.045), (0, 0.045)], (-0.058, 0, 0.185), wh, seg=12, rot=(0, -68, 0), scale=(1, 0.8, 1))
    T.tube([(0.06, 0, 0.205), (0.11, 0, 0.212), (0.126, 0, 0.15), (0.116, 0, 0.07), (0.074, 0, 0.045)], 0.011, (0, 0, 0), wh, seg=8)
    T.box((0.012, 0.004, 0.11), (0, -0.0765, 0.115), M("ClearPlastic"), bevel=0.001, rot=(-2.5, 0, 0))
    T.box((0.008, 0.003, 0.045), (0, -0.0775, 0.085), M("Water"), bevel=0.001, rot=(-2.5, 0, 0))
    for i in range(3):
        T.box((0.006, 0.002, 0.0015), (0.012, -0.076, 0.08 + i * 0.035), M("PlasticDark"), bevel=0, rot=(-2.5, 0, 0))
    T.box((0.014, 0.02, 0.012), (0.108, 0, 0.05), M("LedRed"), bevel=0.003)
    T.tube([(0.03, 0.072, 0.01), (0.07, 0.078, 0.004), (0.10, 0.065, 0.004), (0.118, 0.04, 0.004)], 0.003, (0, 0, 0), M("PlasticWhite"), seg=5)
    T.torus(0.07, 0.0015, (0, 0, 0.1), M.paint("AptWetScale", (0.70, 0.68, 0.60), rough=0.8), seg=20, rseg=4)        # limescale line


@asset("coffee_maker_filter", "apt_kitchen", "Filter coffee maker with glass carafe, yesterday's coffee", dims=(0.19, 0.25, 0.335), collider="box",
       interact="brew / pour coffee (carafe on the hot plate)", budget=6000)
def coffee_maker_filter():
    b = M("PlasticDark")
    T.box((0.18, 0.25, 0.035), (0, 0, 0.0175), b, bevel=0.008, seg=2)
    T.box((0.18, 0.085, 0.27), (0, 0.0825, 0.17), b, bevel=0.012, seg=3)
    T.box((0.18, 0.25, 0.07), (0, 0, 0.295), b, bevel=0.015, seg=3)
    T.box((0.15, 0.14, 0.006), (0, -0.04, 0.331), M("PlasticBlack"), bevel=0.002)
    T.box((0.004, 0.045, 0.17), (0.0895, 0.085, 0.165), M("ClearSmoke"), bevel=0.001)
    for i in range(5):
        T.box((0.002, 0.012, 0.002), (0.092, 0.075, 0.10 + i * 0.03), M("PlasticWhite"), bevel=0)
    T.cyl(0.063, 0.006, (0, -0.04, 0.038), M("SteelDark"), seg=22, bevel=0.002)
    T.lathe([(0, 0), (0.03, 0), (0.062, 0.075), (0, 0.075)], (0, -0.04, 0.186), M("PlasticBlack"), seg=20)
    T.cyl(0.008, 0.008, (0, -0.04, 0.184), M("PlasticBlack"), seg=8, bevel=0.002)
    c = (0, -0.04, 0.041)
    T.lathe([(0, 0), (0.05, 0), (0.058, 0.01), (0.062, 0.06), (0.05, 0.105), (0.047, 0.12), (0.045, 0.12), (0.048, 0.105), (0.06, 0.06), (0.056, 0.012), (0, 0.004)],
            c, M("GlassClear"), seg=20, name="glass")
    T.lathe([(0, 0.005), (0.054, 0.012), (0.0585, 0.045), (0, 0.045)], c, M.gloss("AptWetCoffee", (0.06, 0.03, 0.015)), seg=20)
    T.lathe([(0.047, 0.116), (0.051, 0.122), (0.047, 0.137), (0.03, 0.14), (0, 0.14), (0, 0.13), (0.044, 0.122)], c, M("PlasticBlack"), seg=20)
    T.tube([(0.048, -0.04, 0.166), (0.09, -0.04, 0.164), (0.098, -0.04, 0.10), (0.062, -0.04, 0.078)], 0.006, (0, 0, 0), M("PlasticBlack"), seg=6)
    T.box((0.022, 0.006, 0.013), (0.05, -0.126, 0.018), M("LedRed"), bevel=0.002)
    T.box((0.05, 0.002, 0.012), (-0.04, -0.1255, 0.018), M("PlasticLight"), bevel=0.0005)
    T.cyl(0.035, 0.001, (-0.02, -0.095, 0.0355), M.paint("AptWetCoffeeRing", (0.40, 0.28, 0.16), rough=0.5), seg=10, bevel=0)


@asset("toaster_two_slice", "apt_kitchen", "Two-slice toaster with a slice left in it", dims=(0.30, 0.205, 0.22), collider="box", tol=0.1,
       interact="push the lever down (part lever, slides 0.055 m down)")
def toaster_two_slice():
    st = M("SteelBrushed")
    body = T.rbox((0.26, 0.15, 0.165), (0, 0, 0.095), st, radius=0.03, bevel=0.003)
    for sy in (-1, 1):
        cut(body, T.cutter_box((0.15, 0.028, 0.12), (0, sy * 0.032, 0.16)))
        T.box((0.15, 0.028, 0.004), (0, sy * 0.032, 0.105), M("SteelDark"), bevel=0)
    for sx in (-1, 1):
        T.box((0.024, 0.156, 0.172), (sx * 0.138, 0, 0.094), M("PlasticBlack"), bevel=0.02, seg=3)
        for sy in (-1, 1):
            T.cyl(0.012, 0.012, (sx * 0.11, sy * 0.05, 0.006), M("Rubber"), seg=8, bevel=0.002)
    T.box((0.20, 0.006, 0.01), (0, -0.074, 0.018), M("PlasticBlack"), bevel=0.002)                  # crumb tray pull
    T.box((0.003, 0.01, 0.085), (0.1495, 0, 0.095), M("SteelDark"), bevel=0)
    T.part("lever", (0.15, 0, 0.125), slide=(0, 0, -0.055))
    T.box((0.022, 0.034, 0.014), (0.158, 0, 0.125), M("PlasticBlack"), bevel=0.005, part="lever")
    T.cyl(0.014, 0.012, (0.152, -0.045, 0.05), M("PlasticLight"), seg=12, axis='x', bevel=0.003)
    T.box((0.006, 0.004, 0.012), (0.158, -0.045, 0.056), M("PlasticBlack"), bevel=0.001)
    toast, crust = M.paint("AptWetToast", (0.74, 0.55, 0.30), rough=0.85), M.paint("AptWetCrust", (0.45, 0.27, 0.11), rough=0.8)
    T.box((0.10, 0.013, 0.10), (0.005, -0.032, 0.166), toast, bevel=0.012, seg=2, rot=(0, 3, 0))
    T.box((0.105, 0.010, 0.105), (0.005, -0.032, 0.166), crust, bevel=0.014, seg=2, rot=(0, 3, 0))
    rng = np.random.default_rng(3)
    for i in range(10):
        T.box((0.004, 0.003, 0.002), (rng.uniform(-0.12, 0.12), rng.uniform(-0.098, -0.082), 0.001), toast, bevel=0, rot=(0, 0, rng.uniform(0, 90)))
    T.tube([(-0.09, 0.07, 0.03), (-0.10, 0.10, 0.006), (-0.04, 0.105, 0.004), (0.06, 0.095, 0.004)], 0.003, (0, 0, 0), M("Rubber"), seg=5)


# ================================================================================================ dishes

@asset("dish_rack", "apt_kitchen", "Wire dish rack on a drip tray with plates, glasses and cutlery", dims=(0.44, 0.32, 0.29), collider="box", budget=9000,
       notes="stands on the drainer; the player's own mug (mug_rigi) belongs on it")
def dish_rack():
    w = M("PaintWhite")
    T.box((0.44, 0.32, 0.006), (0, 0, 0.003), M("PlasticLight"), bevel=0.002)
    T.frame((0.44, 0.32), 0.006, 0.018, (0, 0, 0.009), M("PlasticLight"), bevel=0.002, rot=(90, 0, 0))
    T.tube([(-0.20, -0.14, 0.03), (0.20, -0.14, 0.03), (0.20, 0.14, 0.03), (-0.20, 0.14, 0.03)], 0.004, (0, 0, 0), w, seg=6, closed=True, smooth=0)
    T.tube([(-0.20, -0.14, 0.085), (0.20, -0.14, 0.085), (0.20, 0.14, 0.085), (-0.20, 0.14, 0.085)], 0.0035, (0, 0, 0), w, seg=6, closed=True, smooth=0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.tube([(sx * 0.20, sy * 0.14, 0.006), (sx * 0.20, sy * 0.14, 0.085)], 0.004, (0, 0, 0), w, seg=6, smooth=0)
    for i in range(7):
        x = -0.18 + i * 0.04
        T.tube([(x, -0.14, 0.03), (x, -0.012, 0.03), (x, 0, 0.12), (x, 0.012, 0.03), (x, 0.14, 0.03)], 0.0025, (0, 0, 0), w, seg=5, smooth=0)
    for i in range(7):
        y = -0.12 + i * 0.04
        T.tube([(0.06, y, 0.03), (0.20, y, 0.03)], 0.0025, (0, 0, 0), w, seg=5, smooth=0)
    for i, r in enumerate((0.13, 0.13, 0.13, 0.10)):
        plate((-0.172 + i * 0.04, 0.0 if r > 0.11 else 0.02, 0.034 + r * 0.985), r, rot=(0, 80, 0))
    glass((0.10, 0.07, 0.157), rot=(180, 0, 0))
    glass((0.165, 0.075, 0.157), rot=(180, 0, 0))
    bowl((0.11, -0.02, 0.10), 0.07, 0.06, rot=(180, 0, 0), mat=M.gloss("AptWetGlazeBlue", (0.14, 0.26, 0.42), rough=0.15))
    T.lathe([(0, 0), (0.033, 0), (0.038, 0.10), (0.035, 0.10), (0.031, 0.005), (0, 0.005)], (0.16, -0.095, 0.033), M("PlasticLight"), seg=14)
    for k, (kind, a, b) in enumerate((("fork", 6, 20), ("knife", -7, 110), ("spoon", 5, 200), ("fork", -5, 290), ("spoon", 8, 330))):
        d = rz((0.012, 0, 0), b)
        cutlery(kind, (0.16 + d[0], -0.095 + d[1], 0.04), (a, a * 0.6, b))


@asset("dirty_dishes", "apt_kitchen", "Stack of unwashed dishes: plates, bowl, glasses, mug, cutlery", dims=(0.33, 0.30, 0.16), collider="box", tol=0.12,
       budget=6000, interact="examine ('You'll wash them tomorrow.')", notes="fits into the bowl of kitchen_sink_unit (floor at z = 0.735) or next to it")
def dirty_dishes():
    sauce = M.paint("AptWetSauce", (0.45, 0.16, 0.07), rough=0.45)
    for i in range(3):
        plate((-0.035 + i * 0.006, 0.02 - i * 0.008, i * 0.0115), 0.13 if i < 2 else 0.12, rot=(i * 1.5, -i, i * 40))
    T.lathe([(0, 0), (0.06, 0), (0.05, 0.003), (0, 0.004)], (-0.03, 0.01, 0.029), sauce, seg=10, scale=(1, 0.7, 1), rot=(0, 0, 30))
    T.lathe([(0, 0), (0.02, 0), (0.016, 0.004), (0, 0.006)], (0.03, 0.05, 0.03), M.paint("AptWetCrust", (0.45, 0.27, 0.11), rough=0.8), seg=8)
    cutlery("fork", (-0.11, -0.03, 0.036), (-90, 0, -60))
    cutlery("knife", (-0.10, 0.07, 0.038), (-90, 0, -100))
    blue = M.gloss("AptWetGlazeBlue", (0.14, 0.26, 0.42), rough=0.15)
    bowl((0.09, -0.08, 0.0), 0.07, 0.06, mat=blue)
    T.lathe([(0, 0), (0.05, 0.001), (0, 0.002)], (0.09, -0.08, 0.022), M.paint("AptWetMilk", (0.88, 0.86, 0.78), rough=0.3), seg=12)
    cutlery("spoon", (0.085, -0.075, 0.012), (38, 0, 140))
    glass((0.10, 0.075, 0.0))
    T.lathe([(0, 0.008), (0.027, 0.008), (0.028, 0.02), (0, 0.02)], (0.10, 0.075, 0.0), M.clear("AptWetJuice", (0.80, 0.45, 0.05), 0.8), seg=12)
    glass((-0.115, -0.105, 0.0), r=0.03, h=0.10)
    mug((0.0, -0.115, 0.0), M("Ceramic"), ha=250)
    T.tube([(0.0, -0.115, 0.03), (0.02, -0.14, 0.094), (0.045, -0.15, 0.08), (0.05, -0.148, 0.04)], 0.0008, (0, 0, 0), M("FabricWhite"), seg=4)
    T.box((0.018, 0.001, 0.022), (0.05, -0.149, 0.03), M("PaintRed"), bevel=0)


@asset("frying_pan", "apt_kitchen", "Non-stick frying pan with old oil and a wooden spatula", dims=(0.49, 0.27, 0.075), collider="box", tol=0.12,
       notes="stands on the front-left hob plate")
def frying_pan():
    blk = M.paint("AptWetPanBlack", (0.03, 0.03, 0.033), rough=0.55)
    c = (-0.10, 0, 0)
    T.lathe([(0, 0), (0.105, 0), (0.115, 0.004), (0.133, 0.042), (0.135, 0.045), (0.131, 0.045), (0.113, 0.008), (0, 0.006)], c, blk, seg=28)
    T.lathe([(0, 0.0065), (0.10, 0.0068), (0.108, 0.010), (0, 0.0075)], c, M("ClearBrown"), seg=20)
    rng = np.random.default_rng(8)
    for i in range(7):
        T.box((0.008, 0.005, 0.002), (c[0] + rng.uniform(-0.07, 0.07), rng.uniform(-0.07, 0.07), 0.0085), M.paint("AptWetBurnt", (0.16, 0.09, 0.04), rough=0.8),
              bevel=0.0008, seg=1, rot=(0, 0, rng.uniform(0, 180)))
    T.box((0.05, 0.03, 0.01), (0.05, 0, 0.042), M("SteelBrushed"), bevel=0.003)
    for sy in (-0.008, 0.008):
        T.cyl(0.004, 0.003, (0.032, sy, 0.044), M("Chrome"), seg=8, axis='x', bevel=0.001)
    T.box((0.18, 0.028, 0.018), (0.152, 0, 0.056), M("PlasticBlack"), bevel=0.008, seg=3, rot=(0, -9, 0))
    T.torus(0.009, 0.003, (0.245, 0, 0.07), M("SteelBrushed"), seg=12, rseg=5, rot=(0, -9, 0))
    wood = M("WoodPine")
    T.tube([(-0.15, -0.035, 0.013), (-0.02, 0.118, 0.056)], 0.006, (0, 0, 0), wood, seg=6, smooth=0)
    T.box((0.05, 0.075, 0.005), (-0.172, -0.06, 0.011), wood, bevel=0.002, rot=(-14, 0, -40))


@asset("saucepan_lidded", "apt_kitchen", "Stainless saucepan with lid, cold pasta water inside", dims=(0.35, 0.18, 0.148), collider="box", tol=0.1,
       interact="lift the lid (part lid, slides 0.15 m up)")
def saucepan_lidded():
    st = M("SteelBrushed")
    c = (-0.07, 0, 0)
    T.lathe([(0, 0), (0.08, 0), (0.085, 0.004), (0.085, 0.10), (0.089, 0.102), (0.085, 0.104), (0.081, 0.10), (0.081, 0.006), (0, 0.006)], c, st, seg=26)
    T.lathe([(0, 0.05), (0.081, 0.05), (0.081, 0.052), (0, 0.052)], c, M.paint("AptWetStarch", (0.78, 0.74, 0.60), rough=0.2), seg=20)
    T.box((0.035, 0.022, 0.012), (0.027, 0, 0.086), st, bevel=0.003)
    T.box((0.15, 0.024, 0.016), (0.115, 0, 0.09), M("PlasticBlack"), bevel=0.007, seg=3, rot=(0, -3, 0))
    T.cyl(0.004, 0.02, (0.18, 0, 0.094), M("SteelDark"), seg=8, axis='y', bevel=0)
    T.part("lid", (-0.07, 0, 0.104), slide=(0, 0, 0.15))
    T.lathe([(0, 0), (0.088, 0), (0.089, 0.004), (0.06, 0.013), (0.02, 0.019), (0, 0.02)], (-0.07, 0, 0.104), st, seg=26, part="lid")
    T.cyl(0.006, 0.012, (-0.07, 0, 0.128), st, seg=8, bevel=0.001, part="lid")
    T.lathe([(0, 0), (0.014, 0), (0.019, 0.006), (0.017, 0.013), (0, 0.014)], (-0.07, 0, 0.133), M("PlasticBlack"), seg=14, part="lid")
    T.cyl(0.002, 0.002, (-0.02, 0.03, 0.118), M("SteelDark"), seg=6, bevel=0, part="lid")           # steam hole


@asset("chopping_board_bread", "apt_kitchen", "Chopping board with half a loaf, two slices and the bread knife", dims=(0.36, 0.24, 0.105), collider="box",
       tol=0.12, interact="eat a slice of bread")
def chopping_board_bread():
    board = T.box((0.36, 0.24, 0.018), (0, 0, 0.009), M("LaminateBeech"), bevel=0.005, seg=2)
    cut(board, T.cutter_cyl(0.012, 0.05, (0.15, 0.09, 0.009), axis='z'))
    crust, crumb = M.paint("AptWetCrust", (0.45, 0.27, 0.11), rough=0.8), M.paint("AptWetCrumb", (0.84, 0.76, 0.58), rough=0.9)
    loaf = T.soft((0.24, 0.115, 0.085), (-0.05, 0.05, 0.059), crust, puff=0.95, wrinkle=0.002, seed=4, res=14, pinch=0.85)
    cut(loaf, T.cutter_box((0.2, 0.2, 0.2), (0.12, 0.05, 0.06)))
    T.lathe([(0, 0), (1, 0), (1, 0.002), (0, 0.002)], (0.0195, 0.05, 0.059), crumb, seg=16, scale=(0.036, 0.049, 1), rot=(0, 90, 0))
    for i in range(3):
        T.box((0.05, 0.002, 0.002), (-0.12 + i * 0.045, 0.05, 0.1), crumb, bevel=0, rot=(0, 0, 55))
    for i, (x, y, a) in enumerate(((0.085, 0.0, 20), (0.10, 0.03, -12))):
        T.rbox((0.094, 0.010, 0.074), (x, y, 0.024 + i * 0.011), crust, radius=0.03, bevel=0.001, rot=(90 + i * 6, 0, a))
        T.rbox((0.086, 0.012, 0.066), (x, y, 0.024 + i * 0.011), crumb, radius=0.027, bevel=0.001, rot=(90 + i * 6, 0, a))
    T.box((0.11, 0.022, 0.016), (-0.115, -0.085, 0.026), M("PlasticBlack"), bevel=0.006, seg=2, rot=(0, 0, 4))
    T.box((0.20, 0.028, 0.0016), (0.04, -0.074, 0.024), M("SteelBrushed"), bevel=0.0005, seg=1, rot=(0, 0, 4))
    for i in range(16):
        T.box((0.006, 0.004, 0.003), (-0.052 + i * 0.012, -0.0895 + i * 0.012 * 0.07, 0.024), M("SteelBrushed"), bevel=0, rot=(0, 0, 49))
    rng = np.random.default_rng(6)
    for i in range(14):
        T.box((0.004, 0.003, 0.002), (rng.uniform(-0.02, 0.16), rng.uniform(-0.05, 0.10), 0.019), crumb, bevel=0, rot=(0, 0, rng.uniform(0, 90)))


def _utensil(kind):
    wood, st = M("WoodPine"), M("SteelBrushed")
    if kind == "spoon":
        T.tube([(0, 0, 0), (0, 0, 0.25)], 0.006, (0, 0, 0), wood, seg=6, smooth=0)
        T.lathe([(0, -1), (0.6, -0.8), (1, 0), (0.7, 0.75), (0, 1)], (0, 0, 0.28), wood, seg=10, scale=(0.024, 0.007, 0.038))
    elif kind == "spatula":
        T.tube([(0, 0, 0), (0, 0, 0.22)], 0.006, (0, 0, 0), M("PlasticBlack"), seg=6, smooth=0)
        T.box((0.065, 0.004, 0.085), (0, 0, 0.255), M("PlasticBlack"), bevel=0.002)
        for i in range(3):
            T.box((0.006, 0.006, 0.05), (-0.018 + i * 0.018, 0, 0.26), M("PlasticDark"), bevel=0.001)
    elif kind == "whisk":
        T.tube([(0, 0, 0), (0, 0, 0.13)], 0.007, (0, 0, 0), st, seg=8, smooth=0)
        for a in (0, 45, 90, 135):
            T.tube([(0, 0, 0.13), rz((0.028, 0, 0.20), a), rz((0.024, 0, 0.27), a), (0, 0, 0.30), rz((-0.024, 0, 0.27), a), rz((-0.028, 0, 0.20), a), (0, 0, 0.13)],
                   0.0012, (0, 0, 0), st, seg=4, smooth=4)
    else:
        T.tube([(0, 0, 0), (0, 0, 0.27), (0, -0.01, 0.285)], 0.004, (0, 0, 0), st, seg=6, smooth=2)
        T.lathe([(0, 0), (0.02, 0.004), (0.035, 0.02), (0.038, 0.035), (0.035, 0.035), (0.03, 0.02), (0, 0.008)], (0, -0.045, 0.262), st, seg=12, rot=(-40, 0, 0))


@asset("utensil_jar", "apt_kitchen", "Stoneware jar with cooking utensils: wooden spoon, spatula, whisk, ladle", dims=(0.13, 0.14, 0.345), collider="box",
       tol=0.2, budget=5000)
def utensil_jar():
    T.lathe([(0, 0), (0.05, 0), (0.055, 0.005), (0.058, 0.15), (0.054, 0.15), (0.051, 0.008), (0, 0.008)], (0, 0, 0), M.gloss("AptWetJarCream", (0.80, 0.76, 0.64), rough=0.2), seg=22)
    for z in (0.105, 0.125):
        T.lathe([(0.0572, z), (0.0582, z + 0.004), (0.0578, z + 0.012)], (0, 0, 0), M("PaintBlue"), seg=22)
    for kind, tilt, a in (("spoon", 13, 20), ("spatula", 14, 140), ("whisk", 12, 250), ("ladle", 10, 320), ("spoon", 6, 80)):
        mk = T.mark()
        _utensil(kind)
        obs = T.since(mk)
        T.move(obs, rot=(tilt, 0, 0))
        T.move(obs, rot=(0, 0, a))
        d = rz((0, 0.02, 0), a)
        T.move(obs, by=(d[0], d[1], 0.012))


@asset("mug_rigi", "apt_kitchen", "The player's own mug: yellow souvenir mug from the Rigi", dims=(0.112, 0.08, 0.095), collider="box", tol=0.12, lod=False,
       story="your mug; some nights it turns up on the office desk at the station", interact="FamiliarityProp target (mug_at_station)")
def mug_rigi():
    y = M.gloss("AptWetMugYellow", (0.86, 0.68, 0.14), rough=0.16)
    mug((-0.016, 0, 0), y, ha=0, lid="aw_mug", seg=24)
    T.lathe([(0, 0.0085), (0.034, 0.0085), (0.036, 0.012), (0.0355, 0.0125), (0, 0.0095)], (-0.016, 0, 0), M.gloss("AptWetCoffee", (0.06, 0.03, 0.015)), seg=16)
    T.torus(0.0358, 0.0008, (-0.016, 0, 0.06), M.paint("AptWetCoffeeRing", (0.40, 0.28, 0.16), rough=0.5), seg=18, rseg=4)


@asset("crockery_set", "apt_kitchen", "Clean crockery: stack of plates with bowls, two mugs, three glasses", dims=(0.49, 0.27, 0.125), collider="box", tol=0.1,
       budget=5000, notes="shelf dressing; the same pieces stand in kitchen_wall_cabinet")
def crockery_set():
    for i in range(5):
        plate((-0.115, 0, i * 0.008), 0.13, rot=(0, 0, i * 31))
    blue = M.gloss("AptWetGlazeBlue", (0.14, 0.26, 0.42), rough=0.15)
    for i in range(2):
        bowl((-0.115, 0, 0.04 + i * 0.022), 0.07, 0.06, mat=blue if i else None)
    mug((0.075, 0.075, 0), M("Ceramic"), ha=40)
    mug((0.185, 0.07, 0), M.gloss("AptWetMugBlue", (0.12, 0.25, 0.45)), ha=-30)
    for x, y in ((0.06, -0.07), (0.135, -0.055), (0.21, -0.065)):
        glass((x, y, 0))


@asset("fruit_bowl", "apt_kitchen", "Fruit bowl: two apples, an orange, bananas past their best", dims=(0.30, 0.30, 0.125), collider="box", tol=0.12,
       budget=5000, interact="eat an apple")
def fruit_bowl():
    T.lathe([(0, 0), (0.06, 0), (0.065, 0.008), (0.06, 0.014), (0.11, 0.045), (0.15, 0.08), (0.146, 0.082), (0.105, 0.052), (0.05, 0.022), (0, 0.02)], (0, 0, 0),
            M.gloss("AptWetGlazeGreen", (0.30, 0.42, 0.30), rough=0.18), seg=28)
    ap = [(0, 0.008), (0.018, 0), (0.034, 0.01), (0.039, 0.035), (0.033, 0.058), (0.015, 0.068), (0, 0.06)]
    for (x, y, z, m, rot) in ((-0.06, -0.03, 0.03, M.gloss("AptWetAppleRed", (0.60, 0.10, 0.08), rough=0.3), (10, -8, 0)),
                              (0.01, 0.07, 0.032, M.gloss("AptWetAppleGreen", (0.50, 0.62, 0.18), rough=0.3), (-12, 6, 40))):
        T.lathe(ap, (x, y, z), m, seg=14, rot=rot)
        T.tube([(x, y, z + 0.06), (x + 0.004, y, z + 0.078)], 0.0012, (0, 0, 0), M("WoodWalnut"), seg=4, smooth=0)
    s = [(0, -1), (0.5, -0.87), (0.87, -0.5), (1, 0), (0.87, 0.5), (0.5, 0.87), (0, 1)]
    T.lathe(s, (0.065, -0.035, 0.062), M.paint("AptWetOrange", (0.90, 0.45, 0.05), rough=0.55), seg=14, scale=(0.038, 0.038, 0.036))
    T.cyl(0.003, 0.002, (0.065, -0.035, 0.098), M("Leaf"), seg=6, bevel=0)
    ban = M.paint("AptWetBanana", (0.86, 0.70, 0.16), rough=0.5)
    for k, (dz, a) in enumerate(((0.0, 0), (0.012, 14))):
        pts = [(math.cos(math.radians(t)) * 0.10, math.sin(math.radians(t)) * 0.10 - 0.04 - k * 0.012, 0.075 + dz + 0.012 * abs(t - 135) / 45) for t in range(75, 196, 20)]
        pts = [rz(p, a) for p in pts]
        T.tube(pts, 0.017, (0, 0, 0), ban, seg=6, smooth=3, radii=[0.005, 0.013, 0.016, 0.017, 0.017, 0.017, 0.016, 0.014, 0.011, 0.006])
        T.cyl(0.005, 0.008, pts[0], M("WoodWalnut"), seg=6, bevel=0.001, rot=(0, 80, a))
        T.cyl(0.004, 0.004, pts[-1], M("PlasticBlack"), seg=6, bevel=0.001)
    brown = M.paint("AptWetBananaSpot", (0.30, 0.18, 0.06), rough=0.6)
    for t in (100, 130, 160):
        T.cyl(0.006, 0.002, (math.cos(math.radians(t)) * 0.10, math.sin(math.radians(t)) * 0.10 - 0.04, 0.0925 + 0.012 * abs(t - 135) / 45), brown, seg=6, bevel=0)


@asset("dish_soap_sponge", "apt_kitchen", "Washing-up kit: dish soap, sponge, dish brush", dims=(0.24, 0.125, 0.225), collider="box", tol=0.12)
def dish_soap_sponge():
    bx = -0.075
    prof = [(0, 0), (0.036, 0), (0.04, 0.008), (0.04, 0.11), (0.03, 0.15), (0.014, 0.175), (0.014, 0.19), (0, 0.19)]
    T.lathe(prof, (bx, 0.015, 0), M.clear("AptWetSoapYellow", (0.80, 0.74, 0.10), 0.75), seg=18, scale=(1, 0.62, 1))
    T.cyl(0.0145, 0.022, (bx, 0.015, 0.198), M("PlasticWhite"), seg=12, bevel=0.003)
    T.cyl(0.006, 0.016, (bx, 0.015, 0.216), M("PlasticRed"), seg=8, bevel=0.002)
    m, r = LP.use("aw_dishsoap")
    T.quad(0.06, 0.076, (bx, 0.015 - 0.0252, 0.068), m, r)
    T.box((0.095, 0.065, 0.027), (0.05, -0.022, 0.0135), M.plastic("AptWetSponge", (0.88, 0.74, 0.20), rough=0.95), bevel=0.007, seg=2, rot=(0, 0, 14))
    T.box((0.095, 0.065, 0.008), (0.05, -0.022, 0.030), M.fabric("AptWetScourGreen", (0.10, 0.32, 0.18)), bevel=0.003, rot=(0, 0, 14))
    T.tube([(-0.02, 0.045, 0.012), (0.04, 0.042, 0.016), (0.085, 0.04, 0.026)], 0.006, (0, 0, 0), M("PlasticWhite"), seg=6)
    T.cyl(0.024, 0.012, (0.098, 0.039, 0.03), M("PlasticWhite"), seg=12, bevel=0.004)
    T.cyl(0.023, 0.022, (0.098, 0.039, 0.012), M.fabric("AptWetBristle", (0.20, 0.35, 0.60)), seg=12, bevel=0.003)


# ================================================================================================ kitchen wall things

@asset("tea_towel_hooks", "apt_kitchen", "Hook rail with a hanging tea towel and a pot holder", dims=(0.34, 0.055, 0.555), wall=True, collider="none", tol=0.15,
       notes="z = 0 is the lower edge of the towel; mount so that the rail is at 1.45 m (z = 0 at 0.92 m)")
def tea_towel_hooks():
    T.box((0.30, 0.012, 0.04), (0, -0.006, 0.53), M("WoodPine"), bevel=0.003)
    for x in (-0.10, 0.0, 0.10):
        T.tube([(x, -0.012, 0.535), (x, -0.04, 0.53), (x, -0.047, 0.515), (x, -0.038, 0.505)], 0.003, (0, 0, 0), M("Chrome"), seg=6)
        T.cyl(0.008, 0.003, (x, -0.0135, 0.535), M("Chrome"), seg=10, axis='y', bevel=0.001)
    base, red = M.fabric("AptWetTeaTowel", (0.80, 0.78, 0.70)), M("FabricRed")

    def fn(U, V):
        wd = 0.025 + 0.165 * min(1.0, V * 2.0) ** 0.6
        k = min(1.0, V * 3)
        x = -0.085 + (U - 0.5) * wd + 0.012 * V
        y = -0.028 - 0.011 * (1 + math.sin(U * 5 * math.pi + 0.5)) * k - 0.012 * (1 - k)
        return (x, y, 0.505 * (1 - V) + 0.012 * (U - 0.5) ** 2 * 4 * V)
    cloth(fn, base, res=(26, 16), thickness=0.003, bands=[(0, 0.07, base), (0.07, 0.12, red), (0.12, 0.16, base), (0.16, 0.19, red), (0.19, 0.81, base),
                                                          (0.81, 0.84, red), (0.84, 0.88, base), (0.88, 0.93, red), (0.93, 1.0, base)])
    T.soft((0.03, 0.03, 0.035), (-0.085, -0.04, 0.50), base, puff=0.9, wrinkle=0.002, seed=2, res=6, pinch=0.9)
    pad = M.fabric("AptWetPadCheck", (0.55, 0.20, 0.16))
    T.soft((0.17, 0.17, 0.018), (0.10, -0.03, 0.385), pad, puff=0.4, wrinkle=0.002, seed=5, res=8, pinch=0.4, rot=(90, 0, 0))
    T.frame((0.11, 0.11), 0.004, 0.004, (0.10, -0.0405, 0.385), M("FabricWhite"), bevel=0.001)
    T.tube([(0.10, -0.03, 0.47), (0.095, -0.04, 0.50), (0.10, -0.045, 0.513), (0.105, -0.04, 0.50), (0.10, -0.03, 0.47)], 0.002, (0, 0, 0), pad, seg=4)


@asset("wall_clock_kitchen", "apt_kitchen", "Round kitchen wall clock, red plastic rim", dims=(0.29, 0.045, 0.29), wall=True, collider="none",
       interact="hands are parts hand_hour, hand_minute, hand_second (turn about Y, pivot in the middle)",
       notes="z = 0 is the lowest point; hang with the centre at about 1.95 m. Shows ten to three")
def wall_clock_kitchen():
    c = (0, 0, 0.145)
    T.lathe([(0, 0), (0.145, 0), (0.145, 0.03), (0.136, 0.042), (0.126, 0.042), (0.122, 0.014), (0, 0.014)], c, M.gloss("AptWetClockRed", (0.55, 0.08, 0.06), rough=0.2),
            seg=36, rot=(90, 0, 0))
    disc_label(0.1225, (0, -0.0145, 0.145), "aw_clock")
    for nm, size, ang, m, dy in (("hand_hour", (0.011, 0.002, 0.07), 85, "PlasticBlack", -0.019), ("hand_minute", (0.007, 0.002, 0.105), 300, "PlasticBlack", -0.022),
                                 ("hand_second", (0.002, 0.0015, 0.115), 195, "PlasticRed", -0.025)):
        T.part(nm, (0, dy, 0.145), (0, 1, 0), angle=360)
        ob = T.box(size, (0, dy, 0.145 + size[2] * 0.36), M(m), bevel=0.0008, seg=1, part=nm)
        T.move(ob, rot=(0, ang, 0), about=c)
        T.cyl(0.007 if nm != "hand_second" else 0.004, 0.003, (0, dy, 0.145), M(m), seg=10, axis='y', bevel=0.0005, part=nm)
    T.cyl(0.125, 0.002, (0, -0.037, 0.145), M("GlassClear"), seg=32, axis='y', bevel=0, name="glass")


@asset("spice_rack", "apt_kitchen", "Wooden wall spice rack with nine jars", dims=(0.36, 0.075, 0.30), wall=True, collider="box", budget=7000, maxmats=16,
       notes="z = 0 is the bottom edge; mount at 1.25 m on the backsplash")
def spice_rack():
    w = M("WoodPine")
    for sx in (-1, 1):
        T.box((0.012, 0.07, 0.30), (sx * 0.174, -0.035, 0.15), w, bevel=0.003)
    for z in (0.005, 0.155):
        T.box((0.336, 0.07, 0.01), (0, -0.035, z), w, bevel=0.002)
        T.box((0.336, 0.008, 0.04), (0, -0.004, z + 0.085), w, bevel=0.002)
        T.tube([(-0.17, -0.068, z + 0.04), (0.17, -0.068, z + 0.04)], 0.003, (0, 0, 0), M("Chrome"), seg=6, smooth=0)
    k = 0
    for row, z in enumerate((0.01, 0.16)):
        for i in range(5):
            name, colr = SPICES[k]
            k += 1
            if row == 1 and i == 3:
                continue
            at = (-0.128 + i * 0.064, -0.036, z)
            T.lathe([(0, 0), (0.022, 0), (0.024, 0.004), (0.024, 0.07), (0.019, 0.078), (0.019, 0.085), (0.017, 0.085), (0.017, 0.078), (0.022, 0.07), (0.022, 0.004), (0, 0.003)],
                    at, M("GlassClear"), seg=12, name="glass")
            fill = 0.02 + 0.045 * ((k * 37) % 10) / 10
            T.lathe([(0, 0.004), (0.0215, 0.004), (0.0215, fill), (0, fill + 0.003)], at, M.paint("AptWetSpice" + name.title(), colr, rough=0.9), seg=10)
            T.cyl(0.021, 0.014, (at[0], at[1], z + 0.09), M("PlasticRed" if k == 4 else "PlasticBlack"), seg=12, bevel=0.003)
            m, r = LP.use("aw_spice_" + name.lower())
            T.quad(0.034, 0.019, (at[0], at[1] - 0.0245, z + 0.058), m, r)


@asset("paper_towel_holder", "apt_kitchen", "Kitchen roll on a wooden stand, one sheet half torn off", dims=(0.19, 0.15, 0.30), collider="box", tol=0.12)
def paper_towel_holder():
    w = M("LaminateBeech")
    T.lathe([(0, 0), (0.07, 0), (0.073, 0.004), (0.07, 0.012), (0, 0.012)], (0, 0, 0), w, seg=24)
    T.cyl(0.009, 0.28, (0, 0, 0.152), w, seg=10, bevel=0.002)
    T.lathe([(0, 0), (0.014, 0.002), (0.016, 0.01), (0, 0.016)], (0, 0, 0.284), w, seg=12)
    T.lathe([(0.02, 0.012), (0.055, 0.012), (0.0575, 0.016), (0.0575, 0.236), (0.055, 0.24), (0.02, 0.24), (0.02, 0.012)], (0, 0, 0), M("Paper"), seg=24)
    T.lathe([(0.018, 0.012), (0.0202, 0.012), (0.0202, 0.241), (0.018, 0.241), (0.018, 0.012)], (0, 0, 0), M("Cardboard"), seg=12)

    def fn(U, V):
        x = U * 0.115
        return (x, -0.0585 - 0.03 * U * U + 0.004 * math.sin(V * 9) * U, 0.018 + V * 0.216 - 0.02 * U * U * (1 - V))
    cloth(fn, M("Paper"), res=(8, 8), thickness=0.001)
    for i in range(5):
        T.lathe([(0.0578, 0.05 + i * 0.04), (0.0582, 0.0505 + i * 0.04)], (0, 0, 0), M("PlasticLight"), seg=24)      # embossed bands


@asset("kitchen_shelf_food", "apt_kitchen", "Wall shelf with dry food: cereal, pasta, instant noodles, coffee", dims=(0.80, 0.22, 0.485), wall=True,
       collider="box", budget=9000, maxmats=16, tol=0.1, interact="food pickups stand on the board (top at z = 0.20)",
       notes="z = 0 is the lower end of the brackets; mount the board top at about 1.45 m")
def kitchen_shelf_food():
    T.box((0.80, 0.22, 0.02), (0, -0.11, 0.19), M("LaminateBeech"), bevel=0.003)
    for sx in (-1, 1):
        T.extrude([(-0.19, 0.165), (0, 0), (0, 0.18), (-0.19, 0.18)], 0.004, (sx * 0.30, 0, 0), M("PaintWhite"), bevel=0.001, rot=(0, 0, 90))
        T.box((0.025, 0.003, 0.18), (sx * 0.30, -0.0015, 0.09), M("PaintWhite"), bevel=0.001)
        T.box((0.025, 0.19, 0.003), (sx * 0.30, -0.095, 0.1785), M("PaintWhite"), bevel=0.001)
        for z in (0.03, 0.15):
            T.cyl(0.004, 0.002, (sx * 0.30, -0.004, z), M("ZincShelf"), seg=8, axis='y', bevel=0)
    PL.put("cereal_box", (-0.28, -0.10, 0.20), (0, 0, 8), seg=8)
    PL.put("pasta_bag", (-0.10, -0.10, 0.20), (0, 0, -5), seg=8)
    PL.put("noodle_cup", (0.04, -0.11, 0.20), seg=8)
    PL.put("noodle_cup", (0.15, -0.10, 0.20), (0, 0, 25), seg=8)
    PL.put("instant_coffee_jar", (0.25, -0.09, 0.20), (0, 0, -15), seg=8)
    PL.put("tea_box", (0.32, -0.15, 0.20), (0, 0, 80), seg=8)
    PL.put("ravioli_tin", (0.04, -0.045, 0.20), seg=8)
    PL.put("peanuts_bag", (-0.19, -0.16, 0.20), (0, 0, 15), seg=8)


@asset("note_shopping_list", "apt_kitchen", "Handwritten shopping list under a magnet, with an old receipt", dims=(0.10, 0.012, 0.165), wall=True,
       collider="none", lod=False, tol=0.25, notes="z = 0 is the lower edge; for the fridge door or a pin board")
def note_shopping_list():
    T.box((0.058, 0.0006, 0.15), (-0.018, -0.0004, 0.075), M("Paper"), bevel=0, rot=(0, -4, 0))
    for i in range(7):
        T.box((0.04, 0.0003, 0.002), (-0.02 + 0.0010 * i, -0.0009, 0.02 + i * 0.016), M("PlasticGrey"), bevel=0, rot=(0, -4, 0))
    m, r = LP.use("aw_list")
    T.box((0.085, 0.0006, 0.124), (0.006, -0.0014, 0.095), M("Paper"), bevel=0, rot=(0, 3, 0))
    T.quad(0.085, 0.124, (0.006, -0.0018, 0.095), m, r, rot=(0, 3, 0))
    T.lathe([(0, 0), (0.014, 0), (0.014, 0.004), (0.011, 0.0075), (0, 0.008)], (0.004, -0.0018, 0.148), M("PlasticRed"), seg=16, rot=(90, 0, 0))


# ================================================================================================ bathroom artwork

def _brand(lid, w, h, base, band, name, sub, ink=WHITE, font="black", icon=None, small="250 ml"):
    el = [("fill", base), ("rect", 0, 0.38, 1, 0.34, band), ("text", name, 0.5, 0.55, 0.17, ink, font), ("text", sub, 0.5, 0.25, 0.085, BLACK, "regular"),
          ("text", small, 0.5, 0.08, 0.06, BLACK, "regular")]
    if icon:
        el.append(("icon", icon, 0.5, 0.86, 0.2, band))
    LP.label(lid, w, h, el, smooth=0.5, atlas=A)


_brand("aw_sh1", 300, 170, (0.88, 0.93, 0.80), GREEN, "ALPA", "Kräuter Shampoo", icon="leaf")
_brand("aw_sh2", 300, 170, (0.75, 0.87, 0.95), BLUE, "SEEFRISCH", "Duschgel 2 in 1", icon="drop")
_brand("aw_sh3", 300, 150, (0.96, 0.90, 0.80), (0.60, 0.30, 0.10), "Honigmilch", "Pflegespülung", font="script")
_brand("aw_soap", 260, 150, (0.92, 0.88, 0.96), (0.42, 0.28, 0.60), "LAVANDA", "Flüssigseife", small="300 ml")
_brand("aw_deo", 260, 200, (0.10, 0.12, 0.16), (0.75, 0.76, 0.78), "NORDWAND", "Deo Spray 48 h", ink=BLACK, small="150 ml")
_brand("aw_clean1", 220, 200, (0.95, 0.95, 0.95), (0.15, 0.50, 0.75), "PUTZFEE", "Badreiniger", icon="star", small="750 ml")
_brand("aw_clean2", 300, 180, (0.10, 0.30, 0.60), YELLOW, "KALK-EX", "WC-Gel  Meeresfrische", ink=BLACK, small="750 ml")
_brand("aw_med1", 220, 130, WHITE, (0.80, 0.15, 0.15), "Dolomed 500", "20 Filmtabletten", small="bei Kopfschmerzen und Fieber")
_brand("aw_med2", 180, 240, WHITE, (0.20, 0.22, 0.50), "NOCTURIN", "Schlaftabletten 30 Stk.", small="nur kurzfristig anwenden", icon="star")
_brand("aw_med3", 220, 130, (0.90, 0.95, 0.90), GREEN, "Pflästerli", "20 Schnellverbände", icon="plus", small="wasserfest")
_brand("aw_tooth", 300, 90, WHITE, (0.10, 0.45, 0.65), "DENTA weiss", "Zahnpasta mit Fluorid", small="75 ml")
_brand("aw_cream", 200, 200, (0.95, 0.95, 0.97), (0.10, 0.20, 0.50), "HANDWOHL", "Creme", small="150 ml")
LP.label("aw_tp", 300, 260, [("fill", (0.85, 0.92, 0.98)), ("ellipse", 0.5, 0.58, 0.42, 0.26, BLUE), ("text", "SAMTWEICH", 0.5, 0.60, 0.13, WHITE, "black"),
                             ("text", "3-lagig", 0.5, 0.47, 0.07, YELLOW, "bold"), ("text", "8 Rollen  -  Toilettenpapier", 0.5, 0.18, 0.06, BLUE, "bold"),
                             ("icon", "leaf", 0.86, 0.86, 0.14, GREEN)], smooth=0.6, atlas=A)
LP.label("aw_deterg", 300, 390, [("fill", (0.10, 0.35, 0.70)), ("rect", 0, 0, 1, 0.10, (0.10, 0.35, 0.70)), ("icon", "mountain", 0.5, 0.60, 0.50, WHITE, (0.80, 0.90, 1.0)),
                                 ("rect", 0, 0.14, 1, 0.20, RED), ("text", "WEISSER BERG", 0.5, 0.245, 0.085, WHITE, "black"),
                                 ("text", "Vollwaschmittel", 0.5, 0.88, 0.06, WHITE, "bold"), ("text", "40 Waschgänge", 0.5, 0.80, 0.04, YELLOW, "bold"),
                                 ("icon", "sun", 0.84, 0.90, 0.12, YELLOW)], smooth=0.4, atlas=A)
LP.label("aw_wm", 512, 150, [
    ("fill", (0.80, 0.80, 0.78)), ("text", "LAVARA", 0.10, 0.70, 0.22, (0.15, 0.25, 0.50), "black"), ("text", "1200 U/min   5 kg", 0.10, 0.36, 0.11, BLACK, "regular"),
    ("circle", 0.43, 0.5, 0.40, (0.72, 0.72, 0.70)),
] + [("text", t, 0.43 + math.sin(math.radians(a)) * 0.165, 0.5 + math.cos(math.radians(a)) * 0.40, 0.075, BLACK, "cond")
     for t, a in (("AUS", 0), ("Koch 95", 40), ("Bunt 60", 80), ("Bunt 40", 120), ("Pflege", 160), ("Fein 30", 200), ("Wolle", 240), ("Spülen", 280), ("Pumpen", 320))] + [
    ("text", "Start", 0.70, 0.22, 0.10, BLACK, "bold"), ("text", "Spar", 0.80, 0.22, 0.10, BLACK, "bold"), ("text", "Vorw.", 0.90, 0.22, 0.10, BLACK, "bold")],
    smooth=0.5, atlas=A)
_scale = [("fill", WHITE)]
for _i in range(0, 60):
    _a = math.radians(_i * 6)
    _scale.append(("line", 0.5 + math.sin(_a) * (0.36 if _i % 5 == 0 else 0.41), 0.5 + math.cos(_a) * (0.36 if _i % 5 == 0 else 0.41), 0.5 + math.sin(_a) * 0.46,
                   0.5 + math.cos(_a) * 0.46, 0.012 if _i % 5 == 0 else 0.005, BLACK))
    if _i % 5 == 0:
        _scale.append(("text", str(_i * 2), 0.5 + math.sin(_a) * 0.27, 0.5 + math.cos(_a) * 0.27, 0.07, BLACK, "bold"))
_scale.append(("text", "kg", 0.5, 0.5, 0.07, RED, "bold"))
LP.label("aw_scale", 200, 200, _scale, smooth=0.4, atlas=A)


def mirror():
    return M.paint("AptWetMirror", (0.80, 0.84, 0.84), metal=1.0, rough=0.035, tex=None)


def pack(size, at, lid, mat="PlasticWhite", rot=(0, 0, 0), part="main"):
    """Small printed cardboard box: body + label on the front face. `at` = bottom centre."""
    c = (at[0], at[1], at[2] + size[2] / 2)
    T.box(size, c, M(mat) if isinstance(mat, str) else mat, bevel=0.0015, seg=1, rot=rot, part=part)
    m, r = LP.use(lid)
    T.quad(size[0] * 0.96, size[2] * 0.96, tuple(T.xf(c, rot) @ Vector((0, -size[1] / 2 - 0.0005, 0))), m, r, rot=rot, part=part)


def bottle(prof, at, mat, lid=None, band=None, r=None, cap=None, scale=(1, 1, 1), seg=14, rot=(0, 0, 0), part="main"):
    """Lathe bottle with an optional wrap label (band = (z0, z1), r = body radius) and cap = (material, radius, z, height)."""
    T.lathe(prof, at, mat, seg=seg, scale=scale, rot=rot, part=part, name="bottle")
    if lid:
        label_band(r, band[0], band[1], at, lid, seg=seg, scale=scale, rot=rot, part=part)
    if cap:
        cm, cr, cz, ch = cap
        T.lathe([(0, cz), (cr, cz), (cr, cz + ch - 0.002), (cr - 0.002, cz + ch), (0, cz + ch)], at, cm, seg=max(8, seg - 4), scale=scale, rot=rot, part=part, name="cap")


def tp_roll(at, rot=(0, 0, 0), part="main"):
    T.lathe([(0.021, 0), (0.052, 0), (0.055, 0.004), (0.055, 0.096), (0.052, 0.10), (0.021, 0.10), (0.021, 0)], at, M("Paper"), seg=18, rot=rot, part=part, name="roll")
    T.lathe([(0.019, 0.001), (0.0212, 0.001), (0.0212, 0.099), (0.019, 0.099), (0.019, 0.001)], at, M("Cardboard"), seg=10, rot=rot, part=part, name="core")


OVAL = (0.82, 1.15, 1)


# ================================================================================================ bathroom fixtures

@asset("toilet_wc", "apt_bathroom", "Close-coupled WC with cistern, seat and lid", dims=(0.39, 0.705, 0.806), collider="compound", budget=7000,
       interact="seat (part seat, -95 deg about X at the rear hinge) and lid (part lid, -100 deg); flush button on the cistern (part flush, slides 6 mm down)",
       notes="back of the cistern to the wall; the lid is modelled closed")
def toilet_wc():
    cer, pl = M("Ceramic"), M("PlasticWhite")
    c = (0, -0.10, 0)
    T.lathe([(0, 0), (0.12, 0), (0.125, 0.02), (0.11, 0.12), (0.14, 0.25), (0.215, 0.37), (0.225, 0.395), (0.19, 0.40), (0.16, 0.37), (0.12, 0.27), (0.06, 0.2), (0, 0.19)],
            c, cer, seg=28, scale=OVAL)
    T.lathe([(0, 0.22), (0.075, 0.22), (0, 0.221)], c, M("Water"), seg=16, scale=OVAL)
    T.torus(0.085, 0.0015, (0, -0.10, 0.235), M.paint("AptWetScale", (0.70, 0.68, 0.60), rough=0.8), seg=20, rseg=4)
    T.box((0.21, 0.24, 0.38), (0, 0.20, 0.19), cer, bevel=0.035, seg=3)
    T.box((0.36, 0.17, 0.045), (0, 0.235, 0.39), cer, bevel=0.012, seg=2)
    T.box((0.38, 0.165, 0.36), (0, 0.26, 0.59), cer, bevel=0.022, seg=3)
    T.box((0.39, 0.175, 0.03), (0, 0.26, 0.785), cer, bevel=0.01, seg=2)
    T.part("flush", (0, 0.26, 0.80), slide=(0, 0, -0.006))
    T.cyl(0.026, 0.01, (0, 0.26, 0.801), M("Chrome"), seg=18, bevel=0.003, part="flush")
    for sx in (-1, 1):
        T.cyl(0.011, 0.012, (sx * 0.105, 0.03, 0.03), pl, seg=10, bevel=0.004, rot=(0, sx * 20, 0))
        T.cyl(0.012, 0.02, (sx * 0.075, 0.135, 0.41), pl, seg=10, bevel=0.003)
    T.tube([(0.19, 0.345, 0.30), (0.19, 0.30, 0.30), (0.19, 0.29, 0.34), (0.19, 0.29, 0.42)], 0.007, (0, 0, 0), M("Chrome"), seg=8)
    T.cyl(0.012, 0.03, (0.19, 0.31, 0.30), M("Chrome"), seg=10, axis='y', bevel=0.002)
    T.part("seat", (0, 0.135, 0.41), (1, 0, 0), angle=-95)
    T.lathe([(0.135, 0.008), (0.14, 0), (0.22, 0), (0.226, 0.008), (0.22, 0.016), (0.14, 0.016), (0.135, 0.008)], (0, -0.10, 0.401), pl, seg=28, scale=OVAL, part="seat")
    T.part("lid", (0, 0.135, 0.42), (1, 0, 0), angle=-100)
    T.lathe([(0, 0), (0.222, 0), (0.227, 0.008), (0.21, 0.018), (0, 0.024)], (0, -0.10, 0.418), pl, seg=28, scale=OVAL, part="lid")
    T.collider((0, -0.08, 0.21), (0.38, 0.56, 0.42))
    T.collider((0, 0.26, 0.60), (0.39, 0.18, 0.40))


@asset("wash_basin_pedestal", "apt_bathroom", "Wash basin on a pedestal with mixer tap, plug and chain", dims=(0.56, 0.44, 0.975), collider="compound", budget=7000,
       tol=0.06, interact="tap lever (part lever, -28 deg about X); water runs into the bowl at (0, 0.05, 0.80)",
       notes="rim at 0.85 m; back to the wall")
def wash_basin_pedestal():
    cer = M("Ceramic")
    basin = T.box((0.56, 0.44, 0.17), (0, 0.01, 0.765), cer, bevel=0.05, seg=4)
    s = [(0, -1), (0.38, -0.92), (0.71, -0.71), (0.92, -0.38), (1, 0), (0.92, 0.38), (0.71, 0.71), (0.38, 0.92), (0, 1)]
    cut(basin, T.lathe(s, (0, -0.03, 0.85), None, seg=24, scale=(0.21, 0.15, 0.12), name="cutter"))
    T.lathe([(0, 0), (0.10, 0), (0.105, 0.01), (0.075, 0.10), (0.07, 0.5), (0.10, 0.69), (0, 0.69)], (0, 0.10, 0), cer, seg=20, scale=(1, 0.8, 1))
    T.cyl(0.022, 0.004, (0, -0.03, 0.7315), M("Chrome"), seg=14, bevel=0.001)
    T.cyl(0.013, 0.005, (0, -0.03, 0.732), M("PlasticBlack"), seg=10, bevel=0.001)
    T.cyl(0.012, 0.006, (0, 0.108, 0.80), M("Chrome"), seg=10, axis='y', bevel=0.001)
    mixer_tap((0, 0.17, 0.85), reach=0.12, rise=0.10)
    T.cyl(0.004, 0.006, (0.04, 0.185, 0.853), M("Chrome"), seg=8, bevel=0.001)
    T.tube([(0.04, 0.185, 0.856), (0.06, 0.13, 0.835), (0.085, 0.05, 0.775), (0.08, 0.0, 0.752)], 0.0013, (0, 0, 0), M("Chrome"), seg=4)
    T.cyl(0.021, 0.012, (0.08, -0.01, 0.745), M("Rubber"), seg=12, r2=0.024, bevel=0.002, rot=(8, -22, 0))
    T.torus(0.006, 0.0012, (0.08, -0.008, 0.754), M("Chrome"), seg=10, rseg=4, rot=(70, 0, 0))
    for sx, m in ((-1, "PlasticRed"), (1, "PlasticBlue")):
        T.tube([(sx * 0.06, 0.17, 0.69), (sx * 0.07, 0.19, 0.60), (sx * 0.08, 0.20, 0.56)], 0.005, (0, 0, 0), M("Chrome"), seg=6)
        T.cyl(0.011, 0.04, (sx * 0.08, 0.21, 0.55), M("Chrome"), seg=10, axis='y', bevel=0.002)
        T.cyl(0.008, 0.012, (sx * 0.08, 0.20, 0.535), M(m), seg=8, bevel=0.002)
    T.tube([(0, -0.03, 0.72), (0, -0.03, 0.66), (0, 0.06, 0.63), (0, 0.23, 0.63)], 0.016, (0, 0, 0), M("Chrome"), seg=8)
    T.lathe([(0, 0), (0.02, 0), (0.014, 0.0015), (0, 0.002)], (-0.20, 0.13, 0.85), M.paint("AptWetSoapScum", (0.70, 0.78, 0.70), rough=0.5), seg=8, scale=(1.6, 1, 1))
    T.collider((0, 0.01, 0.77), (0.56, 0.44, 0.18))
    T.collider((0, 0.10, 0.34), (0.20, 0.18, 0.68))


@asset("mirror_cabinet", "apt_bathroom", "Mirror cabinet with two mirror doors, medicines and toiletries inside", dims=(0.55, 0.152, 0.60), wall=True, collider="box",
       budget=8000, maxmats=16, interact="doors (parts door_l -105 deg, door_r +105 deg); the mirror fronts are the 'look in the mirror' target",
       notes="z = 0 is the bottom edge; mount at 1.20 m above the basin (centre at 1.50 m)")
def mirror_cabinet():
    white = M("LaminateWhite")
    carcass(0.55, 0.13, 0.60, 0.0, -0.065, white, shelves=(0.20, 0.40), t=0.014)
    for nm, sx, h in (("door_l", -1, "l"), ("door_r", 1, "r")):
        door(0.275, 0.60, (sx * 0.1375, -0.138, 0.30), white, nm, h, t=0.016, handle=False)
        T.box((0.267, 0.003, 0.592), (sx * 0.1375, -0.1475, 0.30), mirror(), bevel=0.0008, seg=1, part=nm, name="mirror")
        T.box((0.02, 0.012, 0.006), (sx * 0.02, -0.14, -0.001), M("Chrome"), bevel=0.002, part=nm)
    T.cyl(0.004, 0.0006, (-0.07, -0.1493, 0.22), M("PlasticWhite"), seg=6, axis='y', bevel=0, part="door_l")       # toothpaste specks
    T.cyl(0.003, 0.0006, (-0.10, -0.1493, 0.19), M("PlasticWhite"), seg=6, axis='y', bevel=0, part="door_l")
    T.cyl(0.0025, 0.0006, (0.05, -0.1493, 0.15), M("PlasticWhite"), seg=6, axis='y', bevel=0, part="door_r")
    z = 0.014
    pack((0.14, 0.035, 0.04), (-0.17, -0.07, z), "aw_tooth")
    pack((0.095, 0.03, 0.055), (0.0, -0.075, z), "aw_med3", rot=(0, 0, 8))
    bottle([(0, 0), (0.02, 0), (0.022, 0.004), (0.022, 0.12), (0.014, 0.135), (0, 0.135)], (0.13, -0.07, z), M("Aluminium"), "aw_deo", (0.015, 0.11), 0.022,
           (M("PlasticBlack"), 0.016, 0.135, 0.028), seg=12)
    T.lathe([(0, 0), (0.03, 0), (0.032, 0.004), (0.032, 0.035), (0, 0.035)], (0.21, -0.06, z), M("PlasticWhite"), seg=14)
    T.lathe([(0, 0.035), (0.033, 0.035), (0.033, 0.047), (0.03, 0.05), (0, 0.05)], (0.21, -0.06, z), M("PlasticBlue"), seg=14)
    z = 0.207
    pack((0.095, 0.035, 0.055), (-0.18, -0.07, z), "aw_med1", rot=(0, 0, -6))
    pack((0.095, 0.035, 0.055), (-0.175, -0.068, z + 0.0555), "aw_med1", rot=(0, 0, 5))
    pack((0.06, 0.035, 0.095), (-0.06, -0.075, z), "aw_med2", rot=(0, 0, 10))
    T.lathe([(0, 0), (0.02, 0), (0.022, 0.003), (0.022, 0.06), (0.016, 0.068), (0, 0.068)], (0.03, -0.06, z), M("ClearBrown"), seg=12)
    T.cyl(0.017, 0.016, (0.03, -0.06, z + 0.075), M("PlasticWhite"), seg=12, bevel=0.003)
    T.tube([(0.10, -0.09, z + 0.006), (0.20, -0.05, z + 0.008)], 0.005, (0, 0, 0), M("PlasticBlue"), seg=6, smooth=0)             # razor
    T.box((0.014, 0.04, 0.008), (0.205, -0.048, z + 0.008), M("PlasticDark"), bevel=0.002, rot=(0, 0, 22))
    T.box((0.004, 0.036, 0.002), (0.209, -0.05, z + 0.012), M("Chrome"), bevel=0, rot=(0, 0, 22))
    z = 0.407
    T.lathe([(0, 0), (0.03, 0), (0.03, 0.07), (0, 0.07)], (-0.17, -0.06, z), M("ClearPlastic"), seg=14)                           # cotton buds
    T.cyl(0.027, 0.055, (-0.17, -0.06, z + 0.03), M("FabricWhite"), seg=12, bevel=0.002)
    T.cyl(0.031, 0.008, (-0.17, -0.06, z + 0.074), M("PlasticBlue"), seg=14, bevel=0.002)
    T.box((0.11, 0.05, 0.03), (0.0, -0.065, z + 0.015), M("FabricWhite"), bevel=0.008, seg=2)                                        # gauze roll pack
    bottle([(0, 0), (0.018, 0), (0.02, 0.004), (0.02, 0.085), (0.01, 0.10), (0, 0.10)], (0.15, -0.06, z), M.clear("AptWetMouthwash", (0.10, 0.55, 0.50), 0.7),
           cap=(M("PlasticWhite"), 0.012, 0.10, 0.02), seg=12)


@asset("bathtub_shower", "apt_bathroom", "Enamel bathtub 1.70 m with rim mixer, shower hose and hand shower", dims=(1.70, 0.76, 0.80), collider="compound",
       budget=9000, tol=0.06, maxmats=13,
       interact="water surface is its own part (part water, slides 0.30 m down = drained; hide or show it); mixer handles are parts handle_hot / handle_cold (turn about Y)",
       notes="front (-Y) is the room side, the long axis is X, mixer and drain at the +X end. Rim at 0.56 m, floor of the tub at 0.14 m. "
             "Examine target 'bathtub' = part water")
def bathtub_shower():
    en, ch = M("EnamelWhite"), M("Chrome")
    tub = T.box((1.70, 0.75, 0.56), (0, 0, 0.28), en, bevel=0.012, seg=2)
    cut(tub, T.box((1.56, 0.61, 0.90), (0, 0, 0.59), None, bevel=0.13, seg=5, name="cutter"))
    T.frame((0.60, 0.40), 0.004, 0.002, (-0.35, -0.3755, 0.26), M("PaintGrey"), bevel=0)                    # access panel joint
    for sx in (-1, 1):
        T.cyl(0.006, 0.003, (-0.35 + sx * 0.28, -0.377, 0.43), ch, seg=8, axis='y', bevel=0.001)
    T.box((1.70, 0.004, 0.012), (0, -0.3765, 0.006), M("PlasticLight"), bevel=0.001)                          # silicone joint
    T.cyl(0.03, 0.004, (0.52, 0, 0.1415), ch, seg=16, bevel=0.001)
    T.cyl(0.018, 0.005, (0.52, 0, 0.142), M("PlasticBlack"), seg=12, bevel=0.001)
    T.cyl(0.03, 0.008, (0.775, 0, 0.42), ch, seg=16, axis='x', bevel=0.002)
    T.tube([(0.77, 0, 0.42), (0.74, 0.02, 0.30), (0.66, 0.05, 0.17), (0.60, 0.07, 0.148)], 0.0015, (0, 0, 0), ch, seg=4)
    T.cyl(0.024, 0.012, (0.59, 0.075, 0.148), M("Rubber"), seg=12, r2=0.027, bevel=0.002)
    T.torus(0.26, 0.002, (0.1, 0, 0.445), M.paint("AptWetScale", (0.70, 0.68, 0.60), rough=0.8), seg=28, rseg=4)   # hidden under water: tide mark
    T.part("water", (0, 0, 0.44), slide=(0, 0, -0.30))
    T.box((1.52, 0.57, 0.006), (0, 0, 0.44), M.clear("AptWetBathWater", (0.20, 0.24, 0.23), 0.88, rough=0.04), bevel=0, part="water", name="water")
    # rim mixer at the +X end
    for sy in (-0.075, 0.075):
        T.cyl(0.024, 0.008, (0.805, sy, 0.564), ch, seg=14, bevel=0.002)
        T.cyl(0.012, 0.10, (0.805, sy, 0.61), ch, seg=10, bevel=0.002)
    T.cyl(0.026, 0.22, (0.805, 0, 0.665), ch, seg=16, axis='y', bevel=0.006)
    T.tube([(0.80, 0, 0.665), (0.74, 0, 0.67), (0.69, 0, 0.655), (0.67, 0, 0.62)], 0.013, (0, 0, 0), ch, seg=10)
    for nm, sy, m in (("handle_cold", -1, "PlasticBlue"), ("handle_hot", 1, "PlasticRed")):
        T.part(nm, (0.805, sy * 0.11, 0.665), (0, 1, 0), angle=90)
        T.cyl(0.021, 0.03, (0.805, sy * 0.125, 0.665), ch, seg=12, axis='y', bevel=0.005, part=nm)
        for a in (0, 60, 120):
            T.box((0.058, 0.012, 0.01), (0.805, sy * 0.128, 0.665), ch, bevel=0.004, rot=(0, a, 0), part=nm)
        T.cyl(0.008, 0.003, (0.805, sy * 0.1415, 0.665), M(m), seg=8, axis='y', bevel=0.001, part=nm)
    T.cyl(0.01, 0.03, (0.805, 0, 0.70), ch, seg=10, bevel=0.003)                                              # diverter
    T.cyl(0.014, 0.012, (0.805, 0, 0.72), ch, seg=10, bevel=0.004)
    # cradle, hand shower, hose
    T.tube([(0.815, 0.03, 0.69), (0.815, 0.04, 0.74), (0.80, 0.045, 0.765)], 0.006, (0, 0, 0), ch, seg=6)
    T.torus(0.014, 0.004, (0.795, 0.045, 0.768), ch, seg=10, rseg=5, arc=250, rot=(0, 30, 200))
    hs = (0.79, 0.045, 0.70)
    T.tube([hs, (0.775, 0.045, 0.78), (0.74, 0.045, 0.80)], 0.011, (0, 0, 0), M("PlasticWhite"), seg=8)
    T.lathe([(0, 0), (0.012, 0), (0.036, 0.018), (0.038, 0.028), (0, 0.028)], (0.745, 0.045, 0.80), M("PlasticWhite"), seg=16, rot=(0, -115, 0))
    T.lathe([(0, 0.028), (0.034, 0.028), (0, 0.030)], (0.745, 0.045, 0.80), ch, seg=16, rot=(0, -115, 0))
    T.tube([(0.805, 0, 0.64), (0.80, 0.02, 0.60), (0.76, 0.08, 0.565), (0.60, 0.16, 0.545), (0.45, 0.10, 0.50), (0.50, 0.02, 0.47), (0.66, 0.02, 0.52),
            (0.76, 0.04, 0.60), hs], 0.007, (0, 0, 0), M("SteelBrushed"), seg=7)
    T.collider((0, 0, 0.07), (1.70, 0.75, 0.14))
    T.collider((0, -0.34, 0.28), (1.70, 0.07, 0.56))
    T.collider((0, 0.34, 0.28), (1.70, 0.07, 0.56))
    T.collider((-0.815, 0, 0.28), (0.07, 0.75, 0.56))
    T.collider((0.815, 0, 0.34), (0.07, 0.75, 0.68))


@asset("shower_curtain_rail", "apt_bathroom", "Shower curtain on a chrome rail, half drawn, mildew at the hem", dims=(1.75, 0.105, 1.47), hang=True,
       collider="none", budget=8000, tol=0.1,
       notes="hang=True: z = 0 is the top of the rail fittings; mount the rail at 2.00 m along the room-side rim of bathtub_shower. The curtain is bunched at the -X end")
def shower_curtain_rail():
    ch = M("Chrome")
    T.tube([(-0.865, 0, -0.025), (0.865, 0, -0.025)], 0.011, (0, 0, 0), ch, seg=10, smooth=0)
    for sx in (-1, 1):
        T.cyl(0.025, 0.012, (sx * 0.869, 0, -0.025), ch, seg=16, axis='x', bevel=0.003)
    cur = M.plastic("AptWetCurtain", (0.78, 0.84, 0.83), rough=0.35)
    mil = M.plastic("AptWetCurtainMildew", (0.52, 0.55, 0.44), rough=0.5)

    def fn(U, V):
        ph = U * 2 * math.pi * 8
        return (-0.85 + U * 1.0 + 0.012 * math.sin(ph * 2) * V, 0.040 * math.sin(ph) * (0.7 + 0.3 * V) + 0.008 * math.sin(U * 5 + V * 4), -0.05 - V * 1.415)
    cloth(lambda U, V: fn(U, V * 0.92), cur, res=(96, 8), thickness=0.0015)
    cloth(lambda U, V: fn(U, 0.92 + V * 0.08), mil, res=(96, 2), thickness=0.0015)
    for k in range(8):
        for q in (0.25, 0.75):
            U = (k + q) / 8
            x, y, _ = fn(U, 0)
            T.torus(0.019, 0.0022, (x, 0, -0.031), M("PlasticWhite"), seg=12, rseg=4, rot=(0, 90, 0))
            T.cyl(0.004, 0.002, (x, y * 0.9, -0.058), ch, seg=6, axis='y', bevel=0)


@asset("bath_mat", "apt_bathroom", "Terry bath mat, rumpled, one corner turned up", dims=(0.70, 0.45, 0.04), collider="none", tol=0.3)
def bath_mat():
    mat = M.fabric("AptWetBathMat", (0.62, 0.56, 0.46), tex="terry", tile=0.08, rough=0.97)

    def fn(u, v):
        z = 0.016 + 0.003 * math.sin(u * 4 + v * 2) + 0.002 * math.sin(v * 7 - u * 3)
        k = max(0.0, (u + v) / 2 - 0.72) / 0.28
        return (-0.05 * k * k, -0.05 * k * k, z + 0.022 * k)
    T.sheet(0.70, 0.45, fn, (0, 0, 0), mat, res=(20, 14), thickness=0.014)
    damp = M.fabric("AptWetBathMatDamp", (0.42, 0.38, 0.31), tex="terry", tile=0.08)
    for x, a in ((-0.16, -10), (0.02, 12)):
        T.lathe([(0, 0), (1, 0), (0.9, 0.0015), (0, 0.002)], (x, 0.0, 0.0205), damp, seg=12, scale=(0.05, 0.12, 1), rot=(0, 0, a))


@asset("towel_rail_towels", "apt_bathroom", "Chrome towel rail with a bath towel and a hand towel", dims=(0.64, 0.105, 0.62), wall=True, collider="box",
       tol=0.12, notes="z = 0 is the lower edge of the bath towel; mount so that the rail is at 1.20 m (z = 0 at 0.61 m)")
def towel_rail_towels():
    ch = M("Chrome")
    T.tube([(-0.31, -0.07, 0.59), (0.31, -0.07, 0.59)], 0.009, (0, 0, 0), ch, seg=10, smooth=0)
    for sx in (-1, 1):
        T.cyl(0.011, 0.075, (sx * 0.31, -0.0375, 0.59), ch, seg=10, axis='y', bevel=0.002)
        T.cyl(0.022, 0.006, (sx * 0.31, -0.003, 0.59), ch, seg=14, axis='y', bevel=0.002)
    blue, wh = M("TowelBlue"), M("Towel")
    cloth(over_rail(0.34, 0.42, 0.575, 0.0125, 0.59, x0=-0.11, y0=-0.07, folds=4, amp=0.006, seed=1), blue, res=(18, 30), thickness=0.006,
          bands=[(0, 0.08, blue), (0.08, 0.13, wh), (0.13, 0.87, blue), (0.87, 0.92, wh), (0.92, 1, blue)])
    cloth(over_rail(0.20, 0.26, 0.33, 0.0125, 0.59, x0=0.19, y0=-0.07, folds=3, amp=0.007, seed=3, skew=0.08), wh, res=(12, 22), thickness=0.006)


@asset("bathrobe_hook", "apt_bathroom", "Bathrobe hanging on a wall hook", dims=(0.52, 0.19, 1.16), wall=True, collider="none", budget=7000, tol=0.15,
       notes="z = 0 is the hem of the robe; mount with the hook at 1.75 m (z = 0 at 0.62 m). Good on the back of the bathroom door")
def bathrobe_hook():
    ch = M("Chrome")
    T.cyl(0.025, 0.004, (0, -0.002, 1.13), ch, seg=16, axis='y', bevel=0.001)
    T.tube([(0, -0.004, 1.13), (0, -0.045, 1.125), (0, -0.06, 1.14), (0, -0.055, 1.155)], 0.005, (0, 0, 0), ch, seg=8)
    robe = M.fabric("AptWetRobe", (0.30, 0.38, 0.47), tex="terry", tile=0.08, rough=0.97)

    def body(U, V):
        th = (U - 0.5) * math.pi * 1.15
        wf = 0.10 + 0.90 * min(1.0, V * 7) ** 0.6
        r = (0.15 + 0.07 * V) * wf
        fold = 0.012 * math.sin(U * 16 + 1.0) * min(1.0, V * 2.5)
        return (r * 1.12 * math.sin(th) + 0.01 * math.sin(V * 6) * V, -0.035 - (r * 0.62 + fold) * math.cos(th) * (0.55 + 0.45 * min(1, V * 4)), 1.10 - V * 1.10 + 0.03 * abs(U - 0.5) * 2 * (1 - V))
    cloth(body, robe, res=(30, 26), thickness=0.007)
    for sx in (-1, 1):
        T.tube([(sx * 0.10, -0.07, 1.02), (sx * 0.19, -0.08, 0.93), (sx * 0.225, -0.075, 0.72), (sx * 0.22, -0.07, 0.50), (sx * 0.215, -0.07, 0.43)], 0.05, (0, 0, 0),
               robe, seg=9, smooth=4, radii=[0.03, 0.045, 0.055, 0.058, 0.058, 0.057, 0.056, 0.056, 0.058, 0.06])
        T.torus(0.058, 0.008, (sx * 0.215, -0.07, 0.435), robe, seg=12, rseg=5)
        # shawl collar
        T.tube([(sx * 0.012, -0.065, 1.09), (sx * 0.05, -0.10, 1.03), (sx * 0.065, -0.14, 0.90), (sx * 0.05, -0.165, 0.76), (sx * 0.02, -0.175, 0.64)], 0.022, (0, 0, 0),
               robe, seg=7, smooth=4, radii=[0.014, 0.022, 0.026, 0.024, 0.018, 0.01])
    # belt through the loops, ends hanging
    T.tube([(-0.17, -0.10, 0.62), (-0.08, -0.175, 0.615), (0.0, -0.19, 0.61), (0.09, -0.175, 0.615), (0.17, -0.10, 0.62)], 0.012, (0, 0, 0), robe, seg=6)
    T.tube([(-0.17, -0.10, 0.62), (-0.185, -0.11, 0.50), (-0.175, -0.115, 0.36)], 0.011, (0, 0, 0), robe, seg=6)
    T.tube([(0.17, -0.10, 0.62), (0.19, -0.11, 0.54), (0.18, -0.115, 0.30)], 0.011, (0, 0, 0), robe, seg=6)
    T.box((0.02, 0.004, 0.05), (0.0, -0.045, 1.11), M("FabricWhite"), bevel=0.001)                               # hanging loop / label


@asset("washing_machine", "apt_bathroom", "Front-loading washing machine with detergent box and softener on top", dims=(0.60, 0.615, 1.11), collider="box",
       budget=12000, maxmats=18, tol=0.06,
       interact="porthole door (part door, -110 deg, hinge on the left), detergent drawer (part drawer, slides 0.18 m), programme dial (part dial, about Y)",
       notes="machine top at 0.85 m; laundry is visible in the drum")
def washing_machine():
    en, pl = appl(), M("PlasticLight")
    body = T.box((0.60, 0.56, 0.82), (0, 0.02, 0.43), en, bevel=0.008, seg=2)
    cut(body, T.cutter_cyl(0.165, 0.50, (0, -0.10, 0.42), axis='y', seg=32))
    T.box((0.60, 0.60, 0.03), (0, 0, 0.835), M("LaminateWhite"), bevel=0.006, seg=2)
    for sx in (-1, 1):
        for sy in (-0.22, 0.26):
            T.cyl(0.02, 0.02, (sx * 0.25, sy, 0.01), M("PlasticBlack"), seg=10, bevel=0.003)
    T.lathe([(0, 0), (0.16, 0), (0.16, 0.36), (0.154, 0.36), (0.154, 0.006), (0, 0.006)], (0, 0.13, 0.42), M("SteelBrushed"), seg=28, rot=(90, 0, 0))
    for a in (90, 210, 330):
        d = rz((0.14, 0, 0), a)
        T.box((0.03, 0.26, 0.02), (d[0], -0.07, 0.42 + d[1]), M("PlasticGrey"), bevel=0.006, rot=(0, -a + 90, 0))
    lumpy(T.soft((0.24, 0.24, 0.14), (-0.02, -0.06, 0.33), M("FabricBlue"), puff=0.9, wrinkle=0.015, seed=3, pinch=0.9), 0.006, 30, 1.0)
    lumpy(T.soft((0.16, 0.18, 0.10), (0.05, -0.10, 0.35), M("FabricWhite"), puff=0.9, wrinkle=0.012, seed=8, pinch=0.9, rot=(0, 20, 30)), 0.005, 35, 2.0)
    T.torus(0.168, 0.016, (0, -0.257, 0.42), M("RubberGrey"), seg=28, rseg=6, rot=(90, 0, 0))
    T.box((0.596, 0.006, 0.09), (0, -0.2585, 0.065), en, bevel=0.002)
    T.cyl(0.03, 0.006, (0.22, -0.262, 0.065), pl, seg=14, axis='y', bevel=0.002)                               # fluff filter cover
    T.box((0.02, 0.003, 0.004), (0.22, -0.2655, 0.065), M("PlasticDark"), bevel=0)
    # control panel
    T.box((0.60, 0.03, 0.12), (0, -0.275, 0.76), pl, bevel=0.006, seg=2)
    m, r = LP.use("aw_wm")
    T.quad(0.36, 0.105, (0.10, -0.2903, 0.76), m, r)
    T.part("dial", (0.075, -0.29, 0.76), (0, 1, 0), angle=320)
    T.cyl(0.027, 0.022, (0.075, -0.30, 0.76), M("PlasticWhite"), seg=18, axis='y', bevel=0.005, part="dial")
    T.box((0.006, 0.008, 0.03), (0.075, -0.311, 0.772), M("PlasticDark"), bevel=0.002, part="dial")
    for i in range(3):
        T.box((0.022, 0.008, 0.022), (0.172 + i * 0.036, -0.292, 0.775), M("PlasticWhite"), bevel=0.004)
    T.cyl(0.004, 0.004, (0.265, -0.291, 0.80), M("LedGreen"), seg=8, axis='y', bevel=0.001)
    T.part("drawer", (-0.19, -0.29, 0.76), slide=(0, -0.18, 0))
    T.box((0.17, 0.012, 0.095), (-0.195, -0.292, 0.76), M("PlasticWhite"), bevel=0.004, part="drawer")
    T.box((0.09, 0.01, 0.014), (-0.195, -0.297, 0.732), M("PlasticDark"), bevel=0.004, part="drawer")
    T.box((0.15, 0.22, 0.004), (-0.195, -0.176, 0.725), pl, bevel=0.001, part="drawer")
    T.frame((0.15, 0.22), 0.004, 0.06, (-0.195, -0.176, 0.755), pl, bevel=0.001, rot=(90, 0, 0), part="drawer")
    for dx in (-0.025, 0.025):
        T.box((0.003, 0.212, 0.055), (-0.195 + dx, -0.176, 0.755), pl, bevel=0.001, part="drawer")
    T.box((0.044, 0.20, 0.012), (-0.195, -0.176, 0.733), M.paint("AptWetPowderCake", (0.80, 0.84, 0.90), rough=0.9), bevel=0.003, part="drawer")
    # door
    p = "door"
    c = (0, -0.262, 0.42)
    T.part(p, (-0.215, -0.268, 0.42), (0, 0, 1), angle=-110)
    T.lathe([(0.125, 0.012), (0.13, 0), (0.215, 0), (0.222, 0.012), (0.205, 0.036), (0.14, 0.036), (0.125, 0.012)], c, pl, seg=32, rot=(90, 0, 0), part=p)
    T.lathe([(0.135, 0.03), (0.125, 0.0), (0.085, -0.05), (0, -0.062)], c, M("GlassClear"), seg=24, rot=(90, 0, 0), part=p, name="glass")
    T.box((0.03, 0.02, 0.09), (0.205, -0.30, 0.42), M("PlasticWhite"), bevel=0.008, seg=2, part=p)
    T.box((0.04, 0.03, 0.08), (-0.215, -0.275, 0.42), M("ZincShelf"), bevel=0.004, part=p)
    # on top: detergent, softener, a single sock
    m, r = LP.use("aw_deterg")
    plain = LP.sub(r, 0.05, 0.01, 0.95, 0.08)
    T.mapped_box((0.20, 0.09, 0.26), (-0.14, 0.12, 0.98), m, dict(front=r, back=r, left=plain, right=plain, top=plain, bottom=plain), rot=(0, 0, 14))
    bottle([(0, 0), (0.04, 0), (0.045, 0.006), (0.045, 0.13), (0.03, 0.17), (0.018, 0.185), (0.018, 0.20), (0, 0.20)], (0.08, 0.15, 0.85),
           M.plastic("AptWetSoftenerPink", (0.85, 0.45, 0.60), rough=0.3), cap=(M("PlasticWhite"), 0.022, 0.20, 0.035), scale=(1, 0.7, 1), seg=14, rot=(0, 0, -20))
    T.soft((0.20, 0.08, 0.02), (0.15, -0.10, 0.862), M("FabricDark"), puff=0.7, wrinkle=0.004, seed=3, res=10, pinch=0.7, rot=(0, 0, 35))


@asset("towel_radiator", "apt_bathroom", "Ladder towel radiator with thermostat valve, hand towel over a rung", dims=(0.50, 0.12, 1.24), wall=True, collider="box",
       budget=8000, tol=0.1, notes="z = 0 is the lowest point (valve); mount with z = 0 at 0.25 m above the floor")
def towel_radiator():
    w = M("PaintWhite")
    z0 = 0.10
    for sx in (-1, 1):
        T.tube([(sx * 0.235, -0.06, z0), (sx * 0.235, -0.06, z0 + 1.12)], 0.016, (0, 0, 0), w, seg=10, smooth=0)
        for z in (z0 + 0.12, z0 + 1.0):
            T.cyl(0.008, 0.05, (sx * 0.20, -0.025, z), w, seg=8, axis='y', bevel=0.001)
            T.cyl(0.018, 0.006, (sx * 0.20, -0.003, z), w, seg=12, axis='y', bevel=0.002)
    zs = []
    for g, n in ((0, 6), (1, 5), (2, 4), (3, 3)):
        base = z0 + 0.05 + (0, 0.34, 0.62, 0.86)[g]
        zs += [base + i * 0.045 for i in range(n)]
    for z in zs:
        T.tube([(-0.235, -0.06, z), (0.235, -0.06, z)], 0.0095, (0, 0, 0), w, seg=8, smooth=0)
    T.cyl(0.011, 0.10, (0.235, -0.06, 0.05), M("Chrome"), seg=10, bevel=0.002)
    T.cyl(0.011, 0.10, (-0.235, -0.06, 0.05), M("Chrome"), seg=10, bevel=0.002)
    T.cyl(0.02, 0.06, (0.235, -0.085, 0.03), M("PlasticWhite"), seg=14, axis='y', bevel=0.006)
    T.cyl(0.012, 0.06, (0.235, -0.03, 0.03), M("Chrome"), seg=10, axis='y', bevel=0.002)
    T.cyl(0.012, 0.06, (-0.235, -0.03, 0.03), M("Chrome"), seg=10, axis='y', bevel=0.002)
    T.cyl(0.014, 0.02, (-0.235, -0.06, 0.02), M("Chrome"), seg=10, bevel=0.004)
    top = zs[-1]
    cloth(over_rail(0.30, 0.20, 0.36, 0.012, top, x0=-0.03, y0=-0.06, folds=3, amp=0.006, seed=2, skew=0.04), M("Towel"), res=(14, 22), thickness=0.006)


# ================================================================================================ bathroom small things

@asset("toothbrush_mug", "apt_bathroom", "Tooth mug with two brushes and a squeezed toothpaste tube", dims=(0.155, 0.11, 0.205), collider="box", tol=0.15)
def toothbrush_mug():
    T.lathe([(0, 0), (0.03, 0), (0.033, 0.004), (0.037, 0.10), (0.034, 0.10), (0.03, 0.006), (0, 0.006)], (-0.035, 0.01, 0), M("GlassFrosted"), seg=18)
    for col, tilt, a in (("PlasticBlue", 13, 30), ("PlasticGreen", 12, 200)):
        mk = T.mark()
        T.tube([(0, 0, 0), (0, 0, 0.15), (0, -0.003, 0.19)], 0.0045, (0, 0, 0), M(col), seg=6, smooth=2)
        T.box((0.011, 0.006, 0.028), (0, -0.003, 0.178), M(col), bevel=0.002)
        T.box((0.010, 0.01, 0.024), (0, -0.011, 0.178), M("PlasticWhite"), bevel=0.001, seg=1)
        obs = T.since(mk)
        T.move(obs, rot=(tilt, 0, 0))
        T.move(obs, rot=(0, 0, a))
        T.move(obs, by=(-0.035, 0.01, 0.008))
    # toothpaste tube, rolled up from the end
    wh = M("PlasticWhite")
    T.soft((0.038, 0.085, 0.024), (0.06, -0.005, 0.013), wh, puff=0.8, wrinkle=0.002, seed=3, res=8, pinch=0.75, rot=(0, 0, 12))
    m, r = LP.use("aw_tooth")
    T.quad(0.07, 0.022, (0.0605, -0.006, 0.0255), m, r, rot=(90, 0, 102))
    T.cyl(0.013, 0.02, (0.0505, -0.05, 0.013), wh, seg=10, r2=0.007, axis='y', bevel=0.001, rot=(0, 0, 12))
    T.cyl(0.0085, 0.016, (0.0465, -0.067, 0.013), M("PlasticBlue"), seg=10, axis='y', bevel=0.002, rot=(0, 0, 12))
    T.cyl(0.011, 0.04, (0.07, 0.04, 0.012), wh, seg=8, axis='x', bevel=0.002, rot=(0, 0, 12))                  # rolled end
    T.lathe([(0, 0), (0.008, 0), (0.005, 0.002), (0, 0.003)], (0.02, -0.04, 0), M("PlasticBlue"), seg=8)           # dried blob


@asset("soap_set", "apt_bathroom", "Liquid soap pump and a soap dish with a worn bar", dims=(0.20, 0.10, 0.17), collider="box", tol=0.15)
def soap_set():
    at = (-0.055, 0.005, 0)
    bottle([(0, 0), (0.03, 0), (0.033, 0.005), (0.033, 0.10), (0.02, 0.118), (0, 0.118)], at, M.clear("AptWetSoapLilac", (0.55, 0.42, 0.70), 0.75), "aw_soap",
           (0.025, 0.09), 0.033, seg=16)
    T.cyl(0.016, 0.016, (at[0], at[1], 0.125), M("PlasticWhite"), seg=12, bevel=0.003)
    T.cyl(0.005, 0.03, (at[0], at[1], 0.146), M("PlasticWhite"), seg=8, bevel=0.001)
    T.box((0.022, 0.05, 0.012), (at[0], at[1] - 0.014, 0.164), M("PlasticWhite"), bevel=0.004, seg=2)
    T.cyl(0.004, 0.012, (at[0], at[1] - 0.036, 0.156), M("PlasticWhite"), seg=6, bevel=0.001)
    dish = T.box((0.115, 0.08, 0.02), (0.04, 0, 0.01), M("Ceramic"), bevel=0.008, seg=3)
    cut(dish, T.box((0.10, 0.065, 0.03), (0.04, 0, 0.022), None, bevel=0.008, seg=2, name="cutter"))
    for i in range(4):
        T.box((0.004, 0.055, 0.004), (0.01 + i * 0.02, 0, 0.0085), M("Ceramic"), bevel=0.0015, seg=1)
    T.box((0.075, 0.048, 0.02), (0.042, 0.002, 0.02), M.paint("AptWetSoapGreen", (0.55, 0.68, 0.52), rough=0.35), bevel=0.009, seg=3, rot=(0, 0, 8))
    T.lathe([(0, 0), (1, 0), (0.8, 0.001), (0, 0.0015)], (0.04, 0, 0.0075), M.paint("AptWetSoapScum", (0.70, 0.78, 0.70), rough=0.5), seg=10, scale=(0.045, 0.028, 1))


@asset("shampoo_bottles", "apt_bathroom", "Shampoo, shower gel and an empty conditioner bottle for the tub rim", dims=(0.31, 0.095, 0.215), collider="box", tol=0.15)
def shampoo_bottles():
    T.box((0.004, 0.004, 0.001), (0, 0, 0.0005), M("PlasticWhite"), bevel=0)
    bottle([(0, 0), (0.03, 0), (0.034, 0.006), (0.034, 0.15), (0.026, 0.175), (0.016, 0.182), (0, 0.182)], (-0.115, 0, 0), M.plastic("AptWetShampooGreen", (0.25, 0.50, 0.28), rough=0.3),
           "aw_sh1", (0.04, 0.14), 0.034, (M("PlasticWhite"), 0.017, 0.182, 0.03), scale=(1, 0.62, 1), seg=16)
    # shower gel standing on its flip cap
    bottle([(0, 0.035), (0.03, 0.035), (0.036, 0.05), (0.036, 0.16), (0.03, 0.18), (0, 0.184)], (-0.03, 0.005, 0), M.plastic("AptWetGelBlue", (0.20, 0.45, 0.75), rough=0.25),
           "aw_sh2", (0.06, 0.15), 0.036, (M("PlasticDark"), 0.026, 0.0, 0.037), scale=(1, 0.6, 1), seg=16, rot=(0, 0, -12))
    # empty one, knocked over
    bottle([(0, 0), (0.028, 0), (0.031, 0.005), (0.031, 0.13), (0.02, 0.15), (0, 0.15)], (0.045, 0.0, 0.031), M.plastic("AptWetCondCream", (0.90, 0.82, 0.62), rough=0.3),
           "aw_sh3", (0.03, 0.12), 0.031, (M.plastic("AptWetCapBrown", (0.45, 0.25, 0.10)), 0.015, 0.15, 0.025), seg=14, rot=(0, 90, 6))
    T.lathe([(0, 0), (0.02, 0), (0.012, 0.0015), (0, 0.002)], (0.235, 0.015, 0), M.plastic("AptWetCondCream", (0.90, 0.82, 0.62), rough=0.3), seg=8, scale=(1.3, 0.8, 1))


@asset("toilet_roll_holder", "apt_bathroom", "Chrome toilet roll holder with a roll, sheets hanging", dims=(0.155, 0.125, 0.235), wall=True, collider="none",
       tol=0.15, notes="z = 0 is the end of the hanging paper; mount with the roll axis at 0.70 m (z = 0 at 0.53 m)")
def toilet_roll_holder():
    ch = M("Chrome")
    zc = 0.17
    T.box((0.05, 0.005, 0.05), (0.065, -0.0025, zc + 0.03), ch, bevel=0.002)
    T.tube([(0.065, -0.005, zc + 0.03), (0.065, -0.062, zc + 0.03), (0.065, -0.07, zc + 0.02), (0.065, -0.07, zc), (-0.06, -0.07, zc)], 0.005, (0, 0, 0), ch, seg=8, smooth=3)
    tp_roll((-0.052, -0.07, zc), rot=(0, 90, 0))

    def fn(U, V):
        x = -0.05 + U * 0.096
        if V < 0.15:
            a = math.radians(60 + 200 * (V / 0.15) * 0.45)
            return (x, -0.07 - 0.056 * math.sin(a), zc + 0.056 * math.cos(a))
        d = (V - 0.15) / 0.85
        return (x, -0.126 + 0.004 * math.sin(d * 7) + 0.008 * d, zc - 0.005 - d * 0.165)
    cloth(fn, M("Paper"), res=(4, 16), thickness=0.0012)
    T.box((0.096, 0.0006, 0.0015), (-0.002, -0.1215, zc - 0.09), M("PlasticLight"), bevel=0)                    # perforation


@asset("toilet_paper_pack", "apt_bathroom", "Opened pack of toilet rolls with two loose rolls", dims=(0.345, 0.23, 0.31), collider="box", tol=0.12, budget=6000,
       notes="stands on the floor beside the WC")
def toilet_paper_pack():
    for iz in range(2):
        for ix in range(2):
            for iy in range(2):
                if iz == 1 and ix == 1 and iy == 0:
                    continue
                tp_roll((-0.115 + ix * 0.112, -0.056 + iy * 0.112, 0.002 + iz * 0.101))
    wrap = M.clear("AptWetWrap", (0.80, 0.88, 0.95), 0.25)
    T.box((0.228, 0.228, 0.004), (-0.059, 0, 0.002), wrap, bevel=0.001)
    T.frame((0.228, 0.228), 0.0015, 0.16, (-0.059, 0, 0.08), wrap, bevel=0, rot=(90, 0, 0))
    T.sheet(0.228, 0.06, lambda u, v: 0.012 * math.sin(u * 5) * (v + 1) / 2, (-0.059, -0.114, 0.185), wrap, res=(8, 3), thickness=0.001, rot=(80, 0, 0))
    m, r = LP.use("aw_tp")
    T.quad(0.18, 0.156, (-0.059, -0.1152, 0.082), m, r)
    tp_roll((0.115, 0.03, 0.055), rot=(90, 0, 20))
    tp_roll((-0.01, 0.0, 0.205), rot=(0, 0, 0))


@asset("toilet_brush", "apt_bathroom", "Toilet brush in its holder", dims=(0.125, 0.125, 0.40), collider="box", tol=0.1)
def toilet_brush():
    w = M("PlasticWhite")
    T.lathe([(0, 0), (0.055, 0), (0.06, 0.006), (0.052, 0.13), (0.056, 0.14), (0.05, 0.14), (0.047, 0.01), (0, 0.008)], (0, 0, 0), w, seg=22)
    T.lathe([(0.02, 0.02), (0.036, 0.03), (0.04, 0.07), (0.03, 0.11), (0.012, 0.115)], (0, 0, 0), M.fabric("AptWetBristle", (0.20, 0.35, 0.60)), seg=12)
    T.lathe([(0, 0.13), (0.048, 0.132), (0.05, 0.14), (0.02, 0.152), (0, 0.154)], (0, 0, 0), w, seg=18)
    T.cyl(0.008, 0.24, (0, 0, 0.27), w, seg=10, bevel=0.002)
    T.lathe([(0, 0), (0.008, 0), (0.012, 0.02), (0.011, 0.07), (0.006, 0.08), (0, 0.082)], (0, 0, 0.318), M("PlasticLight"), seg=12)


@asset("bathroom_bin", "apt_bathroom", "Small swing-lid bathroom bin", dims=(0.19, 0.19, 0.275), collider="box", tol=0.1,
       interact="swing lid (part lid, +-60 deg about X through the top)")
def bathroom_bin():
    body = M.paint("AptWetBinCream", (0.82, 0.80, 0.72), rough=0.3)
    T.lathe([(0, 0), (0.075, 0), (0.08, 0.006), (0.09, 0.21), (0.093, 0.215), (0.085, 0.215), (0.076, 0.012), (0, 0.01)], (0, 0, 0), body, seg=24)
    T.lathe([(0.09, 0.212), (0.095, 0.214), (0.095, 0.235), (0.07, 0.262), (0.066, 0.26), (0.088, 0.233), (0.088, 0.214)], (0, 0, 0), M("PlasticLight"), seg=24)
    T.part("lid", (0, 0, 0.262), (1, 0, 0), angle=60)
    T.cyl(0.066, 0.008, (0, 0, 0.262), M("PlasticLight"), seg=24, bevel=0.003, part="lid", rot=(14, 0, 0))
    T.cyl(0.004, 0.14, (0, 0, 0.262), M("ZincShelf"), seg=6, axis='x', bevel=0, part="lid")
    lumpy(T.soft((0.07, 0.06, 0.04), (0.01, 0.035, 0.262), M("Paper"), puff=0.9, wrinkle=0.006, seed=4, res=8, pinch=0.9, rot=(20, 0, 0)), 0.003, 80, 1.0)


@asset("cleaning_bucket", "apt_bathroom", "Cleaning bucket with a cloth over the rim, bath cleaner and limescale gel", dims=(0.46, 0.30, 0.31), collider="box",
       tol=0.12, budget=6000, notes="lives under the kitchen sink (behind door_r of kitchen_sink_unit) or beside the washing machine")
def cleaning_bucket():
    blue = M("PlasticBlue")
    c = (-0.085, 0, 0)
    T.lathe([(0, 0), (0.105, 0), (0.11, 0.006), (0.14, 0.255), (0.146, 0.26), (0.136, 0.26), (0.107, 0.012), (0, 0.01)], c, blue, seg=26)
    for sx in (-1, 1):
        T.cyl(0.012, 0.012, (c[0] + sx * 0.147, 0, 0.235), blue, seg=10, axis='x', bevel=0.003)
    T.tube([(c[0] - 0.15, 0, 0.235), (c[0] - 0.14, 0.09, 0.25), (c[0] - 0.07, 0.152, 0.264), (c[0], 0.168, 0.266), (c[0] + 0.07, 0.152, 0.264), (c[0] + 0.14, 0.09, 0.25),
            (c[0] + 0.15, 0, 0.235)], 0.003, (0, 0, 0), M("ZincShelf"), seg=6)
    T.cyl(0.009, 0.09, (c[0], 0.168, 0.266), M("PlasticWhite"), seg=8, axis='x', bevel=0.003)
    obs = cloth(over_rail(0.17, 0.07, 0.14, 0.006, 0.262, x0=c[0], y0=-0.141, folds=3, amp=0.004, seed=1), M.fabric("AptWetClothYellow", (0.86, 0.74, 0.18)),
                res=(12, 14), thickness=0.003)
    for ob in obs:
        for v in ob.data.vertices:
            dx = v.co.x - c[0]
            v.co.y += 0.14 - math.sqrt(max(1e-6, 0.14 ** 2 - dx * dx)) + (0.035 * (0.262 - v.co.z) / 0.14 if v.co.y < -0.14 and v.co.z < 0.25 else 0)
    T.lathe([(0, 0.01), (0.108, 0.012), (0.112, 0.03), (0, 0.03)], c, M("Water"), seg=18)
    # spray cleaner
    at = (0.115, 0.02, 0)
    bottle([(0, 0), (0.036, 0), (0.04, 0.006), (0.04, 0.12), (0.03, 0.16), (0.016, 0.185), (0.016, 0.20), (0, 0.20)], at, M("PlasticWhite"), scale=(1, 0.6, 1), seg=14)
    m, r = LP.use("aw_clean1")
    T.quad(0.062, 0.056, (at[0], at[1] - 0.0245, 0.075), m, r)
    T.box((0.03, 0.075, 0.04), (at[0], at[1] - 0.012, 0.222), M("PlasticBlue"), bevel=0.008, seg=2)
    T.box((0.012, 0.012, 0.045), (at[0], at[1] - 0.03, 0.185), M("PlasticBlue"), bevel=0.003, rot=(-20, 0, 0))
    T.cyl(0.006, 0.012, (at[0], at[1] - 0.054, 0.228), M("PlasticWhite"), seg=8, axis='y', bevel=0.001)
    # angled-neck toilet gel
    at = (0.20, -0.02, 0)
    bottle([(0, 0), (0.032, 0), (0.036, 0.006), (0.036, 0.15), (0.022, 0.185), (0, 0.185)], at, M.plastic("AptWetGelBottle", (0.10, 0.30, 0.60), rough=0.3), "aw_clean2",
           (0.03, 0.13), 0.036, scale=(1, 0.65, 1), seg=14, rot=(0, 0, 25))
    T.cyl(0.013, 0.05, (at[0] - 0.012, at[1] - 0.006, 0.20), M("PlasticRed"), seg=10, bevel=0.003, rot=(15, -32, 25))


@asset("bathroom_scales", "apt_bathroom", "Mechanical bathroom scales with dial window", dims=(0.30, 0.30, 0.052), collider="box", tol=0.12, lod=False,
       interact="step on: the dial disc is part dial (turns about Z)")
def bathroom_scales():
    T.box((0.30, 0.30, 0.036), (0, 0, 0.024), M("PlasticWhite"), bevel=0.018, seg=3)
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.cyl(0.015, 0.008, (sx * 0.11, sy * 0.11, 0.004), M("Rubber"), seg=10, bevel=0.002)
    T.box((0.25, 0.17, 0.004), (0, 0.045, 0.043), M("RubberGrey"), bevel=0.0015)
    for i in range(9):
        T.box((0.23, 0.006, 0.002), (0, -0.025 + i * 0.0175, 0.046), M("RubberGrey"), bevel=0.0008, seg=1)
    T.lathe([(0.046, 0), (0.052, 0), (0.052, 0.006), (0.046, 0.008), (0.046, 0)], (0, -0.095, 0.042), M("Chrome"), seg=24)
    T.part("dial", (0, -0.095, 0.043), (0, 0, 1), angle=300)
    disc_label(0.046, (0, -0.095, 0.0435), "aw_scale", rot=(90, 0, 0), part="dial")
    T.box((0.0015, 0.046, 0.001), (0, -0.072, 0.0455), M("PlasticRed"), bevel=0)
    T.lathe([(0, 0.008), (0.03, 0.0075), (0.046, 0.005), (0.046, 0.0045), (0, 0.0075)], (0, -0.095, 0.042), M("GlassClear"), seg=20, name="glass")


@asset("cosmetics_shelf", "apt_bathroom", "Glass shelf with toiletries: deodorant, cream, aftershave, comb", dims=(0.45, 0.13, 0.205), wall=True, collider="box",
       tol=0.12, budget=6000, maxmats=14, notes="z = 0 is the lower end of the brackets; mount the glass at 1.15 m between basin and mirror cabinet, or over the tub")
def cosmetics_shelf():
    ch = M("Chrome")
    T.box((0.45, 0.12, 0.006), (0, -0.065, 0.033), M("GlassClear"), bevel=0.002, name="glass")
    for sx in (-1, 1):
        T.cyl(0.018, 0.005, (sx * 0.17, -0.0025, 0.02), ch, seg=14, axis='y', bevel=0.001)
        T.tube([(sx * 0.17, -0.004, 0.012), (sx * 0.17, -0.06, 0.022), (sx * 0.17, -0.115, 0.026)], 0.005, (0, 0, 0), ch, seg=6)
        T.cyl(0.006, 0.02, (sx * 0.17, -0.118, 0.04), ch, seg=8, bevel=0.002)
    T.tube([(-0.17, -0.118, 0.052), (0.17, -0.118, 0.052)], 0.003, (0, 0, 0), ch, seg=6, smooth=0)
    z = 0.036
    bottle([(0, 0), (0.021, 0), (0.023, 0.004), (0.023, 0.125), (0.014, 0.14), (0, 0.14)], (-0.17, -0.06, z), M("Aluminium"), "aw_deo", (0.015, 0.115), 0.023,
           (M("PlasticBlack"), 0.017, 0.14, 0.028), seg=12)
    T.lathe([(0, 0), (0.033, 0), (0.035, 0.004), (0.035, 0.03), (0, 0.03)], (-0.08, -0.06, z), M("PlasticWhite"), seg=14)
    T.lathe([(0, 0.03), (0.036, 0.03), (0.036, 0.044), (0.033, 0.047), (0, 0.047)], (-0.08, -0.06, z), M("PlasticBlue"), seg=14)
    m, r = LP.use("aw_cream")
    T.quad(0.04, 0.04, (-0.08, -0.06, z + 0.0475), m, r, rot=(90, 0, 15))
    T.box((0.055, 0.03, 0.085), (0.01, -0.06, z + 0.0425), M("ClearGreen"), bevel=0.006, seg=2, rot=(0, 0, -8))
    T.cyl(0.011, 0.022, (0.01, -0.06, z + 0.095), M("Brass"), seg=10, bevel=0.003)
    T.lathe([(0, 0), (0.03, 0), (0.032, 0.004), (0.03, 0.05), (0, 0.05)], (0.095, -0.065, z), M.clear("AptWetHairGel", (0.20, 0.50, 0.80), 0.6), seg=14)
    T.cyl(0.032, 0.012, (0.095, -0.065, z + 0.056), M("PlasticBlack"), seg=14, bevel=0.003)
    T.box((0.13, 0.006, 0.01), (0.165, -0.035, z + 0.003), M("PlasticDark"), bevel=0.002, rot=(90, 0, 12))
    for i in range(18):
        T.box((0.003, 0.0015, 0.022), (0.11 + i * 0.0065, -0.045 + i * 0.0014, z + 0.001), M("PlasticDark"), bevel=0, rot=(90, 0, 12))
    T.box((0.035, 0.02, 0.006), (0.18, -0.085, z + 0.003), M("Chrome"), bevel=0.002, rot=(0, 0, 30))                # nail clipper


@asset("hair_dryer", "apt_bathroom", "Hair dryer with cable and plug, lying on its side", dims=(0.385, 0.30, 0.085), collider="box", tol=0.15)
def hair_dryer():
    b = M.plastic("AptWetDryerRed", (0.55, 0.10, 0.10), rough=0.3)
    T.lathe([(0, 0), (0.03, 0), (0.04, 0.012), (0.041, 0.10), (0.034, 0.13), (0.027, 0.185), (0.024, 0.185), (0.024, 0.14), (0, 0.13)], (-0.14, 0.08, 0.042), b, seg=18,
            rot=(0, 90, 0))
    T.grille(0.05, 0.05, 6, (-0.139, 0.08, 0.042), M("PlasticBlack"), depth=0.003, rot=(0, 0, 90), tilt=0)
    T.lathe([(0.027, 0), (0.03, 0.004), (0.026, 0.05), (0.022, 0.05), (0.024, 0)], (0.04, 0.08, 0.042), M("PlasticBlack"), seg=16, rot=(0, 90, 0), scale=(1, 0.75, 1))
    T.box((0.038, 0.13, 0.03), (-0.06, -0.005, 0.03), b, bevel=0.012, seg=3, rot=(0, 0, 8))
    T.box((0.012, 0.03, 0.008), (-0.055, 0.0, 0.048), M("PlasticBlack"), bevel=0.002, rot=(0, 0, 8))
    T.box((0.012, 0.014, 0.008), (-0.052, -0.035, 0.048), M("PlasticLight"), bevel=0.002, rot=(0, 0, 8))
    T.cyl(0.008, 0.03, (-0.07, -0.08, 0.03), M("PlasticBlack"), seg=8, axis='y', bevel=0.003, rot=(0, 0, 8))
    T.tube([(-0.072, -0.09, 0.03), (-0.08, -0.14, 0.012), (-0.02, -0.19, 0.005), (0.08, -0.17, 0.005), (0.13, -0.10, 0.005), (0.10, -0.03, 0.005), (0.14, 0.02, 0.005),
            (0.20, 0.0, 0.006)], 0.003, (0, 0, 0), M("Rubber"), seg=6)
    T.extrude([(-0.017, 0), (-0.01, 0.007), (0.01, 0.007), (0.017, 0), (0.01, -0.007), (-0.01, -0.007)], 0.03, (0.215, -0.004, 0.008), M("PlasticBlack"), bevel=0.002,
              rot=(0, 0, -105))
    for dx in (-0.0095, 0, 0.0095):
        T.cyl(0.002, 0.016, (0.236 + abs(dx) * 0.3, 0.002 + dx, 0.008 + (0.003 if dx == 0 else 0)), M("Brass"), seg=6, axis='x', bevel=0, rot=(0, 0, -15))
