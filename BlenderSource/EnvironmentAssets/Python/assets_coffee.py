"""
Coffee station of the Rigiblick shop: cabinet, cups and their dispensers, condiments, milk, syrups, jars, tea,
hot-water urn, microwave, hot-dog roller grill, pastry case, menu board, waste unit and small things.
Everything faces -Y (the customer). The coffee machine itself is `coffee_machine` in assets_benchmark.py.
"""
import math
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog, signage
from assets_benchmark import screen_quad, offset
from assets_checkout import strip, label_up, plate, side_profile

A = "Coffee"
WH, BK, CR = LP.WHITE, LP.BLACK, LP.CREAM
KRAFT = (0.55, 0.40, 0.26)
BROWN = (0.20, 0.12, 0.07)
CUPW = (0.93, 0.92, 0.88)
RED = (0.74, 0.08, 0.08)
YEL = (0.95, 0.76, 0.10)
INK = (0.12, 0.12, 0.14)
LP.swatch(CUPW, 0.45, A)
LP.swatch((0.05, 0.05, 0.055), 0.45, A)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, A)


# ================================================================================================ artwork

L("cf_sleeve", 460, 150, [("fill", KRAFT), ("rect", 0, 0, 1, 0.08, BROWN), ("rect", 0, 0.92, 1, 0.08, BROWN),
                          ("icon", "mountain", 0.5, 0.70, 0.13, BROWN, KRAFT), ("text", "Rigi Kafi", 0.5, 0.40, 0.22, BROWN, "script", "c", 0.30),
                          ("text", "to go  ·  Rigiblick", 0.5, 0.18, 0.08, BROWN, "bold", "c", 0.28),
                          ("text", "Vorsicht heiss!", 0.14, 0.5, 0.09, BROWN, "bold", "c", 0.22), ("text", "Attention chaud!", 0.86, 0.5, 0.09, BROWN, "bold", "c", 0.22)], 0.15)


def _menu():
    chalk = (0.93, 0.92, 0.86)
    el = [("fill", (0.05, 0.06, 0.06)), ("icon", "cup", 0.14, 0.915, 0.04, chalk, (0.85, 0.65, 0.3)), ("text", "Kafi to go", 0.55, 0.915, 0.07, chalk, "script", "c", 0.7),
          ("line", 0.08, 0.86, 0.92, 0.86, 0.003, (0.85, 0.65, 0.3))]
    items = [("Kaffee Crème", "3.80"), ("Espresso", "3.20"), ("Cappuccino", "4.50"), ("Latte Macchiato", "4.80"), ("Heissi Schoggi", "4.20"), ("Tee  (Beutel)", "3.50")]
    for i, (a, b) in enumerate(items):
        y = 0.80 - i * 0.068
        el += [("text", a, 0.09, y, 0.034, chalk, "round", "l", 0.6), ("text", b, 0.91, y, 0.034, (0.95, 0.80, 0.35), "round", "r", 0.2)]
    el += [("text", "gross  + –.50      Sirup  + –.80", 0.5, 0.385, 0.022, (0.7, 0.72, 0.7), "regular", "c", 0.84), ("line", 0.08, 0.35, 0.92, 0.35, 0.003, (0.85, 0.65, 0.3))]
    for i, (a, b) in enumerate([("Gipfeli", "1.60"), ("Mutschli", "1.20"), ("Hot Dog", "4.90")]):
        y = 0.30 - i * 0.062
        el += [("text", a, 0.09, y, 0.032, chalk, "round", "l", 0.6), ("text", b, 0.91, y, 0.032, (0.95, 0.80, 0.35), "round", "r", 0.2)]
    el += [("rect", 0.10, 0.03, 0.80, 0.085, (0.72, 0.10, 0.08), 0.02), ("text", "Kafi + Gipfeli  4.50", 0.5, 0.073, 0.036, WH, "black", "c", 0.74)]
    return el


L("cf_menu", 640, 880, _menu(), 0.1)
L("cf_sizes", 360, 60, [("fill", (0.04, 0.04, 0.045))] + [("text", t, (i + 0.5) / 3, 0.5, 0.42, CR, "bold", "c", 0.28) for i, t in enumerate(["S  2 dl", "M  3 dl", "L  4 dl"])], 0.5)
for _i, (_n, _c, _a) in enumerate((("Vanille", (0.95, 0.88, 0.60), BROWN), ("Caramel", (0.80, 0.45, 0.12), CR), ("Haselnuss", (0.25, 0.38, 0.20), CR))):
    L("cf_syrup%d" % _i, 320, 150, [("fill", _c), ("rect", 0, 0, 1, 0.1, _a), ("rect", 0, 0.9, 1, 0.1, _a), ("text", "SIRUPO", 0.5, 0.66, 0.20, _a, "impact", "c", 0.36),
                                    ("text", _n, 0.5, 0.36, 0.17, _a, "script", "c", 0.36), ("text", "70 cl", 0.5, 0.17, 0.07, _a, "bold", "c", 0.3),
                                    ("barcode", 0.84, 0.25, 0.12, 0.5)], 0.6)
L("cf_milk", 280, 100, [("fill", WH), ("rect", 0, 0, 1, 0.12, (0.2, 0.45, 0.75)), ("icon", "cow", 0.14, 0.55, 0.22, (0.2, 0.45, 0.75), WH),
                        ("text", "MILCH · LAIT", 0.60, 0.56, 0.30, (0.12, 0.3, 0.6), "black", "c", 0.66)], 0.5)
L("cf_urn", 320, 110, [("fill", WH), ("rect", 0, 0, 1, 1, RED), ("rect", 0.012, 0.04, 0.976, 0.92, WH), ("icon", "drop", 0.10, 0.5, 0.26, RED),
                       ("text", "HEISSWASSER", 0.58, 0.64, 0.26, RED, "black", "c", 0.74), ("text", "Vorsicht heiss!  ·  Attention chaud!", 0.58, 0.26, 0.13, INK, "bold", "c", 0.74)])
L("cf_tag_g", 200, 90, [("fill", WH), ("rect", 0, 0, 1, 0.1, RED), ("text", "Guetzli", 0.5, 0.70, 0.26, INK, "script", "c", 0.9), ("text", "Stück  –.80", 0.5, 0.32, 0.24, RED, "black", "c", 0.9)])
L("cf_tag_t", 200, 90, [("fill", (0.96, 0.92, 0.75)), ("rect", 0, 0, 1, 0.1, (0.14, 0.32, 0.18)), ("text", "Teebeutel", 0.5, 0.70, 0.26, INK, "script", "c", 0.9),
                        ("text", "Tasse  3.50", 0.5, 0.32, 0.24, (0.14, 0.32, 0.18), "black", "c", 0.9)])
L("cf_tea", 420, 90, [("fill", (0.14, 0.32, 0.18)), ("icon", "leaf", 0.09, 0.5, 0.24, CR), ("text", "TEE-AUSWAHL", 0.48, 0.52, 0.42, CR, "serif", "c", 0.6),
                      ("circle", 0.88, 0.5, 0.40, YEL), ("text", "2.50", 0.88, 0.5, 0.26, INK, "black", "c", 0.16)])
L("cf_mw", 150, 320, [("fill", (0.03, 0.03, 0.035)), ("rect", 0.1, 0.80, 0.8, 0.14, (0.0, 0.05, 0.02)), ("text", "0:00", 0.5, 0.87, 0.085, (0.3, 1.0, 0.5), "mono", "c", 0.7),
                      ("text", "WELLENBLITZ 800", 0.5, 0.75, 0.022, (0.7, 0.7, 0.72), "cond", "c", 0.8),
                      ("text", "Leistung", 0.5, 0.665, 0.026, (0.8, 0.8, 0.8), "bold", "c", 0.8), ("text", "Zeit", 0.5, 0.395, 0.026, (0.8, 0.8, 0.8), "bold", "c", 0.8)]
  + [("text", t, 0.5 + 0.36 * math.sin(math.radians(a)), 0.54 + 0.09 * math.cos(math.radians(a)), 0.016, (0.75, 0.75, 0.75), "regular", "c", 0.3)
     for t, a in (("90", -120), ("360", -60), ("600", 0), ("800", 60), ("*", 120))]
  + [("text", t, 0.5 + 0.36 * math.sin(math.radians(a)), 0.27 + 0.09 * math.cos(math.radians(a)), 0.016, (0.75, 0.75, 0.75), "regular", "c", 0.3)
     for t, a in (("0", -140), ("2", -70), ("5", 0), ("10", 70), ("30", 140))]
  + [("text", "Tür öffnen", 0.5, 0.045, 0.024, (0.8, 0.8, 0.8), "bold", "c", 0.8)], 0.6)
L("cf_hotdog", 320, 120, [("fill", YEL), ("rect", 0, 0, 1, 0.1, RED), ("icon", "flame", 0.10, 0.55, 0.26, RED, YEL), ("text", "HOT DOG", 0.48, 0.58, 0.36, RED, "impact", "c", 0.5),
                          ("circle", 0.86, 0.55, 0.36, RED), ("text", "4.90", 0.86, 0.55, 0.22, WH, "black", "c", 0.2),
                          ("text", "Senf · Ketchup · Röstzwiebeln", 0.48, 0.22, 0.10, INK, "bold", "c", 0.6)])
L("cf_price", 320, 80, [("fill", CR), ("rect", 0.495, 0, 0.01, 1, INK), ("text", "Gipfeli", 0.25, 0.68, 0.24, INK, "script", "c", 0.42), ("text", "1.60", 0.25, 0.28, 0.28, RED, "black", "c", 0.3),
                        ("text", "Mutschli", 0.75, 0.68, 0.24, INK, "script", "c", 0.42), ("text", "1.20", 0.75, 0.28, 0.28, RED, "black", "c", 0.3)])
L("cf_waste", 340, 120, [("fill", (0.78, 0.79, 0.80)), ("text", "ABFALL  ·  DÉCHETS", 0.5, 0.64, 0.24, INK, "black", "c", 0.9),
                         ("text", "Becher bitte leeren  –  merci!", 0.5, 0.26, 0.13, INK, "bold", "c", 0.9)], 0.6)
