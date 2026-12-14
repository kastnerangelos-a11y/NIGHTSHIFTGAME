"""
Checkout area of the Rigiblick shop: modular sales counter, staff gate, POS peripherals, tobacco gantry,
impulse displays, cashier's things. Counter modules: front (customer side) faces -Y, staff side is +Y.
The helpers at the top (strip, coil, plate, side_profile) are also used by assets_coffee.py.
"""
import math
import numpy as np
import bmesh
from mathutils import Vector
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog, signage
from assets_benchmark import screen_quad, offset

A = "Checkout"
G = signage.G
WH, BK, CR = LP.WHITE, LP.BLACK, LP.CREAM
YEL = (0.95, 0.76, 0.10)
RED = (0.74, 0.08, 0.08)
INK = (0.12, 0.12, 0.14)
PAPER = (0.97, 0.97, 0.95)


# ================================================================================================ helpers

def strip(lid, pts, width, wdir=(1, 0, 0), at=(0, 0, 0), rot=(0, 0, 0), part="main", path="v", thick=0.0005, smooth=0, name="paper"):
    """Printed paper strip along a 3D path (closed thin solid, printed on one side).
    path="v": the label's v runs along the path, u along wdir. path="u": u along the path, v along wdir.
    The printed side faces wdir x tangent ("v") or tangent x wdir ("u"): a path along +Y with wdir +X is printed on top,
    a path along +Z with wdir +X faces the front (-Y)."""
    m, r = LP.use(lid)
    P = T._catmull(pts, smooth) if smooth else [Vector(p) for p in pts]
    Wd = Vector(wdir).normalized()
    n = len(P)
    Ls = [0.0]
    for i in range(1, n):
        Ls.append(Ls[-1] + (P[i] - P[i - 1]).length)
    bm = bmesh.new()
    uv = T._uv(bm)
    pb = ((r[0] * 0.97 + r[2] * 0.03), (r[1] * 0.97 + r[3] * 0.03))
    top, bot, uvs = [], [], {}
    for i, p in enumerate(P):
        t = (P[min(i + 1, n - 1)] - P[max(i - 1, 0)]).normalized()
        nr = (Wd.cross(t) if path == "v" else t.cross(Wd)).normalized()
        s = Ls[i] / max(Ls[-1], 1e-9)
        rt, rb = [], []
        for side in (0.0, 1.0):
            c = p + Wd * width * (side - 0.5)
            v = bm.verts.new(c)
            a, b = (side, s) if path == "v" else (s, side)
            uvs[v] = (r[0] + (r[2] - r[0]) * a, r[1] + (r[3] - r[1]) * b)
            rt.append(v)
            rb.append(bm.verts.new(c - nr * thick))
        top.append(rt)
        bot.append(rb)

    def face(vs):
        f = bm.faces.new(vs)
        for l in f.loops:
            l[uv].uv = uvs.get(l.vert, pb)
    for i in range(n - 1):
        face((top[i][0], top[i][1], top[i + 1][1], top[i + 1][0]))
        face((bot[i][0], bot[i + 1][0], bot[i + 1][1], bot[i][1]))
        face((top[i][0], top[i + 1][0], bot[i + 1][0], bot[i][0]))
        face((top[i][1], bot[i][1], bot[i + 1][1], top[i + 1][1]))
    face((top[0][0], bot[0][0], bot[0][1], top[0][1]))
    face((top[-1][0], top[-1][1], bot[-1][1], bot[-1][0]))
    return T._emit(name, bm, m, at, rot, part, lock=True)


def label_up(lid, w, d, at, rotz=0, part="main", tilt=0):
    """Printed sheet lying flat (readable from the front), its top surface at `at`."""
    return strip(lid, [(0, -d / 2, 0), (0, d / 2, 0)], w, at=at, rot=(tilt, 0, rotz), part=part)


def coil(path, R, turns, r, mat, part="main", seg=5, per=9):
    """Coiled (telephone) cable along a path."""
    P = T._catmull(path, 8)
    n = int(turns * per)
    pts = []
    e1p = None
    for i in range(n + 1):
        f = i / n * (len(P) - 1)
        k = min(int(f), len(P) - 2)
        c = P[k].lerp(P[k + 1], f - k)
        t = (P[k + 1] - P[k]).normalized()
        if e1p is None:
            ref = Vector((0, 0, 1)) if abs(t.z) < 0.9 else Vector((1, 0, 0))
            e1 = t.cross(ref).normalized()
        else:
            e1 = (e1p - t * e1p.dot(t)).normalized()
        e1p = e1
        e2 = t.cross(e1)
        a = 2 * math.pi * i / per
        rr = R * min(1.0, i / per, (n - i) / per)
        pts.append(c + (e1 * math.cos(a) + e2 * math.sin(a)) * rr)
    return T.tube(pts, r, (0, 0, 0), mat, seg=seg, smooth=0, part=part, name="coil")


def plate(outline, th, z, mat, bevel=0.002, part="main", at=(0, 0), name="plate", seg=2):
    """Horizontal plate from an outline [(x, y), ...], centred on height z."""
    return T.extrude([(x, -y) for x, y in outline], th, (at[0], at[1], z), mat, bevel=bevel, seg=seg, rot=(90, 0, 0), part=part, name=name)


def side_profile(outline, width, x, mat, bevel=0.002, part="main", name="profile", seg=2):
    """Outline [(y, z), ...] seen from the side, extruded along X by `width`, centred on x."""
    return T.extrude(outline, width, (x, 0, 0), mat, bevel=bevel, seg=seg, rot=(0, 0, 90), part=part, name=name)


def coin(at, r=0.011, mat=None, rot=(0, 0, 0), part="main"):
    return T.cyl(r, 0.0018, at, mat or M("Chrome"), seg=10, bevel=0.0003, bseg=1, rot=rot, part=part, name="coin")


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, A)


# ================================================================================================ artwork

L("co_logo", 900, 150, [("fill", G), ("rect", 0, 0, 1, 0.07, YEL), ("icon", "mountain", 0.12, 0.56, 0.30, WH, G),
                        ("text", "RIGIBLICK", 0.56, 0.62, 0.38, WH, "black", "c", 0.62),
                        ("text", "Tankstelle & Shop  ·  24 h offen", 0.56, 0.25, 0.13, (0.85, 0.93, 0.87), "bold", "c", 0.6)])


def _receipt():
    el = [("fill", PAPER), ("icon", "mountain", 0.5, 0.957, 0.022, INK, PAPER), ("text", "RIGIBLICK", 0.5, 0.915, 0.03, INK, "black", "c", 0.8),
          ("text", "Tankstelle & Shop", 0.5, 0.885, 0.014, INK, "regular", "c", 0.8),
          ("text", "Luzernerstrasse  ·  6402 Merlischachen", 0.5, 0.862, 0.011, INK, "regular", "c", 0.9),
          ("line", 0.06, 0.843, 0.94, 0.843, 0.003, INK)]
    items = [("Kola Nox 50 cl", "2.40"), ("Chnusperli Paprika", "3.95"), ("Kaffee Crème gross", "3.80"), ("Gipfeli", "1.60"),
             ("Bleifrei 95  Säule 2", "54.10"), ("Rubbellos Bergglück", "5.00")]
    for i, (a, b) in enumerate(items):
        y = 0.81 - i * 0.04
        el += [("text", a, 0.07, y, 0.014, INK, "mono", "l", 0.62), ("text", b, 0.93, y, 0.014, INK, "mono", "r", 0.2)]
    el += [("line", 0.06, 0.575, 0.94, 0.575, 0.003, INK), ("text", "TOTAL CHF", 0.07, 0.54, 0.02, INK, "bold", "l", 0.5),
           ("text", "70.85", 0.93, 0.54, 0.024, INK, "black", "r", 0.3),
           ("text", "Bar", 0.07, 0.49, 0.014, INK, "mono", "l", 0.4), ("text", "100.00", 0.93, 0.49, 0.014, INK, "mono", "r", 0.2),
           ("text", "Rückgeld", 0.07, 0.455, 0.014, INK, "mono", "l", 0.4), ("text", "29.15", 0.93, 0.455, 0.014, INK, "mono", "r", 0.2),
           ("text", "inkl. MWST 8.1 %   5.31", 0.5, 0.40, 0.011, INK, "mono", "c", 0.86),
           ("text", "Kasse 1   Bon 0417   23:52", 0.5, 0.37, 0.011, INK, "mono", "c", 0.86),
           ("barcode", 0.2, 0.22, 0.6, 0.10), ("text", "Merci und gueti Fahrt!", 0.5, 0.16, 0.018, INK, "bold", "c", 0.86),
           ("text", "Bon aufbewahren für Garantie", 0.5, 0.12, 0.01, INK, "regular", "c", 0.86)]
    return el


L("co_receipt", 210, 540, _receipt(), 0.2)
L("co_terminal", 220, 160, [("fill", (0.62, 0.70, 0.66)), ("rect", 0, 0.80, 1, 0.2, (0.25, 0.32, 0.30)),
                            ("text", "ZAHLWERK", 0.06, 0.90, 0.09, (0.85, 0.92, 0.88), "cond", "l", 0.5),
                            ("text", "CHF 70.85", 0.5, 0.55, 0.20, INK, "mono", "c", 0.9),
                            ("text", "Karte einstecken", 0.5, 0.28, 0.085, INK, "bold", "c", 0.9),
                            ("text", "oder auflegen", 0.5, 0.13, 0.085, INK, "bold", "c", 0.9)], 0.75)
L("co_mat", 700, 500, [("grad", (0.75, 0.10, 0.08), (0.93, 0.30, 0.10)), ("circle", 0.82, 0.74, 0.20, YEL), ("icon", "star", 0.82, 0.74, 0.14, (0.93, 0.30, 0.10)),
                       ("text", "BERGGLÜCK", 0.38, 0.80, 0.14, WH, "impact", "c", 0.6), ("text", "DAS RUBBELLOS", 0.38, 0.65, 0.06, YEL, "black", "c", 0.6),
                       ("rect", 0.06, 0.28, 0.88, 0.26, (0.99, 0.95, 0.80), 0.04), ("text", "Jackpot  CHF 250'000.–", 0.5, 0.41, 0.11, RED, "black", "c", 0.82),
                       ("text", "Jetzt hier an der Kasse  ·  Los 5.–", 0.5, 0.17, 0.06, WH, "bold", "c", 0.86),
                       ("text", "Teilnahme ab 18 Jahren. Spielen kann süchtig machen.", 0.5, 0.06, 0.03, (1.0, 0.85, 0.8), "regular", "c", 0.9)], 0.35)
for _i, (_n, _c, _a, _ic, _p) in enumerate((("BERGGLÜCK", (0.80, 0.12, 0.10), YEL, "star", "5.–"), ("GOLDVRENELI", (0.10, 0.30, 0.20), (0.95, 0.80, 0.30), "sun", "10.–"),
                                           ("7 GIPFEL", (0.10, 0.25, 0.60), WH, "mountain", "2.–"), ("HERZBLATT", (0.80, 0.25, 0.55), WH, "heart", "3.–"))):
    L("co_ticket%d" % _i, 150, 220, [("grad", PL.dark(_c, 0.6), _c), ("icon", _ic, 0.5, 0.80, 0.11, _a, _c), ("text", _n, 0.5, 0.60, 0.085, _a, "impact", "c", 0.9),
                                     ("rect", 0.1, 0.16, 0.8, 0.32, (0.72, 0.73, 0.74), 0.03), ("text", "RUBBELN", 0.5, 0.32, 0.05, (0.5, 0.5, 0.52), "bold", "c", 0.7),
                                     ("circle", 0.82, 0.90, 0.11, YEL), ("text", _p, 0.82, 0.90, 0.05, BK, "black", "c", 0.2),
                                     ("text", "Gewinne bis 100'000.–", 0.5, 0.08, 0.035, WH, "bold", "c", 0.9)], 0.6)
L("co_lotto_header", 420, 100, [("fill", YEL), ("rect", 0, 0, 1, 0.1, RED), ("text", "RUBBELLOSE", 0.5, 0.62, 0.40, RED, "impact", "c", 0.9),
                                ("text", "ab 2.–  ·  Abgabe ab 18", 0.5, 0.25, 0.16, BK, "bold", "c", 0.9)])
L("co_tips", 240, 150, [("fill", (0.96, 0.93, 0.82)), ("text", "Trinkgeld", 0.5, 0.68, 0.24, (0.10, 0.15, 0.45), "hand", "c", 0.9),
                        ("text", "Merci vielmal!", 0.5, 0.33, 0.16, (0.10, 0.15, 0.45), "hand", "c", 0.9), ("icon", "heart", 0.86, 0.14, 0.09, RED)], 0.15)
L("co_charity", 260, 220, [("fill", WH), ("rect", 0, 0.70, 1, 0.30, RED), ("icon", "mountain", 0.16, 0.85, 0.11, WH, RED),
                           ("text", "BERGWACHT", 0.60, 0.88, 0.11, WH, "black", "c", 0.7), ("text", "Urschweiz", 0.60, 0.76, 0.07, WH, "bold", "c", 0.7),
                           ("text", "Deine Spende", 0.5, 0.54, 0.10, INK, "bold", "c", 0.9), ("text", "rettet am Berg.", 0.5, 0.40, 0.10, INK, "bold", "c", 0.9),
                           ("icon", "heart", 0.5, 0.20, 0.10, RED), ("text", "Freiwillige Bergrettung seit 1931", 0.5, 0.05, 0.04, INK, "regular", "c", 0.9)], 0.5)
