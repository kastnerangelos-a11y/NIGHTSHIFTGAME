"""
The player's flat: bedroom corner, living / work corner, entrance.
A small one-room flat of a young night-shift worker - lived-in, a little tired and untidy, not derelict.
Atlas: AptRooms. Categories: apt_bedroom, apt_living, apt_entrance.
(Kitchen and bathroom: other module. Doors, windows, radiators, sockets, skirting: architecture module.)
"""
import math, os
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog
from assets_benchmark import offset

ATLAS = "AptRooms"
OPEN = bool(os.environ.get("NS_APT_OPEN"))        # preview only: build doors / drawers in the open pose

WHITE = (1, 1, 1); BLACK = (0.02, 0.02, 0.02); CREAM = (0.93, 0.90, 0.82); INK = (0.08, 0.09, 0.12)
RIGI = (0.07, 0.30, 0.19); RED = (0.70, 0.10, 0.08); PAPER = (0.90, 0.88, 0.82)


def lab(lid, w, h, el, smooth=0.2):
    return LP.label(lid, w, h, el, smooth=smooth, atlas=ATLAS)


# ================================================================================================ artwork

lab("apt_paper", 16, 16, [("fill", PAPER)], 0.15)
lab("apt_clock", 160, 64, [("fill", (0.03, 0.005, 0.005)), ("text", "21:47", 0.46, 0.5, 0.56, (0.95, 0.10, 0.06), "cond"),
                           ("circle", 0.90, 0.74, 0.05, (0.95, 0.10, 0.06)), ("text", "AL", 0.90, 0.30, 0.14, (0.5, 0.06, 0.04), "bold")], 0.85)

lab("apt_poster_band", 420, 594, [
    ("fill", (0.05, 0.05, 0.07)), ("grad", (0.05, 0.05, 0.07), (0.20, 0.05, 0.10)),
    ("circle", 0.5, 0.58, 0.20, (0.80, 0.78, 0.70)), ("circle", 0.5, 0.58, 0.17, (0.10, 0.06, 0.09)),
    ("icon", "mountain", 0.5, 0.50, 0.21, (0.02, 0.02, 0.03), (0.80, 0.78, 0.70)),
    ("rect", 0, 0.30, 1, 0.10, (0.02, 0.02, 0.03)),
    ("icon", "bolt", 0.5, 0.66, 0.07, (0.92, 0.75, 0.15)),
    ("text", "NEBELHORN", 0.5, 0.875, 0.105, (0.95, 0.93, 0.86), "impact", "c", 0.9),
    ("text", "KEIN SCHLAF TOUR", 0.5, 0.785, 0.034, (0.92, 0.75, 0.15), "cond"),
    ("text", "+ special guest: FÖHNSTURM", 0.5, 0.345, 0.024, (0.95, 0.93, 0.86), "bold"),
    ("text", "12.10.  LUZERN  ·  Kesselhaus Reussbühl", 0.08, 0.24, 0.022, (0.85, 0.83, 0.78), "cond", "l"),
    ("text", "13.10.  ZUG  ·  Alte Spinnerei", 0.08, 0.195, 0.022, (0.85, 0.83, 0.78), "cond", "l"),
    ("text", "19.10.  SCHWYZ  ·  Kulturkeller Hirschen", 0.08, 0.15, 0.022, (0.85, 0.83, 0.78), "cond", "l"),
    ("text", "20.10.  ALTDORF  ·  Remise am Bahnhof", 0.08, 0.105, 0.022, (0.85, 0.83, 0.78), "cond", "l"),
    ("text", "Türöffnung 20 Uhr  ·  Vorverkauf CHF 28.-", 0.5, 0.045, 0.018, (0.6, 0.58, 0.55), "regular")], 0.25)

_SKY = [("grad", (0.93, 0.70, 0.52), (0.30, 0.45, 0.68)), ("circle", 0.72, 0.60, 0.07, (0.99, 0.90, 0.70)),
        ("poly", [(0, 0.30), (0.12, 0.52), (0.22, 0.44), (0.38, 0.70), (0.50, 0.50), (0.62, 0.60), (0.80, 0.42), (1, 0.55), (1, 0.30)], (0.42, 0.48, 0.62)),
        ("poly", [(0.30, 0.585), (0.38, 0.70), (0.44, 0.60), (0.40, 0.56), (0.37, 0.61), (0.34, 0.565)], (0.95, 0.95, 0.97)),
        ("poly", [(0, 0.30), (0, 0.44), (0.18, 0.36), (0.34, 0.46), (0.55, 0.34), (0.75, 0.44), (1, 0.33), (1, 0.30)], (0.22, 0.30, 0.38)),
        ("rect", 0, 0, 1, 0.30, (0.30, 0.42, 0.56)), ("rect", 0, 0.27, 1, 0.03, (0.60, 0.62, 0.66)),
        ("rect", 0.58, 0.10, 0.28, 0.012, (0.85, 0.75, 0.62)), ("rect", 0.63, 0.16, 0.18, 0.010, (0.85, 0.75, 0.62)),
        ("poly", [(0, 0), (0, 0.10), (0.25, 0.06), (0.45, 0)], (0.10, 0.16, 0.14))]
lab("apt_picture_mountain", 420, 300, _SKY, 0.5)

_CAL = [("fill", (0.95, 0.94, 0.90)), ("view", 0, 0.50, 1, 1)] + _SKY + [
    ("view", 0, 0, 1, 0.5), ("fill", (0.95, 0.94, 0.90)),
    ("text", "DEZEMBER", 0.07, 0.86, 0.11, RED, "bold", "l"),
    ("text", "Abfuhrkalender Bezirk Küssnacht", 0.93, 0.87, 0.05, (0.35, 0.35, 0.38), "regular", "r", 0.5),
    ("line", 0.06, 0.66, 0.94, 0.66, 0.008, (0.5, 0.5, 0.52))]
_DAYS = [["Mo", "Di", "Mi", "Do", "Fr", "Sa", "So"]] + [[str(d) if 1 <= d <= 31 else "" for d in range(r * 7, r * 7 + 7)] for r in range(5)]
for _r, _row in enumerate(_DAYS):
    for _c, _d in enumerate(_row):
        _x, _y = 0.11 + _c * 0.13, 0.72 if _r == 0 else 0.67 - _r * 0.105
        if _r > 0 and _c == 1 and _d:
            _CAL.append(("icon", "ring", _x, _y, 0.052, RED, (0.95, 0.94, 0.90)))
        if _d:
            _CAL.append(("text", _d, _x, _y, 0.05, (0.35, 0.35, 0.38) if _r == 0 else (RED if _c == 6 else INK), "bold", "c", 0.12))
_CAL.append(("text", "Di = Kehricht (grauer Sack)   Fr 12. / 26. = Papier", 0.5, 0.05, 0.04, (0.35, 0.35, 0.38), "regular", "c", 0.9))
lab("apt_calendar", 300, 440, _CAL, 0.3)

_TB = (0.105, 0.085, 0.075)
lab("apt_table_rings", 512, 284, [("fill", _TB)] + [("icon", "ring", x, y, s, (0.19, 0.155, 0.13), _TB) for x, y, s in
                                                    ((0.22, 0.60, 0.13), (0.27, 0.52, 0.13), (0.70, 0.36, 0.12), (0.55, 0.70, 0.11), (0.80, 0.68, 0.13))] +
    [("ellipse", 0.44, 0.30, 0.07, 0.07, (0.14, 0.115, 0.10)), ("line", 0.1, 0.2, 0.36, 0.26, 0.006, (0.17, 0.14, 0.12)),
     ("line", 0.6, 0.86, 0.9, 0.80, 0.005, (0.17, 0.14, 0.12)), ("line", 0.62, 0.14, 0.68, 0.30, 0.005, (0.16, 0.13, 0.11)),
     ("gloss", 0.38, 0.2, 0.12, 0.2, 0.9)], 0.55)

_R1, _R2, _R3 = (0.42, 0.16, 0.13), (0.72, 0.62, 0.45), (0.16, 0.17, 0.24)
lab("apt_rug", 512, 352, [("fill", _R1), ("rect", 0.03, 0.045, 0.94, 0.91, _R3), ("rect", 0.05, 0.075, 0.90, 0.85, _R2), ("rect", 0.065, 0.097, 0.87, 0.806, _R1),
                          ("stripes", 0.065, 0.097, 0.87, 0.05, 22, _R3, 0.01), ("stripes", 0.065, 0.853, 0.87, 0.05, 22, _R3, -0.01)] +
    [("poly", [(x - 0.09, 0.5), (x, 0.74), (x + 0.09, 0.5), (x, 0.26)], _R3) for x in (0.22, 0.5, 0.78)] +
    [("poly", [(x - 0.06, 0.5), (x, 0.66), (x + 0.06, 0.5), (x, 0.34)], _R2) for x in (0.22, 0.5, 0.78)] +
    [("poly", [(x - 0.025, 0.5), (x, 0.57), (x + 0.025, 0.5), (x, 0.43)], _R1) for x in (0.22, 0.5, 0.78)] +
    [("ellipse", 0.63, 0.30, 0.06, 0.07, (0.36, 0.15, 0.12))], 0.03)

_SPINES = [("Der Nebel am See", (0.12, 0.20, 0.30), CREAM), ("NACHTSCHICHT", (0.05, 0.05, 0.06), (0.9, 0.2, 0.15)), ("Tod am Rigi", (0.50, 0.10, 0.08), CREAM),
           ("Schweizer Sagen", (0.30, 0.22, 0.12), (0.92, 0.80, 0.45)), ("Löten für Anfänger", (0.85, 0.62, 0.10), INK), ("PC selber bauen", (0.80, 0.80, 0.78), (0.1, 0.3, 0.6)),
           ("Gitarre lernen 1", (0.62, 0.30, 0.10), CREAM), ("Atlas der Alpen", (0.16, 0.34, 0.24), CREAM), ("Kochen für Faule", (0.86, 0.36, 0.20), WHITE),
           ("Das grosse Pilzbuch", (0.40, 0.42, 0.26), CREAM), ("Roller selber flicken", (0.20, 0.22, 0.26), (0.95, 0.75, 0.2)), ("FINSTERNIS", (0.10, 0.04, 0.14), (0.75, 0.70, 0.85)),
           ("Uri Schwyz Unterwalden", (0.78, 0.74, 0.64), (0.5, 0.1, 0.08)), ("Kein Schlaf", (0.88, 0.86, 0.80), INK), ("Die Stimmen im Haus", (0.26, 0.10, 0.10), (0.9, 0.85, 0.7)),
           ("Theorieprüfung Kat. A1", (0.10, 0.36, 0.60), WHITE)]
_el = []
for _i, (_t, _c, _k) in enumerate(_SPINES):
    _el += [("view", _i / 16, 0, (_i + 1) / 16, 1), ("fill", _c), ("rect", 0, 0.07, 1, 0.012, _k), ("rect", 0, 0.905, 1, 0.008, _k),
            ("text", _t, 0.5, 0.5, 0.085 if len(_t) < 18 else 0.07, _k, ("serif", "bold", "cond", "round")[_i % 4], "c", 0.72, 90)]
lab("apt_spines", 1024, 256, _el, 0.35)

_BIND = [("Steuern 2021/22", (0.12, 0.12, 0.13)), ("Lohn Rigiblick", (0.10, 0.25, 0.45)), ("Miete / Verwaltung", (0.12, 0.12, 0.13)), ("Krankenkasse", (0.55, 0.10, 0.10))]
_el = []
for _i, (_t, _c) in enumerate(_BIND):
    _el += [("view", _i / 4, 0, (_i + 1) / 4, 1), ("fill", _c), ("rect", 0.14, 0.42, 0.72, 0.42, (0.92, 0.91, 0.86), 0.01),
            ("text", _t, 0.5, 0.63, 0.14, INK, "hand", "c", 0.36, 90), ("circle", 0.5, 0.17, 0.045, (0.01, 0.01, 0.01)), ("circle", 0.5, 0.17, 0.032, (0.6, 0.6, 0.6))]
lab("apt_binders", 384, 384, _el, 0.3)

lab("apt_game_top", 384, 256, [("grad", (0.10, 0.25, 0.40), (0.55, 0.75, 0.90)), ("icon", "mountain", 0.5, 0.52, 0.34, (0.92, 0.94, 0.97), (0.55, 0.62, 0.72)),
                               ("rect", 0, 0, 1, 0.15, (0.72, 0.12, 0.08)), ("text", "GIPFELSTURM  ·  2-4 Spieler  ·  ab 10 Jahren", 0.5, 0.075, 0.055, WHITE, "bold", "c", 0.94),
                               ("text", "GIPFELSTURM", 0.5, 0.84, 0.13, (0.98, 0.85, 0.20), "impact"), ("text", "Wer zuerst oben ist, friert zuerst.", 0.5, 0.71, 0.04, WHITE, "regular")], 0.5)

lab("apt_mag_games", 256, 340, [("fill", (0.08, 0.08, 0.12)), ("rect", 0, 0.80, 1, 0.20, (0.75, 0.10, 0.45)), ("text", "GAMEZEIT", 0.5, 0.90, 0.12, WHITE, "impact"),
                                ("icon", "bolt", 0.3, 0.50, 0.16, (0.20, 0.85, 0.85)), ("text", "Die 50 besten", 0.62, 0.58, 0.04, WHITE, "bold", "c", 0.5),
                                ("text", "Horrorspiele", 0.62, 0.52, 0.05, (0.95, 0.80, 0.20), "bold", "c", 0.5), ("text", "Test: Konsolen unter CHF 300", 0.5, 0.16, 0.032, WHITE, "regular"),
                                ("text", "Nr. 11  ·  CHF 7.90", 0.5, 0.06, 0.025, (0.7, 0.7, 0.7), "regular")], 0.6)
lab("apt_mag_roller", 256, 340, [("grad", (0.85, 0.85, 0.82), (0.95, 0.60, 0.15)), ("text", "Töff & Roller", 0.5, 0.90, 0.09, (0.10, 0.10, 0.12), "black"),
                                 ("circle", 0.30, 0.36, 0.09, (0.10, 0.10, 0.12)), ("circle", 0.72, 0.36, 0.09, (0.10, 0.10, 0.12)), ("circle", 0.30, 0.36, 0.045, (0.6, 0.6, 0.6)),
                                 ("circle", 0.72, 0.36, 0.045, (0.6, 0.6, 0.6)), ("poly", [(0.26, 0.40), (0.40, 0.56), (0.62, 0.56), (0.76, 0.42), (0.60, 0.40), (0.50, 0.46), (0.36, 0.40)], (0.70, 0.12, 0.10)),
                                 ("poly", [(0.62, 0.56), (0.66, 0.70), (0.72, 0.70), (0.70, 0.56)], (0.10, 0.10, 0.12)),
                                 ("text", "125er im Wintertest", 0.5, 0.17, 0.045, (0.10, 0.10, 0.12), "bold"), ("text", "Occasionen ab CHF 900", 0.5, 0.09, 0.03, (0.10, 0.10, 0.12), "regular")], 0.6)