L("cf_band", 460, 110, [("fill", BROWN), ("rect", 0, 0, 1, 0.07, (0.85, 0.65, 0.3)), ("icon", "cup", 0.10, 0.55, 0.24, CR, (0.85, 0.65, 0.3)),
                        ("text", "KAFI-EGGE", 0.56, 0.58, 0.40, CR, "serif", "c", 0.74), ("text", "frisch gemahlen, Tag und Nacht", 0.56, 0.22, 0.13, (0.85, 0.65, 0.3), "bold", "c", 0.74)])
L("cf_spray", 320, 160, [("fill", (0.15, 0.40, 0.75)), ("poly", [(0.26, 0), (0.74, 0), (0.74, 1), (0.26, 1)], YEL), ("icon", "bolt", 0.5, 0.76, 0.14, (0.15, 0.40, 0.75)),
                         ("text", "BLITZBLANK", 0.5, 0.46, 0.15, (0.10, 0.25, 0.55), "impact", "c", 0.44), ("text", "Allzweckreiniger", 0.5, 0.26, 0.08, INK, "bold", "c", 0.42),
                         ("text", "750 ml", 0.5, 0.10, 0.06, INK, "regular", "c", 0.3), ("barcode", 0.04, 0.3, 0.16, 0.4)], 0.6)
L("cf_drip", 420, 44, [("fill", (0.03, 0.03, 0.035)), ("text", "BARISTO   ·   Rigiblick Kafi-Egge   ·   BARISTO", 0.5, 0.5, 0.42, (0.6, 0.6, 0.62), "cond", "c", 0.94)], 0.3)
L("cf_chute", 180, 180, [("fill", WH), ("circle", 0.5, 0.5, 0.48, (0.14, 0.32, 0.18)), ("circle", 0.5, 0.5, 0.42, WH), ("text", "Becher", 0.5, 0.70, 0.12, INK, "black", "c", 0.6),
                         ("text", "& Deckel", 0.5, 0.52, 0.12, INK, "black", "c", 0.6), ("icon", "arrow", 0.5, 0.28, 0.12, (0.14, 0.32, 0.18))], 0.5)
for _i, (_n, _c, _a, _s) in enumerate((("Crema", (0.62, 0.42, 0.22), CR, 2), ("Espresso", (0.10, 0.07, 0.05), (0.85, 0.65, 0.3), 4))):
    L("cf_beans%d" % _i, 220, 400, [("fill", _c), ("rect", 0, 0.88, 1, 0.12, _a), ("text", "BERGRÖSTI", 0.5, 0.94, 0.06, _c, "black", "c", 0.9),
                                    ("icon", "mountain", 0.5, 0.74, 0.12, _a, _c), ("text", "Rigi", 0.5, 0.58, 0.09, _a, "script", "c", 0.8),
                                    ("text", _n, 0.5, 0.47, 0.075, _a, "serif", "c", 0.86), ("icon", "bean", 0.5, 0.33, 0.08, _a, _c),
                                    ("text", "Röststärke %d / 5" % _s, 0.5, 0.21, 0.032, _a, "bold", "c", 0.9),
                                    ("text", "ganze Bohnen · 1 kg", 0.5, 0.12, 0.034, _a, "bold", "c", 0.9),
                                    ("text", "Geröstet in Küssnacht", 0.5, 0.06, 0.026, _a, "regular", "c", 0.9)], 0.4)
L("cf_crate", 400, 60, [("fill", (0.55, 0.38, 0.22)), ("text", "FRISCH GERÖSTET  ·  1 kg  19.80", 0.5, 0.5, 0.46, (0.18, 0.10, 0.05), "cond", "c", 0.94)], 0.3)


# ================================================================================================ cups

CUPS = {"S": (0.080, 0.024, 0.036), "M": (0.095, 0.027, 0.040), "L": (0.115, 0.029, 0.0435)}     # height, bottom radius, rim radius


def cup(at, size="M", lid=False, sleeve=True, part="main", seg=20, coffee=False, rz=0):
    h, r0, r1 = CUPS[size]
    m, pt = LP.flat(CUPW, 0.45, A)
    prof = [(0, 0.005), (r0 - 0.003, 0.005), (r0 - 0.002, 0), (r0, 0), (r1, h - 0.003), (r1 + 0.0025, h - 0.0015), (r1 + 0.002, h), (r1 - 0.001, h),
            (r1 - 0.0012, h - 0.004), (r0 - 0.0015, 0.009), (0, 0.009)]
    T.lathe(prof, at, m, seg=seg, flat=pt, part=part, name="cup", rot=(0, 0, rz))
    if sleeve:
        z0, z1 = h * 0.26, h * 0.72
        ra, rb, t = r0 + (r1 - r0) * z0 / h, r0 + (r1 - r0) * z1 / h, 0.0013
        ms, rs = LP.use("cf_sleeve")
        T.lathe([(ra + t, z0), (rb + t, z1), (rb, z1), (ra, z0), (ra + t, z0)], at, ms, seg=seg, uvrect=rs, vz=(z0, z1), part=part, name="sleeve", rot=(0, 0, rz))
    if coffee:
        T.cyl(r1 - 0.006, 0.002, (at[0], at[1], at[2] + h * 0.84), M.gloss("CoffeeLiquid", (0.07, 0.035, 0.015)), seg=seg, bevel=0, part=part)
    if lid:
        mb, pb = LP.flat((0.05, 0.05, 0.055), 0.45, A)
        T.lathe([(0, h + 0.007), (r1 * 0.6, h + 0.007), (r1 * 0.68, h + 0.012), (r1 - 0.005, h + 0.012), (r1 - 0.002, h + 0.004), (r1 + 0.004, h + 0.003),
                 (r1 + 0.004, h - 0.006), (r1 + 0.003, h - 0.006), (r1 + 0.003, h + 0.001), (0, h + 0.001)], at, mb, seg=seg, flat=pb, part=part, name="lid", rot=(0, 0, rz))
        a = math.radians(rz)
        T.box((0.012, 0.005, 0.002), (at[0] + math.sin(a) * (r1 - 0.011), at[1] - math.cos(a) * (r1 - 0.011), at[2] + h + 0.0122), M("ScreenOff"), bevel=0.001, rot=(0, 0, rz), part=part)


def cup_stack(at, size, n, pitch=0.008, part="main", seg=18):
    h, r0, r1 = CUPS[size]
    m, pt = LP.flat(CUPW, 0.45, A)
    prof = [(0, 0), (r0, 0), (r1, h - 0.003)]
    for k in range(n):
        z = h + k * pitch
        prof += [(r1 + 0.0025, z - 0.003), (r1 + 0.0025, z), (r1 - 0.0005, z + 0.0008)]
    top = h + (n - 1) * pitch
    prof += [(r1 - 0.001, top), (r0 - 0.001, top - h + 0.01), (0, top - h + 0.01)]
    T.lathe(prof, at, m, seg=seg, flat=pt, part=part, name="cup_stack")
    return top


@asset("paper_cup_medium", "coffee", "Paper coffee cup 3 dl with printed sleeve", dims=(0.088, 0.088, 0.095), tol=0.1, collider="box", budget=1500,
       interact="take a cup, put it under the machine", notes="variants: paper_cup_small, paper_cup_large")
def paper_cup_medium():
    cup((0, 0, 0), "M")


@asset("paper_cup_small", "coffee", "Paper coffee cup 2 dl with printed sleeve (size variant)", dims=(0.08, 0.08, 0.08), tol=0.1, collider="box", budget=1500,
       notes="variant of paper_cup_medium")
def paper_cup_small():
    cup((0, 0, 0), "S")


@asset("paper_cup_large", "coffee", "Paper coffee cup 4 dl with printed sleeve (size variant)", dims=(0.095, 0.095, 0.115), tol=0.1, collider="box", budget=1500,
       notes="variant of paper_cup_medium")
def paper_cup_large():
    cup((0, 0, 0), "L")


@asset("paper_cup_togo", "coffee", "Paper cup to go with sip lid, filled", dims=(0.095, 0.095, 0.128), tol=0.1, collider="box", budget=2500,
       interact="finished coffee: hand to the customer", notes="lid is part lid (lifts 0.05 m)")
def paper_cup_togo():
    cup((0, 0, 0), "L", coffee=True)
    h, r0, r1 = CUPS["L"]
    T.part("lid", (0, 0, h), slide=(0, 0, 0.05))
    mb, pb = LP.flat((0.05, 0.05, 0.055), 0.45, A)
    T.lathe([(0, h + 0.007), (r1 * 0.6, h + 0.007), (r1 * 0.68, h + 0.012), (r1 - 0.005, h + 0.012), (r1 - 0.002, h + 0.004), (r1 + 0.004, h + 0.003),
             (r1 + 0.004, h - 0.006), (r1 + 0.003, h - 0.006), (r1 + 0.003, h + 0.001), (0, h + 0.001)], (0, 0, 0), mb, seg=24, flat=pb, part="lid", name="lid")
    T.box((0.012, 0.005, 0.002), (0, -(r1 - 0.011), h + 0.0122), M("ScreenOff"), bevel=0.001, part="lid")
    T.box((0.004, 0.004, 0.0015), (0, r1 - 0.014, h + 0.0122), M("ScreenOff"), bevel=0, part="lid")


@asset("cup_dispenser", "coffee", "Cup dispenser: three clear tubes with stacks of small, medium and large cups", dims=(0.37, 0.15, 0.46), tol=0.1, collider="box", budget=11000,
       interact="take a cup from the top of a stack (S / M / L)", notes="stands at the back of the coffee counter")
