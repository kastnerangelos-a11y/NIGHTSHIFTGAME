"""
Gas-station exterior of the fictional "Rigiblick Tankstelle & Shop": fuel pump, island, canopy details, price totem,
forecourt services, signs, shop entrance, back-of-house exterior. Category `exterior`, label atlas `Exterior`.
"""
import math
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK

ATLAS = "Exterior"
G = (0.07, 0.30, 0.19)            # Rigiblick green
GL = (0.55, 0.78, 0.30)           # light green accent
AMBER = (1.0, 0.62, 0.10)
RED = (0.78, 0.08, 0.07)
BLUE = (0.08, 0.22, 0.55)
YEL = (0.95, 0.78, 0.10)
DARK = (0.04, 0.045, 0.05)
GREY = (0.55, 0.56, 0.57)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, ATLAS)


def lab(lid, w, h, at, rot=(0, 0, 0), part="main"):
    m, r = LP.use(lid)
    return T.quad(w, h, at, m, r, rot=rot, part=part, name="label")


def bolt(at, r=0.008, axis='z', part="main", mat="SteelDark"):
    T.cyl(r, 0.006, at, M(mat), seg=6, axis=axis, bevel=0.001, part=part, name="bolt")


def stadium(length, width, n=10):
    """Outline of a rectangle with semicircular ends (length along x)."""
    r = width / 2
    cx = length / 2 - r
    pts = []
    for k in range(2 * n + 1):
        a = math.radians(-90 + 180 * k / (2 * n))
        pts.append((cx + r * math.cos(a), r * math.sin(a)))
    for k in range(2 * n + 1):
        a = math.radians(90 + 180 * k / (2 * n))
        pts.append((-cx + r * math.cos(a), r * math.sin(a)))
    return pts


def logo(x, y, s, c=WHITE, c2=GL, text=True):
    """Invented Rigiblick mark: mountain silhouette over a wordmark. s = icon size in label heights."""
    el = [("icon", "mountain", x, y, s, c, c2)]
    return el


def prohibit(cx, cy, r, a, inner):
    """Red prohibition ring with a slash; a = label aspect (w / h); inner elements are drawn under the slash."""
    return ([("circle", cx, cy, r, RED), ("circle", cx, cy, r * 0.80, WHITE)] + inner +
            [("line", cx - 0.62 * r / a, cy + 0.62 * r, cx + 0.62 * r / a, cy - 0.62 * r, 0.17 * r, RED)])


def cigarette(cx, cy, r, a):
    return [("rect", cx - 0.52 * r / a, cy - 0.08 * r, 0.80 * r / a, 0.16 * r, BLACK),
            ("rect", cx + 0.30 * r / a, cy - 0.08 * r, 0.20 * r / a, 0.16 * r, (0.80, 0.42, 0.12)),
            ("line", cx - 0.42 * r / a, cy + 0.15 * r, cx - 0.30 * r / a, cy + 0.50 * r, 0.06 * r, BLACK),
            ("line", cx - 0.25 * r / a, cy + 0.15 * r, cx - 0.13 * r / a, cy + 0.45 * r, 0.06 * r, BLACK)]


def phone(cx, cy, r, a):
    return [("rect", cx - 0.22 * r / a, cy - 0.48 * r, 0.44 * r / a, 0.96 * r, BLACK, 0.05 * r),
            ("rect", cx - 0.16 * r / a, cy - 0.30 * r, 0.32 * r / a, 0.66 * r, (0.6, 0.7, 0.8))]


def key_icon(cx, cy, r, a, c=WHITE):
    return [("circle", cx - 0.32 * r / a, cy, 0.26 * r, c), ("circle", cx - 0.32 * r / a, cy, 0.11 * r, BLUE),
            ("rect", cx - 0.12 * r / a, cy - 0.07 * r, 0.70 * r / a, 0.14 * r, c),
            ("rect", cx + 0.30 * r / a, cy - 0.26 * r, 0.09 * r / a, 0.20 * r, c),
            ("rect", cx + 0.46 * r / a, cy - 0.22 * r, 0.09 * r / a, 0.16 * r, c)]


# ================================================================================================ labels

L("ext_logo", 480, 130, [("fill", G), ("icon", "mountain", 0.12, 0.5, 0.33, WHITE, GL),
                         ("text", "RIGIBLICK", 0.60, 0.56, 0.40, WHITE, "black", "c", 0.70),
                         ("text", "TANKSTELLE & SHOP", 0.60, 0.17, 0.13, GL, "bold", "c", 0.70)])
L("ext_logo_white", 480, 400, [("fill", (0.93, 0.93, 0.91)), ("circle", 0.5, 0.60, 0.33, G), ("icon", "mountain", 0.5, 0.60, 0.24, WHITE, GL),
                               ("text", "RIGIBLICK", 0.5, 0.15, 0.15, G, "black", "c", 0.9)])
L("ext_pump_display", 440, 260, [
    ("fill", (0.03, 0.035, 0.04)),
    ("rect", 0.05, 0.66, 0.66, 0.27, (0.60, 0.67, 0.55), 0.02), ("text", "54.10", 0.68, 0.795, 0.19, (0.08, 0.10, 0.08), "mono", "r", 0.6),
    ("text", "CHF", 0.86, 0.83, 0.075, WHITE, "bold", "c", 0.24), ("text", "Betrag · Montant", 0.86, 0.72, 0.035, GREY, "regular", "c", 0.26),
    ("rect", 0.05, 0.35, 0.66, 0.27, (0.60, 0.67, 0.55), 0.02), ("text", "28.93", 0.68, 0.485, 0.19, (0.08, 0.10, 0.08), "mono", "r", 0.6),
    ("text", "LITER", 0.86, 0.52, 0.075, WHITE, "bold", "c", 0.24), ("text", "Menge · Volume", 0.86, 0.41, 0.035, GREY, "regular", "c", 0.26),
    ("rect", 0.05, 0.07, 0.19, 0.22, (0.60, 0.67, 0.55), 0.02), ("text", "1.87", 0.145, 0.18, 0.10, (0.08, 0.10, 0.08), "mono", "c", 0.17),
    ("rect", 0.285, 0.07, 0.19, 0.22, (0.60, 0.67, 0.55), 0.02), ("text", "1.98", 0.38, 0.18, 0.10, (0.08, 0.10, 0.08), "mono", "c", 0.17),
    ("rect", 0.52, 0.07, 0.19, 0.22, (0.60, 0.67, 0.55), 0.02), ("text", "1.94", 0.615, 0.18, 0.10, (0.08, 0.10, 0.08), "mono", "c", 0.17),
    ("text", "CHF / L", 0.86, 0.18, 0.06, WHITE, "bold", "c", 0.24)], 0.75)
for _i, (_n, _t, _c, _ink) in enumerate((("95", "Bleifrei", G, WHITE), ("98", "Bleifrei", BLUE, WHITE), ("D", "Diesel", (0.05, 0.05, 0.05), YEL))):
    L("ext_grade_" + _n, 240, 96, [("fill", _c), ("rect", 0.03, 0.08, 0.94, 0.84, _c, 0.1), ("text", _t, 0.36, 0.5, 0.30, _ink, "bold", "c", 0.6),
                                   ("circle", 0.82, 0.5, 0.36, _ink), ("text", _n if _n != "D" else "B7", 0.82, 0.5, 0.30, _c, "black", "c", 0.24)])
for _n in "1234":
    L("ext_pump_num_" + _n, 200, 200, [("fill", (0.93, 0.93, 0.91)), ("circle", 0.5, 0.5, 0.44, G), ("circle", 0.5, 0.5, 0.37, (0.93, 0.93, 0.91)),
                                       ("text", _n, 0.5, 0.5, 0.48, G, "black", "c", 0.6)])
L("ext_pay", 200, 110, [("fill", (0.10, 0.11, 0.12)), ("text", "Karte einführen", 0.5, 0.78, 0.14, WHITE, "bold", "c", 0.9),
                        ("text", "Insérer la carte", 0.5, 0.58, 0.11, GREY, "regular", "c", 0.9),
                        ("rect", 0.12, 0.12, 0.30, 0.30, (0.85, 0.85, 0.83), 0.04), ("rect", 0.12, 0.28, 0.30, 0.06, (0.1, 0.1, 0.1)),
                        ("icon", "arrow", 0.70, 0.27, 0.13, GL)], 0.5)
L("ext_notaus", 200, 70, [("fill", YEL), ("text", "NOT-AUS", 0.5, 0.62, 0.36, BLACK, "black", "c", 0.9),
                          ("text", "Arrêt d'urgence", 0.5, 0.2, 0.18, BLACK, "bold", "c", 0.9)])
L("ext_totem_service", 512, 330, [("fill", G), ("rect", 0.04, 0.56, 0.92, 0.38, WHITE, 0.03), ("text", "SHOP 24h", 0.5, 0.75, 0.25, G, "black", "c", 0.84),
                                  ("icon", "cup", 0.17, 0.30, 0.13, WHITE, GL), ("text", "Kaffee", 0.17, 0.08, 0.07, WHITE, "bold", "c", 0.3),
                                  ("icon", "wheat", 0.50, 0.30, 0.13, WHITE), ("text", "Frische Backwaren", 0.50, 0.08, 0.07, WHITE, "bold", "c", 0.32),
                                  ("icon", "drop", 0.83, 0.30, 0.13, WHITE), ("text", "Luft · Wasser", 0.83, 0.08, 0.07, WHITE, "bold", "c", 0.3)])
for _n, _name, _p, _dead in (("95", "Bleifrei 95", "1.87", ""), ("98", "Bleifrei 98", "1.98", ""), ("d", "Diesel", "1.9", "8")):
    _el = [("fill", (0.015, 0.015, 0.018)), ("rect", 0.0, 0.0, 0.40, 1.0, (0.90, 0.90, 0.88)), ("text", _name, 0.20, 0.60, 0.20, BLACK, "black", "c", 0.36),
           ("text", "CHF / Liter", 0.20, 0.28, 0.10, (0.3, 0.3, 0.3), "bold", "c", 0.34)]
    _el += [("text", "8.88", 0.70, 0.5, 0.56, (0.10, 0.06, 0.02), "mono", "c", 0.52), ("text", _p + (" " if _dead else ""), 0.70, 0.5, 0.56, AMBER, "mono", "c", 0.52)]
    L("ext_price_" + _n, 512, 230, _el, 0.6)
L("ext_abfall", 220, 150, [("fill", G), ("text", "ABFALL", 0.5, 0.74, 0.20, WHITE, "black", "c", 0.9), ("text", "Déchets · Rifiuti", 0.5, 0.50, 0.10, GL, "bold", "c", 0.9),
                           ("text", "Danke für Ihre Sauberkeit", 0.5, 0.20, 0.08, WHITE, "regular", "c", 0.9)])
L("ext_towel", 220, 110, [("fill", (0.90, 0.90, 0.88)), ("text", "PAPIER", 0.5, 0.66, 0.28, G, "black", "c", 0.9), ("icon", "arrow", 0.5, 0.24, 0.13, G)])
L("ext_air", 360, 300, [("fill", BLUE), ("rect", 0.04, 0.60, 0.92, 0.36, WHITE, 0.03), ("text", "LUFT", 0.28, 0.83, 0.15, BLUE, "black", "c", 0.42),
                        ("text", "WASSER", 0.72, 0.83, 0.15, BLUE, "black", "c", 0.44), ("text", "Air · Aria", 0.28, 0.67, 0.07, BLUE, "bold", "c", 0.4),
                        ("text", "Eau · Acqua", 0.72, 0.67, 0.07, BLUE, "bold", "c", 0.4),
                        ("text", "1  Druck wählen  + / −", 0.07, 0.48, 0.065, WHITE, "bold", "l", 0.86), ("text", "2  Schlauch ansetzen", 0.07, 0.36, 0.065, WHITE, "bold", "l", 0.86),
                        ("text", "3  Signalton abwarten", 0.07, 0.24, 0.065, WHITE, "bold", "l", 0.86),
                        ("text", "Gratis für Kunden  ·  kein Trinkwasser", 0.5, 0.08, 0.05, (0.75, 0.85, 1.0), "regular", "c", 0.9)])