L("co_bag", 300, 380, [("fill", (0.62, 0.49, 0.33)), ("icon", "mountain", 0.5, 0.66, 0.16, G, (0.62, 0.49, 0.33)), ("text", "RIGIBLICK", 0.5, 0.40, 0.10, G, "black", "c", 0.86),
                       ("text", "Tankstelle & Shop", 0.5, 0.28, 0.045, G, "bold", "c", 0.8), ("text", "Merci – bis bald!", 0.5, 0.12, 0.05, G, "script", "c", 0.8)], 0.1)
L("co_bagprice", 200, 110, [("fill", WH), ("rect", 0, 0, 1, 0.12, G), ("text", "Tragtasche", 0.5, 0.72, 0.20, INK, "bold", "c", 0.9),
                            ("text", "CHF –.30", 0.5, 0.36, 0.26, RED, "black", "c", 0.9)])
L("co_phone", 220, 70, [("fill", PAPER)] + [("text", t, 0.04 + (i % 2) * 0.5, 0.82 - (i // 2) * 0.3, 0.17, (0.1, 0.15, 0.5), "hand", "l", 0.44)
                                           for i, t in enumerate(["1 Chefin", "2 Polizei 117", "3 Büro", "4 Tankwart", "5 Securo", "6 Sandra"])], 0.15)


def _checklist():
    el = [("fill", PAPER), ("rect", 0, 0.92, 1, 0.08, G), ("text", "SCHICHT-CHECKLISTE  NACHT", 0.5, 0.96, 0.028, WH, "bold", "c", 0.9),
          ("text", "Datum: ________   Name: ____________", 0.07, 0.885, 0.016, INK, "regular", "l", 0.86)]
    rows = ["Kasse zählen, Wechselgeld prüfen", "Kaffeemaschine: Bohnen, Milch, Becher", "Hot Dog Grill reinigen", "Kühlregale auffüllen",
            "Tabak-Rollladen ab 22 h zu", "Säulen 1–4 Sichtkontrolle", "WC kontrollieren (stündlich)", "Abfall leeren, Boden wischen",
            "Hintertür abgeschlossen?", "Tresor: Abschöpfung 02:00", "Zeitungen auslegen 05:30", "Übergabe an Frühschicht"]
    for i, t in enumerate(rows):
        y = 0.83 - i * 0.058
        el += [("rect", 0.07, y - 0.014, 0.036, 0.028, INK), ("rect", 0.075, y - 0.0105, 0.026, 0.021, PAPER), ("text", t, 0.14, y, 0.017, INK, "regular", "l", 0.6),
               ("line", 0.76, y - 0.012, 0.94, y - 0.012, 0.0015, (0.5, 0.5, 0.5))]
        if i < 5:
            el += [("text", "x", 0.088, y + 0.002, 0.022, (0.1, 0.15, 0.55), "hand", "c", 0.05), ("text", ("23:10", "23:25", "23:40", "00:15", "22:00")[i], 0.85, y + 0.004, 0.016, (0.1, 0.15, 0.55), "hand", "c", 0.16)]
    el += [("text", "Nicht allein nach hinten gehen!", 0.5, 0.075, 0.024, (0.1, 0.15, 0.55), "hand", "c", 0.86, 3)]
    return el


L("co_checklist", 420, 594, _checklist(), 0.15)
L("co_note", 440, 440,[("fill", (0.98, 0.90, 0.38)), ("text", "Milch bestellen!", 0.5, 0.80, 0.10, (0.05, 0.06, 0.3), "bold", "c", 0.9, 2),
                        ("text", "Säule 3 spinnt", 0.5, 0.60, 0.095, (0.05, 0.06, 0.3), "bold", "c", 0.9, -2), ("text", "wieder – Techniker", 0.5, 0.45, 0.095, (0.05, 0.06, 0.3), "bold", "c", 0.9, 1),
                        ("text", "041 555 01 42", 0.5, 0.28, 0.10, (0.05, 0.06, 0.3), "bold", "c", 0.9), ("line", 0.2, 0.2, 0.8, 0.2, 0.006, (0.1, 0.12, 0.4)),
                        ("text", "S.", 0.82, 0.09, 0.08, (0.1, 0.12, 0.4), "hand", "c", 0.2)], 0.15)
L("co_age", 600, 430, [("fill", WH), ("rect", 0, 0.80, 1, 0.20, RED), ("text", "JUGENDSCHUTZ", 0.5, 0.90, 0.11, WH, "black", "c", 0.9),
                       ("circle", 0.17, 0.56, 0.115, RED), ("circle", 0.17, 0.56, 0.088, WH), ("text", "16", 0.17, 0.56, 0.10, BK, "black", "c", 0.12),
                       ("text", "Kein Alkohol unter 16", 0.63, 0.61, 0.075, INK, "black", "c", 0.66), ("text", "Bier, Wein, Most", 0.63, 0.50, 0.045, INK, "regular", "c", 0.6),
                       ("circle", 0.17, 0.28, 0.115, RED), ("circle", 0.17, 0.28, 0.088, WH), ("text", "18", 0.17, 0.28, 0.10, BK, "black", "c", 0.12),
                       ("text", "Kein Tabak, keine", 0.63, 0.35, 0.075, INK, "black", "c", 0.66), ("text", "Spirituosen unter 18", 0.63, 0.25, 0.075, INK, "black", "c", 0.66),
                       ("text", "Wir verlangen einen Ausweis.  ·  Pièce d'identité obligatoire.", 0.5, 0.07, 0.04, INK, "bold", "c", 0.92)], 0.6)


def _cctv():
    el = [("fill", (0.02, 0.02, 0.025))]
    tones = [(0.20, 0.22, 0.22), (0.10, 0.12, 0.15), (0.16, 0.16, 0.14), (0.07, 0.08, 0.10)]
    names = ["CAM 1  KASSE", "CAM 2  SÄULEN", "CAM 3  LAGER", "CAM 4  HINTERHOF"]
    for i in range(4):
        x0, y0 = (i % 2) * 0.5, 0.5 - (i // 2) * 0.5
        el += [("view", x0 + 0.006, y0 + 0.008, x0 + 0.494, y0 + 0.492), ("grad", PL.dark(tones[i], 0.5), tones[i])]
        if i == 0:
            el += [("rect", 0.1, 0.0, 0.8, 0.30, (0.28, 0.30, 0.29)), ("rect", 0.55, 0.30, 0.16, 0.22, (0.08, 0.09, 0.09)), ("rect", 0.0, 0.62, 1.0, 0.18, (0.12, 0.13, 0.13))]
        elif i == 1:
            el += [("rect", 0.0, 0.72, 1.0, 0.10, (0.32, 0.34, 0.36)), ("rect", 0.2, 0.15, 0.10, 0.50, (0.26, 0.28, 0.28)), ("rect", 0.62, 0.15, 0.10, 0.50, (0.26, 0.28, 0.28)),
                   ("poly", [(0, 0), (1, 0), (1, 0.15), (0, 0.22)], (0.14, 0.15, 0.16))]
        elif i == 2:
            el += [("rect", 0.05, 0.1, 0.25, 0.75, (0.24, 0.24, 0.21)), ("rect", 0.36, 0.1, 0.25, 0.60, (0.21, 0.21, 0.18)), ("rect", 0.75, 0.0, 0.25, 0.9, (0.10, 0.10, 0.09))]
        else:
            el += [("poly", [(0, 0), (1, 0), (0.7, 0.45), (0.3, 0.45)], (0.12, 0.13, 0.15)), ("rect", 0.42, 0.45, 0.16, 0.30, (0.03, 0.03, 0.04)),
                   ("ellipse", 0.5, 0.52, 0.035, 0.10, (0.16, 0.17, 0.19))]
        el += [("text", names[i], 0.04, 0.92, 0.07, (0.85, 0.9, 0.85), "mono", "l", 0.6), ("circle", 0.94, 0.92, 0.03, (0.9, 0.1, 0.1))]
    el += [("view", 0, 0, 1, 1), ("text", "14.11.  23:47:12", 0.985, 0.03, 0.03, (0.85, 0.9, 0.85), "mono", "r", 0.4)]
    return el


L("co_cctv", 480, 360, _cctv(), 0.85)
L("co_alarm", 200, 60, [("fill", YEL), ("stripes", 0, 0, 1, 0.18, 14, BK, 0.5), ("text", "ÜBERFALL-ALARM", 0.5, 0.58, 0.36, BK, "black", "c", 0.92)])
L("co_keys", 600, 70, [("fill", (0.93, 0.93, 0.90))] + [("text", t, (i + 0.5) / 6, 0.5, 0.36, INK, "bold", "c", 0.15) for i, t in enumerate(["WC", "LAGER", "SÄULEN", "WASCHBOX", "BÜRO", "HOFTOR"])])
L("co_firstaid", 300, 400, [("fill", (0.05, 0.45, 0.22)), ("rect", 0.22, 0.38, 0.56, 0.42, WH, 0.04), ("rect", 0.44, 0.44, 0.12, 0.30, (0.05, 0.45, 0.22)), ("rect", 0.30, 0.545, 0.40, 0.09, (0.05, 0.45, 0.22)),
                            ("text", "ERSTE HILFE", 0.5, 0.24, 0.075, WH, "black", "c", 0.86), ("text", "PREMIERS SECOURS", 0.5, 0.12, 0.045, WH, "bold", "c", 0.86)], 0.5)
L("co_sani", 300, 170, [("fill", WH), ("rect", 0.26, 0.0, 0.48, 1.0, (0.85, 0.93, 0.97)), ("icon", "drop", 0.5, 0.74, 0.13, (0.10, 0.45, 0.70)),
                        ("text", "HYGIA", 0.5, 0.44, 0.17, (0.08, 0.30, 0.55), "black", "c", 0.42), ("text", "Händedesinfektion", 0.5, 0.24, 0.075, INK, "bold", "c", 0.42),
                        ("text", "500 ml", 0.5, 0.10, 0.06, INK, "regular", "c", 0.3), ("barcode", 0.03, 0.2, 0.18, 0.4),
                        ("text", "Leicht entzündlich.", 0.87, 0.5, 0.05, INK, "regular", "c", 0.22)], 0.5)
L("co_tobacco", 900, 110, [("fill", (0.06, 0.06, 0.07)), ("rect", 0, 0, 1, 0.06, (0.75, 0.62, 0.25)), ("text", "TABAKWAREN", 0.30, 0.55, 0.42, (0.85, 0.72, 0.35), "cond", "c", 0.5),
                           ("text", "Abgabe nur ab 18 Jahren  ·  Ausweis bereithalten", 0.74, 0.55, 0.20, WH, "bold", "c", 0.46)], 0.5)
L("co_impulse", 360, 110, [("fill", YEL), ("text", "No öppis?", 0.36, 0.55, 0.40, RED, "script", "c", 0.6), ("circle", 0.84, 0.5, 0.36, RED),
                           ("text", "ab 1.50", 0.84, 0.5, 0.20, WH, "black", "c", 0.24, 8)])
L("co_poster", 300, 424, [("grad", (0.20, 0.12, 0.07), (0.42, 0.26, 0.14)), ("text", "KAFI +", 0.5, 0.86, 0.10, CR, "impact", "c", 0.86), ("text", "GIPFELI", 0.5, 0.73, 0.10, CR, "impact", "c", 0.86),
                          ("icon", "cup", 0.5, 0.48, 0.13, CR, (0.75, 0.55, 0.3)), ("circle", 0.5, 0.20, 0.13, YEL), ("text", "4.50", 0.5, 0.20, 0.085, RED, "black", "c", 0.38),
                          ("text", "Rigiblick Frühaufsteher-Kombi  ·  05–09 Uhr", 0.5, 0.04, 0.024, CR, "bold", "c", 0.92)], 0.4)
L("co_staff", 300, 90, [("fill", WH), ("rect", 0, 0, 1, 1, RED), ("rect", 0.015, 0.05, 0.97, 0.90, WH), ("text", "NUR FÜR PERSONAL", 0.5, 0.60, 0.30, RED, "black", "c", 0.9),
                        ("text", "Kein Zutritt  ·  Accès interdit", 0.5, 0.22, 0.17, INK, "bold", "c", 0.9)])
L("co_tray", 300, 220, [("fill", G), ("icon", "mountain", 0.5, 0.66, 0.16, WH, G), ("text", "RIGIBLICK", 0.5, 0.36, 0.13, WH, "black", "c", 0.8),
                        ("text", "Merci  ·  Danke  ·  Grazie", 0.5, 0.16, 0.07, (0.85, 0.93, 0.87), "bold", "c", 0.86)], 0.7)


# ================================================================================================ sales counter

CH, CTOP = 1.00, 0.04       # counter height, thickness of the top


def _top(W, x=0.0, d=0.80, y=0.0):
    T.box((W, d, CTOP), (x, y, CH - CTOP / 2), M("LaminateBeech"), bevel=0.005, name="top")
    T.box((W - 0.004, 0.006, CTOP - 0.01), (x, y - d / 2 - 0.0015, CH - CTOP / 2), M("PlasticDark"), bevel=0.001)       # edge band, customer side


def _front(x0, x1, z0=0.10, z1=0.96, trims=True):
    w, xc = x1 - x0, (x0 + x1) / 2
    T.box((w, 0.018, z1 - z0), (xc, -0.341, (z0 + z1) / 2), M("PaintGreen"), bevel=0.002, name="front")
    if trims:
        T.box((w, 0.006, 0.05), (xc, -0.352, 0.135), M("Aluminium"), bevel=0.0015)          # kick strip
        T.box((w, 0.014, 0.045), (xc, -0.355, 0.60), M("RubberGrey"), bevel=0.006)          # trolley bumper


def _carcass(W, right_end=False):
    grey = M("LaminateGrey")
    T.box((W, 0.60, 0.10), (0, 0.02, 0.05), M("PlasticBlack"), bevel=0.003, name="plinth")
    T.box((0.018, 0.70, 0.86), (-(W / 2 - 0.009), 0, 0.53), grey, bevel=0.002)
    T.box((0.018, 0.70, 0.86), (W / 2 - 0.009, 0, 0.53), M("PaintGreen") if right_end else grey, bevel=0.002)
    T.box((W - 0.036, 0.68, 0.018), (0, 0.005, 0.109), grey, bevel=0.002)
    T.box((W - 0.036, 0.008, 0.84), (0, -0.328, 0.54), grey, bevel=0.001)                  # inner face of the front


def _receipt_rolls(x, y, z, n=4):
    for i in range(n):
        c = (x + (i % 2) * 0.085, y + (i // 2) * 0.085, z + 0.029)
        T.cyl(0.039, 0.057, c, M("Paper"), seg=16, bevel=0.002)
        T.cyl(0.008, 0.059, c, M("PlasticDark"), seg=8, bevel=0)


@asset("counter_straight", "checkout", "Sales counter, straight module 1.2 m (Rigiblick green, laminate top)", dims=(1.20, 0.81, 1.00), collider="box", maxmats=14,
       budget=6000, interact="staff side (+Y) has open shelf compartments", notes="customer side -Y; modules butt together; top at 1.00 m")
def counter_straight():
    grey = M("LaminateGrey")
    _carcass(1.20)
    _front(-0.60, 0.60)
    _top(1.20)
    T.box((0.018, 0.66, 0.84), (0, 0.01, 0.54), grey, bevel=0.002)
    for x in (-0.295, 0.295):
        T.box((0.555, 0.52, 0.018), (x, -0.06, 0.52), grey, bevel=0.002)
    T.box((1.164, 0.018, 0.06), (0, 0.341, 0.93), grey, bevel=0.002)
    m, r = LP.use("co_logo")
    T.quad(0.90, 0.15, (0, -0.3505, 0.80), m, r)
    T.frame((0.92, 0.17), 0.012, 0.006, (0, -0.352, 0.80), M("Aluminium"), bevel=0.001)
    # things kept under the counter
    T.box((0.32, 0.26, 0.20), (-0.33, 0.12, 0.218), M("Cardboard"), bevel=0.003)
    T.box((0.05, 0.262, 0.002), (-0.33, 0.12, 0.319), M("PaperBrown"), bevel=0)
    _receipt_rolls(-0.42, 0.02, 0.529)
    for i in range(6):
        T.box((0.34, 0.42, 0.006), (0.30 + (i % 2) * 0.006, 0.07, 0.122 + i * 0.0062), M("PaperBrown"), bevel=0.001, rot=(0, 0, (i % 3 - 1) * 1.5))
    T.box((0.07, 0.27, 0.30), (0.12, 0.05, 0.679), M("PlasticDark"), bevel=0.004)
    T.box((0.07, 0.27, 0.30), (0.20, 0.05, 0.679), M("PlasticBlack"), bevel=0.004, rot=(0, -4, 0))
    for x in (0.12, 0.20):
        T.cyl(0.011, 0.004, (x, 0.187, 0.60), M("Aluminium"), seg=10, axis='y', bevel=0.001)
    T.cyl(0.03, 0.005, (0.42, 0.26, CH + 0.0015), M("PlasticBlack"), seg=16, bevel=0.001)       # cable grommet
    T.cyl(0.012, 0.006, (0.42, 0.26, CH + 0.0015), M("PlasticDark"), seg=8, bevel=0)


@asset("counter_end", "checkout", "Sales counter, end module with customer bag shelf and lockable staff drawer", dims=(1.20, 0.81, 1.00), collider="box", maxmats=14,
       budget=7000, interact="staff drawer slides out to +Y (part drawer, 0.40 m, lockable)", notes="customer side -Y, finished end on +X; bag niche 0.80 x 0.32 at 0.47 m")
def counter_end():
    grey, green = M("LaminateGrey"), M("PaintGreen")
    _carcass(1.20, right_end=True)
    _top(1.20)
    # front with the recessed bag shelf
    _front(-0.60, 0.60, 0.10, 0.46)
    _front(-0.60, 0.60, 0.78, 0.96, trims=False)
    _front(-0.60, -0.50, 0.46, 0.78, trims=False)
    _front(0.30, 0.60, 0.46, 0.78, trims=False)
    T.box((0.80, 0.25, 0.012), (-0.10, -0.225, 0.466), M("Aluminium"), bevel=0.002)
    T.box((0.80, 0.012, 0.32), (-0.10, -0.106, 0.62), M("PaintAnthracite"), bevel=0.001)
    T.box((0.80, 0.24, 0.012), (-0.10, -0.228, 0.774), M("PaintAnthracite"), bevel=0.001)
    for x in (-0.494, 0.294):
        T.box((0.012, 0.24, 0.30), (x, -0.228, 0.62), M("PaintAnthracite"), bevel=0.001)
    T.tube([(-0.49, -0.352, 0.478), (-0.49, -0.352, 0.498), (0.29, -0.352, 0.498), (0.29, -0.352, 0.478)], 0.006, (0, 0, 0), M("Chrome"), seg=8, smooth=0)
    m, r = LP.use("co_bagprice")
    T.quad(0.16, 0.088, (0.45, -0.3505, 0.62), m, r)
    T.frame((0.172, 0.10), 0.006, 0.004, (0.45, -0.352, 0.62), M("Aluminium"), bevel=0.001)
    # staff side
    T.box((0.018, 0.66, 0.84), (0, 0.01, 0.54), grey, bevel=0.002)
    T.box((0.555, 0.40, 0.018), (-0.295, 0.0, 0.52), grey, bevel=0.002)
    T.box((0.555, 0.52, 0.018), (0.295, -0.06, 0.60), grey, bevel=0.002)
    T.box((0.573, 0.018, 0.06), (-0.2955, 0.341, 0.93), grey, bevel=0.002)
    T.part("drawer", (0.295, 0.35, 0.87), slide=(0, 0.40, 0))
    T.box((0.565, 0.018, 0.16), (0.295, 0.341, 0.872), green, bevel=0.003, part="drawer")
    T.tube([(0.215, 0.35, 0.89), (0.215, 0.372, 0.89), (0.375, 0.372, 0.89), (0.375, 0.35, 0.89)], 0.005, (0, 0, 0), M("Chrome"), seg=8, smooth=0, part="drawer")
    T.cyl(0.011, 0.008, (0.52, 0.352, 0.915), M("Chrome"), seg=14, axis='y', bevel=0.001, part="drawer")
    T.box((0.003, 0.004, 0.009), (0.52, 0.3565, 0.915), M("PlasticDark"), bevel=0, part="drawer")
    T.box((0.52, 0.50, 0.008), (0.295, 0.085, 0.808), grey, bevel=0.001, part="drawer")
    for x in (0.039, 0.551):
        T.box((0.008, 0.50, 0.12), (x, 0.085, 0.864), grey, bevel=0.001, part="drawer")
    T.box((0.52, 0.008, 0.12), (0.295, -0.161, 0.864), grey, bevel=0.001, part="drawer")
    for i in range(5):                                                                    # coin rolls, cash bag, float tin
        T.cyl(0.012, 0.07, (0.09 + i * 0.027, 0.24, 0.824), M("Paper") if i % 2 else M("PaperBrown"), seg=10, axis='y', bevel=0.002, part="drawer")
    T.soft((0.20, 0.13, 0.05), (0.40, 0.20, 0.838), M("PaintAnthracite"), puff=0.7, wrinkle=0.004, seed=4, res=8, part="drawer")
    T.box((0.20, 0.14, 0.07), (0.17, 0.02, 0.848), M("Aluminium"), bevel=0.006, part="drawer")
    T.tube([(0.13, 0.02, 0.884), (0.13, 0.02, 0.898), (0.21, 0.02, 0.898), (0.21, 0.02, 0.884)], 0.003, (0, 0, 0), M("Chrome"), seg=6, smooth=0, part="drawer")
    # stock under the counter
    _receipt_rolls(-0.46, -0.06, 0.529)
    T.box((0.30, 0.24, 0.22), (-0.30, 0.10, 0.228), M("Cardboard"), bevel=0.003)
    T.box((0.05, 0.242, 0.002), (-0.30, 0.10, 0.339), M("PaperBrown"), bevel=0)
    T.box((0.24, 0.30, 0.16), (0.30, 0.02, 0.198), M("PlasticDark"), bevel=0.01)
    T.box((0.22, 0.28, 0.006), (0.30, 0.02, 0.279), M("PlasticBlack"), bevel=0.002)


@asset("counter_corner", "checkout", "Sales counter, corner module with chamfered outer corner and poster frame", dims=(0.80, 0.80, 1.00), collider="box",
       budget=4000, notes="customer sides are -Y and -X; the next straight modules join on +X and on +Y (their fronts then face -Y and -X)")
def counter_corner():
    a, c = 0.35, 0.15      # half body, start of the chamfer

    def poly(o, cc):
        return [(-o + cc, -o), (0.40, -o), (0.40, 0.40), (-o, 0.40), (-o, -o + cc)]
    plate(poly(0.31, 0.19), 0.10, 0.05, M("PlasticBlack"), bevel=0.003, name="plinth")
    plate(poly(a, 0.20), 0.86, 0.53, M("PaintGreen"), bevel=0.003, name="body")
    plate(poly(0.40, 0.20), CTOP, CH - CTOP / 2, M("LaminateBeech"), bevel=0.005, name="top")
    # trims on the three customer faces
    for at, rz, w in (((0.125, -0.352, 0), 0, 0.55), ((-0.352, 0.125, 0), -90, 0.55), ((-0.2535, -0.2535, 0), -45, 0.27)):
        T.box((w, 0.006, 0.05), (at[0], at[1], 0.135), M("Aluminium"), bevel=0.0015, rot=(0, 0, rz))
        T.box((w, 0.014, 0.045), (at[0], at[1], 0.60), M("RubberGrey"), bevel=0.006, rot=(0, 0, rz))
    for x, y in ((-0.152, -0.352), (-0.352, -0.152)):                                      # steel corner guards
        T.cyl(0.008, 0.80, (x, y, 0.54), M("SteelBrushed"), seg=8, bevel=0.002)
    # poster frame on the chamfer
    rot = (0, 0, -45)
    cpos = (-0.251, -0.251, 0.80)
    T.box((0.23, 0.008, 0.31), offset(cpos, rot, (0, -0.004, 0)), M("Aluminium"), bevel=0.002, rot=rot)
    m, r = LP.use("co_poster")
    T.quad(0.205, 0.29, offset(cpos, rot, (0, -0.0085, 0)), m, r, rot=rot)


@asset("counter_staff_gate", "checkout", "Staff gate: swing gate with lift-up counter flap between two posts", dims=(0.90, 0.80, 1.00), collider="compound", budget=6000,
       interact="gate swings to the staff side (part gate, hinge at -X post, 95 deg); flap lifts (part flap, hinge on the -X edge, 95 deg)",
       notes="closes a 0.90 m gap in the counter line; customer side -Y")
def counter_staff_gate():
    steel, green = M("SteelBrushed"), M("PaintGreen")
    for sx in (-1, 1):
        T.box((0.04, 0.04, 0.955), (sx * 0.43, -0.30, 0.4775), steel, bevel=0.004)
        T.box((0.07, 0.11, 0.006), (sx * 0.415, -0.30, 0.003), steel, bevel=0.001)
        for dx, dy in ((0, -0.04), (0, 0.04)):
            T.cyl(0.006, 0.004, (sx * 0.415 + dx, -0.30 + dy, 0.007), M("Chrome"), seg=6, bevel=0.001)
        T.box((0.04, 0.70, 0.03), (sx * 0.43, 0.03, 0.941), steel, bevel=0.003)             # flap support rails
        T.box((0.04, 0.04, 0.955), (sx * 0.43, 0.36, 0.4775), steel, bevel=0.004)
    T.box((0.02, 0.012, 0.05), (0.40, -0.30, 0.55), steel, bevel=0.002)                     # latch keep
    # gate leaf
    T.part("gate", (-0.405, -0.30, 0.0), (0, 0, 1), angle=95)
    T.frame((0.80, 0.78), 0.035, 0.03, (0.0, -0.30, 0.52), steel, bevel=0.004, part="gate")
    T.box((0.73, 0.018, 0.71), (0.0, -0.30, 0.52), green, bevel=0.002, part="gate")
    T.box((0.73, 0.004, 0.12), (0.0, -0.311, 0.225), M("Aluminium"), bevel=0.001, part="gate")
    m, r = LP.use("co_staff")
    T.quad(0.34, 0.102, (0.0, -0.3096, 0.74), m, r, part="gate")
    for z in (0.22, 0.82):
        T.cyl(0.012, 0.09, (-0.405, -0.30, z), M("SteelDark"), seg=10, bevel=0.002, part="gate")
    T.box((0.05, 0.012, 0.022), (0.385, -0.30, 0.55), M("Chrome"), bevel=0.003, part="gate")   # bolt
    T.cyl(0.014, 0.03, (0.33, -0.33, 0.55), M("PlasticBlack"), seg=12, axis='y', bevel=0.004, part="gate")
    T.cyl(0.014, 0.03, (0.33, -0.27, 0.55), M("PlasticBlack"), seg=12, axis='y', bevel=0.004, part="gate")
    # counter flap
    T.part("flap", (-0.45, 0.0, CH - CTOP), (0, 1, 0), angle=-95)
    T.box((0.895, 0.80, CTOP), (0.0, 0.0, CH - CTOP / 2), M("LaminateBeech"), bevel=0.005, part="flap")
    T.box((0.89, 0.006, CTOP - 0.01), (0.0, -0.4015, CH - CTOP / 2), M("PlasticDark"), bevel=0.001, part="flap")
    T.cyl(0.007, 0.76, (-0.445, 0.0, CH - CTOP - 0.004), M("SteelDark"), seg=8, axis='y', bevel=0.001, part="flap")
    T.box((0.10, 0.03, 0.004), (0.36, 0.30, CH + 0.001), M("Chrome"), bevel=0.001, part="flap")   # flush pull
    T.collider((-0.43, 0.03, 0.48), (0.04, 0.70, 0.96))
    T.collider((0.43, 0.03, 0.48), (0.04, 0.70, 0.96))


# ================================================================================================ POS peripherals

@asset("barcode_scanner", "checkout", "Handheld barcode scanner in its stand, coiled cable", dims=(0.14, 0.26, 0.23), tol=0.15, collider="box", budget=5000,
       interact="scanner gun lifts out of the stand (part gun); scan window is the red face", notes="stands on the counter, scan window faces -Y")
def barcode_scanner():
    black, dark = M("PlasticBlack"), M("PlasticDark")
    T.lathe([(0, 0), (0.05, 0), (0.054, 0.004), (0.052, 0.012), (0.03, 0.018), (0, 0.019)], (0, 0.02, 0), dark, seg=24, scale=(0.9, 1.25, 1))
    T.cyl(0.045, 0.002, (0, 0.02, 0.001), M("Rubber"), seg=16, bevel=0)
    T.tube([(0, 0.05, 0.015), (0, 0.062, 0.06), (0, 0.055, 0.10), (0, 0.035, 0.118)], 0.008, (0, 0, 0), M("SteelDark"), seg=10)
    T.box((0.052, 0.05, 0.03), (0, 0.022, 0.118), dark, bevel=0.008, seg=2, rot=(-20, 0, 0))               # cradle cup
    T.part("gun", (0, 0.02, 0.12), slide=(0, -0.05, 0.12))
    c, rot = (0, 0.012, 0.150), (-20, 0, 0)
    T.box((0.034, 0.04, 0.10), c, black, bevel=0.012, seg=3, rot=rot, part="gun")                            # handle
    T.box((0.012, 0.01, 0.03), offset(c, rot, (0, -0.022, 0.02)), M("PlasticOrange"), bevel=0.004, rot=rot, part="gun")   # trigger
    h, hr = offset(c, rot, (0, -0.012, 0.068)), (28, 0, 0)
    T.box((0.066, 0.10, 0.052), h, black, bevel=0.016, seg=3, rot=hr, part="gun")                            # head
    T.box((0.058, 0.02, 0.044), offset(h, hr, (0, -0.045, 0)), dark, bevel=0.008, seg=2, rot=hr, part="gun")
    T.box((0.046, 0.003, 0.03), offset(h, hr, (0, -0.0555, 0)), M.gloss("CheckoutScanWindow", (0.30, 0.01, 0.01)), bevel=0.001, rot=hr, part="gun")
    T.box((0.03, 0.002, 0.003), offset(h, hr, (0, -0.0572, 0)), M("LedRed"), bevel=0, rot=hr, part="gun")
    T.box((0.01, 0.006, 0.004), offset(h, hr, (0, 0.02, 0.0265)), M("LedGreen"), bevel=0.001, rot=hr, part="gun")
    T.box((0.03, 0.04, 0.003), offset(h, hr, (0, -0.01, 0.0265)), M("RubberGrey"), bevel=0.001, rot=hr, part="gun")
    foot = offset(c, rot, (0, 0, -0.052))
    T.cyl(0.009, 0.02, foot, dark, seg=10, bevel=0.002, rot=rot, part="gun")
    coil([foot, (0.03, 0.06, 0.07), (0.07, 0.10, 0.02), (0.085, 0.15, 0.008), (0.06, 0.19, 0.007)], 0.006, 30, 0.0017, M("Rubber"), part="gun")
    T.tube([(0.06, 0.19, 0.007), (0.03, 0.21, 0.004), (-0.02, 0.215, 0.004)], 0.0025, (0, 0, 0), M("Rubber"), seg=6, part="gun")


@asset("card_terminal", "checkout", "Card payment terminal with keypad on a swivel tilt stand", dims=(0.12, 0.21, 0.20), tol=0.15, collider="box", budget=5000,
       interact="customer pays here: keypad, card slot at the bottom edge, contactless on the screen", notes="screen faces -Y (the customer); stands on the counter")
def card_terminal():
    black, dark = M("PlasticBlack"), M("PlasticDark")
    T.cyl(0.055, 0.012, (0, 0.03, 0.006), dark, seg=24, bevel=0.004)
    T.cyl(0.05, 0.002, (0, 0.03, 0.001), M("Rubber"), seg=16, bevel=0)
    T.cyl(0.014, 0.075, (0, 0.03, 0.05), M("SteelDark"), seg=14, bevel=0.002)
    T.cyl(0.02, 0.05, (0, 0.03, 0.092), dark, seg=14, axis='x', bevel=0.004)
    c, rot = (0, 0.0, 0.115), (-52, 0, 0)
    T.box((0.07, 0.006, 0.13), offset(c, rot, (0, 0.02, -0.005)), M("SteelDark"), bevel=0.002, rot=rot)        # cradle plate
    T.box((0.084, 0.03, 0.172), c, black, bevel=0.01, seg=3, rot=rot)                                          # terminal
    T.box((0.084, 0.05, 0.055), offset(c, rot, (0, 0.012, 0.062)), black, bevel=0.012, seg=3, rot=rot)         # printer hump
    T.box((0.06, 0.004, 0.003), offset(c, rot, (0, -0.002, 0.0895)), M("SteelDark"), bevel=0.0005, rot=rot)  # tear bar
    T.box((0.07, 0.003, 0.054), offset(c, rot, (0, -0.0155, 0.04)), M("PlasticGlossBlack"), bevel=0.001, rot=rot)
    m, r = LP.use("co_terminal")
    T.quad(0.06, 0.0436, offset(c, rot, (0, -0.0173, 0.04)), m, r, rot=rot)
    key = M("PlasticGrey")
    for rr in range(4):
        for cc in range(3):
            T.box((0.017, 0.005, 0.011), offset(c, rot, (-0.022 + cc * 0.022, -0.016, 0.002 - rr * 0.0155)), key, bevel=0.0018, seg=1, rot=rot, name="key")
    for cc, mm in enumerate(("PlasticRed", "PlasticYellow", "PlasticGreen")):
        T.box((0.017, 0.005, 0.011), offset(c, rot, (-0.022 + cc * 0.022, -0.016, -0.063)), M(mm), bevel=0.0018, seg=1, rot=rot, name="key")
    T.box((0.06, 0.012, 0.004), offset(c, rot, (0, -0.004, -0.0855)), M("ScreenOff"), bevel=0.001, rot=rot)     # chip card slot
    T.box((0.004, 0.036, 0.11), offset(c, rot, (0.0425, 0.0, -0.01)), M("ScreenOff"), bevel=0.001, rot=rot)     # swipe slot
    for i in range(4):
        T.box((0.004, 0.002, 0.003), offset(c, rot, (-0.012 + i * 0.008, -0.0155, 0.073)), M("LedGreen" if i == 0 else "PlasticDark"), bevel=0, rot=rot)
    T.tube([offset(c, rot, (0, 0.016, -0.07)), (0.0, 0.05, 0.03), (0.02, 0.085, 0.006), (0.05, 0.11, 0.004)], 0.003, (0, 0, 0), M("Rubber"), seg=6)


@asset("receipt_printer", "checkout", "Thermal receipt printer with paper tongue and a curled receipt", dims=(0.145, 0.22, 0.25), tol=0.15, collider="box", budget=4000,
       interact="prints the receipt; tear it off (part receipt lifts away)", notes="paper exits at the top front; faces -Y")
def receipt_printer():
    dark, black = M("PlasticDark"), M("PlasticBlack")
    T.box((0.145, 0.195, 0.125), (0, 0.01, 0.0685), dark, bevel=0.012, seg=3)
    for x in (-0.055, 0.055):
        for y in (-0.06, 0.08):
            T.cyl(0.01, 0.007, (x, y, 0.0035), M("Rubber"), seg=10, bevel=0.002)
    T.box((0.132, 0.135, 0.01), (0, 0.04, 0.133), black, bevel=0.004)                            # paper lid
    T.box((0.03, 0.012, 0.008), (0.045, -0.033, 0.134), M("PlasticGrey"), bevel=0.003)           # lid release
    T.box((0.10, 0.008, 0.004), (0, -0.05, 0.1315), M("ScreenOff"), bevel=0.001)                 # exit slot
    T.box((0.10, 0.002, 0.006), (0, -0.045, 0.134), M("SteelBrushed"), bevel=0.0005)             # tear bar
    T.box((0.13, 0.004, 0.03), (0, -0.0885, 0.11), black, bevel=0.002)
    T.cyl(0.006, 0.004, (0.045, -0.091, 0.11), M("PlasticGrey"), seg=10, axis='y', bevel=0.001)  # feed
    T.box((0.006, 0.003, 0.003), (-0.05, -0.091, 0.115), M("LedGreen"), bevel=0)
    T.box((0.006, 0.003, 0.003), (-0.035, -0.091, 0.115), M("PlasticBlack"), bevel=0)
    T.grille(0.07, 0.05, 6, (0.0735, 0.03, 0.06), black, depth=0.004, rot=(0, 0, 90))
    T.tube([(0.03, 0.105, 0.03), (0.03, 0.125, 0.012), (0.01, 0.135, 0.004), (-0.04, 0.13, 0.004)], 0.0035, (0, 0, 0), M("Rubber"), seg=6)
    T.part("receipt", (0, -0.05, 0.132), slide=(0, -0.06, 0.10))
    strip("co_receipt", [(0, -0.05, 0.131), (0, -0.054, 0.165), (0, -0.05, 0.205), (0, -0.036, 0.245)], 0.078, smooth=4, part="receipt")
    # an older receipt left curling on the lid
    pts = []
    for i in range(22):
        a = math.radians(-60 + i * 30)
        rr = 0.021 - i * 0.0006
        pts.append((0, 0.06 + rr * math.cos(a), 0.138 + 0.022 + rr * math.sin(a)))
    strip("co_receipt", [(0, -0.01, 0.1392)] + pts, 0.078, rot=(0, 0, 0), at=(0.012, 0.0, 0))


@asset("receipt_spike", "checkout", "Receipt spike with impaled till slips", dims=(0.15, 0.15, 0.16), tol=0.2, collider="none", budget=2500)
def receipt_spike():
    T.cyl(0.042, 0.012, (0, 0, 0.006), M("PaintBlack"), seg=24, bevel=0.004)
    T.cyl(0.036, 0.002, (0, 0, 0.001), M("Rubber"), seg=14, bevel=0)
    T.cyl(0.005, 0.008, (0, 0, 0.016), M("Chrome"), seg=10, bevel=0.002)
    T.cyl(0.0016, 0.135, (0, 0, 0.0855), M("Chrome"), seg=8, bevel=0, r2=0.0004)
    for i, a in enumerate((12, 75, -40, 130, 20, -95, 55, -15)):
        z = 0.022 + i * 0.0045
        d = 0.004 + (i % 3) * 0.002
        if i % 3 == 2:
            T.box((0.074, 0.105, 0.0006), (0, 0, z), M("Paper") if i % 2 else M.paint("CheckoutSlipYellow", (0.95, 0.90, 0.55)), bevel=0, rot=((i % 2) * 6 - 3, 4, a))
        else:
            strip("co_receipt", [(0, -0.065, -d), (0, -0.03, 0), (0, 0.03, 0), (0, 0.065, -d * 0.6)], 0.056, at=(0, 0, z), rot=(0, 0, a), smooth=3)
    strip("co_receipt", [(0, -0.06, -0.012), (0, -0.03, 0.0), (0, 0.02, 0.004), (0, 0.06, 0.018)], 0.056, at=(0, 0, 0.066), rot=(0, 0, 28), smooth=3)


@asset("coin_tray", "checkout", "Change dish with nubbed coin field and advert inlay", dims=(0.20, 0.16, 0.022), tol=0.15, collider="none", budget=4000,
       interact="change is handed over here")
def coin_tray():
    plate(T.rounded_rect(0.19, 0.15, 0.022), 0.008, 0.004, M("PlasticBlack"), bevel=0.002)
    o = T.rounded_rect(0.182, 0.142, 0.02, n=4)
    T.tube([(x, y, 0.011) for x, y in o], 0.007, (0, 0, 0), M("PlasticGlossBlack"), seg=8, closed=True, smooth=0)
    label_up("co_tray", 0.075, 0.105, (-0.045, 0, 0.0088))
    T.box((0.082, 0.112, 0.002), (0.043, 0, 0.009), M("RubberGrey"), bevel=0.0008)
    for i in range(7):
        for j in range(9):
            T.cyl(0.0028, 0.003, (0.010 + i * 0.011, -0.046 + j * 0.0115, 0.0112), M("RubberGrey"), seg=5, bevel=0)
    coin((0.03, 0.01, 0.0137), 0.0115, M("Chrome"), (0, 0, 0))
    coin((0.052, -0.02, 0.0137), 0.0105, M("Brass"), (0, 0, 30))
    coin((0.06, 0.03, 0.0137), 0.0135, M("Chrome"), (0, 0, 0))
    coin((0.044, 0.004, 0.0153), 0.0095, M("Brass"), (6, 3, 0))


@asset("counter_mat", "checkout", "Counter mat with lottery advert (rubber backed)", dims=(0.44, 0.31, 0.004), tol=0.3, collider="none", budget=1200, lod=False,
       notes="lies on the counter in front of the till")
def counter_mat():
    plate(T.rounded_rect(0.44, 0.31, 0.02), 0.0025, 0.00125, M("Rubber"), bevel=0.0008, seg=1)
    label_up("co_mat", 0.42, 0.29, (0, 0, 0.0031), )


@asset("lottery_stand", "checkout", "Scratch-card stand: three acrylic tiers with invented lottery tickets", dims=(0.38, 0.22, 0.42), tol=0.12, collider="box", budget=5000,
       interact="sell a scratch card (take a ticket from a tier)", notes="stands on the counter, faces the customer (-Y)")
def lottery_stand():
    clear = M("ClearPlastic")
    T.box((0.38, 0.21, 0.012), (0, 0, 0.006), M("PlasticBlack"), bevel=0.004)
    for sx in (-1, 1):
        side_profile([(-0.10, 0.012), (0.10, 0.012), (0.10, 0.34), (0.04, 0.34), (-0.10, 0.08)], 0.004, sx * 0.184, clear, bevel=0.001, name="side")
    for k in range(3):
        y, z = -0.062 + k * 0.058, 0.022 + k * 0.085
        mk = T.mark()
        T.box((0.364, 0.045, 0.004), (0, 0, 0), clear, bevel=0.001)
        T.box((0.364, 0.003, 0.03), (0, -0.021, 0.015), clear, bevel=0.001)
        T.box((0.364, 0.003, 0.115), (0, 0.021, 0.058), clear, bevel=0.001)
        for i in range(4):
            x = -0.135 + i * 0.09
            lid = "co_ticket%d" % ((i + k) % 4)
            m, r = LP.use(lid)
            pl = LP.sub(r, 0.02, 0.02, 0.05, 0.05)
            n = (9, 6, 11, 4)[(i + 2 * k) % 4]
            T.mapped_box((0.076, 0.0012 * n, 0.112), (x, 0.019 - 0.0006 * n, 0.060), m, dict(front=r, back=pl, left=pl, right=pl, top=pl, bottom=pl), bevel=0.0004)
            T.box((0.003, 0.03, 0.05), (x + 0.044, 0.004, 0.027), clear, bevel=0.0008)
        T.move(T.since(mk), rot=(-14, 0, 0))
        T.move(T.since(mk), by=(0, y, z))
    T.box((0.372, 0.012, 0.09), (0, 0.092, 0.372), M("PaintYellow"), bevel=0.003)
    m, r = LP.use("co_lotto_header")
    T.quad(0.36, 0.0857, (0, 0.0855, 0.372), m, r)


# ================================================================================================ tobacco, impulse

@asset("tobacco_gantry", "checkout", "Tobacco gantry behind the counter: stocked display with roller shutter on a base cabinet", dims=(1.80, 0.46, 2.40), collider="box",
       budget=40000, maxmats=18, interact="roller shutter (part shutter) pulls down 1.16 m to lock the tobacco away; packs are sold from the shelves",
       notes="built open (shop is open). To close: slide the part down by 1.16 m and stretch it, or scale its local Z by 8.9 about its pivot (the roll axis at the top). Back against the wall.")
def tobacco_gantry():
    body, green = M("PaintAnthracite"), M("PaintGreen")
    # base cabinet
    T.box((1.80, 0.39, 0.10), (0, 0.03, 0.05), M("PlasticBlack"), bevel=0.003)
    T.box((1.80, 0.43, 0.77), (0, 0.01, 0.485), body, bevel=0.003)
    T.box((1.80, 0.46, 0.03), (0, -0.005, 0.885), M("LaminateBeech"), bevel=0.004)
    for i in range(3):
        x = -0.60 + i * 0.60
        T.box((0.588, 0.018, 0.74), (x, -0.214, 0.485), green, bevel=0.003)
        T.cyl(0.006, 0.16, (x + 0.24, -0.238, 0.70), M("Chrome"), seg=8, bevel=0.002)
        for dz in (-0.06, 0.06):
            T.cyl(0.004, 0.02, (x + 0.24, -0.228, 0.70 + dz), M("Chrome"), seg=6, axis='y', bevel=0.001)
        T.cyl(0.009, 0.006, (x + 0.24, -0.224, 0.80), M("Chrome"), seg=10, axis='y', bevel=0.001)
    # upper display
    for sx in (-1, 1):
        T.box((0.03, 0.30, 1.50), (sx * 0.885, 0.075, 1.65), body, bevel=0.003)
        T.box((0.022, 0.03, 1.32), (sx * 0.859, -0.058, 1.56), M("Aluminium"), bevel=0.002)      # shutter guides
    T.box((1.74, 0.012, 1.50), (0, 0.219, 1.65), M("PaintGrey"), bevel=0.001)
    T.box((1.80, 0.32, 0.18), (0, 0.065, 2.31), body, bevel=0.004)                               # shutter box
    m, r = LP.use("co_tobacco")
    T.quad(1.60, 0.1956, (0, -0.0955, 2.305), m, r)
    T.box((1.70, 0.014, 0.008), (0, -0.03, 2.216), M("LightWarm"), bevel=0.002)
    ids = ["smokes_red", "smokes_blue", "smokes_gold"]
    for i in range(6):
        z = 0.975 + i * 0.19
        T.box((1.74, 0.17, 0.012), (0, 0.13, z - 0.006), M("SteelBrushed"), bevel=0.002)
        T.box((1.74, 0.003, 0.03), (0, 0.0445, z + 0.013), M("ClearPlastic"), bevel=0.0008)
        T.box((1.74, 0.004, 0.028), (0, 0.043, z - 0.016), M("PlasticLight"), bevel=0.001)
        mm, rr = LP.use(("price_a", "price_b", "price_c")[i % 3])
        T.quad(1.72, 0.024, (0, 0.0408, z - 0.016), mm, rr)
        PL.row(ids[i % 3:] + ids[:i % 3], -0.855, 0.855, 0.05, z, depth=0.15, seg=8, max_deep=2, seed=30 + i, fill=0.9, jitter=0.001)
    # roller shutter (rolled up)
    T.part("shutter", (0, -0.058, 2.222), slide=(0, 0, -1.16))
    for i in range(4):
        T.box((1.70, 0.008, 0.023), (0, -0.058, 2.21 - i * 0.024), M("Aluminium"), bevel=0.003, part="shutter")
    T.box((1.70, 0.016, 0.04), (0, -0.058, 2.095), M("Aluminium"), bevel=0.004, part="shutter")
    T.box((0.16, 0.006, 0.018), (0, -0.068, 2.095), M("PlasticBlack"), bevel=0.003, part="shutter")
    T.cyl(0.009, 0.006, (0.30, -0.067, 2.095), M("Chrome"), seg=10, axis='y', bevel=0.001, part="shutter")
    T.box((1.70, 0.012, 0.006), (0, -0.058, 2.073), M("Rubber"), bevel=0.002, part="shutter")


def lighter(at, mat, part="main"):
    x, y, z = at
    T.box((0.024, 0.012, 0.062), (x, y, z + 0.031), mat, bevel=0.004, seg=1, part=part, name="lighter")
    T.box((0.022, 0.0115, 0.014), (x, y, z + 0.068), M("Chrome"), bevel=0.002, seg=1, part=part)
    T.box((0.009, 0.009, 0.007), (x + 0.006, y, z + 0.077), M("PlasticRed"), bevel=0.002, seg=1, part=part)
    T.cyl(0.0045, 0.009, (x - 0.005, y, z + 0.076), M("SteelDark"), seg=8, axis='y', bevel=0.0005, bseg=1, part=part)


@asset("impulse_display", "checkout", "Counter display with lighters, chewing gum and caramel bars", dims=(0.40, 0.27, 0.37), tol=0.1, collider="box", budget=14000, maxmats=16,
       interact="impulse buys: lighters, gum, bars", notes="stands on the counter, faces the customer (-Y)")
def impulse_display():
    black = M("PlasticBlack")
    T.box((0.40, 0.26, 0.02), (0, 0, 0.01), black, bevel=0.004)
    tops = (0.036, 0.106, 0.176)
    for k, zt in enumerate(tops):
        y = -0.085 + k * 0.085
        T.box((0.38, 0.085, zt - 0.018), (0, y, 0.018 + (zt - 0.018) / 2), black, bevel=0.002)
        T.box((0.38, 0.003, 0.028), (0, y - 0.041, zt + 0.012), M("ClearPlastic"), bevel=0.0008)
    for sx in (-1, 1):
        side_profile([(-0.128, 0.02), (0.128, 0.02), (0.128, 0.30), (0.09, 0.30), (-0.128, 0.075)], 0.004, sx * 0.192, M("ClearPlastic"), bevel=0.001)
    T.box((0.384, 0.004, 0.30), (0, 0.129, 0.17), black, bevel=0.001)
    T.box((0.384, 0.008, 0.09), (0, 0.126, 0.322), M("PaintYellow"), bevel=0.002)
    m, r = LP.use("co_impulse")
    T.quad(0.30, 0.0917, (0, 0.1215, 0.322), m, r)
    # front: caramel bars in stacks, middle: lighters, back: gum
    rng = np.random.default_rng(3)
    for i in range(3):
        for j in range(2):
            for n in range(int(rng.integers(2, 5))):
                PL.put("candy_bar" if (i + j) % 2 else "candy_bar_nut", (-0.122 + i * 0.122 + rng.uniform(-0.002, 0.002), -0.105 + j * 0.039, tops[0] + n * 0.0162),
                       (0, 0, rng.uniform(-3, 3)))
    T.box((0.36, 0.05, 0.018), (0, -0.002, tops[1] + 0.009), M("PlasticDark"), bevel=0.003)
    cols = [M("PlasticRed"), M("PlasticBlue"), M("PlasticGreen"), M("PlasticYellow"), M("PlasticOrange")]
    for j in range(2):
        for i in range(10):
            if (i, j) in ((3, 0), (7, 0), (8, 1)):
                continue
            lighter((-0.153 + i * 0.034, -0.012 + j * 0.02, tops[1] + 0.006), cols[(i + j * 2) % 5])
    PL.row(["gum_pack"], -0.185, 0.185, 0.047, tops[2], depth=0.075, seg=8, max_deep=2, seed=5, fill=0.8)


# ================================================================================================ jars and boxes

JAR = [(0, 0), (0.043, 0), (0.047, 0.005), (0.047, 0.118), (0.039, 0.134), (0.039, 0.150), (0.041, 0.153), (0.036, 0.153), (0.036, 0.134),
       (0.044, 0.117), (0.044, 0.008), (0, 0.008)]


@asset("tip_jar", "checkout", "Tip jar with coins and a handwritten label", dims=(0.095, 0.095, 0.153), tol=0.1, collider="box", budget=3500)
def tip_jar():
    rng = np.random.default_rng(8)
    for i in range(34):
        a, rr = rng.uniform(0, 6.28), 0.036 * math.sqrt(rng.uniform(0, 1))
        z = 0.0095 + (i // 9) * 0.0022 + rng.uniform(0, 0.001)
        coin((rr * math.cos(a), rr * math.sin(a), z), rng.choice([0.0085, 0.0105, 0.0115, 0.0135]), M("Brass") if rng.random() < 0.45 else M("Chrome"),
             (rng.uniform(-9, 9), rng.uniform(-9, 9), 0))
    for a, t in ((0.4, 62), (2.6, 70), (4.4, 55)):                                    # coins leaning on the glass
        coin((0.036 * math.cos(a), 0.036 * math.sin(a), 0.03), 0.0125, M("Chrome"), (t, 0, math.degrees(a) + 90))
    strip("note_10", [(0, 0, -0.015), (0, 0.004, 0.0), (0, 0, 0.015)], 0.06, at=(0.004, 0.0, 0.05), rot=(-40, 12, 25))
    T.lathe(JAR, (0, 0, 0), M("GlassClear"), seg=28, name="glass")
    R = 0.0478
    strip("co_tips", [(R * math.sin(math.radians(a)), -R * math.cos(math.radians(a)), 0.068) for a in range(-44, 45, 11)], 0.055, wdir=(0, 0, 1), path="u")


@asset("charity_box", "checkout", "Charity collection box of an invented mountain-rescue charity", dims=(0.122, 0.10, 0.19), tol=0.1, collider="box", budget=4000)
def charity_box():
    red = M("PaintRed")
    T.box((0.11, 0.09, 0.03), (0, 0, 0.015), red, bevel=0.005)
    T.box((0.11, 0.09, 0.026), (0, 0, 0.173), red, bevel=0.005)
    T.box((0.045, 0.006, 0.002), (0, 0, 0.1865), M("ScreenOff"), bevel=0)
    T.box((0.055, 0.016, 0.0015), (0, 0, 0.1862), M("Chrome"), bevel=0.0004)
    T.frame((0.10, 0.134), 0.003, 0.08, (0, 0, 0.095), M("ClearPlastic"), bevel=0.0008)
    T.box((0.094, 0.003, 0.128), (0, -0.0385, 0.095), M("ClearPlastic"), bevel=0.0008)
    T.box((0.094, 0.003, 0.128), (0, 0.0385, 0.095), M("ClearPlastic"), bevel=0.0008)
    m, r = LP.use("co_charity")
    T.quad(0.088, 0.0745, (0, -0.0405, 0.115), m, r)
    T.quad(0.088, 0.0745, (0, 0.0405, 0.115), m, r, rot=(0, 0, 180))
    rng = np.random.default_rng(2)
    for i in range(22):
        coin((rng.uniform(-0.034, 0.034), rng.uniform(-0.024, 0.024), 0.031 + (i // 7) * 0.002), rng.choice([0.0085, 0.0105, 0.0125]),
             M("Brass") if rng.random() < 0.5 else M("Chrome"), (rng.uniform(-8, 8), rng.uniform(-8, 8), 0))
    strip("note_20", [(0, 0, -0.0125), (0, 0.004, 0.0), (0, 0, 0.0125)], 0.05, at=(0.01, 0.005, 0.045), rot=(-65, 10, -20))
    # padlock on the side of the lid
    T.box((0.004, 0.02, 0.03), (0.0565, 0, 0.165), M("Chrome"), bevel=0.001)
    T.box((0.008, 0.022, 0.018), (0.063, 0, 0.143), M("Brass"), bevel=0.003)
    T.torus(0.007, 0.0018, (0.063, 0, 0.152), M("Chrome"), seg=10, rseg=6, rot=(90, 0, 90), arc=180)


@asset("carrier_bag_stack", "checkout", "Stack of flat paper carrier bags with Rigiblick print", dims=(0.335, 0.43, 0.075), tol=0.12, collider="box", budget=3000,
       interact="take a carrier bag for the customer", notes="lies under or on the counter")
def carrier_bag_stack():
    brown = M("PaperBrown")
    rng = np.random.default_rng(6)
    for i in range(11):
        T.box((0.32, 0.42, 0.0055), (rng.uniform(-0.004, 0.004), rng.uniform(-0.003, 0.003), 0.003 + i * 0.006), brown, bevel=0.001, seg=1, rot=(0, 0, rng.uniform(-1.2, 1.2)))
    z = 0.0665
    label_up("co_bag", 0.22, 0.28, (0, -0.03, z + 0.0012))
    T.box((0.32, 0.035, 0.0012), (0, 0.19, z + 0.0004), M("Cardboard"), bevel=0)                         # glued top fold
    for dy in (0.0, 0.012):
        T.tube([(-0.055, 0.195, z + 0.003), (-0.055, 0.10 + dy, z + 0.003), (0.0, 0.075 + dy, z + 0.0035), (0.055, 0.10 + dy, z + 0.003), (0.055, 0.195, z + 0.003)],
               0.0028, (0, 0, 0), brown, seg=6, smooth=4)
    T.frame((0.332, 0.074), 0.0012, 0.05, (0, -0.13, 0.037), M("Paper"), bevel=0)                        # paper band of the bundle


@asset("bag_dispenser_hook", "checkout", "Wall hook with a block of thin plastic bags and price card", dims=(0.27, 0.10, 0.50), tol=0.15, wall=True, collider="none",
       budget=3000, interact="tear off a plastic bag", notes="z = 0 is the bottom edge of the bags; mount on the staff side of the counter or the wall at about 0.9 m")
def bag_dispenser_hook():
    white = M.plastic("CheckoutBagWhite", (0.90, 0.90, 0.88), rough=0.3)
    T.box((0.12, 0.004, 0.07), (0, -0.002, 0.40), M("Chrome"), bevel=0.001)
    for sx in (-1, 1):
        T.cyl(0.004, 0.003, (sx * 0.045, -0.005, 0.42), M("SteelDark"), seg=6, axis='y', bevel=0.0005)
        T.tube([(sx * 0.03, -0.004, 0.395), (sx * 0.03, -0.06, 0.392), (sx * 0.03, -0.078, 0.40), (sx * 0.03, -0.082, 0.415)], 0.0035, (0, 0, 0), M("Chrome"), seg=8)
    T.box((0.20, 0.03, 0.055), (0, -0.04, 0.385), white, bevel=0.004)                                   # welded header block
    T.soft((0.26, 0.36, 0.034), (0, -0.04, 0.18), white, puff=0.45, wrinkle=0.004, seed=3, res=12, pinch=0.6, rot=(90, 0, 0))
    for sx in (-1, 1):                                                                                  # handle cut-outs show as loops
        T.tube([(sx * 0.07, -0.058, 0.33), (sx * 0.085, -0.06, 0.29), (sx * 0.07, -0.06, 0.26)], 0.002, (0, 0, 0), M("PlasticLight"), seg=5)
    m, r = LP.use("co_bag")
    T.quad(0.10, 0.127, (0, -0.0628, 0.17), m, LP.sub(r, 0.1, 0.05, 0.9, 0.85))
    T.box((0.15, 0.003, 0.085), (0, -0.006, 0.455), M("PlasticWhite"), bevel=0.001)
    m, r = LP.use("co_bagprice")
    T.quad(0.14, 0.077, (0, -0.0078, 0.455), m, r)


# ================================================================================================ cashier's things

@asset("cashier_stool", "checkout", "Cashier's high swivel chair with foot ring, worn and taped seat", dims=(0.54, 0.52, 1.04), tol=0.1, collider="compound", budget=9000,
       interact="sit down", notes="seat at 0.75 m; stands behind the till, push under the counter when not used", story="seat mended with gaffer tape, foam shows at one corner")
def cashier_stool():
    black, chrome = M("PlasticBlack"), M("Chrome")
    for i in range(5):
        a = math.radians(90 + i * 72)
        ca, sa = math.cos(a), math.sin(a)
        T.box((0.25, 0.042, 0.028), (0.135 * ca, 0.135 * sa, 0.052), black, bevel=0.008, seg=2, rot=(0, 6, math.degrees(a)))
        T.cyl(0.02, 0.028, (0.255 * ca, 0.255 * sa, 0.014), M("PlasticDark"), seg=12, bevel=0.004)
    T.cyl(0.045, 0.07, (0, 0, 0.075), black, seg=16, bevel=0.008)
    T.cyl(0.028, 0.26, (0, 0, 0.24), black, seg=14, bevel=0.003)
    T.cyl(0.016, 0.28, (0, 0, 0.50), chrome, seg=12, bevel=0.001)
    T.torus(0.20, 0.011, (0, 0, 0.30), chrome, seg=28, rseg=8)
    T.cyl(0.036, 0.04, (0, 0, 0.30), black, seg=14, bevel=0.004)
    for i in range(3):
        a = math.radians(30 + i * 120)
        T.tube([(0.03 * math.cos(a), 0.03 * math.sin(a), 0.30), (0.20 * math.cos(a), 0.20 * math.sin(a), 0.30)], 0.008, (0, 0, 0), chrome, seg=8, smooth=0)
    T.box((0.17, 0.17, 0.035), (0, 0, 0.645), M("SteelDark"), bevel=0.006)
    T.tube([(0.07, 0.0, 0.64), (0.17, -0.02, 0.635), (0.215, -0.025, 0.63)], 0.005, (0, 0, 0), M("SteelDark"), seg=6)
    T.box((0.03, 0.05, 0.012), (0.225, -0.025, 0.63), black, bevel=0.004)
    T.box((0.41, 0.40, 0.022), (0, 0, 0.672), black, bevel=0.01, seg=2)
    fab = M.fabric("CheckoutSeatBlue", (0.11, 0.14, 0.22))
    T.soft((0.43, 0.42, 0.085), (0, 0, 0.722), fab, puff=0.35, wrinkle=0.005, seed=5, res=12, pinch=0.5)
    tape = M.plastic("CheckoutGaffer", (0.20, 0.20, 0.21), rough=0.55)
    T.box((0.15, 0.048, 0.002), (0.06, -0.05, 0.7645), tape, bevel=0, rot=(0, 0, 24))
    T.box((0.11, 0.048, 0.002), (0.085, -0.045, 0.7655), tape, bevel=0, rot=(0, 0, -50))
    T.soft((0.05, 0.035, 0.022), (-0.19, -0.185, 0.725), M("Foam"), puff=0.9, wrinkle=0.004, seed=2, res=6)
    # backrest
    T.tube([(0, 0.12, 0.645), (0, 0.235, 0.65), (0, 0.262, 0.70), (0, 0.262, 0.86), (0, 0.25, 0.93)], 0.013, (0, 0, 0), M("SteelDark"), seg=8, smooth=4)
    T.box((0.34, 0.02, 0.19), (0, 0.243, 0.94), black, bevel=0.008, seg=2, rot=(-6, 0, 0))
    T.soft((0.37, 0.21, 0.06), (0, 0.22, 0.94), fab, puff=0.45, wrinkle=0.004, seed=9, res=10, pinch=0.6, rot=(84, 0, 0))
    T.collider((0, 0, 0.375), (0.50, 0.50, 0.75))
    T.collider((0, 0.235, 0.90), (0.38, 0.08, 0.28))


@asset("counter_phone", "checkout", "Desk telephone with handset, coiled cord and keypad", dims=(0.27, 0.27, 0.10), tol=0.2, collider="box", budget=7000,
       interact="handset lifts (part handset); used for story calls", notes="faces -Y (the cashier turns it as needed)")
def desk_phone():
    body = M.plastic("CheckoutPhoneGrey", (0.16, 0.165, 0.175))
    key = M("PlasticLight")
    side_profile([(-0.11, 0), (0.11, 0), (0.11, 0.066), (-0.11, 0.02)], 0.21, 0.01, body, bevel=0.006)
    for x in (-0.07, 0.09):
        for y in (-0.08, 0.08):
            T.cyl(0.009, 0.004, (x, y, 0.002), M("Rubber"), seg=8, bevel=0.001)
    c, rot = (0.01, 0, 0.043), (11.8, 0, 0)
    P = lambda l: offset(c, rot, l)
    T.box((0.09, 0.03, 0.004), P((0.04, 0.078, 0.002)), M("PlasticBlack"), bevel=0.001, rot=rot)
    T.box((0.08, 0.022, 0.002), P((0.04, 0.078, 0.0045)), M("ScreenOff"), bevel=0.0005, rot=rot)
    strip("co_phone", [(0, -0.0125, 0), (0, 0.0125, 0)], 0.078, at=P((0.04, 0.042, 0.0012)), rot=rot)
    T.box((0.084, 0.03, 0.001), P((0.04, 0.042, 0.0016)), M("ClearPlastic"), bevel=0, rot=rot)
    for r_ in range(4):
        for cc in range(3):
            T.box((0.017, 0.013, 0.007), P((0.008 + cc * 0.022, 0.012 - r_ * 0.019, 0.002)), key, bevel=0.002, seg=1, rot=rot, name="key")
    for r_ in range(4):
        T.box((0.02, 0.01, 0.006), P((0.083, 0.012 - r_ * 0.019, 0.002)), M("PlasticGrey"), bevel=0.002, seg=1, rot=rot, name="key")
        T.box((0.004, 0.004, 0.002), P((0.098, 0.012 - r_ * 0.019, 0.001)), M("LedRed") if r_ == 1 else M("PlasticDark"), bevel=0, rot=rot)
    T.grille(0.05, 0.03, 5, P((0.035, -0.085, 0.0005)), M("PlasticBlack"), depth=0.002, rot=(rot[0] - 90, 0, 0), tilt=0)
    for y in (0.075, -0.075):                                                            # cradle
        T.box((0.056, 0.05, 0.008), P((-0.058, y, 0.003)), M("PlasticBlack"), bevel=0.003, rot=rot)
    T.part("handset", P((-0.058, 0, 0.02)), slide=(0, 0, 0.15))
    T.box((0.04, 0.215, 0.02), P((-0.058, 0, 0.034)), body, bevel=0.008, seg=3, rot=rot, part="handset")
    for y in (0.078, -0.078):
        T.box((0.05, 0.058, 0.03), P((-0.058, y, 0.022)), body, bevel=0.01, seg=3, rot=rot, part="handset")
    e = P((-0.058, -0.112, 0.026))
    T.cyl(0.005, 0.012, e, M("PlasticBlack"), seg=8, axis='y', bevel=0.001, rot=rot, part="handset")
    coil([e, (-0.07, -0.14, 0.012), (-0.115, -0.11, 0.008), (-0.125, -0.03, 0.008), (-0.108, 0.03, 0.014), (-0.096, 0.04, 0.018)], 0.0048, 30, 0.0015, M("PlasticBlack"),
         part="handset")
    T.tube([(0.03, 0.11, 0.02), (0.035, 0.13, 0.006), (0.07, 0.14, 0.003)], 0.002, (0, 0, 0), M("PlasticLight"), seg=5)


def pen(at, rot, mat, cap=True, part="main", length=0.14):
    c = offset(at, rot, (0, 0, length / 2))
    T.cyl(0.0042, length, c, mat, seg=8, bevel=0.0008, bseg=1, rot=rot, part=part, name="pen")
    T.cyl(0.001, 0.012, offset(at, rot, (0, 0, -0.006)), M("Chrome"), seg=8, bevel=0, r2=0.0042, rot=rot, part=part, name="tip")
    if cap:
        T.cyl(0.0048, 0.03, offset(at, rot, (0, 0, length - 0.013)), mat, seg=8, bevel=0.001, bseg=1, rot=rot, part=part)
        T.box((0.002, 0.003, 0.03), offset(at, rot, (0, -0.0055, length - 0.018)), mat, bevel=0.0005, rot=rot, part=part)


@asset("pen_pot", "checkout", "Pen pot with ballpoints, marker, scissors handle and a ruler", dims=(0.10, 0.085, 0.19), tol=0.25, collider="box", budget=3000)
def pen_pot():
    T.lathe([(0, 0), (0.036, 0), (0.039, 0.003), (0.041, 0.098), (0.039, 0.10), (0.0375, 0.098), (0.0355, 0.006), (0, 0.006)], (0, 0, 0), M("PlasticBlack"), seg=20)
    cols = [M("PlasticBlue"), M("PlasticBlue"), M("PlasticRed"), M("PlasticBlack"), M("PlasticGreen")]
    for i, (a, t) in enumerate(((20, 12), (95, 15), (170, 9), (250, 14), (310, 11))):
        ar = math.radians(a)
        pen((0.012 * math.cos(ar), 0.012 * math.sin(ar), 0.02), (t * math.sin(ar), -t * math.cos(ar), 0), cols[i], cap=i != 3)
    rot = (-8, 6, 0)
    T.cyl(0.008, 0.125, offset((0.004, -0.004, 0.012), rot, (0, 0, 0.0625)), M("PlasticYellow"), seg=10, bevel=0.002, rot=rot)        # highlighter
    T.cyl(0.0085, 0.035, offset((0.004, -0.004, 0.012), rot, (0, 0, 0.14)), M("PlasticBlack"), seg=10, bevel=0.002, rot=rot)
    T.box((0.028, 0.0015, 0.17), (-0.012, 0.022, 0.092), M("ClearPlastic"), bevel=0.0005, rot=(10, 4, 20))                             # ruler
    for sx in (-1, 1):                                                                                                                 # scissors
        T.torus(0.011, 0.003, (0.02 + sx * 0.012, 0.018, 0.135), M("PlasticOrange"), seg=12, rseg=6, rot=(90, 0, 15))
    T.box((0.012, 0.002, 0.09), (0.02, 0.018, 0.08), M("SteelBrushed"), bevel=0.0005, rot=(0, 0, 15))


@asset("stapler", "checkout", "Desk stapler", dims=(0.165, 0.042, 0.062), tol=0.15, collider="none", budget=1500)
def stapler():
    black = M("PlasticBlack")
    T.extrude([(-0.08, 0), (0.08, 0), (0.08, 0.008), (0.07, 0.012), (-0.075, 0.012), (-0.08, 0.008)], 0.04, (0, 0, 0), black, bevel=0.002)
    T.box((0.14, 0.03, 0.002), (0.0, 0, 0.001), M("Rubber"), bevel=0)
    T.box((0.02, 0.016, 0.003), (0.062, 0, 0.0135), M("SteelBrushed"), bevel=0.0008)                        # anvil
    T.box((0.135, 0.018, 0.012), (0.0, 0, 0.03), M("Chrome"), bevel=0.002, rot=(0, 5, 0))                   # magazine
    T.extrude([(-0.08, 0.026), (0.07, 0.038), (0.082, 0.044), (0.08, 0.052), (0.0, 0.058), (-0.07, 0.048), (-0.08, 0.04)], 0.036, (0, 0, 0),
              M.plastic("CheckoutStaplerRed", (0.55, 0.06, 0.05)), bevel=0.004, seg=3)
    T.cyl(0.006, 0.042, (-0.068, 0, 0.026), M("SteelDark"), seg=10, axis='y', bevel=0.001)
    T.box((0.022, 0.03, 0.03), (-0.068, 0, 0.024), black, bevel=0.004)


@asset("tape_dispenser", "checkout", "Weighted tape dispenser with a roll of clear tape", dims=(0.19, 0.065, 0.085), tol=0.15, collider="none", budget=2500)
def tape_dispenser():
    body = M("PlasticBlack")
    T.extrude([(-0.095, 0), (0.095, 0), (0.095, 0.028), (0.08, 0.04), (0.04, 0.03), (0.01, 0.02), (-0.03, 0.02), (-0.05, 0.05), (-0.085, 0.062), (-0.095, 0.05)],
              0.062, (0, 0, 0), body, bevel=0.004, seg=2)
    T.box((0.17, 0.05, 0.002), (0, 0, 0.001), M("Rubber"), bevel=0)
    for sy in (-1, 1):
        T.box((0.085, 0.006, 0.05), (-0.01, sy * 0.028, 0.045), body, bevel=0.003, rot=(0, 0, 0))
    amber = M.clear("CheckoutTape", (0.85, 0.75, 0.45), alpha=0.55)
    T.lathe([(0.013, -0.009), (0.034, -0.009), (0.034, 0.009), (0.013, 0.009), (0.013, -0.009)], (-0.012, 0, 0.05), amber, seg=24, rot=(90, 0, 0))
    T.lathe([(0.0105, -0.011), (0.013, -0.011), (0.013, 0.011), (0.0105, 0.011), (0.0105, -0.011)], (-0.012, 0, 0.05), M("PlasticRed"), seg=16, rot=(90, 0, 0))
    T.cyl(0.004, 0.06, (-0.012, 0, 0.05), M("PlasticDark"), seg=8, axis='y', bevel=0.001)
    T.box((0.075, 0.018, 0.0006), (0.052, 0, 0.0635), amber, bevel=0, rot=(0, 23, 0))                         # tape to the cutter
    T.box((0.004, 0.022, 0.008), (0.088, 0, 0.044), M("SteelBrushed"), bevel=0.0005, rot=(0, 20, 0))
    for i in range(7):
        T.box((0.002, 0.0018, 0.004), (0.0885, -0.009 + i * 0.003, 0.049), M("SteelBrushed"), bevel=0, rot=(0, 20, 0))


@asset("clipboard_checklist", "checkout", "Clipboard with the night-shift checklist and a ballpoint", dims=(0.235, 0.33, 0.028), tol=0.15, collider="none", budget=2500,
       interact="read / tick the shift checklist", notes="lies on the counter, top of the page towards +Y", story="hand-written note at the bottom of the list")
def clipboard_checklist():
    T.box((0.232, 0.325, 0.003), (0, 0, 0.0015), M("WoodWalnut"), bevel=0.001)
    T.box((0.212, 0.297, 0.0024), (0, -0.008, 0.0042), M("Paper"), bevel=0.0003, seg=1)
    label_up("co_checklist", 0.21, 0.297, (0, -0.008, 0.0062))
    T.box((0.105, 0.03, 0.004), (0, 0.142, 0.009), M("Chrome"), bevel=0.0015)
    T.cyl(0.006, 0.09, (0, 0.152, 0.012), M("Chrome"), seg=10, axis='x', bevel=0.001)
    T.box((0.085, 0.022, 0.003), (0, 0.157, 0.021), M("Chrome"), bevel=0.001, rot=(-35, 0, 0))
    T.cyl(0.004, 0.003, (0, 0.16, 0.0245), M("SteelDark"), seg=8, bevel=0.0005)
    rot = (90, 0, -62)
    pen((0.04, -0.09, 0.0115), rot, M("PlasticBlue"))
    T.tube([(0.04, -0.09, 0.012), (0.09, -0.02, 0.008), (0.10, 0.08, 0.008), (0.05, 0.145, 0.012)], 0.0008, (0, 0, 0), M("Paper"), seg=4)


@asset("note_pad", "checkout", "Block of sticky notes with a hand-written note and a pencil", dims=(0.135, 0.19, 0.032), tol=0.25, collider="none", budget=1500,
       interact="read the note", story="note from Sandra about pump 3 and the technician's number")
def note_pad():
    yellow = M.paint("CheckoutNoteYellow", (0.95, 0.87, 0.36), rough=0.8)
    T.box((0.076, 0.076, 0.022), (-0.025, 0, 0.011), yellow, bevel=0.0006, seg=1)
    for i in range(4):
        T.box((0.0765, 0.0765, 0.0003), (-0.025, 0, 0.004 + i * 0.005), M("Paper"), bevel=0)
    strip("co_note", [(0, -0.037, 0.009), (0, -0.028, 0.003), (0, 0.0, 0.0005), (0, 0.038, 0.0)], 0.076, at=(-0.025, 0, 0.0228), smooth=3)
    rot = (90, 0, 8)
    T.cyl(0.0036, 0.10, offset((0.05, -0.045, 0.0036), rot, (0, 0, 0.05)), M("PlasticYellow"), seg=6, bevel=0, rot=rot)
    T.cyl(0.0006, 0.012, offset((0.05, -0.045, 0.0036), rot, (0, 0, -0.006)), M("WoodPine"), seg=6, bevel=0, r2=0.0036, rot=rot)
    T.cyl(0.0038, 0.012, offset((0.05, -0.045, 0.0036), rot, (0, 0, 0.106)), M("Brass"), seg=6, bevel=0.0005, rot=rot)


@asset("hand_sanitiser", "checkout", "Hand sanitiser pump bottle", dims=(0.075, 0.07, 0.21), tol=0.12, collider="box", budget=2500, interact="pump (part pump slides 12 mm)")
def hand_sanitiser():
    gel = M.clear("CheckoutSaniGel", (0.70, 0.86, 0.95), alpha=0.5)
    T.lathe([(0, 0.002), (0.03, 0.002), (0.035, 0.0), (0.0365, 0.006), (0.0365, 0.125), (0.03, 0.145), (0.016, 0.152), (0.016, 0.158), (0, 0.158)], (0, 0, 0), gel, seg=24,
            scale=(1, 0.8, 1))
    strip("co_sani", [(0.0368 * math.sin(math.radians(a)), -0.8 * 0.0368 * math.cos(math.radians(a)), 0.07) for a in range(-150, 151, 15)], 0.085, wdir=(0, 0, 1), path="u")
    T.cyl(0.018, 0.016, (0, 0, 0.165), M("PlasticWhite"), seg=16, bevel=0.002)
    T.part("pump", (0, 0, 0.173), slide=(0, 0, -0.012))
    T.cyl(0.005, 0.024, (0, 0, 0.184), M("PlasticWhite"), seg=10, bevel=0.0005, part="pump")
    T.box((0.022, 0.05, 0.012), (0, -0.012, 0.201), M("PlasticWhite"), bevel=0.004, seg=2, part="pump")
    T.cyl(0.004, 0.008, (0, -0.036, 0.193), M("PlasticWhite"), seg=8, bevel=0.0005, part="pump")
    T.tube([(0, 0, 0.16), (0.002, 0.0, 0.08), (0.008, 0.004, 0.012)], 0.0022, (0, 0, 0), M("PlasticLight"), seg=5)


@asset("age_check_sign", "checkout", "Age-check sign 'Kein Alkohol unter 16 / 18' on stand-offs", dims=(0.42, 0.022, 0.30), tol=0.15, wall=True, collider="none", budget=2000,
       notes="z = 0 is the bottom edge; mount at 1.9 m behind the counter or 1.5 m at the alcohol shelf")
def age_check_sign():
    T.box((0.42, 0.005, 0.30), (0, -0.0175, 0.15), M("ClearPlastic"), bevel=0.001)
    T.box((0.41, 0.0015, 0.29), (0, -0.0142, 0.15), M("PlasticWhite"), bevel=0)
    m, r = LP.use("co_age")
    T.quad(0.405, 0.29, (0, -0.0206, 0.15), m, r)
    for sx in (-1, 1):
        for z in (0.02, 0.28):
            T.cyl(0.007, 0.016, (sx * 0.19, -0.008, z), M("Chrome"), seg=12, axis='y', bevel=0.001)
            T.cyl(0.009, 0.004, (sx * 0.19, -0.0215, z), M("Chrome"), seg=12, axis='y', bevel=0.0015)


@asset("cctv_monitor", "checkout", "Counter-top CCTV monitor showing a four-way camera split", dims=(0.27, 0.16, 0.245), tol=0.12, collider="box", budget=3500,
       interact="look at the cameras (screen is the interaction target)", notes="screen is a printed (non-emissive) face: light it with a weak point light or swap the material for a render texture")
def cctv_monitor():
    black, dark = M("PlasticBlack"), M("PlasticDark")
    T.box((0.17, 0.14, 0.012), (0, 0.01, 0.006), black, bevel=0.004)
    T.box((0.05, 0.03, 0.07), (0, 0.035, 0.045), black, bevel=0.006, rot=(10, 0, 0))
    c, rot = (0, 0.0, 0.142), (-8, 0, 0)
    T.box((0.27, 0.045, 0.20), c, dark, bevel=0.008, seg=2, rot=rot)
    T.box((0.20, 0.03, 0.13), offset(c, rot, (0, 0.03, 0)), black, bevel=0.01, seg=2, rot=rot)
    T.box((0.236, 0.003, 0.172), offset(c, rot, (0, -0.0225, 0.008)), M("ScreenOff"), bevel=0.001, rot=rot)
    m, r = LP.use("co_cctv")
    T.quad(0.224, 0.168, offset(c, rot, (0, -0.0243, 0.008)), m, r, rot=rot)
    for i in range(4):
        T.box((0.012, 0.004, 0.006), offset(c, rot, (0.05 + i * 0.018, -0.0235, -0.089)), black, bevel=0.0015, rot=rot)
    T.box((0.004, 0.003, 0.004), offset(c, rot, (-0.11, -0.0235, -0.089)), M("LedRed"), bevel=0, rot=rot)
    T.grille(0.12, 0.02, 5, offset(c, rot, (0, 0.046, 0.04)), black, depth=0.003, rot=(rot[0], 0, 180))
    for i, x in enumerate((-0.03, 0.0, 0.03)):
        e = offset(c, rot, (x, 0.05, -0.03))
        T.cyl(0.006, 0.02, e, M("Chrome"), seg=8, axis='y', bevel=0.001, rot=rot)
        T.tube([e, (x * 1.5, 0.075, 0.06), (x * 2.2, 0.078, 0.004)], 0.003, (0, 0, 0), M("Rubber"), seg=5)


@asset("panic_button", "checkout", "Hold-up alarm button box for under the counter", dims=(0.09, 0.075, 0.16), tol=0.15, wall=True, collider="none", budget=2000,
       interact="press the alarm (part button, 8 mm)", notes="z = 0 is the bottom edge of the box; screw to the inside of the counter front at about 0.75 m", story="the silent alarm")
def panic_button():
    T.box((0.088, 0.045, 0.088), (0, -0.0225, 0.044), M("PaintYellow"), bevel=0.006, seg=2)
    T.box((0.09, 0.004, 0.09), (0, -0.002, 0.044), M("PlasticDark"), bevel=0.001)
    for sx in (-1, 1):
        for sz in (-1, 1):
            T.cyl(0.004, 0.003, (sx * 0.034, -0.046, 0.044 + sz * 0.034), M("SteelDark"), seg=6, axis='y', bevel=0.0005)
    T.cyl(0.024, 0.008, (0, -0.049, 0.05), M("PlasticBlack"), seg=18, axis='y', bevel=0.002)
    T.part("button", (0, -0.053, 0.05), slide=(0, 0.008, 0))
    T.cyl(0.012, 0.014, (0, -0.058, 0.05), M("PlasticRed"), seg=14, axis='y', bevel=0.001, part="button")
    T.lathe([(0, 0), (0.016, 0.001), (0.02, 0.005), (0.02, 0.008), (0.012, 0.009), (0, 0.009)], (0, -0.064, 0.05), M("PlasticRed"), seg=18, rot=(90, 0, 0), part="button")
    m, r = LP.use("co_alarm")
    T.quad(0.07, 0.021, (0, -0.0455, 0.016), m, r)
    T.cyl(0.008, 0.07, (0.02, -0.02, 0.123), M("PlasticGrey"), seg=10, bevel=0.001)                     # conduit
    T.cyl(0.011, 0.012, (0.02, -0.02, 0.093), M("PlasticDark"), seg=10, bevel=0.002)
    T.box((0.03, 0.004, 0.012), (0.02, -0.002, 0.14), M("SteelBrushed"), bevel=0.001)


def key(at, tag, rz=0.0, part="main"):
    """Key on a ring with a plastic tag, hanging from `at` (the hook)."""
    mk = T.mark()
    T.torus(0.009, 0.0009, (0, 0, -0.009), M("Chrome"), seg=12, rseg=5, rot=(90, 0, 0))
    T.cyl(0.008, 0.002, (0.004, -0.001, -0.026), M("SteelBrushed"), seg=10, axis='y', bevel=0.0004)
    T.box((0.006, 0.0018, 0.03), (0.004, -0.001, -0.047), M("SteelBrushed"), bevel=0.0005)
    for i in range(3):
        T.box((0.003, 0.0018, 0.003), (0.0075, -0.001, -0.042 - i * 0.006), M("SteelBrushed"), bevel=0)
    T.box((0.022, 0.003, 0.038), (-0.007, -0.003, -0.036), tag, bevel=0.0012, seg=1, rot=(0, 9, 0))
    T.box((0.016, 0.0004, 0.014), (-0.0065, -0.0047, -0.04), M("Paper"), bevel=0, rot=(0, 9, 0))
    T.move(T.since(mk), rot=(0, rz, 0))
    T.move(T.since(mk), by=at)


@asset("shop_key_board", "checkout", "Key board with tagged keys on hooks", dims=(0.36, 0.03, 0.22), tol=0.15, wall=True, collider="none", budget=6000,
       interact="take / return a key (WC, store room, pumps, car wash, office, yard gate)", notes="z = 0 is the bottom edge; mount at 1.4 m on the staff side",
       story="the yard-gate hook is empty")
def key_hook_board():
    T.box((0.36, 0.012, 0.22), (0, -0.006, 0.11), M("PaintWhite"), bevel=0.003)
    T.frame((0.36, 0.22), 0.012, 0.016, (0, -0.008, 0.11), M("Aluminium"), bevel=0.002)
    m, r = LP.use("co_keys")
    T.quad(0.33, 0.0385, (0, -0.0125, 0.178), m, r)
    for sx in (-1, 1):
        T.cyl(0.005, 0.003, (sx * 0.165, -0.0165, 0.205), M("SteelDark"), seg=8, axis='y', bevel=0.0005)
    tags = [M("PlasticBlue"), M("PlasticGreen"), M("PlasticYellow"), M("PlasticOrange"), M("PlasticRed")]
    for i in range(6):
        x = -0.1375 + i * 0.055
        T.tube([(x, -0.012, 0.142), (x, -0.024, 0.14), (x, -0.027, 0.146), (x, -0.025, 0.152)], 0.0015, (0, 0, 0), M("Chrome"), seg=6)
        T.cyl(0.004, 0.002, (x, -0.013, 0.142), M("Chrome"), seg=8, axis='y', bevel=0.0004)
        if i < 5:
            key((x, -0.0245, 0.1415), tags[i], rz=(-6, 4, 0, -3, 7)[i])


@asset("first_aid_box", "checkout", "Wall-mounted first-aid cabinet", dims=(0.30, 0.125, 0.40), tol=0.1, wall=True, collider="box", budget=4000,
       interact="door opens (part door, hinge on the left, 110 deg)", notes="z = 0 is the bottom edge; mount at 1.3 m")
def first_aid_box():
    green = M.paint("CheckoutAidGreen", (0.05, 0.42, 0.20))
    white = M("PaintWhite")
    T.box((0.30, 0.004, 0.40), (0, -0.002, 0.20), white, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.006, 0.108, 0.40), (sx * 0.147, -0.054, 0.20), green, bevel=0.002)
    for z in (0.003, 0.397, 0.20):
        T.box((0.288, 0.104, 0.006), (0, -0.054, z), green if z != 0.20 else white, bevel=0.001)
    # contents
    for i, (w, h) in enumerate(((0.09, 0.06), (0.07, 0.10), (0.10, 0.045))):
        T.box((w, 0.06, h), (-0.09 + i * 0.095, -0.05, 0.206 + h / 2), white if i != 1 else M("PlasticBlue"), bevel=0.003)
    T.cyl(0.02, 0.10, (-0.09, -0.05, 0.056), M("PlasticWhite"), seg=12, bevel=0.004)
    T.cyl(0.011, 0.02, (-0.09, -0.05, 0.116), M("PlasticRed"), seg=10, bevel=0.002)
    for i in range(3):
        T.cyl(0.02, 0.05, (0.0 + i * 0.045, -0.05, 0.026 + (i == 1) * 0.0), M("FabricWhite"), seg=10, axis='y', bevel=0.004)
    T.box((0.10, 0.07, 0.035), (0.08, -0.05, 0.075), M("PlasticOrange"), bevel=0.004)
    T.part("door", (-0.15, -0.108, 0.0), (0, 0, 1), angle=-110)
    T.box((0.30, 0.014, 0.40), (0, -0.115, 0.20), green, bevel=0.004, seg=2, part="door")
    m, r = LP.use("co_firstaid")
    T.quad(0.24, 0.32, (0, -0.1225, 0.20), m, r, part="door")
    T.box((0.014, 0.008, 0.05), (0.138, -0.124, 0.20), M("Chrome"), bevel=0.002, part="door")
    for z in (0.07, 0.33):
        T.cyl(0.005, 0.05, (-0.15, -0.115, z), M("SteelDark"), seg=8, bevel=0.001, part="door")


@asset("pedal_bin_staff", "checkout", "Steel pedal bin 20 l for behind the counter", dims=(0.315, 0.38, 0.45), tol=0.1, collider="box", budget=5000,
       interact="lid opens (part lid, hinge at the back, 80 deg); liner bucket lifts out to empty (part liner, 0.42 m up)", notes="pedal faces -Y; stands against the back wall, not in the walkway")
def pedal_bin_staff():
    steel = M("SteelBrushed")
    T.cyl(0.152, 0.03, (0, 0, 0.015), M("PlasticBlack"), seg=28, bevel=0.005)
    T.lathe([(0.14, 0.022), (0.15, 0.032), (0.15, 0.40), (0.143, 0.40), (0.143, 0.05), (0.02, 0.05), (0.02, 0.022), (0.14, 0.022)], (0, 0, 0), steel, seg=28)
    T.box((0.07, 0.022, 0.03), (0, 0.158, 0.395), M("PlasticBlack"), bevel=0.005)
    T.tube([(0, 0.156, 0.04), (0, 0.158, 0.38)], 0.003, (0, 0, 0), M("SteelDark"), seg=6, smooth=0)
    T.box((0.10, 0.075, 0.012), (0, -0.172, 0.024), M("SteelDark"), bevel=0.003, rot=(10, 0, 0))
    T.box((0.085, 0.055, 0.003), (0, -0.172, 0.031), M("Rubber"), bevel=0.001, rot=(10, 0, 0))
    for sx in (-1, 1):
        T.box((0.012, 0.06, 0.012), (sx * 0.035, -0.135, 0.016), M("SteelDark"), bevel=0.002)
    T.part("liner", (0, 0, 0.055), slide=(0, 0, 0.42))
    T.lathe([(0, 0.055), (0.13, 0.055), (0.138, 0.063), (0.14, 0.396), (0.134, 0.396), (0.132, 0.068), (0, 0.062)], (0, 0, 0), M("PlasticGrey"), seg=24, part="liner")
    bag = M.plastic("CheckoutBinBag", (0.045, 0.045, 0.05), rough=0.3)
    T.torus(0.143, 0.007, (0, 0, 0.398), bag, seg=28, rseg=6, part="liner")
    T.lathe([(0.128, 0.39), (0.13, 0.10), (0.11, 0.075), (0, 0.072), (0.108, 0.078), (0.126, 0.10), (0.124, 0.39)], (0, 0, 0), bag, seg=20, part="liner")
    T.soft((0.17, 0.15, 0.06), (0.01, -0.01, 0.11), M("Paper"), puff=0.9, wrinkle=0.012, seed=4, res=7, part="liner")                 # crumpled rubbish
    T.soft((0.10, 0.09, 0.05), (-0.04, 0.04, 0.14), M("PaperBrown"), puff=0.9, wrinkle=0.012, seed=6, res=6, part="liner")
    T.part("lid", (0, 0.155, 0.408), (1, 0, 0), angle=-80)
    T.lathe([(0, 0.0), (0.144, 0.0), (0.155, 0.0), (0.157, 0.006), (0.152, 0.018), (0.10, 0.034), (0, 0.04)], (0, 0, 0.407), steel, seg=28, part="lid")
    T.cyl(0.146, 0.006, (0, 0, 0.405), M("PlasticBlack"), seg=24, bevel=0.002, part="lid")
    T.box((0.05, 0.02, 0.012), (0, 0.15, 0.414), M("PlasticBlack"), bevel=0.003, part="lid")


@asset("tobacco_wall_cabinet", "checkout", "Wall-mounted tobacco cabinet with sliding glass doors and lock", dims=(1.00, 0.23, 0.82), tol=0.1, wall=True,
       collider="box", budget=16000, maxmats=16,
       interact="sliding glass doors (parts door_l slides +X 0.46 m, door_r slides -X 0.46 m); lock on the right door",
       notes="mount with the bottom edge at 1.20 m above the floor behind the till; back on y = 0, front -Y")
def tobacco_wall_cabinet():
    body, alu, glass = M("PaintAnthracite"), M("Aluminium"), M("GlassClear")
    W, D, H = 1.00, 0.22, 0.82
    T.box((W, 0.012, H), (0, -0.006, H / 2), body, bevel=0.002)                                        # back panel
    for sx in (-1, 1):
        T.box((0.018, D, H), (sx * (W / 2 - 0.009), -D / 2, H / 2), body, bevel=0.003)
    T.box((W, D, 0.02), (0, -D / 2, 0.01), body, bevel=0.003)                                           # bottom
    T.box((W, D, 0.12), (0, -D / 2, H - 0.06), body, bevel=0.004)                                       # header box
    m, r = LP.use("co_tobacco")
    T.quad(0.94, 0.1149, (0, -D - 0.0015, H - 0.06), m, r)
    T.box((W - 0.04, 0.012, 0.006), (0, -D + 0.02, H - 0.124), M("LightWarm"), bevel=0.002)              # LED strip under the header
    # door tracks (bottom and top), aluminium
    for z in (0.024, H - 0.124):
        T.box((W - 0.03, 0.03, 0.01), (0, -D + 0.012, z), alu, bevel=0.002)
        for y in (-D + 0.002, -D + 0.013, -D + 0.024):
            T.box((W - 0.03, 0.002, 0.008), (0, y, z + (0.008 if z < 0.1 else -0.008)), alu, bevel=0)
    # shelves stocked with invented cigarette packs
    ids = ["smokes_red", "smokes_blue", "smokes_gold"]
    for i in range(4):
        z = 0.03 + i * 0.165
        if i:
            T.box((W - 0.04, 0.17, 0.01), (0, -0.095, z - 0.005), M("SteelBrushed"), bevel=0.002)
        T.box((W - 0.04, 0.004, 0.026), (0, -0.182, z + 0.004), M("PlasticLight"), bevel=0.001)        # price rail
        mm, rr = LP.use(("price_a", "price_b", "price_c")[i % 3])
        T.quad(W - 0.06, 0.022, (0, -0.1845, z + 0.004), mm, rr)
        PL.row(ids[i % 3:] + ids[:i % 3], -0.47, 0.47, -0.175, z + 0.018, depth=0.15, seg=8, max_deep=2, seed=50 + i, fill=0.88, jitter=0.001)
    # two sliding glass doors with aluminium edge profiles
    zc, dh = (0.03 + H - 0.13) / 2, H - 0.13 - 0.03
    for p, x, y, s in (("door_l", -0.245, -D + 0.013, 0.46), ("door_r", 0.245, -D + 0.002, -0.46)):
        T.part(p, (x, y, zc), slide=(s, 0, 0))
        T.box((0.49, 0.005, dh), (x, y, zc), glass, bevel=0.001, part=p)
        for ex in (-0.243, 0.243):
            T.box((0.012, 0.012, dh + 0.004), (x + ex, y, zc), alu, bevel=0.002, part=p)
        T.box((0.49, 0.012, 0.014), (x, y, 0.033), alu, bevel=0.002, part=p)
        g = 0.20 if s > 0 else -0.20                                                                     # finger grip near the meeting edge
        T.box((0.02, 0.008, 0.12), (x + g, y - 0.006, zc), M("PlasticBlack"), bevel=0.003, part=p)
    T.box((0.03, 0.012, 0.05), (0.03, -D - 0.008, 0.10), alu, bevel=0.004, part="door_r")                # lock housing
    T.cyl(0.009, 0.008, (0.03, -D - 0.016, 0.10), M("Chrome"), seg=12, axis='y', bevel=0.001, part="door_r")
    T.box((0.002, 0.002, 0.008), (0.03, -D - 0.0205, 0.10), M("PlasticBlack"), bevel=0, part="door_r")