def cup_dispenser():
    black = M("PlasticBlack")
    T.box((0.37, 0.145, 0.03), (0, 0, 0.015), black, bevel=0.006, seg=2)
    T.box((0.35, 0.008, 0.40), (0, 0.064, 0.23), black, bevel=0.003)
    m, r = LP.use("cf_sizes")
    for i, (sz, n) in enumerate((("S", 36), ("M", 24), ("L", 29))):
        x = -0.118 + i * 0.118
        T.lathe([(0.049, 0.03), (0.052, 0.03), (0.052, 0.43), (0.049, 0.43), (0.049, 0.03)], (x, -0.003, 0), M("ClearPlastic"), seg=24, name="tube")
        T.torus(0.0525, 0.003, (x, -0.003, 0.43), black, seg=24, rseg=6)
        T.torus(0.0525, 0.004, (x, -0.003, 0.034), black, seg=24, rseg=6)
        T.box((0.02, 0.02, 0.02), (x, 0.055, 0.40), black, bevel=0.003)
        cup_stack((x, -0.003, 0.03), sz, n, seg=12)
        T.quad(0.10, 0.02, (x, -0.0732, 0.015), m, LP.sub(r, i / 3, 0, (i + 1) / 3, 1))
    for x in (-0.15, 0.15):
        for y in (-0.05, 0.05):
            T.cyl(0.012, 0.004, (x, y, 0.002), M("Rubber"), seg=8, bevel=0.001)


def lid_stack(at, r, n, color, pitch=0.0045, seg=18):
    m, pt = LP.flat(color, 0.45, A)
    prof = [(0, 0), (r + 0.004, 0)]
    for k in range(n):
        z = k * pitch
        prof += [(r + 0.004, z + 0.003), (r + 0.0025, z + 0.0038)]
    top = (n - 1) * pitch
    prof += [(r + 0.004, top + 0.009), (r - 0.002, top + 0.011), (r - 0.005, top + 0.019), (r * 0.68, top + 0.019), (r * 0.6, top + 0.014), (0, top + 0.014)]
    T.lathe(prof, at, m, seg=seg, flat=pt, name="lids")
    return top


@asset("lid_dispenser", "coffee", "Lid organiser with three stacks of cup lids and a straw bin", dims=(0.36, 0.13, 0.158), tol=0.15, collider="box", budget=6000,
       interact="take a lid for the cup")
def lid_dispenser():
    black = M("PlasticBlack")
    T.box((0.36, 0.125, 0.02), (0, 0, 0.01), black, bevel=0.005, seg=2)
    T.box((0.36, 0.006, 0.07), (0, 0.06, 0.055), black, bevel=0.002)
    for i, (r, n, c) in enumerate(((0.036, 14, (0.05, 0.05, 0.055)), (0.040, 19, CUPW), (0.0435, 9, (0.05, 0.05, 0.055)))):
        x = -0.125 + i * 0.105
        lid_stack((x, -0.004, 0.02), r, n, c)
        for a in (40, 140, 215, 325):
            ar = math.radians(a)
            T.cyl(0.0022, 0.10, (x + (r + 0.0075) * math.cos(ar), -0.004 + (r + 0.0075) * math.sin(ar), 0.07), M("Chrome"), seg=6, bevel=0.0005, bseg=1)
    # stirrer bin on the right
    T.lathe([(0, 0.02), (0.022, 0.02), (0.024, 0.022), (0.026, 0.10), (0.024, 0.10), (0.022, 0.026), (0, 0.026)], (0.15, 0, 0), black, seg=16)
    rng = np.random.default_rng(3)
    for i in range(12):
        a = rng.uniform(0, 6.28)
        rot = (rng.uniform(-6, 6), rng.uniform(-6, 6), math.degrees(a))
        T.box((0.006, 0.0014, 0.13), offset((0.15 + 0.012 * math.cos(a), 0.012 * math.sin(a), 0.028), rot, (0, 0, 0.065)), M("WoodPine"), bevel=0.0004, seg=1, rot=rot)


@asset("condiment_caddy", "coffee", "Condiment caddy: sugar sticks, creamer pots, stirrers and napkins", dims=(0.30, 0.20, 0.16), tol=0.15, collider="box", budget=7000,
       interact="customers help themselves; refill target")
def condiment_caddy():
    black = M("PlasticBlack")
    T.box((0.30, 0.20, 0.01), (0, 0, 0.005), black, bevel=0.003)
    T.frame((0.30, 0.20), 0.005, 0.065, (0, 0, 0.0425), black, bevel=0.0015, rot=(90, 0, 0))
    T.box((0.29, 0.004, 0.06), (0, 0.0, 0.04), black, bevel=0.001)
    for x in (-0.05, 0.05):
        T.box((0.004, 0.10, 0.06), (x, -0.05, 0.04), black, bevel=0.001)
    rng = np.random.default_rng(5)
    brown = M.paint("CoffeeSachetBrown", (0.55, 0.38, 0.22), rough=0.8)
    for i in range(7):                                                                        # sugar sticks
        for j in range(5):
            rot = (rng.uniform(-10, -2), rng.uniform(-5, 5), rng.uniform(-8, 8))
            T.box((0.011, 0.006, 0.085), offset((-0.137 + i * 0.0125, -0.085 + j * 0.016, 0.011), rot, (0, 0, 0.0425)), brown if (i > 4) else M("Paper"),
                  bevel=0.002, seg=1, rot=rot)
    foil = M("Aluminium")
    for i in range(3):                                                                        # creamer pots
        for j in range(3):
            for k in range(2 if (i + j) % 2 else 1):
                at = (-0.03 + i * 0.03 + rng.uniform(-0.002, 0.002), -0.08 + j * 0.03, 0.011 + k * 0.021)
                T.lathe([(0, 0), (0.009, 0), (0.0125, 0.018), (0.014, 0.019), (0, 0.0195)], at, M("PlasticWhite"), seg=10)
                T.cyl(0.0142, 0.0006, (at[0], at[1], at[2] + 0.0198), foil, seg=10, bevel=0)
    T.lathe([(0, 0.01), (0.03, 0.01), (0.034, 0.012), (0.036, 0.085), (0.034, 0.085), (0.032, 0.016), (0, 0.016)], (0.10, -0.05, 0), M("SteelBrushed"), seg=18)
    for i in range(16):                                                                       # stirrers
        a = rng.uniform(0, 6.28)
        rot = (rng.uniform(-9, 9), rng.uniform(-9, 9), math.degrees(a))
        T.box((0.006, 0.0014, 0.14), offset((0.10 + 0.018 * math.cos(a), -0.05 + 0.018 * math.sin(a), 0.017), rot, (0, 0, 0.07)), M("WoodPine"), bevel=0.0004, seg=1, rot=rot)
    for k in range(9):                                                                        # napkins
        T.box((0.165, 0.085, 0.006), (-0.055 + rng.uniform(-0.002, 0.002), 0.05, 0.014 + k * 0.0062), M("FabricWhite"), bevel=0.002, seg=1, rot=(0, 0, rng.uniform(-1.5, 1.5)))
    for k in range(7):
        T.box((0.085, 0.085, 0.006), (0.09 + rng.uniform(-0.002, 0.002), 0.05, 0.014 + k * 0.0062), M("PaperBrown"), bevel=0.002, seg=1, rot=(0, 0, rng.uniform(-2, 2)))


@asset("napkin_dispenser", "coffee", "Table-top napkin dispenser, steel, with a napkin pulled half out", dims=(0.135, 0.145, 0.185), tol=0.12, collider="box", budget=3000,
       interact="take a napkin")
def napkin_dispenser():
    steel = M("SteelBrushed")
    T.rbox((0.13, 0.10, 0.17), (0, 0, 0.09), steel, radius=0.02, bevel=0.002)
    for x in (-0.045, 0.045):
        for y in (-0.035, 0.035):
            T.cyl(0.008, 0.006, (x, y, 0.003), M("Rubber"), seg=8, bevel=0.001)
    for sy in (-1, 1):
        T.frame((0.112, 0.145), 0.016, 0.006, (0, sy * 0.052, 0.09), M("PlasticBlack"), bevel=0.002)
        T.box((0.082, 0.003, 0.115), (0, sy * 0.0505, 0.09), M("FabricWhite"), bevel=0.0005)
        T.box((0.082, 0.004, 0.003), (0, sy * 0.0525, 0.09), M("PlasticBlack"), bevel=0)

    def fold(u, v):
        return (0, -0.014 * (1 - v) * 0.5 - 0.004 * math.sin(u * 2.2), 0.004 * math.sin(u * 3 + v))
    T.sheet(0.075, 0.07, fold, (0.002, -0.07, 0.085), M("FabricWhite"), res=(8, 6), thickness=0.0015, rot=(72, 0, 4))
    T.box((0.05, 0.03, 0.004), (0, 0, 0.176), M("PlasticBlack"), bevel=0.0015)


# ================================================================================================ milk, syrup, jars, tea

@asset("milk_thermos", "coffee", "Insulated milk jug with push lid and label", dims=(0.175, 0.125, 0.26), tol=0.12, collider="box", budget=3000, interact="pour milk")
def milk_thermos():
    steel, black = M("SteelBrushed"), M("PlasticBlack")
    T.lathe([(0, 0.008), (0.05, 0.008), (0.058, 0.012), (0.06, 0.02), (0.06, 0.165), (0.052, 0.195), (0.04, 0.208), (0, 0.208)], (0, 0, 0), steel, seg=28)
    T.cyl(0.058, 0.014, (0, 0, 0.007), black, seg=24, bevel=0.004)
    T.cyl(0.041, 0.04, (0, 0, 0.226), black, seg=20, bevel=0.006)
    T.box((0.03, 0.045, 0.012), (0.004, 0, 0.25), M("PlasticGrey"), bevel=0.004, rot=(0, 6, 0))               # push lever
    T.extrude([(-0.068, 0.212), (-0.038, 0.206), (-0.038, 0.236), (-0.064, 0.228)], 0.03, (0, 0, 0), black, bevel=0.003)      # spout
    T.tube([(0.04, 0, 0.222), (0.085, 0, 0.215), (0.098, 0, 0.17), (0.09, 0, 0.09), (0.058, 0, 0.06)], 0.009, (0, 0, 0), black, seg=8,
           radii=None)
    R = 0.0608
    strip("cf_milk", [(R * math.sin(math.radians(a)), -R * math.cos(math.radians(a)), 0.10) for a in range(-55, 56, 11)], 0.042, wdir=(0, 0, 1), path="u")


