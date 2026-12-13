"""
Back of house, part 2: the storage room of the Rigiblick (racking, cartons, crates, pallets, handling and cleaning
equipment, waste container, water heater). Atlas "Storage".
"""
import math
import bmesh
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK
import products_lib as PL
import catalog  # noqa: F401  (registers the products)
from assets_benchmark import offset
from assets_office import quad, ring, cut, lab, flat, castor, feet

A = "Storage"
INK = (0.08, 0.09, 0.16)
RED = (0.72, 0.08, 0.07)
ZSG = (0.05, 0.25, 0.55)


def L(lid, w, h, el, smooth=0.2):
    return LP.label(lid, w, h, el, smooth, A)


# ================================================================================================ artwork

L("sto_ship", 300, 200, [("fill", (0.96, 0.96, 0.94)), ("rect", 0, 0.80, 1, 0.20, ZSG), ("text", "Zentralschweiz Getränke AG", 0.04, 0.90, 0.085, WHITE, "bold", "l", 0.92),
                         ("text", "Industriestrasse 14  ·  6032 Emmen", 0.04, 0.72, 0.055, INK, "regular", "l", 0.9),
                         ("text", "AN:", 0.04, 0.58, 0.055, INK, "bold", "l", 0.2), ("text", "Rigiblick Tankstelle & Shop", 0.16, 0.58, 0.07, INK, "bold", "l", 0.8),
                         ("text", "Luzernerstrasse, 6402 Merlischachen", 0.16, 0.46, 0.055, INK, "regular", "l", 0.8),
                         ("barcode", 0.05, 0.06, 0.55, 0.28), ("text", "TOUR 7", 0.82, 0.24, 0.10, INK, "black", "c", 0.3),
                         ("text", "Kolli 3 / 4", 0.82, 0.10, 0.06, INK, "regular", "c", 0.3)])
L("sto_print_drinks", 400, 240, [("fill", (0.94, 0.94, 0.92)), ("rect", 0, 0, 1, 0.16, ZSG), ("ellipse", 0.17, 0.60, 0.13, 0.26, ZSG),
                                 ("text", "ZSG", 0.17, 0.60, 0.20, WHITE, "black", "c", 0.2), ("text", "Zentralschweiz", 0.36, 0.74, 0.12, ZSG, "black", "l", 0.6),
                                 ("text", "Getränke AG", 0.36, 0.54, 0.12, ZSG, "black", "l", 0.6), ("text", "KOLA NOX  24 x 0.5 L PET", 0.36, 0.32, 0.075, INK, "bold", "l", 0.6),
                                 ("text", "seit 1962  ·  Emmen LU", 0.5, 0.08, 0.07, WHITE, "bold", "c", 0.9)])
L("sto_print_chips", 400, 240, [("fill", (0.95, 0.94, 0.90)), ("rect", 0, 0.70, 1, 0.30, (0.78, 0.12, 0.08)), ("text", "CHNUSPERLI", 0.5, 0.85, 0.17, (0.98, 0.90, 0.40), "impact", "c", 0.9),
                                ("icon", "chip", 0.16, 0.38, 0.30, (0.90, 0.68, 0.22)), ("text", "Paprika Chips", 0.32, 0.50, 0.11, INK, "bold", "l", 0.62),
                                ("text", "12 x 170 g", 0.32, 0.32, 0.10, INK, "regular", "l", 0.6), ("barcode", 0.70, 0.06, 0.25, 0.22),
                                ("text", "Trocken lagern", 0.32, 0.14, 0.07, INK, "regular", "l", 0.36)])
L("sto_print_nudel", 400, 240, [("fill", (0.95, 0.94, 0.90)), ("rect", 0, 0, 1, 0.22, (0.90, 0.55, 0.08)), ("text", "NUDELTOPF", 0.5, 0.74, 0.20, (0.75, 0.15, 0.08), "black", "c", 0.9),
                                ("icon", "noodle", 0.16, 0.44, 0.22, (0.75, 0.15, 0.08)), ("text", "Instant-Nudeln Huhn  ·  24 x 65 g", 0.60, 0.44, 0.075, INK, "bold", "c", 0.66),
                                ("text", "Bäretswil Nahrungsmittel", 0.5, 0.11, 0.08, WHITE, "bold", "c", 0.9)])
L("sto_fragile", 200, 200, [("fill", (0.94, 0.93, 0.90)), ("rect", 0.03, 0.03, 0.94, 0.94, RED), ("rect", 0.06, 0.06, 0.88, 0.88, (0.94, 0.93, 0.90)),
                            ("poly", [(0.20, 0.52), (0.30, 0.82), (0.40, 0.52), (0.33, 0.52), (0.33, 0.34), (0.27, 0.34), (0.27, 0.52)], RED),
                            ("poly", [(0.60, 0.52), (0.70, 0.82), (0.80, 0.52), (0.73, 0.52), (0.73, 0.34), (0.67, 0.34), (0.67, 0.52)], RED),
                            ("text", "OBEN", 0.5, 0.24, 0.11, RED, "black", "c", 0.8), ("text", "VORSICHT GLAS", 0.5, 0.11, 0.075, RED, "bold", "c", 0.8)])
L("sto_restock", 300, 110, [("fill", (0.96, 0.95, 0.90)), ("text", "NACHFÜLLEN", 0.5, 0.68, 0.34, (0.05, 0.05, 0.08), "hand", "c", 0.9),
                            ("text", "SHOP  ->", 0.5, 0.24, 0.30, (0.05, 0.05, 0.08), "hand", "c", 0.6)])
L("sto_canister", 240, 300, [("fill", (0.92, 0.95, 0.98)), ("rect", 0, 0.72, 1, 0.28, (0.05, 0.25, 0.60)), ("text", "KLARSICHT", 0.5, 0.86, 0.11, WHITE, "black", "c", 0.9),
                             ("icon", "snow", 0.5, 0.52, 0.26, (0.05, 0.25, 0.60)), ("text", "Scheibenklar", 0.5, 0.30, 0.085, INK, "bold", "c", 0.9),
                             ("text", "-20 °C", 0.5, 0.18, 0.10, RED, "black", "c", 0.6), ("text", "5 Liter  ·  Frostschutz", 0.5, 0.06, 0.05, INK, "regular", "c", 0.9)])