_g = [("fill", (0.94, 0.94, 0.92)), ("circle", 0.5, 0.5, 0.48, BLACK), ("circle", 0.5, 0.5, 0.45, (0.96, 0.96, 0.94))]
for _k in range(11):
    _a = math.radians(225 - _k * 27)
    _g.append(("line", 0.5 + 0.34 * math.cos(_a), 0.5 + 0.34 * math.sin(_a), 0.5 + 0.43 * math.cos(_a), 0.5 + 0.43 * math.sin(_a), 0.025 if _k % 2 == 0 else 0.012, BLACK))
    if _k % 2 == 0:
        _g.append(("text", str(_k // 2), 0.5 + 0.26 * math.cos(_a), 0.5 + 0.26 * math.sin(_a), 0.085, BLACK, "bold", "c", 0.2))
_g += [("text", "bar", 0.5, 0.26, 0.07, BLACK, "regular", "c", 0.3), ("line", 0.5, 0.5, 0.5 + 0.36 * math.cos(math.radians(140)), 0.5 + 0.36 * math.sin(math.radians(140)), 0.03, RED),
       ("circle", 0.5, 0.5, 0.05, BLACK)]
L("ext_gauge", 200, 200, _g, 0.7)
L("ext_vacuum", 240, 330, [("fill", (0.10, 0.11, 0.12)), ("rect", 0.06, 0.70, 0.88, 0.26, YEL, 0.03), ("text", "STAUBSAUGER", 0.5, 0.87, 0.085, BLACK, "black", "c", 0.82),
                           ("text", "Aspirateur", 0.5, 0.76, 0.055, BLACK, "bold", "c", 0.8), ("text", "CHF 2.–", 0.5, 0.58, 0.10, WHITE, "black", "c", 0.8),
                           ("text", "= 5 Minuten", 0.5, 0.47, 0.055, GREY, "bold", "c", 0.8), ("text", "Münzen 1.– / 2.–", 0.5, 0.10, 0.045, GREY, "regular", "c", 0.86)], 0.5)
L("ext_smoke_ok", 160, 160, [("fill", BLUE)] + [e for e in cigarette(0.5, 0.52, 0.5, 1.0)] + [("text", "Raucherzone", 0.5, 0.12, 0.11, WHITE, "bold", "c", 0.9)])


# ================================================================================================ fuel pump

GRADES = (("95", "PlasticGreen"), ("98", "PlasticBlue"), ("D", "PlasticBlack"))


def _nozzle(x, part, grade_mat):
    """Fuel nozzle hanging in its boot: spout up in the boot, grip below, trigger guard. Pivot = boot."""
    black, alu = M("PlasticBlack"), M("Aluminium")
    z = 1.085
    T.box((0.046, 0.058, 0.20), (x, -0.290, z), black, bevel=0.012, seg=3, rot=(14, 0, 0), part=part, name="grip")
    T.box((0.052, 0.066, 0.07), (x, -0.272, z + 0.085), grade_mat, bevel=0.012, seg=3, rot=(14, 0, 0), part=part, name="splash_guard")
    T.tube([(x, -0.262, z + 0.10), (x, -0.262, z + 0.16), (x, -0.246, z + 0.195), (x, -0.222, z + 0.21)], 0.0115, (0, 0, 0), alu, seg=10, part=part, name="spout")
    T.tube([(x, -0.318, z + 0.07), (x, -0.365, z + 0.02), (x, -0.362, z - 0.07), (x, -0.330, z - 0.095)], 0.005, (0, 0, 0), black, seg=6, part=part, name="guard")
    T.box((0.012, 0.014, 0.11), (x, -0.333, z - 0.01), alu, bevel=0.003, rot=(26, 0, 0), part=part, name="trigger")
    T.cyl(0.017, 0.045, (x, -0.316, z - 0.118), alu, seg=12, bevel=0.003, rot=(14, 0, 0), part=part, name="swivel")


def _pump_side(flip, first, number):
    mk = T.mark()
    white, anth, black, steel = M("PaintWhite"), M("PaintAnthracite"), M("PlasticBlack"), M("SteelBrushed")
    # service door of the hydraulics cabinet
    T.box((0.80, 0.006, 0.66), (-0.10, -0.252, 0.45), white, bevel=0.002, name="service_door")
    T.grille(0.60, 0.07, 5, (-0.10, -0.256, 0.20), M("PlasticDark"), depth=0.006)
    T.cyl(0.012, 0.008, (0.26, -0.257, 0.52), M("Chrome"), seg=12, axis='y', bevel=0.002)
    T.box((0.003, 0.004, 0.010), (0.26, -0.2615, 0.52), M("SteelDark"), bevel=0)
    lab("ext_pump_num_%d" % number, 0.13, 0.13, (0.43, -0.2515, 0.70))
    # nozzle bay: boots, grade plates, nozzles (parts), hoses with retractor cables
    for i, (g, gm) in enumerate(GRADES):
        x = -0.30 + i * 0.30
        part = "nozzle%d" % (first + i)
        T.box((0.105, 0.085, 0.17), (x, -0.212, 1.27), black, bevel=0.012, seg=2, name="boot")
        T.box((0.07, 0.03, 0.06), (x, -0.245, 1.215), M("ScreenOff"), bevel=0.006, name="boot_mouth")
        T.box((0.22, 0.012, 0.085), (x, -0.262, 1.385), white, bevel=0.003)
        lab("ext_grade_" + g, 0.205, 0.075, (x, -0.2685, 1.385))
        T.box((0.018, 0.012, 0.018), (x + 0.09, -0.212, 1.20), M.glow("ExteriorGradeLamp", (0.25, 1.0, 0.45)), bevel=0.003)
        pv = (x, -0.222, 1.295)
        T.part(part, (-pv[0], -pv[1], pv[2]) if flip else pv, (-1, 0, 0) if flip else (1, 0, 0), angle=-35)
        _nozzle(x, part, M(gm))
        # hose: swivel at the grip, loop towards the ground, outlet under the bay
        hx = x + 0.115
        T.tube([(x, -0.322, 0.955), (x + 0.01, -0.36, 0.72), (x + 0.05, -0.385, 0.46), (hx - 0.01, -0.36, 0.33), (hx + 0.01, -0.325, 0.50),
                (hx, -0.285, 0.74), (hx, -0.262, 0.83)], 0.0125, (0, 0, 0), M("Rubber"), seg=8, smooth=6, name="hose")
        T.cyl(0.02, 0.03, (hx, -0.258, 0.845), steel, seg=12, bevel=0.003, rot=(20, 0, 0), name="hose_outlet")
        T.cyl(0.016, 0.03, (x + 0.02, -0.368, 0.63), M("PlasticDark"), seg=10, bevel=0.003, rot=(10, 14, 0), name="hose_clamp")
        T.tube([(x + 0.02, -0.368, 0.645), (x + 0.045, -0.335, 1.05), (x + 0.058, -0.285, 1.435)], 0.002, (0, 0, 0), M("SteelDark"), seg=4, name="retractor_cable")
        T.cyl(0.016, 0.014, (x + 0.058, -0.285, 1.435), M("PlasticDark"), seg=12, axis='x', bevel=0.002, name="retractor_pulley")
    # head: volume / price display, payment terminal
    T.box((0.66, 0.012, 0.40), (-0.20, -0.303, 1.66), M("PlasticGlossBlack"), bevel=0.004, name="display_bezel")
    lab("ext_pump_display", 0.62, 0.366, (-0.20, -0.3095, 1.66))
    T.box((0.64, 0.004, 0.006), (-0.20, -0.3095, 1.853), M.glow("ExteriorDisplayStrip", (0.35, 1.0, 0.55)), bevel=0.001)
    tx = 0.345
    T.box((0.34, 0.05, 0.40), (tx, -0.31, 1.66), anth, bevel=0.008, seg=2, name="pay_terminal")
    T.box((0.20, 0.004, 0.075), (tx - 0.04, -0.336, 1.80), M("ScreenOff"), bevel=0.001)
    T.box((0.19, 0.002, 0.012), (tx - 0.04, -0.3385, 1.80), M.glow("ExteriorPayText", (0.5, 0.9, 1.0)), bevel=0.0005)
    for r in range(4):
        for c in range(3):
            T.box((0.03, 0.006, 0.024), (tx - 0.085 + c * 0.04, -0.337, 1.715 - r * 0.033), steel, bevel=0.003, seg=1, name="key")
    for k, col in enumerate(("PlasticRed", "PlasticYellow", "PlasticGreen")):
        T.box((0.03, 0.006, 0.024), (tx + 0.05, -0.337, 1.715 - k * 0.033), M(col), bevel=0.003, seg=1, name="key")
    T.box((0.075, 0.02, 0.05), (tx + 0.105, -0.34, 1.79), black, bevel=0.005, name="card_reader")
    T.box((0.058, 0.004, 0.005), (tx + 0.105, -0.351, 1.79), M("ScreenOff"), bevel=0)
    T.box((0.008, 0.003, 0.008), (tx + 0.135, -0.351, 1.805), M("LedGreen"), bevel=0)
    T.box((0.11, 0.004, 0.012), (tx + 0.085, -0.336, 1.50), M("ScreenOff"), bevel=0.001, name="receipt_slot")
    lab("ext_pay", 0.15, 0.0825, (tx - 0.065, -0.3355, 1.525))
    lab("ext_logo", 0.80, 0.217, (-0.04, -0.0815, 2.045))
    if flip:
        T.move(T.since(mk), rot=(0, 0, 180))


def _pump(number):
    white, green = M("PaintWhite"), M("PaintGreen")
    T.box((1.16, 0.56, 0.08), (0, 0, 0.04), M("SteelDark"), bevel=0.006, name="plinth")
    for sx in (-0.5, 0.5):
        for sy in (-0.24, 0.24):
            bolt((sx, sy, 0.082), 0.012)
    T.box((1.10, 0.50, 0.78), (0, 0, 0.47), white, bevel=0.01, seg=2, name="cabinet")
    T.box((1.12, 0.52, 0.05), (0, 0, 0.885), green, bevel=0.006, name="waist")
    T.box((1.00, 0.36, 0.52), (0, 0, 1.16), M("PaintAnthracite"), bevel=0.004, name="bay_back")
    for sx in (-1, 1):
        T.box((0.055, 0.50, 0.52), (sx * 0.5225, 0, 1.16), white, bevel=0.008, seg=2, name="cheek")
        T.grille(0.30, 0.20, 9, (sx * 0.553, 0, 0.42), M("PlasticDark"), depth=0.006, rot=(0, 0, 90 * sx))
        lab("ext_pump_num_%d" % number, 0.16, 0.16, (sx * 0.5715, 0, 1.66), rot=(0, 0, 90 * sx))
    T.box((1.14, 0.60, 0.48), (0, 0, 1.66), white, bevel=0.014, seg=3, name="head")
    T.box((1.15, 0.61, 0.025), (0, 0, 1.43), green, bevel=0.004, name="head_band")
    T.box((0.90, 0.16, 0.25), (0, 0, 2.045), green, bevel=0.012, seg=2, name="top_sign")
    for sx in (-0.30, 0.30):
        T.box((0.05, 0.10, 0.06), (sx, 0, 1.925), M("SteelDark"), bevel=0.004)
    _pump_side(False, 1, number)
    _pump_side(True, 4, number)
    T.collider((0, 0, 1.08), (1.16, 0.62, 2.17))


@asset("fuel_pump", "exterior", "Fuel dispenser, two sides, three grades (Bleifrei 95 / 98 / Diesel)", dims=(1.16, 0.80, 2.17), tol=0.06,
       collider="compound", budget=34000, maxmats=22,
       interact="six nozzles nozzle1..3 (front, -Y) and nozzle4..6 (back): pivot in the boot, tilt out 35 deg or detach to the hand; "
                "display + payment terminal on both sides", notes="stands on pump_island (z 0 = island top); long axis X, lanes at -Y and +Y; "
       "hoses are static geometry of the main part (replace by a dynamic hose when a nozzle is lifted)")
def fuel_pump():
    _pump(1)


@asset("fuel_pump_2", "exterior", "Fuel dispenser number 2 (same model, own number plates)", dims=(1.16, 0.80, 2.17), tol=0.06,
       collider="compound", budget=34000, maxmats=22, interact="as fuel_pump", notes="variant of fuel_pump for the second island")
def fuel_pump_2():
    _pump(2)


# ================================================================================================ island, bollards

@asset("pump_island", "exterior", "Pump island kerb with rounded ends, steel edge and yellow noses", dims=(5.5, 1.2, 0.20), tol=0.05,
       collider="box", budget=6000, notes="pump stands in the middle (z = 0.20), bollard_hoop / bollard_steel at x = +-2.3")
def pump_island():
    conc = M("Concrete")
    T.extrude(stadium(5.5, 1.2), 0.185, (0, 0, 0.0925), conc, bevel=0.012, rot=(90, 0, 0), name="kerb")
    T.extrude(stadium(5.36, 1.06), 0.02, (0, 0, 0.19), M.paint("ExteriorIslandTop", (0.50, 0.50, 0.48), rough=0.8), bevel=0.004, rot=(90, 0, 0), name="top")
    # steel edge protection around the upper rim
    r, cx = 0.602, 2.15
    path = [(cx + r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), 0) for a in range(-90, 91, 15)] + \
           [(-cx + r * math.cos(math.radians(a)), r * math.sin(math.radians(a)), 0) for a in range(90, 271, 15)]
    T.tube(path, 0.012, (0, 0, 0.176), M("SteelDark"), seg=6, closed=True, smooth=0, name="steel_edge")
    yellow = M("PaintYellow")
    for sx in (-1, 1):
        nose = [(r * 1.012 * math.cos(math.radians(a)), r * 1.012 * math.sin(math.radians(a))) for a in range(-90, 91, 15)]
        ob = T.extrude(nose, 0.13, (sx * cx, 0, 0.09), yellow, bevel=0.004, rot=(90, 0, 0 if sx > 0 else 180), name="nose")
        for k in range(3):
            a = math.radians(-50 + k * 50)
            T.box((0.012, 0.11, 0.13), (sx * (cx + 0.606 * math.cos(a)), 0.606 * math.sin(a), 0.09), M("PaintBlack"), bevel=0.002, rot=(0, 0, math.degrees(a) * sx), name="chevron")
    # pump base frame, conduit covers, drain
    T.frame((1.20, 0.60), 0.05, 0.012, (0, 0, 0.202), M("SteelDark"), bevel=0.002, rot=(90, 0, 0), name="pump_frame")
    for sx in (-1.25, 1.25):
        T.box((0.30, 0.30, 0.008), (sx, 0, 0.202), M("CastIron"), bevel=0.002, name="conduit_cover")
        for dx in (-0.11, 0.11):
            for dy in (-0.11, 0.11):
                bolt((sx + dx, dy, 0.207), 0.008)
    for sx in (-2.3, 2.3):
        T.box((0.26, 0.90, 0.006), (sx, 0, 0.201), M("SteelDark"), bevel=0.001, name="bollard_plate")


@asset("bollard_steel", "exterior", "Steel protection bollard, yellow with reflective bands", dims=(0.20, 0.20, 1.0), collider="box", budget=1500)
def bollard_steel():
    T.box((0.20, 0.20, 0.012), (0, 0, 0.006), M("SteelDark"), bevel=0.003)
    for sx in (-0.075, 0.075):
        for sy in (-0.075, 0.075):
            bolt((sx, sy, 0.014), 0.011)
    T.lathe([(0, 0.012), (0.057, 0.012), (0.057, 0.955), (0.052, 0.985), (0.035, 0.998), (0, 1.0)], (0, 0, 0), M("PaintYellow"), seg=20)
    T.cyl(0.064, 0.02, (0, 0, 0.022), M("SteelDark"), seg=20, bevel=0.004)
    for z, m in ((0.80, "PaintBlack"), (0.66, "PaintBlack")):
        T.cyl(0.0585, 0.07, (0, 0, z), M(m), seg=20, bevel=0.001)
    T.cyl(0.059, 0.03, (0, 0, 0.73), M.gloss("ExteriorReflexWhite", (0.92, 0.92, 0.90)), seg=20, bevel=0.001)


@asset("bollard_hoop", "exterior", "Hoop barrier protecting the pump island end", dims=(0.90, 0.20, 0.95), collider="box", budget=3000,
       notes="place across the island at x = +-2.3, hoop plane across the island (rotate 90 deg)")
def bollard_hoop():
    y = M("PaintYellow")
    T.tube([(-0.39, 0, 0.01), (-0.39, 0, 0.78), (-0.36, 0, 0.88), (-0.27, 0, 0.92), (0.27, 0, 0.92), (0.36, 0, 0.88), (0.39, 0, 0.78), (0.39, 0, 0.01)],
           0.03, (0, 0, 0), y, seg=12, smooth=3, name="hoop")
    T.tube([(-0.39, 0, 0.42), (0.39, 0, 0.42)], 0.022, (0, 0, 0), y, seg=10, smooth=0, name="rail")
    for sx in (-1, 1):
        T.box((0.18, 0.20, 0.012), (sx * 0.39, 0, 0.006), M("SteelDark"), bevel=0.003)
        for dx in (-0.06, 0.06):
            for dy in (-0.07, 0.07):
                bolt((sx * 0.39 + dx, dy, 0.014), 0.010)
        for z in (0.25, 0.62):
            T.cyl(0.0312, 0.09, (sx * 0.39, 0, z), M("PaintBlack"), seg=12, bevel=0.001)
    T.box((0.30, 0.004, 0.05), (0, -0.0225, 0.42), M.gloss("ExteriorReflexRed", (0.80, 0.08, 0.06)), bevel=0.001)


# ================================================================================================ canopy

@asset("canopy_column_cladding", "exterior", "Canopy column cladding with pump number sign and emergency stop", dims=(0.60, 0.64, 5.2), tol=0.05, maxmats=14,
       collider="box", budget=5000, notes="replaces the 0.45 m canopy pillars; number sign faces -Y and +Y; variant canopy_column_cladding_2")
def canopy_column_cladding():
    _column("1")


@asset("canopy_column_cladding_2", "exterior", "Canopy column cladding, pump number 2", dims=(0.60, 0.64, 5.2), tol=0.05, collider="box", budget=5000, maxmats=14,
       notes="variant of canopy_column_cladding")
def canopy_column_cladding_2():
    _column("2")


def _column(n):
    white = M("PaintWhite")
    T.box((0.60, 0.60, 0.30), (0, 0, 0.15), M("Concrete"), bevel=0.025, seg=2, name="plinth")
    T.box((0.46, 0.46, 4.9), (0, 0, 2.75), white, bevel=0.012, seg=2, name="shaft")
    for z in (1.50, 2.70, 3.90):
        T.box((0.466, 0.466, 0.012), (0, 0, z), M("PaintGrey"), bevel=0.001, name="joint")
    T.box((0.475, 0.475, 0.30), (0, 0, 4.55), M("PaintGreen"), bevel=0.004, name="band")
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.box((0.06, 0.06, 1.0), (sx * 0.208, sy * 0.208, 0.80), M("SteelBrushed"), bevel=0.006, name="corner_guard")
            bolt((sx * 0.208, sy * 0.241, 1.2), 0.007, axis='y')
            bolt((sx * 0.208, sy * 0.241, 0.45), 0.007, axis='y')
    for sy in (-1, 1):
        T.box((0.40, 0.012, 0.40), (0, sy * 0.237, 2.60), white, bevel=0.004, name="number_plate")
        lab("ext_pump_num_" + n, 0.37, 0.37, (0, sy * 0.2435, 2.60), rot=(0, 0, 0 if sy < 0 else 180))
        for dx in (-0.17, 0.17):
            for dz in (-0.17, 0.17):
                bolt((dx, sy * 0.2445, 2.60 + dz), 0.006, axis='y', mat="Chrome")
    # emergency stop
    T.box((0.13, 0.075, 0.13), (0, -0.2675, 1.45), M("PaintYellow"), bevel=0.008, seg=2, name="estop_box")
    T.cyl(0.026, 0.02, (0, -0.312, 1.45), M("PlasticBlack"), seg=16, axis='y', bevel=0.002)
    T.lathe([(0, 0), (0.038, 0), (0.042, 0.008), (0.036, 0.022), (0.02, 0.03), (0, 0.032)], (0, -0.32, 1.45), M("PlasticRed"), seg=18, rot=(90, 0, 0), name="estop")
    lab("ext_notaus", 0.20, 0.07, (0, -0.2305, 1.60))
    T.tube([(0.04, -0.25, 1.385), (0.04, -0.245, 0.9), (0.04, -0.245, 0.30)], 0.008, (0, 0, 0), M("PlasticGrey"), seg=6, smooth=0, name="conduit")
    # rain downpipe at the back
    T.cyl(0.04, 4.9, (0.13, 0.275, 2.75), M("ZincShelf"), seg=14, bevel=0.002, name="downpipe")
    for z in (0.8, 2.2, 3.6, 4.9):
        T.box((0.11, 0.05, 0.03), (0.13, 0.255, z), M("SteelDark"), bevel=0.004, name="pipe_clamp")


@asset("canopy_downlight", "exterior", "Canopy LED downlight, surface mounted", dims=(0.62, 0.62, 0.095), hang=True, collider="none", budget=2500,
       notes="emissive lens faces down; replaces the 1.6 m glow panels (use 2 x 2 or one per panel centre)")
def canopy_downlight():
    T.box((0.56, 0.56, 0.07), (0, 0, -0.035), M("PaintWhite"), bevel=0.006, name="housing")
    T.frame((0.62, 0.62), 0.05, 0.022, (0, 0, -0.079), M("Aluminium"), bevel=0.004, rot=(90, 0, 0), name="trim")
    T.box((0.53, 0.53, 0.008), (0, 0, -0.076), M("LightCool"), bevel=0.001, name="lens")
    for i in range(4):
        T.box((0.006, 0.52, 0.012), (-0.156 + i * 0.104, 0, -0.084), M("Aluminium"), bevel=0.001, name="louvre")
    for sx in (-0.285, 0.285):
        for sy in (-0.285, 0.285):
            bolt((sx, sy, -0.091), 0.008, mat="SteelDark")
        T.grille(0.40, 0.05, 10, (sx * 0.985, 0, -0.035), M("PaintGrey"), depth=0.006, vertical=True, rot=(0, 0, 90))
    T.box((0.05, 0.03, 0.025), (0.22, -0.265, -0.088), M("PlasticBlack"), bevel=0.004, name="sensor")
    T.cyl(0.008, 0.006, (0.22, -0.265, -0.1005), M("PlasticGlossBlack"), seg=10, bevel=0.001)


# ================================================================================================ price totem

@asset("price_totem", "exterior", "Price pylon with logo head, three fuel price panels and service panel", dims=(1.76, 0.50, 7.0), tol=0.04,
       collider="box", budget=7000, maxmats=14, notes="double sided (-Y and +Y); the Diesel panel has a dead digit; stands beside the driveway")
def price_totem():
    green, white, alu = M("PaintGreen"), M("PaintWhite"), M("Aluminium")
    T.box((1.76, 0.50, 0.30), (0, 0, 0.15), M("Concrete"), bevel=0.02, seg=2, name="foundation")
    for sx in (-0.6, 0.6):
        for sy in (-0.19, 0.19):
            T.cyl(0.02, 0.03, (sx, sy, 0.31), M("SteelDark"), seg=6, bevel=0.003, name="anchor_nut")
    T.box((1.44, 0.30, 6.66), (0, 0, 3.63), green, bevel=0.006, name="core")
    for sx in (-1, 1):
        T.box((0.10, 0.36, 6.70), (sx * 0.77, 0, 3.65), alu, bevel=0.012, seg=2, name="side_profile")
    T.box((1.64, 0.38, 0.06), (0, 0, 6.97), alu, bevel=0.01, name="cap")
    glow = M.glow("ExteriorTotemLine", (0.35, 1.0, 0.55))
    for sy in (-1, 1):
        rot = (0, 0, 0 if sy < 0 else 180)
        y = sy * 0.158
        T.box((1.42, 0.016, 1.26), (0, y, 6.26), white, bevel=0.004, name="head_panel")
        lab("ext_logo_white", 1.40, 1.17, (0, sy * 0.1665, 6.27), rot)
        for i, n in enumerate(("95", "98", "d")):
            z = 5.20 - i * 0.70
            T.box((1.42, 0.016, 0.66), (0, y, z), M("PlasticGlossBlack"), bevel=0.004, name="price_panel")
            lab("ext_price_" + n, 1.40, 0.63, (0, sy * 0.1665, z), rot)
            T.box((1.42, 0.012, 0.012), (0, y, z + 0.345), glow, bevel=0.002, name="led_line")
        T.box((1.42, 0.016, 0.92), (0, y, 2.97), green, bevel=0.004, name="service_panel")
        lab("ext_totem_service", 1.40, 0.90, (0, sy * 0.1665, 2.97), rot)
        T.box((1.42, 0.010, 0.10), (0, sy * 0.154, 2.30), white, bevel=0.002, name="stripe")
        T.box((0.50, 0.012, 0.70), (0, sy * 0.154, 1.10), M("PaintGrey"), bevel=0.003, name="service_hatch")
        T.cyl(0.012, 0.008, (0.20 * -sy, sy * 0.162, 1.10), M("Chrome"), seg=10, axis='y', bevel=0.002)
        T.grille(0.40, 0.10, 6, (0, sy * 0.162, 0.86), M("PlasticDark"), depth=0.006, rot=rot)


# ================================================================================================ forecourt services

@asset("forecourt_bin_unit", "exterior", "Forecourt service unit: hooded bin, paper-towel dispenser, squeegee bucket", dims=(1.00, 0.46, 1.52), tol=0.06,
       collider="compound", budget=9000, maxmats=16, interact="squeegee lifts out of the bucket (part squeegee, slides 0.35 m up); bin = TrashBin target",
       notes="replaces the PumpBin cylinders on the islands at (+-3.2, 0.2, 4.6)")
def forecourt_bin_unit():
    green, steel, anth = M("PaintGreen"), M("SteelBrushed"), M("PaintAnthracite")
    T.box((0.98, 0.44, 0.02), (0, 0, 0.01), M("SteelDark"), bevel=0.004, name="base")
    bx = -0.27
    T.box((0.42, 0.40, 0.84), (bx, 0, 0.45), green, bevel=0.01, seg=2, name="bin")
    T.box((0.36, 0.006, 0.66), (bx, -0.202, 0.42), green, bevel=0.003, name="bin_door")
    T.cyl(0.011, 0.008, (bx + 0.14, -0.206, 0.62), M("Chrome"), seg=10, axis='y', bevel=0.002)
    lab("ext_abfall", 0.26, 0.177, (bx, -0.2055, 0.40))
    T.box((0.45, 0.43, 0.06), (bx, 0, 1.08), anth, bevel=0.02, seg=3, name="hood_top")
    T.box((0.45, 0.43, 0.05), (bx, 0, 0.895), anth, bevel=0.012, seg=2, name="hood_lip")
    T.box((0.45, 0.10, 0.20), (bx, 0.165, 0.99), anth, bevel=0.012, seg=2, name="hood_back")
    for sx in (-1, 1):
        T.box((0.07, 0.43, 0.20), (bx + sx * 0.19, 0, 0.99), anth, bevel=0.012, seg=2, name="hood_side")
    T.box((0.31, 0.02, 0.13), (bx, -0.05, 0.99), M("PlasticBlack"), bevel=0.002, name="chute")
    T.soft((0.26, 0.2, 0.10), (bx, -0.11, 0.955), M.plastic("ExteriorBinBag", (0.05, 0.05, 0.06), rough=0.35), puff=0.8, wrinkle=0.01, seed=4, res=8, name="bag")
    # post with paper-towel dispenser
    px = 0.05
    T.box((0.06, 0.06, 1.48), (px, 0.12, 0.76), steel, bevel=0.006, name="post")
    T.box((0.07, 0.07, 0.02), (px, 0.12, 1.51), M("PlasticBlack"), bevel=0.004)
    tx = 0.27
    T.box((0.40, 0.04, 0.05), (0.21, 0.12, 1.30), steel, bevel=0.004, name="arm")
    T.box((0.32, 0.16, 0.38), (tx, 0.03, 1.30), M("PaintWhite"), bevel=0.012, seg=2, name="towel_box")
    T.box((0.24, 0.004, 0.20), (tx, -0.052, 1.36), M("ClearSmoke"), bevel=0.001, name="towel_window")
    T.box((0.22, 0.03, 0.02), (tx, -0.03, 1.105), M("PlasticBlack"), bevel=0.004, name="towel_slot")
    T.box((0.19, 0.003, 0.11), (tx, -0.035, 1.05), M("Paper"), bevel=0, rot=(6, 0, 0), name="towel")
    lab("ext_towel", 0.20, 0.10, (tx, -0.0515, 1.185))
    T.cyl(0.010, 0.008, (tx + 0.13, -0.052, 1.44), M("Chrome"), seg=10, axis='y', bevel=0.002)
    # bucket shelf with squeegee bucket
    T.box((0.36, 0.36, 0.012), (tx, -0.02, 0.50), steel, bevel=0.003, name="shelf")
    T.box((0.04, 0.04, 0.50), (tx + 0.14, 0.12, 0.26), steel, bevel=0.004)
    T.box((0.04, 0.30, 0.04), (tx + 0.14, -0.02, 0.48), steel, bevel=0.004)
    T.box((0.30, 0.04, 0.04), (0.16, 0.12, 0.48), steel, bevel=0.004)
    T.torus(0.168, 0.006, (tx, -0.02, 0.72), steel, seg=20, rseg=6, name="bucket_ring")
    for a in (60, 120):
        T.tube([(tx + 0.168 * math.cos(math.radians(a)), -0.02 + 0.168 * math.sin(math.radians(a)), 0.72), (tx + 0.1 * math.cos(math.radians(a)), 0.12, 0.72)],
               0.006, (0, 0, 0), steel, seg=6, smooth=0)
    T.lathe([(0, 0), (0.125, 0), (0.160, 0.30), (0.165, 0.305), (0.152, 0.30), (0.119, 0.012), (0, 0.012)], (tx, -0.02, 0.506), M("PlasticBlue"), seg=22, name="bucket")
    T.cyl(0.143, 0.004, (tx, -0.02, 0.74), M("Water"), seg=22, bevel=0, name="water")
    T.tube([(tx - 0.163, -0.02, 0.79), (tx - 0.15, -0.12, 0.775), (tx, -0.185, 0.76), (tx + 0.15, -0.12, 0.775), (tx + 0.163, -0.02, 0.79)], 0.004, (0, 0, 0),
           M("Chrome"), seg=6, name="bail")
    T.part("squeegee", (tx, -0.02, 0.62), slide=(0, 0, 0.35))
    rot = (8, -12, 0)
    from assets_benchmark import offset
    c = (tx + 0.02, -0.02, 0.60)
    T.cyl(0.012, 0.62, offset(c, rot, (0, 0, 0.36)), M("PlasticBlack"), seg=10, bevel=0.003, rot=rot, part="squeegee", name="handle")
    T.box((0.20, 0.035, 0.05), offset(c, rot, (0, 0, 0.03)), M("PlasticYellow"), bevel=0.01, rot=rot, part="squeegee", name="sponge")
    T.box((0.21, 0.006, 0.03), offset(c, rot, (0, 0.022, 0.03)), M("Rubber"), bevel=0.001, rot=rot, part="squeegee", name="blade")
    T.box((0.05, 0.03, 0.04), offset(c, rot, (0, 0, 0.07)), M("PlasticBlack"), bevel=0.006, rot=rot, part="squeegee")
    T.collider((bx, 0, 0.56), (0.45, 0.43, 1.11))
    T.collider((0.24, 0.02, 0.76), (0.50, 0.40, 1.52))


@asset("air_water_post", "exterior", "Air and water service post: tyre inflator with gauge and hose, water tap", dims=(0.573, 0.35, 1.66), tol=0.08,
       collider="box", budget=8000, maxmats=18, interact="use: tyre inflator (examine / small task)",
       notes="replaces the blue AirWaterStation cube at (12, 0, -4)")
def air_water_post():
    blue, grey, steel = M("PaintBlue"), M("PaintGrey"), M("SteelBrushed")
    T.box((0.44, 0.34, 0.02), (0, 0, 0.01), M("SteelDark"), bevel=0.004, name="base")
    for sx in (-0.19, 0.19):
        for sy in (-0.14, 0.14):
            bolt((sx, sy, 0.022), 0.01)
    T.box((0.32, 0.24, 1.20), (0, 0.02, 0.62), blue, bevel=0.012, seg=2, name="column")
    T.box((0.42, 0.30, 0.42), (0, 0.0, 1.42), grey, bevel=0.02, seg=3, name="head")
    T.box((0.44, 0.34, 0.03), (0, -0.01, 1.645), blue, bevel=0.008, name="roof")
    lab("ext_air", 0.30, 0.25, (0, -0.1015, 0.95))
    T.box((0.32, 0.004, 0.27), (0, -0.099, 0.95), M("PaintWhite"), bevel=0.001)
    # gauge, pressure buttons, display
    T.cyl(0.082, 0.03, (-0.09, -0.16, 1.46), M("Chrome"), seg=24, axis='y', bevel=0.006, name="gauge_bezel")
    lab("ext_gauge", 0.14, 0.14, (-0.09, -0.1765, 1.46))
    T.cyl(0.07, 0.004, (-0.09, -0.178, 1.46), M("GlassClear"), seg=24, axis='y', bevel=0)
    T.box((0.13, 0.01, 0.06), (0.11, -0.152, 1.52), M("ScreenOff"), bevel=0.002)
    T.box((0.09, 0.002, 0.03), (0.11, -0.158, 1.52), M.glow("ExteriorAirDigits", (1.0, 0.25, 0.1)), bevel=0)
    for i, m in enumerate(("PlasticGreen", "PlasticRed")):
        T.cyl(0.022, 0.016, (0.075 + i * 0.07, -0.157, 1.41), M(m), seg=14, axis='y', bevel=0.004, name="button")
    T.cyl(0.016, 0.014, (0.11, -0.157, 1.31), M("Chrome"), seg=12, axis='y', bevel=0.003)
    # air hose on a hook (right), with chuck
    T.tube([(0.16, -0.03, 1.12), (0.25, -0.03, 1.13), (0.26, -0.03, 1.17)], 0.009, (0, 0, 0), steel, seg=8, smooth=3, name="hook")
    for k in range(4):
        T.torus(0.125 - k * 0.004, 0.0085, (0.225 + k * 0.012, -0.03 + (k % 2) * 0.006, 1.015 - k * 0.006), M("Rubber"), seg=22, rseg=6, rot=(90, 0, 90), name="air_hose")
    T.tube([(0.27, -0.03, 0.89), (0.285, -0.08, 0.78), (0.28, -0.10, 0.62)], 0.0085, (0, 0, 0), M("Rubber"), seg=6, name="hose_end")
    T.cyl(0.012, 0.07, (0.28, -0.10, 0.585), M("Brass"), seg=10, bevel=0.003, name="chuck")
    T.box((0.014, 0.05, 0.014), (0.28, -0.12, 0.555), M("Brass"), bevel=0.003)
    T.cyl(0.014, 0.03, (0.165, -0.03, 1.30), M("Brass"), seg=10, axis='x', bevel=0.003)
    # water tap with short hose (left) and drain tray
    T.cyl(0.013, 0.05, (-0.18, -0.02, 0.80), M("Chrome"), seg=10, axis='x', bevel=0.002)
    T.tube([(-0.20, -0.02, 0.80), (-0.235, -0.02, 0.80), (-0.245, -0.02, 0.76), (-0.245, -0.02, 0.72)], 0.011, (0, 0, 0), M("Chrome"), seg=8, name="tap")
    T.box((0.012, 0.012, 0.05), (-0.225, -0.02, 0.84), M("PlasticBlue"), bevel=0.003)
    T.box((0.05, 0.014, 0.012), (-0.225, -0.02, 0.868), M("PlasticBlue"), bevel=0.004)
    T.tube([(-0.245, -0.02, 0.72), (-0.25, -0.03, 0.50), (-0.27, -0.06, 0.30), (-0.25, -0.10, 0.16), (-0.22, -0.13, 0.25), (-0.215, -0.12, 0.42)], 0.01, (0, 0, 0),
           M.plastic("ExteriorWaterHose", (0.10, 0.36, 0.20)), seg=8, name="water_hose")
    T.cyl(0.012, 0.05, (-0.215, -0.12, 0.44), M("Brass"), seg=8, bevel=0.003)
    T.box((0.02, 0.02, 0.04), (-0.19, -0.11, 0.44), steel, bevel=0.003)
    T.grille(0.20, 0.12, 8, (0, 0.142, 0.40), M("PlasticDark"), depth=0.006, rot=(0, 0, 180))


@asset("vacuum_post", "exterior", "Coin-operated car vacuum cleaner with boom and hose", dims=(0.64, 0.644, 1.92), tol=0.08, collider="box", budget=9000,
       maxmats=14, interact="examine; coin slot", notes="new: beside the air/water post at about (13.5, 0, -4)")
def vacuum_post():
    steel, black = M("SteelBrushed"), M("PlasticBlack")
    T.cyl(0.29, 0.02, (0, 0, 0.01), M("SteelDark"), seg=28, bevel=0.004, name="base")
    T.cyl(0.10, 0.10, (0, 0, 0.07), M("SteelDark"), seg=16, bevel=0.004)
    T.cyl(0.24, 1.10, (0, 0, 0.67), steel, seg=32, bevel=0.01, name="drum")
    T.lathe([(0, 1.22), (0.24, 1.22), (0.235, 1.28), (0.20, 1.34), (0.12, 1.385), (0, 1.40)], (0, 0, 0), M("PaintYellow"), seg=32, name="dome")
    for z in (0.30, 1.16):
        T.cyl(0.244, 0.035, (0, 0, z), M("PaintBlack"), seg=32, bevel=0.003, name="band")
    for a in (35, 145, 270):
        T.box((0.03, 0.02, 0.06), (0.247 * math.cos(math.radians(a)), 0.247 * math.sin(math.radians(a)), 1.19), M("Chrome"), bevel=0.004, rot=(0, 0, a + 90), name="clasp")
    # control panel
    T.box((0.27, 0.07, 0.37), (0, -0.225, 0.86), M("PaintAnthracite"), bevel=0.012, seg=2, name="panel")
    lab("ext_vacuum", 0.24, 0.33, (0, -0.2605, 0.86))
    T.box((0.05, 0.012, 0.07), (-0.06, -0.262, 0.80), M("Chrome"), bevel=0.003, name="coin_plate")
    T.box((0.004, 0.006, 0.03), (-0.06, -0.267, 0.805), M("ScreenOff"), bevel=0)
    T.cyl(0.022, 0.014, (0.06, -0.265, 0.80), M("PlasticGreen"), seg=14, axis='y', bevel=0.004, name="start")
    T.box((0.07, 0.03, 0.045), (-0.06, -0.255, 0.705), black, bevel=0.005, name="coin_return")
    # boom and hose
    T.tube([(0, 0.17, 1.30), (0, 0.17, 1.86), (0, 0.05, 1.89), (0, -0.28, 1.89)], 0.022, (0, 0, 0), steel, seg=10, smooth=3, name="boom")
    T.cyl(0.035, 0.05, (0, 0.17, 1.33), M("SteelDark"), seg=12, bevel=0.004)
    hose = M.plastic("ExteriorVacHose", (0.16, 0.17, 0.18), rough=0.6)
    pts = [(0.19, 0.0, 1.28), (0.25, -0.05, 1.50), (0.12, -0.20, 1.80), (0.0, -0.28, 1.86), (-0.14, -0.33, 1.60), (-0.26, -0.30, 1.20), (-0.31, -0.25, 0.95)]
    T.tube(pts, 0.024, (0, 0, 0), hose, seg=10, smooth=7, name="hose")
    T.cyl(0.035, 0.05, (0.205, 0.0, 1.27), black, seg=12, bevel=0.004, rot=(0, 30, 0), name="hose_port")
    T.tube([(0, -0.28, 1.89), (0, -0.28, 1.87)], 0.004, (0, 0, 0), M("SteelDark"), seg=4, smooth=0)
    T.torus(0.03, 0.005, (0, -0.28, 1.86), M("SteelDark"), seg=12, rseg=5, rot=(90, 0, 60))
    # nozzle in its holder
    T.box((0.07, 0.05, 0.12), (-0.262, -0.20, 0.80), steel, bevel=0.006, rot=(0, 0, -45), name="holder")
    T.tube([(-0.31, -0.25, 0.97), (-0.31, -0.25, 0.70)], 0.022, (0, 0, 0), black, seg=10, smooth=0, name="wand")
    T.box((0.10, 0.03, 0.09), (-0.31, -0.25, 0.655), black, bevel=0.012, seg=2, rot=(0, 0, -45), name="nozzle")


@asset("ashtray_bin", "exterior", "Outdoor ashtray pillar with stub plate", dims=(0.32, 0.32, 1.02), collider="box", budget=4000,
       notes="replaces the AshPillar cylinder at (1.6, 0, -6.3) beside the entrance")
def ashtray_bin():
    steel = M("SteelBrushed")
    T.cyl(0.16, 0.014, (0, 0, 0.007), M("SteelDark"), seg=28, bevel=0.004, name="foot")
    for a in (45, 135, 225, 315):
        bolt((0.125 * math.cos(math.radians(a)), 0.125 * math.sin(math.radians(a)), 0.016), 0.009)
    T.lathe([(0, 0.012), (0.075, 0.012), (0.062, 0.05), (0.058, 0.80), (0.075, 0.83), (0.118, 0.84), (0.122, 0.99), (0.118, 1.0), (0.11, 0.995), (0.108, 0.965), (0, 0.965)],
            (0, 0, 0), steel, seg=28, name="pillar")
    T.cyl(0.107, 0.004, (0, 0, 0.972), M("SteelDark"), seg=28, bevel=0.001, name="stub_plate")
    rng = np.random.default_rng(2)
    for k in range(18):
        a, r = rng.uniform(0, 6.28), rng.uniform(0.02, 0.095)
        T.cyl(0.006, 0.002, (r * math.cos(a), r * math.sin(a), 0.9745), M("ScreenOff"), seg=6, bevel=0, name="hole")
    T.soft((0.17, 0.17, 0.012), (0, 0, 0.978), M.plastic("ExteriorAsh", (0.30, 0.29, 0.28), rough=0.95), puff=0.6, wrinkle=0.004, seed=3, res=8, name="ash")
    for k in range(5):
        a, r = rng.uniform(0, 6.28), rng.uniform(0.02, 0.07)
        p = (r * math.cos(a), r * math.sin(a), 0.989)
        T.cyl(0.004, 0.022, p, M("Paper"), seg=6, bevel=0.0005, axis='x', rot=(0, rng.uniform(-10, 10), rng.uniform(0, 180)), name="butt")
    T.box((0.10, 0.006, 0.05), (0, -0.121, 0.915), M("ScreenOff"), bevel=0.002, name="slot")
    T.box((0.12, 0.004, 0.12), (0, -0.0615, 0.55), M("PaintBlue"), bevel=0.002)
    lab("ext_smoke_ok", 0.11, 0.11, (0, -0.064, 0.55))
    T.cyl(0.010, 0.008, (0.09, -0.085, 0.90), M("Chrome"), seg=10, axis='y', bevel=0.002, rot=(0, 0, -45), name="lock")


@asset("bench_outdoor", "exterior", "Outdoor bench, hardwood slats on cast-iron frames", dims=(1.60, 0.62, 0.82), tol=0.06, collider="compound", budget=6000,
       notes="smokers' bench beside the shop front, about (4.5, 0, -6.3) facing the forecourt (front -Y = station +Z)")
def bench_outdoor():
    iron, wood = M("CastIron"), M("WoodOak")
    for sx in (-0.66, 0.66):
        T.tube([(sx, -0.25, 0.008), (sx, -0.26, 0.40), (sx, -0.20, 0.43), (sx, 0.14, 0.42)], 0.02, (0, 0, 0), iron, seg=8, smooth=3, name="front_leg")
        T.tube([(sx, 0.27, 0.008), (sx, 0.16, 0.40), (sx, 0.22, 0.62), (sx, 0.27, 0.80)], 0.02, (0, 0, 0), iron, seg=8, smooth=3, name="back_leg")
        T.tube([(sx, -0.26, 0.40), (sx, -0.275, 0.60), (sx, -0.20, 0.64), (sx, 0.20, 0.62)], 0.016, (0, 0, 0), iron, seg=8, smooth=3, name="armrest")
        T.box((0.05, 0.36, 0.03), (sx, 0.02, 0.15), iron, bevel=0.006, name="stretcher")
        for y in (-0.25, 0.27):
            T.box((0.09, 0.09, 0.012), (sx, y, 0.006), iron, bevel=0.003, name="foot")
    for k in range(5):
        y = -0.23 + k * 0.088
        T.box((1.60, 0.075, 0.032), (0, y, 0.445 + (0.006 if k == 0 else 0)), wood, bevel=0.008, seg=2, rot=(-4 if k else 8, 0, 0), name="seat_slat")
        for sx in (-0.66, 0.66):
            bolt((sx, y, 0.462), 0.007, mat="Chrome")
    for k in range(3):
        z = 0.57 + k * 0.10
        y = 0.185 + k * 0.026
        T.box((1.60, 0.028, 0.085), (0, y, z), wood, bevel=0.008, seg=2, rot=(-14, 0, 0), name="back_slat")
        for sx in (-0.66, 0.66):
            bolt((sx, y - 0.016, z), 0.007, axis='y', mat="Chrome")
    T.tube([(-0.66, 0.02, 0.15), (0.66, 0.02, 0.15)], 0.012, (0, 0, 0), iron, seg=8, smooth=0, name="tie_bar")
    T.collider((0, 0.0, 0.23), (1.60, 0.56, 0.46))
    T.collider((0, 0.22, 0.64), (1.60, 0.16, 0.36))


# ================================================================================================ outdoor sales

L("ext_rack_header", 700, 130, [("fill", G), ("rect", 0, 0, 1, 0.10, YEL), ("icon", "flame", 0.06, 0.55, 0.30, YEL, RED),
                                ("text", "BRENNHOLZ  ·  GRILLKOHLE  ·  ANZÜNDHOLZ", 0.54, 0.55, 0.30, WHITE, "black", "c", 0.84)])
L("ext_bag_charcoal", 260, 380, [("grad", (0.10, 0.02, 0.02), (0.02, 0.02, 0.02)), ("icon", "flame", 0.5, 0.62, 0.17, (0.95, 0.45, 0.05), YEL),
                                 ("text", "GLUTMEISTER", 0.5, 0.88, 0.07, WHITE, "impact", "c", 0.86), ("rect", 0.08, 0.26, 0.84, 0.13, RED, 0.01),
                                 ("text", "GRILLKOHLE", 0.5, 0.325, 0.075, WHITE, "black", "c", 0.78), ("text", "Buchenholz · charbon de bois", 0.5, 0.19, 0.035, WHITE, "bold", "c", 0.86),
                                 ("text", "5 kg", 0.5, 0.09, 0.07, YEL, "black", "c", 0.5)], 0.25)
L("ext_bag_kindling", 260, 380, [("fill", (0.66, 0.52, 0.34)), ("rect", 0.08, 0.50, 0.84, 0.40, (0.93, 0.90, 0.80), 0.02), ("icon", "leaf", 0.5, 0.80, 0.06, G),
                                 ("text", "ANZÜNDHOLZ", 0.5, 0.66, 0.065, G, "black", "c", 0.76), ("text", "aus Schwyzer Fichte", 0.5, 0.56, 0.035, BLACK, "serif", "c", 0.76),
                                 ("text", "Bürgenwald Holz", 0.5, 0.36, 0.05, (0.25, 0.16, 0.08), "serif", "c", 0.8), ("text", "ca. 3 kg  ·  trocken lagern", 0.5, 0.12, 0.035, (0.25, 0.16, 0.08), "bold", "c", 0.8)], 0.15)
L("ext_firelighter", 220, 140, [("fill", (0.93, 0.90, 0.80)), ("rect", 0, 0, 1, 0.28, RED), ("icon", "flame", 0.16, 0.62, 0.22, RED, YEL),
                                ("text", "ZÜNDWÜRFEL", 0.60, 0.68, 0.19, BLACK, "black", "c", 0.7), ("text", "32 Stück · öko", 0.60, 0.44, 0.11, G, "bold", "c", 0.7),
                                ("text", "Glutmeister", 0.5, 0.14, 0.13, WHITE, "impact", "c", 0.8)])
L("ext_wood_tag", 200, 110, [("fill", YEL), ("text", "Brennholz Buche", 0.5, 0.76, 0.17, BLACK, "bold", "c", 0.9), ("text", "9.90", 0.56, 0.34, 0.42, RED, "black", "c", 0.6),
                             ("text", "CHF", 0.16, 0.44, 0.14, BLACK, "bold", "c", 0.2)])
_tri = [(0.5, 0.95), (0.06, 0.08), (0.94, 0.08)]
_tri2 = [(0.5, 0.82), (0.17, 0.15), (0.83, 0.15)]
L("ext_gas_warn", 420, 300, [("fill", (0.95, 0.95, 0.93)), ("view", 0.02, 0.36, 0.34, 0.98), ("poly", _tri, BLACK), ("poly", _tri2, YEL), ("icon", "flame", 0.5, 0.40, 0.20, BLACK, YEL),
                             ("view", 0.34, 0.36, 0.66, 0.98)] + prohibit(0.5, 0.5, 0.46, 0.72, cigarette(0.5, 0.5, 0.40, 0.72)) +
  [("view", 0.66, 0.36, 0.98, 0.98)] + prohibit(0.5, 0.5, 0.46, 0.72, [("icon", "flame", 0.5, 0.5, 0.22, BLACK, (0.4, 0.4, 0.4))]) +
  [("view", 0, 0, 1, 1), ("text", "FLÜSSIGGAS  ·  PROPAN", 0.5, 0.27, 0.085, BLACK, "black", "c", 0.94),
   ("text", "Feuer, offenes Licht und Rauchen verboten", 0.5, 0.16, 0.05, BLACK, "bold", "c", 0.94),
   ("text", "Défense de fumer  ·  Vietato fumare", 0.5, 0.07, 0.04, (0.3, 0.3, 0.3), "regular", "c", 0.94)])
L("ext_gas_brand", 420, 150, [("fill", BLUE), ("icon", "flame", 0.10, 0.52, 0.30, WHITE, (0.6, 0.8, 1.0)), ("text", "ALPENGAS", 0.56, 0.66, 0.30, WHITE, "black", "c", 0.74),
                              ("text", "Tausch 11 kg  CHF 39.90   ·   Depot CHF 60.–", 0.56, 0.30, 0.11, WHITE, "bold", "c", 0.80),
                              ("text", "Schlüssel an der Kasse", 0.56, 0.11, 0.09, (0.7, 0.82, 1.0), "regular", "c", 0.8)])
L("ext_ice_front", 640, 300, [("grad", (0.75, 0.90, 1.0), (0.10, 0.36, 0.72)), ("icon", "mountain", 0.82, 0.36, 0.34, WHITE, (0.75, 0.88, 1.0)),
                              ("icon", "snow", 0.08, 0.78, 0.13, WHITE), ("icon", "snow", 0.20, 0.30, 0.08, WHITE), ("icon", "snow", 0.62, 0.84, 0.07, WHITE),
                              ("text", "EIS", 0.36, 0.60, 0.44, WHITE, "impact", "c", 0.40), ("text", "GLACE  ·  ICE", 0.36, 0.25, 0.13, (0.05, 0.20, 0.45), "black", "c", 0.5),
                              ("text", "Eiswürfel 2 kg  CHF 4.50", 0.36, 0.09, 0.075, (0.05, 0.20, 0.45), "bold", "c", 0.56)])
L("ext_ice_bag", 200, 260, [("fill", (0.80, 0.88, 0.94)), ("rect", 0.1, 0.34, 0.8, 0.40, BLUE, 0.03), ("icon", "snow", 0.5, 0.62, 0.08, WHITE),
                            ("text", "GLETSCHERWÜRFEL", 0.5, 0.45, 0.055, WHITE, "black", "c", 0.74), ("text", "Eiswürfel 2 kg", 0.5, 0.20, 0.05, BLUE, "bold", "c", 0.8)], 0.7)
L("ext_wash_can", 180, 170, [("fill", (0.92, 0.95, 0.98)), ("rect", 0, 0.62, 1, 0.38, BLUE), ("text", "SCHEIBENKLAR", 0.5, 0.80, 0.15, WHITE, "black", "c", 0.9),
                             ("icon", "snow", 0.2, 0.36, 0.14, BLUE), ("text", "−20 °C", 0.62, 0.38, 0.22, BLUE, "black", "c", 0.6), ("text", "Winter · 5 Liter", 0.5, 0.10, 0.10, BLACK, "bold", "c", 0.9)])
L("ext_wash_carton", 380, 300, [("fill", (0.62, 0.48, 0.30)), ("rect", 0.08, 0.30, 0.84, 0.46, (0.92, 0.95, 0.98)), ("rect", 0.08, 0.60, 0.84, 0.16, BLUE),
                                ("text", "SCHEIBENKLAR", 0.5, 0.68, 0.09, WHITE, "black", "c", 0.78), ("text", "Scheibenfrostschutz −20 °C", 0.5, 0.48, 0.055, BLUE, "bold", "c", 0.78),
                                ("text", "4 × 5 L", 0.5, 0.37, 0.06, BLACK, "black", "c", 0.5), ("icon", "arrow", 0.12, 0.14, 0.07, (0.25, 0.17, 0.1)),
                                ("text", "Nicht stürzen", 0.60, 0.13, 0.05, (0.25, 0.17, 0.1), "bold", "c", 0.6)], 0.1)
L("ext_wash_price", 320, 240, [("fill", YEL), ("rect", 0, 0.76, 1, 0.24, RED), ("text", "AKTION", 0.5, 0.88, 0.15, WHITE, "black", "c", 0.9),
                               ("text", "Scheibenklar −20 °C  5 L", 0.5, 0.62, 0.085, BLACK, "bold", "c", 0.92), ("text", "9.90", 0.56, 0.30, 0.34, RED, "black", "c", 0.66),
                               ("text", "CHF", 0.13, 0.40, 0.09, BLACK, "bold", "c", 0.2), ("text", "statt 12.90", 0.5, 0.07, 0.06, BLACK, "regular", "c", 0.8)])


def _bundle(at, seed):
    """Firewood bundle: split logs held by two straps."""
    rng = np.random.default_rng(seed)
    bark = M("WoodPallet")
    x, y, z = at
    for dx, dz in ((-0.09, 0.05), (0.0, 0.05), (0.09, 0.05), (-0.045, 0.125), (0.045, 0.125), (0.0, 0.20), (-0.10, 0.13), (0.10, 0.13)):
        T.cyl(0.046 + rng.uniform(-0.006, 0.004), 0.33 + rng.uniform(-0.02, 0.02), (x + dx, y + rng.uniform(-0.012, 0.012), z + dz), bark, seg=7, axis='y', bevel=0.004,
              rot=(0, rng.uniform(0, 50), 0), name="log")
    for dy in (-0.09, 0.09):
        T.tube([(x - 0.15, y + dy, z + 0.0), (x - 0.155, y + dy, z + 0.13), (x - 0.06, y + dy, z + 0.235), (x + 0.06, y + dy, z + 0.235), (x + 0.155, y + dy, z + 0.13), (x + 0.15, y + dy, z)],
               0.004, (0, 0, 0), M("PlasticYellow"), seg=4, smooth=2, name="strap")


@asset("display_rack_outdoor", "exterior", "Outdoor sales rack: firewood bundles, charcoal, kindling", dims=(1.30, 0.50, 1.72), tol=0.06, collider="box",
       budget=14000, maxmats=14, notes="replaces the six Firewood cubes under the shop window at (-3.65, 0, -6.4); back to the wall")
def display_rack_outdoor():
    steel, zinc = M("PaintAnthracite"), M("ZincShelf")
    for sx in (-0.63, 0.63):
        for sy in (-0.22, 0.22):
            T.box((0.04, 0.04, 1.46), (sx, sy, 0.73), steel, bevel=0.004, name="post")
            T.box((0.06, 0.06, 0.012), (sx, sy, 0.006), M("PlasticBlack"), bevel=0.003)
        for z in (0.16, 0.66, 1.10):
            T.box((0.03, 0.44, 0.04), (sx, 0, z - 0.02), steel, bevel=0.004)
    for z in (0.16, 0.66, 1.10):
        T.box((1.24, 0.46, 0.012), (0, 0, z + 0.006), zinc, bevel=0.003, name="shelf")
        T.box((1.24, 0.012, 0.05), (0, -0.236, z + 0.015), steel, bevel=0.003, name="shelf_lip")
    T.box((1.30, 0.03, 0.24), (0, -0.22, 1.60), M("PaintGreen"), bevel=0.004, name="header")
    lab("ext_rack_header", 1.27, 0.236, (0, -0.2355, 1.60))
    for sx in (-0.5, 0.5):
        T.tube([(sx, 0.22, 0.3), (-sx, 0.22, 1.3)], 0.008, (0, 0, 0), steel, seg=6, smooth=0, name="brace")
    for i in range(3):
        _bundle((-0.40 + i * 0.40, 0.0, 0.172), 10 + i)
    _bundle((-0.20, 0.0, 0.41), 20)
    T.box((0.21, 0.004, 0.115), (0.33, -0.262, 0.115), M("PlasticYellow"), bevel=0.001)
    lab("ext_wood_tag", 0.20, 0.11, (0.33, -0.2645, 0.115))
    m, r = LP.use("ext_bag_charcoal")
    for i in range(3):
        T.soft((0.30, 0.42, 0.13), (-0.42 + i * 0.33, 0.0 + (i % 2) * 0.03, 0.885), m, puff=0.55, wrinkle=0.006, seed=30 + i, res=9, pinch=0.8, rot=(86, 0, (-4, 3, -2)[i]),
               uvrect=r, name="charcoal_bag")
    m, r = LP.use("ext_bag_kindling")
    for i in range(2):
        T.soft((0.27, 0.36, 0.14), (-0.42 + i * 0.30, 0.02, 1.295), m, puff=0.5, wrinkle=0.005, seed=40 + i, res=9, pinch=0.75, rot=(88, 0, (5, -3)[i]), uvrect=r, name="kindling_bag")
    m, r = LP.use("ext_firelighter")
    for i in range(5):
        T.mapped_box((0.17, 0.11, 0.07), (0.27 + (i % 2) * 0.19, -0.10 + (i // 4) * 0.02, 1.147 + (i // 2) * 0.071), m, dict(front=r), rot=(0, 0, (2, -3, 0, 4, -2)[i]), name="firelighter")


def _gas_bottle(at, color):
    x, y, z = at
    T.lathe([(0, 0.02), (0.10, 0.02), (0.148, 0.05), (0.15, 0.42), (0.138, 0.48), (0.095, 0.525), (0.04, 0.54), (0, 0.54)], (x, y, z), color, seg=18, name="bottle")
    T.lathe([(0.105, 0.0), (0.112, 0.0), (0.112, 0.05), (0.105, 0.05), (0.105, 0.0)], (x, y, z), M("SteelDark"), seg=18, name="foot_ring")
    T.lathe([(0.088, 0.50), (0.095, 0.50), (0.095, 0.62), (0.088, 0.62), (0.088, 0.50)], (x, y, z), color, seg=18, name="collar")
    T.cyl(0.02, 0.06, (x, y, z + 0.565), M("Brass"), seg=10, bevel=0.003, name="valve")
    T.cyl(0.03, 0.012, (x, y, z + 0.60), M("PlasticBlack"), seg=10, bevel=0.003, name="handwheel")


@asset("gas_bottle_cage", "exterior", "Propane exchange cage with cylinders, lockable door and warning signs", dims=(1.30, 0.76, 1.86), tol=0.06,
       collider="box", budget=24000, maxmats=16, interact="left door opens (part door, hinge on the left post, 110 deg); padlocked - key at the till",
       notes="replaces the grey GasBottleCage cube at (-9.0, 0, -9), back against the shop side wall")
def gas_bottle_cage():
    frame = M("PaintAnthracite")
    bar = M("ZincShelf")
    W, D, H = 1.26, 0.66, 1.74
    for sx in (-1, 0, 1):
        for sy in (-1, 1):
            if sx == 0 and sy == 1:
                continue
            T.box((0.04, 0.04, H), (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), H / 2 + 0.04), frame, bevel=0.004, name="post")
            T.box((0.07, 0.07, 0.04), (sx * (W / 2 - 0.02), sy * (D / 2 - 0.02), 0.02), M("PlasticBlack"), bevel=0.006, name="foot")
    for z in (0.10, 0.94, H + 0.02):
        T.frame((W, D), 0.04, 0.04, (0, 0, z), frame, bevel=0.004, rot=(90, 0, 0), name="ring")
    for z in (0.125, 0.965):
        T.box((W - 0.06, D - 0.06, 0.006), (0, 0, z), bar, bevel=0.001, name="deck")
    T.box((W + 0.08, D + 0.10, 0.02), (0, -0.01, H + 0.075), bar, bevel=0.004, rot=(4, 0, 0), name="roof")
    # mesh: back, sides, right front half
    T.grille(W - 0.08, H - 0.12, 26, (0, D / 2 - 0.02, H / 2 + 0.06), bar, depth=0.006, slat=0.006, vertical=True, name="mesh")
    for sx in (-1, 1):
        T.grille(D - 0.08, H - 0.12, 13, (sx * (W / 2 - 0.02), 0, H / 2 + 0.06), bar, depth=0.006, slat=0.006, vertical=True, rot=(0, 0, 90), name="mesh")
        for z in (0.52, 1.35):
            T.box((0.008, D - 0.08, 0.02), (sx * (W / 2 - 0.02), 0, z), bar, bevel=0.001)
    for z in (0.52, 1.35):
        T.box((W - 0.08, 0.008, 0.02), (0, D / 2 - 0.02, z), bar, bevel=0.001)
    hw = W / 2 - 0.04
    T.grille(hw - 0.02, H - 0.12, 12, (W / 4, -D / 2 + 0.02, H / 2 + 0.06), bar, depth=0.006, slat=0.006, vertical=True, name="mesh")
    for z in (0.52, 1.35):
        T.box((hw, 0.008, 0.02), (W / 4, -D / 2 + 0.02, z), bar, bevel=0.001)
    T.box((0.50, 0.006, 0.36), (W / 4, -D / 2 + 0.012, 1.42), M("PaintWhite"), bevel=0.002, name="sign_plate")
    lab("ext_gas_warn", 0.49, 0.35, (W / 4, -D / 2 + 0.0085, 1.42))
    T.box((0.50, 0.006, 0.18), (W / 4, -D / 2 + 0.012, 0.70), M("PaintBlue"), bevel=0.002)
    lab("ext_gas_brand", 0.49, 0.175, (W / 4, -D / 2 + 0.0085, 0.70))
    # door (left half)
    hx = -W / 2 + 0.045
    T.part("door", (hx, -D / 2 + 0.02, 0), (0, 0, 1), angle=-110)
    dc = (-W / 4 - 0.005, -D / 2 + 0.02, H / 2 + 0.06)
    T.frame((hw - 0.015, H - 0.10), 0.03, 0.03, dc, frame, bevel=0.004, part="door", name="door_frame")
    T.grille(hw - 0.075, H - 0.16, 11, dc, bar, depth=0.006, slat=0.006, vertical=True, part="door", name="door_mesh")
    for z in (0.52, 0.94, 1.35):
        T.box((hw - 0.07, 0.008, 0.02), (dc[0], dc[1], z), bar, bevel=0.001, part="door")
    for z in (0.35, 1.55):
        T.cyl(0.012, 0.07, (hx - 0.012, -D / 2 + 0.005, z), frame, seg=8, bevel=0.002, part="door", name="hinge")
    T.box((0.10, 0.008, 0.06), (-0.035, -D / 2 + 0.0, 0.98), frame, bevel=0.002, part="door", name="hasp")
    T.box((0.045, 0.02, 0.04), (-0.02, -D / 2 - 0.016, 0.95), M("Brass"), bevel=0.005, part="door", name="padlock")
    T.torus(0.014, 0.0035, (-0.02, -D / 2 - 0.016, 0.975), M("Chrome"), seg=10, rseg=5, rot=(90, 0, 0), arc=180, part="door", name="shackle")
    # cylinders
    grey, red = M.paint("ExteriorGasGrey", (0.50, 0.53, 0.55)), M.paint("ExteriorGasRed", (0.60, 0.10, 0.08))
    for i, (lvl, x, y, c) in enumerate(((0, -0.40, 0.10, grey), (0, -0.07, 0.12, grey), (0, 0.28, 0.08, red), (0, -0.25, -0.16, grey), (1, -0.38, 0.10, grey), (1, 0.30, 0.10, grey),
                                        (1, -0.03, 0.12, red))):
        _gas_bottle((x, y, 0.128 if lvl == 0 else 0.968), c)


@asset("ice_chest", "exterior", "Outdoor ice-bag freezer chest with hinged lid", dims=(1.25, 0.77, 0.98), tol=0.06, collider="box", budget=9000, maxmats=14,
       interact="lid opens upwards (part lid, hinge at the rear top edge, 70 deg); ice bags inside",
       notes="replaces the IceChest cube at (-6.5, 0, -6.3); back to the shop front")
def ice_chest():
    white, liner = M("PaintWhite"), M("PlasticWhite")
    W, D = 1.25, 0.70
    T.box((W - 0.06, D - 0.06, 0.10), (0, 0, 0.05), M("PaintAnthracite"), bevel=0.004, name="plinth")
    T.grille(0.40, 0.06, 6, (0.35, -D / 2 + 0.028, 0.05), M("PlasticDark"), depth=0.006)
    for sy, d in ((-1, 0.05), (1, 0.05)):
        T.box((W, d, 0.78), (0, sy * (D / 2 - d / 2), 0.49), white, bevel=0.008, seg=2, name="wall")
    for sx in (-1, 1):
        T.box((0.05, D - 0.1, 0.78), (sx * (W / 2 - 0.025), 0, 0.49), white, bevel=0.004, name="wall")
    T.box((W - 0.1, D - 0.1, 0.05), (0, 0, 0.125), white, bevel=0.002, name="floor")
    T.box((W - 0.1, D - 0.1, 0.004), (0, 0, 0.30), liner, bevel=0.001, name="liner_floor")
    T.frame((W - 0.02, D - 0.02), 0.045, 0.012, (0, 0, 0.884), M("Rubber"), bevel=0.003, rot=(90, 0, 0), name="gasket")
    lab("ext_ice_front", 1.20, 0.5625, (0, -D / 2 - 0.0008, 0.50))
    T.grille(0.30, 0.25, 9, (W / 2 + 0.002, 0.05, 0.36), M("PlasticDark"), depth=0.006, rot=(0, 0, 90))
    T.box((0.06, 0.012, 0.04), (0.42, -D / 2 - 0.006, 0.83), M("PlasticBlack"), bevel=0.003)
    T.box((0.03, 0.004, 0.012), (0.42, -D / 2 - 0.013, 0.83), M("LedGreen"), bevel=0.001)
    # ice bags
    m, r = LP.use("ext_ice_bag")
    rng = np.random.default_rng(6)
    for i in range(7):
        T.soft((0.24, 0.32, 0.10), (-0.42 + (i % 4) * 0.28, -0.13 + (i // 4) * 0.28 + rng.uniform(-0.02, 0.02), 0.36 + (i // 4) * 0.02 + (0.09 if i == 5 else 0)), m,
               puff=0.7, wrinkle=0.012, seed=50 + i, res=8, pinch=0.85, rot=(rng.uniform(-6, 6), rng.uniform(-6, 6), rng.uniform(-12, 12)), uvrect=r, name="ice_bag")
    # lid
    T.part("lid", (0, D / 2, 0.89), (1, 0, 0), angle=-70)
    T.box((W + 0.01, D + 0.01, 0.075), (0, 0, 0.93), white, bevel=0.014, seg=3, part="lid", name="lid")
    T.box((W - 0.12, D - 0.12, 0.02), (0, 0, 0.885), liner, bevel=0.004, part="lid", name="lid_liner")
    T.tube([(-0.25, -D / 2 - 0.005, 0.925), (-0.25, -D / 2 - 0.04, 0.925), (0.25, -D / 2 - 0.04, 0.925), (0.25, -D / 2 - 0.005, 0.925)], 0.009, (0, 0, 0), M("Chrome"),
           seg=8, smooth=0, part="lid", name="handle")
    for sx in (-0.4, 0.4):
        T.cyl(0.012, 0.10, (sx, D / 2 + 0.006, 0.895), M("SteelDark"), seg=8, axis='x', bevel=0.002, name="hinge")
    T.box((0.05, 0.008, 0.07), (0.50, -D / 2 - 0.008, 0.90), M("SteelBrushed"), bevel=0.002, part="lid", name="hasp")


def _jerrycan(at, rot=0):
    mk = T.mark()
    blue = M.plastic("ExteriorWashBlue", (0.20, 0.45, 0.78), rough=0.35)
    T.box((0.185, 0.135, 0.235), (0, 0, 0.1175), blue, bevel=0.022, seg=2, name="can")
    T.box((0.10, 0.13, 0.05), (-0.035, 0, 0.255), blue, bevel=0.02, seg=2, name="can_shoulder")
    T.tube([(-0.075, 0, 0.245), (-0.07, 0, 0.292), (0.0, 0, 0.297), (0.03, 0, 0.26)], 0.011, (0, 0, 0), blue, seg=6, smooth=3, name="can_handle")
    T.cyl(0.021, 0.03, (0.06, 0, 0.25), M("PlasticWhite"), seg=10, bevel=0.003, name="cap")
    lab("ext_wash_can", 0.15, 0.142, (0, -0.0682, 0.115))
    T.move(T.since(mk), by=at, rot=(0, 0, rot))


@asset("screenwash_pallet", "exterior", "Pallet display of screen-wash canisters with offer sign", dims=(1.20, 0.80, 1.52), tol=0.06, collider="box",
       budget=14000, maxmats=14, notes="new: on the forecourt beside the entrance, about (3.2, 0, -6.2)")
def screenwash_pallet():
    wood = M("WoodPallet")
    for y in (-0.35, 0, 0.35):
        T.box((1.20, 0.10, 0.022), (0, y, 0.011), wood, bevel=0.003, name="bottom_board")
        for x in (-0.5275, 0, 0.5275):
            T.box((0.145, 0.10, 0.078), (x, y, 0.061), wood, bevel=0.004, name="block")
    for x in (-0.5275, 0, 0.5275):
        T.box((0.145, 0.80, 0.022), (x, 0, 0.111), wood, bevel=0.003, name="stringer")
    for k in range(7):
        T.box((1.20, 0.098 if k % 3 else 0.14, 0.022), (0, -0.33 + k * 0.11, 0.133), wood, bevel=0.003, name="top_board")
    m, r = LP.use("ext_wash_carton")
    rng = np.random.default_rng(8)
    for lvl in range(2):
        for i in range(3):
            for j in range(2):
                if lvl == 1 and i == 2 and j == 0:
                    continue
                T.mapped_box((0.385, 0.385, 0.31), (-0.395 + i * 0.395 + rng.uniform(-0.004, 0.004), -0.20 + j * 0.395, 0.30 + lvl * 0.312), m,
                             dict(front=r, back=r, left=r, right=r, top=LP.sub(r, 0.02, 0.02, 0.07, 0.07), bottom=LP.sub(r, 0.02, 0.02, 0.07, 0.07)),
                             bevel=0.004, rot=(0, 0, rng.uniform(-1.5, 1.5)), name="carton")
                T.box((0.386, 0.05, 0.002), (-0.395 + i * 0.395, -0.20 + j * 0.395, 0.456 + lvl * 0.312), M("TapeBrown"), bevel=0, name="tape")
    # loose canisters where a carton was sold, and on top
    for k, (x, y, a) in enumerate(((0.31, -0.27, 0), (0.50, -0.26, 4), (0.32, -0.12, -3))):
        _jerrycan((x, y, 0.457), a)
    for k, (x, y, a) in enumerate(((-0.45, -0.28, 2), (-0.25, -0.27, -4), (-0.05, -0.28, 0), (-0.42, -0.10, 90))):
        _jerrycan((x, y, 0.769), a)
    T.box((0.03, 0.03, 0.75), (0.45, 0.30, 1.13), M("WoodPine"), bevel=0.003, name="sign_stick")
    T.box((0.42, 0.012, 0.32), (0.40, 0.282, 1.36), M("PaintWhite"), bevel=0.003, name="sign_board")
    lab("ext_wash_price", 0.40, 0.30, (0.40, 0.2755, 1.36))


# ================================================================================================ signs and small forecourt items

L("ext_sign_p", 256, 256, [("fill", (0.05, 0.22, 0.62)), ("rect", 0.03, 0.03, 0.94, 0.94, WHITE, 0.08), ("rect", 0.055, 0.055, 0.89, 0.89, (0.05, 0.22, 0.62), 0.06),
                           ("text", "P", 0.5, 0.5, 0.62, WHITE, "black", "c", 0.7)], 0.5)
L("ext_sign_p_sub", 256, 120, [("fill", WHITE), ("rect", 0.02, 0.04, 0.96, 0.92, BLACK, 0.08), ("rect", 0.035, 0.07, 0.93, 0.86, WHITE, 0.06),
                               ("text", "Nur für Kunden", 0.5, 0.68, 0.20, BLACK, "bold", "c", 0.86), ("text", "max. 30 Min.", 0.5, 0.32, 0.20, BLACK, "bold", "c", 0.86)], 0.5)
L("ext_sign_walk", 300, 400, [("fill", WHITE), ("rect", 0.02, 0.015, 0.96, 0.97, BLACK, 0.04), ("rect", 0.04, 0.03, 0.92, 0.94, WHITE, 0.03),
                              ("circle", 0.5, 0.66, 0.26, RED), ("circle", 0.5, 0.66, 0.20, WHITE), ("text", "10", 0.5, 0.66, 0.20, BLACK, "black", "c", 0.4),
                              ("text", "Schritttempo", 0.5, 0.28, 0.085, BLACK, "black", "c", 0.84), ("text", "Tankstellenareal", 0.5, 0.15, 0.055, BLACK, "bold", "c", 0.84)], 0.5)
_a = 300 / 640
L("ext_sign_warn", 300, 640, [("fill", (0.95, 0.95, 0.93)), ("rect", 0, 0.93, 1, 0.07, G), ("text", "SICHERHEIT AN DER SÄULE", 0.5, 0.965, 0.026, WHITE, "black", "c", 0.92),
                              ("circle", 0.5, 0.78, 0.105, BLUE)] + key_icon(0.5, 0.78, 0.105, _a) +
  [("text", "Motor abstellen", 0.5, 0.645, 0.034, BLACK, "black", "c", 0.9), ("text", "Arrêter le moteur", 0.5, 0.608, 0.02, (0.3, 0.3, 0.3), "regular", "c", 0.9)] +
  prohibit(0.5, 0.475, 0.105, _a, cigarette(0.5, 0.475, 0.09, _a)) +
  [("text", "Rauchen verboten", 0.5, 0.34, 0.034, BLACK, "black", "c", 0.9), ("text", "Défense de fumer", 0.5, 0.303, 0.02, (0.3, 0.3, 0.3), "regular", "c", 0.9)] +
  prohibit(0.5, 0.17, 0.105, _a, phone(0.5, 0.17, 0.10, _a)) +
  [("text", "Kein Mobiltelefon", 0.5, 0.036, 0.03, BLACK, "black", "c", 0.9)], 0.4)


def _sign_post(h, mat="ZincShelf"):
    T.cyl(0.045, 0.10, (0, 0.02, 0.05), M("Concrete"), seg=14, bevel=0.008, name="footing")
    T.cyl(0.03, h, (0, 0.02, h / 2), M(mat), seg=14, bevel=0.003, name="post")
    T.cyl(0.033, 0.02, (0, 0.02, h - 0.004), M("PlasticBlack"), seg=14, bevel=0.006, name="cap")


def _plate(w, h, z, lid, radius=0.03):
    T.rbox((w, 0.004, h), (0, -0.022, z), M("Aluminium"), radius=radius, bevel=0.001, name="plate")
    lab(lid, w - 0.006, h - 0.006, (0, -0.0245, z))
    for dz in (-h * 0.28, h * 0.28):
        T.box((0.10, 0.03, 0.03), (0, -0.006, z + dz), M("ZincShelf"), bevel=0.004, name="rail")
        T.tube([(-0.035, -0.0, z + dz), (-0.035, 0.05, z + dz), (0.0, 0.058, z + dz), (0.035, 0.05, z + dz), (0.035, 0.0, z + dz)], 0.005, (0, 0, 0), M("ZincShelf"),
               seg=5, smooth=2, name="clamp")


@asset("parking_sign", "exterior", "Customer parking sign on a post", dims=(0.50, 0.09, 2.45), tol=0.1, collider="box", budget=3500,
       notes="at the head of the parking bays in front of the shop (x -12 .. -1.6, z -3.2), facing the forecourt")
def parking_sign():
    _sign_post(2.45)
    _plate(0.50, 0.50, 2.15, "ext_sign_p")
    _plate(0.50, 0.235, 1.76, "ext_sign_p_sub", 0.02)


@asset("sign_schritttempo", "exterior", "Walking-pace sign for the station area", dims=(0.60, 0.09, 2.35), tol=0.1, collider="box", budget=2500,
       notes="at the driveway entrance, facing arriving cars")
def sign_schritttempo():
    _sign_post(2.35)
    _plate(0.60, 0.80, 1.90, "ext_sign_walk")


@asset("sign_warning_set", "exterior", "Pump safety sign: engine off, no smoking, no phone", dims=(0.42, 0.022, 0.90), wall=True, collider="none", budget=1800,
       tol=0.12, notes="wall / column mounted, bottom edge at 1.25 m; one per canopy column facing the lane")
def sign_warning_set():
    for z in (0.12, 0.45, 0.78):
        T.box((0.40, 0.014, 0.05), (0, -0.007, z), M("ZincShelf"), bevel=0.002, name="rail")
    T.box((0.38, 0.012, 0.86), (0, -0.007, 0.45), M("PaintGrey"), bevel=0.001, name="backing")
    T.rbox((0.42, 0.006, 0.90), (0, -0.017, 0.45), M("Aluminium"), radius=0.025, bevel=0.001, name="plate")
    lab("ext_sign_warn", 0.414, 0.884, (0, -0.0205, 0.45))
    for sx in (-0.18, 0.18):
        for z in (0.035, 0.865):
            T.cyl(0.008, 0.005, (sx, -0.0215, z), M("Chrome"), seg=10, axis='y', bevel=0.0015, name="screw")


@asset("traffic_cone", "exterior", "Traffic cone with reflective sleeve", dims=(0.28, 0.28, 0.50), collider="box", budget=1500,
       notes="movable dressing: blocked pump lane, wet floor at the entrance")
def traffic_cone():
    orange = M.plastic("ExteriorConeOrange", (0.90, 0.28, 0.04), rough=0.45)
    T.rbox((0.28, 0.028, 0.28), (0, 0, 0.014), M("Rubber"), radius=0.035, bevel=0.004, rot=(90, 0, 0), name="base")
    T.lathe([(0.105, 0.026), (0.115, 0.03), (0.105, 0.045), (0.079, 0.20), (0.0785, 0.20)], (0, 0, 0), orange, seg=20, name="cone_low")
    T.lathe([(0.0795, 0.20), (0.058, 0.33), (0.0575, 0.33)], (0, 0, 0), M.gloss("ExteriorReflexWhite", (0.92, 0.92, 0.90)), seg=20, name="sleeve")
    T.lathe([(0.0575, 0.33), (0.032, 0.485), (0.028, 0.50), (0.020, 0.50), (0.020, 0.47), (0, 0.47)], (0, 0, 0), orange, seg=20, name="cone_top")
    T.lathe([(0, 0.027), (0.104, 0.027), (0.104, 0.026)], (0, 0, 0), M("Rubber"), seg=20, name="under")


@asset("drain_channel", "exterior", "Linear drain channel with cast-iron slotted grate, 1 m piece", dims=(1.0, 0.16, 0.03), tol=0.1, collider="none", budget=3000,
       notes="lay end to end across the forecourt in front of the shop (z about -6.0) and along the island lanes; sink 2.5 cm into the slab or leave proud")
def drain_channel():
    iron = M("CastIron")
    for sy in (-1, 1):
        T.box((1.0, 0.02, 0.03), (0, sy * 0.07, 0.015), M("ZincShelf"), bevel=0.003, name="edge_rail")
    T.box((1.0, 0.12, 0.004), (0, 0, 0.004), M("ScreenOff"), bevel=0, name="channel")
    for sy in (-0.054, 0, 0.054):
        T.box((0.996, 0.012, 0.022), (0, sy, 0.016), iron, bevel=0.002, seg=1, name="long_bar")
    for i in range(20):
        T.box((0.022, 0.118, 0.02), (-0.475 + i * 0.05, 0, 0.0165), iron, bevel=0.003, seg=1, name="cross_bar")
    for sx in (-0.25, 0.25):
        T.box((0.05, 0.118, 0.022), (sx, 0, 0.0165), iron, bevel=0.003, name="lock_bar")
        bolt((sx, 0, 0.028), 0.009, mat="SteelDark")


@asset("manhole_cover", "exterior", "Round cast-iron manhole cover with frame", dims=(0.72, 0.72, 0.025), tol=0.1, collider="none", budget=5000,
       notes="tank filler / sewer cover in the forecourt slab; several around the islands (fuel tank lids) and one behind the shop")
def manhole_cover():
    iron = M("CastIron")
    T.lathe([(0.36, 0.0), (0.36, 0.022), (0.315, 0.025), (0.312, 0.012), (0.305, 0.012), (0.305, 0.0), (0.36, 0.0)], (0, 0, 0),
            M.paint("ExteriorIronRust", (0.20, 0.17, 0.15), rough=0.8), seg=36, name="frame")
    T.lathe([(0, 0.004), (0.308, 0.004), (0.308, 0.019), (0.302, 0.021), (0, 0.022)], (0, 0, 0), iron, seg=36, name="cover")
    T.torus(0.265, 0.006, (0, 0, 0.0215), iron, seg=36, rseg=5, name="ring")
    T.torus(0.085, 0.006, (0, 0, 0.0215), iron, seg=20, rseg=5, name="ring")
    for ring, n in ((0.12, 8), (0.165, 12), (0.21, 16), (0.245, 20)):
        for k in range(n):
            a = 2 * math.pi * (k + 0.5 * (n % 3)) / n
            T.box((0.030, 0.016, 0.006), (ring * math.cos(a), ring * math.sin(a), 0.0235), iron, bevel=0.002, seg=1, rot=(0, 0, math.degrees(a) + 90), name="stud")
    for k in range(4):
        a = math.radians(45 + k * 90)
        T.box((0.05, 0.012, 0.005), (0.04 * math.cos(a), 0.04 * math.sin(a), 0.0235), iron, bevel=0.002, seg=1, rot=(0, 0, math.degrees(a)), name="stud")
    for sx in (-1, 1):
        T.box((0.045, 0.018, 0.004), (sx * 0.285, 0, 0.0215), M("ScreenOff"), bevel=0.001, name="pick_hole")


@asset("kerb_stone", "exterior", "Granite kerb stone, 1 m piece on a concrete haunch", dims=(1.0, 0.22, 0.25), tol=0.1, collider="box", budget=800,
       notes="front (-Y) is the road side with the rounded arris; edges of the forecourt slab, planting beds and the pavement; butt pieces end to end")
def kerb_stone():
    granite = M.paint("ExteriorGranite", (0.60, 0.60, 0.62), rough=0.75, nstr=0.8)
    prof = [(-0.075, 0.0), (0.075, 0.0), (0.075, 0.25), (-0.035, 0.25), (-0.058, 0.243), (-0.070, 0.225)]
    T.extrude(prof, 0.992, (0, 0, 0), granite, bevel=0.004, rot=(0, 0, 90), name="stone")
    for sx in (-1, 1):
        T.box((0.006, 0.13, 0.225), (sx * 0.497, 0, 0.115), M.paint("ExteriorMortar", (0.42, 0.41, 0.39), rough=0.9), bevel=0.001, name="joint")
    T.extrude([(-0.075, 0.0), (0.145, 0.0), (0.145, 0.05), (0.075, 0.13), (-0.075, 0.13)], 1.0, (0, 0, 0), M("Concrete"), bevel=0.006, rot=(0, 0, 90), name="haunch")


@asset("wheel_stop", "exterior", "Rubber parking wheel stop with reflective inlays", dims=(1.80, 0.15, 0.10), tol=0.1, collider="box", budget=2500,
       notes="one per parking bay in front of the shop window (bays at x -12 + i * 2.6, z about -6.0)")
def wheel_stop():
    rub = M("Rubber")
    prof = [(-0.075, 0.0), (0.075, 0.0), (0.075, 0.035), (0.04, 0.095), (-0.04, 0.10), (-0.075, 0.035)]
    T.extrude(prof, 1.72, (0, 0, 0), rub, bevel=0.006, rot=(0, 0, 90), name="body")
    for sx in (-1, 1):
        T.extrude([(-0.075, 0.0), (0.075, 0.0), (0.06, 0.04), (0.0, 0.07), (-0.06, 0.04)], 0.04, (sx * 0.88, 0, 0), rub, bevel=0.006, rot=(0, 0, 90), name="end")
    yel = M.gloss("ExteriorReflexYellow", (0.95, 0.75, 0.08))
    for i in range(5):
        x = -0.68 + i * 0.34
        T.box((0.20, 0.004, 0.058), (x, -0.0585, 0.066), yel, bevel=0.001, rot=(-30.3, 0, 0), name="reflector")
        T.box((0.20, 0.004, 0.058), (x, 0.0585, 0.066), yel, bevel=0.001, rot=(30.3, 0, 0), name="reflector")
    for x in (-0.51, 0.0, 0.51):
        T.cyl(0.022, 0.006, (x, 0, 0.0985), M("ScreenOff"), seg=12, bevel=0.001, name="bolt_recess")
        T.cyl(0.011, 0.008, (x, 0, 0.099), M("SteelDark"), seg=6, bevel=0.002, name="bolt")


@asset("bicycle_stand", "exterior", "Bicycle stand: three hoops on ground rails, forgotten cable lock", dims=(1.50, 0.80, 0.82), tol=0.08, collider="compound",
       budget=5000, notes="new: at the left end of the shop front, about (-7.6, 0, -6.2), hoops across the wall")
def bicycle_stand():
    zinc = M("ZincShelf")
    for sy in (-0.36, 0.36):
        T.box((1.50, 0.06, 0.012), (0, sy, 0.006), zinc, bevel=0.003, name="rail")
        for x in (-0.68, 0.0, 0.68):
            bolt((x + 0.06, sy, 0.014), 0.009)
    for x in (-0.60, 0.0, 0.60):
        T.tube([(x, -0.36, 0.01), (x, -0.36, 0.66), (x, -0.32, 0.76), (x, -0.22, 0.80), (x, 0.22, 0.80), (x, 0.32, 0.76), (x, 0.36, 0.66), (x, 0.36, 0.01)], 0.024, (0, 0, 0),
               zinc, seg=10, smooth=3, name="hoop")
        T.tube([(x, -0.36, 0.38), (x, 0.36, 0.38)], 0.016, (0, 0, 0), zinc, seg=8, smooth=0, name="crossbar")
        for sy in (-0.36, 0.36):
            T.cyl(0.04, 0.012, (x, sy, 0.018), zinc, seg=12, bevel=0.003, name="flange")
        T.collider((x, 0, 0.41), (0.06, 0.78, 0.82))
    lock = M.plastic("ExteriorLockBlue", (0.08, 0.20, 0.50), rough=0.35)
    T.tube([(0.60, 0.10, 0.80), (0.63, 0.12, 0.62), (0.66, 0.05, 0.45), (0.63, -0.04, 0.36), (0.585, 0.0, 0.42), (0.57, 0.06, 0.60), (0.60, 0.07, 0.80)], 0.007, (0, 0, 0), lock,
           seg=6, name="cable_lock")
    T.box((0.03, 0.05, 0.03), (0.60, 0.085, 0.826), M("PlasticBlack"), bevel=0.006, name="lock_body")


@asset("planter_box", "exterior", "Concrete planter trough with a boxwood shrub", dims=(1.0, 0.46, 0.98), tol=0.1, collider="box", budget=7000,
       notes="new: two beside the shop entrance at (+-1.9, 0, -6.4); cigarette ends in the soil")
def planter_box():
    conc = M("Concrete")
    W, D, H = 1.0, 0.42, 0.45
    T.box((W - 0.08, D - 0.08, 0.05), (0, 0, 0.055), conc, bevel=0.004, name="bottom")
    for sy in (-1, 1):
        T.box((W, 0.045, H - 0.03), (0, sy * (D / 2 - 0.0225), 0.03 + (H - 0.03) / 2), conc, bevel=0.008, seg=2, name="wall")
    for sx in (-1, 1):
        T.box((0.045, D - 0.08, H - 0.03), (sx * (W / 2 - 0.0225), 0, 0.03 + (H - 0.03) / 2), conc, bevel=0.004, name="wall")
        T.box((0.12, D - 0.04, 0.03), (sx * 0.36, 0, 0.015), conc, bevel=0.006, name="foot")
    T.box((W + 0.02, 0.012, 0.05), (0, -D / 2 - 0.004, H - 0.06), M("PaintGreen"), bevel=0.003, name="band")
    T.soft((W - 0.08, D - 0.08, 0.10), (0, 0, H - 0.07), M("Soil"), puff=0.5, wrinkle=0.012, seed=3, res=14, pinch=0.3, name="soil")
    leaf = M("Leaf")
    dark = M.paint("ExteriorLeafCore", (0.015, 0.05, 0.015), rough=0.9)
    mid = M.paint("ExteriorLeafMid", (0.05, 0.16, 0.05), rough=0.6, two_sided=True)
    rng = np.random.default_rng(12)
    blobs = [(-0.22, 0.0, 0.66, 0.25), (0.02, 0.01, 0.72, 0.27), (0.25, -0.01, 0.65, 0.24), (-0.08, 0.02, 0.56, 0.24), (0.14, 0.0, 0.55, 0.23)]
    for k, (x, y, z, r) in enumerate(blobs):
        prof = [(0, -r)] + [(r * math.cos(math.radians(a)) * (1 + 0.08 * math.sin(a * 0.31 + k)), r * math.sin(math.radians(a))) for a in range(-72, 73, 18)] + [(0, r)]
        T.lathe(prof, (x, y, z), dark, seg=12, scale=(0.9, 0.65, 0.8), rot=(rng.uniform(-10, 10), rng.uniform(-10, 10), rng.uniform(0, 90)), name="foliage")
        for i in range(120):
            a, b = rng.uniform(0, 2 * math.pi), rng.uniform(-0.5, 1.45)
            d = (math.cos(a) * math.cos(b), math.sin(a) * math.cos(b) * 0.72, math.sin(b) * 0.9)
            f = r * rng.uniform(0.86, 1.03)
            p = (x + d[0] * f, y + d[1] * f, z + d[2] * f)
            T.quad(0.06, 0.04, p, leaf if i % 3 else mid, (0, 0, 1, 1), rot=(rng.uniform(-70, 70), rng.uniform(-40, 40), math.degrees(a) + 90 + rng.uniform(-40, 40)), name="leaf")
    T.cyl(0.018, 0.14, (0.0, 0.0, 0.43), M("WoodWalnut"), seg=7, bevel=0.002, name="stem")
    for k in range(4):
        T.cyl(0.004, 0.024, (rng.uniform(-0.42, 0.42), -0.13 + rng.uniform(-0.03, 0.03), 0.417), M("Paper"), seg=6, axis='x', bevel=0.0005, rot=(0, rng.uniform(-10, 10), rng.uniform(0, 180)), name="butt")


# ================================================================================================ shop front and back of house

L("ext_door_strip", 600, 60, [("fill", (0.90, 0.92, 0.92)), ("stripes", 0.0, 0.0, 0.30, 1.0, 9, G, 0.012), ("stripes", 0.70, 0.0, 0.30, 1.0, 9, G, 0.012),
                              ("text", "AUTOMATISCHE TÜR", 0.5, 0.5, 0.42, G, "black", "c", 0.36)], 0.6)
L("ext_door_open", 300, 300, [("fill", G), ("rect", 0.04, 0.04, 0.92, 0.92, WHITE, 0.06), ("rect", 0.06, 0.06, 0.88, 0.88, G, 0.05),
                              ("text", "OFFEN", 0.5, 0.74, 0.17, WHITE, "black", "c", 0.8), ("text", "24 h", 0.5, 0.45, 0.24, YEL, "black", "c", 0.8),
                              ("text", "ouvert · aperto", 0.5, 0.17, 0.08, WHITE, "bold", "c", 0.8)], 0.6)
L("ext_door_rules", 260, 300, [("fill", WHITE)] + prohibit(0.27, 0.74, 0.20, 260 / 300, cigarette(0.27, 0.74, 0.17, 260 / 300)) +
  [("circle", 0.73, 0.74, 0.20, BLUE), ("icon", "arrow", 0.73, 0.74, 0.12, WHITE),
   ("text", "Videoüberwacht", 0.5, 0.38, 0.075, BLACK, "black", "c", 0.9), ("text", "Kein Bargeld im Tresor", 0.5, 0.24, 0.055, BLACK, "bold", "c", 0.9),
   ("text", "Alkohol ab 16 / 18 Jahren", 0.5, 0.11, 0.05, (0.3, 0.3, 0.3), "regular", "c", 0.9)], 0.6)
L("ext_night", 520, 110, [("fill", (0.05, 0.06, 0.08)), ("rect", 0.0, 0.0, 0.02, 1.0, YEL), ("text", "NACHTSCHALTER", 0.34, 0.60, 0.36, WHITE, "black", "c", 0.56),
                          ("text", "guichet de nuit", 0.34, 0.20, 0.17, GREY, "bold", "c", 0.5), ("text", "22 – 06 Uhr", 0.82, 0.50, 0.30, YEL, "black", "c", 0.30)], 0.5)
L("ext_night_info", 240, 160, [("fill", (0.93, 0.93, 0.90)), ("text", "Bitte Ware nennen,", 0.5, 0.80, 0.11, BLACK, "bold", "c", 0.9), ("text", "Geld in die Schublade", 0.5, 0.62, 0.11, BLACK, "bold", "c", 0.9),
                               ("icon", "arrow", 0.5, 0.36, 0.11, G), ("text", "Nur Karte oder passend bar", 0.5, 0.12, 0.085, RED, "bold", "c", 0.9)])
L("ext_bin_sticker", 360, 180, [("fill", WHITE), ("rect", 0, 0.70, 1, 0.30, G), ("text", "BETRIEBSKEHRICHT", 0.5, 0.85, 0.15, WHITE, "black", "c", 0.9),
                                ("text", "Rigiblick Tankstelle & Shop", 0.5, 0.52, 0.10, BLACK, "bold", "c", 0.9), ("text", "Leerung Di / Fr  ·  Deckel schliessen!", 0.5, 0.32, 0.085, BLACK, "regular", "c", 0.9),
                                ("barcode", 0.30, 0.03, 0.40, 0.20)])
L("ext_post", 300, 210, [("fill", (0.96, 0.96, 0.94)), ("rect", 0, 0.72, 1, 0.28, BLACK), ("text", "BRIEFE  ·  LETTRES", 0.5, 0.86, 0.13, YEL, "black", "c", 0.9),
                         ("rect", 0.06, 0.36, 0.22, 0.26, BLACK), ("poly", [(0.07, 0.61), (0.17, 0.47), (0.27, 0.61)], YEL), ("text", "Nächste Leerung", 0.64, 0.56, 0.085, BLACK, "bold", "c", 0.62),
                         ("text", "Mo – Fr  17:00", 0.64, 0.40, 0.11, BLACK, "black", "c", 0.62), ("text", "Sa  11:00", 0.64, 0.25, 0.09, BLACK, "bold", "c", 0.62),
                         ("text", "Dorfpost Merlischachen", 0.5, 0.08, 0.07, (0.3, 0.3, 0.3), "regular", "c", 0.9)])
L("ext_aed", 260, 260, [("fill", (0.05, 0.50, 0.25)), ("rect", 0.04, 0.04, 0.92, 0.92, WHITE, 0.05), ("rect", 0.06, 0.06, 0.88, 0.88, (0.05, 0.50, 0.25), 0.04),
                        ("icon", "heart", 0.5, 0.60, 0.22, WHITE), ("icon", "bolt", 0.5, 0.60, 0.14, (0.05, 0.50, 0.25)), ("text", "AED", 0.5, 0.22, 0.16, WHITE, "black", "c", 0.8)], 0.5)
L("ext_delivery", 320, 200, [("fill", (0.93, 0.93, 0.90)), ("rect", 0, 0.70, 1, 0.30, G), ("text", "ANLIEFERUNG", 0.5, 0.85, 0.15, WHITE, "black", "c", 0.9),
                             ("text", "Bitte läuten", 0.5, 0.52, 0.12, BLACK, "bold", "c", 0.9), ("text", "Kein Zutritt für Unbefugte", 0.5, 0.32, 0.085, RED, "bold", "c", 0.92),
                             ("text", "Notausgang freihalten", 0.5, 0.12, 0.085, BLACK, "bold", "c", 0.92)])
L("ext_intercom", 200, 140, [("fill", YEL), ("text", "HILFE ?", 0.5, 0.74, 0.22, BLACK, "black", "c", 0.9), ("text", "Taste drücken", 0.5, 0.44, 0.13, BLACK, "bold", "c", 0.9),
                             ("text", "Die Kasse meldet sich", 0.5, 0.20, 0.09, BLACK, "regular", "c", 0.9)])


@asset("wall_light_exterior", "exterior", "Exterior bulkhead wall light with guard", dims=(0.30, 0.125, 0.16), wall=True, collider="none", budget=2500,
       notes="mount at 2.4 m: beside the back door, over the gas cage, shop side walls; z = 0 is the bottom edge; add a point light 10 cm in front")
def wall_light_exterior():
    body = M("PaintAnthracite")
    T.rbox((0.30, 0.03, 0.16), (0, -0.015, 0.08), body, radius=0.03, bevel=0.003, name="base")
    T.rbox((0.25, 0.07, 0.115), (0, -0.062, 0.08), M("LightWarm"), radius=0.045, bevel=0.01, name="diffuser")
    T.frame((0.27, 0.135), 0.014, 0.045, (0, -0.05, 0.08), body, bevel=0.004, name="bezel")
    for i in range(6):
        x = -0.10 + i * 0.04
        T.tube([(x, -0.07, 0.016), (x, -0.108, 0.03), (x, -0.108, 0.13), (x, -0.07, 0.144)], 0.0035, (0, 0, 0), body, seg=5, smooth=2, name="guard")
    T.tube([(-0.125, -0.105, 0.08), (0.125, -0.105, 0.08)], 0.0035, (0, 0, 0), body, seg=5, smooth=0, name="guard")
    T.box((0.30, 0.10, 0.012), (0, -0.05, 0.154), body, bevel=0.004, name="hood")
    for sx in (-0.13, 0.13):
        T.cyl(0.006, 0.004, (sx, -0.031, 0.02), M("Chrome"), seg=8, axis='y', bevel=0.001, name="screw")
    T.tube([(0.11, -0.01, 0.01), (0.11, -0.01, 0.003)], 0.008, (0, 0, 0), M("PlasticGrey"), seg=6, smooth=0, name="gland")


@asset("sliding_door_set", "exterior", "Automatic sliding shop entrance: frame, operator box, two glass leaves, sensors", dims=(2.20, 0.31, 2.60), tol=0.08,
       collider="compound", budget=9000, maxmats=14,
       interact="leaf_left slides 0.95 m to -X, leaf_right 0.95 m to +X (clear opening 1.9 x 2.2 m); AutoDoor.leftPanel / rightPanel = the two parts",
       notes="fills the 2.18 x 2.6 m opening at (0, 0, -6.95); -Y is outside (station +Z): rotate 180 deg. The leaves run 4 cm outside the jambs and slide "
             "over the fixed glazing like the current AutoDoor (slide = 0.95). Motor box, sensors and stickers are part of the asset")
def sliding_door_set():
    alu, rub = M("Aluminium"), M("Rubber")
    for sx in (-1, 1):
        T.box((0.06, 0.12, 2.60), (sx * 1.07, 0.04, 1.30), alu, bevel=0.004, name="jamb")
    T.box((2.20, 0.20, 0.24), (0, 0.0, 2.36), alu, bevel=0.008, seg=2, name="operator_box")
    T.box((2.16, 0.004, 0.16), (0, -0.101, 2.36), M("PaintAnthracite"), bevel=0.001, name="service_cover")
    T.box((2.08, 0.05, 0.03), (0, 0.04, 2.585), alu, bevel=0.003, name="head")
    T.box((2.08, 0.012, 0.09), (0, 0.04, 2.525), M("GlassClear"), bevel=0, name="transom_glass")
    T.box((2.10, 0.14, 0.012), (0, 0.0, 0.006), M("SteelBrushed"), bevel=0.003, name="threshold")
    T.box((2.08, 0.012, 0.004), (0, -0.035, 0.013), M("SteelDark"), bevel=0.001, name="guide_rail")
    # sensors outside and inside, key switch
    for sy in (-1, 1):
        T.box((0.24, 0.05, 0.065), (0, sy * 0.122, 2.33), M("PlasticBlack"), bevel=0.012, seg=2, name="sensor")
        T.box((0.14, 0.006, 0.03), (0, sy * 0.146, 2.322), M("PlasticGlossBlack"), bevel=0.002, rot=(-20 * sy, 0, 0), name="sensor_lens")
        T.box((0.008, 0.004, 0.008), (0.09, sy * 0.148, 2.34), M("LedGreen"), bevel=0, name="sensor_led")
    T.cyl(0.016, 0.01, (1.07, -0.025, 1.25), M("Chrome"), seg=12, axis='y', bevel=0.002, name="key_switch")
    T.box((0.05, 0.008, 0.09), (1.07, -0.022, 1.25), M("SteelBrushed"), bevel=0.002)
    for name, sx in (("leaf_left", -1), ("leaf_right", 1)):
        cx = sx * 0.52
        T.part(name, (cx, -0.035, 0), slide=(sx * 0.95, 0, 0))
        T.frame((1.04, 2.19), 0.045, 0.035, (cx, -0.035, 1.115), alu, bevel=0.004, part=name, name="leaf_frame")
        T.box((0.95, 0.035, 0.09), (cx, -0.035, 0.11), alu, bevel=0.004, part=name, name="bottom_rail")
        T.box((0.955, 0.012, 2.03), (cx, -0.035, 1.165), M("GlassClear"), bevel=0, part=name, name="glass")
        T.box((0.012, 0.03, 2.17), (sx * 0.004, -0.035, 1.115), rub, bevel=0.003, part=name, name="seal")
        T.box((0.03, 0.02, 0.02), (cx, -0.035, 0.016), M("PlasticBlack"), bevel=0.004, part=name, name="floor_guide")
        for dx in (-0.3, 0.3):
            T.box((0.10, 0.02, 0.06), (cx + dx, -0.035, 2.23), M("SteelDark"), bevel=0.004, part=name, name="hanger")
        for sy in (-1, 1):
            rot = (0, 0, 0 if sy < 0 else 180)
            lab("ext_door_strip", 0.94, 0.094, (cx, -0.035 + sy * 0.0065, 1.10), rot, part=name)
        if sx < 0:
            lab("ext_door_open", 0.26, 0.26, (cx, -0.0415, 1.55), part=name)
        else:
            lab("ext_door_rules", 0.20, 0.23, (cx + 0.2, -0.0415, 1.50), part=name)
    T.collider((-1.07, 0.04, 1.3), (0.06, 0.12, 2.6))
    T.collider((1.07, 0.04, 1.3), (0.06, 0.12, 2.6))
    T.collider((0, 0.0, 2.40), (2.20, 0.20, 0.40))


@asset("night_pay_hatch", "exterior", "Night-pay window with speaker grille and cash drawer", dims=(0.90, 0.33, 1.12), wall=True, tol=0.08, collider="box",
       budget=6000, maxmats=14, interact="drawer slides 0.22 m towards the customer (part drawer)",
       notes="new: in the shop front right of the entrance, next to the till, about (4.6, 0.95, -6.85); z = 0 is the bottom edge (mount at 0.95 m); "
             "needs a 0.78 x 0.70 m opening behind the glass")
def night_pay_hatch():
    steel, alu = M("SteelBrushed"), M("Aluminium")
    T.frame((0.90, 0.86), 0.06, 0.10, (0, -0.05, 0.53), alu, bevel=0.005, name="frame")
    T.box((0.78, 0.024, 0.74), (0, -0.045, 0.53), M("GlassClear"), bevel=0, name="security_glass")
    T.box((0.90, 0.10, 0.16), (0, -0.05, 1.04), M("PaintAnthracite"), bevel=0.005, name="sign_box")
    lab("ext_night", 0.86, 0.182, (0, -0.1008, 1.04))
    T.box((0.86, 0.006, 0.012), (0, -0.103, 0.955), M.glow("ExteriorNightStrip", (1.0, 0.85, 0.5)), bevel=0.001, name="light_strip")
    T.cyl(0.075, 0.03, (0, -0.058, 0.66), steel, seg=24, axis='y', bevel=0.004, name="speaker")
    for r, n in ((0.0, 1), (0.025, 6), (0.05, 12)):
        for k in range(n):
            a = 2 * math.pi * k / n
            T.cyl(0.007, 0.004, (r * math.cos(a), -0.0745, 0.66 + r * math.sin(a)), M("ScreenOff"), seg=8, axis='y', bevel=0, name="speaker_hole")
    T.box((0.24, 0.004, 0.16), (-0.24, -0.059, 0.36), M("PaintWhite"), bevel=0.001)
    lab("ext_night_info", 0.23, 0.153, (-0.24, -0.0615, 0.36))
    # counter ledge and drawer housing
    T.box((0.90, 0.30, 0.03), (0, -0.15, 0.115), steel, bevel=0.006, name="ledge")
    T.box((0.46, 0.26, 0.10), (0, -0.14, 0.05), steel, bevel=0.004, name="drawer_housing")
    T.part("drawer", (0, -0.27, 0.05), slide=(0, -0.22, 0))
    T.box((0.40, 0.016, 0.075), (0, -0.276, 0.05), steel, bevel=0.004, part="drawer", name="drawer_front")
    T.box((0.38, 0.24, 0.004), (0, -0.15, 0.024), M("SteelDark"), bevel=0.001, part="drawer", name="tray")
    for sx in (-1, 1):
        T.box((0.004, 0.24, 0.05), (sx * 0.19, -0.15, 0.048), M("SteelDark"), bevel=0.001, part="drawer")
    T.tube([(-0.07, -0.284, 0.05), (-0.07, -0.31, 0.05), (0.07, -0.31, 0.05), (0.07, -0.284, 0.05)], 0.006, (0, 0, 0), M("Chrome"), seg=6, smooth=0, part="drawer", name="pull")
    T.box((0.10, 0.03, 0.014), (0.30, -0.25, 0.137), M("PlasticBlack"), bevel=0.004, name="card_terminal_rest")
    T.box((0.075, 0.12, 0.03), (0.30, -0.20, 0.148), M("PlasticDark"), bevel=0.008, rot=(18, 0, 0), name="card_terminal")
    T.box((0.055, 0.04, 0.003), (0.30, -0.165, 0.176), M("ScreenOff"), bevel=0.0005, rot=(18, 0, 0))


@asset("wheelie_bin", "exterior", "1100 litre four-wheel waste container with hinged lid", dims=(1.37, 1.12, 1.36), tol=0.08, collider="box", budget=9000,
       maxmats=14, interact="lid opens backwards (part lid, hinge on the rear rim, 75 deg); TrashContainer.lid = part lid",
       notes="replaces the TrashContainer boxes behind the shop at (9.6, 0, -11); front (-Y) = the side the lid opens from")
def wheelie_bin():
    green = M.plastic("ExteriorBinGreen", (0.07, 0.20, 0.12), rough=0.5)
    black = M("PlasticBlack")
    bag = M.plastic("ExteriorBinBag", (0.05, 0.05, 0.06), rough=0.35)
    W, D = 1.26, 0.98
    prof = [(-D / 2 + 0.10, 0.20), (D / 2 - 0.06, 0.20), (D / 2, 1.14), (-D / 2, 1.14)]
    T.extrude(prof, W, (0, 0, 0), green, bevel=0.03, seg=3, rot=(0, 0, 90), name="body")
    T.frame((1.37, 1.07), 0.06, 0.06, (0, 0, 1.16), green, bevel=0.012, rot=(90, 0, 0), name="rim")
    for x in (-0.42, -0.14, 0.14, 0.42):
        T.box((0.05, 0.03, 0.80), (x, -D / 2 + 0.035, 0.70), green, bevel=0.01, rot=(-6.5, 0, 0), name="rib")
    for sx in (-1, 1):
        T.cyl(0.03, 0.08, (sx * (W / 2 + 0.04), 0, 0.98), M("SteelDark"), seg=12, axis='x', bevel=0.004, name="trunnion")
        T.box((0.02, 0.16, 0.16), (sx * (W / 2 + 0.005), 0, 0.98), green, bevel=0.006, name="trunnion_plate")
        for sy in (-1, 1):
            cx, cy = sx * 0.50, sy * 0.36
            T.box((0.12, 0.12, 0.012), (cx, cy, 0.206), M("SteelDark"), bevel=0.003, name="castor_plate")
            T.box((0.012, 0.09, 0.14), (cx - 0.03, cy, 0.14), M("ZincShelf"), bevel=0.003, name="fork")
            T.box((0.012, 0.09, 0.14), (cx + 0.03, cy, 0.14), M("ZincShelf"), bevel=0.003, name="fork")
            T.cyl(0.10, 0.045, (cx, cy, 0.10), M("RubberGrey"), seg=18, axis='x', bevel=0.008, name="wheel")
            T.cyl(0.045, 0.05, (cx, cy, 0.10), M("ZincShelf"), seg=12, axis='x', bevel=0.003, name="hub")
    T.box((0.06, 0.03, 0.03), (-0.50, -0.42, 0.045), M("PlasticRed"), bevel=0.006, name="brake")
    T.box((0.42, 0.006, 0.22), (0.0, -D / 2 + 0.02, 0.80), M("PaintWhite"), bevel=0.001, rot=(-6.5, 0, 0), name="sticker_plate")
    lab("ext_bin_sticker", 0.40, 0.20, (0.0, -D / 2 + 0.0155, 0.80), rot=(-6.5, 0, 0))
    T.soft((0.6, 0.5, 0.30), (-0.2, 0.05, 1.02), bag, puff=0.9, wrinkle=0.02, seed=7, res=10, pinch=0.9, name="bags")
    T.soft((0.5, 0.45, 0.28), (0.32, -0.1, 1.0), bag, puff=0.9, wrinkle=0.02, seed=9, res=10, pinch=0.9, name="bags")
    # lid
    T.part("lid", (0, 0.535, 1.20), (1, 0, 0), angle=-75)
    T.box((1.37, 1.09, 0.05), (0, -0.005, 1.215), green, bevel=0.016, seg=2, part="lid", name="lid")
    T.box((1.20, 0.90, 0.10), (0, -0.01, 1.27), green, bevel=0.05, seg=3, part="lid", name="lid_dome")
    for x in (-0.36, 0.36):
        T.box((0.05, 0.86, 0.02), (x, -0.01, 1.325), green, bevel=0.008, part="lid", name="lid_rib")
        T.box((0.14, 0.05, 0.035), (x, -0.565, 1.215), black, bevel=0.01, part="lid", name="lid_grip")
    for x in (-0.5, 0.0, 0.5):
        T.cyl(0.022, 0.12, (x, 0.545, 1.20), black, seg=10, axis='x', bevel=0.004, name="lid_hinge")


@asset("roller_shutter", "exterior", "Exterior roller shutter: box, guide rails, slatted curtain", dims=(1.95, 0.23, 1.61), wall=True, tol=0.08, collider="none",
       budget=6000, interact="curtain slides up 1.22 m into the box (part curtain); RollerShutter.panel = part curtain (move instead of scale)",
       notes="replaces Shutter_Box / Shutter / Slats of the flat's window (1.8 x 1.3 m opening, sill 0.85): z = 0 is the opening's bottom edge, "
             "wall plane = outside face; also usable over the night-pay hatch")
def roller_shutter():
    alu = M.paint("ExteriorShutterGrey", (0.62, 0.62, 0.60))
    T.box((1.95, 0.22, 0.30), (0, -0.11, 1.46), alu, bevel=0.012, seg=2, name="box")
    T.box((1.87, 0.004, 0.20), (0, -0.2215, 1.45), alu, bevel=0.002, name="inspection_cover")
    for sx in (-1, 1):
        T.box((0.012, 0.225, 0.31), (sx * 0.976, -0.1125, 1.46), M("PlasticGrey"), bevel=0.003, name="end_cap")
        T.box((0.055, 0.045, 1.31), (sx * 0.9475, -0.0225, 0.655), alu, bevel=0.004, name="guide")
        T.box((0.02, 0.02, 1.31), (sx * 0.915, -0.03, 0.655), M("Rubber"), bevel=0.003, name="guide_brush")
        for z in (0.2, 1.1):
            T.cyl(0.006, 0.004, (sx * 0.9475, -0.046, z), M("Chrome"), seg=8, axis='y', bevel=0.001)
    T.part("curtain", (0, -0.03, 1.31), slide=(0, 0, 1.22))
    slat = M.paint("ExteriorShutterSlat", (0.70, 0.70, 0.67))
    n = 26
    h = 1.26 / n
    for i in range(n):
        T.box((1.84, 0.012, h - 0.004), (0, -0.03, 0.05 + (i + 0.5) * h), slat, bevel=0.004, seg=1, part="curtain", name="slat")
        if i % 3 == 0:
            for k in range(6):
                T.box((0.02, 0.013, 0.003), (-0.75 + k * 0.30, -0.03, 0.05 + i * h), M("ScreenOff"), bevel=0, part="curtain", name="light_slot")
    T.box((1.84, 0.03, 0.05), (0, -0.03, 0.025), alu, bevel=0.006, part="curtain", name="end_bar")
    T.box((1.84, 0.02, 0.008), (0, -0.03, 0.004), M("Rubber"), bevel=0.002, part="curtain", name="end_seal")


@asset("postbox_wall", "exterior", "Wall letter box of the village post (invented, no real logo)", dims=(0.46, 0.24, 0.66), wall=True, collider="box", budget=3500,
       tol=0.1, notes="new: shop front left of the entrance at about (-1.8, 1.0, -6.85); z = 0 is the bottom edge (mount at 1.0 m)")
def postbox_wall():
    yel = M("PaintYellow")
    T.extrude(T.rounded_rect(0.44, 0.62, 0.05), 0.20, (0, -0.10, 0.31), yel, bevel=0.006, name="body")
    T.extrude(T.rounded_rect(0.46, 0.10, 0.045), 0.235, (0, -0.1175, 0.61), yel, bevel=0.006, name="hood")
    T.box((0.34, 0.012, 0.045), (0, -0.2005, 0.515), M("ScreenOff"), bevel=0.002, name="slot")
    T.box((0.36, 0.03, 0.012), (0, -0.212, 0.545), M("PaintBlack"), bevel=0.003, rot=(-25, 0, 0), name="slot_flap")
    T.box((0.38, 0.006, 0.40), (0, -0.2015, 0.25), yel, bevel=0.003, name="door")
    T.box((0.31, 0.004, 0.215), (0, -0.2055, 0.31), M("PaintWhite"), bevel=0.001)
    lab("ext_post", 0.30, 0.21, (0, -0.208, 0.31))
    T.cyl(0.013, 0.01, (0, -0.207, 0.12), M("Chrome"), seg=12, axis='y', bevel=0.002, name="lock")
    T.box((0.003, 0.004, 0.012), (0, -0.2125, 0.12), M("SteelDark"), bevel=0)
    for z in (0.10, 0.40):
        T.cyl(0.008, 0.05, (-0.196, -0.202, z), M("PaintBlack"), seg=8, bevel=0.002, name="hinge")


@asset("defibrillator_box", "exterior", "Defibrillator wall cabinet with clear door and alarm lamp", dims=(0.40, 0.215, 0.51), wall=True, collider="box",
       budget=4000, maxmats=14, tol=0.1, interact="door opens (part door, hinge on the left, 110 deg)",
       notes="new: shop front right of the entrance at about (1.9, 1.2, -6.85); z = 0 is the bottom edge (mount at 1.2 m)")
def defibrillator_box():
    green = M.paint("ExteriorAedGreen", (0.05, 0.45, 0.22))
    T.box((0.40, 0.012, 0.46), (0, -0.006, 0.23), green, bevel=0.003, name="back")
    for sx in (-1, 1):
        T.box((0.02, 0.17, 0.46), (sx * 0.19, -0.095, 0.23), green, bevel=0.004, name="side")
    for z in (0.01, 0.45):
        T.box((0.36, 0.17, 0.02), (0, -0.095, z), green, bevel=0.004, name="top_bottom")
    T.box((0.30, 0.11, 0.26), (0, -0.075, 0.17), M.plastic("ExteriorAedCase", (0.75, 0.10, 0.08)), bevel=0.03, seg=3, name="aed_case")
    T.tube([(-0.07, -0.075, 0.30), (-0.07, -0.075, 0.335), (0.07, -0.075, 0.335), (0.07, -0.075, 0.30)], 0.009, (0, 0, 0), M("PlasticBlack"), seg=6, smooth=2, name="case_handle")
    lab("ext_aed", 0.13, 0.13, (0, -0.1308, 0.17))
    T.box((0.08, 0.004, 0.02), (0.08, -0.1305, 0.27), M("LedGreen"), bevel=0.001, name="status")
    T.cyl(0.035, 0.05, (0, -0.09, 0.485), M.glow("ExteriorAedLamp", (1.0, 0.5, 0.1)), seg=14, bevel=0.012, name="alarm_lamp")
    T.cyl(0.04, 0.012, (0, -0.09, 0.466), M("PlasticBlack"), seg=14, bevel=0.003)
    T.part("door", (-0.195, -0.185, 0.23), (0, 0, 1), angle=-110)
    T.frame((0.40, 0.46), 0.03, 0.016, (0, -0.188, 0.23), green, bevel=0.004, part="door", name="door_frame")
    T.box((0.345, 0.005, 0.405), (0, -0.188, 0.23), M("ClearPlastic"), bevel=0, part="door", name="door_glass")
    T.box((0.02, 0.02, 0.07), (0.175, -0.205, 0.23), M("Chrome"), bevel=0.005, part="door", name="door_handle")
    lab("ext_aed", 0.10, 0.10, (-0.10, -0.1915, 0.37), part="door")


@asset("back_door_steel", "exterior", "Steel delivery / emergency exit door with frame, panic bar inside", dims=(1.12, 0.21, 2.16), tol=0.08, collider="compound",
       budget=7000, maxmats=14, interact="leaf opens outwards (part leaf, hinge on the left seen from outside, -100 deg); Door.openAngle",
       notes="replaces the static ExitDoor slab at (-6.6, 0, -17.95) (needs a 1.0 x 2.1 m hole in the back wall; -Y is outside = station -Z, no rotation). "
             "Panic bar, chain and padlock position stay on the inside (+Y)")
def back_door_steel():
    frame = M("PaintAnthracite")
    grey = M.paint("ExteriorDoorGrey", (0.36, 0.39, 0.40))
    for sx in (-1, 1):
        T.box((0.06, 0.14, 2.13), (sx * 0.53, 0, 1.065), frame, bevel=0.004, name="jamb")
    T.box((1.12, 0.14, 0.06), (0, 0, 2.13), frame, bevel=0.004, name="head")
    T.box((1.0, 0.14, 0.012), (0, 0, 0.006), M("SteelBrushed"), bevel=0.003, name="threshold")
    T.part("leaf", (-0.495, -0.045, 0), (0, 0, 1), angle=-100)
    p = "leaf"
    T.box((0.99, 0.05, 2.08), (0, -0.045, 1.055), grey, bevel=0.004, part=p, name="leaf")
    for z in (0.62, 1.62):
        T.box((0.86, 0.004, 0.78), (0, -0.071, z), grey, bevel=0.012, seg=2, part=p, name="pressed_panel")
    T.box((0.93, 0.003, 0.22), (0, -0.0715, 0.13), M("SteelBrushed"), bevel=0.001, part=p, name="kick_plate")
    for z in (0.25, 1.05, 1.85):
        T.cyl(0.011, 0.11, (-0.505, -0.075, z), M("SteelDark"), seg=10, bevel=0.002, part=p, name="hinge")
    # outside: fixed knob and cylinder
    T.box((0.06, 0.008, 0.24), (0.42, -0.074, 1.05), M("SteelBrushed"), bevel=0.002, part=p, name="lock_plate")
    T.cyl(0.028, 0.04, (0.42, -0.10, 1.10), M("SteelBrushed"), seg=16, axis='y', bevel=0.008, part=p, name="knob")
    T.cyl(0.012, 0.012, (0.42, -0.08, 0.98), M("Brass"), seg=10, axis='y', bevel=0.002, part=p, name="cylinder")
    T.box((0.32, 0.004, 0.20), (0, -0.074, 1.62), M("PaintWhite"), bevel=0.001, part=p)
    lab("ext_delivery", 0.31, 0.194, (0, -0.0765, 1.62), part=p)
    # inside: panic bar, door closer
    for sx in (-0.40, 0.40):
        T.box((0.07, 0.05, 0.14), (sx, 0.0, 1.02), M("PaintBlack"), bevel=0.008, part=p, name="panic_case")
    T.box((0.80, 0.03, 0.045), (0, 0.035, 1.02), M.paint("ExteriorPanicRed", (0.62, 0.07, 0.06)), bevel=0.01, seg=2, part=p, name="panic_bar")
    T.box((0.24, 0.05, 0.06), (-0.30, 0.0, 1.98), M("Aluminium"), bevel=0.008, part=p, name="closer")
    T.tube([(-0.22, 0.02, 2.01), (-0.36, 0.09, 2.03), (-0.46, 0.05, 2.06)], 0.008, (0, 0, 0), M("Aluminium"), seg=6, smooth=0, part=p, name="closer_arm")
    T.box((0.30, 0.003, 0.14), (0, -0.0185, 1.60), M("PaintGreen"), bevel=0.001, part=p, name="exit_plate")
    T.collider((-0.53, 0, 1.065), (0.06, 0.14, 2.13))
    T.collider((0.53, 0, 1.065), (0.06, 0.14, 2.13))
    T.collider((0, 0, 2.13), (1.12, 0.14, 0.06))


@asset("cctv_camera", "exterior", "CCTV bullet camera on a wall bracket", dims=(0.11, 0.33, 0.20), wall=True, tol=0.12, collider="none", budget=3500,
       notes="replaces CCTVCamHousing of CCTV_Zapfsaeulen (give it a wall: shop fascia at (6.4, 3.3, -6.9)) and can replace the interior housings; "
             "z = 0 is the centre of the wall base; the lens looks along -Y, 14 deg down - parent the disabled Camera to the asset")
def cctv_camera():
    from assets_benchmark import offset
    white = M("PaintWhite")
    T.cyl(0.055, 0.03, (0, -0.015, 0), white, seg=20, axis='y', bevel=0.005, name="wall_base")
    for a in (45, 135, 225, 315):
        T.cyl(0.005, 0.004, (0.04 * math.cos(math.radians(a)), -0.031, 0.04 * math.sin(math.radians(a))), M("Chrome"), seg=6, axis='y', bevel=0.001)
    T.tube([(0, -0.03, 0), (0, -0.09, 0.0), (0, -0.125, 0.02), (0, -0.13, 0.045)], 0.014, (0, 0, 0), white, seg=10, smooth=4, name="arm")
    T.cyl(0.022, 0.03, (0, -0.13, 0.05), white, seg=12, axis='x', bevel=0.004, name="knuckle")
    c, rot = (0, -0.17, 0.085), (-14, 0, 0)
    T.cyl(0.04, 0.20, c, white, seg=20, axis='y', bevel=0.006, rot=rot, name="body")
    T.cyl(0.043, 0.03, offset(c, rot, (0, -0.092, 0)), M("PlasticBlack"), seg=20, axis='y', bevel=0.004, rot=rot, name="front_ring")
    T.cyl(0.034, 0.006, offset(c, rot, (0, -0.108, 0)), M("PlasticGlossBlack"), seg=20, axis='y', bevel=0.001, rot=rot, name="glass")
    T.cyl(0.014, 0.008, offset(c, rot, (0, -0.110, 0)), M("GlassDark"), seg=14, axis='y', bevel=0.002, rot=rot, name="lens")
    for k in range(8):
        a = 2 * math.pi * k / 8
        T.cyl(0.0035, 0.003, offset(c, rot, (0.025 * math.cos(a), -0.1115, 0.025 * math.sin(a))), M("LedRed"), seg=6, axis='y', bevel=0, rot=rot, name="ir_led")
    T.box((0.094, 0.25, 0.006), offset(c, rot, (0, -0.02, 0.046)), white, bevel=0.002, rot=rot, name="sunshield")
    for sx in (-1, 1):
        T.box((0.006, 0.25, 0.03), offset(c, rot, (sx * 0.044, -0.02, 0.033)), white, bevel=0.002, rot=rot, name="sunshield_side")
    T.tube([(0, -0.085, 0.115), (0.02, -0.06, 0.06), (0.03, -0.02, -0.02), (0.02, -0.005, -0.045)], 0.004, (0, 0, 0), M("Rubber"), seg=5, name="cable")


@asset("intercom_post", "exterior", "Forecourt help-point intercom post", dims=(0.26, 0.20, 1.36), tol=0.1, collider="box", budget=5000, maxmats=14,
       interact="call button (rings the till)", notes="new: at the head of pump island 1, about (-3.2, 0.2, 0.0) or beside the night-pay hatch")
def intercom_post():
    from assets_benchmark import offset
    anth, steel = M("PaintAnthracite"), M("SteelBrushed")
    T.box((0.24, 0.20, 0.012), (0, 0, 0.006), M("SteelDark"), bevel=0.003, name="base")
    for sx in (-0.09, 0.09):
        for sy in (-0.07, 0.07):
            bolt((sx, sy, 0.014), 0.009)
    T.box((0.12, 0.09, 1.02), (0, 0.02, 0.52), anth, bevel=0.008, seg=2, name="post")
    T.box((0.125, 0.095, 0.06), (0, 0.02, 0.50), M("PaintYellow"), bevel=0.002, name="band")
    c, rot = (0, 0.0, 1.19), (-12, 0, 0)
    T.box((0.24, 0.12, 0.34), c, anth, bevel=0.016, seg=3, rot=rot, name="head")
    T.box((0.21, 0.006, 0.31), offset(c, rot, (0, -0.061, 0)), steel, bevel=0.003, rot=rot, name="face_plate")
    for i in range(6):
        T.box((0.10, 0.004, 0.006), offset(c, rot, (0, -0.064, 0.115 - i * 0.014)), M("ScreenOff"), bevel=0, rot=rot, name="speaker_slot")
    T.cyl(0.013, 0.006, offset(c, rot, (0.07, -0.065, 0.12)), M("PlasticGlossBlack"), seg=12, axis='y', bevel=0.001, rot=rot, name="camera")
    T.cyl(0.03, 0.012, offset(c, rot, (0, -0.066, -0.01)), M.glow("ExteriorCallRing", (0.3, 0.8, 1.0)), seg=18, axis='y', bevel=0.002, rot=rot, name="call_ring")
    T.cyl(0.023, 0.02, offset(c, rot, (0, -0.07, -0.01)), steel, seg=18, axis='y', bevel=0.004, rot=rot, name="call_button")
    lab("ext_intercom", 0.15, 0.105, offset(c, rot, (0, -0.0645, -0.095)), rot)
    T.box((0.26, 0.15, 0.012), offset(c, rot, (0, -0.01, 0.178)), anth, bevel=0.004, rot=rot, name="rain_hood")


# ================================================================================================ car wash, newspapers, lighting, spill kit, gully

WASHBLUE = (0.05, 0.22, 0.62)
L("ext_carwash", 400, 520, [
    ("fill", WASHBLUE), ("rect", 0, 0.80, 1, 0.20, WHITE), ("text", "WASCHANLAGE", 0.5, 0.91, 0.085, WASHBLUE, "black", "c", 0.92),
    ("text", "Lavage · Autolavaggio", 0.5, 0.835, 0.035, WASHBLUE, "bold", "c", 0.9),
    ("icon", "drop", 0.5, 0.67, 0.10, WHITE, (0.55, 0.80, 1.0)),
    ("text", "1  Basis", 0.08, 0.52, 0.042, WHITE, "bold", "l", 0.6), ("text", "CHF 9.–", 0.92, 0.52, 0.042, YEL, "black", "r", 0.32),
    ("text", "2  Glanz + Wachs", 0.08, 0.43, 0.042, WHITE, "bold", "l", 0.6), ("text", "CHF 14.–", 0.92, 0.43, 0.042, YEL, "black", "r", 0.32),
    ("text", "3  Rigi Premium", 0.08, 0.34, 0.042, WHITE, "bold", "l", 0.6), ("text", "CHF 19.–", 0.92, 0.34, 0.042, YEL, "black", "r", 0.32),
    ("line", 0.08, 0.28, 0.92, 0.28, 0.004, (0.55, 0.70, 0.95)),
    ("text", "Jeton an der Kasse · 06 – 22 Uhr", 0.5, 0.23, 0.032, (0.80, 0.88, 1.0), "regular", "c", 0.9),
    ("rect", 0.05, 0.05, 0.90, 0.12, YEL, 0.03), ("text", "Einfahrt hinter dem Shop  →", 0.5, 0.11, 0.045, BLACK, "black", "c", 0.84)], 0.5)
L("ext_paper_poster", 300, 380, [
    ("fill", (0.96, 0.95, 0.90)), ("rect", 0, 0.82, 1, 0.18, RED), ("text", "Rigi-Anzeiger", 0.5, 0.91, 0.10, WHITE, "serif", "c", 0.9),
    ("text", "NEBEL", 0.5, 0.68, 0.13, BLACK, "impact", "c", 0.92), ("text", "ÜBER DEM SEE", 0.5, 0.54, 0.10, BLACK, "impact", "c", 0.92),
    ("text", "Wer hat Bruno gesehen?", 0.5, 0.40, 0.055, RED, "black", "c", 0.92),
    ("rect", 0.08, 0.08, 0.84, 0.24, (0.70, 0.70, 0.68)), ("icon", "mountain", 0.5, 0.20, 0.10, (0.45, 0.45, 0.44), (0.85, 0.85, 0.83))], 0.4)
L("ext_paper_coin", 200, 120, [("fill", (0.12, 0.12, 0.13)), ("text", "CHF 3.50", 0.5, 0.70, 0.24, WHITE, "black", "c", 0.9),
                               ("text", "Münzen einwerfen · Danke", 0.5, 0.30, 0.10, GREY, "regular", "c", 0.92)], 0.5)
L("ext_spill", 300, 200, [("fill", YEL), ("rect", 0.03, 0.05, 0.94, 0.90, BLACK, 0.05), ("rect", 0.05, 0.08, 0.90, 0.84, YEL, 0.04),
                          ("text", "ÖLBINDER", 0.5, 0.72, 0.20, BLACK, "black", "c", 0.86), ("text", "Absorbant · Assorbente", 0.5, 0.50, 0.08, BLACK, "bold", "c", 0.86),
                          ("icon", "drop", 0.20, 0.24, 0.12, BLACK), ("text", "Nur im Notfall", 0.60, 0.27, 0.075, BLACK, "bold", "c", 0.6),
                          ("text", "Notruf 118", 0.60, 0.15, 0.065, RED, "black", "c", 0.6)], 0.5)


@asset("carwash_sign", "exterior", "Illuminated car-wash programme sign on two posts", dims=(0.90, 0.16, 2.30), tol=0.08, collider="box", budget=4000,
       notes="new: at the drive past the shop towards the (off-map) wash bay, about (9.5, 0, -8.5), facing the forecourt; double sided; "
             "add a weak blue point light in the cabinet if lit")
def carwash_sign():
    zinc, frame = M("ZincShelf"), M("PaintAnthracite")
    for sx in (-0.40, 0.40):
        T.box((0.16, 0.16, 0.012), (sx, 0, 0.006), M("SteelDark"), bevel=0.003, name="foot")
        for dx in (-0.055, 0.055):
            bolt((sx + dx, -0.055, 0.014), 0.008)
            bolt((sx + dx, 0.055, 0.014), 0.008)
        T.box((0.07, 0.07, 2.20), (sx, 0, 1.112), zinc, bevel=0.005, name="post")
        T.box((0.074, 0.074, 0.012), (sx, 0, 2.218), M("PlasticBlack"), bevel=0.004, name="post_cap")
    T.box((0.74, 0.12, 1.00), (0, 0, 1.62), frame, bevel=0.012, seg=2, name="cabinet")
    T.box((0.76, 0.14, 0.04), (0, 0, 2.14), frame, bevel=0.008, name="cap")
    for sy in (-1, 1):
        T.box((0.69, 0.006, 0.93), (0, sy * 0.061, 1.62), M.clear("ExteriorSignLens", (0.95, 0.95, 1.0), 0.25), bevel=0.001, name="lens")
        m, r = LP.use("ext_carwash")
        T.quad(0.68, 0.884, (0, sy * 0.0645, 1.62), m, r, rot=(0, 0, 0 if sy < 0 else 180), name="label")
        for sx in (-0.33, 0.33):
            for z in (1.17, 2.07):
                T.cyl(0.007, 0.004, (sx, sy * 0.066, z), M("Chrome"), seg=8, axis='y', bevel=0.001, name="screw")
    T.box((0.66, 0.10, 0.02), (0, 0, 1.11), frame, bevel=0.004, name="drip_edge")
    T.tube([(0.40, 0.04, 0.30), (0.40, 0.06, 0.40), (0.33, 0.06, 1.10)], 0.008, (0, 0, 0), M("Rubber"), seg=6, name="cable")


@asset("newspaper_box", "exterior", "Self-service newspaper box on a post, coin slot, flip-up lid", dims=(0.44, 0.39, 1.40), tol=0.08, collider="box",
       budget=4000, interact="lid tilts up 70 deg about its back hinge (part lid); coin slot examine",
       notes="new: beside the shop entrance or at the bus-stop side of the forecourt, about (-1.2, 0, -6.4), front faces the walkway")
def newspaper_box():
    red = M.paint("ExteriorPaperRed", (0.62, 0.07, 0.06), rough=0.45)
    zinc = M("ZincShelf")
    T.cyl(0.10, 0.012, (0, 0.03, 0.006), M("SteelDark"), seg=16, bevel=0.003, name="flange")
    T.cyl(0.035, 0.86, (0, 0.03, 0.44), zinc, seg=14, bevel=0.003, name="post")
    T.box((0.12, 0.06, 0.08), (0, 0.03, 0.84), zinc, bevel=0.006, name="saddle")
    # box body: back slightly higher, sloped top
    T.extrude([(-0.17, 0.0), (0.17, 0.0), (0.17, 0.44), (-0.17, 0.50)], 0.42, (0, 0.0, 0.87), red, bevel=0.008, rot=(0, 0, 90), name="body")
    T.box((0.40, 0.006, 0.08), (0, -0.172, 0.92), M("SteelDark"), bevel=0.002, name="kick_plate")
    T.box((0.15, 0.02, 0.09), (0.12, -0.176, 1.04), M("SteelBrushed"), bevel=0.005, name="coin_box")
    T.box((0.004, 0.006, 0.03), (0.15, -0.187, 1.06), M("ScreenOff"), bevel=0, name="coin_slot")
    T.cyl(0.011, 0.008, (0.09, -0.188, 1.035), M("Chrome"), seg=10, axis='y', bevel=0.002, name="return_button")
    lab("ext_paper_coin", 0.10, 0.06, (-0.08, -0.172, 1.035))
    # lid (part): framed window over a front page, hinge on the back of the top
    T.part("lid", (0, 0.17, 1.37), (1, 0, 0), angle=-70)
    from assets_benchmark import offset
    rot = (-math.degrees(math.atan2(0.06, 0.34)), 0, 0)
    c = (0, 0.0, 1.345)
    T.box((0.44, 0.36, 0.02), c, red, bevel=0.006, rot=rot, part="lid", name="lid")
    T.box((0.44, 0.03, 0.21), (0, -0.184, 1.235), red, bevel=0.006, part="lid", name="lid_front")
    T.box((0.31, 0.002, 0.145), (0, -0.1998, 1.245), M("Paper"), bevel=0.0005, part="lid", name="paper_behind")
    m, r = LP.use("ext_paper_poster")
    T.quad(0.11, 0.139, (-0.08, -0.2011, 1.245), m, r, part="lid", name="label")
    T.quad(0.11, 0.139, (0.08, -0.2011, 1.245), m, r, part="lid", name="label")
    T.box((0.32, 0.003, 0.15), (0, -0.2035, 1.245), M.clear("ExteriorPaperGlass", (0.9, 0.92, 0.95), 0.15), bevel=0.001, part="lid", name="window")
    T.box((0.12, 0.015, 0.02), (0, -0.207, 1.15), M("Chrome"), bevel=0.005, part="lid", name="handle")
    T.cyl(0.008, 0.40, (0, 0.17, 1.36), zinc, seg=8, axis='x', bevel=0.002, name="hinge")
    # stack of papers visible inside the window
    T.box((0.30, 0.22, 0.08), (0, -0.02, 1.15), M("Paper"), bevel=0.004, name="papers")


@asset("lamp_post_forecourt", "exterior", "Car-park LED street light, 6 m tapered mast with arm", dims=(0.32, 1.56, 6.12), tol=0.08, collider="box",
       budget=5000, notes="new: along the street edge and the parking bays (every ~15 m); pivot = mast foot (not the bbox centre); the arm reaches to -Y; "
       "add a downward spot light at (0, -1.12, 5.99)")
def lamp_post_forecourt():
    grey = M.paint("ExteriorMastGrey", (0.42, 0.44, 0.45), rough=0.45)
    zinc = M("ZincShelf")
    T.box((0.32, 0.32, 0.02), (0, 0, 0.01), M("SteelDark"), bevel=0.004, name="base_plate")
    for sx in (-0.12, 0.12):
        for sy in (-0.12, 0.12):
            T.cyl(0.011, 0.07, (sx, sy, 0.045), zinc, seg=8, bevel=0.002, name="anchor")
            T.cyl(0.02, 0.016, (sx, sy, 0.028), zinc, seg=6, bevel=0.002, name="nut")
    for a in range(4):
        T.box((0.006, 0.08, 0.10), (0, 0, 0.07), grey, bevel=0.001, rot=(0, 0, 45 + a * 90), name="gusset")
    T.cyl(0.095, 0.52, (0, 0, 0.28), grey, seg=20, r2=0.082, bevel=0.004, name="sleeve")
    T.box((0.07, 0.012, 0.24), (0, -0.088, 0.30), grey, bevel=0.003, rot=(-1.5, 0, 0), name="door")
    T.cyl(0.006, 0.004, (0, -0.095, 0.40), M("SteelDark"), seg=6, axis='y', bevel=0.001, name="door_lock")
    T.cyl(0.075, 5.40, (0, 0, 3.24), grey, seg=18, r2=0.050, bevel=0.003, name="mast")
    T.box((0.14, 0.01, 0.10), (0, -0.066, 2.6), M("PaintWhite"), bevel=0.002, name="number_plate")
    lab("ext_pump_num_3", 0.07, 0.07, (0, -0.0715, 2.6))
    T.cyl(0.056, 0.06, (0, 0, 5.95), grey, seg=16, bevel=0.006, name="collar")
    T.tube([(0, 0, 5.92), (0, -0.25, 6.02), (0, -0.60, 6.06), (0, -0.92, 6.06)], 0.032, (0, 0, 0), grey, seg=12, smooth=6, name="arm")
    # LED head: flat die-cast housing with cooling fins and a glowing lens underneath
    hc = (0, -1.12, 6.04)
    T.rbox((0.30, 0.56, 0.07), hc, grey, radius=0.03, bevel=0.01, name="head")
    T.box((0.10, 0.10, 0.05), (0, -0.88, 6.05), grey, bevel=0.01, name="spigot")
    for i in range(7):
        T.box((0.006, 0.40, 0.03), (-0.105 + i * 0.035, -1.14, 6.085), grey, bevel=0.002, name="fin")
    T.box((0.22, 0.42, 0.01), (0, -1.14, 6.002), M.glow("ExteriorLampLed", (1.0, 0.92, 0.80)), bevel=0.002, name="led_panel")
    T.box((0.24, 0.44, 0.008), (0, -1.14, 5.998), M.clear("ExteriorLampLens", (0.95, 0.95, 0.95), 0.25), bevel=0.002, name="lens")


@asset("oil_spill_kit", "exterior", "Oil spill kit: yellow absorbent bin with hinged lid, shovel and hand brush", dims=(0.78, 0.50, 0.80), tol=0.1,
       collider="box", budget=4500, interact="lid opens 100 deg about its back hinge (part lid); shovel can be taken (part shovel)",
       notes="new: at the end of a pump island or against a canopy column, about (3.2, 0.2, 2.0); front faces the lane")
def oil_spill_kit():
    yel = M.plastic("ExteriorSpillYellow", (0.95, 0.72, 0.06), rough=0.4)
    black = M("PlasticBlack")
    T.rbox((0.62, 0.46, 0.66), (0, 0.0, 0.35), yel, radius=0.04, bevel=0.01, name="body")
    T.box((0.64, 0.48, 0.03), (0, 0.0, 0.015), black, bevel=0.008, name="skid")
    for sx in (-1, 1):
        T.box((0.03, 0.18, 0.04), (sx * 0.32, 0, 0.56), black, bevel=0.01, name="handle_grip")
        for z in (0.20, 0.42):
            T.box((0.008, 0.40, 0.015), (sx * 0.311, 0, z), yel, bevel=0.003, name="rib")
    T.box((0.56, 0.004, 0.10), (0, -0.231, 0.66), black, bevel=0.002, name="lid_gap_shadow")
    lab("ext_spill", 0.36, 0.24, (0, -0.2315, 0.38))
    # lid (part) with hinge at the back
    T.part("lid", (0, 0.23, 0.70), (1, 0, 0), angle=100)
    T.box((0.66, 0.50, 0.04), (0, 0.0, 0.70), yel, bevel=0.012, seg=2, part="lid", name="lid")
    T.box((0.60, 0.44, 0.02), (0, 0.0, 0.725), yel, bevel=0.008, part="lid", name="lid_top")
    T.box((0.20, 0.03, 0.03), (0, -0.255, 0.69), black, bevel=0.008, part="lid", name="lid_handle")
    for sx in (-0.2, 0.2):
        T.cyl(0.012, 0.08, (sx, 0.245, 0.70), black, seg=10, axis='x', bevel=0.003, name="hinge")
    # shovel clipped to the right side (part)
    T.part("shovel", (0.35, 0.0, 0.45), (0, 0, 1), angle=0)
    T.box((0.006, 0.20, 0.22), (0.345, 0.0, 0.18), M("Aluminium"), bevel=0.002, part="shovel", name="blade")
    T.cyl(0.013, 0.50, (0.345, 0.0, 0.53), M("WoodPine"), seg=10, bevel=0.003, part="shovel", name="shaft")
    T.box((0.02, 0.09, 0.025), (0.345, 0.0, 0.79), black, bevel=0.008, part="shovel", name="shovel_grip")
    T.box((0.03, 0.06, 0.03), (0.325, 0.0, 0.45), black, bevel=0.005, name="clip")
    # hand brush hooked on the left
    T.box((0.035, 0.22, 0.05), (-0.345, 0.0, 0.42), M("WoodPine"), bevel=0.006, name="brush_back")
    T.box((0.03, 0.20, 0.035), (-0.355, 0.0, 0.38), M.fabric("ExteriorBristle", (0.15, 0.12, 0.10)), bevel=0.004, name="bristles")
    T.box((0.03, 0.06, 0.03), (-0.325, 0.0, 0.47), black, bevel=0.005, name="hook")


@asset("gully_grate", "exterior", "Square street gully with cast-iron grate, leaves and grit", dims=(0.50, 0.50, 0.03), tol=0.1, collider="none", budget=3000,
       notes="point drain for puddles: at the low points of the forecourt slab (island ends, under the canopy edge, car-park corner); "
             "sink so the frame top is flush with the slab")
def gully_grate():
    iron = M("CastIron")
    rust = M.paint("ExteriorIronRust", (0.20, 0.17, 0.15), rough=0.8)
    for sy in (-1, 1):
        T.box((0.50, 0.04, 0.03), (0, sy * 0.23, 0.015), rust, bevel=0.004, name="frame")
        T.box((0.04, 0.42, 0.03), (sy * 0.23, 0, 0.015), rust, bevel=0.004, name="frame")
    T.box((0.42, 0.42, 0.004), (0, 0, 0.002), M("ScreenOff"), bevel=0, name="pit")
    for sx in (-1, 1):
        T.box((0.42, 0.024, 0.024), (0, sx * 0.197, 0.016), iron, bevel=0.003, seg=1, name="grate_edge")
        T.box((0.024, 0.37, 0.024), (sx * 0.197, 0, 0.016), iron, bevel=0.003, seg=1, name="grate_edge")
    for i in range(9):
        T.box((0.016, 0.37, 0.022), (-0.16 + i * 0.04, 0, 0.016), iron, bevel=0.003, seg=1, name="bar")
    T.box((0.39, 0.02, 0.02), (0, 0, 0.015), iron, bevel=0.003, seg=1, name="cross_rib")
    leaf = M.paint("ExteriorLeafBrown", (0.35, 0.20, 0.07), rough=0.9)
    for k, (x, y, a) in enumerate(((-0.12, 0.08, 20), (0.05, -0.12, 75), (0.16, 0.14, 140), (-0.03, 0.17, 210))):
        T.extrude([(-0.03, 0.0), (0.0, -0.015), (0.035, 0.0), (0.0, 0.016)], 0.002, (x, y, 0.029), leaf, bevel=0, rot=(90, 0, a), name="leaf")
    T.box((0.10, 0.05, 0.004), (0.08, 0.10, 0.005), M.paint("ExteriorGrit", (0.30, 0.28, 0.25), rough=1.0), bevel=0.002, name="grit")