@asset("milk_fridge_mini", "coffee", "Counter-top milk cooler for the coffee machine, glass door, two milk cartons", dims=(0.25, 0.40, 0.43), tol=0.1, collider="box",
       budget=7000, maxmats=14, interact="door opens (part door, hinge on the right, 100 deg); swap the empty milk carton",
       notes="stands right next to the coffee machine; the milk hose leaves on the left side")
def milk_fridge_mini():
    body, liner = M("PaintAnthracite"), M("PlasticWhite")
    for sx in (-1, 1):
        T.box((0.02, 0.36, 0.42), (sx * 0.11, 0.01, 0.215), body, bevel=0.004)
        T.box((0.003, 0.33, 0.30), (sx * 0.0985, 0.0, 0.21), liner, bevel=0.0005)
    T.box((0.20, 0.36, 0.045), (0, 0.01, 0.4025), body, bevel=0.004)
    T.box((0.20, 0.36, 0.05), (0, 0.01, 0.03), body, bevel=0.004)
    T.box((0.20, 0.03, 0.33), (0, 0.175, 0.215), body, bevel=0.003)
    T.box((0.196, 0.003, 0.30), (0, 0.158, 0.21), liner, bevel=0.0005)
    T.box((0.196, 0.33, 0.004), (0, 0.0, 0.057), liner, bevel=0.0005)
    for x in (-0.09, 0.09):
        for y in (-0.14, 0.16):
            T.cyl(0.012, 0.006, (x, y, 0.003), M("Rubber"), seg=8, bevel=0.001)
    T.box((0.24, 0.012, 0.05), (0, -0.176, 0.40), M("PlasticGlossBlack"), bevel=0.003)
    screen_quad("temp_display", 0.05, 0.022, (0.06, -0.1825, 0.40))
    T.cyl(0.005, 0.003, (-0.08, -0.1825, 0.40), M("LedGreen"), seg=8, axis='y', bevel=0.0005)
    T.grille(0.16, 0.10, 8, (0, 0.191, 0.25), M("PlasticBlack"), depth=0.004, rot=(0, 0, 180))
    T.box((0.014, 0.012, 0.30), (0, -0.15, 0.21), M("LightCool"), bevel=0.002, rot=(0, 0, 0))
    T.move(T.since(T.mark() - 1), by=(0.088, 0, 0))
    PL.put("milk_carton", (-0.045, 0.01, 0.059), (0, 0, 6))
    PL.put("milk_carton", (0.045, 0.02, 0.059), (0, 0, -4))
    T.tube([(-0.045, -0.01, 0.285), (-0.045, -0.02, 0.33), (-0.07, -0.02, 0.36), (-0.118, -0.02, 0.365), (-0.135, -0.02, 0.39), (-0.137, -0.02, 0.425)], 0.004, (0, 0, 0),
           M("PlasticLight"), seg=6)
    T.part("door", (0.118, -0.17, 0.0), (0, 0, 1), angle=100)
    T.frame((0.24, 0.31), 0.03, 0.022, (0, -0.181, 0.215), M("SteelDark"), bevel=0.004, part="door")
    T.box((0.19, 0.008, 0.26), (0, -0.181, 0.215), M("GlassFridge"), bevel=0, part="door", name="glass")
    T.frame((0.225, 0.295), 0.012, 0.006, (0, -0.1675, 0.215), M("Rubber"), bevel=0.001, part="door")
    T.cyl(0.006, 0.14, (-0.10, -0.205, 0.215), M("Chrome"), seg=10, bevel=0.002, part="door")
    for dz in (-0.05, 0.05):
        T.cyl(0.004, 0.02, (-0.10, -0.196, 0.215 + dz), M("Chrome"), seg=6, axis='y', bevel=0.0005, part="door")


@asset("syrup_bottles", "coffee", "Three syrup bottles with pumps in a steel rack", dims=(0.30, 0.12, 0.345), tol=0.12, collider="box", budget=7000, maxmats=14,
       interact="pump a shot of syrup (parts pump0..2 slide 15 mm)")
def syrup_bottles():
    steel = M("SteelBrushed")
    T.box((0.30, 0.11, 0.008), (0, 0, 0.004), steel, bevel=0.002)
    T.tube([(-0.146, -0.052, 0.07), (0.146, -0.052, 0.07), (0.146, 0.052, 0.07), (-0.146, 0.052, 0.07)], 0.003, (0, 0, 0), M("Chrome"), seg=6, closed=True, smooth=0)
    for x in (-0.146, 0.146):
        for y in (-0.052, 0.052):
            T.cyl(0.003, 0.066, (x, y, 0.039), M("Chrome"), seg=6, bevel=0)
    cols = [(0.80, 0.62, 0.25), (0.45, 0.20, 0.05), (0.35, 0.22, 0.10)]
    for i in range(3):
        x = -0.097 + i * 0.097
        liq = M.clear("CoffeeSyrup%d" % i, cols[i], alpha=0.82)
        T.lathe([(0, 0.008), (0.03, 0.008), (0.037, 0.012), (0.038, 0.02), (0.038, 0.16), (0.03, 0.20), (0.016, 0.225), (0.015, 0.25), (0, 0.25)], (x, 0, 0), liq, seg=20)
        R = 0.0387
        strip("cf_syrup%d" % i, [(x + R * math.sin(math.radians(a)), -R * math.cos(math.radians(a)), 0.105) for a in range(-110, 111, 20)], 0.085, wdir=(0, 0, 1), path="u")
        T.cyl(0.019, 0.022, (x, 0, 0.258), M("PlasticBlack"), seg=14, bevel=0.003)
        p = "pump%d" % i
        T.part(p, (x, 0, 0.27), slide=(0, 0, -0.015))
        T.cyl(0.005, 0.04, (x, 0, 0.288), M("PlasticWhite"), seg=8, bevel=0.0005, part=p)
        T.box((0.02, 0.06, 0.014), (x, -0.016, 0.312), M("PlasticBlack"), bevel=0.005, seg=2, part=p)
        T.cyl(0.0045, 0.012, (x, -0.042, 0.302), M("PlasticBlack"), seg=8, bevel=0.0005, part=p)
        T.cyl(0.002, 0.22, (x, 0, 0.14), M("PlasticWhite"), seg=5, bevel=0)


@asset("jar_biscuits", "coffee", "Glass jar with butter biscuits, steel lid and price tag", dims=(0.165, 0.165, 0.245), tol=0.1, collider="box", budget=6000,
       interact="lid lifts (part lid, 0.12 m); sell a biscuit")