SPRAYS = (("GLANZO", "Glasreiniger", (0.10, 0.45, 0.85)), ("SANIFIX", "WC-Reiniger", (0.10, 0.55, 0.30)), ("PUTZBLITZ", "Allzweck", (0.90, 0.50, 0.08)))
for _i, (_n, _s, _c) in enumerate(SPRAYS):
    L("sto_spray%d" % _i, 330, 150, [("fill", (0.95, 0.95, 0.93)), ("rect", 0.30, 0.0, 0.40, 1.0, _c), ("text", _n, 0.5, 0.68, 0.20, WHITE, "black", "c", 0.36),
                                     ("text", _s, 0.5, 0.36, 0.13, WHITE, "bold", "c", 0.36), ("text", "750 ml", 0.5, 0.12, 0.10, WHITE, "regular", "c", 0.3)]
      + [("rect", 0.04 + (k % 2) * 0.74, 0.80 - (k // 2) * 0.09, 0.2, 0.03, (0.4, 0.4, 0.45)) for k in range(16)])
    LP.swatch(_c, 0.5, A)
LP.swatch((0.92, 0.92, 0.90), 0.5, A)
L("sto_bin", 240, 130, [("fill", (0.95, 0.95, 0.92)), ("text", "KEHRICHT", 0.5, 0.70, 0.30, INK, "black", "c", 0.9),
                        ("text", "Rigiblick  ·  Leerung Do", 0.5, 0.26, 0.15, INK, "bold", "c", 0.9)], 0.4)
L("sto_boiler", 220, 130, [("fill", (0.80, 0.81, 0.80)), ("text", "THERMA", 0.5, 0.74, 0.24, (0.6, 0.1, 0.1), "black", "c", 0.8),
                           ("text", "Wassererwärmer  B 80", 0.5, 0.44, 0.12, INK, "bold", "c", 0.9), ("text", "80 L   2.0 kW   230 V   6 bar", 0.5, 0.24, 0.09, INK, "regular", "c", 0.9),
                           ("text", "Entkalkt:  03 / 2021", 0.5, 0.08, 0.09, INK, "hand", "c", 0.9)], 0.5)
L("sto_ladder", 110, 150, [("fill", (0.95, 0.80, 0.08)), ("text", "max.", 0.5, 0.82, 0.12, BLACK, "bold", "c", 0.8), ("text", "150 kg", 0.5, 0.62, 0.17, BLACK, "black", "c", 0.86),
                           ("poly", [(0.5, 0.48), (0.86, 0.08), (0.14, 0.08)], BLACK), ("poly", [(0.5, 0.38), (0.74, 0.12), (0.26, 0.12)], (0.95, 0.80, 0.08)),
                           ("text", "!", 0.5, 0.21, 0.14, BLACK, "black", "c", 0.2)], 0.4)
L("sto_crate", 220, 70, [("fill", (0.08, 0.24, 0.56)), ("text", "ZSG  GETRÄNKE", 0.5, 0.5, 0.5, WHITE, "black", "c", 0.92)], 0.5)
L("sto_water", 400, 150, [("grad", (0.55, 0.78, 0.92), (0.85, 0.94, 0.98)), ("icon", "drop", 0.10, 0.5, 0.5, (0.10, 0.40, 0.70)),
                          ("text", "QUELLA", 0.42, 0.62, 0.36, (0.05, 0.25, 0.55), "black", "c", 0.5), ("text", "Mineralwasser  6 x 1.5 L", 0.42, 0.22, 0.16, (0.05, 0.25, 0.55), "bold", "c", 0.5),
                          ("barcode", 0.76, 0.14, 0.2, 0.7)])
L("sto_rollpack", 300, 200, [("fill", (0.93, 0.95, 0.98)), ("ellipse", 0.5, 0.60, 0.42, 0.30, (0.30, 0.55, 0.80)), ("text", "ROLLINI", 0.5, 0.62, 0.22, WHITE, "black", "c", 0.7),
                             ("text", "10 Rollen  ·  3-lagig", 0.5, 0.14, 0.11, (0.10, 0.30, 0.55), "bold", "c", 0.9)])
L("sto_delivery", 210, 150, [("fill", (0.96, 0.96, 0.94)), ("text", "LIEFERSCHEIN", 0.06, 0.86, 0.09, INK, "bold", "l", 0.8), ("rect", 0.06, 0.76, 0.88, 0.01, INK)]
  + [("rect", 0.06, 0.64 - k * 0.10, 0.5 + 0.3 * ((k * 5) % 3) / 2, 0.025, (0.35, 0.35, 0.4)) for k in range(5)] + [("barcode", 0.55, 0.05, 0.4, 0.18)])
L("sto_clean_sign", 300, 80, [("fill", (0.10, 0.30, 0.55)), ("text", "REINIGUNG", 0.5, 0.5, 0.5, WHITE, "black", "c", 0.9)], 0.4)


# ================================================================================================ helpers

def taper(b, t, h, at, mat, bevel=0.006, seg=2, rot=(0, 0, 0), part="main", name="taper", shift=(0, 0)):
    """Box whose top (w, d) differs from its bottom (w, d); `at` = bottom centre."""
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    for v in bm.verts:
        top = v.co.z > 0
        w, d = t if top else b
        v.co.x *= w
        v.co.y *= d
        if top:
            v.co.x += shift[0]
            v.co.y += shift[1]
        v.co.z = h if top else 0.0
    if bevel > 1e-5:
        bmesh.ops.bevel(bm, geom=bm.edges[:], offset=bevel, segments=seg, profile=0.5, affect='EDGES')
    return T._emit(name, bm, mat, at, rot, part)


def carton(size, at, yaw=0, art=None, ship=True, part="main", holes=True, restock=False):
    """Closed, taped cardboard box. `at` = bottom centre."""
    w, d, h = size
    x, y, z = at
    rot = (0, 0, yaw)
    card = M("Cardboard")

    def P(lx, ly, lz):
        return offset((x, y, z), rot, (lx, ly, lz))
    T.box((w, d, h), P(0, 0, h / 2), card, bevel=0.004, rot=rot, part=part, name="carton")
    for s in (-1, 1):
        T.box((w - 0.003, d / 2 - 0.004, 0.004), P(0, s * d / 4, h + 0.0012), card, bevel=0.001, rot=rot, part=part)
    tape = M("TapeBrown")
    T.box((w + 0.003, 0.05, 0.0012), P(0, 0, h + 0.0038), tape, bevel=0, rot=rot, part=part)
    for s in (-1, 1):
        T.box((0.0012, 0.05, 0.07), P(s * (w / 2 + 0.0006), 0, h - 0.033), tape, bevel=0, rot=rot, part=part)
        if holes:
            T.box((0.002, min(0.09, d * 0.3), 0.028), P(s * (w / 2 + 0.0002), 0, h * 0.68), M("ScreenOff"), bevel=0, rot=rot, part=part)
    if art:
        pw = min(w * 0.72, h * 0.75 * 400 / 240)
        lab(art, pw, pw * 240 / 400, P(-w * 0.08, -d / 2 - 0.0008, h * 0.5), rot, part)
        lab("sto_fragile", min(0.09, h * 0.3), min(0.09, h * 0.3), P(w / 2 + 0.0008, d * 0.28, h * 0.35), (0, 0, yaw + 90), part)
    if ship:
        flat("sto_ship", 0.15, 0.10, P(w * 0.2, -d * 0.24, h + 0.0036), yaw=yaw + 6, part=part)
    if restock:
        lab("sto_restock", 0.15, 0.055, P(w * 0.28, -d / 2 - 0.0009, h * 0.82), (0, -4, yaw), part)


def sixpack(at, pid="water_still_pet15", yaw=0, seg=6, part="main"):
    """Shrink-wrapped tray of six 1.5 l bottles; `at` = bottom centre. 0.29 x 0.195 x 0.34."""
    x, y, z = at
    rot = (0, 0, yaw)
    for i in range(3):
        for j in range(2):
            PL.put(pid, offset((x, y, z + 0.002), rot, ((i - 1) * 0.094, (j - 0.5) * 0.094, 0)), seg=seg, part=part)
    T.box((0.288, 0.194, 0.24), offset((x, y, z + 0.121), rot, (0, 0, 0)), M("ClearPlastic"), bevel=0.02, seg=2, rot=rot, part=part, name="wrap")
    m, r = LP.use("sto_water")
    quad(0.20, 0.075, offset((x, y, z + 0.12), rot, (0, -0.0975, 0)), m, r, rot=rot, part=part)


def spray_bottle(at, k, yaw=0, part="main"):
    """Trigger spray bottle 750 ml with a wrapped label; k = 0..2 picks the product."""
    name, sub, col = SPRAYS[k]
    m, pt = LP.flat(col, 0.5, A)
    r = LP.rect("sto_spray%d" % k)
    rot = (0, 0, yaw)
    T.lathe([(0, 0), (0.038, 0), (0.042, 0.006), (0.042, 0.03), (0.042, 0.13), (0.032, 0.17), (0.016, 0.192), (0.016, 0.205), (0, 0.205)], at, m, seg=14,
            scale=(1, 0.68, 1), rot=rot, part=part, flat=pt, bands=[(0.03, 0.13, r)], name="spray")
    white = M("PlasticWhite")
    T.cyl(0.018, 0.016, offset(at, rot, (0, 0, 0.212)), white, seg=10, bevel=0.003, part=part)
    T.box((0.03, 0.062, 0.034), offset(at, rot, (0, -0.012, 0.238)), white, bevel=0.008, seg=2, rot=rot, part=part)
    T.cyl(0.006, 0.012, offset(at, rot, (0, -0.048, 0.243)), M("PlasticRed"), seg=8, axis='y', bevel=0.001, rot=rot, part=part)
    T.box((0.01, 0.012, 0.045), offset(at, rot, (0, -0.032, 0.205)), white, bevel=0.003, rot=(yaw * 0 + 18, 0, yaw), part=part)


def canister(at, yaw=0, part="main"):
    """5 l screen-wash canister 0.19 x 0.13 x 0.30 with a moulded handle; `at` = bottom centre."""
    rot = (0, 0, yaw)
    blue = M.plastic("StorageCanisterBlue", (0.10, 0.34, 0.68))
    body = T.extrude([(-0.095, 0.0), (0.095, 0.0), (0.095, 0.235), (0.07, 0.27), (-0.02, 0.27), (-0.095, 0.21)], 0.13, at, blue, bevel=0.012, seg=2, rot=rot, part=part, name="canister")
    cut(body, T.cutter_box((0.085, 0.2, 0.03), offset(at, rot, (0.012, 0, 0.228)), rot=rot))
    T.cyl(0.021, 0.03, offset(at, rot, (-0.062, 0, 0.262)), M("PlasticRed"), seg=12, bevel=0.003, rot=(0, -37, yaw), part=part)
    m, r = LP.use("sto_canister")
    quad(0.12, 0.15, offset(at, rot, (-0.01, -0.0655, 0.10)), m, r, rot=rot, part=part)
    quad(0.12, 0.15, offset(at, rot, (0.01, 0.0655, 0.10)), m, r, rot=(0, 0, yaw + 180), part=part)


def wheel(at, r=0.10, w=0.045, axis='x', part="main", hub="PaintGrey"):
    """Solid rubber wheel with a pressed hub; `at` = centre."""
    T.cyl(r, w, at, M("Rubber"), seg=20, axis=axis, bevel=0.012, bseg=2, part=part, name="tyre")
    T.cyl(r * 0.55, w + 0.006, at, M(hub), seg=14, axis=axis, bevel=0.004, part=part, name="hub")
    T.cyl(r * 0.16, w + 0.02, at, M("SteelDark"), seg=8, axis=axis, bevel=0.002, part=part, name="axle")


# ================================================================================================ racking

RACK_LEVELS = (0.14, 0.74, 1.34, 1.94)


def rack_frame(W=1.40, D=0.60, H=2.00):
    post = M.paint("StorageRackBlue", (0.11, 0.20, 0.40))
    beam = M.paint("StorageRackOrange", (0.84, 0.38, 0.07))
    deck = M.paint("StorageChipboard", (0.64, 0.53, 0.37), rough=0.92)
    for sx in (-1, 1):
        for sy in (-1, 1):
            x, y = sx * W / 2, sy * D / 2
            T.box((0.045, 0.003, H), (x - sx * 0.0225, y - sy * 0.0015, H / 2), post, bevel=0.0008, seg=1)
            T.box((0.003, 0.045, H), (x - sx * 0.0015, y - sy * 0.0225, H / 2), post, bevel=0.0008, seg=1)
            T.box((0.055, 0.055, 0.006), (x - sx * 0.0225, y - sy * 0.0225, 0.003), M("PlasticBlack"), bevel=0.002)
            # keyhole pattern on the two outer flanges
            for k in range(int(H / 0.05) - 1):
                z = 0.06 + k * 0.05
                if sy < 0:
                    T.box((0.009, 0.0012, 0.02), (x - sx * 0.022, y - sy * 0.0002 - 0.0005, z), M("ScreenOff"), bevel=0, name="slot")
                T.box((0.0012, 0.009, 0.02), (x + sx * 0.0003, y - sy * 0.022, z), M("ScreenOff"), bevel=0, name="slot")
    for z in RACK_LEVELS:
        for sy in (-1, 1):
            T.box((W - 0.008, 0.018, 0.05), (0, sy * (D / 2 - 0.012), z - 0.025), beam, bevel=0.003)
            T.box((W - 0.012, 0.03, 0.004), (0, sy * (D / 2 - 0.025), z - 0.048), beam, bevel=0.001)
            for sx in (-1, 1):
                for dz in (-0.012, -0.036):
                    T.cyl(0.006, 0.004, (sx * (W / 2 - 0.022), sy * (D / 2 - 0.002) if sy < 0 else sy * (D / 2 - 0.022), z + dz), M("ZincShelf"), seg=8, axis='y', bevel=0.001)
        for sx in (-1, 1):
            T.box((0.018, D - 0.05, 0.05), (sx * (W / 2 - 0.012), 0, z - 0.025), beam, bevel=0.003)
        T.box((W - 0.03, D - 0.03, 0.014), (0, 0, z - 0.007), deck, bevel=0.002)
        T.box((0.03, D - 0.06, 0.03), (0, 0, z - 0.03), M("ZincShelf"), bevel=0.002)                   # centre support


@asset("shelving_boltless", "storage", "Heavy-duty boltless shelving bay 1.40 m (empty)", dims=(1.40, 0.60, 2.00), tol=0.05, collider="compound", budget=12000,
       interact="restock source: decks at z = 0.14, 0.74, 1.34, 1.94 (clear height 0.54 m)", notes="bays stand side by side; three bays = 4.2 m (old rack run)")
def shelving_boltless():
    rack_frame()
    _rack_colliders()


def _rack_colliders():
    for z in RACK_LEVELS:
        T.collider((0, 0, z - 0.025), (1.40, 0.60, 0.05))
    T.collider((0, 0.29, 1.0), (1.40, 0.02, 2.0))


@asset("shelving_boltless_stocked", "storage", "Boltless shelving bay stocked with cartons, drinks trays and canisters", dims=(1.40, 0.62, 2.31), tol=0.06, collider="box",
       budget=60000, maxmats=24, notes="static stock; the carryable restock boxes are separate box_closed assets")
def shelving_boltless_stocked():
    rack_frame()
    z0, z1, z2, z3 = RACK_LEVELS
    for i, x in enumerate((-0.50, -0.18)):
        sixpack((x, -0.18, z0), yaw=(-3, 4)[i])
        sixpack((x + 0.01, 0.04, z0), yaw=(2, -2)[i])
    sixpack((-0.50, -0.16, z0 + 0.335), "cola_pet15", yaw=3)
    carton((0.50, 0.40, 0.36), (0.38, -0.05, z0), yaw=-3, art="sto_print_drinks")
    carton((0.44, 0.36, 0.30), (-0.42, -0.06, z1), yaw=4, art="sto_print_chips")
    carton((0.44, 0.36, 0.30), (0.04, -0.07, z1), yaw=-2, art="sto_print_chips")
    carton((0.36, 0.30, 0.22), (-0.38, -0.08, z1 + 0.306), yaw=-7, art="sto_print_nudel", holes=False)
    for i in range(3):
        canister((0.36 + i * 0.14, -0.14, z1), yaw=90 + (i - 1) * 4)
    canister((0.44, 0.08, z1), yaw=84)
    carton((0.60, 0.40, 0.40), (-0.30, -0.04, z2), yaw=2, art="sto_print_drinks")
    carton((0.40, 0.30, 0.25), (0.26, -0.10, z2), yaw=-5, art="sto_print_nudel")
    carton((0.40, 0.30, 0.25), (0.28, -0.09, z2 + 0.256), yaw=3, art="sto_print_nudel", ship=False)
    m, r = LP.use("sto_rollpack")
    T.soft((0.36, 0.24, 0.22), (0.50, 0.0, z3 + 0.11), M("PlasticWhite"), puff=0.25, wrinkle=0.002, seed=3, res=8, pinch=0.35)
    quad(0.24, 0.16, (0.50, -0.1215, z3 + 0.11), m, r)
    carton((0.50, 0.40, 0.36), (-0.36, -0.05, z3), yaw=6, art="sto_print_chips")
    carton((0.30, 0.30, 0.20), (0.10, -0.08, z3), yaw=-12, art=None)


# ================================================================================================ cartons

@asset("box_closed", "storage", "Cardboard box, closed and taped, with supplier label (restock box)", dims=(0.505, 0.40, 0.366), tol=0.05, collider="box", budget=1500,
       interact="carryable restock box (Carryable 'stockbox')", notes="same size as the old StockBox cube (0.5 x 0.36 x 0.4 in Unity axes)")
def box_closed():
    carton((0.50, 0.40, 0.36), (0, 0, 0), art="sto_print_chips", restock=True)


@asset("box_open", "storage", "Open cardboard box with crisp bags inside", dims=(0.74, 0.77, 0.47), tol=0.12, collider="box", budget=14000, maxmats=14,
       notes="flaps folded out; shows the product a restock box holds")
def box_open():
    card = M("Cardboard")
    w, d, h, t = 0.50, 0.40, 0.36, 0.005
    T.box((w, d, t), (0, 0, t / 2), card, bevel=0.001)
    for sy in (-1, 1):
        T.box((w, t, h), (0, sy * (d / 2 - t / 2), h / 2), card, bevel=0.001)
    for sx in (-1, 1):
        T.box((t, d - 2 * t, h), (sx * (w / 2 - t / 2), 0, h / 2), card, bevel=0.001)
        T.box((0.002, 0.09, 0.028), (sx * (w / 2 + 0.0002), 0, h * 0.68), M("ScreenOff"), bevel=0)
    # flaps: long ones (front / back) folded out and down, short ones (sides) standing up and out
    for sy, ang in ((-1, 118), (1, 100)):
        mk = T.mark()
        T.box((w - 0.004, t, d / 2), (0, sy * (d / 2 - t / 2), h + d / 4), card, bevel=0.001)
        T.move(T.since(mk), rot=(-sy * ang, 0, 0), about=(0, sy * (d / 2 - t / 2), h))
    for sx, ang in ((-1, 35), (1, 62)):
        mk = T.mark()
        T.box((t, d - 0.004, w * 0.4), (sx * (w / 2 - t / 2), 0, h + w * 0.2), card, bevel=0.001)
        T.move(T.since(mk), rot=(0, sx * ang, 0), about=(sx * (w / 2 - t / 2), 0, h))
    lab("sto_print_chips", 0.34, 0.204, (-0.04, -d / 2 - 0.0008, h * 0.5))
    lab("sto_fragile", 0.09, 0.09, (w / 2 + 0.0008, 0.11, 0.13), (0, 0, 90))
    T.box((0.05, 0.0012, 0.06), (0, -d / 2 - 0.0006, h - 0.03), M("TapeBrown"), bevel=0)             # cut tape ends
    T.box((0.05, 0.0012, 0.06), (0, d / 2 + 0.0006, h - 0.03), M("TapeBrown"), bevel=0)
    rng = np.random.default_rng(3)
    for i in range(2):
        for j in range(4):
            if (i, j) == (1, 0):
                continue                                                                        # one bag already taken
            PL.put("chips_paprika" if (i + j) % 3 else "chips_nature", ((i - 0.5) * 0.215 + rng.uniform(-0.01, 0.01), -0.135 + j * 0.09, t + 0.002),
                   rot=(rng.uniform(-6, 6), 0, rng.uniform(-5, 5)), seg=8)


@asset("boxes_flat_stack", "storage", "Stack of flattened cardboard boxes tied with string", dims=(0.95, 0.80, 0.085), tol=0.12, collider="box", budget=2500,
       notes="waste cardboard waiting for collection; lies on the floor or leans against a wall")
def boxes_flat_stack():
    card = M("Cardboard")
    rng = np.random.default_rng(8)
    z = 0.0
    for i in range(6):
        w, d = rng.uniform(0.80, 0.90), rng.uniform(0.66, 0.76)
        yaw = rng.uniform(-4, 4)
        at = (rng.uniform(-0.015, 0.015), rng.uniform(-0.015, 0.015), z + 0.006)
        T.box((w, d, 0.011), at, card, bevel=0.002, rot=(0, 0, yaw))
        for s in (-1, 1):                                                                       # flap creases
            T.box((w - 0.01, 0.003, 0.0008), offset(at, (0, 0, yaw), (0, s * d * 0.27, 0.0058)), M("PaperBrown"), bevel=0, rot=(0, 0, yaw))
        T.box((0.003, d * 0.54, 0.0008), offset(at, (0, 0, yaw), (-w * 0.06, 0, 0.0058)), M("PaperBrown"), bevel=0, rot=(0, 0, yaw))
        if i == 5:
            flat("sto_print_drinks", 0.30, 0.18, offset(at, (0, 0, yaw), (0.20, 0.0, 0.0062)), yaw=yaw)
            flat("sto_ship", 0.15, 0.10, offset(at, (0, 0, yaw), (-0.25, -0.02, 0.0062)), yaw=yaw + 90)
            T.box((0.05, d * 0.5, 0.0008), offset(at, (0, 0, yaw), (-0.06, d * 0.1, 0.0062)), M("TapeBrown"), bevel=0, rot=(0, 0, yaw))
        z += 0.0125
    top = z + 0.002
    for x in (-0.22, 0.24):
        T.tube([(x, -0.40, 0.004), (x, -0.40, top), (x, 0.40, top), (x, 0.40, 0.004)], 0.0022, (0, 0, 0), M("PaperBrown"), seg=4, smooth=0)
    T.tube([(-0.47, 0.02, 0.004), (-0.47, 0.02, top + 0.002), (0.47, 0.02, top + 0.002), (0.47, 0.02, 0.004)], 0.0022, (0, 0, 0), M("PaperBrown"), seg=4, smooth=0)
    ring(0.012, 0.002, (-0.22, 0.02, top + 0.004), M("PaperBrown"), seg=8, rseg=4, rot=(70, 0, 30))


# ================================================================================================ crates

@asset("crate_plastic", "storage", "Stackable plastic crate 60 x 40 cm with handle holes", dims=(0.60, 0.40, 0.32), tol=0.05, collider="box", budget=4000,
       interact="carryable; stacks at 0.30 m pitch", notes="handle openings are real cut-outs")
def crate_plastic():
    grey = M.plastic("StorageCrateGrey", (0.36, 0.40, 0.44))
    W, D, H, t = 0.60, 0.40, 0.32, 0.008
    T.box((W - 0.03, D - 0.03, t), (0, 0, 0.012 + t / 2), grey, bevel=0.002)
    for sy in (-1, 1):
        p = T.box((W - 0.012, t, H - 0.012), (0, sy * (D / 2 - 0.01), 0.012 + (H - 0.012) / 2), grey, bevel=0.002)
        cut(p, T.cutter_box((0.13, 0.05, 0.035), (0, sy * (D / 2 - 0.01), H - 0.06)))
        for x in (-0.22, -0.11, 0.11, 0.22):
            T.box((0.012, 0.008, H - 0.06), (x, sy * (D / 2 - 0.004), 0.012 + (H - 0.06) / 2), grey, bevel=0.002)
    for sx in (-1, 1):
        p = T.box((t, D - 0.012, H - 0.012), (sx * (W / 2 - 0.01), 0, 0.012 + (H - 0.012) / 2), grey, bevel=0.002)
        cut(p, T.cutter_box((0.05, 0.12, 0.035), (sx * (W / 2 - 0.01), 0, H - 0.06)))
        for y in (-0.13, 0.13):
            T.box((0.008, 0.012, H - 0.06), (sx * (W / 2 - 0.004), y, 0.012 + (H - 0.06) / 2), grey, bevel=0.002)
    T.frame((W, D), 0.016, 0.03, (0, 0, H - 0.015), grey, bevel=0.004, rot=(90, 0, 0))
    T.frame((W - 0.004, D - 0.004), 0.012, 0.012, (0, 0, 0.19), grey, bevel=0.003, rot=(90, 0, 0))
    T.frame((W - 0.03, D - 0.03), 0.02, 0.014, (0, 0, 0.007), grey, bevel=0.003, rot=(90, 0, 0))
    T.frame((0.11, 0.06), 0.006, 0.004, (0.17, -D / 2 - 0.001, 0.10), grey, bevel=0.001)
    T.box((0.10, 0.001, 0.05), (0.17, -D / 2 + 0.0015, 0.10), M("Paper"), bevel=0)


@asset("crate_bottles", "storage", "Drinks crate with twenty beer bottles", dims=(0.40, 0.30, 0.275), tol=0.06, collider="box", budget=16000, maxmats=14,
       interact="carryable (deposit crates, 'Depot')", notes="same footprint as the old DrinkCrate cube; stacks at 0.26 m pitch")
def crate_bottles():
    blue = M("PlasticBlue")
    W, D, H, t = 0.40, 0.30, 0.26, 0.007
    T.box((W - 0.02, D - 0.02, t), (0, 0, 0.01), blue, bevel=0.002)
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.box((0.035, 0.035, H), (sx * (W / 2 - 0.0175), sy * (D / 2 - 0.0175), H / 2), blue, bevel=0.006)
    for sy in (-1, 1):
        T.box((W - 0.06, t, 0.10), (0, sy * (D / 2 - 0.006), 0.056), blue, bevel=0.002)
        T.box((W - 0.06, t + 0.006, 0.04), (0, sy * (D / 2 - 0.007), H - 0.02), blue, bevel=0.004)
        T.box((0.02, t, H - 0.14), (0, sy * (D / 2 - 0.006), 0.17), blue, bevel=0.002)
    for sx in (-1, 1):
        T.box((t, D - 0.06, 0.10), (sx * (W / 2 - 0.006), 0, 0.056), blue, bevel=0.002)
        p = T.box((t + 0.006, D - 0.06, 0.075), (sx * (W / 2 - 0.007), 0, H - 0.0375), blue, bevel=0.004)
        cut(p, T.cutter_box((0.05, 0.11, 0.03), (sx * (W / 2 - 0.007), 0, H - 0.04)))
    m, r = LP.use("sto_crate")
    quad(0.26, 0.08, (0, -D / 2 + 0.002, 0.056), m, r)
    quad(0.26, 0.08, (0, D / 2 - 0.002, 0.056), m, r, rot=(0, 0, 180))
    for i in range(1, 5):
        T.box((0.003, D - 0.03, 0.07), (-W / 2 + 0.014 + i * 0.0745, 0, 0.05), blue, bevel=0)
    for j in range(1, 4):
        T.box((W - 0.03, 0.003, 0.07), (0, -D / 2 + 0.016 + j * 0.067, 0.05), blue, bevel=0)
    rng = np.random.default_rng(2)
    for i in range(5):
        for j in range(4):
            if (i, j) in ((4, 0), (2, 3)):
                continue                                                                        # two empties missing
            PL.put("beer_bottle", (-W / 2 + 0.014 + (i + 0.5) * 0.0745, -D / 2 + 0.016 + (j + 0.5) * 0.067, 0.0145), rot=(0, 0, float(rng.uniform(0, 360))), seg=8)


# ================================================================================================ pallets

def pallet(at=(0, 0, 0)):
    """Euro pallet 1200 x 800 x 144: five deck boards, three cross boards, nine blocks, three skids."""
    x0, y0, z0 = at
    wood = M("WoodPallet")
    rng = np.random.default_rng(6)

    def j(a=0.003):
        return float(rng.uniform(-a, a))
    for y, w in ((-0.35, 0.10), (0.0, 0.145), (0.35, 0.10)):
        T.box((1.20, w, 0.022), (x0 + j(), y0 + y, z0 + 0.011), wood, bevel=0.003, rot=(0, 0, j(0.2)))
        for x in (-0.5275, 0.0, 0.5275):
            T.box((0.145, w, 0.078), (x0 + x + j(), y0 + y + j(0.002), z0 + 0.061), wood, bevel=0.004)
    for x in (-0.5275, 0.0, 0.5275):
        T.box((0.145, 0.80, 0.022), (x0 + x, y0 + j(), z0 + 0.111), wood, bevel=0.003, rot=(0, 0, j(0.15)))
    for y, w in ((-0.3275, 0.145), (-0.165, 0.10), (0.0, 0.145), (0.165, 0.10), (0.3275, 0.145)):
        T.box((1.20, w, 0.022), (x0 + j(), y0 + y, z0 + 0.133), wood, bevel=0.003, rot=(0, 0, j(0.2)))
        for x in (-0.5275, 0.0, 0.5275):
            for s in (-1, 1):
                T.cyl(0.004, 0.002, (x0 + x + s * 0.035, y0 + y + s * w * 0.2, z0 + 0.1445), M("SteelDark"), seg=6, bevel=0, name="nail")
    T.collider((x0, y0, z0 + 0.072), (1.20, 0.80, 0.144))


@asset("pallet_euro", "storage", "Euro pallet 120 x 80 cm, used", dims=(1.20, 0.80, 0.146), tol=0.04, collider="compound", budget=3000,
       notes="correct board / block construction; forklift openings on all four sides")
def pallet_euro():
    pallet()


@asset("pallet_drinks_wrapped", "storage", "Pallet with a stretch-wrapped stack of drinks cartons and water six-packs", dims=(1.22, 0.82, 1.27), tol=0.06,
       collider="box", budget=45000, maxmats=20, notes="delivery from Zentralschweiz Getränke AG; replaces the old Pallet + WaterStack cubes")
def pallet_drinks_wrapped():
    pallet()
    rng = np.random.default_rng(12)
    z = 0.146
    for layer in range(3):
        for i in range(3):
            for j in range(3):
                if layer % 2 == 0:
                    carton((0.395, 0.262, 0.255), ((i - 1) * 0.40, (j - 1) * 0.266, z), yaw=float(rng.uniform(-1, 1)), art="sto_print_drinks" if j == 0 else None,
                           ship=False, holes=False)
        if layer % 2 == 1:                                                                      # crossed layer for stability
            for i in range(2):
                for j in range(2):
                    carton((0.59, 0.395, 0.255), ((i - 0.5) * 0.60, (j - 0.5) * 0.40, z), yaw=float(rng.uniform(-1, 1)), art="sto_print_drinks" if j == 0 else None,
                           ship=False, holes=False)
        z += 0.2585
    T.box((1.20, 0.80, 0.004), (0, 0, z + 0.002), M("Cardboard"), bevel=0.001)                         # layer pad
    for i in range(4):
        for j in range(2):
            if (i, j) == (3, 0):
                continue
            sixpack((-0.44 + i * 0.295, -0.29 + j * 0.20, z + 0.004), yaw=float(rng.uniform(-3, 3)))
    wrap = M("ClearPlastic")
    T.box((1.215, 0.815, 0.86), (0, 0, 0.10 + 0.43), wrap, bevel=0.01, name="wrap")
    for k in range(4):                                                                          # film overlaps
        T.box((1.222, 0.822, 0.012), (0, 0, 0.22 + k * 0.19), wrap, bevel=0.002, rot=(1.2 * (-1) ** k, 0, 0))
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.box((0.05, 0.004, 0.78), (sx * 0.585, sy * 0.412, 0.54), M("PaperBrown"), bevel=0.001)
            T.box((0.004, 0.05, 0.78), (sx * 0.612, sy * 0.385, 0.54), M("PaperBrown"), bevel=0.001)
    T.box((0.24, 0.002, 0.17), (0.30, -0.413, 0.62), M("ClearPlastic"), bevel=0)
    lab("sto_delivery", 0.21, 0.15, (0.30, -0.4125, 0.62), (0, 3, 0))
    lab("sto_ship", 0.21, 0.14, (-0.30, -0.4135, 0.70))


# ================================================================================================ handling

@asset("sack_truck", "storage", "Sack truck (hand trolley) with solid rubber wheels", dims=(0.50, 0.50, 1.16), tol=0.08, collider="box", budget=6000,
       interact="examine / push; stands upright on its toe plate", notes="handles towards +Y, toe plate towards -Y")
def sack_truck():
    red = M.paint("StorageTruckRed", (0.62, 0.09, 0.07))
    for sx in (-1, 1):
        x = sx * 0.17
        T.tube([(x, -0.005, 0.012), (x, 0.01, 0.50), (x, 0.03, 0.98), (x, 0.08, 1.10), (x, 0.17, 1.14), (x, 0.24, 1.10)], 0.014, (0, 0, 0), red, seg=8, smooth=4)
        T.cyl(0.018, 0.11, (x, 0.205, 1.123), M("Rubber"), seg=10, axis='y', bevel=0.004, rot=(22, 0, 0))
        T.tube([(x, 0.012, 0.45), (x, 0.13, 0.16), (x, 0.14, 0.10)], 0.011, (0, 0, 0), red, seg=6, smooth=0)
        wheel((sx * 0.225, 0.14, 0.10), r=0.10, w=0.045)
    for z in (0.30, 0.62, 0.94):
        y = 0.006 + (z / 0.98) * 0.022
        T.box((0.34, 0.006, 0.04), (0, y - 0.012, z), red, bevel=0.002)
    T.tube([(0, -0.004, 0.30), (0, 0.022, 0.94)], 0.009, (0, 0, 0), red, seg=6, smooth=0)
    T.cyl(0.009, 0.44, (0, 0.14, 0.10), M("SteelDark"), seg=8, axis='x', bevel=0.001)
    T.box((0.38, 0.24, 0.006), (0, -0.115, 0.003), red, bevel=0.002)
    T.box((0.38, 0.006, 0.06), (0, 0.002, 0.03), red, bevel=0.002)
    for sx in (-1, 1):
        T.extrude([(0, 0), (0.10, 0), (0, 0.06)], 0.004, (sx * 0.186, -0.002, 0.006), red, bevel=0.0008, rot=(0, 0, -90))
    T.box((0.10, 0.004, 0.035), (0, -0.01, 0.62), M("PaintWhite"), bevel=0.001)


@asset("step_ladder", "storage", "Folding step ladder, two steps and platform, aluminium", dims=(0.46, 0.62, 0.98), tol=0.08, collider="box", budget=6000,
       interact="examine; rear frame folds (part rear, hinge at the top, 24 deg)", notes="steps towards -Y")
def step_ladder():
    alu = M("Aluminium")
    hinge = (0, 0.02, 0.60)
    for sx in (-1, 1):
        T.tube([(sx * 0.215, -0.26, 0.012), (sx * 0.19, 0.02, 0.60), (sx * 0.185, 0.07, 0.86), (sx * 0.15, 0.085, 0.955), (0, 0.09, 0.97)], 0.013, (0, 0, 0), alu, seg=8, smooth=3)
        T.box((0.04, 0.05, 0.024), (sx * 0.216, -0.262, 0.012), M("Rubber"), bevel=0.006)
        T.box((0.03, 0.02, 0.05), (sx * 0.19, 0.03, 0.60), M("PlasticBlack"), bevel=0.006)
    for z, y, d in ((0.215, -0.165, 0.11), (0.43, -0.065, 0.12)):
        T.box((0.40, d, 0.024), (0, y, z), alu, bevel=0.003)
        T.grille(0.37, d - 0.02, 5, (0, y, z + 0.0125), M("Rubber"), depth=0.002, rot=(-90, 0, 0), tilt=0)
    T.box((0.37, 0.24, 0.024), (0, 0.06, 0.61), alu, bevel=0.003)                                       # top platform
    T.box((0.33, 0.20, 0.003), (0, 0.06, 0.6235), M("Rubber"), bevel=0.001)
    lab("sto_ladder", 0.045, 0.06, (0, -0.1255, 0.43), (0, 0, 0))
    T.box((0.05, 0.002, 0.065), (0, -0.1245, 0.43), M("PaintYellow"), bevel=0)
    p = "rear"
    T.part(p, hinge, (1, 0, 0), angle=24)
    for sx in (-1, 1):
        T.tube([(sx * 0.175, 0.03, 0.595), (sx * 0.20, 0.33, 0.012)], 0.012, (0, 0, 0), alu, seg=8, smooth=0, part=p)
        T.box((0.036, 0.05, 0.024), (sx * 0.20, 0.335, 0.012), M("Rubber"), bevel=0.006, part=p)
    T.tube([(-0.185, 0.17, 0.32), (0.185, 0.17, 0.32)], 0.009, (0, 0, 0), alu, seg=6, smooth=0, part=p)
    for sx in (-1, 1):                                                                          # spreader straps
        T.box((0.003, 0.33, 0.016), (sx * 0.205, 0.045, 0.33), M("SteelDark"), bevel=0.0005, rot=(0, 0, 0))


@asset("roll_cage", "storage", "Roll cage (wire-mesh delivery trolley) on castors", dims=(0.72, 0.82, 1.70), tol=0.06, collider="compound", budget=14000,
       interact="examine / push; cartons are loaded through the open front (-Y)", notes="three mesh sides, open front with two retaining straps")
def roll_cage():
    zinc = M("ZincShelf")
    W, D, H, zb = 0.70, 0.80, 1.70, 0.16
    for sx in (-1, 1):
        for sy in (-1, 1):
            castor((sx * (W / 2 - 0.06), sy * (D / 2 - 0.07), 0), yaw=20 * sx, r=0.05, mat="RubberGrey")
    T.frame((W, D), 0.03, 0.03, (0, 0, zb - 0.015), zinc, bevel=0.004, rot=(90, 0, 0))
    T.box((W - 0.05, D - 0.05, 0.012), (0, 0, zb - 0.008), M("PlasticDark"), bevel=0.002)
    for x in (-0.2, 0.0, 0.2):
        T.box((0.025, D - 0.06, 0.02), (x, 0, zb - 0.024), zinc, bevel=0.002)

    def panel(p0, p1):
        """Mesh panel between two base points (x, y), from zb to H."""
        (xa, ya), (xb, yb) = p0, p1
        T.tube([(xa, ya, zb), (xa, ya, H - 0.02), (xb, yb, H - 0.02), (xb, yb, zb)], 0.011, (0, 0, 0), zinc, seg=8, smooth=0)
        n = 7
        for k in range(1, n):
            t = k / n
            x, y = xa + (xb - xa) * t, ya + (yb - ya) * t
            T.tube([(x, y, zb), (x, y, H - 0.02)], 0.003, (0, 0, 0), zinc, seg=4, smooth=0)
        for k in range(1, 11):
            z = zb + k * (H - 0.02 - zb) / 11
            T.tube([(xa, ya, z), (xb, yb, z)], 0.003 if k % 4 else 0.006, (0, 0, 0), zinc, seg=4, smooth=0)
    panel((-W / 2 + 0.012, -D / 2 + 0.012), (-W / 2 + 0.012, D / 2 - 0.012))
    panel((W / 2 - 0.012, -D / 2 + 0.012), (W / 2 - 0.012, D / 2 - 0.012))
    panel((-W / 2 + 0.03, D / 2 - 0.012), (W / 2 - 0.03, D / 2 - 0.012))
    for z in (0.75, 1.25):
        T.tube([(-W / 2 + 0.012, -D / 2 + 0.005, z), (-0.1, -D / 2 - 0.004, z - 0.03), (0.1, -D / 2 - 0.004, z - 0.03), (W / 2 - 0.012, -D / 2 + 0.005, z)], 0.006, (0, 0, 0),
               M("PlasticYellow"), seg=6, smooth=3)
        T.box((0.03, 0.012, 0.04), (W / 2 - 0.014, -D / 2 + 0.004, z), M("SteelDark"), bevel=0.003)
    T.box((0.16, 0.003, 0.10), (0, D / 2 - 0.026, 1.45), M("PlasticWhite"), bevel=0.001)
    lab("sto_ship", 0.15, 0.10, (0, D / 2 - 0.028, 1.45))
    T.collider((0, 0, 0.085), (W, D, 0.17))
    T.collider((-W / 2 + 0.012, 0, 0.93), (0.03, D, 1.54))
    T.collider((W / 2 - 0.012, 0, 0.93), (0.03, D, 1.54))
    T.collider((0, D / 2 - 0.012, 0.93), (W, 0.03, 1.54))


@asset("waste_container_wheeled", "storage", "Wheeled waste container 240 l with hinged lid", dims=(0.58, 0.76, 1.08), tol=0.06, collider="box", budget=6000,
       interact="lid opens on the rear hinge (part lid, about X, -95 deg); bin bags are thrown in", notes="handle and wheels at the back (+Y)")
def waste_container_wheeled():
    green = M.plastic("StorageBinGreen", (0.08, 0.20, 0.14))
    body = taper((0.44, 0.52), (0.56, 0.68), 0.94, (0, -0.02, 0.06), green, bevel=0.03, seg=3, shift=(0, -0.0))
    cut(body, taper((0.41, 0.49), (0.53, 0.65), 0.95, (0, -0.02, 0.085), None, bevel=0.0))
    T.frame((0.58, 0.70), 0.03, 0.035, (0, -0.02, 0.985), green, bevel=0.008, rot=(90, 0, 0))
    for x in (-0.14, 0.0, 0.14):
        T.box((0.03, 0.014, 0.50), (x, -0.33, 0.62), green, bevel=0.005, rot=(-4.9, 0, 0))
    T.box((0.30, 0.10, 0.06), (0, -0.22, 0.03), green, bevel=0.01)                                     # front foot
    for sx in (-1, 1):
        wheel((sx * 0.245, 0.25, 0.10), r=0.10, w=0.045, hub="PlasticDark")
        T.box((0.04, 0.07, 0.12), (sx * 0.20, 0.30, 0.95), green, bevel=0.008)
    T.cyl(0.011, 0.50, (0, 0.25, 0.10), M("SteelDark"), seg=8, axis='x', bevel=0.001)
    T.cyl(0.016, 0.46, (0, 0.345, 0.965), green, seg=10, axis='x', bevel=0.003)                        # push handle
    lab("sto_bin", 0.22, 0.12, (0, -0.325, 0.74), (-4.9, 0, 0))
    T.box((0.23, 0.002, 0.13), offset((0, -0.325, 0.74), (-4.9, 0, 0), (0, 0.0012, 0)), M("Paper"), bevel=0, rot=(-4.9, 0, 0))
    p = "lid"
    T.part(p, (0, 0.315, 1.005), (1, 0, 0), angle=-95)
    T.box((0.60, 0.72, 0.03), (0, -0.03, 1.02), green, bevel=0.012, seg=3, part=p)
    T.box((0.50, 0.58, 0.022), (0, -0.04, 1.042), green, bevel=0.01, seg=2, part=p)
    T.box((0.20, 0.03, 0.02), (0, -0.395, 1.012), green, bevel=0.006, part=p)                          # grip lip
    for sx in (-1, 1):
        T.cyl(0.014, 0.05, (sx * 0.20, 0.315, 1.005), green, seg=10, axis='x', bevel=0.003, part=p)


# ================================================================================================ cleaning

@asset("mop", "storage", "String mop with blue handle", dims=(0.22, 0.21, 1.42), tol=0.12, collider="box", budget=5000,
       interact="carryable (Carryable 'mop'): wipe up spills", notes="modelled standing upright on its strands; lean it against a wall (about 8 deg)")
def mop():
    T.cyl(0.0125, 1.22, (0, 0, 0.80), M.paint("StorageMopBlue", (0.14, 0.30, 0.62)), seg=10, bevel=0.003)
    T.cyl(0.015, 0.04, (0, 0, 1.40), M("PlasticBlack"), seg=10, bevel=0.006)
    T.cyl(0.004, 0.02, (0, 0, 1.40), M("ScreenOff"), seg=6, axis='y', bevel=0)
    T.lathe([(0, 0.13), (0.03, 0.13), (0.034, 0.14), (0.026, 0.19), (0.016, 0.21), (0, 0.21)], (0, 0, 0), M("PlasticBlue"), seg=12)
    strand = M.fabric("StorageMopStrand", (0.74, 0.72, 0.66), rough=0.98)
    rng = np.random.default_rng(7)
    for i in range(34):
        a = i * 2.39996
        r0 = 0.008 + 0.018 * rng.random()
        r1 = 0.05 + 0.065 * rng.random()
        zz = 0.006 + 0.012 * rng.random()
        T.tube([(r0 * math.cos(a), r0 * math.sin(a), 0.14), (r0 * 1.6 * math.cos(a), r0 * 1.6 * math.sin(a), 0.07), (r1 * 0.75 * math.cos(a + 0.2), r1 * 0.75 * math.sin(a + 0.2), zz + 0.01),
                (r1 * math.cos(a + 0.5), r1 * math.sin(a + 0.5), zz)], 0.0055, (0, 0, 0), strand, seg=5, smooth=3)


@asset("mop_bucket", "storage", "Wheeled mop bucket with wringer", dims=(0.43, 0.56, 0.92), tol=0.08, collider="box", budget=7000,
       interact="examine / wring the mop (lever is part lever, about X, 50 deg); dirty water inside", notes="wringer at the back (+Y)")
def mop_bucket():
    yel = M.plastic("StorageBucketYellow", (0.90, 0.72, 0.08))
    body = taper((0.30, 0.42), (0.36, 0.50), 0.30, (0, 0, 0.09), yel, bevel=0.03, seg=3)
    cut(body, taper((0.285, 0.405), (0.345, 0.485), 0.31, (0, 0, 0.10), None, bevel=0.0))
    T.frame((0.38, 0.52), 0.02, 0.022, (0, 0, 0.385), yel, bevel=0.006, rot=(90, 0, 0))
    T.box((0.31, 0.45, 0.003), (0, 0, 0.27), M.gloss("StorageDirtyWater", (0.20, 0.19, 0.13), rough=0.08), bevel=0)
    for sx in (-1, 1):
        for sy in (-1, 1):
            castor((sx * 0.13, sy * 0.19, 0), yaw=30 * sx * sy, r=0.03, mat="RubberGrey")
            T.box((0.05, 0.05, 0.02), (sx * 0.13, sy * 0.185, 0.095), yel, bevel=0.006)
    T.tube([(-0.19, 0.0, 0.385), (-0.20, -0.15, 0.40), (0, -0.265, 0.41), (0.20, -0.15, 0.40), (0.19, 0, 0.385)], 0.006, (0, 0, 0), M("Chrome"), seg=6)
    # wringer: funnel on the rim with a press plate and lever
    blue = M("PlasticBlue")
    for sx in (-1, 1):
        T.box((0.008, 0.20, 0.20), (sx * 0.15, 0.15, 0.45), blue, bevel=0.003)
    T.box((0.30, 0.008, 0.20), (0, 0.25, 0.45), blue, bevel=0.003)
    T.box((0.30, 0.008, 0.16), (0, 0.075, 0.44), blue, bevel=0.003, rot=(14, 0, 0))
    for k in range(6):
        T.box((0.012, 0.004, 0.13), (-0.11 + k * 0.044, 0.07, 0.44), M("ScreenOff"), bevel=0, rot=(14, 0, 0))
    T.box((0.28, 0.012, 0.15), (0, 0.19, 0.45), M("PlasticGrey"), bevel=0.003, rot=(-8, 0, 0))          # press plate
    p = "lever"
    T.part(p, (0, 0.255, 0.50), (1, 0, 0), angle=50)
    T.cyl(0.012, 0.36, (0, 0.255, 0.50), M("SteelDark"), seg=8, axis='x', bevel=0.002, part=p)
    T.tube([(0.172, 0.255, 0.50), (0.176, 0.262, 0.70), (0.176, 0.25, 0.86)], 0.011, (0, 0, 0), M("SteelBrushed"), seg=8, part=p)
    T.cyl(0.017, 0.11, (0.176, 0.249, 0.865), M("Rubber"), seg=10, bevel=0.005, part=p)


@asset("broom", "storage", "Indoor broom with wooden handle", dims=(0.30, 0.062, 1.43), tol=0.12, collider="box", budget=4000,
       notes="modelled standing upright on its bristles; lean it against a wall")
def broom():
    T.cyl(0.012, 1.30, (0, 0, 0.775), M("WoodPine"), seg=10, bevel=0.004)
    T.cyl(0.0125, 0.012, (0, 0, 1.424), M("PlasticRed"), seg=10, bevel=0.004)
    T.cyl(0.018, 0.07, (0, 0, 0.135), M("PlasticRed"), seg=10, bevel=0.004, r2=0.014)
    T.rbox((0.30, 0.06, 0.035), (0, 0, 0.095), M("PlasticRed"), radius=0.012, bevel=0.004)
    br = M.fabric("StorageBristle", (0.10, 0.09, 0.08), rough=0.9)
    for i in range(22):
        x = -0.138 + i * 0.01315
        T.box((0.011, 0.05 + 0.012 * (i % 2), 0.082), (x, 0, 0.041), br, bevel=0.002, seg=1, rot=(0, (i - 10.5) * 0.9, 0))
    lo = min(v.co.z for ob in T.since(0) for v in ob.data.vertices)
    T.move(T.since(0), by=(0, 0, -lo))


@asset("dustpan_brush", "storage", "Dustpan with hand brush", dims=(0.24, 0.36, 0.068), tol=0.15, collider="box", budget=4000)
def dustpan_brush():
    grey = M("PlasticGrey")
    T.box((0.23, 0.20, 0.004), (0, -0.07, 0.006), grey, bevel=0.001, rot=(2.5, 0, 0))
    for sx in (-1, 1):
        T.extrude([(-0.10, 0), (0.10, 0), (0.10, 0.06), (-0.10, 0.008)], 0.004, (sx * 0.115, -0.07, 0.0), grey, bevel=0.001, rot=(0, 0, 90))
    T.box((0.234, 0.006, 0.068), (0, 0.032, 0.034), grey, bevel=0.002)
    T.box((0.21, 0.07, 0.004), (0, 0.0, 0.066), grey, bevel=0.001)
    T.box((0.23, 0.012, 0.003), (0, -0.172, 0.0018), M("Rubber"), bevel=0.001)
    T.box((0.035, 0.14, 0.022), (0, 0.105, 0.045), grey, bevel=0.008, seg=3)
    ring(0.012, 0.004, (0, 0.18, 0.045), grey, seg=10, rseg=5)
    # hand brush lying in the pan
    red = M("PlasticRed")
    mk = T.mark()
    T.box((0.04, 0.16, 0.018), (0, 0, 0.045), red, bevel=0.007, seg=3)
    T.box((0.026, 0.12, 0.016), (0, 0.135, 0.047), red, bevel=0.007, seg=3)
    for k in range(10):
        T.box((0.034, 0.012, 0.036), (0, -0.068 + k * 0.015, 0.02), M.fabric("StorageBristle", (0.10, 0.09, 0.08), rough=0.9), bevel=0.002, seg=1)
    T.move(T.since(mk), rot=(0, 0, 24), about=(0, 0, 0))
    T.move(T.since(mk), by=(0.02, -0.07, 0.008))


@asset("cleaning_caddy", "storage", "Cleaning caddy with spray bottles, cloths and sponge", dims=(0.40, 0.27, 0.33), tol=0.1, collider="box", budget=7000, maxmats=14,
       interact="carryable set for cleaning tasks", notes="invented cleaner brands Glanzo, Sanifix, Putzblitz")
def cleaning_caddy():
    blue = M.plastic("StorageCaddyBlue", (0.12, 0.30, 0.55))
    body = taper((0.34, 0.22), (0.40, 0.27), 0.13, (0, 0, 0), blue, bevel=0.015, seg=2)
    cut(body, taper((0.325, 0.205), (0.385, 0.255), 0.14, (0, 0, 0.008), None, bevel=0.0))
    T.box((0.006, 0.23, 0.11), (0, 0, 0.065), blue, bevel=0.002)
    h = T.box((0.012, 0.16, 0.20), (0, 0, 0.21), blue, bevel=0.004)
    cut(h, T.cutter_box((0.05, 0.10, 0.035), (0, 0, 0.275)))
    spray_bottle((-0.11, 0.05, 0.01), 0, yaw=-10)
    spray_bottle((-0.11, -0.05, 0.01), 1, yaw=8)
    spray_bottle((0.10, 0.055, 0.01), 2, yaw=14)
    T.box((0.10, 0.065, 0.035), (0.11, -0.06, 0.028), M("PlasticYellow"), bevel=0.008, seg=2, rot=(0, 0, 8))        # sponge
    T.box((0.10, 0.065, 0.008), (0.11, -0.06, 0.049), M("PlasticGreen"), bevel=0.002, rot=(0, 0, 8))
    T.soft((0.14, 0.16, 0.03), (0.195, -0.01, 0.125), M.fabric("StorageClothPink", (0.80, 0.42, 0.50)), puff=0.5, wrinkle=0.004, seed=3, res=8, pinch=0.6, rot=(0, 78, 0))
    T.soft((0.10, 0.09, 0.05), (0.16, 0.02, 0.06), M("PlasticYellow"), puff=0.7, wrinkle=0.006, seed=5, res=6, pinch=0.8)                        # rubber gloves


@asset("cleaning_tool_rail", "storage", "Wall rail with clips holding squeegee, scrubbing brush, dust brush and cloth", dims=(0.60, 0.085, 0.43), tol=0.12, wall=True,
       collider="box", budget=5000, notes="z = 0 is the lowest tool end; the rail is at z = 0.35..0.40 - mount with the rail at 1.60 m (z0 = 1.22 m)")
def cleaning_tool_rail():
    zr = 0.55
    T.box((0.60, 0.012, 0.05), (0, -0.006, zr), M("Aluminium"), bevel=0.003)
    lab("sto_clean_sign", 0.12, 0.032, (0.23, -0.0125, zr))
    xs = (-0.21, -0.07, 0.07)
    for x in xs + (0.20,):
        for s in (-1, 1):
            T.box((0.012, 0.035, 0.035), (x + s * 0.016, -0.03, zr), M("RubberGrey"), bevel=0.005)
        T.box((0.05, 0.008, 0.04), (x, -0.016, zr), M("PlasticDark"), bevel=0.002)
    # squeegee
    x = xs[0]
    T.cyl(0.011, 0.36, (x, -0.035, 0.40), M("PlasticBlue"), seg=10, bevel=0.003)
    T.box((0.30, 0.02, 0.03), (x + 0.03, -0.035, 0.21), M("Aluminium"), bevel=0.004)
    T.box((0.30, 0.004, 0.022), (x + 0.03, -0.035, 0.185), M("Rubber"), bevel=0.001)
    # scrubbing brush on a short handle
    x = xs[1]
    T.cyl(0.011, 0.30, (x, -0.035, 0.44), M("WoodPine"), seg=10, bevel=0.003)
    T.box((0.07, 0.035, 0.11), (x, -0.035, 0.24), M("PlasticGreen"), bevel=0.008)
    T.box((0.064, 0.02, 0.10), (x, -0.062, 0.24), M.fabric("StorageBristleWhite", (0.85, 0.84, 0.78), rough=0.9), bevel=0.003, seg=1)
    # feather-ish dust brush
    x = xs[2]
    T.cyl(0.010, 0.22, (x, -0.035, 0.47), M("PlasticYellow"), seg=10, bevel=0.003)
    T.lathe([(0, 0), (0.02, 0.02), (0.045, 0.10), (0.04, 0.17), (0.014, 0.20), (0, 0.20)], (x, -0.04, 0.165), M.fabric("StorageDuster", (0.85, 0.45, 0.12), rough=0.98),
            seg=12, scale=(1, 0.75, 1))
    # floor cloth over the last clip
    def drape(u, v):
        return (0, -0.012 * math.sin(u * 5) * (0.3 + 0.7 * (1 - v) / 2), 0.003 * math.sin(u * 9 + v * 3))
    T.sheet(0.17, 0.34, drape, (0.20, -0.036, 0.385), M.fabric("StorageClothGrey", (0.50, 0.52, 0.55)), res=(10, 10), thickness=0.004, rot=(90, 0, 0))
    lo = min(v.co.z for ob in T.since(0) for v in ob.data.vertices)
    T.move(T.since(0), by=(0, 0, -lo))


@asset("shelf_cleaning_supplies", "storage", "Wall shelf with cleaning supplies and toilet-roll packs", dims=(0.80, 0.25, 0.70), tol=0.1, wall=True, collider="box",
       budget=9000, maxmats=16, notes="z = 0 is the bottom of the lower brackets; mount at 1.45 m (replaces the ChemShelf)")
def shelf_cleaning_supplies():
    for z in (0.12, 0.47):
        T.box((0.80, 0.24, 0.02), (0, -0.12, z), M("LaminateWhite"), bevel=0.003)
        for x in (-0.32, 0.32):
            T.extrude([(0, 0), (0.20, 0.11), (0.20, 0.12), (0, 0.12)], 0.004, (x, -0.002, z - 0.13), M("PaintGrey"), bevel=0.0008, rot=(0, 0, -90))
            T.box((0.02, 0.004, 0.12), (x, -0.002, z - 0.07), M("PaintGrey"), bevel=0.001)
    z = 0.13
    for i, k in enumerate((0, 0, 1, 2, 1)):
        spray_bottle((-0.33 + i * 0.105, -0.13 + (i % 2) * 0.02, z), k, yaw=(i * 37) % 25 - 12)
    canister((0.27, -0.12, z), yaw=92)
    T.box((0.10, 0.07, 0.12), (0.13, -0.13, z + 0.06), M("PaperBrown"), bevel=0.004, rot=(0, 0, 8))                # box of bin bags
    z = 0.48
    m, r = LP.use("sto_rollpack")
    for i, x in enumerate((-0.20, 0.19)):
        T.soft((0.36, 0.22, 0.21), (x, -0.125, z + 0.105), M("PlasticWhite"), puff=0.25, wrinkle=0.002, seed=3 + i, res=8, pinch=0.35)
        quad(0.24, 0.15, (x, -0.2365, z + 0.105), m, r)


@asset("canister_stack", "storage", "Stack of 5 l screen-wash canisters", dims=(0.60, 0.29, 0.585), tol=0.08, collider="box", budget=6000,
       notes="sales stock for the forecourt (Scheibenklar -20 C, invented brand Klarsicht)")
def canister_stack():
    for i in range(3):
        for j in range(2):
            canister((-0.20 + i * 0.20, -0.07 + j * 0.14, 0), yaw=(i * 3 + j * 5) % 4 - 2)
    T.box((0.60, 0.28, 0.006), (0, 0, 0.285), M("Cardboard"), bevel=0.001)
    for i in range(2):
        canister((-0.20 + i * 0.21, -0.065, 0.288), yaw=3 - i * 5)
    canister((-0.10, 0.075, 0.288), yaw=182)


# ================================================================================================ building services

@asset("ceiling_light_tube", "storage", "Fluorescent batten light with wire guard", dims=(1.27, 0.11, 0.115), tol=0.12, hang=True, collider="none", budget=4000,
       interact="light source: emissive tube (flicker / power cut)", notes="ceiling at z = 0; replaces LuminaireMesh(…, 1) and the StorageBulb")
def ceiling_light_tube():
    white = M("PaintWhite")
    T.box((1.24, 0.06, 0.045), (0, 0, -0.0225), white, bevel=0.004)
    T.box((1.24, 0.10, 0.004), (0, 0, -0.047), white, bevel=0.001)
    T.cyl(0.013, 1.18, (0, 0, -0.075), M("LightCool"), seg=10, axis='x', bevel=0.002)
    for sx in (-1, 1):
        T.box((0.022, 0.04, 0.05), (sx * 0.605, 0, -0.07), M("PlasticWhite"), bevel=0.004)
        T.cyl(0.0135, 0.012, (sx * 0.585, 0, -0.075), M("Aluminium"), seg=10, axis='x', bevel=0.001)
    wire = M("ZincShelf")
    for k in range(7):
        x = -0.54 + k * 0.18
        T.tube([(x, -0.05, -0.047), (x, -0.05, -0.085), (x, -0.025, -0.108), (x, 0.025, -0.108), (x, 0.05, -0.085), (x, 0.05, -0.047)], 0.002, (0, 0, 0), wire, seg=4, smooth=0)
    for y, z in ((-0.05, -0.085), (-0.025, -0.108), (0.025, -0.108), (0.05, -0.085)):
        T.tube([(-0.56, y, z), (0.56, y, z)], 0.002, (0, 0, 0), wire, seg=4, smooth=0)
    T.tube([(0.63, 0, -0.03), (0.632, 0, -0.012), (0.634, 0, 0.0)], 0.006, (0, 0, 0), M("PlasticGrey"), seg=6, smooth=0)


@asset("water_heater", "storage", "Wall-mounted electric water heater 80 l with pipes and safety valve", dims=(0.46, 0.50, 1.06), tol=0.08, wall=True, collider="box",
       budget=6000, notes="z = 0 is the lowest pipe end; the tank is at z = 0.22..1.06 - mount with z0 = 1.0 m; the red lamp glows when heating")
def water_heater():
    white = M("EnamelWhite")
    c = (0, -0.26, 0.22)
    T.lathe([(0, 0), (0.12, 0.004), (0.20, 0.03), (0.23, 0.08), (0.23, 0.76), (0.20, 0.81), (0.12, 0.836), (0, 0.84)], c, white, seg=28)
    for z in (0.40, 0.90):
        T.box((0.30, 0.03, 0.05), (0, -0.015, z), M("PaintGrey"), bevel=0.003)
        T.box((0.20, 0.06, 0.03), (0, -0.045, z), M("PaintGrey"), bevel=0.003)
        for sx in (-1, 1):
            T.cyl(0.008, 0.006, (sx * 0.12, -0.032, z), M("Chrome"), seg=6, axis='y', bevel=0.001)
    # control cover with thermostat dial, lamp and rating plate
    T.box((0.16, 0.05, 0.14), (0, -0.475, 0.34), M("PlasticLight"), bevel=0.012, seg=2)
    T.cyl(0.026, 0.016, (-0.03, -0.505, 0.345), M("PlasticDark"), seg=16, axis='y', bevel=0.003)
    T.box((0.004, 0.006, 0.022), (-0.03, -0.513, 0.352), M("PlasticWhite"), bevel=0.001, rot=(0, 35, 0))
    T.cyl(0.007, 0.006, (0.045, -0.502, 0.37), M("LedRed"), seg=10, axis='y', bevel=0.001)
    lab("sto_boiler", 0.15, 0.089, (0, -0.4905, 0.62))
    # cold inlet with safety group, hot outlet
    cu = M("Chrome")
    T.tube([(0.08, -0.26, 0.23), (0.08, -0.26, 0.10), (0.08, -0.20, 0.06), (0.08, -0.02, 0.06)], 0.011, (0, 0, 0), cu, seg=8, smooth=3)
    T.tube([(-0.08, -0.26, 0.23), (-0.08, -0.26, 0.15), (-0.08, -0.20, 0.11), (-0.08, -0.02, 0.11)], 0.011, (0, 0, 0), cu, seg=8, smooth=3)
    for x, z, col in ((0.08, 0.06, "PlasticBlue"), (-0.08, 0.11, "PlasticRed")):
        T.cyl(0.022, 0.006, (x, -0.003, z), cu, seg=12, axis='y', bevel=0.001)
        T.cyl(0.014, 0.012, (x, -0.26, 0.20), M(col), seg=10, bevel=0.002)
    T.cyl(0.018, 0.05, (0.08, -0.26, 0.135), M("Brass"), seg=10, bevel=0.003)
    T.cyl(0.012, 0.04, (0.08, -0.29, 0.135), M("Brass"), seg=8, axis='y', bevel=0.002)
    T.box((0.03, 0.008, 0.012), (0.08, -0.314, 0.135), M("PlasticRed"), bevel=0.003)
    T.tube([(0.08, -0.26, 0.11), (0.10, -0.27, 0.06), (0.10, -0.27, 0.0)], 0.005, (0, 0, 0), M("PlasticGrey"), seg=6, smooth=2)   # drip line
    T.tube([(0.02, -0.45, 0.28), (0.04, -0.40, 0.20), (0.14, -0.10, 0.18), (0.16, -0.01, 0.18)], 0.005, (0, 0, 0), M("PlasticWhite"), seg=6)
    T.box((0.07, 0.03, 0.07), (0.16, -0.015, 0.18), M("PlasticWhite"), bevel=0.006)