lab("apt_newspaper", 256, 340, [("fill", (0.84, 0.83, 0.78)), ("text", "Seebote", 0.5, 0.92, 0.075, INK, "serif"), ("line", 0.05, 0.86, 0.95, 0.86, 0.006, INK),
                                ("text", "Gratis-Anzeiger für Küssnacht, Merlischachen und Umgebung", 0.5, 0.835, 0.016, INK, "regular", "c", 0.9),
                                ("text", "Wieder Einbruch an", 0.06, 0.76, 0.04, INK, "serif", "l", 0.88), ("text", "der Luzernerstrasse", 0.06, 0.70, 0.04, INK, "serif", "l", 0.88),
                                ("rect", 0.06, 0.38, 0.50, 0.27, (0.45, 0.46, 0.46)), ("rect", 0.10, 0.40, 0.14, 0.17, (0.25, 0.26, 0.27)), ("rect", 0.34, 0.40, 0.18, 0.11, (0.62, 0.62, 0.60)),
                                ("stripes", 0.60, 0.38, 0.34, 0.27, 1, (0.84, 0.83, 0.78))] +
    [("line", 0.60, 0.64 - i * 0.022, 0.94, 0.64 - i * 0.022, 0.006, (0.45, 0.45, 0.45)) for i in range(12)] +
    [("line", 0.06 + (i % 3) * 0.31, 0.33 - (i // 3) * 0.022, 0.32 + (i % 3) * 0.31, 0.33 - (i // 3) * 0.022, 0.006, (0.45, 0.45, 0.45)) for i in range(39)], 0.1)

lab("apt_envelope", 384, 192, [("fill", (0.93, 0.92, 0.88)), ("rect", 0.08, 0.14, 0.50, 0.42, (0.98, 0.98, 0.97), 0.03),
                               ("text", "Herr", 0.11, 0.48, 0.045, INK, "regular", "l"), ("text", "Jonas Imhof", 0.11, 0.40, 0.055, INK, "bold", "l"),
                               ("text", "Luzernerstrasse 41 / Whg. 17", 0.11, 0.31, 0.045, INK, "regular", "l", 0.44), ("text", "6402 Merlischachen", 0.11, 0.22, 0.05, INK, "regular", "l"),
                               ("text", "Seeblick Immobilien AG  ·  Verwaltung", 0.08, 0.86, 0.04, (0.15, 0.30, 0.50), "bold", "l", 0.5),
                               ("rect", 0.80, 0.66, 0.13, 0.26, (0.70, 0.20, 0.15)), ("text", "P.P.", 0.865, 0.80, 0.07, WHITE, "bold"), ("text", "A-PRIORITY", 0.72, 0.56, 0.035, INK, "bold", "c", 0.2)], 0.2)
lab("apt_envelope_red", 384, 192, [("fill", (0.90, 0.80, 0.78)), ("rect", 0.08, 0.14, 0.50, 0.42, (0.98, 0.98, 0.97), 0.03),
                                   ("text", "Jonas Imhof", 0.11, 0.42, 0.055, INK, "bold", "l"), ("text", "Luzernerstrasse 41 / Whg. 17", 0.11, 0.32, 0.045, INK, "regular", "l", 0.44),
                                   ("text", "6402 Merlischachen", 0.11, 0.23, 0.05, INK, "regular", "l"), ("text", "Krankenkasse Rigisana", 0.08, 0.86, 0.045, (0.5, 0.1, 0.1), "bold", "l", 0.5),
                                   ("text", "2. MAHNUNG", 0.74, 0.30, 0.09, RED, "impact", "c", 0.3, 12)], 0.2)

lab("apt_pizza_top", 512, 512, [("fill", (0.90, 0.86, 0.76)), ("circle", 0.5, 0.52, 0.36, (0.72, 0.12, 0.08)), ("circle", 0.5, 0.52, 0.335, (0.90, 0.86, 0.76)),
                                ("icon", "flame", 0.5, 0.60, 0.11, (0.72, 0.12, 0.08), (0.92, 0.62, 0.12)),
                                ("text", "PIZZERIA", 0.5, 0.445, 0.05, (0.10, 0.35, 0.15), "bold"), ("text", "Da Nonno Gino", 0.5, 0.35, 0.085, (0.72, 0.12, 0.08), "script"),
                                ("text", "Hauslieferung bis 23 Uhr", 0.5, 0.26, 0.032, INK, "regular"), ("text", "Küssnacht  ·  041 555 01 17", 0.5, 0.075, 0.04, (0.10, 0.35, 0.15), "bold"),
                                ("stripes", 0, 0.93, 1, 0.07, 14, (0.10, 0.35, 0.15), 0.02), ("stripes", 0.035, 0.93, 1, 0.07, 14, (0.72, 0.12, 0.08), 0.02),
                                ("ellipse", 0.78, 0.22, 0.09, 0.07, (0.80, 0.74, 0.60))], 0.15)
lab("apt_pizza_side", 512, 48, [("fill", (0.90, 0.86, 0.76)), ("text", "Da Nonno Gino  ·  heiss & knusprig  ·  041 555 01 17", 0.5, 0.5, 0.42, (0.72, 0.12, 0.08), "bold", "c", 0.9)], 0.15)

lab("apt_tape_a", 256, 56, [("fill", (0.88, 0.84, 0.70)), ("text", "BÜCHER + Kabel", 0.5, 0.5, 0.50, INK, "hand", "c", 0.9)], 0.3)
lab("apt_tape_b", 256, 56, [("fill", (0.88, 0.84, 0.70)), ("text", "Mami Sachen", 0.5, 0.5, 0.50, INK, "hand", "c", 0.9)], 0.3)
lab("apt_doormat", 384, 256, [("fill", (0.40, 0.29, 0.17)), ("stripes", 0, 0, 1, 1, 60, (0.44, 0.33, 0.20)), ("rect", 0.04, 0.06, 0.92, 0.025, (0.07, 0.06, 0.05)),
                              ("rect", 0.04, 0.915, 0.92, 0.025, (0.07, 0.06, 0.05)), ("text", "GRÜEZI", 0.5, 0.58, 0.26, (0.07, 0.06, 0.05), "black", "c", 0.82),
                              ("text", "Schuhe ab, gäll!", 0.5, 0.26, 0.10, (0.07, 0.06, 0.05), "script"), ("ellipse", 0.5, 0.42, 0.30, 0.2, (0.36, 0.27, 0.17))], 0.02)
lab("apt_intercom_name", 96, 36, [("fill", (0.95, 0.95, 0.92)), ("text", "17  IMHOF", 0.5, 0.5, 0.42, INK, "bold", "c", 0.88)], 0.5)
lab("apt_fuse_sheet", 200, 280, [("fill", (0.90, 0.87, 0.74)), ("text", "SICHERUNGEN  Whg. 17", 0.5, 0.92, 0.045, INK, "bold", "c", 0.9), ("line", 0.06, 0.87, 0.94, 0.87, 0.005, INK)] +
    [("text", t, 0.08, 0.79 - i * 0.115, 0.05, (0.10, 0.15, 0.45), "hand", "l", 0.86) for i, t in enumerate(("1  Zimmer Licht 10A", "2  Zimmer Dosen 10A", "3  Küche 10A", "4  Herd 16A", "5  Bad / Boiler", "6  Gang  (!! fällt raus)"))] +
    [("text", "Hauswart: 041 555 01 40", 0.5, 0.06, 0.035, INK, "regular", "c", 0.9)], 0.1)
lab("apt_fuse_warn", 64, 64, [("fill", (0.92, 0.75, 0.10)), ("poly", [(0.5, 0.92), (0.95, 0.10), (0.05, 0.10)], BLACK), ("poly", [(0.5, 0.78), (0.82, 0.17), (0.18, 0.17)], (0.92, 0.75, 0.10)),
                              ("icon", "bolt", 0.5, 0.40, 0.19, BLACK)], 0.4)
lab("apt_rigi_patch", 256, 96, [("fill", WHITE), ("rect", 0.02, 0.06, 0.96, 0.88, (0.05, 0.24, 0.15), 0.1), ("icon", "mountain", 0.16, 0.52, 0.28, WHITE, (0.75, 0.85, 0.78)),
                                ("text", "RIGIBLICK", 0.62, 0.62, 0.26, WHITE, "black", "c", 0.62), ("text", "Tankstelle & Shop", 0.62, 0.28, 0.14, (0.92, 0.80, 0.25), "bold", "c", 0.6)], 0.1)
lab("apt_name_tag", 128, 44, [("fill", (0.93, 0.93, 0.91)), ("rect", 0, 0.70, 1, 0.30, RIGI), ("text", "Rigiblick", 0.5, 0.85, 0.16, WHITE, "bold"),
                              ("text", "J    n  s", 0.5, 0.36, 0.30, (0.70, 0.70, 0.70), "bold", "c", 0.8)], 0.6)
lab("apt_photo_a", 160, 200, [("grad", (0.70, 0.74, 0.74), (0.50, 0.62, 0.74)), ("rect", 0, 0, 1, 0.42, (0.36, 0.46, 0.52)), ("rect", 0, 0, 1, 0.16, (0.50, 0.46, 0.38)),
                              ("icon", "mountain", 0.5, 0.56, 0.20, (0.40, 0.46, 0.52), (0.85, 0.86, 0.88)),
                              ("rect", 0.27, 0.10, 0.17, 0.30, (0.55, 0.20, 0.16), 0.03), ("circle", 0.355, 0.47, 0.065, (0.80, 0.64, 0.52)),
                              ("rect", 0.52, 0.10, 0.20, 0.36, (0.20, 0.24, 0.34), 0.03), ("circle", 0.62, 0.53, 0.07, (0.78, 0.62, 0.50)), ("rect", 0.555, 0.565, 0.13, 0.04, (0.25, 0.18, 0.12), 0.02)], 0.6)
lab("apt_photo_b", 200, 150, [("grad", (0.78, 0.80, 0.74), (0.55, 0.70, 0.82)), ("rect", 0, 0, 1, 0.30, (0.34, 0.44, 0.26)),
                              ("poly", [(0.25, 0.30), (0.25, 0.56), (0.45, 0.72), (0.65, 0.56), (0.65, 0.30)], (0.40, 0.26, 0.16)), ("poly", [(0.20, 0.56), (0.45, 0.76), (0.70, 0.56), (0.66, 0.53), (0.45, 0.70), (0.24, 0.53)], (0.25, 0.14, 0.10)),
                              ("rect", 0.40, 0.30, 0.09, 0.17, (0.18, 0.10, 0.07)), ("rect", 0.54, 0.40, 0.07, 0.08, (0.85, 0.80, 0.55)),
                              ("rect", 0.78, 0.30, 0.03, 0.16, (0.20, 0.14, 0.10)), ("circle", 0.795, 0.55, 0.13, (0.16, 0.34, 0.18))], 0.6)
lab("apt_trophy_plate", 96, 32, [("fill", (0.75, 0.62, 0.30)), ("text", "Grümpelturnier 2014", 0.5, 0.68, 0.24, (0.15, 0.10, 0.04), "bold", "c", 0.9),
                                 ("text", "3. Rang  ·  FC Nachtschicht", 0.5, 0.28, 0.22, (0.15, 0.10, 0.04), "regular", "c", 0.9)], 0.7)
lab("apt_postit", 96, 96, [("fill", (0.95, 0.86, 0.35)), ("text", "Schlüssel!", 0.5, 0.78, 0.13, (0.10, 0.12, 0.40), "hand", "c", 0.86),
                           ("text", "Herd aus?", 0.5, 0.52, 0.13, (0.10, 0.12, 0.40), "hand", "c", 0.86), ("text", "2x abschliessen", 0.5, 0.26, 0.11, (0.10, 0.12, 0.40), "hand", "c", 0.86)], 0.15)
lab("apt_router_brand", 96, 24, [("fill", (0.90, 0.90, 0.88)), ("text", "netli box 3", 0.5, 0.5, 0.5, (0.15, 0.35, 0.65), "round", "c", 0.9)], 0.4)
lab("apt_mug_wrap", 256, 96, [("fill", (0.88, 0.70, 0.12)), ("text", "RIGIBLICK", 0.5, 0.56, 0.15, RIGI, "black", "c", 0.19), ("text", "Tankstelle & Shop", 0.5, 0.36, 0.07, RIGI, "bold", "c", 0.17),
                              ("icon", "mountain", 0.5, 0.80, 0.10, RIGI, (0.88, 0.70, 0.12))], 0.85)
lab("apt_mug_plain", 16, 16, [("fill", (0.88, 0.70, 0.12))], 0.85)
lab("apt_fob", 48, 64, [("fill", RIGI), ("text", "17", 0.5, 0.55, 0.36, WHITE, "black"), ("text", "RIGIBLICK", 0.5, 0.18, 0.09, WHITE, "bold", "c", 0.86)], 0.5)
lab("apt_heater_panel", 96, 160, [("fill", (0.80, 0.80, 0.77)), ("text", "WÄRMELI", 0.5, 0.92, 0.07, INK, "black", "c", 0.86), ("text", "2000 W", 0.5, 0.83, 0.045, INK, "regular"),
                                  ("text", "MIN  ·  ·  ·  MAX", 0.5, 0.70, 0.04, INK, "bold", "c", 0.86), ("text", "0    I    II    III", 0.5, 0.36, 0.045, INK, "bold", "c", 0.86),
                                  ("text", "Nicht abdecken!", 0.5, 0.05, 0.04, RED, "bold", "c", 0.9)], 0.4)
lab("apt_tv_brand", 64, 14, [("fill", (0.03, 0.03, 0.035)), ("text", "ORVIS", 0.5, 0.5, 0.6, (0.6, 0.6, 0.62), "bold", "c", 0.8)], 0.7)
lab("apt_sticker", 96, 96, [("fill", (0.95, 0.95, 0.92)), ("circle", 0.5, 0.5, 0.46, (0.10, 0.10, 0.12)), ("icon", "bolt", 0.5, 0.56, 0.22, (0.92, 0.75, 0.15)),
                            ("text", "NEBELHORN", 0.5, 0.20, 0.11, WHITE, "impact", "c", 0.7)], 0.5)


# ================================================================================================ helpers

def fab(name, col, **kw):
    return M.fabric("AptRooms" + name, col, **kw)


def _co(ob):
    a = np.empty(len(ob.data.vertices) * 3, np.float32)
    ob.data.vertices.foreach_get("co", a)
    return a.reshape(-1, 3)


def _set(ob, a):
    ob.data.vertices.foreach_set("co", a.astype(np.float32).ravel())
    ob.data.update()


def _list(obs):
    return list(obs) if isinstance(obs, (list, tuple)) else [obs]


def dent(ob, c, r, depth):
    """Presses a soft hollow into the upper side of a piece (pillow, cushion)."""
    a = _co(ob)
    d2 = ((a[:, :2] - np.array(c[:2], np.float32)) ** 2).sum(1)
    m = a[:, 2] > c[2]
    a[m, 2] -= depth * np.exp(-d2[m] / (r * r))
    _set(ob, a)


def on_floor(obs, z=0.0):
    """Shifts a group so that its lowest point rests on z."""
    obs = _list(obs)
    lo = min(float(_co(o)[:, 2].min()) for o in obs)
    T.move(obs, by=(0, 0, z - lo))
    return obs


def flatten_below(obs, z=0.0):
    """Soft things lying on the floor: whatever sags below z is pressed flat."""
    for o in _list(obs):
        a = _co(o)
        a[:, 2] = np.maximum(a[:, 2], z)
        _set(o, a)


def squash(obs, scale, about=(0, 0, 0)):
    m = Matrix.Translation(about) @ Matrix.Diagonal((*scale, 1)) @ Matrix.Translation(-Vector(about))
    for o in _list(obs):
        o.data.transform(m)


def map_top(ob, rect, flip=False):
    """Planar atlas UVs from above (rugs, mats): the piece's XY bounds fill the rectangle."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    lock = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
    xs = [v.co.x for v in bm.verts]; ys = [v.co.y for v in bm.verts]
    x0, x1, y0, y1 = min(xs), max(xs), min(ys), max(ys)
    for f in bm.faces:
        f[lock] = 1
        for l in f.loops:
            s, t = (l.vert.co.x - x0) / (x1 - x0), (l.vert.co.y - y0) / (y1 - y0)
            if flip:
                s = 1 - s
            l[uv].uv = (rect[0] + (rect[2] - rect[0]) * s, rect[1] + (rect[3] - rect[1]) * t)
    bm.to_mesh(me)
    bm.free()


def psheet(fn, mat, res=(16, 16), thickness=0.004, at=(0, 0, 0), rot=(0, 0, 0), part="main"):
    """Parametric surface: fn(u, v) -> (x, y, z), u, v in -1..1."""
    def g(u, v):
        p = fn(u, v)
        return (p[0] - u, p[1] - v, p[2])
    return T.sheet(2, 2, g, at, mat, res=res, thickness=thickness, rot=rot, part=part)


def preview_open(name, frac=0.8):
    if not OPEN:
        return
    pv = T.CUR.pivots[name]
    obs = [o for o in T.CUR.objs if o["part"] == name]
    if pv["slide"]:
        T.move(obs, by=tuple(c * frac for c in pv["slide"]))
    else:
        ax = pv["axis"]
        T.move(obs, rot=tuple(a * pv["angle"] * frac for a in ax), about=pv["pivot"])


def drawer(name, w, h, d, at, front, inner=None, pull=0.30, handle="knob", hm=None):
    """Sliding drawer: `at` = centre of the 18 mm front panel. Real box behind the front."""
    x, y, z = at
    T.part(name, (x, y, z), slide=(0, -pull, 0))
    T.box((w, 0.018, h), (x, y, z), front, bevel=0.003, part=name)
    inner = inner or M("LaminateWhite")
    bw, bh, yc = w - 0.05, h - 0.05, y + 0.009 + d / 2
    T.box((bw, d, 0.006), (x, yc, z - bh / 2 + 0.003), inner, bevel=0.001, part=name)
    for sx in (-1, 1):
        T.box((0.012, d, bh), (x + sx * (bw / 2 - 0.006), yc, z), inner, bevel=0.001, part=name)
    T.box((bw, 0.012, bh), (x, y + 0.009 + d - 0.006, z), inner, bevel=0.001, part=name)
    hm = hm or M("Chrome")
    if handle == "knob":
        for sx in ((-1, 1) if w > 0.5 else (0,)):
            T.cyl(0.007, 0.016, (x + sx * w * 0.27, y - 0.016, z), hm, seg=10, axis='y', bevel=0.001, part=name)
            T.cyl(0.015, 0.012, (x + sx * w * 0.27, y - 0.029, z), hm, seg=14, axis='y', bevel=0.004, part=name)
    elif handle == "bar":
        T.cyl(0.006, min(0.16, w * 0.4), (x, y - 0.032, z + h * 0.15), hm, seg=10, axis='x', bevel=0.002, part=name)
        for sx in (-1, 1):
            T.cyl(0.004, 0.026, (x + sx * min(0.06, w * 0.15), y - 0.02, z + h * 0.15), hm, seg=8, axis='y', bevel=0.001, part=name)
    elif handle == "groove":
        T.box((w * 0.3, 0.004, 0.014), (x, y - 0.008, z + h / 2 - 0.02), M("PlasticBlack"), bevel=0.001, part=name)


def hanger(at, w=0.40, mat=None, yaw=0, part="main"):
    """Clothes hanger, `at` = top of the shoulder triangle; the hook reaches 0.08 above it."""
    mk = T.mark()
    T.tube([(-w / 2, 0, -0.085), (0, 0, 0), (w / 2, 0, -0.085)], 0.005, (0, 0, 0), mat or M("PlasticWhite"), seg=6, closed=True, smooth=0, part=part)
    T.tube([(0, 0, 0), (0, 0, 0.035), (0.018, 0, 0.06), (0.0, 0, 0.082), (-0.02, 0, 0.062)], 0.0025, (0, 0, 0), M("Chrome"), seg=5, part=part)
    obs = T.since(mk)
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)
    return obs


def garment(at, mat, w=0.46, h=0.62, t=0.07, sleeve=0.55, so=0.035, hood=False, collar=None, zipm=None, hem=None, yaw=0, seed=1, part="main", lean=0,
            swing=7, res=12, hood_off=None):
    """Hanging jacket / shirt: body, sleeves, optional hood, collar, zip and ribbed hem. `at` = shoulder line centre."""
    mk = T.mark()
    T.soft((w, h, t), (0, 0, -h / 2), mat, puff=0.45, wrinkle=0.007, seed=seed, res=res, pinch=0.55, rot=(90, 0, 0), part=part)
    if sleeve:
        for sx in (-1, 1):
            a = T.soft((0.125, sleeve, t * 0.85), (sx * (w / 2 + so), 0, -sleeve / 2 - 0.02), mat, puff=0.7, wrinkle=0.006, seed=seed + 2 + sx, res=max(5, res - 5), pinch=0.8,
                       rot=(90, 0, 0), part=part)
            T.move(a, rot=(0, -sx * swing, 0), about=(sx * w / 2, 0, -0.02))
            if hem:
                c = T.cyl(0.05, 0.05, (sx * (w / 2 + so), 0, -sleeve - 0.01), hem, seg=12, bevel=0.01, part=part)
                squash(c, (1, t * 6, 1), (sx * (w / 2 + so), 0, 0))
                T.move(c, rot=(0, -sx * swing, 0), about=(sx * w / 2, 0, -0.02))
    if hood:
        T.soft((0.27, 0.32, 0.09), (0, (t / 2 + 0.025) if hood_off is None else hood_off, -0.13), mat, puff=0.8, wrinkle=0.008, seed=seed + 5, res=max(6, res - 4), pinch=0.85, rot=(97, 0, 0), part=part)
    if collar:
        T.tube([(-0.075, 0, 0.0), (-0.05, -t * 0.45, -0.035), (0.05, -t * 0.45, -0.035), (0.075, 0, 0.0), (0.05, t * 0.4, 0.012), (-0.05, t * 0.4, 0.012)], 0.016,
               (0, 0, 0), collar, seg=6, closed=True, part=part)
    if zipm:
        T.box((0.009, 0.004, h * 0.90), (0, -t / 2 - 0.0015, -h * 0.50), zipm, bevel=0.001, part=part)
        T.box((0.008, 0.006, 0.022), (0, -t / 2 - 0.004, -h * 0.20), zipm, bevel=0.002, part=part)
    if hem:
        T.box((w * 0.93, t * 0.80, 0.05), (0, 0, -h + 0.02), hem, bevel=0.012, seg=2, part=part)
    obs = T.since(mk)
    if lean:
        T.move(obs, rot=(lean, 0, 0))
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)
    return obs


def folded(at, w, d, mats, seed=1, th=0.032, part="main"):
    """Stack of folded clothes, `at` = bottom centre."""
    rng = np.random.default_rng(seed)
    z = at[2]
    for i, m in enumerate(mats):
        T.soft((w * rng.uniform(0.9, 1.0), d * rng.uniform(0.9, 1.0), th), (at[0] + rng.uniform(-0.01, 0.01), at[1] + rng.uniform(-0.01, 0.01), z + th / 2), m,
               puff=0.35, wrinkle=0.003, seed=seed + i, res=8, pinch=0.4, rot=(0, 0, rng.uniform(-5, 5)), part=part)
        T.box((w * 0.86, 0.006, th * 0.25), (at[0], at[1] - d * 0.47, z + th / 2), m, bevel=0.002, rot=(0, 0, 0), part=part)      # the fold facing the front
        z += th * 0.86


SOLE_OUT = [(0.0, 0.142), (0.03, 0.135), (0.048, 0.105), (0.052, 0.06), (0.046, 0.0), (0.042, -0.07), (0.04, -0.115), (0.025, -0.14), (0, -0.145),
            (-0.025, -0.14), (-0.04, -0.115), (-0.042, -0.07), (-0.046, 0.0), (-0.052, 0.06), (-0.048, 0.105), (-0.03, 0.135)]


_SY = [-0.142, -0.135, -0.105, -0.06, 0.0, 0.07, 0.115, 0.14, 0.145]
_SW = [0.004, 0.03, 0.048, 0.052, 0.046, 0.042, 0.04, 0.025, 0.004]


def loft(rings, mat, at=(0, 0, 0), rot=(0, 0, 0), part="main", name="loft"):
    """Skin over a row of closed cross-sections (lists of points), capped at both ends."""
    bm = bmesh.new()
    vs = [[bm.verts.new(p) for p in ring] for ring in rings]
    for a, b in zip(vs, vs[1:]):
        n = len(a)
        for i in range(n):
            j = (i + 1) % n
            bm.faces.new((a[i], a[j], b[j], b[i]))
    bm.faces.new(vs[0])
    bm.faces.new(list(reversed(vs[-1])))
    return T._emit(name, bm, mat, at, rot, part)


def _sm(t):
    t = min(1.0, max(0.0, t))
    return t * t * (3 - 2 * t)


def _shoe_ring(t, h, z0, inset=0.93, n=11, grow=0.0):
    y = -0.140 + 0.283 * t
    w = float(np.interp(y, _SY, _SW)) * inset + grow
    out = []
    for a in np.linspace(0, math.pi, n):
        c, s = math.cos(a), math.sin(a)
        out.append((w * math.copysign(abs(c) ** 0.75, c) * (1 - 0.18 * s), y, z0 + (h + grow) * s ** 0.8))
    return out


def shoe(at, yaw=0, kind="sneaker", upper=None, accent=None, roll=0, part="main"):
    """One shoe, toe towards -Y before `yaw`. kind: sneaker | boot | slipper. The upper is lofted over the sole outline."""
    mk = T.mark()
    boot = kind == "boot"
    th = 0.028 if boot else (0.014 if kind == "slipper" else 0.024)
    upper = upper or M("FabricDark")
    solem = M("Rubber") if boot else (M("RubberGrey") if kind == "slipper" else M("PlasticWhite"))
    T.extrude(SOLE_OUT, th, (0, 0, th / 2 + 0.004), solem, bevel=0.005, rot=(90, 0, 0), part=part, name="sole")
    T.extrude([(x * 0.96, z * 0.97) for x, z in SOLE_OUT], 0.006, (0, 0, 0.003), M("Rubber"), bevel=0.001, rot=(90, 0, 0), part=part, name="outsole")
    if boot:
        T.box((0.076, 0.085, 0.012), (0, 0.092, 0.006), M("Rubber"), bevel=0.003, part=part)
        for i in range(5):
            T.box((0.086, 0.012, 0.006), (0, -0.115 + i * 0.03, 0.003), M("Rubber"), bevel=0.001, part=part)
    z0 = th + 0.002

    if kind == "slipper":
        def hf(t): return (0.012 + 0.05 * _sm(t / 0.3) * (1 - _sm((t - 0.45) / 0.12))) * min(1.0, t / 0.08) ** 0.5
    elif boot:
        def hf(t): return (0.040 + 0.024 * _sm(t / 0.35) + 0.062 * _sm((t - 0.36) / 0.2)) * min(1.0, t / 0.1) ** 0.5
    else:
        def hf(t): return (0.034 + 0.046 * _sm(t / 0.52)) * min(1.0, t / 0.1) ** 0.5
    ts = [0.012 + (0.975 - 0.012) * k / 22 for k in range(23)]
    loft([_shoe_ring(t, hf(t), z0) for t in ts], upper, part=part, name="upper")
    if kind == "slipper":
        T.box((0.08, 0.13, 0.008), (0, 0.06, z0 + 0.004), accent or M("FabricBeige"), bevel=0.003, part=part)
    else:
        if not boot:                                             # rubber toe cap and foxing stripe
            loft([_shoe_ring(t, hf(t), z0, grow=0.002) for t in ts[:5]], M("PlasticWhite"), part=part, name="toecap")
        H = hf(0.75)
        c = T.cyl(0.027, 0.006, (0, 0.070, z0 + H - 0.0015), M("FabricDark"), seg=16, bevel=0.001, part=part)      # the opening
        squash(c, (1, 1.75, 1), (0, 0.070, 0))
        c = T.torus(0.029, 0.0075, (0, 0.070, z0 + H - 0.003), accent or upper, seg=18, rseg=6, part=part)         # padded collar
        squash(c, (1, 1.75, 1), (0, 0.070, 0))
        lace = fab("LaceTan", (0.55, 0.45, 0.28)) if boot else M("FabricWhite")
        t0, t1, n = (0.22, 0.52, 6) if boot else (0.24, 0.50, 5)
        for i in range(n):
            t = t0 + (t1 - t0) * i / (n - 1)
            ring = _shoe_ring(t, hf(t), z0, grow=0.0025)
            T.tube([ring[3], ring[5], ring[7]], 0.0026, (0, 0, 0), lace, seg=5, part=part)
            for k in (3, 7):
                T.cyl(0.0045, 0.002, ring[k], M("Chrome") if boot else M("PlasticWhite"), seg=8, bevel=0.0005,
                      rot=(0, 55 if k == 3 else -55, 0), part=part)
        top = _shoe_ring(t1 + 0.03, hf(t1 + 0.03), z0, grow=0.004)[5]
        T.soft((0.05, 0.07, 0.014), (0, top[1] + 0.012, top[2] + 0.012), accent or upper, puff=0.7, wrinkle=0.001, seed=4, res=6, pinch=0.6,
               rot=(38 if boot else 30, 0, 0), part=part)                                                           # tongue
        T.tube([(0.008, top[1] - 0.008, top[2]), (0.03, top[1] + 0.004, top[2] + 0.006), (0.047, top[1] + 0.012, top[2] - 0.03)], 0.002, (0, 0, 0), lace, seg=4, part=part)
        T.tube([(-0.008, top[1] - 0.008, top[2]), (-0.026, top[1] + 0.012, top[2] + 0.008), (-0.045, top[1] + 0.03, top[2] - 0.028)], 0.002, (0, 0, 0), lace, seg=4, part=part)
        if boot:
            T.torus(0.011, 0.003, (0, 0.131, z0 + H + 0.004), M("FabricDark"), seg=10, rseg=5, rot=(0, 90, 0), part=part)     # pull loop
        else:
            T.box((0.02, 0.004, 0.03), (0, 0.139, z0 + 0.045), accent or M("PlasticWhite"), bevel=0.001, rot=(-8, 0, 0), part=part)   # heel tab
    obs = T.since(mk)
    if roll:
        T.move(obs, rot=(0, roll, 0))
        on_floor(obs)
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)
    return obs


def leaf(at, yaw, pitch, L, W, mat, droop=0.3, part="main"):
    """Leaf as a curved, folded sheet growing from `at`."""
    def fn(u, v):
        t = (v + 1) / 2
        wd = math.sin(math.pi * min(1.0, t * 0.9 + 0.08)) ** 0.7
        x = u * W / 2 * wd
        return (x - u * W / 2, L / 2, -droop * L * t * t + 0.25 * abs(x))
    return T.sheet(W, L, fn, at, mat, res=(4, 8), thickness=0.002, rot=(pitch, 0, yaw), part=part)


def book(i, at, h=0.21, th=0.03, d=0.14, rot=(0, 0, 0), part="main"):
    """Book with printed spine number i (0..15) facing -Y; `at` = centre."""
    m, r = LP.use("apt_spines")
    _, pr = LP.use("apt_paper")
    a, b = i / 16, (i + 1) / 16
    cov = LP.sub(r, a + 0.2 / 16, 0.925, b - 0.2 / 16, 0.985)
    T.mapped_box((th, d, h), at, m, dict(front=LP.sub(r, a + 0.004, 0, b - 0.004, 1), left=cov, right=cov, back=pr, top=pr, bottom=pr), bevel=0.0015, rot=rot, part=part, name="book")


def flat_print(lid, w, h, at, yaw=0, part="main", tilt=0):
    """Printed face lying on a surface, readable from the front."""
    m, r = LP.use(lid)
    return T.quad(w, h, at, m, r, rot=(-90 + tilt, 0, yaw), part=part)


def envelope(lid, at, yaw=0, w=0.22, d=0.11, part="main"):
    T.box((w, d, 0.003), at, M("Paper"), bevel=0.0008, seg=1, rot=(0, 0, yaw), part=part)
    flat_print(lid, w - 0.004, d - 0.004, (at[0], at[1], at[2] + 0.0018), yaw, part)


def magazine(lid, at, yaw=0, th=0.006, part="main"):
    m, r = LP.use(lid)
    _, pr = LP.use("apt_paper")
    T.mapped_box((0.21, 0.28, th), at, m, dict(front=pr, top=r, bottom=pr, left=pr, right=pr, back=pr), bevel=0.001, rot=(0, 0, yaw), part=part, name="magazine")


def cable(points, r=0.003, mat=None, part="main", seg=5):
    return T.tube(points, r, (0, 0, 0), mat or M("Rubber"), seg=seg, part=part)


# ================================================================================================ bedroom

@asset("bed_single", "apt_bedroom", "Single bed, pine frame with slatted headboard, rumpled duvet and dented pillow", dims=(1.09, 2.08, 0.95), tol=0.06,
       collider="compound", budget=14000, interact="sleep (Bed component on the root; wake point on the +X side)",
       notes="head end is +Y (back), foot end faces -Y; replaces PropKit.Bed", story="unmade since the last shift")
def bed_single():
    pine = M("WoodPine")
    for sx in (-1, 1):
        T.box((0.03, 2.02, 0.16), (sx * 0.47, 0, 0.27), pine, bevel=0.004)
        T.box((0.05, 0.04, 0.95), (sx * 0.455, 1.03, 0.475), pine, bevel=0.006)
        T.box((0.05, 0.04, 0.42), (sx * 0.455, -1.01, 0.21), pine, bevel=0.006)
        T.box((0.022, 1.96, 0.03), (sx * 0.444, 0, 0.275), pine, bevel=0.002)                       # slat ledge
    T.box((0.86, 0.028, 0.07), (0, 1.03, 0.905), pine, bevel=0.008)
    T.box((0.86, 0.028, 0.06), (0, 1.03, 0.50), pine, bevel=0.004)
    T.box((0.86, 0.028, 0.16), (0, 1.03, 0.27), pine, bevel=0.004)
    for i in range(7):
        T.box((0.062, 0.016, 0.35), (-0.36 + i * 0.12, 1.03, 0.70), pine, bevel=0.003)
    T.box((0.86, 0.028, 0.22), (0, -1.01, 0.29), pine, bevel=0.004)
    for i in range(12):                                                                             # sprung slats, seen from below / the side
        T.box((0.88, 0.07, 0.012), (0, -0.90 + i * 0.165, 0.296), M("LaminateBeech"), bevel=0.002, seg=1)
    T.box((0.90, 1.98, 0.07), (0, 0.0, 0.34), fab("Ticking", (0.60, 0.63, 0.70)), bevel=0.02, seg=2)   # mattress shows below the fitted sheet
    T.box((0.905, 1.985, 0.13), (0, 0.0, 0.425), M("FabricWhite"), bevel=0.04, seg=3)               # fitted sheet
    T.tube([(-0.452, -0.99, 0.365), (0.452, -0.99, 0.365), (0.452, 0.99, 0.365), (-0.452, 0.99, 0.365)], 0.006, (0, 0, 0), M("FabricWhite"), seg=5, closed=True, smooth=0)
    p = T.soft((0.64, 0.42, 0.15), (0.04, 0.76, 0.555), fab("PillowCase", (0.74, 0.76, 0.80)), puff=0.85, wrinkle=0.006, seed=4, res=16, pinch=0.92, rot=(0, 0, -6))
    dent(p, (0.0, 0.76, 0.55), 0.13, 0.045)
    hw, hd = 0.60, 0.74

    def duv(u, v):
        x, y = u * hw, v * hd
        s = x * 0.6 + y * 0.8 - 0.62
        if s > 0:                                   # corner turned back: mirrored across the fold line and lifted
            x, y = x - 1.2 * s, y - 1.6 * s
        top = 0.522 + 0.016 * math.sin(x * 9 + y * 4) * math.sin(y * 7 - x * 3) + 0.008 * math.sin(y * 21 + x * 5)
        if s > 0:
            return (x - u * hw, y - v * hd, top + 0.05 * min(1.0, s / 0.05))
        ex = 0.468
        if abs(x) > ex:
            hang = abs(x) - ex
            xx = math.copysign(ex + 0.014 + 0.012 * math.sin(y * 10) * min(1.0, hang * 10), x)
            return (xx - x, 0, top - 0.02 - hang * 1.0)
        return (0, 0, top - 0.02 * (abs(x) / ex) ** 4)
    T.sheet(2 * hw, 2 * hd, duv, (0, -0.24, 0), fab("Duvet", (0.30, 0.38, 0.46)), res=(30, 30), thickness=0.03)
    T.soft((0.30, 0.34, 0.035), (-0.20, -0.72, 0.56), fab("TeeGrey", (0.45, 0.45, 0.46)), puff=0.8, wrinkle=0.014, seed=9, res=10, pinch=0.8, rot=(0, 0, 25))   # T-shirt thrown on the bed
    T.collider((0, 0, 0.26), (0.98, 2.06, 0.52))
    T.collider((0, 1.03, 0.72), (0.96, 0.05, 0.46))


@asset("bedside_table", "apt_bedroom", "Bedside table, beech laminate, one drawer and an open shelf", dims=(0.40, 0.385, 0.50), collider="box",
       interact="drawer slides (part drawer, 0.22 m)", notes="replaces Nightstand + Nightstand_Drawer")
def bedside_table():
    lam = M("LaminateBeech")
    for sx in (-1, 1):
        T.box((0.018, 0.36, 0.46), (sx * 0.191, 0.01, 0.27), lam, bevel=0.002)
        for sy in (-0.14, 0.16):
            T.cyl(0.014, 0.04, (sx * 0.17, sy, 0.02), M("PlasticBlack"), seg=10, bevel=0.003)
    T.box((0.40, 0.375, 0.02), (0, 0.005, 0.49), lam, bevel=0.003)
    T.box((0.364, 0.35, 0.018), (0, 0.012, 0.049), lam, bevel=0.002)
    T.box((0.364, 0.35, 0.018), (0, 0.012, 0.30), lam, bevel=0.002)
    T.box((0.364, 0.006, 0.44), (0, 0.187, 0.26), M("LaminateWhite"), bevel=0.001)
    drawer("drawer", 0.36, 0.16, 0.32, (0, -0.173, 0.395), lam, pull=0.22, handle="knob", hm=M("SteelBrushed"))
    magazine("apt_mag_games", (0.02, 0.0, 0.062), 8)
    PL.put("water_still_pet", (-0.10, 0.05, 0.058), seg=10)
    preview_open("drawer")


@asset("alarm_clock_radio", "apt_bedroom", "Clock radio with red LED digits", dims=(0.17, 0.115, 0.075), tol=0.12, collider="box",
       interact="ClockInteractable target (shows the time)", notes="replaces AlarmClock + AlarmFace; the digit print is not emissive - add a small red light in Unity")
def alarm_clock_radio():
    blk = M("PlasticBlack")
    T.box((0.17, 0.09, 0.066), (0, 0, 0.037), blk, bevel=0.012, seg=3)
    for sx in (-0.06, 0.06):
        for sy in (-0.03, 0.03):
            T.cyl(0.007, 0.004, (sx, sy, 0.002), M("RubberGrey"), seg=8, bevel=0.001)
    T.box((0.150, 0.003, 0.052), (0, -0.0455, 0.038), M("PlasticGlossBlack"), bevel=0.001)
    m, r = LP.use("apt_clock")
    T.quad(0.11, 0.044, (-0.012, -0.0473, 0.039), m, r)
    T.box((0.003, 0.002, 0.003), (0.060, -0.0473, 0.050), M("LedRed"), bevel=0)
    T.box((0.085, 0.022, 0.006), (-0.025, -0.012, 0.0715), M("PlasticDark"), bevel=0.002)             # snooze bar
    for i in range(4):
        T.box((0.014, 0.010, 0.005), (-0.058 + i * 0.022, 0.018, 0.0715), M("PlasticGrey"), bevel=0.0015)
    T.grille(0.045, 0.05, 7, (0.052, 0.0, 0.0705), M("PlasticDark"), depth=0.003, rot=(90, 0, 0), tilt=0)
    T.cyl(0.011, 0.008, (0.087, 0.012, 0.045), M("PlasticDark"), seg=14, axis='x', bevel=0.002)       # tuning wheel
    cable([(0.05, 0.045, 0.02), (0.06, 0.06, 0.006), (0.02, 0.066, 0.003), (-0.04, 0.062, 0.003), (-0.08, 0.066, 0.003)], 0.002)
    T.tube([(-0.06, 0.045, 0.05), (-0.065, 0.058, 0.03), (-0.03, 0.064, 0.008), (0.0, 0.068, 0.006)], 0.0012, (0, 0, 0), M("PlasticGrey"), seg=4)   # wire aerial


@asset("bedside_lamp", "apt_bedroom", "Small bedside lamp, ceramic base, fabric shade, cord switch", dims=(0.22, 0.25, 0.36), tol=0.1, collider="box",
       interact="light source inside the shade (z = 0.25)", notes="new; goes on the bedside table")
def bedside_lamp():
    T.lathe([(0, 0), (0.06, 0), (0.064, 0.006), (0.058, 0.02), (0.04, 0.04), (0.045, 0.08), (0.05, 0.12), (0.035, 0.16), (0.016, 0.175), (0.016, 0.19), (0, 0.19)],
            (0, 0, 0), M.gloss("AptRoomsLampGlaze", (0.22, 0.38, 0.42), rough=0.2), seg=24)
    T.cyl(0.014, 0.05, (0, 0, 0.215), M("Brass"), seg=12, bevel=0.002)
    T.lathe([(0, 0.24), (0.012, 0.24), (0.026, 0.262), (0.028, 0.285), (0.018, 0.305), (0, 0.31)], (0, 0, 0), M("LightWarm"), seg=14)
    shade = fab("LampShade", (0.80, 0.74, 0.62), rough=0.8)
    T.lathe([(0.105, 0.19), (0.075, 0.36), (0.072, 0.36), (0.102, 0.19), (0.105, 0.19)], (0, 0, 0), shade, seg=28, rot=(3, 2, 0))
    for a in (0, 120, 240):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        T.tube([(0.014 * c, 0.014 * s, 0.232), (0.09 * c, 0.09 * s, 0.26)], 0.0015, (0, 0, 0), M("Chrome"), seg=4, smooth=0)
    cable([(0, 0.05, 0.012), (0.01, 0.09, 0.003), (0.05, 0.12, 0.003), (0.085, 0.10, 0.003), (0.10, 0.07, 0.003)], 0.0022, M("PlasticWhite"))
    T.box((0.018, 0.035, 0.012), (0.045, 0.12, 0.006), M("PlasticWhite"), bevel=0.004, rot=(0, 0, 65))
    T.box((0.006, 0.012, 0.004), (0.045, 0.12, 0.0135), M("PlasticBlack"), bevel=0.001, rot=(0, 0, 65))


@asset("wardrobe_two_door", "apt_bedroom", "Flat-pack wardrobe, two doors, hanging rail with clothes, shelf with folded clothes", dims=(1.00, 0.605, 1.95), tol=0.05,
       collider="box", budget=24000, maxmats=16, interact="doors swing open (parts door_l -110 deg, door_r +110 deg)",
       notes="replaces PropKit.Wardrobe; interior is fully modelled", story="half of it is work clothes")
def wardrobe_two_door():
    lam, H = M("LaminateWhite"), 1.95
    for sx in (-1, 1):
        T.box((0.018, 0.56, H), (sx * 0.491, 0.01, H / 2), lam, bevel=0.002)
    T.box((0.964, 0.56, 0.018), (0, 0.01, H - 0.009), lam, bevel=0.002)
    T.box((0.964, 0.54, 0.018), (0, 0.02, 0.079), lam, bevel=0.002)
    T.box((0.964, 0.018, 0.07), (0, -0.24, 0.035), lam, bevel=0.002)
    T.box((0.975, 0.005, H - 0.02), (0, 0.2875, H / 2), M("LaminateBeech"), bevel=0.001)
    T.box((0.964, 0.50, 0.018), (0, 0.03, 1.62), lam, bevel=0.002)
    T.cyl(0.011, 0.964, (0, 0.02, 1.52), M("Chrome"), seg=12, axis='x', bevel=0.001)
    for sx in (-1, 1):
        T.box((0.006, 0.03, 0.04), (sx * 0.479, 0.02, 1.525), M("PlasticWhite"), bevel=0.002)
    green = fab("RigiFleece", (0.07, 0.27, 0.17))
    hung = [(-0.36, fab("JacketNavy", (0.10, 0.13, 0.20)), 0.78, True, M("Chrome")), (-0.20, green, 0.62, False, M("Chrome")),
            (-0.07, fab("TeeRed", (0.52, 0.14, 0.12)), 0.66, False, None), (0.10, fab("HoodieGrey", (0.42, 0.42, 0.44)), 0.62, True, None),
            (0.30, M("FabricWhite"), 0.64, False, None)]
    for i, (x, m, h, hood, z) in enumerate(hung):
        garment((x, 0.02, 1.455), m, w=0.36, h=h, t=0.055, sleeve=h * 0.85, so=0.0, hood=hood, zipm=z, yaw=90 + (i * 7 % 9 - 4), seed=20 + i, swing=0, res=9)
        hanger((x, 0.02, 1.458), 0.38, M("LaminateWhite"), yaw=90 + (i * 7 % 9 - 4))
    hanger((0.42, 0.02, 1.458), 0.38, M("LaminateWhite"), yaw=78)
    folded((-0.28, 0.02, 1.629), 0.30, 0.34, [M("FabricDark"), fab("Denim", (0.16, 0.22, 0.36)), fab("HoodieGrey", (0.42, 0.42, 0.44)), green], seed=3)
    folded((0.08, 0.02, 1.629), 0.30, 0.34, [M("FabricWhite"), fab("Denim", (0.16, 0.22, 0.36))], seed=5, th=0.05)
    T.soft((0.24, 0.30, 0.14), (0.36, 0.04, 1.70), M("FabricWhite"), puff=0.9, wrinkle=0.006, seed=8, res=8, pinch=0.9)                # spare pillow stuffed in
    T.box((0.33, 0.21, 0.12), (0.26, 0.02, 0.148), M("Cardboard"), bevel=0.003, rot=(0, 0, 6))                                         # shoe box
    T.box((0.335, 0.215, 0.03), (0.26, 0.02, 0.215), M("Cardboard"), bevel=0.003, rot=(0, 0, 6))
    T.soft((0.36, 0.30, 0.20), (-0.22, 0.03, 0.19), M("FabricDark"), puff=0.7, wrinkle=0.012, seed=6, res=9, pinch=0.6)                 # sports bag
    T.torus(0.07, 0.008, (-0.22, 0.03, 0.27), M("FabricDark"), seg=12, rseg=5, arc=180, rot=(90, 0, 0))
    for name, sx, ang in (("door_l", -1, -110), ("door_r", 1, 110)):
        T.part(name, (sx * 0.5, -0.279, 0), (0, 0, 1), angle=ang)
        T.box((0.496, 0.018, 1.868), (sx * 0.25, -0.279, 1.011), lam, bevel=0.002, part=name)
        T.cyl(0.006, 0.17, (sx * 0.045, -0.31, 1.02), M("Chrome"), seg=10, bevel=0.002, part=name)
        for dz in (-0.06, 0.06):
            T.cyl(0.004, 0.024, (sx * 0.045, -0.299, 1.02 + dz), M("Chrome"), seg=8, axis='y', bevel=0.001, part=name)
        for z in (0.25, 1.75):
            T.box((0.035, 0.012, 0.05), (sx * 0.468, -0.264, z), M("SteelBrushed"), bevel=0.002, part=name)                             # hinges (inside)
    m, r = LP.use("apt_sticker")
    T.quad(0.075, 0.075, (0.30, -0.2885, 1.42), m, r, rot=(0, 12, 0), part="door_r")
    m, r = LP.use("apt_postit")
    T.quad(0.07, 0.07, (-0.22, -0.2885, 1.50), m, r, rot=(0, -5, 0), part="door_l")
    preview_open("door_l", 0.9)
    preview_open("door_r", 0.9)


@asset("chest_of_drawers", "apt_bedroom", "Pine chest of three drawers, a sock caught in the middle drawer", dims=(0.80, 0.435, 0.95), collider="box",
       interact="drawers slide (parts drawer1..3, 0.28 m)", notes="new; against the partition wall next to the wardrobe")
def chest_of_drawers():
    pine = M("WoodPine")
    for sx in (-1, 1):
        T.box((0.02, 0.40, 0.72), (sx * 0.38, 0.01, 0.44), pine, bevel=0.003)
        for sy in (-0.16, 0.18):
            T.box((0.045, 0.045, 0.08), (sx * 0.365, sy, 0.04), pine, bevel=0.004)
    T.box((0.80, 0.43, 0.022), (0, 0.0, 0.809), pine, bevel=0.004)
    T.box((0.74, 0.40, 0.018), (0, 0.01, 0.089), pine, bevel=0.002)
    T.box((0.74, 0.006, 0.70), (0, 0.207, 0.44), M("LaminateBeech"), bevel=0.001)
    for i in range(3):
        z = 0.21 + i * 0.232
        drawer(f"drawer{i + 1}", 0.756, 0.222, 0.36, (0, -0.199, z), pine, pull=0.28, handle="knob", hm=M("WoodWalnut"))
        if i < 2:
            T.box((0.74, 0.38, 0.012), (0, 0.01, z + 0.116), pine, bevel=0.001)

    def sock(u, v):
        y = v * 0.07
        return (0, -y + (-0.012 if y > 0 else 0.004 * math.sin(u * 4)), -abs(y) * (1.0 if y < 0 else 0.3))
    T.sheet(0.07, 0.14, sock, (0.18, -0.20, 0.21 + 0.232 + 0.114), fab("SockRed", (0.60, 0.16, 0.14)), res=(4, 10), thickness=0.005, part="drawer2")
    folded((0.1, 0.0, 0.215 + 0.464 - 0.08), 0.26, 0.28, [fab("TeeGrey", (0.45, 0.45, 0.46)), M("FabricDark")], seed=2, part="drawer3")
    PL.put("energy_can", (-0.28, 0.08, 0.82), seg=10)
    T.box((0.10, 0.07, 0.022), (0.22, 0.05, 0.831), fab("WalletBrown", (0.25, 0.15, 0.09)), bevel=0.006)     # wallet
    T.tube([(0.10, -0.02, 0.823), (0.02, 0.06, 0.823), (-0.06, 0.02, 0.823), (-0.02, -0.06, 0.823)], 0.003, (0, 0, 0), M("FabricDark"), seg=5, closed=True)   # hair tie / lace
    preview_open("drawer1", 0.6)


@asset("laundry_basket", "apt_bedroom", "Slatted plastic laundry basket, overflowing", dims=(0.50, 0.50, 0.66), tol=0.1, collider="box", notes="new; next to the wardrobe")
def laundry_basket():
    wh = M("PlasticLight")
    T.lathe([(0, 0), (0.17, 0), (0.175, 0.01), (0.176, 0.03), (0.165, 0.03), (0.16, 0.012), (0, 0.012)], (0, 0, 0), wh, seg=24)
    n = 22
    for i in range(n):
        a = 2 * math.pi * i / n
        T.box((0.03, 0.005, 0.50), (0.196 * math.cos(a), 0.196 * math.sin(a), 0.275), wh, bevel=0.001, seg=1, rot=(0, 0, math.degrees(a) + 90))
        squash(T.CUR.objs[-1], (1, 1, 1))
    for z, R in ((0.03, 0.176), (0.20, 0.19), (0.37, 0.204), (0.53, 0.217)):
        T.torus(R, 0.008 if z < 0.5 else 0.013, (0, 0, z), wh, seg=24, rseg=6)
    # the slats lean outwards: widen the whole wall towards the top
    for o in T.CUR.objs[1:1 + n]:
        a = _co(o)
        k = 0.88 + (a[:, 2] - 0.03) * 0.46
        a[:, 0] *= k; a[:, 1] *= k
        _set(o, a)
    T.soft((0.34, 0.34, 0.36), (0, 0, 0.36), fab("TeeGrey", (0.45, 0.45, 0.46)), puff=0.8, wrinkle=0.006, seed=3, res=12, pinch=0.6)
    T.soft((0.30, 0.26, 0.16), (0.03, -0.03, 0.575), fab("Denim", (0.16, 0.22, 0.36)), puff=0.85, wrinkle=0.007, seed=5, res=12, pinch=0.85, rot=(8, -6, 20))
    T.soft((0.24, 0.20, 0.12), (-0.07, 0.07, 0.60), fab("RigiFleece", (0.07, 0.27, 0.17)), puff=0.85, wrinkle=0.007, seed=7, res=12, pinch=0.85, rot=(-10, 8, -30))

    def over(u, v):                                       # towel hanging over the rim
        y = v * 0.25
        if y > 0:
            return (0, 0, 0.555 + 0.02 * (1 - y / 0.25) + 0.006 * math.sin(u * 5))
        return (0, -y - 0.018 + 0.006 * math.sin(u * 4 + y * 30), 0.565 + y * 1.0)
    T.sheet(0.20, 0.50, over, (0.02, -0.225, 0), M("TowelBlue"), res=(8, 16), thickness=0.008)
    T.soft((0.09, 0.22, 0.03), (0.17, 0.12, 0.60), M("FabricWhite"), puff=0.8, wrinkle=0.006, seed=11, res=6, pinch=0.8, rot=(-35, 20, 50))    # sock on the edge


@asset("clothes_pile_floor", "apt_bedroom", "Clothes dropped on the floor: hoodie, jeans, T-shirt, socks", dims=(1.29, 1.20, 0.14), tol=0.15, collider="none",
       budget=12000, notes="replaces PropKit.ClothesPile (three places: by the bed, on the bed, near the room door)")
def clothes_pile_floor():
    mk = T.mark()
    jeans_flat((-0.20, 0.36, 0), 12, fab("Denim", (0.16, 0.22, 0.36)))
    hoodie_flat((0.20, -0.02, 0.03), -32, fab("HoodieGrey", (0.42, 0.42, 0.44)))
    T.soft((0.34, 0.30, 0.09), (-0.38, -0.42, 0.045), fab("TeeRed", (0.52, 0.14, 0.12)), puff=0.9, wrinkle=0.009, seed=21, res=14, pinch=0.9, rot=(0, 0, 20))
    T.tube([(0.56, 0.42, 0.02), (0.48, 0.40, 0.022), (0.43, 0.36, 0.02), (0.42, 0.31, 0.018)], 0.02, (0, 0, 0), M("FabricWhite"), seg=7, radii=[0.022, 0.02, 0.02, 0.024, 0.018])
    T.tube([(-0.52, 0.10, 0.02), (-0.46, 0.04, 0.022), (-0.44, -0.02, 0.02), (-0.47, -0.06, 0.018)], 0.02, (0, 0, 0), M("FabricDark"), seg=7, radii=[0.022, 0.02, 0.02, 0.024, 0.018])
    flatten_below(T.since(mk), 0.0)
    T.no_collider()


def hoodie_flat(at, yaw, mat, part="main"):
    """Hoodie lying on the floor, front up: body, one sleeve out, one across the chest, hood, pouch pocket, ribbed hem, drawstrings."""
    mk = T.mark()
    kw = dict(puff=0.72, wrinkle=0.004, pinch=0.96, part=part)
    T.soft((0.52, 0.60, 0.065), (0, 0, 0.035), mat, seed=11, res=14, **kw)
    a = T.soft((0.135, 0.56, 0.05), (0.33, 0.02, 0.03), mat, seed=12, res=9, **kw)
    T.move(a, rot=(0, 0, 24), about=(0.25, 0.26, 0))
    a = T.soft((0.135, 0.54, 0.05), (-0.25, 0.0, 0.075), mat, seed=13, res=9, **kw)
    T.move(a, rot=(0, 0, -68), about=(-0.25, 0.25, 0))                                  # sleeve folded over the chest
    T.soft((0.30, 0.30, 0.075), (0.02, 0.40, 0.04), mat, seed=14, res=10, puff=0.75, wrinkle=0.005, pinch=0.88, rot=(0, 0, 8), part=part)
    T.soft((0.30, 0.17, 0.022), (0, -0.14, 0.066), mat, seed=15, res=7, puff=0.6, wrinkle=0.002, pinch=0.9, part=part)
    rib = fab("RibDark", (0.20, 0.20, 0.22))
    T.box((0.47, 0.055, 0.035), (0, -0.285, 0.026), rib, bevel=0.012, seg=2, part=part)
    T.box((0.10, 0.05, 0.04), (0.415, -0.215, 0.026), rib, bevel=0.012, seg=2, rot=(0, 0, 24), part=part)
    for s in (-1, 1):
        T.tube([(s * 0.05, 0.27, 0.066), (s * 0.06, 0.18, 0.074), (s * 0.085 + 0.02, 0.07, 0.072)], 0.004, (0, 0, 0), M("FabricWhite"), seg=5, part=part)
    obs = T.since(mk)
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)
    return obs


def jeans_flat(at, yaw, mat, part="main"):
    """Jeans lying on the floor, back up: waistband with loops, back pockets, one leg straight, one bent at the knee. Origin = waistband."""
    mk = T.mark()
    kw = dict(puff=0.7, wrinkle=0.0035, pinch=0.95, part=part)
    T.soft((0.40, 0.26, 0.055), (0, -0.12, 0.03), mat, seed=6, res=10, **kw)
    T.soft((0.19, 0.74, 0.045), (-0.115, -0.58, 0.026), mat, seed=2, res=10, rot=(0, 0, -5), **kw)
    T.soft((0.19, 0.40, 0.045), (0.125, -0.40, 0.028), mat, seed=4, res=9, rot=(0, 0, 9), **kw)
    a = T.soft((0.18, 0.40, 0.045), (0.16, -0.76, 0.045), mat, seed=5, res=9, **kw)
    T.move(a, rot=(0, 0, 62), about=(0.16, -0.58, 0))
    T.box((0.385, 0.04, 0.02), (0, 0.0, 0.035), mat, bevel=0.006, part=part)
    for dx in (-0.15, -0.05, 0.06, 0.15):
        T.box((0.012, 0.05, 0.006), (dx, 0.0, 0.046), mat, bevel=0.001, part=part)
    dk = fab("DenimDark", (0.12, 0.17, 0.29))
    for sx in (-1, 1):
        T.box((0.115, 0.125, 0.005), (sx * 0.10, -0.13, 0.059), dk, bevel=0.002, rot=(0, 0, sx * 4), part=part)
    T.box((0.03, 0.02, 0.003), (0.13, 0.0, 0.0465), M("Leather"), bevel=0.001, part=part)                # brand patch
    for sx in (-1, 1):
        T.box((0.19, 0.03, 0.02), (-0.147 if sx < 0 else 0.33, -0.945 if sx < 0 else -0.68, 0.028), dk, bevel=0.006, rot=(0, 0, -5 if sx < 0 else 62), part=part)   # turned-up hems
    obs = T.since(mk)
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)
    return obs


@asset("drying_rack_laundry", "apt_bedroom", "Winged clothes drying rack with laundry", dims=(1.72, 0.57, 1.10), tol=0.08, collider="compound", budget=16000,
       notes="replaces DryingRack (rods, legs, laundry boxes) by the radiator", story="the work polo is always on it")
def drying_rack_laundry():
    wh, y0 = M("PaintWhite"), 0.27
    wing = [(0.38, 0.90), (0.85, 1.07)]
    for sy in (-1, 1):
        T.tube([(-0.85, sy * y0, 1.07), (-0.38, sy * y0, 0.90), (0.38, sy * y0, 0.90), (0.85, sy * y0, 1.07)], 0.009, (0, 0, 0), wh, seg=7, smooth=0)
        T.tube([(-0.38, sy * (y0 + 0.012), 0.90), (0.33, sy * (y0 + 0.012), 0.012)], 0.009, (0, 0, 0), wh, seg=7, smooth=0)
        T.tube([(0.38, sy * (y0 - 0.012), 0.90), (-0.33, sy * (y0 - 0.012), 0.012)], 0.009, (0, 0, 0), wh, seg=7, smooth=0)
        for sx in (-1, 1):
            T.cyl(0.013, 0.024, (sx * 0.33, sy * (y0 + sx * 0.012), 0.012), M("PlasticGrey"), seg=10, bevel=0.003)
            T.tube([(sx * 0.62, sy * y0, 0.987), (sx * 0.40, sy * (y0 - 0.014), 0.80)], 0.005, (0, 0, 0), wh, seg=5, smooth=0)        # wing stays
    for sx in (-1, 1):
        T.tube([(sx * 0.33, -y0, 0.012), (sx * 0.33, y0, 0.012)], 0.007, (0, 0, 0), wh, seg=6, smooth=0)
        T.tube([(sx * 0.85, -y0, 1.07), (sx * 0.85, y0, 1.07)], 0.009, (0, 0, 0), wh, seg=7, smooth=0)
    rods = [(-0.30 + i * 0.10, 0.90) for i in range(7)] + [(sx * (0.44 + i * 0.094), 0.90 + (0.06 + i * 0.094) * 0.362) for sx in (-1, 1) for i in range(5)]
    for x, z in rods:
        T.tube([(x, -y0, z), (x, y0, z)], 0.0035, (0, 0, 0), wh, seg=5, smooth=0)

    def hang(x, z, y, w, long_a, long_b, mat, seed=0, th=0.004):
        """Cloth over the rod at (x, z): width w along the rod, hanging long_a on the -X side and long_b on the +X side."""
        tot = long_a + long_b

        def fn(u, v):
            s = (v + 1) / 2 * tot - long_a                       # signed distance from the rod along the cloth
            wob = 0.004 * math.sin(u * 6 + seed) * min(1.0, abs(s) * 12)
            return (0, math.copysign(0.006 + wob, s) - v * tot / 2, -abs(s) + 0.004)
        T.sheet(w, tot, fn, (x, y, z), mat, res=(8, 14), thickness=th, rot=(0, 0, 90))
    hang(-0.30, 0.90, 0.02, 0.44, 0.34, 0.30, fab("RigiFleece", (0.07, 0.27, 0.17)), 1)            # work polo
    hang(-0.10, 0.90, -0.03, 0.40, 0.30, 0.34, fab("TeeGrey", (0.45, 0.45, 0.46)), 2)
    hang(0.10, 0.90, 0.0, 0.46, 0.42, 0.38, M("Towel"), 3, 0.008)
    hang(0.30, 0.90, 0.08, 0.30, 0.22, 0.20, M("FabricDark"), 4)                                    # boxer shorts
    for k, (x, z) in enumerate(rods[7:10]):
        hang(x, z, -0.16 + k * 0.03, 0.085, 0.17, 0.15, M("FabricWhite") if k != 1 else M("FabricDark"), 5 + k, 0.006)   # socks
        hang(x, z, 0.10 + k * 0.03, 0.085, 0.16, 0.17, M("FabricWhite") if k != 1 else M("FabricDark"), 8 + k, 0.006)
    hang(rods[13][0], rods[13][1], 0.0, 0.42, 0.26, 0.30, fab("TeeRed", (0.52, 0.14, 0.12)), 12)
    hang(rods[15][0], rods[15][1], -0.05, 0.36, 0.42, 0.44, fab("Denim", (0.16, 0.22, 0.36)), 13, 0.006)
    T.collider((0, 0, 0.93), (1.72, 0.57, 0.30))
    T.collider((0, 0, 0.40), (0.70, 0.57, 0.80))


@asset("sneakers_pair", "apt_bedroom", "Pair of worn canvas sneakers, one tipped over", dims=(0.36, 0.33, 0.144), tol=0.15, collider="none", budget=9000,
       notes="replaces PropKit.Shoes in the living room (by the bed)")
def sneakers_pair():
    up = fab("CanvasBlue", (0.14, 0.18, 0.30))
    shoe((-0.07, 0.0, 0), yaw=8, upper=up)
    shoe((0.10, 0.02, 0), yaw=-62, upper=up, roll=83)
    T.no_collider()


@asset("work_shoes_pair", "apt_bedroom", "Pair of black work boots with thick soles", dims=(0.27, 0.31, 0.20), tol=0.15, collider="none", budget=11000,
       notes="replaces the second PropKit.Shoes at the entrance (FamiliarityProp shoes_paired moves it)")
def work_shoes_pair():
    lea = M.paint("AptRoomsBootLeather", (0.035, 0.032, 0.03), rough=0.42, nstr=0.15)
    shoe((-0.065, 0.0, 0), yaw=4, kind="boot", upper=lea)
    shoe((0.065, 0.01, 0), yaw=-9, kind="boot", upper=lea)
    T.no_collider()


@asset("backpack", "apt_bedroom", "Slumped day backpack with a bottle in the side pocket", dims=(0.38, 0.27, 0.46), tol=0.12, collider="box",
       notes="new; on the floor by the desk or by the entrance")
def backpack():
    body = fab("PackGrey", (0.17, 0.19, 0.22))
    acc = fab("PackOrange", (0.72, 0.30, 0.08))
    mk = T.mark()
    T.soft((0.30, 0.44, 0.17), (0, 0, 0.225), body, puff=0.5, wrinkle=0.006, seed=2, res=12, pinch=0.6, rot=(90, 0, 0), sag=0.5)
    T.soft((0.24, 0.24, 0.07), (0, -0.085, 0.16), body, puff=0.6, wrinkle=0.004, seed=3, res=10, pinch=0.6, rot=(90, 0, 0))            # front pocket
    T.tube([(-0.115, -0.123, 0.255), (0, -0.128, 0.275), (0.115, -0.123, 0.255)], 0.004, (0, 0, 0), acc, seg=5)                       # pocket zip
    T.box((0.006, 0.004, 0.03), (0.10, -0.128, 0.245), M("Chrome"), bevel=0.001)
    T.tube([(-0.14, -0.03, 0.30), (-0.10, -0.045, 0.415), (0, -0.05, 0.445), (0.10, -0.045, 0.415), (0.14, -0.03, 0.30)], 0.004, (0, 0, 0), acc, seg=5)    # main zip
    T.torus(0.04, 0.007, (0, 0.045, 0.44), body, seg=12, rseg=5, arc=180, rot=(90, 0, 0))                                              # grab handle
    for sx in (-1, 1):
        T.tube([(sx * 0.08, 0.075, 0.42), (sx * 0.10, 0.105, 0.33), (sx * 0.115, 0.10, 0.15), (sx * 0.12, 0.07, 0.05)], 0.02, (0, 0, 0), body, seg=6)
        squash(T.CUR.objs[-1], (1, 0.45, 1), (0, 0.09, 0))
        T.box((0.03, 0.01, 0.02), (sx * 0.118, 0.085, 0.12), M("PlasticBlack"), bevel=0.003)
    T.soft((0.03, 0.13, 0.15), (0.158, 0.0, 0.11), M("FabricDark"), puff=0.4, wrinkle=0.002, seed=5, res=6, pinch=0.4, rot=(0, 0, 0))   # mesh side pocket
    PL.put("water_still_pet", (0.165, 0.0, 0.04), rot=(0, 6, 0), seg=10)
    m, r = LP.use("apt_sticker")
    T.quad(0.05, 0.05, (-0.05, -0.1215, 0.13), m, r, rot=(0, 15, 0))
    obs = T.since(mk)
    T.move(obs, rot=(-7, 0, 0))
    on_floor(obs)


@asset("phone_charger_cable", "apt_bedroom", "Phone charger: plug adapter and a coiled cable on the floor", dims=(0.36, 0.27, 0.024), tol=0.15, collider="none",
       notes="replaces the two ChargerCable primitives at the nightstand; lies on the floor by the socket or on the bedside table")
def phone_charger_cable():
    wh = M("PlasticWhite")
    T.box((0.042, 0.042, 0.024), (-0.14, 0.09, 0.012), wh, bevel=0.006, seg=3)
    T.box((0.03, 0.034, 0.012), (-0.168, 0.09, 0.012), wh, bevel=0.004)
    for sy in (-0.009, 0.009):
        T.cyl(0.002, 0.018, (-0.19, 0.09 + sy, 0.012), M("Brass"), seg=8, axis='x', bevel=0.0005)
    T.box((0.012, 0.006, 0.001), (-0.118, 0.09, 0.024), M("PlasticGrey"), bevel=0)
    pts = [(-0.115, 0.09, 0.012), (-0.08, 0.092, 0.004)]
    for k in range(14):                                         # loose coil, each turn a little smaller and shifted
        a = k * 1.25
        r = 0.075 - k * 0.0025
        pts.append((0.02 + r * math.cos(a + 2.6) + k * 0.004, 0.0 + r * 0.8 * math.sin(a + 2.6), 0.0035 + (k % 5) * 0.0012))
    pts += [(0.12, -0.09, 0.0035), (0.155, -0.115, 0.0035)]
    T.tube(pts, 0.0017, (0, 0, 0), wh, seg=5)
    T.box((0.022, 0.009, 0.006), (0.163, -0.121, 0.0035), wh, bevel=0.002, rot=(0, 0, -36))
    T.box((0.008, 0.0065, 0.0026), (0.174, -0.129, 0.0035), M("Chrome"), bevel=0.0008, rot=(0, 0, -36))
    T.no_collider()


@asset("floor_lamp", "apt_bedroom", "Floor lamp with a crooked drum shade and foot switch", dims=(0.42, 0.40, 1.56), tol=0.1, collider="compound",
       interact="light source inside the shade (z = 1.38)", notes="new; corner between bed and window")
def floor_lamp():
    blk = M("PaintBlack")
    T.lathe([(0, 0), (0.14, 0), (0.145, 0.006), (0.14, 0.014), (0.03, 0.026), (0.018, 0.04), (0, 0.04)], (0, 0, 0), blk, seg=28)
    T.cyl(0.011, 1.26, (0, 0, 0.66), blk, seg=12, bevel=0.001)
    T.cyl(0.014, 0.02, (0, 0, 0.68), M("Brass"), seg=12, bevel=0.003)                    # joint of the two pole halves
    T.cyl(0.017, 0.055, (0, 0, 1.31), M("Brass"), seg=12, bevel=0.003)
    T.lathe([(0, 1.335), (0.014, 1.335), (0.03, 1.36), (0.032, 1.39), (0.02, 1.415), (0, 1.42)], (0, 0, 0), M("LightWarm"), seg=14)
    shade = fab("LampShade", (0.80, 0.74, 0.62), rough=0.8)
    tl = (4, -3, 0)
    T.lathe([(0.19, -0.14), (0.175, 0.14), (0.171, 0.14), (0.186, -0.14), (0.19, -0.14)], (0, 0, 1.42), shade, seg=32, rot=tl)
    T.torus(0.188, 0.004, offset((0, 0, 1.42), tl, (0, 0, -0.14)), M("PlasticWhite"), seg=32, rseg=5, rot=tl)
    T.torus(0.173, 0.004, offset((0, 0, 1.42), tl, (0, 0, 0.14)), M("PlasticWhite"), seg=32, rseg=5, rot=tl)
    for a in (30, 150, 270):
        c, s = math.cos(math.radians(a)), math.sin(math.radians(a))
        T.tube([(0.015 * c, 0.015 * s, 1.325), offset((0, 0, 1.42), tl, (0.183 * c, 0.183 * s, -0.13))], 0.002, (0, 0, 0), M("Chrome"), seg=4, smooth=0)
    cable([(0.0, 0.02, 0.03), (0.03, 0.10, 0.004), (0.10, 0.16, 0.004), (0.17, 0.13, 0.004), (0.205, 0.06, 0.004)], 0.003)
    T.cyl(0.03, 0.016, (0.115, 0.158, 0.008), M("PlasticBlack"), seg=16, bevel=0.005)    # foot switch
    T.cyl(0.012, 0.006, (0.115, 0.158, 0.018), M("PlasticRed"), seg=12, bevel=0.002)
    T.collider((0, 0, 0.02), (0.29, 0.29, 0.04))
    T.collider((0, 0, 0.66), (0.05, 0.05, 1.26))
    T.collider((0, 0, 1.42), (0.38, 0.38, 0.28))


@asset("rug_cheap", "apt_bedroom", "Cheap woven rug with a worn pattern, fringe and a kicked-up corner", dims=(1.66, 1.10, 0.067), tol=0.1, collider="none",
       notes="new; in front of the bed / under the coffee table")
def rug_cheap():
    def fn(u, v):
        z = 0.002 * math.sin(u * 5 + v * 3) * math.sin(v * 4)
        c = max(0.0, (u * 0.6 - v * 0.8) - 1.05)              # corner at +X / -Y is folded up
        return z + 0.004 + c * 0.16 + (0.012 * math.exp(-((u + 0.3) ** 2) * 30) * (0.5 + 0.5 * math.sin(v * 2.5 + 1)))
    ob = T.sheet(1.60, 1.10, fn, (0, 0, 0), M("Carpet"), res=(40, 28), thickness=0.007)
    m, r = LP.use("apt_rug")
    ob.data.materials.clear()
    ob.data.materials.append(m)
    map_top(ob, r)
    rng = np.random.default_rng(3)
    for sx in (-1, 1):
        for i in range(44):
            y = -0.54 + i * 0.025 + rng.uniform(-0.004, 0.004)
            if sx > 0 and y < -0.36:
                continue
            T.box((0.035, 0.006, 0.003), (sx * 0.812, y, 0.0025), M("FabricBeige"), bevel=0, rot=(0, 0, rng.uniform(-18, 18)))
    on_floor(T.CUR.objs)
    T.no_collider()


@asset("poster_band", "apt_bedroom", "Band tour poster (NEBELHORN), taped to the wall, one corner loose", dims=(0.43, 0.035, 0.60), tol=0.1, wall=True, collider="none",
       notes="wall; z = 0 is the bottom edge, mount at about 1.25 m; replaces PropKit.Poster over the desk")
def poster_band():
    m, r = LP.use("apt_poster_band")

    def fn(u, v):
        c = max(0.0, (u + v) - 1.45)                          # top right corner has come off and curls forward
        return 0.0015 + c * 0.06 + 0.0012 * (1 + math.sin(u * 2.2 + v * 1.3))
    ob = T.sheet(0.42, 0.594, fn, (0, 0, 0.297), m, res=(14, 18), thickness=0.0006, rot=(90, 0, 0))     # built flat, stood up: height -> -Y
    a = _co(ob)
    a[:, 1] -= a[:, 1].max() + 0.0006
    _set(ob, a)
    map_xz(ob, r)
    tape = M.clear("AptRoomsTape", (0.85, 0.80, 0.60), alpha=0.55)
    for x, z, an in ((-0.20, 0.585, 40), (-0.20, 0.012, -42), (0.20, 0.012, 38)):
        T.box((0.05, 0.0008, 0.018), (x, -0.004, z), tape, bevel=0, rot=(0, an, 0))
    T.box((0.05, 0.0008, 0.018), (0.196, -0.0006, 0.588), tape, bevel=0, rot=(0, -40, 0))      # the tape that let go stays on the wall
    T.box((0.42, 0.0004, 0.594), (0, -0.0002, 0.297), M("Paper"), bevel=0)
    T.no_collider()


def map_xz(ob, rect):
    """Planar atlas UVs seen from the front (posters): XZ bounds fill the rectangle; back faces show it mirrored."""
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    lock = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
    xs = [v.co.x for v in bm.verts]; zs = [v.co.z for v in bm.verts]
    x0, x1, z0, z1 = min(xs), max(xs), min(zs), max(zs)
    for f in bm.faces:
        f[lock] = 1
        for l in f.loops:
            s, t = (l.vert.co.x - x0) / (x1 - x0), (l.vert.co.z - z0) / (z1 - z0)
            l[uv].uv = (rect[0] + (rect[2] - rect[0]) * s, rect[1] + (rect[3] - rect[1]) * t)
    bm.to_mesh(me)
    bm.free()


@asset("picture_mountain_framed", "apt_bedroom", "Framed mountain-and-lake print, hanging slightly crooked", dims=(0.53, 0.03, 0.42), tol=0.1, wall=True, collider="none",
       notes="wall; z = 0 bottom edge, mount at about 1.35 m; new (bare wall above the bed)")
def picture_mountain_framed():
    mk = T.mark()
    T.frame((0.50, 0.38), 0.028, 0.022, (0, -0.012, 0.19), M("WoodWalnut"), bevel=0.004)
    T.box((0.45, 0.004, 0.33), (0, -0.006, 0.19), M("Paper"), bevel=0.0005)
    m, r = LP.use("apt_picture_mountain")
    T.quad(0.385, 0.275, (0, -0.0085, 0.19), m, r)
    T.frame((0.385, 0.275), 0.004, 0.002, (0, -0.0085, 0.19), M("PaintWhite"), bevel=0.0005)
    T.box((0.446, 0.0015, 0.326), (0, -0.0125, 0.19), M("GlassClear"), bevel=0)
    T.box((0.46, 0.003, 0.34), (0, -0.0025, 0.19), M("Cardboard"), bevel=0.0005)
    T.move(T.since(mk), rot=(0, 2.5, 0), about=(0, 0, 0.19))
    T.cyl(0.003, 0.012, (0.0, -0.006, 0.385), M("SteelDark"), seg=6, axis='y', bevel=0.0005)
    lo = min(float(_co(o)[:, 2].min()) for o in T.CUR.objs)
    T.move(T.CUR.objs, by=(0, 0, -lo))
    T.no_collider()


@asset("calendar_wall", "apt_bedroom", "Wall calendar (bin collection calendar, December) on a nail", dims=(0.30, 0.012, 0.47), tol=0.1, wall=True, collider="none",
       interact="ExamineInteractable target (the 'Abfuhrkalender')", notes="wall; z = 0 bottom edge, mount at about 1.15 m; replaces WasteCalendar and Calendar_December/CalPicture")
def calendar_wall():
    T.box((0.30, 0.004, 0.44), (0, -0.002, 0.22), M("Paper"), bevel=0.0008, seg=1)
    T.box((0.298, 0.002, 0.215), (0, -0.005, 0.329), M("Paper"), bevel=0.0005, seg=1, rot=(-1.2, 0, 0))     # the turned-over months
    m, r = LP.use("apt_calendar")
    T.quad(0.296, 0.434, (0, -0.0066, 0.22), m, r)
    for i in range(15):
        T.torus(0.005, 0.0009, (-0.133 + i * 0.019, -0.0045, 0.44), M("SteelBrushed"), seg=8, rseg=4, rot=(0, 90, 0))
    T.tube([(-0.02, -0.005, 0.44), (0, -0.006, 0.462), (0.02, -0.005, 0.44)], 0.0009, (0, 0, 0), M("SteelBrushed"), seg=4)
    T.cyl(0.002, 0.012, (0, -0.006, 0.463), M("SteelDark"), seg=6, axis='y', bevel=0.0005)
    T.no_collider()


@asset("mirror_full_length", "apt_bedroom", "Full-length wall mirror in a thin black frame", dims=(0.42, 0.03, 1.42), tol=0.08, wall=True, collider="none",
       notes="wall; z = 0 bottom edge, mount at about 0.30 m; mirror face uses material Chrome - swap for a reflective material if wanted; new (next to the wardrobe)")
def mirror_full_length():
    T.frame((0.42, 1.42), 0.016, 0.024, (0, -0.012, 0.71), M("PaintBlack"), bevel=0.003)
    T.box((0.40, 0.004, 1.40), (0, -0.016, 0.71), M("Chrome"), bevel=0.0005)
    T.box((0.40, 0.012, 1.40), (0, -0.007, 0.71), M("Cardboard"), bevel=0.0005)
    for z in (0.10, 1.32):
        T.box((0.03, 0.004, 0.016), (-0.185, -0.021, z), M("PlasticGrey"), bevel=0.001)
        T.box((0.03, 0.004, 0.016), (0.185, -0.021, z), M("PlasticGrey"), bevel=0.001)
    m, r = LP.use("apt_photo_b")
    T.quad(0.07, 0.0525, (0.145, -0.0185, 1.30), m, r, rot=(0, -6, 0))                 # snapshot tucked into the frame
    T.no_collider()


# ================================================================================================ living / work corner

def bb():
    return M.paint("AptRoomsBlackBrown", (0.045, 0.036, 0.03), rough=0.5)


@asset("desk_simple", "apt_living", "Cheap desk: beech laminate top on black steel legs, one drawer, beer mat under a leg", dims=(1.20, 0.60, 0.745), collider="compound",
       interact="drawer slides (part drawer, 0.26 m)", notes="replaces PropKit.Table 'desk' on the east wall; put office_pc (benchmark) on top, top surface z = 0.745",
       story="wobbles; a folded beer mat keeps it level")
def desk_simple():
    lam, st = M("LaminateBeech"), M("PaintBlack")
    T.box((1.20, 0.60, 0.025), (0, 0, 0.7325), lam, bevel=0.003)
    T.box((1.204, 0.004, 0.027), (0, -0.30, 0.7325), M("PlasticDark"), bevel=0.001)                       # edge band
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.box((0.03, 0.03, 0.715), (sx * 0.565, sy * 0.265, 0.3625), st, bevel=0.003)
            T.box((0.034, 0.034, 0.008), (sx * 0.565, sy * 0.265, 0.004), M("PlasticBlack"), bevel=0.002)
        T.box((0.03, 0.50, 0.03), (sx * 0.565, 0, 0.705), st, bevel=0.003)
        T.box((0.02, 0.50, 0.02), (sx * 0.565, 0, 0.16), st, bevel=0.002)
    T.box((1.10, 0.02, 0.03), (0, 0.265, 0.705), st, bevel=0.003)
    for a in (1, -1):                                                                                     # thin cross brace at the back
        T.box((1.16, 0.004, 0.02), (0, 0.27, 0.43), st, bevel=0.001, rot=(0, a * 27, 0))
    T.box((0.38, 0.46, 0.012), (0.35, -0.03, 0.586), lam, bevel=0.002)                                    # drawer housing under the top
    for sx in (-1, 1):
        T.box((0.012, 0.46, 0.125), (0.35 + sx * 0.184, -0.03, 0.655), lam, bevel=0.002)
    drawer("drawer", 0.352, 0.118, 0.42, (0.35, -0.268, 0.657), lam, pull=0.26, handle="bar", hm=M("SteelDark"))
    T.cyl(0.03, 0.004, (-0.42, 0.20, 0.746), M("PlasticBlack"), seg=18, bevel=0.001)                       # cable grommet
    T.cyl(0.018, 0.005, (-0.42, 0.20, 0.7465), M("PlasticDark"), seg=14, bevel=0.001)
    T.box((0.09, 0.09, 0.006), (-0.565, -0.27, 0.003), M("Cardboard"), bevel=0.001, rot=(0, 0, 20))        # beer mat, folded double
    T.box((0.088, 0.045, 0.005), (-0.57, -0.285, 0.0085), M("Cardboard"), bevel=0.001, rot=(0, 0, 20))
    m, r = LP.use("apt_sticker")
    T.quad(0.06, 0.06, (0.563, -0.2815, 0.52), m, r, rot=(0, 8, 0))
    T.collider((0, 0, 0.72), (1.20, 0.60, 0.05))
    T.collider((0.35, -0.03, 0.65), (0.38, 0.48, 0.14))
    T.collider((-0.565, 0, 0.35), (0.04, 0.56, 0.70))
    T.collider((0.565, 0, 0.35), (0.04, 0.56, 0.70))
    preview_open("drawer", 0.6)


@asset("chair_office_worn", "apt_living", "Worn swivel office chair, five-star base, torn seat edge", dims=(0.64, 0.66, 0.98), tol=0.1, collider="compound", budget=14000,
       notes="replaces PropKit.Chair at the desk (the folded spare fleece from ApartmentRoutineProps goes on the seat, z = 0.50)")
def chair_office_worn():
    blk, fabm = M("PlasticBlack"), fab("ChairBlack", (0.10, 0.10, 0.115))
    for k in range(5):
        a = math.radians(72 * k + 18)
        c, s = math.cos(a), math.sin(a)
        T.box((0.27, 0.045, 0.028), (0.155 * c, 0.155 * s, 0.085), blk, bevel=0.008, rot=(0, 4, math.degrees(a)))
        T.cyl(0.008, 0.035, (0.285 * c, 0.285 * s, 0.062), M("SteelDark"), seg=8, bevel=0.001)
        T.box((0.03, 0.044, 0.02), (0.285 * c, 0.285 * s, 0.048), blk, bevel=0.005, rot=(0, 0, math.degrees(a) + 35 * (k % 3 - 1)))
        for d in (-1, 1):
            ya = a + math.radians(35 * (k % 3 - 1)) + math.pi / 2
            T.cyl(0.025, 0.018, (0.285 * c + d * 0.014 * math.cos(ya), 0.285 * s + d * 0.014 * math.sin(ya), 0.025), M("PlasticDark"), seg=14, axis='x', bevel=0.004,
                  rot=(0, 0, math.degrees(ya)))
    T.cyl(0.04, 0.05, (0, 0, 0.095), blk, seg=16, bevel=0.008)
    T.cyl(0.027, 0.16, (0, 0, 0.19), blk, seg=14, bevel=0.003)
    T.cyl(0.016, 0.16, (0, 0, 0.33), M("Chrome"), seg=12, bevel=0.001)
    T.box((0.20, 0.24, 0.04), (0, 0.0, 0.415), M("SteelDark"), bevel=0.008)
    T.tube([(0.10, -0.02, 0.41), (0.22, -0.03, 0.405), (0.25, -0.03, 0.40)], 0.006, (0, 0, 0), M("SteelDark"), seg=6)                 # height lever
    T.box((0.05, 0.022, 0.012), (0.265, -0.03, 0.398), blk, bevel=0.004)
    T.box((0.46, 0.44, 0.022), (0, -0.01, 0.445), blk, bevel=0.008)
    seat = T.soft((0.49, 0.47, 0.10), (0, -0.01, 0.50), fabm, puff=0.4, wrinkle=0.003, seed=3, res=14, pinch=0.5)
    dent(seat, (0, 0.02, 0.50), 0.16, 0.022)
    T.soft((0.10, 0.045, 0.03), (0.13, -0.225, 0.505), M("Foam"), puff=0.8, wrinkle=0.006, seed=5, res=6, pinch=0.9, rot=(60, 0, 8))  # foam showing at the torn front edge
    T.box((0.07, 0.022, 0.36), (0, 0.25, 0.55), blk, bevel=0.006, rot=(-9, 0, 0))                                                    # back upright
    T.box((0.09, 0.10, 0.03), (0, 0.20, 0.405), blk, bevel=0.008)
    rb = (-10, 0, 0)
    T.box((0.40, 0.022, 0.44), (0, 0.292, 0.745), blk, bevel=0.01, seg=2, rot=rb)
    T.soft((0.44, 0.50, 0.07), offset((0, 0.292, 0.745), rb, (0, -0.036, 0.005)), fabm, puff=0.5, wrinkle=0.003, seed=7, res=12, pinch=0.6, rot=(80, 0, 0))
    for sx in (-1, 1):
        T.tube([(sx * 0.20, 0.02, 0.44), (sx * 0.265, 0.03, 0.47), (sx * 0.27, 0.03, 0.655)], 0.014, (0, 0, 0), blk, seg=8)
        T.box((0.055, 0.25, 0.03), (sx * 0.27, 0.0, 0.67), M("PlasticDark"), bevel=0.012, seg=2)
    T.collider((0, 0, 0.06), (0.60, 0.60, 0.12))
    T.collider((0, 0, 0.42), (0.50, 0.50, 0.26))
    T.collider((0, 0.29, 0.76), (0.46, 0.12, 0.48))


@asset("desk_lamp", "apt_living", "Spring-arm desk lamp, black, slightly dusty", dims=(0.16, 0.36, 0.43), tol=0.12, collider="box",
       interact="light source at the mouth of the shade", notes="new; on the desk, left of the monitor")
def desk_lamp():
    blk = M("PaintBlack")
    T.lathe([(0, 0), (0.075, 0), (0.079, 0.005), (0.075, 0.018), (0.02, 0.024), (0, 0.024)], (0, 0.10, 0), blk, seg=24)
    j0, j1, j2 = (0, 0.10, 0.045), (0, 0.17, 0.25), (0, -0.07, 0.37)
    T.cyl(0.012, 0.03, (0, 0.10, 0.035), M("SteelDark"), seg=10, bevel=0.002)
    for sx in (-0.013, 0.013):
        T.tube([(sx, j0[1], j0[2]), (sx, j1[1], j1[2])], 0.004, (0, 0, 0), blk, seg=6, smooth=0)
        T.tube([(sx, j1[1], j1[2]), (sx, j2[1], j2[2])], 0.004, (0, 0, 0), blk, seg=6, smooth=0)
    for j in (j0, j1, j2):
        T.cyl(0.011, 0.04, j, M("SteelDark"), seg=10, axis='x', bevel=0.002)
    T.tube([(0, 0.105, 0.075), (0, 0.15, 0.20)], 0.0045, (0.0, 0.012, -0.004), M("Chrome"), seg=6, smooth=0)                          # springs
    T.tube([(0, 0.13, 0.275), (0, 0.0, 0.34)], 0.0045, (0.0, 0.004, 0.012), M("Chrome"), seg=6, smooth=0)
    hr = (148, 0, 0)
    hp = (0, -0.085, 0.36)
    T.lathe([(0.0, -0.012), (0.02, -0.012), (0.022, 0.03), (0.062, 0.115), (0.059, 0.115), (0.019, 0.032), (0.0, 0.02)], hp, blk, seg=22, rot=hr)
    T.lathe([(0, 0.035), (0.012, 0.035), (0.026, 0.06), (0.028, 0.08), (0.016, 0.098), (0, 0.10)], hp, M("LightWarm"), seg=12, rot=hr)
    T.cyl(0.006, 0.01, offset(hp, hr, (0, 0, -0.017)), M("PlasticRed"), seg=8, bevel=0.002, rot=hr)
    cable([(0, 0.17, 0.012), (0.03, 0.185, 0.003), (0.06, 0.16, 0.003)], 0.0025)


@asset("headphones_stand", "apt_living", "Over-ear headphones on a wooden stand", dims=(0.26, 0.13, 0.29), tol=0.12, collider="box", notes="new; on the desk or the bookshelf")
def headphones_stand():
    T.cyl(0.058, 0.014, (0, 0.01, 0.007), M("WoodWalnut"), seg=22, bevel=0.004)
    T.cyl(0.009, 0.245, (0, 0.03, 0.135), M("WoodWalnut"), seg=10, bevel=0.002)
    T.tube([(0, 0.03, 0.25), (0, 0.02, 0.268), (0, -0.02, 0.268), (0, -0.03, 0.262)], 0.011, (0, 0, 0), M("WoodWalnut"), seg=8)
    blk = M("PlasticBlack")
    T.torus(0.088, 0.008, (0, 0, 0.195), blk, seg=22, rseg=7, arc=180, rot=(90, 0, 0))
    T.torus(0.084, 0.011, (0, 0, 0.195), M("FabricDark"), seg=10, rseg=7, arc=70, rot=(90, -55, 0))                                # head pad
    for sx in (-1, 1):
        T.box((0.008, 0.016, 0.06), (sx * 0.089, 0, 0.175), M("SteelBrushed"), bevel=0.002)
        T.torus(0.036, 0.004, (sx * 0.089, 0, 0.135), blk, seg=12, rseg=5, arc=180, rot=(-90, 0, 0))                                  # yoke
        T.cyl(0.043, 0.026, (sx * 0.083, 0, 0.135), blk, seg=20, axis='x', bevel=0.007)
        T.cyl(0.028, 0.004, (sx * 0.097, 0, 0.135), M("PlasticRed"), seg=16, axis='x', bevel=0.001)
        T.torus(0.031, 0.013, (sx * 0.064, 0, 0.135), M("FabricDark"), seg=16, rseg=7, rot=(0, 90, 0))                               # ear pad
    cable([(-0.083, 0, 0.092), (-0.08, 0.005, 0.05), (-0.06, -0.03, 0.006), (-0.01, -0.055, 0.004), (0.05, -0.045, 0.004), (0.07, -0.01, 0.004)], 0.002)


@asset("game_controller", "apt_living", "Wired game controller", dims=(0.19, 0.20, 0.058), tol=0.2, collider="none", budget=6000,
       notes="new; on the coffee table or the TV bench")
def game_controller():
    body = M.plastic("AptRoomsPadGrey", (0.16, 0.17, 0.19), rough=0.45)
    mk = T.mark()
    T.box((0.10, 0.052, 0.03), (0, 0.0, 0.03), body, bevel=0.012, seg=3)
    for sx in (-1, 1):
        T.lathe([(0, 0), (0.014, 0.004), (0.02, 0.02), (0.021, 0.05), (0.02, 0.07), (0.014, 0.084), (0, 0.088)], (sx * 0.058, 0.02, 0.03), body, seg=14,
                rot=(98, 0, sx * 14))                                                                                               # grips point at the player
        T.box((0.03, 0.012, 0.012), (sx * 0.05, 0.03, 0.045), M("PlasticDark"), bevel=0.004)                                        # shoulder buttons
        T.cyl(0.011, 0.004, (sx * 0.028, -0.022, 0.0455), M("PlasticBlack"), seg=12, bevel=0.001)
        T.cyl(0.004, 0.008, (sx * 0.028, -0.022, 0.050), M("PlasticBlack"), seg=8, bevel=0.001)
        T.lathe([(0, 0.052), (0.009, 0.052), (0.01, 0.055), (0.006, 0.057), (0, 0.0565)], (sx * 0.028, -0.022, 0), M("RubberGrey"), seg=12)   # sticks
    T.box((0.008, 0.024, 0.004), (-0.058, 0.004, 0.0465), M("PlasticBlack"), bevel=0.001)                                           # d-pad
    T.box((0.024, 0.008, 0.004), (-0.058, 0.004, 0.0465), M("PlasticBlack"), bevel=0.001)
    for (dx, dy), mm in zip(((0, 0.011), (0.011, 0), (0, -0.011), (-0.011, 0)), ("PlasticGreen", "PlasticRed", "PlasticBlue", "PlasticYellow")):
        T.cyl(0.0048, 0.004, (0.058 + dx, 0.004 + dy, 0.0465), M(mm), seg=10, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.008, 0.004, 0.002), (sx * 0.012, 0.008, 0.0455), M("PlasticDark"), bevel=0.0008)
    T.box((0.03, 0.003, 0.004), (0, 0.027, 0.036), M("LedBlue"), bevel=0.001)
    cable([(0, 0.026, 0.03), (0.0, 0.05, 0.02), (0.02, 0.085, 0.004), (0.05, 0.11, 0.003), (0.03, 0.14, 0.003), (-0.02, 0.135, 0.003)], 0.002)
    on_floor(T.since(mk))
    T.no_collider()


@asset("wifi_router", "apt_living", "Home internet router with three antennas, status LEDs and cables", dims=(0.24, 0.22, 0.16), tol=0.15, collider="box",
       interact="LED row on the front (5 green + 1 amber boxes) may blink", notes="new; on the bookshelf or on the floor by the TV bench")
def wifi_router():
    wh = M("PlasticWhite")
    T.box((0.22, 0.14, 0.03), (0, 0, 0.021), wh, bevel=0.009, seg=3)
    for sx in (-0.08, 0.08):
        for sy in (-0.045, 0.045):
            T.cyl(0.008, 0.006, (sx, sy, 0.003), M("RubberGrey"), seg=8, bevel=0.001)
    T.box((0.20, 0.003, 0.012), (0, -0.0695, 0.021), M("PlasticGlossBlack"), bevel=0.001)
    for i in range(6):
        T.box((0.006, 0.002, 0.003), (-0.085 + i * 0.016, -0.0712, 0.021), M("LedAmber" if i == 4 else "LedGreen"), bevel=0)
    m, r = LP.use("apt_router_brand")
    T.quad(0.06, 0.015, (0.035, 0.03, 0.0362), m, r, rot=(-90, 0, 0))
    T.grille(0.18, 0.05, 9, (0, -0.02, 0.0358), M("PlasticLight"), depth=0.002, rot=(90, 0, 0), tilt=0)
    for x, an, tl in ((-0.085, -7, -8), (0.0, 2, 4), (0.085, 10, -12)):
        T.cyl(0.008, 0.02, (x, 0.074, 0.024), M("PlasticBlack"), seg=10, axis='y', bevel=0.002)
        T.cyl(0.0095, 0.012, (x, 0.082, 0.026), M("PlasticBlack"), seg=10, bevel=0.002)                    # swivel joint
        T.box((0.014, 0.008, 0.13), offset((x, 0.082, 0.026), (tl, an, 0), (0, 0, 0.068)), M("PlasticBlack"), bevel=0.0035, rot=(tl, an, 0))
    yel = M.plastic("AptRoomsLanYellow", (0.85, 0.72, 0.10))
    T.box((0.014, 0.012, 0.012), (-0.04, 0.074, 0.02), M("ClearPlastic"), bevel=0.002)
    cable([(-0.04, 0.08, 0.02), (-0.045, 0.11, 0.008), (-0.07, 0.135, 0.004), (-0.115, 0.13, 0.004)], 0.003, yel)
    cable([(0.04, 0.07, 0.018), (0.05, 0.11, 0.006), (0.09, 0.14, 0.003), (0.12, 0.12, 0.003)], 0.0025)
    T.cyl(0.004, 0.012, (0.04, 0.074, 0.018), M("PlasticBlack"), seg=8, axis='y', bevel=0.001)


@asset("tv_bench_set", "apt_living", "Flat-screen TV on a low black-brown bench with games console, set-top box and cables", dims=(1.20, 0.43, 1.04), tol=0.06,
       collider="compound", budget=20000, maxmats=16, interact="TV: part screen is the display surface (Television.screen renderer); door_l opens -100 deg",
       notes="replaces TV_Cabinet, DVDs, TV, TV_Screen, SetTopBox; screen centre at z = 0.77, facing -Y")
def tv_bench_set():
    c = bb()
    T.box((1.20, 0.40, 0.022), (0, 0, 0.409), c, bevel=0.003)
    T.box((1.16, 0.38, 0.018), (0, 0.005, 0.069), c, bevel=0.002)
    for x in (-0.591, -0.19, 0.591):
        T.box((0.018, 0.38, 0.34), (x, 0.005, 0.235), c, bevel=0.002)
    T.box((0.77, 0.36, 0.016), (0.20, 0.01, 0.245), c, bevel=0.002)
    T.box((1.16, 0.005, 0.32), (0, 0.1925, 0.24), c, bevel=0.001)
    for sx in (-0.56, 0.56):
        for sy in (-0.15, 0.16):
            T.box((0.04, 0.04, 0.06), (sx, sy, 0.03), M("PlasticBlack"), bevel=0.004)
    T.part("door_l", (-0.582, -0.191, 0.235), (0, 0, 1), angle=-100)
    T.box((0.39, 0.016, 0.318), (-0.387, -0.191, 0.237), c, bevel=0.002, part="door_l")
    T.cyl(0.011, 0.014, (-0.225, -0.205, 0.30), M("SteelBrushed"), seg=12, axis='y', bevel=0.003, part="door_l")
    folded((-0.39, 0.02, 0.079), 0.30, 0.28, [M("FabricDark"), fab("TeeGrey", (0.45, 0.45, 0.46))], seed=4)      # behind the door: old stuff
    # console, games, set-top box
    T.box((0.27, 0.20, 0.05), (0.02, -0.04, 0.283), M("PlasticGlossBlack"), bevel=0.006, seg=2)
    T.box((0.27, 0.205, 0.006), (0.02, -0.04, 0.283), M("PlasticDark"), bevel=0.001)
    T.box((0.11, 0.002, 0.003), (-0.03, -0.1405, 0.296), M("PlasticBlack"), bevel=0)
    T.box((0.012, 0.002, 0.003), (0.12, -0.1405, 0.270), M("LedBlue"), bevel=0)
    for i in range(2):
        T.box((0.012, 0.002, 0.005), (0.07 + i * 0.02, -0.1405, 0.270), M("ScreenOff"), bevel=0)
    for i in range(7):
        book((3 + i * 5) % 16, (0.26 + i * 0.016, -0.06, 0.253 + 0.086), h=0.17, th=0.014, d=0.135, rot=(0, -8 if i == 6 else 0, 0))
    T.box((0.24, 0.18, 0.04), (0.38, -0.04, 0.098), M("PaintAnthracite"), bevel=0.004)
    T.box((0.05, 0.002, 0.012), (0.33, -0.131, 0.10), M("ScreenOff"), bevel=0)
    T.box((0.004, 0.002, 0.004), (0.46, -0.131, 0.10), M("LedGreen"), bevel=0)
    magazine("apt_mag_roller", (-0.02, -0.03, 0.082), 12)
    # television
    blk = M("PlasticBlack")
    T.rbox((0.46, 0.012, 0.20), (0, 0.02, 0.426), blk, radius=0.03, bevel=0.002, rot=(90, 0, 0))
    T.box((0.10, 0.03, 0.11), (0, 0.05, 0.48), blk, bevel=0.008)
    T.box((0.93, 0.03, 0.545), (0, 0.02, 0.775), blk, bevel=0.006, seg=2)
    T.box((0.62, 0.05, 0.36), (0, 0.055, 0.76), M("PlasticDark"), bevel=0.016, seg=2)
    T.grille(0.40, 0.04, 6, (0, 0.081, 0.88), blk, depth=0.003, rot=(0, 0, 180))
    T.part("screen", (0, 0.004, 0.782), slide=(0, 0, 0))
    T.box((0.895, 0.002, 0.505), (0, 0.004, 0.782), M("ScreenOff"), bevel=0.0004, seg=1, part="screen")
    m, r = LP.use("apt_tv_brand")
    T.quad(0.05, 0.011, (0, 0.0045, 0.5175), m, r)
    T.box((0.005, 0.002, 0.003), (0.43, 0.0045, 0.5175), M("LedRed"), bevel=0)
    cable([(0.10, 0.08, 0.70), (0.13, 0.11, 0.55), (0.10, 0.205, 0.40), (0.08, 0.21, 0.20), (0.12, 0.21, 0.02)], 0.003)
    cable([(-0.05, 0.08, 0.68), (-0.02, 0.12, 0.5), (0.0, 0.205, 0.42), (0.02, 0.208, 0.30)], 0.0035)
    T.box((0.045, 0.16, 0.016), (-0.42, -0.10, 0.428), blk, bevel=0.005, rot=(0, 0, 25))                         # remote
    for i in range(4):
        T.cyl(0.004, 0.003, offset((-0.42, -0.10, 0.436), (0, 0, 25), (0.008 * (i % 2 * 2 - 1), 0.02 + (i // 2) * 0.02, 0)), M("RubberGrey"), seg=8, bevel=0.0008)
    T.cyl(0.006, 0.003, offset((-0.42, -0.10, 0.436), (0, 0, 25), (0, -0.05, 0)), M("PlasticRed"), seg=8, bevel=0.0008)
    T.collider((0, 0, 0.21), (1.20, 0.40, 0.42))
    T.collider((0, 0.03, 0.74), (0.93, 0.10, 0.62))
    preview_open("door_l")


@asset("coffee_table_stained", "apt_living", "Low coffee table, black-brown, ring-stained top, shelf with magazines", dims=(0.90, 0.50, 0.40), collider="compound",
       notes="replaces PropKit.Table 'coffee table'; top surface z = 0.401 (ashtray, cans, mug, wallet, remote go here)")
def coffee_table_stained():
    c = bb()
    T.box((0.90, 0.50, 0.03), (0, 0, 0.385), c, bevel=0.004)
    flat_print("apt_table_rings", 0.888, 0.488, (0, 0, 0.4004))
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.box((0.045, 0.045, 0.37), (sx * 0.42, sy * 0.22, 0.185), c, bevel=0.004)
    T.box((0.80, 0.40, 0.018), (0, 0, 0.12), c, bevel=0.003)
    magazine("apt_newspaper", (-0.18, 0.0, 0.135), -6, th=0.012)
    magazine("apt_mag_games", (-0.16, -0.01, 0.144), 9)
    T.box((0.19, 0.135, 0.014), (0.20, 0.02, 0.136), M("PlasticBlue"), bevel=0.002, rot=(0, 0, -14))      # game case
    T.collider((0, 0, 0.385), (0.90, 0.50, 0.04))
    T.collider((0, 0, 0.12), (0.88, 0.48, 0.24))


def pot_plant(at, s=1.0, healthy=True, potm=None, seed=1, n=None, part="main"):
    rng = np.random.default_rng(seed)
    x, y, z = at
    potm = potm or M("Terracotta")
    T.lathe([(0, 0.006), (0.075, 0.006), (0.08, 0.016), (0.105, 0.17), (0.113, 0.176), (0.113, 0.196), (0.099, 0.196), (0.096, 0.172), (0, 0.172)], at, potm, seg=22,
            scale=(s, s, s), part=part)
    T.lathe([(0, 0), (0.095, 0), (0.108, 0.006), (0.112, 0.02), (0.104, 0.02), (0.098, 0.008), (0, 0.008)], at, potm, seg=22, scale=(s, s, s), part=part)
    T.cyl(0.097 * s, 0.01, (x, y, z + 0.168 * s), M("Soil"), seg=18, bevel=0.002, part=part)
    green = M("Leaf")
    dry = M.paint("AptRoomsLeafDry", (0.46, 0.36, 0.13), two_sided=True)
    stem = M.plastic("AptRoomsStem", (0.16, 0.28, 0.10)) if healthy else M.plastic("AptRoomsStemDry", (0.36, 0.28, 0.14))
    n = n or (13 if healthy else 8)
    z0 = z + 0.17 * s
    for k in range(n):
        phi = math.radians(k * 137.5 + rng.uniform(-15, 15))
        th = math.radians(rng.uniform(8, 42) if healthy else rng.uniform(25, 70))
        Ls = s * (rng.uniform(0.16, 0.42) if healthy else rng.uniform(0.10, 0.26))
        d = (math.sin(th) * math.cos(phi), math.sin(th) * math.sin(phi), math.cos(th))
        b = (x + 0.03 * s * math.cos(phi), y + 0.03 * s * math.sin(phi), z0)
        tip = (b[0] + d[0] * Ls, b[1] + d[1] * Ls, b[2] + d[2] * Ls * (1.0 if healthy else 0.75))
        mid = (b[0] + d[0] * Ls * 0.35, b[1] + d[1] * Ls * 0.35, b[2] + Ls * 0.5)
        T.tube([b, mid, tip], 0.004 * s, (0, 0, 0), stem, seg=5, part=part)
        if healthy:
            leaf(tip, math.degrees(phi) - 90, rng.uniform(5, 35), 0.21 * s * rng.uniform(0.75, 1.1), 0.12 * s, green, droop=0.35, part=part)
        elif k % 4 != 3:
            leaf(tip, math.degrees(phi) - 90, rng.uniform(-80, -50), 0.17 * s * rng.uniform(0.7, 1.0), 0.075 * s, dry if k % 3 else green, droop=0.25, part=part)
    if not healthy:
        for k in range(4):                                                    # fallen leaves on the soil and around the pot
            a = rng.uniform(0, 6.28)
            rr = (0.05 if k == 0 else rng.uniform(0.15, 0.21)) * s
            leaf((x + rr * math.cos(a), y + rr * math.sin(a), (z0 + 0.004) if k == 0 else z + 0.004), rng.uniform(0, 360), 0, 0.13 * s, 0.065 * s, dry, droop=0.03, part=part)


@asset("pot_plant_healthy", "apt_living", "Large-leaved pot plant in a terracotta pot (the one thing that gets looked after)", dims=(1.05, 0.96, 0.95), tol=0.2, collider="compound",
       notes="new; floor by the window (leaves are thin two-sided sheets, material Leaf)")
def pot_plant_healthy():
    pot_plant((0, 0, 0), 1.25, True, seed=4, n=17)
    T.collider((0, 0, 0.15), (0.34, 0.34, 0.30))


@asset("pot_plant_neglected", "apt_living", "Neglected pot plant: drooping yellow leaves, dry stems, fallen leaves", dims=(0.50, 0.40, 0.34), tol=0.2, collider="compound",
       notes="replaces PropKit.Plant on the window sill (use scale 0.7 there) ", story="watered about once a month")
def pot_plant_neglected():
    pot_plant((0, 0, 0), 1.0, False, potm=M("PlasticWhite"), seed=7)
    T.collider((0, 0, 0.10), (0.23, 0.23, 0.20))


@asset("bookshelf_flatpack", "apt_living", "White flat-pack bookshelf with books, binders, a board game, a plant and odds and ends", dims=(0.80, 0.29, 1.93), tol=0.06,
       collider="box", budget=30000, maxmats=16, notes="replaces PropKit.Bookshelf left of the window")
def bookshelf_flatpack():
    lam = M("LaminateWhite")
    H = 1.80
    for sx in (-1, 1):
        T.box((0.018, 0.28, H), (sx * 0.391, 0, H / 2), lam, bevel=0.002)
    levels = (0.069, 0.42, 0.76, 1.10, 1.44, H - 0.009)
    for z in levels:
        T.box((0.764, 0.275, 0.018), (0, 0.0, z), lam, bevel=0.002)
    T.box((0.764, 0.018, 0.06), (0, -0.12, 0.03), lam, bevel=0.002)
    T.box((0.78, 0.004, H - 0.01), (0, 0.139, H / 2), M("LaminateBeech"), bevel=0.001)
    rng = np.random.default_rng(12)
    top = lambda i: levels[i] + 0.009

    def row(zi, x0, x1, start, lean_last=True):
        x, k = x0, start
        while True:
            th, h, d = rng.uniform(0.02, 0.042), rng.uniform(0.17, 0.25), rng.uniform(0.13, 0.19)
            if x + th > x1:
                break
            book(k % 16, (x + th / 2, -0.125 + d / 2, top(zi) + h / 2), h, th, d)
            x += th + 0.001
            k += 5
        if lean_last:
            book((k + 3) % 16, (x + 0.045, -0.04, top(zi) + 0.10), 0.20, 0.03, 0.15, rot=(0, -20, 0))
    # bottom: binders and a box of cables
    m, r = LP.use("apt_binders")
    _, pr = LP.use("apt_paper")
    for i in range(4):
        cov = LP.sub(r, i / 4 + 0.03, 0.05, i / 4 + 0.08, 0.10)
        T.mapped_box((0.075, 0.26, 0.315), (-0.33 + i * 0.079, 0.0, top(0) + 0.158), m, dict(front=LP.sub(r, i / 4 + 0.004, 0, (i + 1) / 4 - 0.004, 1), left=cov, right=cov, back=cov, top=pr, bottom=cov),
                     bevel=0.002, rot=(0, 3 if i == 3 else 0, 0), name="binder")
    T.box((0.30, 0.22, 0.16), (0.20, 0.0, top(0) + 0.08), M("Cardboard"), bevel=0.003)
    for k in range(3):
        cable([(0.10 + k * 0.07, -0.06, top(0) + 0.16), (0.14 + k * 0.06, 0.03, top(0) + 0.19), (0.2 + k * 0.03, -0.03, top(0) + 0.175), (0.24 + k * 0.03, 0.05, top(0) + 0.16)], 0.004)
    row(1, -0.375, 0.30, 0)
    row(2, -0.375, -0.02, 7, True)
    pot_plant((0.24, 0.0, top(2)), 0.62, False, potm=M("Ceramic"), seed=3, n=6)
    # lying stack and the board game
    for k in range(4):
        book((2 + k * 3) % 16, (-0.21 + k * 0.006, -0.03, top(3) + 0.016 + k * 0.032), 0.21, 0.03, 0.15, rot=(0, 90, 0))
    m, r = LP.use("apt_game_top")
    side = LP.sub(r, 0, 0.0, 1, 0.15)
    T.mapped_box((0.37, 0.25, 0.065), (0.17, -0.005, top(3) + 0.033), m, dict(front=side, back=side, left=side, right=side, top=r, bottom=side), bevel=0.002, rot=(0, 0, 3), name="game")
    T.mapped_box((0.21, 0.24, 0.035), (0.20, -0.01, top(3) + 0.084), LP.use("apt_spines")[0], dict(front=LP.sub(LP.use("apt_spines")[1], 0.94, 0.92, 0.99, 0.98)), bevel=0.002, rot=(0, 0, -8))
    row(4, -0.375, 0.02, 3, True)
    m, r = LP.use("apt_photo_a")
    T.box((0.10, 0.012, 0.125), (0.26, -0.02, top(4) + 0.062), M("PaintBlack"), bevel=0.002, rot=(-10, 0, -12))
    T.quad(0.085, 0.106, offset((0.26, -0.02, top(4) + 0.062), (-10, 0, -12), (0, -0.0065, 0)), m, r, rot=(-10, 0, -12))
    # on top: a small box and a rolled poster
    T.box((0.30, 0.22, 0.12), (-0.18, 0.0, H + 0.06), M("Cardboard"), bevel=0.003, rot=(0, 0, 5))
    T.box((0.05, 0.224, 0.002), (-0.18, 0.0, H + 0.1205), M("TapeBrown"), bevel=0, rot=(0, 0, 5))
    T.cyl(0.028, 0.55, (0.10, 0.02, H + 0.028), M("Paper"), seg=12, axis='x', bevel=0.001, rot=(0, 0, 4))
    T.torus(0.029, 0.002, (0.10, 0.02, H + 0.028), M("RubberGrey"), seg=12, rseg=4, rot=(0, 90, 4))


@asset("armchair_worn", "apt_living", "Old upholstered armchair with a sagging seat, worn arms and a blanket over the back", dims=(0.86, 0.86, 0.90), tol=0.08,
       collider="compound", budget=14000, notes="replaces Armchair (Seat/Back/Arm_L/Arm_R/Blanket); keep the FamiliarityProp 'armchair_turned' on the root")
def armchair_worn():
    f = fab("Armchair", (0.33, 0.29, 0.24))
    worn = fab("ArmchairWorn", (0.43, 0.39, 0.33))
    T.box((0.80, 0.76, 0.20), (0, 0.0, 0.22), f, bevel=0.03, seg=3)
    for sx in (-1, 1):
        T.rbox((0.18, 0.80, 0.42), (sx * 0.335, 0.0, 0.41), f, radius=0.085, bevel=0.012, n=6)
        T.soft((0.13, 0.42, 0.03), (sx * 0.335, -0.12, 0.612), worn, puff=0.6, wrinkle=0.002, seed=3 + sx, res=8, pinch=0.9)          # shiny worn patch on the arm
        for sy in (-0.32, 0.33):
            T.cyl(0.022, 0.12, (sx * 0.33, sy, 0.06), M("WoodWalnut"), seg=10, r2=0.03, bevel=0.003)
    T.box((0.52, 0.20, 0.62), (0, 0.33, 0.57), f, bevel=0.06, seg=3, rot=(-9, 0, 0))
    seat = T.soft((0.50, 0.60, 0.17), (0, -0.07, 0.385), f, puff=0.4, wrinkle=0.005, seed=5, res=14, pinch=0.5)
    dent(seat, (0.0, -0.04, 0.38), 0.17, 0.045)
    T.soft((0.49, 0.46, 0.15), (0, 0.215, 0.64), f, puff=0.55, wrinkle=0.006, seed=9, res=12, pinch=0.65, rot=(76, 0, 0))
    T.tube([(-0.245, -0.365, 0.40), (0.245, -0.365, 0.40)], 0.006, (0, 0, 0), M("FabricDark"), seg=5, smooth=0)

    def drape(u, v):                                        # blanket over the back rest, hanging down in front and behind
        y = v * 0.42
        top = 0.905 + 0.004 * math.sin(u * 7 + v * 3)
        if abs(y) < 0.10:
            return (0, 0.004 * math.sin(u * 5), top - 0.02 * (abs(y) / 0.10) ** 3)
        hang = abs(y) - 0.10
        lean = 0.16 * hang if y < 0 else 0.10 * hang
        return (0, math.copysign(0.108 + 0.012 * math.sin(u * 8 + 1) * min(1, hang * 8), y) - y - lean, top - 0.02 - hang)
    T.sheet(0.44, 0.84, drape, (0.04, 0.385, 0), fab("BlanketWool", (0.45, 0.30, 0.28)), res=(16, 26), thickness=0.008, rot=(0, 0, 0))
    T.collider((0, 0, 0.22), (0.84, 0.80, 0.44))
    T.collider((0, 0.34, 0.66), (0.60, 0.22, 0.48))
    T.collider((-0.335, 0, 0.52), (0.18, 0.80, 0.20))
    T.collider((0.335, 0, 0.52), (0.18, 0.80, 0.20))


@asset("floor_cushion", "apt_living", "Square floor cushion with a button, piping and a carrying loop", dims=(0.60, 0.67, 0.19), tol=0.15, collider="box",
       notes="new; in front of the TV")
def floor_cushion():
    f = fab("CushionMustard", (0.62, 0.45, 0.14))
    mk = T.mark()
    c = T.soft((0.58, 0.58, 0.19), (0, 0, 0.09), f, puff=0.7, wrinkle=0.003, seed=6, res=20, pinch=0.94)
    dent(c, (0.03, -0.02, 0.09), 0.10, 0.04)
    T.cyl(0.016, 0.01, (0.03, -0.02, 0.137), M("FabricDark"), seg=12, bevel=0.004)
    T.tube([(-0.285, -0.285, 0.09), (0.285, -0.285, 0.09), (0.285, 0.285, 0.09), (-0.285, 0.285, 0.09)], 0.007, (0, 0, 0), M("FabricDark"), seg=5, closed=True, smooth=0)
    T.torus(0.045, 0.006, (0.29, 0, 0.09), M("FabricDark"), seg=10, rseg=5, arc=180, rot=(0, 0, -90))
    on_floor(T.since(mk))


@asset("throw_blanket_folded", "apt_living", "Folded woollen throw with fringe", dims=(0.47, 0.34, 0.12), tol=0.15, collider="box", notes="new; on the sofa arm or the armchair seat")
def throw_blanket_folded():
    f = fab("BlanketWool", (0.45, 0.30, 0.28))
    st = M("FabricBeige")
    mk = T.mark()
    for i in range(4):
        T.soft((0.42 - i * 0.006, 0.32, 0.03), (0.0, (i % 2) * 0.004, 0.016 + i * 0.027), f, puff=0.35, wrinkle=0.003, seed=3 + i, res=10, pinch=0.4, rot=(0, 0, (i - 1.5) * 1.2))
    for i in (0, 2):                                         # the folds at the front
        T.cyl(0.027, 0.41, (0, -0.158, 0.03 + i * 0.027), f, seg=10, axis='x', bevel=0.008)
    for y in (-0.08, 0.06):
        T.box((0.424, 0.03, 0.004), (0, y, 0.113), st, bevel=0.001)
    rng = np.random.default_rng(2)
    for i in range(22):
        y = -0.15 + i * 0.0143
        T.tube([(0.205, y, 0.10), (0.225, y + rng.uniform(-0.006, 0.006), 0.095), (0.232, y + rng.uniform(-0.01, 0.01), 0.07 + rng.uniform(-0.01, 0.01))], 0.0025, (0, 0, 0), st, seg=4)
    on_floor(T.since(mk))


@asset("magazines_mail_stack", "apt_living", "Stack of mail and magazines: free paper, two magazines, reminder letters for flat 17", dims=(0.36, 0.37, 0.04), tol=0.2, collider="none",
       notes="replaces Mail + PaperSheets on the entrance cabinet and Payslip / Bill_Krankenkasse on the desk")
def magazines_mail_stack():
    magazine("apt_newspaper", (0.0, 0.0, 0.007), 4, th=0.014)
    T.box((0.214, 0.006, 0.016), (0.0, -0.141, 0.008), M("Paper"), bevel=0.003, rot=(0, 0, 4))
    magazine("apt_mag_roller", (-0.03, 0.02, 0.0172), -14)
    magazine("apt_mag_games", (0.04, -0.01, 0.0234), 11)
    envelope("apt_envelope", (0.02, -0.05, 0.0282), -7)
    envelope("apt_envelope_red", (-0.03, 0.06, 0.0314), 18)
    T.box((0.105, 0.148, 0.0008), (0.09, 0.07, 0.0336), M("Paper"), bevel=0, rot=(0, 0, -25))
    flat_print("apt_pizza_top", 0.10, 0.10, (0.09, 0.07, 0.0342), -25)
    T.no_collider()


def pizza_box(at, yaw=0, lid_open=0):
    m, r = LP.use("apt_pizza_top")
    ms, rs = LP.use("apt_pizza_side")
    plain = LP.sub(r, 0.02, 0.80, 0.09, 0.90)
    mk = T.mark()
    if not lid_open:
        T.mapped_box((0.33, 0.33, 0.042), (0, 0, 0.021), m, dict(front=plain, back=plain, left=plain, right=plain, top=r, bottom=plain), bevel=0.002, name="pizzabox")
        for a in (0, 90, 180, 270):
            q = T.quad(0.31, 0.03, (0, -0.1652, 0.021), ms, rs)
            T.move(q, rot=(0, 0, a))
    else:
        card = M("Cardboard")
        T.box((0.33, 0.33, 0.003), (0, 0, 0.0015), card, bevel=0.0005)
        for a in (0, 90, 270):
            w = T.box((0.33, 0.003, 0.04), (0, -0.1635, 0.02), card, bevel=0.0005)
            T.move(w, rot=(0, 0, a))
        T.box((0.33, 0.003, 0.04), (0, 0.1635, 0.02), card, bevel=0.0005)
        lid = [T.mapped_box((0.33, 0.33, 0.003), (0, 0.165 + 0.165, 0.04), m, dict(front=plain, back=plain, left=plain, right=plain, top=plain, bottom=r), bevel=0.0005, name="lid"),
               T.box((0.33, 0.003, 0.035), (0, 0.33 + 0.1635, 0.058), card, bevel=0.0005)]
        T.move(lid, rot=(lid_open, 0, 0), about=(0, 0.165, 0.04))
        T.soft((0.27, 0.27, 0.004), (0, 0, 0.005), M.paint("AptRoomsGrease", (0.62, 0.50, 0.30), rough=0.3), puff=0.3, wrinkle=0.0, seed=1, res=6, pinch=0.9)
        crust = M.paint("AptRoomsCrust", (0.66, 0.46, 0.22), rough=0.8)
        T.torus(0.10, 0.011, (0.02, 0.02, 0.014), crust, seg=10, rseg=6, arc=70, rot=(0, 0, 200))
        T.torus(0.10, 0.010, (-0.07, 0.12, 0.014), crust, seg=10, rseg=6, arc=55, rot=(0, 0, 20))
        T.cyl(0.02, 0.022, (0.10, -0.10, 0.014), M("PlasticWhite"), seg=10, bevel=0.003)             # garlic dip tub
        T.soft((0.10, 0.10, 0.012), (-0.09, -0.08, 0.01), M("Paper"), puff=0.9, wrinkle=0.006, seed=4, res=8, pinch=0.9)   # napkin
    obs = T.since(mk)
    T.move(obs, rot=(0, 0, yaw))
    T.move(obs, by=at)


@asset("pizza_box_stack", "apt_living", "Three delivery pizza boxes (Da Nonno Gino), the top one open with crusts", dims=(0.38, 0.47, 0.42), tol=0.15, collider="box",
       notes="replaces PropKit.PizzaBox by the bed")
def pizza_box_stack():
    pizza_box((0.0, -0.03, 0.0), 7)
    pizza_box((0.015, -0.04, 0.042), -9)
    pizza_box((-0.005, -0.03, 0.084), 3, lid_open=72)


@asset("bottles_cans_group", "apt_living", "Empties: beer bottles, energy cans, two crushed cans, a fallen bottle, caps", dims=(0.50, 0.40, 0.25), tol=0.2, collider="box",
       maxmats=14, notes="replaces the PropKit.Bottle rows on the floor, PropKit.Can on desk / coffee table (uses catalogue products)")
def bottles_cans_group():
    for x, y in ((-0.17, 0.10), (-0.09, 0.14), (-0.12, 0.03), (0.0, 0.09)):
        PL.put("beer_bottle", (x, y, 0), rot=(0, 0, x * 900), seg=12)
    w, d, h = PL.size("beer_bottle")
    PL.put("beer_bottle", (0.08, -0.10, w / 2), rot=(90, 0, 62), seg=12)
    PL.put("energy_can", (0.13, 0.12, 0), rot=(0, 0, 40), seg=12)
    PL.put("energy_can", (0.20, 0.06, 0), rot=(0, 0, 200), seg=12)
    for (x, y), yaw in (((-0.04, -0.06), 30), ((0.19, -0.07), 110)):
        mk = T.mark()
        PL.put("beer_can", (0, 0, 0), seg=12)
        obs = T.since(mk)
        squash(obs, (1.06, 0.92, 0.36))
        for o in obs:                                        # buckle the wall so it reads as stamped flat
            a = _co(o)
            a[:, 0] += 0.006 * np.sin(a[:, 2] * 220)
            a[:, 2] += 0.004 * np.sin(a[:, 0] * 90)
            _set(o, a)
        on_floor(obs)
        T.move(obs, rot=(0, 0, yaw))
        T.move(obs, by=(x, y, 0))
    for x, y in ((-0.2, -0.02), (0.02, 0.0), (0.12, -0.14)):
        T.cyl(0.0135, 0.006, (x, y, 0.003), M("Brass"), seg=12, bevel=0.0015)


@asset("ashtray_full", "apt_living", "Full ashtray with butts and a disposable lighter", dims=(0.20, 0.135, 0.04), tol=0.2, collider="none", budget=5000,
       notes="replaces PropKit.Ashtray (nightstand and coffee table)")
def ashtray_full():
    T.lathe([(0, 0), (0.058, 0), (0.064, 0.006), (0.066, 0.03), (0.058, 0.032), (0.051, 0.03), (0.048, 0.012), (0, 0.010)], (-0.03, 0, 0), M("CeramicDark"), seg=24)
    T.soft((0.085, 0.085, 0.012), (-0.03, 0, 0.015), M.paint("AptRoomsAsh", (0.42, 0.41, 0.40), rough=0.95), puff=0.8, wrinkle=0.003, seed=3, res=8, pinch=0.9)
    filt = M.paint("AptRoomsFilter", (0.78, 0.55, 0.28), rough=0.8)
    rng = np.random.default_rng(5)
    for i in range(7):
        a = rng.uniform(0, 360)
        p = (-0.03 + rng.uniform(-0.025, 0.025), rng.uniform(-0.025, 0.025), 0.022 + i * 0.0012)
        rot = (rng.uniform(-12, 12), 90 + rng.uniform(-10, 10), a)
        if i == 6:
            p, rot = (-0.03 + 0.045, 0.012, 0.034), (0, 100, 15)                 # one left on the rim
        T.cyl(0.004, 0.02, p, filt, seg=7, bevel=0.0008, rot=rot)
        T.cyl(0.0039, 0.012 + (i % 3) * 0.006, offset(p, rot, (0, 0, 0.016 + (i % 3) * 0.003)), M("Paper"), seg=7, bevel=0.0008, rot=rot)
    lr = (0, 0, 70)
    lp = (0.075, 0.0, 0.0065)
    T.box((0.062, 0.024, 0.013), lp, M.clear("AptRoomsLighter", (0.15, 0.45, 0.85), alpha=0.8), bevel=0.004, rot=lr)
    T.box((0.014, 0.022, 0.012), offset(lp, lr, (0.037, 0, 0)), M("Chrome"), bevel=0.002, rot=lr)
    T.cyl(0.004, 0.008, offset(lp, lr, (0.04, 0.0, 0.004)), M("SteelDark"), seg=8, axis='y', bevel=0.0005, rot=lr)
    T.box((0.008, 0.01, 0.004), offset(lp, lr, (0.032, -0.004, 0.007)), M("PlasticRed"), bevel=0.001, rot=lr)
    T.no_collider()


@asset("mug_coffee", "apt_living", "Yellow Rigiblick mug with cold coffee", dims=(0.112, 0.082, 0.097), tol=0.15, collider="none", budget=4000,
       notes="replaces PropKit.Mug on the desk and MyMug (FamiliarityProp mug_at_station) on the dish rack; logo faces -Y, handle +X")
def mug_coffee():
    m, r = LP.use("apt_mug_wrap")
    _, pr = LP.use("apt_mug_plain")
    pt = ((pr[0] + pr[2]) / 2, (pr[1] + pr[3]) / 2)
    T.lathe([(0, 0), (0.036, 0), (0.040, 0.004), (0.040, 0.095), (0.0365, 0.095), (0.0355, 0.012), (0, 0.010)], (0, 0, 0), m, seg=28, flat=pt,
            bands=[(0.004, 0.095, r)])
    T.cyl(0.0358, 0.003, (0, 0, 0.068), M.gloss("AptRoomsCoffee", (0.07, 0.04, 0.02), rough=0.08), seg=24, bevel=0.0005)
    T.torus(0.027, 0.0065, (0.043, 0, 0.05), M.gloss("AptRoomsMugYellow", (0.88, 0.70, 0.12), rough=0.15), seg=16, rseg=7, arc=180, rot=(90, 90, 0))
    T.no_collider()


@asset("plate_crumbs", "apt_living", "Dinner plate with crumbs, a crust and a knife", dims=(0.27, 0.27, 0.03), tol=0.2, collider="none", budget=5000,
       notes="new; coffee table or desk (the kitchen module owns clean crockery)")
def plate_crumbs():
    T.lathe([(0, 0), (0.07, 0), (0.075, 0.004), (0.10, 0.008), (0.13, 0.018), (0.129, 0.021), (0.10, 0.012), (0.07, 0.0075), (0, 0.007)], (0, 0, 0), M("Ceramic"), seg=30)
    crust = M.paint("AptRoomsCrust", (0.66, 0.46, 0.22), rough=0.8)
    rng = np.random.default_rng(8)
    for i in range(26):
        a, rr = rng.uniform(0, 6.28), rng.uniform(0, 0.085)
        s = rng.uniform(0.002, 0.005)
        T.box((s, s * 1.3, s * 0.7), (rr * math.cos(a), rr * math.sin(a), 0.0085 + (0.004 if rr > 0.07 else 0)), crust, bevel=0, rot=(rng.uniform(0, 90), 0, rng.uniform(0, 90)))
    T.torus(0.05, 0.009, (0.01, 0.0, 0.016), crust, seg=10, rseg=6, arc=95, rot=(0, 0, 30))
    T.soft((0.05, 0.035, 0.003), (-0.03, -0.03, 0.009), M.gloss("AptRoomsKetchup", (0.50, 0.05, 0.03), rough=0.2), puff=0.9, wrinkle=0.0, seed=2, res=6, pinch=0.95)
    kr = (0, -4, 35)
    T.box((0.11, 0.018, 0.0015), (0.035, -0.045, 0.021), M("SteelBrushed"), bevel=0.0006, rot=kr)
    T.box((0.09, 0.016, 0.008), offset((0.035, -0.045, 0.021), kr, (-0.10, 0, 0)), M("PlasticBlack"), bevel=0.003, rot=kr)
    T.no_collider()


@asset("power_strip_tangle", "apt_living", "Five-way power strip with plugs, a charger brick and a tangle of cables", dims=(0.62, 0.42, 0.075), tol=0.2, collider="none",
       budget=12000, interact="the rocker switch glows red", notes="replaces PropKit.PowerStrip under the desk")
def power_strip_tangle():
    wh = M("PlasticWhite")
    T.box((0.37, 0.058, 0.036), (0, 0, 0.018), wh, bevel=0.007, seg=2)
    T.box((0.022, 0.03, 0.008), (-0.16, 0, 0.038), M.clear("AptRoomsSwitchRed", (0.9, 0.1, 0.08), alpha=0.9, emission=(1.0, 0.1, 0.06)), bevel=0.002, rot=(0, 8, 0))
    for i in range(5):
        x = -0.115 + i * 0.062
        T.cyl(0.0195, 0.004, (x, 0, 0.0352), M("PlasticLight"), seg=6, bevel=0.0008, rot=(0, 0, 30))
        for dx, dy in ((-0.0095, 0), (0.0095, 0), (0, 0.004)):
            T.cyl(0.0022, 0.003, (x + dx, dy, 0.0368), M("PlasticBlack"), seg=6, bevel=0)
    blk = M("PlasticBlack")

    def plug(i, mat, pts, r=0.003):
        x = -0.115 + i * 0.062
        T.cyl(0.0175, 0.022, (x, 0, 0.048), mat, seg=6, bevel=0.004, rot=(0, 0, 30))
        T.cyl(0.006, 0.012, (x, 0, 0.064), mat, seg=8, bevel=0.002)
        cable([(x, 0, 0.068)] + pts, r, mat)
    plug(0, blk, [(-0.115, 0.03, 0.074), (-0.13, 0.08, 0.02), (-0.20, 0.14, 0.004), (-0.27, 0.10, 0.004), (-0.25, 0.02, 0.004), (-0.29, -0.06, 0.004)], 0.0032)
    plug(1, wh, [(-0.05, -0.03, 0.074), (-0.03, -0.08, 0.02), (0.04, -0.13, 0.004), (0.14, -0.11, 0.004), (0.19, -0.16, 0.004), (0.27, -0.14, 0.004)], 0.0026)
    plug(3, blk, [(0.075, 0.03, 0.074), (0.09, 0.09, 0.02), (0.02, 0.15, 0.004), (-0.08, 0.17, 0.004), (-0.12, 0.21, 0.004), (-0.05, 0.24, 0.004)], 0.003)
    T.box((0.05, 0.045, 0.03), (0.133, 0, 0.052), blk, bevel=0.006, seg=2)                                    # charger brick
    T.box((0.003, 0.002, 0.003), (0.15, -0.023, 0.058), M("LedGreen"), bevel=0)
    cable([(0.133, 0.022, 0.05), (0.14, 0.07, 0.01), (0.20, 0.10, 0.003), (0.27, 0.07, 0.003), (0.25, 0.0, 0.003), (0.29, -0.05, 0.003)], 0.002)
    cable([(-0.185, 0, 0.018), (-0.23, 0.0, 0.006), (-0.27, -0.03, 0.005), (-0.31, -0.02, 0.005)], 0.0042, wh)   # its own lead
    T.no_collider()


@asset("moving_box", "apt_living", "Cardboard moving box, never unpacked, labelled by hand, flaps open", dims=(0.66, 0.62, 0.47), tol=0.2, collider="box",
       notes="replaces BottleCrate / fills the corner by the wardrobe", story="moved in 14 months ago")
def moving_box():
    cb = M("Cardboard")
    W, D, H = 0.50, 0.36, 0.34
    T.box((W, D, 0.005), (0, 0, 0.0025), cb, bevel=0.001)
    for sy in (-1, 1):
        T.box((W, 0.005, H), (0, sy * (D / 2 - 0.0025), H / 2), cb, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.005, D - 0.01, H), (sx * (W / 2 - 0.0025), 0, H / 2), cb, bevel=0.001)
        T.rbox((0.09, 0.002, 0.03), (sx * (W / 2 + 0.0005), 0, H * 0.72), M("PaintBlack"), radius=0.014, bevel=0, rot=(0, 0, 90))       # hand holes
    flaps = [((W, 0.005, D / 2), (0, -D / 2, H), (118, 0, 0)), ((W, 0.005, D / 2), (0, D / 2, H), (-38, 0, 0)),
             ((0.005, D - 0.012, W * 0.36), (-W / 2, 0, H), (0, -150, 0)), ((0.005, D - 0.012, W * 0.36), (W / 2, 0, H), (0, 55, 0))]
    for size, hinge, rot in flaps:
        T.box(size, offset(hinge, rot, (0, 0, size[2] / 2)), cb, bevel=0.001, rot=rot)
    T.box((0.05, 0.001, H * 0.5), (0, -D / 2 - 0.0005, H * 0.25), M("TapeBrown"), bevel=0)
    T.box((0.05, 0.25, 0.001), (0, 0, -0.0002 + 0.0005), M("TapeBrown"), bevel=0)
    m, r = LP.use("apt_tape_a")
    T.box((0.24, 0.001, 0.055), (-0.06, -D / 2 - 0.0005, 0.24), M("Paper"), bevel=0, rot=(0, -3, 0))
    T.quad(0.235, 0.05, (-0.06, -D / 2 - 0.0012, 0.24), m, r, rot=(0, -3, 0))
    m, r = LP.use("apt_tape_b")
    T.quad(0.20, 0.044, (W / 2 + 0.0006, 0.0, 0.14), m, r, rot=(0, 2, 90))
    # contents
    for k in range(4):
        book((1 + k * 3) % 16, (-0.10 + k * 0.004, 0.02, 0.20 + k * 0.034), 0.22, 0.032, 0.16, rot=(0, 90, k * 5 - 6))
    T.soft((0.20, 0.26, 0.12), (0.12, 0.0, 0.28), fab("TeeGrey", (0.45, 0.45, 0.46)), puff=0.85, wrinkle=0.007, seed=3, res=10, pinch=0.85)
    cable([(0.02, -0.10, 0.33), (0.10, -0.05, 0.36), (0.16, -0.12, 0.345), (0.08, -0.14, 0.35), (0.0, -0.06, 0.35), (0.05, 0.02, 0.345)], 0.004)
    T.box((0.48, 0.34, 0.17), (0, 0, 0.09), fab("BoxFill", (0.20, 0.20, 0.21)), bevel=0.01)                   # the bulk underneath


@asset("guitar_on_stand", "apt_living", "Acoustic guitar on a folding stand (strings a bit rusty)", dims=(0.40, 0.46, 1.08), tol=0.1, collider="box", budget=14000,
       maxmats=14, notes="new; corner between the bookshelf and the east wall", story="the hobby that stopped when the night shifts began")
def guitar_on_stand():
    half = [(0, 0.0), (0.10, 0.005), (0.165, 0.04), (0.19, 0.11), (0.185, 0.18), (0.145, 0.255), (0.125, 0.30), (0.135, 0.36), (0.14, 0.42), (0.11, 0.475), (0.05, 0.50), (0, 0.50)]
    out = half + [(-x, z) for x, z in reversed(half[1:-1])]
    out = [(p.x, p.z) for p in T._catmull([(x, 0, z) for x, z in out], 4, closed=True)]
    mk = T.mark()
    side, topw = M("WoodWalnut"), M("WoodPine")
    T.extrude(out, 0.10, (0, 0, 0), side, bevel=0.006)
    T.extrude([(x * 0.975, 0.006 + z * 0.975) for x, z in out], 0.004, (0, -0.051, 0), topw, bevel=0.001)
    T.cyl(0.046, 0.003, (0, -0.0535, 0.33), M("PaintBlack"), seg=24, axis='y', bevel=0)
    T.torus(0.052, 0.0025, (0, -0.0535, 0.33), M("PaintBlack"), seg=24, rseg=4, rot=(90, 0, 0))
    T.box((0.16, 0.01, 0.03), (0, -0.057, 0.15), side, bevel=0.003)
    T.box((0.08, 0.004, 0.004), (0, -0.063, 0.158), M("PlasticWhite"), bevel=0.001)
    T.extrude([(0.05, 0.25), (0.11, 0.24), (0.13, 0.30), (0.09, 0.36), (0.055, 0.38)], 0.002, (0, -0.054, 0), M("PlasticBlack"), bevel=0.0005)    # pick guard
    T.box((0.052, 0.024, 0.37), (0, -0.045, 0.665), side, bevel=0.008)
    T.box((0.05, 0.006, 0.47), (0, -0.06, 0.615), M("PaintBlack"), bevel=0.001)
    z = 0.85
    for i in range(13):
        T.box((0.05, 0.002, 0.002), (0, -0.0638, z), M("Chrome"), bevel=0)
        z -= 0.036 * 0.944 ** i
    T.box((0.05, 0.007, 0.005), (0, -0.061, 0.852), M("PlasticWhite"), bevel=0.001)
    T.extrude([(-0.03, 0.85), (0.03, 0.85), (0.04, 0.90), (0.038, 1.0), (0.02, 1.02), (-0.02, 1.02), (-0.038, 1.0), (-0.04, 0.90)], 0.016, (0, -0.045, 0), side, bevel=0.003, rot=(0, 0, 0))
    for i in range(6):
        sx = -1 if i < 3 else 1
        zz = 0.905 + (i % 3) * 0.04
        T.cyl(0.003, 0.014, (sx * 0.022, -0.058, zz), M("Chrome"), seg=8, axis='y', bevel=0.0005)
        T.cyl(0.003, 0.02, (sx * 0.048, -0.045, zz), M("Chrome"), seg=6, axis='x', bevel=0.0005)
        T.box((0.008, 0.014, 0.012), (sx * 0.06, -0.045, zz), M("PlasticLight"), bevel=0.003)
        xs = -0.02 + i * 0.008
        xo = (-0.03 + i * 0.012)
        T.tube([(xo, -0.0635, 0.158), (xs, -0.0655, 0.852), (sx * 0.022, -0.064, 0.905 + ((i if i < 3 else 5 - i) % 3) * 0.04)], 0.0005 + (5 - i) * 0.00012, (0, 0, 0),
               M("SteelBrushed"), seg=4, smooth=0)
    m, r = LP.use("apt_sticker")
    T.quad(0.06, 0.06, (-0.10, -0.0535, 0.09), m, r, rot=(0, 20, 0))
    T.move(T.since(mk), rot=(-11, 0, 0))
    T.move(T.since(mk), by=(0, 0.0, 0.115))
    # stand
    st = M("PaintBlack")
    apex = (0, 0.17, 0.70)
    for sx in (-1, 1):
        T.tube([apex, (sx * 0.17, -0.10, 0.012)], 0.009, (0, 0, 0), st, seg=7, smooth=0)
        T.cyl(0.012, 0.024, (sx * 0.17, -0.10, 0.012), M("Rubber"), seg=8, bevel=0.003)
        T.tube([(sx * 0.115, 0.01, 0.235), (sx * 0.10, -0.07, 0.11), (sx * 0.10, -0.13, 0.095), (sx * 0.10, -0.145, 0.125)], 0.007, (0, 0, 0), M("Rubber"), seg=6, smooth=3)
    T.tube([apex, (0, 0.30, 0.012)], 0.009, (0, 0, 0), st, seg=7, smooth=0)
    T.cyl(0.012, 0.024, (0, 0.30, 0.012), M("Rubber"), seg=8, bevel=0.003)
    T.tube([apex, (0, 0.165, 0.80)], 0.009, (0, 0, 0), st, seg=7, smooth=0)
    T.tube([(-0.035, 0.10, 0.83), (-0.035, 0.155, 0.80), (0.035, 0.155, 0.80), (0.035, 0.10, 0.83)], 0.007, (0, 0, 0), M("Rubber"), seg=6, smooth=3)   # neck yoke
    T.tube([(-0.115, 0.01, 0.235), (0.115, 0.01, 0.235)], 0.006, (0, 0, 0), st, seg=6, smooth=0)


@asset("space_heater", "apt_living", "Oil-filled electric radiator on castors with its cable", dims=(0.50, 0.27, 0.63), tol=0.1, collider="box", budget=12000,
       notes="new; near the bed (the flat's own radiator is under the window)", story="the building heating is unreliable")
def space_heater():
    body = M("PaintCream")
    n = 7
    for i in range(n):
        x = -0.205 + i * 0.052
        T.rbox((0.15, 0.034, 0.50), (x, 0, 0.34), body, radius=0.04, bevel=0.008, rot=(0, 0, 90))
        T.box((0.036, 0.03, 0.36), (x, 0, 0.34), body, bevel=0.012, seg=2)                     # pressed centre channel
    for z in (0.14, 0.54):
        T.cyl(0.022, 0.33, (-0.05, 0, z), body, seg=12, axis='x', bevel=0.003)
    T.box((0.075, 0.16, 0.50), (0.19, 0, 0.34), M("PlasticLight"), bevel=0.012, seg=2)
    m, r = LP.use("apt_heater_panel")
    T.quad(0.062, 0.103, (0.19, -0.0803, 0.43), m, r)
    T.cyl(0.016, 0.014, (0.19, -0.086, 0.44), M("PlasticDark"), seg=14, axis='y', bevel=0.003)
    T.box((0.004, 0.004, 0.016), (0.19, -0.094, 0.447), M("PlasticWhite"), bevel=0.001)
    T.cyl(0.013, 0.012, (0.19, -0.085, 0.405), M("PlasticDark"), seg=14, axis='y', bevel=0.003)
    T.box((0.008, 0.002, 0.005), (0.19, -0.081, 0.385), M("LedAmber"), bevel=0)
    T.box((0.10, 0.03, 0.02), (0.19, 0, 0.60), M("PlasticDark"), bevel=0.008)                 # carry handle
    for x in (-0.17, 0.15):
        T.box((0.035, 0.25, 0.018), (x, 0, 0.068), M("PlasticDark"), bevel=0.005)
        for sy in (-1, 1):
            T.cyl(0.024, 0.02, (x, sy * 0.105, 0.024), M("PlasticBlack"), seg=14, axis='x', bevel=0.005)
            T.box((0.03, 0.02, 0.03), (x, sy * 0.105, 0.05), M("PlasticDark"), bevel=0.004)
    T.box((0.02, 0.012, 0.05), (0.232, 0.05, 0.25), M("PlasticDark"), bevel=0.003)             # cable hook
    T.box((0.02, 0.012, 0.05), (0.232, 0.05, 0.13), M("PlasticDark"), bevel=0.003)
    for k in range(3):
        T.tube([(0.238 + k * 0.004, 0.05, 0.265), (0.238 + k * 0.004, 0.066, 0.19), (0.238 + k * 0.004, 0.05, 0.115), (0.238 + k * 0.004, 0.034, 0.19)], 0.0035, (0, 0, 0),
               M("Rubber"), seg=5, closed=True)
    cable([(0.245, 0.05, 0.115), (0.245, 0.07, 0.06), (0.235, 0.105, 0.012)], 0.0035)
    T.cyl(0.016, 0.03, (0.228, 0.115, 0.016), M("PlasticBlack"), seg=8, axis='y', bevel=0.004)


@asset("wall_shelf_trophies", "apt_living", "Wall shelf with a football trophy, medal, photos and game cases", dims=(0.70, 0.19, 0.342), tol=0.12, wall=True, collider="box",
       maxmats=14, notes="wall; z = 0 is the bottom of the brackets, mount at about 1.45 m; replaces PhotoFrame (FamiliarityProp photo_at_station - the standing frame is part 'photo')",
       interact="part photo can be hidden (photo_at_station)")
def wall_shelf_trophies():
    T.box((0.70, 0.18, 0.022), (0, -0.09, 0.161), M("WoodPine"), bevel=0.003)
    for x in (-0.25, 0.25):
        T.box((0.022, 0.006, 0.15), (x, -0.003, 0.075), M("PaintWhite"), bevel=0.001)
        T.box((0.022, 0.15, 0.006), (x, -0.075, 0.147), M("PaintWhite"), bevel=0.001)
        T.box((0.006, 0.17, 0.016), (x, -0.07, 0.085), M("PaintWhite"), bevel=0.001, rot=(-45, 0, 0))
    zt = 0.172
    # trophy
    T.box((0.07, 0.07, 0.035), (-0.22, -0.09, zt + 0.0175), M("WoodWalnut"), bevel=0.004)
    m, r = LP.use("apt_trophy_plate")
    T.quad(0.055, 0.018, (-0.22, -0.1255, zt + 0.017), m, r)
    T.lathe([(0, 0.035), (0.022, 0.035), (0.018, 0.045), (0.006, 0.055), (0.006, 0.085), (0.02, 0.10), (0.036, 0.13), (0.04, 0.165), (0.037, 0.165), (0.032, 0.132), (0.016, 0.105), (0, 0.10)],
            (-0.22, -0.09, zt), M("Brass"), seg=20)
    for sx in (-1, 1):
        T.torus(0.02, 0.003, (-0.22 + sx * 0.04, -0.09, zt + 0.14), M("Brass"), seg=10, rseg=5, arc=200, rot=(90, 0, 80 if sx > 0 else 260))
    # standing photo (own part so it can vanish), lying frame, game cases, candle, medal
    T.part("photo", (0.02, -0.08, zt), slide=(0, 0, 0))
    pr_ = (-12, 0, 8)
    pc = (0.02, -0.08, zt + 0.085)
    T.box((0.13, 0.012, 0.165), pc, M("WoodWalnut"), bevel=0.003, rot=pr_, part="photo")
    m, r = LP.use("apt_photo_a")
    T.quad(0.108, 0.135, offset(pc, pr_, (0, -0.0065, 0)), m, r, rot=pr_, part="photo")
    T.box((0.03, 0.004, 0.13), offset(pc, pr_, (0, 0.035, -0.02)), M("Cardboard"), bevel=0.001, rot=(18, 0, 8), part="photo")
    T.box((0.15, 0.11, 0.012), (-0.09, -0.11, zt + 0.006), M("PaintBlack"), bevel=0.002, rot=(0, 0, -20))
    T.box((0.03, 0.09, 0.003), (-0.09, -0.11, zt + 0.0135), M("Cardboard"), bevel=0.0005, rot=(0, 0, -20))
    for i in range(6):
        book((i * 7 + 2) % 16, (0.17 + i * 0.0155, -0.085, zt + 0.085), h=0.17, th=0.014, d=0.135, rot=(0, 10 if i == 5 else 0, 0))
    T.box((0.02, 0.10, 0.12), (0.275, -0.09, zt + 0.06), M("SteelDark"), bevel=0.002)             # bookend
    T.cyl(0.022, 0.05, (0.315, -0.07, zt + 0.025), M("PaintCream"), seg=14, bevel=0.004)          # candle stub
    T.cyl(0.001, 0.01, (0.315, -0.07, zt + 0.055), M("PaintBlack"), seg=5, bevel=0)
    rib = M.fabric("AptRoomsRibbonRed", (0.70, 0.10, 0.10))
    T.box((0.025, 0.05, 0.002), (-0.31, -0.155, zt + 0.001), rib, bevel=0)
    T.box((0.025, 0.002, 0.09), (-0.31, -0.181, zt - 0.045), rib, bevel=0)
    T.cyl(0.024, 0.004, (-0.31, -0.182, zt - 0.105), M("Brass"), seg=18, axis='y', bevel=0.001)


@asset("waste_paper_basket", "apt_living", "Waste-paper basket with crumpled paper, one ball missed", dims=(0.40, 0.30, 0.36), tol=0.15, collider="compound",
       notes="new; beside the desk")
def waste_paper_basket():
    T.lathe([(0, 0), (0.10, 0), (0.106, 0.006), (0.136, 0.30), (0.141, 0.30), (0.141, 0.306), (0.131, 0.306), (0.101, 0.012), (0, 0.012)], (0, 0, 0), M("PaintAnthracite"), seg=26)
    T.torus(0.138, 0.005, (0, 0, 0.304), M("PaintAnthracite"), seg=26, rseg=6)
    rng = np.random.default_rng(4)
    pos = [(0.0, 0.0, 0.12), (-0.04, 0.03, 0.20), (0.05, -0.03, 0.22), (-0.03, -0.05, 0.27), (0.04, 0.05, 0.29), (0.0, 0.0, 0.325), (0.215, -0.07, 0.05)]
    for i, p in enumerate(pos):
        s = rng.uniform(0.075, 0.095)
        b = T.soft((s, s * 0.95, s * 0.85), p, M("Paper"), puff=0.95, wrinkle=0.012, seed=10 + i, res=7, pinch=0.97, rot=(rng.uniform(0, 90), rng.uniform(0, 90), 0))
    on_floor(b)
    w, d, h = PL.size("energy_can")
    PL.put("energy_can", (-0.06, -0.01, 0.30), rot=(70, 20, 40), seg=10)
    T.collider((0, 0, 0.155), (0.28, 0.28, 0.31))


# ================================================================================================ entrance / hallway

def wall_bottom():
    """Wall assets: shift everything so the lowest point is z = 0 (the stated mounting reference)."""
    lo = min(float(_co(o)[:, 2].min()) for o in T.CUR.objs)
    T.move(T.CUR.objs, by=(0, 0, -lo))
    for pv in T.CUR.pivots.values():
        pv["pivot"] = (pv["pivot"][0], pv["pivot"][1], pv["pivot"][2] - lo)
    return -lo


def key(at, seed=1, mat=None, cap=None, rot=(0, 0, 0), L=0.034, part="main"):
    """Door key hanging from its bow (bow centre = `at`, blade down, flat in XZ). Each seed has its own bitting."""
    rng = np.random.default_rng(seed)
    mat = mat or M("SteelBrushed")
    pts = [(0.0105 * math.cos(math.radians(a)), 0.0105 * math.sin(math.radians(a))) for a in range(-65, 246, 31)]
    pts += [(-0.0036, -0.012), (-0.0036, -0.010 - L), (-0.001, -0.014 - L)]
    n = 6
    for k in range(n):
        z = -0.012 - L + (k + 0.5) * (L - 0.006) / n
        cut = rng.uniform(0.0004, 0.0026)
        pts += [(0.0036 - cut, z - 0.0012), (0.0036 - cut, z + 0.0012)]
    pts += [(0.0036, -0.016), (0.0036, -0.012)]
    mk = T.mark()
    T.extrude(pts, 0.0022, (0, 0, 0), mat, bevel=0, part=part, name="key")
    T.box((0.0012, 0.0026, L - 0.008), (-0.0008, 0, -0.013 - L / 2), mat, bevel=0, part=part)        # milled groove ridge
    if cap:                                       # small rounded plastic head (rbox degenerates at this scale)
        T.extrude(T.rounded_rect(0.026, 0.022, 0.007), 0.006, (0, 0, 0.001), cap, bevel=0.001, part=part)
    T.cyl(0.0032, 0.0062 if cap else 0.0024, (0, 0, 0.0055), M("PlasticBlack"), seg=8, axis='y', bevel=0, part=part)   # the hole
    obs = T.since(mk)
    T.move(obs, rot=rot)
    T.move(obs, by=at)
    return obs


@asset("apartment_keys", "apt_entrance", "Key ring: flat key, building key, scooter key and a green Rigiblick fob", dims=(0.09, 0.125, 0.012), tol=0.25, collider="box",
       budget=3000, interact="THE pickup item (BelongingPickup Belongings.Keys); add a generous trigger collider in Unity",
       notes="replaces PropModels.Keyring; lies flat (in the coin bowl of console_shelf_mail, bowl centre x=-0.17 y=-0.01 z=0.925) or hangs on key_hook_board")
def apartment_keys():
    ring = (0, 0.012, 0.0035)
    T.torus(0.0125, 0.0011, ring, M("Chrome"), seg=22, rseg=6, rot=(6, 4, 0))
    specs = [(-28, 1, M("Brass"), None, 0.036), (4, 2, M("SteelBrushed"), None, 0.032), (38, 3, M("SteelBrushed"), M("PlasticBlack"), 0.028)]
    for i, (yaw, seed, m, cap, L) in enumerate(specs):
        k = key((0, -0.019, 0.0018 + i * 0.0024), seed, m, cap, rot=(-90, 0, 0), L=L)
        T.move(k, rot=(0, (i - 1) * 3, yaw), about=(ring[0], ring[1], 0.002))
    T.torus(0.006, 0.0009, (0.004, 0.028, 0.004), M("Chrome"), seg=12, rseg=5, rot=(50, 0, 30))
    fr = (0, 0, -18)
    fp = (0.016, 0.052, 0.0035)
    T.extrude(T.rounded_rect(0.03, 0.046, 0.007, n=3), 0.006, fp, M("PlasticGreen"), bevel=0.0007, rot=(-90, 0, fr[2]))
    m, r = LP.use("apt_fob")
    T.quad(0.024, 0.034, (fp[0] + 0.001, fp[1] + 0.002, fp[2] + 0.0032), m, r, rot=(-90, 0, fr[2]))
    on_floor(T.CUR.objs)


@asset("key_hook_board", "apt_entrance", "Wooden key board with four brass hooks, a ledge with letters and a spare key", dims=(0.30, 0.052, 0.27), tol=0.15, wall=True,
       collider="box", notes="wall; z = 0 bottom edge, mount at 1.40 m beside the front door; free hooks at x = -0.105 / -0.035 / 0.035 (hook tip y = -0.03, z = 0.03): "
                             "apartment_keys can hang there (rotate 90 deg about X) as an alternative to the bowl", story="the spare key with the red tag is for the cellar")
def key_hook_board():
    T.box((0.30, 0.016, 0.115), (0, -0.008, 0.0575), M("WoodOak"), bevel=0.004)
    T.box((0.30, 0.05, 0.012), (0, -0.025, 0.119), M("WoodOak"), bevel=0.003)
    T.box((0.30, 0.006, 0.02), (0, -0.047, 0.133), M("WoodOak"), bevel=0.002)
    for i in range(4):
        x = -0.105 + i * 0.07
        T.cyl(0.007, 0.003, (x, -0.0175, 0.05), M("Brass"), seg=10, axis='y', bevel=0.001)
        T.tube([(x, -0.016, 0.05), (x, -0.026, 0.04), (x, -0.032, 0.028), (x, -0.036, 0.034), (x, -0.036, 0.044)], 0.0018, (0, 0, 0), M("Brass"), seg=6)
    for sx in (-0.13, 0.13):
        T.cyl(0.004, 0.002, (sx, -0.0165, 0.10), M("SteelDark"), seg=8, axis='y', bevel=0.0005)
    T.torus(0.008, 0.0008, (0.105, -0.034, 0.022), M("Chrome"), seg=12, rseg=4, rot=(90, 0, 80))
    key((0.105, -0.034, 0.004), 7, M("SteelBrushed"), None, rot=(0, 0, 12))
    T.rbox((0.018, 0.003, 0.034), (0.112, -0.036, 0.0), M("PlasticRed"), radius=0.004, bevel=0.001, rot=(0, 14, -20))
    for i, (lid, x, an) in enumerate((("apt_envelope", -0.03, -7), ("apt_envelope_red", 0.035, -13))):
        m, r = LP.use(lid)
        c = (x, -0.022 - i * 0.008, 0.125 + 0.052)
        T.box((0.20, 0.002, 0.10), c, M("Paper"), bevel=0.0005, seg=1, rot=(an, 0, 2 - i * 5))
        T.quad(0.196, 0.097, offset(c, (an, 0, 2 - i * 5), (0, -0.0012, 0)), m, r, rot=(an, 0, 2 - i * 5))
    lo = wall_bottom()


@asset("coat_rack_jackets", "apt_entrance", "Wall coat rack: quilted winter jacket with hood, rain jacket, scarf and beanie", dims=(1.05, 0.17, 0.82), tol=0.12, wall=True,
       collider="box", budget=16000, maxmats=14, notes="wall; z = 0 is the hem of the longest jacket, the rail sits at z = 0.86: mount at 0.85 m so the rail is at 1.71 m; "
                                                      "replaces CoatHookRail, Hook x4 and both PropKit.Jacket")
def coat_rack_jackets():
    zr = 0.86
    T.box((0.74, 0.02, 0.09), (0, -0.01, zr), M("WoodWalnut"), bevel=0.004)
    hooks = (-0.27, -0.09, 0.09, 0.27)
    for x in hooks:
        T.cyl(0.012, 0.004, (x, -0.022, zr), M("Chrome"), seg=12, axis='y', bevel=0.001)
        T.tube([(x, -0.02, zr), (x, -0.045, zr - 0.012), (x, -0.062, zr - 0.006), (x, -0.066, zr + 0.016)], 0.004, (0, 0, 0), M("Chrome"), seg=7)
        T.cyl(0.007, 0.007, (x, -0.066, zr + 0.02), M("Chrome"), seg=10, bevel=0.002)
    navy = fab("JacketNavy", (0.10, 0.13, 0.20))
    g = garment((hooks[0], -0.095, zr - 0.03), navy, w=0.46, h=0.74, t=0.11, sleeve=0.62, hood=True, zipm=M("Chrome"), hem=fab("RibDark", (0.20, 0.20, 0.22)), seed=31, swing=5, hood_off=0.045)
    for i in range(6):                                                                    # quilting seams
        T.box((0.43, 0.108, 0.005), (hooks[0], -0.095, zr - 0.13 - i * 0.105), fab("JacketNavyDark", (0.07, 0.09, 0.15)), bevel=0.002)
    rain = fab("RainRust", (0.50, 0.20, 0.10), rough=0.55)
    garment((hooks[1] + 0.02, -0.085, zr - 0.03), rain, w=0.40, h=0.64, t=0.06, sleeve=0.56, so=0.02, hood=True, zipm=M("PlasticBlack"), seed=37, swing=3, lean=0, hood_off=0.02)
    for sx in (-1, 1):
        T.tube([(hooks[1] + 0.02 + sx * 0.035, -0.118, zr - 0.06), (hooks[1] + 0.02 + sx * 0.045, -0.122, zr - 0.20)], 0.0025, (0, 0, 0), M("FabricWhite"), seg=4, smooth=0)
    # scarf looped over hook 3
    sc = fab("ScarfGrey", (0.50, 0.50, 0.48))
    x = hooks[2] + 0.03
    T.torus(0.05, 0.03, (x, -0.075, zr - 0.035), sc, seg=12, rseg=7, arc=200, rot=(90, 0, -10))
    for sx, ln in ((-1, 0.52), (1, 0.38)):
        a = T.soft((0.13, ln, 0.035), (x + sx * 0.055, -0.08, zr - 0.05 - ln / 2), sc, puff=0.6, wrinkle=0.004, seed=5 + sx, res=7, pinch=0.6, rot=(90, 0, 0))
        for k in range(7):
            T.tube([(x + sx * 0.055 - 0.05 + k * 0.0165, -0.08, zr - 0.05 - ln + 0.005), (x + sx * 0.055 - 0.05 + k * 0.0165 + 0.003, -0.082, zr - 0.05 - ln - 0.035)], 0.0025,
                   (0, 0, 0), sc, seg=4, smooth=0)
    for z in (0.15, 0.20):
        T.box((0.134, 0.037, 0.012), (x - 0.055, -0.08, zr - 0.05 - 0.52 + z), fab("ScarfStripe", (0.55, 0.14, 0.12)), bevel=0.003)
    # beanie on the last hook
    be = fab("BeanieGreen", (0.13, 0.26, 0.20))
    T.lathe([(0, -0.20), (0.03, -0.196), (0.07, -0.17), (0.09, -0.12), (0.095, -0.06), (0.09, 0.0), (0.0, 0.0)], (hooks[3], -0.075, zr + 0.01), be, seg=16, scale=(1, 0.5, 1), rot=(0, 8, 0))
    T.torus(0.094, 0.014, (hooks[3] + 0.026, -0.075, zr - 0.17), fab("RibDark", (0.20, 0.20, 0.22)), seg=16, rseg=6, rot=(0, 8, 0))
    squash(T.CUR.objs[-1], (1, 0.5, 1), (0, -0.075, 0))
    wall_bottom()


@asset("shoe_rack_shoes", "apt_entrance", "Two-tier metal shoe rack with trainers, work boots and slippers", dims=(0.66, 0.32, 0.50), tol=0.12, collider="box", budget=30000,
       maxmats=16, notes="replaces the first PropKit.Shoes at the entrance; stands against the west wall under the coat rack")
def shoe_rack_shoes():
    blk = M("PaintBlack")
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.tube([(sx * 0.31, sy * 0.13, 0.006), (sx * 0.31, sy * 0.13, 0.40)], 0.008, (0, 0, 0), blk, seg=7, smooth=0)
            T.cyl(0.011, 0.012, (sx * 0.31, sy * 0.13, 0.006), M("PlasticBlack"), seg=8, bevel=0.002)
            T.cyl(0.010, 0.01, (sx * 0.31, sy * 0.13, 0.402), M("PlasticBlack"), seg=8, bevel=0.003)
        for z in (0.11, 0.33):
            T.tube([(sx * 0.31, -0.13, z), (sx * 0.31, 0.13, z + 0.03)], 0.006, (0, 0, 0), blk, seg=6, smooth=0)
    for z in (0.11, 0.33):
        for k in range(4):
            y = -0.115 + k * 0.077
            T.tube([(-0.31, y, z + 0.008 + (y + 0.13) * 0.115), (0.31, y, z + 0.008 + (y + 0.13) * 0.115)], 0.0045, (0, 0, 0), M("Chrome"), seg=6, smooth=0)

    def put(x, z, kind, up, yaw=0, acc=None):
        s = shoe((0, 0, 0), yaw=yaw, kind=kind, upper=up, accent=acc)
        T.move(s, rot=(6.5, 0, 0))
        on_floor(s)
        T.move(s, by=(x, 0.0, z + 0.012))
    lea = M.paint("AptRoomsBootLeather", (0.035, 0.032, 0.03), rough=0.42, nstr=0.15)
    put(-0.20, 0.11, "boot", lea, 3)
    put(-0.08, 0.11, "boot", lea, -4)
    red = fab("CanvasRed", (0.55, 0.13, 0.10))
    put(0.10, 0.33, "sneaker", red, 5)
    put(0.22, 0.33, "sneaker", red, -3)
    sl = fab("SlipperGrey", (0.36, 0.36, 0.38))
    put(-0.22, 0.33, "slipper", sl, 8)
    put(-0.10, 0.33, "slipper", sl, -14)
    T.soft((0.16, 0.20, 0.05), (0.17, 0.0, 0.16), fab("TeeGrey", (0.45, 0.45, 0.46)), puff=0.8, wrinkle=0.005, seed=4, res=8, pinch=0.9, rot=(6, 0, 20))   # shoe-cleaning rag
    T.cyl(0.035, 0.02, (0.24, -0.06, 0.150), M("PaintBlack"), seg=16, bevel=0.003, rot=(6, 0, 0))                                                     # tin of polish
    T.cyl(0.03, 0.002, (0.24, -0.061, 0.161), M("Brass"), seg=16, bevel=0, rot=(6, 0, 0))


@asset("doormat_text", "apt_entrance", "Coir doormat with rubber edge, printed GRÜEZI", dims=(0.60, 0.40, 0.016), tol=0.1, collider="none",
       notes="replaces DoorMat (inside the front door, text reads when coming in: rotate so that -Y faces the door)")
def doormat_text():
    T.box((0.60, 0.40, 0.008), (0, 0, 0.004), M("Rubber"), bevel=0.003)
    T.box((0.565, 0.365, 0.01), (0, 0, 0.0105), M("Carpet"), bevel=0.003)
    flat_print("apt_doormat", 0.555, 0.355, (0, 0, 0.0158))
    for sx in (-1, 1):
        for i in range(9):
            T.box((0.012, 0.03, 0.002), (sx * 0.291, -0.16 + i * 0.04, 0.0085), M("Rubber"), bevel=0.0005, seg=1)
    T.no_collider()


@asset("umbrella_stand", "apt_entrance", "Metal umbrella stand with two umbrellas", dims=(0.30, 0.30, 0.98), tol=0.15, collider="compound",
       notes="replaces the Umbrella cylinder by the front door")
def umbrella_stand():
    T.lathe([(0, 0), (0.10, 0), (0.105, 0.006), (0.105, 0.44), (0.11, 0.445), (0.11, 0.455), (0.098, 0.455), (0.098, 0.014), (0, 0.012)], (0, 0, 0), M("PaintAnthracite"), seg=26)
    T.torus(0.106, 0.004, (0, 0, 0.15), M("Chrome"), seg=26, rseg=5)
    T.torus(0.106, 0.004, (0, 0, 0.32), M("Chrome"), seg=26, rseg=5)

    def umbrella(base, rot, fabm, handle, crook=True):
        mk = T.mark()
        T.cyl(0.004, 0.06, (0, 0, 0.03), M("Chrome"), seg=8, bevel=0.001)
        T.lathe([(0, 0.055), (0.012, 0.06), (0.026, 0.18), (0.036, 0.42), (0.034, 0.56), (0.022, 0.68), (0.01, 0.70), (0, 0.70)], (0, 0, 0), fabm, seg=8)
        T.torus(0.035, 0.004, (0, 0, 0.48), fabm, seg=8, rseg=5)
        T.cyl(0.004, 0.006, (0.036, 0, 0.48), M("Chrome"), seg=8, axis='x', bevel=0.001)
        T.cyl(0.006, 0.10, (0, 0, 0.74), M("SteelDark"), seg=8, bevel=0.001)
        if crook:
            T.tube([(0, 0, 0.78), (0, 0, 0.86), (0.012, 0, 0.895), (0.045, 0, 0.90), (0.072, 0, 0.875), (0.075, 0, 0.84)], 0.011, (0, 0, 0), handle, seg=8)
        else:
            T.cyl(0.014, 0.11, (0, 0, 0.83), handle, seg=10, bevel=0.005)
            T.torus(0.02, 0.002, (0, 0.0, 0.905), M("FabricDark"), seg=10, rseg=4, rot=(90, 0, 0))
        obs = T.since(mk)
        T.move(obs, rot=rot)
        T.move(obs, by=base)
    umbrella((0.03, 0.02, 0.016), (-7, 6, 20), M("FabricDark"), M("WoodWalnut"))
    umbrella((-0.04, -0.02, 0.016), (6, -8, 200), fab("UmbrellaGreen", (0.10, 0.28, 0.20)), M("PlasticBlack"), crook=False)
    T.collider((0, 0, 0.23), (0.22, 0.22, 0.46))
    T.collider((0, 0, 0.70), (0.24, 0.24, 0.50))


@asset("hallway_mirror", "apt_entrance", "Round hallway mirror in a brass frame with a reminder note stuck to it", dims=(0.52, 0.03, 0.56), tol=0.1, wall=True, collider="none",
       notes="wall; z = 0 bottom edge, mount at 1.25 m above console_shelf_mail; mirror face is material Chrome", story="the note: Schlüssel! Herd aus? 2x abschliessen")
def hallway_mirror():
    T.cyl(0.25, 0.008, (0, -0.004, 0.26), M("Cardboard"), seg=40, axis='y', bevel=0.001)
    T.cyl(0.245, 0.004, (0, -0.010, 0.26), M("Chrome"), seg=40, axis='y', bevel=0.0005)
    T.torus(0.25, 0.01, (0, -0.011, 0.26), M("Brass"), seg=40, rseg=8, rot=(90, 0, 0))
    T.tube([(-0.12, -0.006, 0.48), (0, -0.006, 0.55), (0.12, -0.006, 0.48)], 0.0025, (0, 0, 0), M("FabricDark"), seg=5, smooth=0)
    T.cyl(0.006, 0.014, (0, -0.007, 0.552), M("Brass"), seg=10, axis='y', bevel=0.002)
    m, r = LP.use("apt_postit")
    T.quad(0.075, 0.075, (0.10, -0.0125, 0.13), m, r, rot=(0, 7, 0))
    m, r = LP.use("apt_photo_b")
    T.quad(0.07, 0.052, (-0.15, -0.0125, 0.20), m, r, rot=(0, -9, 0))
    T.no_collider()


@asset("console_shelf_mail", "apt_entrance", "Slim hallway shoe cabinet / console with a coin bowl, mail and a pen", dims=(0.60, 0.326, 0.955), tol=0.08, collider="box",
       maxmats=14, interact="two tilt-out flaps (parts flap1, flap2: 38 deg about X at the bottom edge); the keys lie in the bowl",
       notes="replaces ShoeCabinet, KeyBowl, Mail, PaperSheets; bowl centre x = -0.17, y = -0.01, rim z = 0.945, inside floor z = 0.915 -> put apartment_keys at (-0.17, -0.01, 0.917)")
def console_shelf_mail():
    wd = M("WoodWalnut")
    for sx in (-1, 1):
        T.box((0.018, 0.27, 0.88), (sx * 0.291, 0.01, 0.44), wd, bevel=0.002)
    T.box((0.60, 0.29, 0.022), (0, 0.0, 0.889), wd, bevel=0.004)
    T.box((0.564, 0.26, 0.018), (0, 0.015, 0.029), wd, bevel=0.002)
    T.box((0.564, 0.26, 0.018), (0, 0.015, 0.455), wd, bevel=0.002)
    T.box((0.564, 0.005, 0.85), (0, 0.1425, 0.45), M("LaminateBeech"), bevel=0.001)
    for i, z in enumerate((0.04, 0.466)):
        n = f"flap{i + 1}"
        T.part(n, (0, -0.126, z), (1, 0, 0), angle=38)
        T.box((0.56, 0.018, 0.405), (0, -0.126, z + 0.2025), wd, bevel=0.003, part=n)
        T.box((0.16, 0.012, 0.012), (0, -0.14, z + 0.36), M("SteelBrushed"), bevel=0.004, part=n)
        for sx in (-1, 1):
            T.cyl(0.004, 0.022, (sx * 0.07, -0.133, z + 0.36), M("SteelBrushed"), seg=8, axis='y', bevel=0.001, part=n)
            T.extrude([(0, 0), (0.20, 0.0), (0.0, 0.36)], 0.006, (sx * 0.272, -0.117, z + 0.01), M("PlasticBlack"), bevel=0.001, rot=(0, 0, 90), part=n)   # side cheeks of the tray
        T.box((0.54, 0.20, 0.006), (0, -0.017, z + 0.013), M("PlasticBlack"), bevel=0.001, part=n)
    zt = 0.90
    glaze = M.gloss("AptRoomsBowlBlue", (0.20, 0.33, 0.50), rough=0.15)
    T.lathe([(0, 0), (0.04, 0), (0.045, 0.004), (0.085, 0.04), (0.09, 0.045), (0.086, 0.047), (0.044, 0.016), (0, 0.014)], (-0.17, -0.01, zt), glaze, seg=26)
    rng = np.random.default_rng(6)
    for k in range(9):
        a, rr = rng.uniform(0, 6.28), rng.uniform(0.0, 0.032)
        T.cyl(rng.choice([0.0095, 0.0105, 0.0115, 0.0135]), 0.0018, (-0.17 + rr * math.cos(a) + 0.02, -0.01 + rr * math.sin(a) + 0.01, zt + 0.017 + k * 0.0012),
              M("Brass") if k % 3 == 0 else M("Chrome"), seg=10, bevel=0.0003, bseg=1, rot=(rng.uniform(-12, 12), rng.uniform(-12, 12), 0))
    magazine("apt_newspaper", (0.12, 0.0, zt + 0.006), -8, th=0.012)
    envelope("apt_envelope", (0.10, -0.03, zt + 0.0135), 6)
    envelope("apt_envelope_red", (0.15, 0.04, zt + 0.0167), -15)
    envelope("apt_envelope", (0.02, 0.07, zt + 0.0137), 31)
    pr_ = (0, 90, 25)
    T.cyl(0.0045, 0.13, (-0.02, -0.09, zt + 0.0045), M("PlasticBlue"), seg=8, bevel=0.001, rot=pr_)
    T.cyl(0.0045, 0.012, offset((-0.02, -0.09, zt + 0.0045), pr_, (0, 0, 0.07)), M("Chrome"), seg=8, r2=0.001, bevel=0, rot=pr_)
    preview_open("flap1", 1.0)


@asset("intercom_handset", "apt_entrance", "Yellowed door intercom with handset, coiled cord and door-opener button", dims=(0.10, 0.065, 0.36), tol=0.15, wall=True, collider="box",
       interact="ExamineInteractable target; part handset lifts off (slide 0.06 out, 0.03 up)", budget=8000,
       notes="wall; z = 0 is the lowest loop of the cord, the body spans z = 0.14..0.36: mount at 1.21 m (body centre about 1.46 m); replaces Intercom + Intercom_Handset")
def intercom_handset():
    yel = M.plastic("AptRoomsYellowed", (0.82, 0.79, 0.68), rough=0.45)
    T.rbox((0.095, 0.022, 0.22), (0, -0.011, 0.11), yel, radius=0.012, bevel=0.003)
    T.box((0.036, 0.018, 0.15), (0.024, -0.03, 0.115), yel, bevel=0.006, seg=2)                              # raised key panel
    T.grille(0.028, 0.03, 5, (0.024, -0.0395, 0.165), M("PlasticDark"), depth=0.002)
    T.cyl(0.011, 0.006, (0.024, -0.041, 0.115), M("PlasticGrey"), seg=14, axis='y', bevel=0.002)             # door opener
    T.box((0.004, 0.002, 0.009), (0.024, -0.0445, 0.115), M("PlasticBlack"), bevel=0)
    T.cyl(0.007, 0.005, (0.024, -0.0405, 0.086), M("PlasticRed"), seg=12, axis='y', bevel=0.0015)
    m, r = LP.use("apt_intercom_name")
    T.quad(0.03, 0.011, (0.024, -0.0393, 0.058), m, r)
    for z in (0.045, 0.19):                                                                                  # cradle
        T.box((0.04, 0.022, 0.012), (-0.022, -0.03, z), yel, bevel=0.004)
    T.part("handset", (-0.022, -0.05, 0.11), slide=(0, -0.06, 0.03))
    T.box((0.036, 0.022, 0.21), (-0.022, -0.052, 0.117), yel, bevel=0.01, seg=3, part="handset")
    for z in (0.20, 0.035):
        T.cyl(0.023, 0.03, (-0.022, -0.048, z), yel, seg=16, axis='y', bevel=0.007, part="handset")
        for k in range(3):
            T.box((0.016 - abs(k - 1) * 0.005, 0.002, 0.002), (-0.022, -0.032, z - 0.006 + k * 0.006), M("PlasticDark"), bevel=0, part="handset")
    # coiled cord from the handset down in a loop and back up to the body
    pts = []
    n, turns = 110, 22
    for i in range(n + 1):
        t = i / n
        a = math.pi * t
        cx, cz = -0.022 + 0.023 * (1 - math.cos(a)), 0.012 - 0.11 * math.sin(a) - 0.02 * t
        cy = -0.048 + 0.026 * t
        ph = 2 * math.pi * turns * t
        pts.append((cx + 0.0055 * math.cos(ph), cy + 0.0055 * math.sin(ph), cz))
    T.tube(pts, 0.0014, (0, 0, 0), M("PlasticLight"), seg=4, smooth=0)
    wall_bottom()


@asset("fuse_box", "apt_entrance", "Old fuse box: grey steel cabinet with six screw fuses, main switch and a hand-written circuit list", dims=(0.30, 0.105, 0.47), tol=0.1,
       wall=True, collider="box", maxmats=14, interact="door swings open (part door, -110 deg, hinge left); ExamineInteractable target",
       notes="wall; z = 0 bottom edge of the cabinet, mount at 1.60 m (old FuseBox centre 1.8 m); replaces FuseBox")
def fuse_box():
    st = M("PaintGrey")
    W, H, D = 0.30, 0.40, 0.085
    T.box((W, 0.004, H), (0, -0.002, H / 2), st, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.004, D, H), (sx * (W / 2 - 0.002), -D / 2, H / 2), st, bevel=0.001)
    for z in (0.002, H - 0.002):
        T.box((W - 0.008, D, 0.004), (0, -D / 2, z), st, bevel=0.001)
    T.box((W - 0.03, 0.006, H - 0.04), (0, -0.012, H / 2), M("PaintCream"), bevel=0.001)                     # mounting board
    T.cyl(0.011, 0.07, (0.07, -0.04, H + 0.033), M("PlasticGrey"), seg=12, bevel=0.002)                      # conduit going up
    T.cyl(0.014, 0.012, (0.07, -0.04, H + 0.005), M("PlasticGrey"), seg=12, bevel=0.002)
    cols = ("PlasticRed", "PlasticRed", "PlasticGrey", "PlasticGrey", "PlasticGreen", "PlasticRed")
    for i in range(6):
        x, z = -0.085 + (i % 3) * 0.075, 0.26 - (i // 3) * 0.12
        T.cyl(0.027, 0.014, (x, -0.022, z), M("Ceramic"), seg=18, axis='y', bevel=0.003)
        T.cyl(0.021, 0.03, (x, -0.042, z), M("Ceramic"), seg=18, axis='y', bevel=0.005)
        T.cyl(0.011, 0.003, (x, -0.0575, z), M("GlassDark"), seg=12, axis='y', bevel=0.0005)
        T.cyl(0.004, 0.002, (x, -0.0585, z), M(cols[i]), seg=8, axis='y', bevel=0)
        T.box((0.03, 0.001, 0.01), (x, -0.0155, z - 0.04), M("Paper"), bevel=0)
    T.box((0.05, 0.03, 0.07), (-0.085, -0.03, 0.345), M("PlasticBlack"), bevel=0.004)                        # main switch
    T.box((0.016, 0.02, 0.03), (-0.085, -0.052, 0.355), M("PlasticRed"), bevel=0.004, rot=(-20, 0, 0))
    T.box((0.10, 0.03, 0.05), (0.05, -0.03, 0.345), M("PlasticDark"), bevel=0.003)                           # old meter relay
    T.box((0.06, 0.002, 0.02), (0.05, -0.046, 0.35), M("GlassDark"), bevel=0)
    for k in range(3):
        cable([(-0.085 + k * 0.075, -0.02, 0.215), (-0.085 + k * 0.075, -0.024, 0.19), (-0.085 + k * 0.075, -0.02, 0.17)], 0.003, M("PlasticDark"))
    T.part("door", (-W / 2, -D - 0.006, 0), (0, 0, 1), angle=-110)
    T.box((W + 0.006, 0.012, H + 0.006), (0.0, -D - 0.006, H / 2), st, bevel=0.003, part="door")
    T.cyl(0.012, 0.008, (W / 2 - 0.03, -D - 0.015, H / 2), M("Chrome"), seg=14, axis='y', bevel=0.002, part="door")
    T.box((0.004, 0.003, 0.012), (W / 2 - 0.03, -D - 0.0195, H / 2), M("SteelDark"), bevel=0, part="door")
    for z in (0.06, H - 0.06):
        T.cyl(0.006, 0.04, (-W / 2 - 0.002, -D - 0.006, z), M("SteelDark"), seg=8, bevel=0.001, part="door")
    T.grille(0.12, 0.03, 5, (0, -D - 0.0125, 0.05), M("PaintGrey"), depth=0.003, part="door")
    m, r = LP.use("apt_fuse_warn")
    T.quad(0.055, 0.055, (-0.08, -D - 0.0125, 0.31), m, r, rot=(0, 3, 0), part="door")
    m, r = LP.use("apt_fuse_sheet")
    T.quad(0.17, 0.238, (0.01, -D + 0.0005, 0.21), m, r, rot=(0, 0, 180), part="door")
    preview_open("door", 0.95)


@asset("ceiling_lamp_glass", "apt_entrance", "Ceiling pendant: cord, brass gallery and a frosted glass shade with a bulb", dims=(0.35, 0.35, 0.41), tol=0.1, hang=True,
       collider="none", interact="light source at z = -0.33 (Light_Main)", notes="hang; replaces Bulb_Main + PropKit.CeilingCord in the main room")
def ceiling_lamp_glass():
    T.lathe([(0, 0), (0.05, 0), (0.05, -0.008), (0.03, -0.03), (0.008, -0.04), (0, -0.04)], (0, 0, 0), M("PlasticWhite"), seg=20)
    T.tube([(0, 0, -0.035), (0.004, 0, -0.10), (-0.003, 0.002, -0.17), (0, 0, -0.225)], 0.003, (0, 0, 0), M("PlasticWhite"), seg=6)
    T.cyl(0.02, 0.05, (0, 0, -0.245), M("Brass"), seg=14, bevel=0.004)
    T.torus(0.033, 0.005, (0, 0, -0.262), M("Brass"), seg=18, rseg=6)
    for a in (0, 120, 240):
        T.cyl(0.003, 0.012, (0.038 * math.cos(math.radians(a)), 0.038 * math.sin(math.radians(a)), -0.262), M("Brass"), seg=6, axis='x', bevel=0.0005, rot=(0, 0, a))
    glass = M.clear("AptRoomsShadeGlass", (0.95, 0.90, 0.78), alpha=0.6, rough=0.5)
    T.lathe([(0.031, -0.25), (0.06, -0.268), (0.13, -0.335), (0.172, -0.405), (0.168, -0.407), (0.126, -0.34), (0.058, -0.274), (0.031, -0.256), (0.031, -0.25)], (0, 0, 0), glass, seg=30)
    T.torus(0.17, 0.003, (0, 0, -0.406), glass, seg=30, rseg=5)
    T.lathe([(0, -0.27), (0.013, -0.27), (0.016, -0.295), (0.03, -0.325), (0.031, -0.35), (0.02, -0.372), (0, -0.378)], (0, 0, 0), M("LightWarm"), seg=14)
    T.no_collider()


@asset("ceiling_bulb_bare", "apt_entrance", "Bare bulb on a short cord, paint-spattered lamp holder", dims=(0.10, 0.10, 0.235), tol=0.12, hang=True, collider="none",
       interact="light source at z = -0.19 (Light_Hall)", notes="hang; replaces Bulb_Hall + Socket_Hall")
def ceiling_bulb_bare():
    T.lathe([(0, 0), (0.048, 0), (0.048, -0.006), (0.028, -0.028), (0.007, -0.036), (0, -0.036)], (0, 0, 0), M("PlasticWhite"), seg=18)
    T.tube([(0, 0, -0.03), (0.005, 0.002, -0.06), (-0.002, 0, -0.09), (0, 0, -0.115)], 0.0028, (0, 0, 0), M("PlasticDark"), seg=6)
    T.lathe([(0, -0.11), (0.012, -0.112), (0.019, -0.125), (0.019, -0.155), (0.0, -0.155)], (0, 0, 0), M("PlasticWhite"), seg=14)
    for a, z in ((20, -0.13), (150, -0.145), (260, -0.12)):                                # paint splashes from the last time the ceiling was done
        T.cyl(0.004, 0.0015, (0.0192 * math.cos(math.radians(a)), 0.0192 * math.sin(math.radians(a)), z), M("PaintCream"), seg=7, axis='x', bevel=0, rot=(0, 0, a))
    T.cyl(0.013, 0.014, (0, 0, -0.16), M("Brass"), seg=12, bevel=0.002)
    T.lathe([(0, -0.165), (0.013, -0.166), (0.016, -0.178), (0.029, -0.198), (0.03, -0.212), (0.022, -0.228), (0, -0.235)], (0, 0, 0), M("LightWarm"), seg=16)
    T.no_collider()


@asset("scooter_helmet_hook", "apt_entrance", "Open-face scooter helmet with visor on a wall holder, gloves below", dims=(0.28, 0.33, 0.44), tol=0.15, wall=True, collider="box",
       budget=9000, maxmats=14, notes="wall; z = 0 is the tip of the gloves, holder plate centre z = 0.27: mount at 1.15 m; new (the player rides a scooter to work)")
def scooter_helmet_hook():
    T.box((0.07, 0.008, 0.12), (0, -0.004, 0.27), M("SteelDark"), bevel=0.002)
    for z in (0.225, 0.315):
        T.cyl(0.005, 0.003, (0, -0.009, z), M("Chrome"), seg=8, axis='y', bevel=0.001)
    T.tube([(0, -0.008, 0.25), (0, -0.09, 0.25), (0, -0.16, 0.30)], 0.009, (0, 0, 0), M("SteelDark"), seg=8)
    C = (0.0, -0.165, 0.30)
    R = (0.128, 0.15, 0.125)
    shell = M.gloss("AptRoomsHelmet", (0.78, 0.74, 0.62), rough=0.18)

    def dome(scale, th_side, th_front, phi_lim=180.0):
        def fn(u, v):
            phi = math.radians(u * phi_lim)
            tmax = th_side - (th_side - th_front) * _sm(1 - abs(u * phi_lim) / 62)
            th = math.radians((v + 1) / 2 * tmax + 0.5)
            return (C[0] + R[0] * scale * math.sin(th) * math.sin(phi), C[1] - R[1] * scale * math.sin(th) * math.cos(phi), C[2] + R[2] * scale * math.cos(th))
        return fn
    psheet(dome(1.0, 128, 74), shell, res=(36, 14), thickness=0.012)
    psheet(dome(0.93, 126, 80), M("FabricDark"), res=(28, 10), thickness=0.004)                        # liner
    T.lathe([(0, -0.07), (0.10, -0.07), (0.112, -0.03), (0.112, 0.02), (0.09, 0.08), (0, 0.105)], C, M("FabricDark"), seg=16, scale=(1, 1.15, 1))   # dark inside
    T.torus(0.139, 0.012, C, M("PaintRed"), seg=20, rseg=5, arc=196, rot=(90, 0, 90))                  # stripe front to back
    squash(T.CUR.objs[-1], (1, 1.12, 0.93), C)
    T.move(T.CUR.objs[-1], rot=(-8, 0, 0), about=C)

    def visor(u, v):
        phi = math.radians(u * 66)
        th = math.radians(70 + (v + 1) / 2 * 44)
        k = 1.045
        return (C[0] + R[0] * k * math.sin(th) * math.sin(phi), C[1] - R[1] * k * math.sin(th) * math.cos(phi) - 0.004, C[2] + R[2] * k * math.cos(th))
    psheet(visor, M("ClearSmoke"), res=(16, 6), thickness=0.002)
    for sx in (-1, 1):
        T.cyl(0.012, 0.008, (C[0] + sx * 0.128, C[1] - 0.045, C[2] + 0.035), M("Chrome"), seg=12, axis='x', bevel=0.002)
        T.tube([(C[0] + sx * 0.105, C[1] + 0.0, C[2] - 0.07), (C[0] + sx * 0.085, C[1] - 0.02, C[2] - 0.13), (C[0] + sx * 0.02, C[1] - 0.03, C[2] - 0.155)], 0.005,
               (0, 0, 0), M("FabricDark"), seg=5)
    T.box((0.03, 0.012, 0.02), (C[0], C[1] - 0.03, C[2] - 0.157), M("PlasticBlack"), bevel=0.004)      # buckle
    # gloves pushed over a peg below the holder
    T.cyl(0.005, 0.05, (0, -0.025, 0.215), M("SteelDark"), seg=8, axis='y', bevel=0.001)
    gl = M.paint("AptRoomsGlove", (0.05, 0.05, 0.055), rough=0.6, nstr=0.2)
    for sx in (-1, 1):
        T.soft((0.095, 0.15, 0.035), (sx * 0.035, -0.03 - (sx + 1) * 0.012, 0.14), gl, puff=0.7, wrinkle=0.002, seed=3 + sx, res=8, pinch=0.8, rot=(90, 0, sx * 6))
        for k in range(4):
            T.tube([(sx * 0.035 - 0.033 + k * 0.022, -0.03 - (sx + 1) * 0.012, 0.085), (sx * 0.035 - 0.036 + k * 0.024, -0.03 - (sx + 1) * 0.012, 0.03 + (0.01 if k in (0, 3) else 0))],
                   0.0095, (0, 0, 0), gl, seg=6, smooth=0)
        T.box((0.10, 0.04, 0.03), (sx * 0.035, -0.03 - (sx + 1) * 0.012, 0.205), fab("RibDark", (0.20, 0.20, 0.22)), bevel=0.008, rot=(0, 0, sx * 6))
    wall_bottom()


@asset("work_uniform_hanger", "apt_entrance", "Rigiblick work polo on a hanger, name badge and lanyard, ready for the shift", dims=(0.80, 0.12, 0.86), tol=0.15, wall=True,
       collider="none", budget=8000, interact="ExamineInteractable target ('work vest')",
       notes="wall; z = 0 hem of the polo, hook at z = 0.84: mount at 0.95 m; replaces WorkVest on the coat hooks (and can stand in for SpareFleece)",
       story="the name tag's letters have worn off")
def work_uniform_hanger():
    zt = 0.78
    green = fab("RigiPolo", (0.07, 0.29, 0.18))
    dk = fab("RigiPoloDark", (0.04, 0.17, 0.11))
    T.cyl(0.014, 0.006, (0, -0.003, zt + 0.07), M("Chrome"), seg=12, axis='y', bevel=0.002)
    T.tube([(0, -0.006, zt + 0.07), (0, -0.05, zt + 0.066), (0, -0.06, zt + 0.08)], 0.004, (0, 0, 0), M("Chrome"), seg=6)
    hanger((0, -0.055, zt - 0.012), 0.42, M("WoodPine"))
    yc = -0.06
    garment((0, yc, zt), green, w=0.48, h=0.68, t=0.07, sleeve=0.25, so=0.03, collar=dk, seed=41, swing=18, res=14)
    for sx in (-1, 1):
        c = T.box((0.135, 0.062, 0.03), (sx * 0.27, yc, zt - 0.275), dk, bevel=0.01, seg=2)                 # sleeve cuffs
        T.move(c, rot=(0, -sx * 18, 0), about=(sx * 0.24, 0, zt - 0.02))
        T.box((0.07, 0.006, 0.09), (sx * 0.045, yc - 0.036, zt - 0.045), dk, bevel=0.002, rot=(0, sx * 28, 0))   # collar points
    T.box((0.035, 0.004, 0.17), (0, yc - 0.0355, zt - 0.115), dk, bevel=0.001)                              # button placket
    for k in range(3):
        T.cyl(0.005, 0.003, (0, yc - 0.038, zt - 0.05 - k * 0.055), M("PlasticWhite"), seg=8, axis='y', bevel=0.001)
    m, r = LP.use("apt_rigi_patch")
    T.quad(0.10, 0.0375, (0.115, yc - 0.0362, zt - 0.17), m, r, rot=(2, 0, 0))
    m, r = LP.use("apt_name_tag")
    T.box((0.066, 0.004, 0.024), (-0.115, yc - 0.037, zt - 0.17), M("PlasticWhite"), bevel=0.001, rot=(0, 4, 0))
    T.quad(0.064, 0.022, (-0.115, yc - 0.0392, zt - 0.17), m, r, rot=(0, 4, 0))
    lan = fab("Lanyard", (0.75, 0.62, 0.12))
    T.tube([(-0.04, yc - 0.02, zt + 0.0), (-0.035, yc - 0.042, zt - 0.20), (0.0, yc - 0.044, zt - 0.40), (0.035, yc - 0.042, zt - 0.20), (0.04, yc - 0.02, zt + 0.0)], 0.004,
           (0, 0, 0), lan, seg=5)
    T.box((0.056, 0.003, 0.086), (0.0, yc - 0.046, zt - 0.45), M("ClearPlastic"), bevel=0.001)
    T.box((0.05, 0.001, 0.078), (0.0, yc - 0.0455, zt - 0.45), M("PlasticWhite"), bevel=0)
    T.box((0.05, 0.0012, 0.02), (0.0, yc - 0.0462, zt - 0.42), M("PaintGreen"), bevel=0)
    T.box((0.012, 0.004, 0.012), (0.0, yc - 0.045, zt - 0.402), M("Chrome"), bevel=0.002)
    wall_bottom()
    T.no_collider()


# ================================================================================================ additions: wall clock, key bowl

_DIAL = [("fill", (0.94, 0.93, 0.88)), ("circle", 0.5, 0.5, 0.49, (0.94, 0.93, 0.88)), ("ellipse", 0.62, 0.30, 0.20, 0.14, (0.90, 0.88, 0.80))]
for _k in range(60):
    _a = math.radians(_k * 6)
    _r0 = 0.40 if _k % 5 == 0 else 0.435
    _DIAL.append(("line", 0.5 + _r0 * math.sin(_a), 0.5 + _r0 * math.cos(_a), 0.5 + 0.465 * math.sin(_a), 0.5 + 0.465 * math.cos(_a),
                  0.016 if _k % 5 == 0 else 0.005, INK))
for _h in range(1, 13):
    _a = math.radians(_h * 30)
    _DIAL.append(("text", str(_h), 0.5 + 0.33 * math.sin(_a), 0.5 + 0.33 * math.cos(_a), 0.085, INK, "bold", "c", 0.2))
_DIAL += [("text", "HORAX", 0.5, 0.68, 0.045, INK, "serif"), ("text", "QUARZ", 0.5, 0.31, 0.03, (0.45, 0.45, 0.47), "bold")]
lab("apt_clock_dial", 320, 320, _DIAL, 0.35)


def hand(name, outline, y, zc, ang, mat, th=0.0012):
    """Clock hand in the XZ plane, rotated clockwise (seen from the front) by `ang` degrees about the dial centre."""
    T.part(name, (0, y, zc), (0, 1, 0), angle=360)
    T.extrude(outline, th, (0, y, zc), mat, bevel=0.0003, seg=1, rot=(0, ang, 0), part=name, name=name)


@asset("wall_clock", "apt_living", "Round quartz wall clock, black plastic case, domed glass, cream dial; hands are separate parts", dims=(0.30, 0.045, 0.30),
       tol=0.08, wall=True, collider="none", budget=4000,
       interact="Clock component: parts hand_hour, hand_minute, hand_second rotate about the dial axis (Blender +Y = into the wall); "
                "pivot = dial centre. Built showing 04:37:05 - zero the hands in Unity by subtracting those angles (138.5 / 222 / 30 deg)",
       notes="wall; z = 0 bottom edge, dial centre z = 0.15; mount bottom at 1.80 m (centre 1.95 m) above the desk or the kitchen door; replaces the code-built wall clock",
       story="a few minutes fast, nobody ever corrects it")
def wall_clock():
    zc = 0.15
    case = M.plastic("AptRoomsClockCase", (0.05, 0.05, 0.055), rough=0.45)
    T.lathe([(0, 0.0), (0.138, 0.0), (0.146, 0.004), (0.150, 0.014), (0.150, 0.036), (0.147, 0.043), (0.141, 0.045), (0.137, 0.043), (0.136, 0.038),
             (0.135, 0.016), (0.0, 0.016)], (0, 0, zc), case, seg=48, rot=(90, 0, 0))
    T.torus(0.143, 0.0025, (0, -0.0445, zc), M("Chrome"), seg=48, rseg=6, rot=(90, 0, 0))                       # thin chrome bezel ring
    m, r = LP.use("apt_clock_dial")
    d = T.cyl(0.1345, 0.002, (0, -0.0170, zc), m, seg=48, axis='y', bevel=0)
    map_xz(d, r)
    T.lathe([(0.1365, 0.039), (0.11, 0.0415), (0.06, 0.0428), (0.0, 0.0432)], (0, 0, zc), M("GlassClear"), seg=48, rot=(90, 0, 0))
    blk = M("PaintBlack")
    hand("hand_hour", [(0.0045, -0.022), (0.006, 0.040), (0.0075, 0.050), (0.0, 0.074), (-0.0075, 0.050), (-0.006, 0.040), (-0.0045, -0.022)],
         -0.0195, zc, 138.5, blk)
    hand("hand_minute", [(0.004, -0.026), (0.0045, 0.080), (0.0, 0.112), (-0.0045, 0.080), (-0.004, -0.026)], -0.0215, zc, 222.0, blk)
    sec = [(0.0012, 0.118), (-0.0012, 0.118), (-0.0012, -0.012), (-0.0045, -0.016), (-0.0045, -0.036), (0.0045, -0.036), (0.0045, -0.016), (0.0012, -0.012)]
    hand("hand_second", sec[::-1], -0.0235, zc, 30.0, M("PlasticRed"), th=0.0008)
    T.cyl(0.0055, 0.0016, (0, -0.0245, zc), M("PlasticRed"), seg=14, axis='y', bevel=0.0004, part="hand_second")
    T.cyl(0.0075, 0.006, (0, -0.0185, zc), M("SteelDark"), seg=14, axis='y', bevel=0.001)                    # hand spindle
    for a in (40, 140, 220, 320):                                                                                # dust specks caught under the glass rim
        T.cyl(0.002, 0.0006, (0.128 * math.sin(math.radians(a)), -0.0185, zc + 0.128 * math.cos(math.radians(a))), M("Cardboard"), seg=6, axis='y', bevel=0)
    T.no_collider()


@asset("key_bowl", "apt_entrance", "Hand-thrown pottery bowl with coins, lip balm, hair tie and a receipt (the keys go in here)", dims=(0.18, 0.18, 0.058),
       tol=0.12, collider="box", budget=3000,
       notes="stand-alone version of the bowl in console_shelf_mail, for the desk, the shoe cabinet or the kitchen counter; inside floor z = 0.012: "
             "place apartment_keys at (0.0, -0.02, 0.013) with a small yaw",
       story="a souvenir from a pottery course in Luzern")
def key_bowl():
    glaze = M.gloss("AptRoomsBowlRust", (0.52, 0.24, 0.12), rough=0.22)
    clay = M.paint("AptRoomsClayRaw", (0.70, 0.58, 0.46))
    T.lathe([(0, 0.0), (0.034, 0.0), (0.038, 0.003), (0.039, 0.008)], (0, 0, 0), clay, seg=30)                   # unglazed foot ring
    b = T.lathe([(0.039, 0.008), (0.060, 0.018), (0.078, 0.034), (0.087, 0.050), (0.089, 0.055), (0.086, 0.057), (0.083, 0.053),
                 (0.074, 0.036), (0.056, 0.020), (0.032, 0.0125), (0.0, 0.012)], (0, 0, 0), glaze, seg=30)
    a = _co(b)                                                                                                   # slightly wobbly hand-made rim
    ang = np.arctan2(a[:, 1], a[:, 0])
    w = np.clip((a[:, 2] - 0.02) / 0.037, 0, 1)
    a[:, 2] += w * 0.0025 * np.sin(ang * 3 + 0.7)
    a[:, :2] *= (1 + w * 0.025 * np.sin(ang * 2 + 1.9))[:, None]
    _set(b, a)
    rng = np.random.default_rng(11)
    for k in range(7):
        an, rr = rng.uniform(0, 6.28), rng.uniform(0.005, 0.035)
        z = 0.0135 + k * 0.0009 + rr * 0.12
        T.cyl(float(rng.choice([0.0095, 0.0105, 0.0115, 0.0135])), 0.0018, (rr * math.cos(an), rr * math.sin(an), z),
              M("Brass") if k % 3 == 0 else M("Chrome"), seg=12, bevel=0.0003, bseg=1, rot=(rng.uniform(-14, 14), rng.uniform(-14, 14), 0))
    lb = (0.028, 0.012, 0.024)                                                                                   # lip balm stick
    T.cyl(0.0085, 0.045, lb, M("PlasticWhite"), seg=14, axis='x', bevel=0.0015, rot=(0, -12, 35))
    T.cyl(0.0088, 0.018, offset(lb, (0, -12, 35), (0.031, 0, 0)), M.plastic("AptRoomsBalmBlue", (0.25, 0.45, 0.70), rough=0.4), seg=14, axis='x', bevel=0.0015, rot=(0, -12, 35))
    T.torus(0.015, 0.0022, (-0.035, 0.018, 0.021), M("PlasticBlack"), seg=18, rseg=5, rot=(18, -10, 0))          # hair tie
    psheet(lambda u, v: (u * 0.024, v * 0.036, 0.006 * u * u + 0.010 * (v + 1) ** 2), M("Paper"), res=(4, 8), thickness=0.0005,
           at=(-0.012, -0.012, 0.0155), rot=(0, 0, 62))                                                          # curled receipt
    T.box((0.022, 0.0012, 0.026), (0.026, -0.024, 0.0185), M.plastic("AptRoomsPick", (0.85, 0.55, 0.10), rough=0.3), bevel=0.0005, rot=(-78, 0, 20))  # plastic token


# === END ===