def jar_biscuits():
    R = 0.08
    bis = M.plastic("CoffeeBiscuit", (0.62, 0.40, 0.16), rough=0.7, nstr=2.0)
    choc = M.plastic("CoffeeBiscuitChoc", (0.14, 0.07, 0.04), rough=0.6)
    rng = np.random.default_rng(11)
    for i in range(30):
        a, rr = rng.uniform(0, 6.28), 0.05 * math.sqrt(rng.uniform(0, 1))
        z = 0.016 + (i // 5) * 0.017 + rng.uniform(0, 0.004)
        T.cyl(0.024, 0.008, (rr * math.cos(a), rr * math.sin(a), z), choc if i % 5 == 0 else bis, seg=12, bevel=0.003, bseg=1,
              rot=(rng.uniform(-28, 28), rng.uniform(-28, 28), 0))
    T.lathe([(0, 0), (R - 0.006, 0), (R, 0.006), (R, 0.17), (R - 0.008, 0.19), (R - 0.008, 0.20), (R - 0.006, 0.203), (R - 0.011, 0.203), (R - 0.011, 0.19),
             (R - 0.003, 0.17), (R - 0.003, 0.009), (0, 0.009)], (0, 0, 0), M("GlassClear"), seg=32, name="glass")
    T.part("lid", (0, 0, 0.203), slide=(0, 0, 0.12))
    T.lathe([(0, 0.196), (R - 0.013, 0.196), (R - 0.013, 0.203), (R - 0.004, 0.203), (R - 0.003, 0.207), (R - 0.02, 0.216), (0.016, 0.22), (0.012, 0.228), (0.02, 0.24),
             (0.012, 0.245), (0, 0.245)], (0, 0, 0), M("SteelBrushed"), seg=28, part="lid")
    Rl = R + 0.0008
    strip("cf_tag_g", [(Rl * math.sin(math.radians(a)), -Rl * math.cos(math.radians(a)), 0.10) for a in range(-33, 34, 11)], 0.042, wdir=(0, 0, 1), path="u")


@asset("jar_teabags", "coffee", "Square clip-top glass jar with tea bags", dims=(0.125, 0.14, 0.20), tol=0.12, collider="box", budget=4500,
       interact="lid flips back (part lid, hinge at the rear, 100 deg); take a tea bag")
def jar_teabags():
    g = M("GlassClear")
    T.box((0.115, 0.115, 0.008), (0, 0, 0.004), g, bevel=0.003)
    for sx in (-1, 1):
        T.box((0.005, 0.115, 0.15), (sx * 0.055, 0, 0.081), g, bevel=0.002)
        T.box((0.105, 0.005, 0.15), (0, sx * 0.055, 0.081), g, bevel=0.002)
    T.frame((0.119, 0.119), 0.008, 0.008, (0, 0, 0.158), g, bevel=0.002, rot=(90, 0, 0))
    rng = np.random.default_rng(4)
    tags = [M("PlasticGreen"), M("PlasticRed"), M("PlasticYellow"), M("PlasticOrange")]
    for i in range(14):
        rot = (rng.uniform(-14, 14), rng.uniform(-10, 10), rng.uniform(-12, 12))
        at = (-0.03 + (i % 3) * 0.03 + rng.uniform(-0.004, 0.004), -0.04 + (i // 3) * 0.02, 0.009 + (0.062 if i > 11 else 0))
        T.box((0.05, 0.007, 0.058), offset(at, rot, (0, 0, 0.03)), M("Paper"), bevel=0.002, seg=1, rot=rot)
        T.box((0.022, 0.0008, 0.022), offset(at, rot, (0, -0.0042, 0.034)), tags[i % 4], bevel=0, rot=rot)
    T.tube([(-0.02, 0.063, 0.14), (-0.03, 0.07, 0.10), (0.03, 0.07, 0.10), (0.02, 0.063, 0.14)], 0.0015, (0, 0, 0), M("Chrome"), seg=5, smooth=0)
    T.part("lid", (0, 0.062, 0.164), (1, 0, 0), angle=100)
    T.box((0.122, 0.122, 0.012), (0, 0, 0.169), g, bevel=0.004, part="lid")
    T.box((0.10, 0.10, 0.008), (0, 0, 0.159), M("RubberGrey"), bevel=0.002, part="lid")
    T.tube([(-0.035, 0.062, 0.168), (-0.035, -0.066, 0.176), (0.035, -0.066, 0.176), (0.035, 0.062, 0.168)], 0.0016, (0, 0, 0), M("Chrome"), seg=5, smooth=0, part="lid")
    T.tube([(-0.012, -0.066, 0.176), (-0.012, -0.072, 0.15), (0.012, -0.072, 0.15), (0.012, -0.066, 0.176)], 0.0016, (0, 0, 0), M("Chrome"), seg=5, smooth=0, part="lid")
    m, r = LP.use("cf_tag_t")
    T.quad(0.066, 0.03, (0, -0.0582, 0.05), m, r)


@asset("tea_box_display", "coffee", "Wooden tea display with boxes of herbal tea", dims=(0.44, 0.21, 0.31), tol=0.1, collider="box", budget=5000, maxmats=14,
       interact="take a tea box / tea bag", notes="stands on the coffee counter")
def tea_box_display():
    wood = M("WoodOak")
    T.box((0.44, 0.20, 0.014), (0, 0, 0.007), wood, bevel=0.003)
    T.box((0.44, 0.012, 0.30), (0, 0.094, 0.15), wood, bevel=0.003)
    for sx in (-1, 1):
        side_profile([(-0.10, 0.0), (0.10, 0.0), (0.10, 0.30), (0.06, 0.30), (-0.10, 0.06)], 0.012, sx * 0.214, wood, bevel=0.002)
    T.box((0.416, 0.09, 0.012), (0, 0.045, 0.125), wood, bevel=0.002)
    for y, z in ((-0.097, 0.03), (0.002, 0.143)):
        T.box((0.416, 0.006, 0.03), (0, y, z), wood, bevel=0.002)
    m, r = LP.use("cf_tea")
    T.quad(0.40, 0.0857, (0, 0.0875, 0.25), m, r)
    PL.row(["tea_box"], -0.205, 0.205, -0.092, 0.014, depth=0.075, seg=8, max_deep=1, seed=2, fill=1.0)
    PL.row(["tea_box"], -0.205, 0.205, 0.006, 0.131, depth=0.075, seg=8, max_deep=1, seed=3, fill=1.0)
    PL.put("tea_box", (-0.07, -0.02, 0.089), (0, 0, 14))


@asset("hot_water_urn", "coffee", "Hot-water urn 10 l with tap, sight gauge and warning label", dims=(0.36, 0.375, 0.48), tol=0.12, collider="box", budget=6000, maxmats=14,
       interact="tap lever (part tap, 55 deg) dispenses hot water for tea")
def hot_water_urn():
    steel, black = M("SteelBrushed"), M("PlasticBlack")
    T.cyl(0.133, 0.07, (0, 0, 0.045), black, seg=32, bevel=0.006)
    for a in (45, 135, 225, 315):
        T.cyl(0.016, 0.012, (0.10 * math.cos(math.radians(a)), 0.10 * math.sin(math.radians(a)), 0.006), M("Rubber"), seg=10, bevel=0.002)
    T.lathe([(0, 0.078), (0.13, 0.078), (0.13, 0.39), (0.134, 0.394), (0.134, 0.40), (0, 0.40)], (0, 0, 0), steel, seg=36)
    T.lathe([(0, 0.40), (0.136, 0.40), (0.137, 0.408), (0.12, 0.425), (0.03, 0.44), (0, 0.44)], (0, 0, 0), steel, seg=36)
    T.cyl(0.022, 0.012, (0, 0, 0.445), black, seg=14, bevel=0.002)
    T.cyl(0.03, 0.025, (0, 0, 0.463), black, seg=16, bevel=0.008)
    for sx in (-1, 1):
        T.tube([(sx * 0.128, -0.035, 0.33), (sx * 0.17, -0.035, 0.33), (sx * 0.17, 0.035, 0.33), (sx * 0.128, 0.035, 0.33)], 0.008, (0, 0, 0), black, seg=8, smooth=0)
    # tap
    T.cyl(0.012, 0.05, (0, -0.15, 0.13), M("Chrome"), seg=12, axis='y', bevel=0.002)
    T.cyl(0.016, 0.03, (0, -0.172, 0.13), M("Chrome"), seg=12, bevel=0.003)
    T.cyl(0.008, 0.03, (0, -0.172, 0.103), M("Chrome"), seg=10, bevel=0.001)
    T.part("tap", (0, -0.172, 0.146), (1, 0, 0), angle=-55)
    T.box((0.02, 0.012, 0.05), (0, -0.172, 0.168), black, bevel=0.004, part="tap")
    T.box((0.026, 0.045, 0.012), (0, -0.19, 0.19), black, bevel=0.005, part="tap")
    # sight gauge
    T.cyl(0.006, 0.20, (0.06, -0.122, 0.25), M("ClearPlastic"), seg=8, bevel=0)
    T.cyl(0.0035, 0.12, (0.06, -0.122, 0.21), M("Water"), seg=6, bevel=0)
    for z in (0.145, 0.355):
        T.box((0.018, 0.02, 0.014), (0.06, -0.118, z), M("Chrome"), bevel=0.003)
    R = 0.1308
    strip("cf_urn", [(R * math.sin(math.radians(a)), -R * math.cos(math.radians(a)), 0.30) for a in range(-66, -5, 10)], 0.062, wdir=(0, 0, 1), path="u")
    T.box((0.03, 0.006, 0.018), (-0.05, -0.131, 0.045), M("PlasticRed"), bevel=0.002, rot=(0, 0, -20))
    T.cyl(0.005, 0.004, (0.0, -0.133, 0.045), M("LedRed"), seg=8, axis='y', bevel=0.001)
    T.cyl(0.005, 0.004, (0.03, -0.13, 0.045), M("LedGreen"), seg=8, axis='y', bevel=0.001, rot=(0, 0, 13))
    T.tube([(0, 0.13, 0.04), (0.01, 0.155, 0.01), (0.05, 0.16, 0.004)], 0.004, (0, 0, 0), M("Rubber"), seg=6)


# ================================================================================================ hot food

@asset("coffee_microwave", "coffee", "Microwave oven with glass turntable", dims=(0.48, 0.40, 0.285), tol=0.1, collider="box", budget=6000, maxmats=14,
       interact="door opens (part door, hinge on the left, 100 deg); heats a snack", notes="for customers' sandwiches; stands on the coffee counter")
def microwave_oven():
    steel, black, liner = M("SteelBrushed"), M("PlasticBlack"), M("EnamelWhite")
    T.box((0.48, 0.34, 0.012), (0, 0, 0.279), steel, bevel=0.003)
    T.box((0.48, 0.34, 0.022), (0, 0, 0.023), steel, bevel=0.003)
    T.box((0.012, 0.34, 0.25), (-0.234, 0, 0.15), steel, bevel=0.003)
    T.box((0.116, 0.34, 0.25), (0.182, 0, 0.15), steel, bevel=0.003)
    T.box((0.46, 0.012, 0.25), (0, 0.164, 0.15), steel, bevel=0.002)
    T.box((0.35, 0.32, 0.003), (-0.053, -0.005, 0.0355), liner, bevel=0.0005)
    T.box((0.35, 0.003, 0.235), (-0.053, 0.156, 0.153), liner, bevel=0.0005)
    T.box((0.003, 0.32, 0.235), (-0.2265, -0.005, 0.153), liner, bevel=0.0005)
    T.box((0.003, 0.32, 0.235), (0.1225, -0.005, 0.153), liner, bevel=0.0005)
    T.box((0.35, 0.32, 0.003), (-0.053, -0.005, 0.2715), liner, bevel=0.0005)
    T.box((0.05, 0.002, 0.06), (0.12, 0.02, 0.19), M("LightWarm"), bevel=0, rot=(0, 0, 90))
    T.cyl(0.012, 0.01, (-0.053, 0, 0.042), M("PlasticLight"), seg=8, bevel=0.002)
    T.torus(0.085, 0.003, (-0.053, 0, 0.041), M("PlasticLight"), seg=20, rseg=5)
    T.lathe([(0, 0.047), (0.125, 0.047), (0.132, 0.05), (0.132, 0.053), (0.124, 0.052), (0, 0.052)], (-0.053, 0, 0), M("GlassClear"), seg=28, name="turntable")
    for x in (-0.20, 0.20):
        for y in (-0.13, 0.13):
            T.cyl(0.014, 0.012, (x, y, 0.006), black, seg=10, bevel=0.002)
    T.grille(0.20, 0.10, 9, (0.241, 0.03, 0.16), black, depth=0.003, rot=(0, 0, 90))
    T.tube([(0.18, 0.17, 0.05), (0.19, 0.19, 0.02), (0.22, 0.195, 0.004)], 0.004, (0, 0, 0), M("Rubber"), seg=6)
    # control panel
    T.box((0.118, 0.012, 0.262), (0.181, -0.176, 0.148), black, bevel=0.003)
    m, r = LP.use("cf_mw")
    T.quad(0.108, 0.2304, (0.181, -0.1825, 0.158), m, r)
    for z in (0.168, 0.0817):
        T.cyl(0.02, 0.014, (0.181, -0.189, z), M("PlasticDark"), seg=18, axis='y', bevel=0.003)
        T.box((0.004, 0.004, 0.022), (0.181, -0.197, z + 0.006), M("PlasticLight"), bevel=0.001)
    T.box((0.07, 0.008, 0.016), (0.181, -0.184, 0.034), M("PlasticDark"), bevel=0.003)
    # door
    T.part("door", (-0.238, -0.17, 0.0), (0, 0, 1), angle=-100)
    T.frame((0.36, 0.262), 0.045, 0.022, (-0.06, -0.181, 0.148), black, bevel=0.004, part="door")
    T.box((0.275, 0.008, 0.175), (-0.06, -0.181, 0.148), M("GlassDark"), bevel=0, part="door", name="glass")
    T.grille(0.27, 0.17, 26, (-0.06, -0.176, 0.148), M("PlasticDark"), depth=0.001, tilt=0, slat=0.0015, part="door")
    T.cyl(0.008, 0.20, (0.095, -0.212, 0.148), M("Chrome"), seg=10, bevel=0.003, part="door")
    for dz in (-0.08, 0.08):
        T.cyl(0.005, 0.022, (0.095, -0.2, 0.148 + dz), M("Chrome"), seg=6, axis='y', bevel=0.0005, part="door")


def sausage(at, rz=0.0, length=0.17, r=0.0125, part="main"):
    mat = M.gloss("CoffeeSausage", (0.42, 0.13, 0.06), rough=0.28)
    n = 9
    pts, radii = [], []
    for i in range(n):
        t = i / (n - 1) * 2 - 1
        pts.append((t * length / 2, 0.006 * (1 - t * t), 0))
        radii.append(r * (1 - abs(t) ** 6) ** 0.5 if abs(t) < 0.999 else r * 0.2)
    return T.tube(pts, r, at, mat, seg=8, smooth=0, radii=radii, rot=(0, 0, rz), part=part, name="sausage")


@asset("hotdog_roller_grill", "coffee", "Hot-dog roller grill with sausages, glass guard, tongs and price sign", dims=(0.53, 0.43, 0.458), tol=0.1, collider="box",
       budget=9000, maxmats=14, interact="take a sausage with the tongs; clean the grill at shift end (task)", notes="put a warm point light above the rollers")
def hotdog_roller_grill():
    steel, black, clear = M("SteelBrushed"), M("PlasticBlack"), M("GlassFridge")
    T.box((0.52, 0.38, 0.11), (0, 0, 0.075), steel, bevel=0.006, seg=2)
    for x in (-0.22, 0.22):
        for y in (-0.15, 0.15):
            T.cyl(0.016, 0.02, (x, y, 0.01), black, seg=10, bevel=0.003)
    T.box((0.40, 0.004, 0.06), (0, -0.191, 0.075), black, bevel=0.001)
    for i, x in enumerate((-0.13, 0.13)):
        T.cyl(0.018, 0.016, (x, -0.2, 0.075), M("PlasticDark"), seg=16, axis='y', bevel=0.003)
        T.box((0.004, 0.004, 0.018), (x, -0.209, 0.081), M("PlasticLight"), bevel=0.001)
        T.cyl(0.005, 0.004, (x + 0.05, -0.1935, 0.075), M("LedAmber" if i == 0 else "LedGreen"), seg=8, axis='y', bevel=0.001)
    T.box((0.44, 0.03, 0.012), (0, -0.172, 0.136), steel, bevel=0.003)                          # drip lip
    for sx in (-1, 1):
        T.box((0.04, 0.34, 0.075), (sx * 0.24, 0.0, 0.167), steel, bevel=0.006, seg=2)
    for i in range(7):
        T.cyl(0.0125, 0.44, (0, -0.135 + i * 0.045, 0.172), M("Chrome"), seg=12, axis='x', bevel=0.001)
    for k, (i, x, rz) in enumerate(((0, -0.06, 0), (1, 0.08, 180), (2, -0.10, 0), (4, 0.04, 180), (5, -0.03, 0))):
        sausage((x, -0.1125 + i * 0.045, 0.172 + 0.0215), rz)
    # sneeze guard: sloping front pane, top pane, cheeks
    T.box((0.50, 0.004, 0.19), (0, -0.165, 0.288), clear, bevel=0.001, rot=(-28, 0, 0))
    T.box((0.50, 0.20, 0.004), (0, -0.02, 0.372), clear, bevel=0.001)
    for sx in (-1, 1):
        side_profile([(-0.21, 0.205), (0.08, 0.205), (0.08, 0.374), (-0.12, 0.374)], 0.004, sx * 0.252, clear, bevel=0.001)
        T.cyl(0.005, 0.17, (sx * 0.252, 0.08, 0.29), M("Chrome"), seg=8, bevel=0.001)
    # tongs on the right, price sign on top
    for dy in (-0.008, 0.008):
        T.tube([(0.275, 0.10 + dy * 0.2, 0.13), (0.275, 0.02 + dy, 0.13), (0.275, -0.10 + dy * 1.6, 0.13)], 0.003, (0, 0, 0), M("Chrome"), seg=5)
    T.cyl(0.006, 0.012, (0.268, 0.10, 0.13), M("Chrome"), seg=8, axis='x', bevel=0.001)
    T.box((0.21, 0.012, 0.012), (0, 0.06, 0.38), black, bevel=0.003)
    T.box((0.20, 0.003, 0.076), (0, 0.06, 0.42), M("PlasticWhite"), bevel=0.001, rot=(-8, 0, 0))
    m, r = LP.use("cf_hotdog")
    T.quad(0.195, 0.073, offset((0, 0.06, 0.42), (-8, 0, 0), (0, -0.0018, 0)), m, r, rot=(-8, 0, 0))


def gipfeli(at, rz=0.0, s=1.0, mat=None):
    """Croissant: tapering crescent with rolled ridges."""
    mat = mat or M.plastic("CoffeeGipfeli", (0.66, 0.40, 0.12), rough=0.42, nstr=2.5)
    n = 19
    pts, radii = [], []
    for i in range(n):
        t = i / (n - 1) * 2 - 1
        a = math.radians(t * 80)
        r = (0.004 + 0.02 * (1 - abs(t) ** 1.6)) * (1.0 + (0.10 if i % 3 == 0 else -0.05)) * s
        pts.append((0.05 * s * math.sin(a), -0.05 * s * (1 - math.cos(a)), r * 0.86))
        radii.append(r)
    return T.tube(pts, 0.02, at, mat, seg=8, smooth=0, radii=radii, rot=(0, 0, rz), name="gipfeli")


def bun(at, rz=0.0):
    mat = M.plastic("CoffeeBun", (0.60, 0.36, 0.13), rough=0.5, nstr=2.5)
    T.lathe([(0, 0), (0.03, 0), (0.04, 0.008), (0.042, 0.02), (0.034, 0.038), (0.018, 0.047), (0, 0.049)], at, mat, seg=14, rot=(0, 0, rz), name="bun")
    T.box((0.05, 0.004, 0.004), (at[0], at[1], at[2] + 0.047), M.plastic("CoffeeBunCut", (0.85, 0.72, 0.45), rough=0.7), bevel=0.0015, rot=(0, 0, rz + 30))


@asset("pastry_case", "coffee", "Counter-top pastry display case with Gipfeli and Mutschli", dims=(0.60, 0.42, 0.41), tol=0.1, collider="box", budget=12000, maxmats=14,
       interact="rear sliding door (part door, slides 0.27 m) - take a pastry with tongs", notes="glass front towards the customer (-Y), staff reach in from behind")
def pastry_case():
    black, clear, alu = M("PlasticBlack"), M("GlassFridge"), M("Aluminium")
    T.box((0.60, 0.40, 0.05), (0, 0, 0.025), black, bevel=0.006, seg=2)
    T.box((0.57, 0.36, 0.006), (0, 0, 0.053), M("SteelBrushed"), bevel=0.001)
    T.box((0.59, 0.004, 0.367), (0, -0.142, 0.225), clear, bevel=0.001, rot=(-17.4, 0, 0))
    for sx in (-1, 1):
        side_profile([(-0.197, 0.05), (0.197, 0.05), (0.197, 0.40), (-0.087, 0.40)], 0.004, sx * 0.296, clear, bevel=0.001)
        T.box((0.016, 0.016, 0.35), (sx * 0.29, 0.19, 0.225), alu, bevel=0.002)
    T.box((0.60, 0.30, 0.012), (0, 0.05, 0.402), alu, bevel=0.003)
    T.box((0.56, 0.012, 0.006), (0, -0.07, 0.392), M("LightWarm"), bevel=0.002)
    T.box((0.57, 0.012, 0.012), (0, 0.19, 0.062), alu, bevel=0.002)
    T.box((0.285, 0.004, 0.33), (0.142, 0.187, 0.232), clear, bevel=0.001)
    T.part("door", (-0.142, 0.193, 0.068), slide=(0.27, 0, 0))
    T.box((0.29, 0.004, 0.33), (-0.142, 0.193, 0.232), clear, bevel=0.001, part="door")
    T.box((0.012, 0.01, 0.08), (-0.27, 0.199, 0.232), black, bevel=0.003, part="door")
    # shelf with brackets
    T.box((0.58, 0.20, 0.005), (0, 0.075, 0.225), clear, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.006, 0.20, 0.012), (sx * 0.288, 0.075, 0.217), alu, bevel=0.001)
    # lower tray: Gipfeli on baking paper
    wood = M("WoodOak")
    T.box((0.50, 0.24, 0.012), (0, -0.02, 0.062), wood, bevel=0.003)
    T.box((0.46, 0.21, 0.001), (0, -0.02, 0.0688), M("Paper"), bevel=0)
    for i, (x, y, rz) in enumerate(((-0.17, -0.06, 10), (-0.055, -0.07, -8), (0.06, -0.06, 15), (0.175, -0.07, -5), (-0.11, 0.045, 172), (0.01, 0.05, 190), (0.13, 0.045, 178))):
        gipfeli((x, y, 0.0695), rz, 1.0 if i != 4 else 0.92)
    # upper tray: Mutschli
    T.box((0.46, 0.16, 0.01), (0, 0.075, 0.2325), wood, bevel=0.003)
    for i in range(5):
        bun((-0.17 + i * 0.085, 0.075 + (i % 2) * 0.016 - 0.008, 0.2375), i * 37)
    m, r = LP.use("cf_price")
    for x, z, k in ((-0.20, 0.077, 0), (0.19, 0.245, 1)):
        y = -0.118 if k == 0 else -0.02
        T.box((0.062, 0.002, 0.034), (x, y, z + 0.012), M("PlasticWhite"), bevel=0.0005, rot=(-12, 0, 0))
        T.quad(0.058, 0.029, offset((x, y, z + 0.012), (-12, 0, 0), (0, -0.0013, 0)), m, LP.sub(r, k * 0.5, 0, k * 0.5 + 0.5, 1), rot=(-12, 0, 0))
        T.box((0.03, 0.02, 0.004), (x, y + 0.004, z - 0.004), black, bevel=0.001)


# ================================================================================================ furniture and signs

def _brown():
    return M.paint("CoffeeCabinetBrown", (0.21, 0.13, 0.085))


@asset("coffee_counter_cabinet", "coffee", "Coffee counter cabinet 1.2 m with two doors and a waste chute in the top", dims=(1.22, 0.64, 0.90), collider="box", budget=9000,
       maxmats=16, interact="doors open (parts door_l / door_r, 100 deg); used cups go down the chute (round cut-out on the right)",
       notes="top at 0.90 m for the coffee machine; two modules side by side replace the old 2.4 m cabinet (use the second without stock if needed)")
def coffee_counter_cabinet():
    brown, grey = _brown(), M("LaminateGrey")
    T.box((1.20, 0.52, 0.10), (0, 0.02, 0.05), M("PlasticBlack"), bevel=0.003)
    for sx in (-1, 1):
        T.box((0.018, 0.58, 0.76), (sx * 0.591, 0.01, 0.48), brown, bevel=0.002)
    T.box((1.164, 0.012, 0.76), (0, 0.292, 0.48), grey, bevel=0.001)
    T.box((1.164, 0.57, 0.018), (0, 0.005, 0.109), grey, bevel=0.002)
    T.box((0.018, 0.56, 0.742), (0.14, 0.0, 0.489), grey, bevel=0.002)
    T.box((0.71, 0.42, 0.018), (-0.225, 0.07, 0.48), grey, bevel=0.002)
    T.box((1.20, 0.03, 0.04), (0, -0.27, 0.84), brown, bevel=0.002)
    top = T.box((1.22, 0.64, 0.04), (0, -0.01, 0.88), M("LaminateBeech"), bevel=0.005, name="top")
    T.cut(top, T.cutter_cyl(0.07, 0.12, (0.40, -0.02, 0.88), axis='z', seg=28))
    T.lathe([(0.066, -0.02), (0.07, -0.02), (0.07, 0.004), (0.08, 0.004), (0.08, 0.007), (0.066, 0.007), (0.066, -0.02)], (0.40, -0.02, 0.897), M("SteelBrushed"), seg=28)
    T.lathe([(0.064, 0.60), (0.068, 0.60), (0.068, 0.86), (0.064, 0.86), (0.064, 0.60)], (0.40, -0.02, 0), M("PlasticDark"), seg=20)
    label_up("cf_chute", 0.085, 0.085, (0.40, -0.19, 0.9008))
    # waste bin under the chute, stock on the left
    T.lathe([(0, 0.118), (0.15, 0.118), (0.17, 0.13), (0.18, 0.55), (0.172, 0.55), (0.164, 0.14), (0, 0.13)], (0.40, -0.02, 0), M("PlasticGrey"), seg=20, scale=(1, 1.15, 1))
    T.torus(0.178, 0.008, (0.40, -0.02, 0.552), M.plastic("CoffeeBinBag", (0.045, 0.045, 0.05), rough=0.3), seg=20, rseg=6)
    T.move(T.since(T.mark() - 1), by=(0, 0, 0))
    for i in range(4):
        PL.put("milk_carton", (-0.50 + i * 0.08, 0.14, 0.118), (0, 0, (i % 3 - 1) * 5))
    T.box((0.34, 0.26, 0.24), (-0.10, 0.10, 0.238), M("Cardboard"), bevel=0.003)
    T.box((0.05, 0.262, 0.002), (-0.10, 0.10, 0.359), M("PaperBrown"), bevel=0)
    for i in range(3):
        PL.put("coffee_beans_bag", (-0.48 + i * 0.125, 0.12, 0.489), (0, 0, (i - 1) * 7))
    for i in range(2):
        cup_stack((-0.10 + i * 0.10, 0.10, 0.489), "M", 26, seg=12)
    # doors
    for p, sx in (("door_l", -1), ("door_r", 1)):
        T.part(p, (sx * 0.597, -0.29, 0.0), (0, 0, 1), angle=-100 * sx * -1 if sx > 0 else -100)
        T.box((0.594, 0.018, 0.722), (sx * 0.2995, -0.299, 0.467), brown, bevel=0.003, part=p)
        T.box((0.594, 0.004, 0.06), (sx * 0.2995, -0.31, 0.15), M("Aluminium"), bevel=0.001, part=p)
        T.cyl(0.006, 0.18, (sx * 0.04, -0.326, 0.68), M("Chrome"), seg=8, bevel=0.002, part=p)
        for dz in (-0.07, 0.07):
            T.cyl(0.004, 0.02, (sx * 0.04, -0.316, 0.68 + dz), M("Chrome"), seg=6, axis='y', bevel=0.0005, part=p)
    m, r = LP.use("cf_band")
    T.quad(0.42, 0.10, (-0.30, -0.3085, 0.60), m, r, part="door_l")


@asset("coffee_waste_unit", "coffee", "Waste unit for the coffee corner: push flap, cup hole in the top, service door", dims=(0.52, 0.64, 0.90), collider="box", budget=6000,
       maxmats=14, interact="flap swings in (part flap, 45 deg); service door opens (part door, hinge on the left, 100 deg) to change the bag (task: empty bins)",
       notes="stands at the end of the coffee counter, same height and finish")
def coffee_waste_unit():
    brown, grey, steel = _brown(), M("LaminateGrey"), M("SteelBrushed")
    T.box((0.50, 0.52, 0.10), (0, 0.02, 0.05), M("PlasticBlack"), bevel=0.003)
    for sx in (-1, 1):
        T.box((0.018, 0.58, 0.76), (sx * 0.241, 0.01, 0.48), brown, bevel=0.002)
    T.box((0.464, 0.012, 0.76), (0, 0.292, 0.48), grey, bevel=0.001)
    T.box((0.464, 0.57, 0.018), (0, 0.005, 0.109), grey, bevel=0.002)
    top = T.box((0.52, 0.64, 0.04), (0, -0.01, 0.88), M("LaminateBeech"), bevel=0.005, name="top")
    T.cut(top, T.cutter_cyl(0.055, 0.12, (0.0, 0.10, 0.88), axis='z', seg=24))
    T.lathe([(0.051, -0.02), (0.055, -0.02), (0.055, 0.004), (0.064, 0.004), (0.064, 0.007), (0.051, 0.007), (0.051, -0.02)], (0.0, 0.10, 0.897), steel, seg=24)
    T.tube([(-0.20, 0.25, 0.90), (-0.20, 0.25, 0.94), (0.20, 0.25, 0.94), (0.20, 0.25, 0.90)], 0.006, (0, 0, 0), M("Chrome"), seg=8, smooth=0)     # tray rail
    # upper front with the flap opening
    T.box((0.50, 0.018, 0.06), (0, -0.289, 0.83), brown, bevel=0.002)
    T.box((0.50, 0.018, 0.04), (0, -0.289, 0.60), brown, bevel=0.002)
    for sx in (-1, 1):
        T.box((0.09, 0.018, 0.18), (sx * 0.205, -0.289, 0.71), brown, bevel=0.002)
    T.frame((0.34, 0.20), 0.012, 0.006, (0, -0.3, 0.71), steel, bevel=0.002)
    T.part("flap", (0, -0.292, 0.798), (1, 0, 0), angle=45)
    T.box((0.314, 0.005, 0.174), (0, -0.292, 0.71), steel, bevel=0.002, part="flap")
    T.cyl(0.005, 0.318, (0, -0.292, 0.798), M("SteelDark"), seg=8, axis='x', bevel=0.001, part="flap")
    m, r = LP.use("cf_waste")
    T.quad(0.27, 0.0953, (0, -0.2948, 0.71), m, r, part="flap")
    # bin with liner
    T.box((0.38, 0.40, 0.006), (0, 0.0, 0.121), M("PlasticGrey"), bevel=0.001)
    T.frame((0.38, 0.40), 0.006, 0.44, (0, 0.0, 0.34), M("PlasticGrey"), bevel=0.002, rot=(90, 0, 0))
    bag = M.plastic("CoffeeBinBag", (0.045, 0.045, 0.05), rough=0.3)
    T.frame((0.396, 0.416), 0.012, 0.05, (0, 0.0, 0.54), bag, bevel=0.005, rot=(90, 0, 0))
    T.soft((0.34, 0.36, 0.10), (0, 0, 0.30), bag, puff=0.8, wrinkle=0.012, seed=3, res=8)
    T.part("door", (-0.25, -0.28, 0.0), (0, 0, 1), angle=-100)
    T.box((0.50, 0.018, 0.47), (0, -0.289, 0.345), brown, bevel=0.003, part="door")
    T.box((0.50, 0.004, 0.06), (0, -0.30, 0.15), M("Aluminium"), bevel=0.001, part="door")
    T.cyl(0.006, 0.16, (0.20, -0.316, 0.48), M("Chrome"), seg=8, bevel=0.002, part="door")
    for dz in (-0.06, 0.06):
        T.cyl(0.004, 0.02, (0.20, -0.306, 0.48 + dz), M("Chrome"), seg=6, axis='y', bevel=0.0005, part="door")


@asset("coffee_menu_board", "coffee", "Chalk-style coffee menu and price board in a wooden frame", dims=(0.70, 0.047, 0.97), tol=0.12, wall=True, collider="none", budget=1500,
       notes="z = 0 is the bottom edge; hang at 1.45 m above the coffee counter")
def coffee_menu_board():
    T.box((0.66, 0.01, 0.91), (0, -0.007, 0.475), M("PaintBlack"), bevel=0.001)
    T.frame((0.70, 0.95), 0.04, 0.026, (0, -0.013, 0.475), M("WoodWalnut"), bevel=0.004)
    m, r = LP.use("cf_menu")
    T.quad(0.624, 0.858, (0, -0.0125, 0.475), m, r)
    for sx in (-1, 1):
        T.box((0.03, 0.004, 0.05), (sx * 0.22, -0.002, 0.955), M("Brass"), bevel=0.001)
        T.cyl(0.004, 0.006, (sx * 0.22, -0.006, 0.965), M("Brass"), seg=8, axis='y', bevel=0.001)
    T.box((0.30, 0.03, 0.012), (0.10, -0.03, 0.03), M("WoodWalnut"), bevel=0.003)                       # chalk ledge
    for i, x in enumerate((0.02, 0.07, 0.16)):
        T.cyl(0.005, 0.045 - i * 0.008, (x, -0.034, 0.041), M("Ceramic") if i != 1 else M("PlasticYellow"), seg=8, axis='x', bevel=0.001, rot=(0, 0, i * 9 - 6))
    T.soft((0.07, 0.03, 0.02), (0.20, -0.032, 0.046), M("FabricGrey"), puff=0.7, wrinkle=0.003, seed=2, res=6)


@asset("drip_mat", "coffee", "Rubber bar mat with nub field for the cup hand-over", dims=(0.42, 0.14, 0.012), tol=0.2, collider="none", budget=3500, lod=False,
       notes="lies on the counter in front of the coffee machine")
def drip_mat():
    rub = M("Rubber")
    plate(T.rounded_rect(0.42, 0.14, 0.012), 0.004, 0.002, rub, bevel=0.001, seg=1)
    o = T.rounded_rect(0.412, 0.132, 0.01, n=3)
    T.tube([(x, y, 0.006) for x, y in o], 0.005, (0, 0, 0), rub, seg=6, closed=True, smooth=0)
    for i in range(24):
        for j in range(6):
            T.cyl(0.0035, 0.006, (-0.184 + i * 0.016, -0.027 + j * 0.0155, 0.006), rub, seg=5, bevel=0)
    label_up("cf_drip", 0.34, 0.018, (0, -0.048, 0.0046))


@asset("cup_carrier_tray", "coffee", "Moulded-pulp carrier for four cups, two cups to go in it", dims=(0.215, 0.215, 0.145), tol=0.12, collider="box", budget=6000,
       interact="hand over several coffees at once")
def cup_carrier_tray():
    pulp = M.paint("CoffeePulp", (0.60, 0.56, 0.50), rough=0.95)

    def fn(u, v):
        z = 0.045
        for cu in (-0.5, 0.5):
            for cv in (-0.5, 0.5):
                d = math.hypot(u - cu, v - cv)
                if d < 0.42:
                    t = d / 0.42
                    z = min(z, 0.006 + 0.039 * (t * t * (3 - 2 * t)) ** 2)
        e = max(abs(u), abs(v))
        if e > 0.93:
            z = min(z, 0.045 - (e - 0.93) / 0.07 * 0.012)
        return z
    T.sheet(0.21, 0.21, fn, (0, 0, -0.0035), pulp, res=(32, 32), thickness=0.003)
    cup((-0.0525, -0.0525, 0.0085), "M", lid=True, seg=16, rz=20)
    cup((0.0525, 0.0525, 0.0085), "L", lid=True, seg=16, rz=-35)


@asset("cleaning_spray_cloth", "coffee", "Trigger spray bottle of cleaner with a folded microfibre cloth", dims=(0.26, 0.15, 0.26), tol=0.15, collider="box", budget=4000,
       interact="wipe the coffee counter (cleaning task)", story="always within reach: the counter is wiped every hour")
def cleaning_spray_cloth():
    liq = M.clear("CoffeeSprayBlue", (0.25, 0.55, 0.85), alpha=0.6)
    bx = -0.075
    T.lathe([(0, 0.002), (0.038, 0.002), (0.044, 0.0), (0.046, 0.008), (0.046, 0.11), (0.032, 0.15), (0.015, 0.168), (0.015, 0.182), (0, 0.182)], (bx, 0, 0), liq, seg=24,
            scale=(1, 0.62, 1))
    R = 0.0465
    strip("cf_spray", [(bx + R * math.sin(math.radians(a)), -0.62 * R * math.cos(math.radians(a)), 0.065) for a in range(-150, 151, 15)], 0.085, wdir=(0, 0, 1), path="u")
    white, red = M("PlasticWhite"), M("PlasticRed")
    T.cyl(0.017, 0.02, (bx, 0, 0.19), white, seg=14, bevel=0.002)
    T.box((0.03, 0.085, 0.036), (bx, -0.014, 0.222), red, bevel=0.01, seg=3)
    T.cyl(0.007, 0.014, (bx, -0.062, 0.228), white, seg=8, axis='y', bevel=0.001)
    T.box((0.012, 0.01, 0.055), (bx, -0.04, 0.183), white, bevel=0.004, rot=(-18, 0, 0))
    T.cyl(0.002, 0.17, (bx, 0.004, 0.10), M("PlasticLight"), seg=5, bevel=0, rot=(3, 0, 0))
    T.box((0.14, 0.12, 0.004), (0.05, 0.0, 0.002), M("TowelBlue"), bevel=0.001)
    T.soft((0.15, 0.13, 0.022), (0.05, 0.0, 0.016), M("TowelBlue"), puff=0.45, wrinkle=0.004, seed=3, res=10, pinch=0.4)
    T.soft((0.15, 0.065, 0.02), (0.05, -0.028, 0.03), M("TowelBlue"), puff=0.5, wrinkle=0.004, seed=5, res=10, pinch=0.4, rot=(4, 0, 3))


@asset("coffee_bean_bags", "coffee", "Wooden crate with 1 kg bags of whole coffee beans (refill for the machine hopper)", dims=(0.42, 0.21, 0.255), tol=0.12,
       collider="box", budget=8000, maxmats=10, interact="take a bag of beans (refill the coffee machine)",
       notes="stands on the coffee counter beside the machine or on the shelf above it")
def coffee_bean_bags():
    wood = M("WoodPine")
    W, D = 0.42, 0.20
    for i in range(4):                                                                                    # bottom slats
        T.box((W - 0.02, 0.044, 0.01), (0, -D / 2 + 0.026 + i * 0.049, 0.005), wood, bevel=0.002)
    for sx in (-1, 1):                                                                                    # end boards with hand hole
        end = T.box((0.012, D, 0.115), (sx * (W / 2 - 0.006), 0, 0.0575), wood, bevel=0.002, name="end")
        T.cut(end,T.cutter_box((0.05, 0.08, 0.022), (sx * (W / 2 - 0.006), 0, 0.088)))
    for y in (-D / 2 + 0.006, D / 2 - 0.006):                                                           # front / back planks with a gap
        T.box((W - 0.024, 0.01, 0.04), (0, y, 0.03), wood, bevel=0.002)
        T.box((W - 0.024, 0.01, 0.03), (0, y, 0.077), wood, bevel=0.002)
    m, r = LP.use("cf_crate")
    T.quad(0.24, 0.036, (0, -D / 2 - 0.0012, 0.03), m, r)
    for sx in (-1, 1):                                                                                    # nails
        for z in (0.03, 0.077):
            T.cyl(0.0025, 0.002, (sx * 0.20, -D / 2 - 0.0005, z), M("SteelDark"), seg=6, axis='y', bevel=0)
    gold = M("Brass")
    rng = np.random.default_rng(11)
    for row, y in enumerate((-0.048, 0.048)):
        for i in range(3):
            x = -0.135 + i * 0.135 + rng.uniform(-0.004, 0.004)
            k = (i + row) % 2
            m, r = LP.use("cf_beans%d" % k)
            foil = M("PaperBrown") if k == 0 else M("PlasticBlack")
            tilt = rng.uniform(-3, 3) + (4 if row else 0)
            at = (x, y, 0.012 + 0.1025)
            rot = (90 + tilt, 0, rng.uniform(-4, 4))
            T.soft((0.115, 0.205, 0.072), at, m, puff=0.35, pinch=0.5, wrinkle=0.0025, seed=20 + row * 3 + i, res=9, uvrect=r, rot=rot)
            top = offset(at, rot, (0, 0.105, 0))
            T.box((0.11, 0.018, 0.012), top, foil, bevel=0.002, seg=1, rot=rot)                           # crimped seal
            fold = offset(at, rot, (0, 0.098, 0.022))
            T.box((0.108, 0.026, 0.006), fold, foil, bevel=0.002, seg=1, rot=(rot[0] + 12, 0, rot[2]))    # rolled-down top
            tie = [offset(at, rot, (dx, 0.10, 0.026)) for dx in (-0.06, -0.05, 0.05, 0.06)]
            tie[0] = offset(at, rot, (-0.062, 0.086, 0.029))
            tie[3] = offset(at, rot, (0.062, 0.086, 0.029))
            T.tube(tie, 0.0022, (0, 0, 0), gold, seg=5, smooth=0)                                         # tin tie folded over
            if row:
                T.cyl(0.009, 0.004, offset(at, rot, (0.03, 0.05, -0.037)), M("PlasticLight"), seg=12, bevel=0.001, rot=rot)   # aroma valve (back)
