"""
Back of house, part 3: the staff / customer toilet of the Rigiblick (sanitary ware, dispensers, bins, cubicle front,
signs, radiator, lamp). Atlas "WC".
"""
import math
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK
from assets_benchmark import offset
from assets_office import quad, ring, cut, lab, feet
from assets_storage import taper

A = "WC"
INK = (0.08, 0.09, 0.16)
NAVY = (0.06, 0.16, 0.36)
RED = (0.72, 0.08, 0.07)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, A)


def _person(cx, by, s, c, dress=False):
    el = [("circle", cx, by + 0.86 * s, 0.10 * s, c)]
    if dress:
        el += [("poly", [(cx - 0.10 * s, by + 0.72 * s), (cx + 0.10 * s, by + 0.72 * s), (cx + 0.22 * s, by + 0.28 * s), (cx - 0.22 * s, by + 0.28 * s)], c)]
    else:
        el += [("rect", cx - 0.15 * s, by + 0.36 * s, 0.30 * s, 0.37 * s, c, 0.03 * s)]
    el += [("rect", cx - 0.12 * s, by, 0.10 * s, 0.38 * s, c), ("rect", cx + 0.02 * s, by, 0.10 * s, 0.38 * s, c)]
    return el


L("wc_sign", 480, 300, [("fill", NAVY), ("rect", 0.02, 0.03, 0.96, 0.94, WHITE, 0.03), ("rect", 0.03, 0.045, 0.94, 0.91, NAVY, 0.025)]
  + _person(0.14, 0.34, 0.52, WHITE, True) + _person(0.36, 0.34, 0.52, WHITE) + [("rect", 0.248, 0.30, 0.006, 0.56, WHITE)]
  + [("text", "WC", 0.25, 0.17, 0.17, WHITE, "black", "c", 0.4), ("rect", 0.52, 0.12, 0.006, 0.76, WHITE),
     # baby-changing pictogram: table, baby, adult arm
     ("rect", 0.60, 0.36, 0.30, 0.04, WHITE), ("rect", 0.63, 0.20, 0.03, 0.16, WHITE), ("rect", 0.84, 0.20, 0.03, 0.16, WHITE),
     ("circle", 0.66, 0.50, 0.055, WHITE), ("rect", 0.70, 0.42, 0.15, 0.09, WHITE, 0.04), ("poly", [(0.83, 0.46), (0.90, 0.62), (0.93, 0.60), (0.87, 0.44)], WHITE),
     ("circle", 0.80, 0.78, 0.06, WHITE), ("poly", [(0.74, 0.70), (0.86, 0.70), (0.80, 0.56)], WHITE),
     ("text", "Wickeltisch", 0.75, 0.115, 0.07, WHITE, "bold", "c", 0.4)], 0.5)
_plan = [("fill", (0.96, 0.96, 0.93)), ("rect", 0, 0.90, 1, 0.10, NAVY), ("text", "REINIGUNGSPLAN  WC / SHOP", 0.5, 0.95, 0.035, WHITE, "bold", "c", 0.92),
         ("text", "Dezember", 0.06, 0.865, 0.022, INK, "regular", "l", 0.4)]
for _k, _t in enumerate(("Datum", "WC", "Boden", "Kaffee", "Visum")):
    _plan.append(("text", _t, (0.14, 0.34, 0.50, 0.66, 0.85)[_k], 0.82, 0.022, INK, "bold", "c", 0.18))
_plan.append(("rect", 0.04, 0.795, 0.92, 0.004, INK))
for _i, (_d, _a, _b, _c, _v) in enumerate((("01.12.", "x", "x", "x", "S.B."), ("02.12.", "x", "x", "x", "S.B."), ("03.12.", "x", "x", "-", "M.R."), ("04.12.", "x", "x", "x", "S.B."),
                                           ("05.12.", "x", "-", "x", "S.B."), ("06.12.", "-", "-", "-", "zu"), ("07.12.", "", "", "", ""), ("08.12.", "", "", "", ""),
                                           ("09.12.", "", "", "", ""), ("10.12.", "", "", "", ""), ("11.12.", "", "", "", ""), ("12.12.", "", "", "", ""))):
    _y = 0.765 - _i * 0.052
    _plan += [("text", _d, 0.14, _y, 0.02, INK, "regular", "c", 0.18), ("rect", 0.04, _y - 0.027, 0.92, 0.002, (0.6, 0.6, 0.62))]
    for _k, _t in enumerate((_a, _b, _c, _v)):
        if _t:
            _plan.append(("text", _t, (0.34, 0.50, 0.66, 0.85)[_k], _y, 0.024, (0.10, 0.15, 0.50), "hand", "c", 0.16))
for _x in (0.24, 0.42, 0.58, 0.74):
    _plan.append(("rect", _x, 0.14, 0.002, 0.70, (0.6, 0.6, 0.62)))
_plan += [("text", "Nach JEDER Schicht visieren!!!", 0.5, 0.085, 0.026, RED, "hand", "c", 0.9), ("text", "Sonst Ärger mit dem Lebensmittelinspektor. - M.", 0.5, 0.04, 0.02, INK, "hand", "c", 0.9)]
L("wc_cleaning", 300, 424, _plan, 0.25)
L("wc_notice", 300, 150, [("fill", (0.96, 0.96, 0.93)), ("text", "Bitte das WC so verlassen,", 0.5, 0.74, 0.14, INK, "bold", "c", 0.9),
                          ("text", "wie Sie es antreffen möchten.", 0.5, 0.50, 0.14, INK, "bold", "c", 0.9),
                          ("text", "Danke!  Ihr Rigiblick-Team", 0.5, 0.20, 0.11, (0.07, 0.30, 0.19), "regular", "c", 0.9)], 0.3)
L("wc_badge_dryer", 200, 50, [("fill", (0.80, 0.81, 0.82)), ("text", "AIRO  jet", 0.5, 0.5, 0.5, (0.25, 0.25, 0.28), "cond", "c", 0.8)], 0.6)
L("wc_badge_soap", 160, 60, [("fill", (0.92, 0.92, 0.90)), ("icon", "drop", 0.18, 0.5, 0.6, (0.2, 0.5, 0.8)), ("text", "Seife · savon", 0.60, 0.5, 0.32, (0.2, 0.3, 0.45), "bold", "c", 0.66)], 0.5)
L("wc_badge_towel", 200, 50, [("fill", (0.92, 0.92, 0.90)), ("text", "Papier · papier", 0.5, 0.5, 0.42, (0.2, 0.3, 0.45), "bold", "c", 0.86)], 0.5)
L("wc_badge_fresh", 120, 60, [("fill", (0.92, 0.92, 0.90)), ("icon", "leaf", 0.2, 0.5, 0.6, (0.2, 0.6, 0.3)), ("text", "FRISCA", 0.62, 0.5, 0.36, (0.2, 0.5, 0.3), "black", "c", 0.6)], 0.5)
L("wc_dryer_icon", 100, 100, [("fill", (0.92, 0.92, 0.90)), ("poly", [(0.30, 0.20), (0.50, 0.20), (0.50, 0.55), (0.60, 0.80), (0.46, 0.84), (0.30, 0.55)], (0.2, 0.3, 0.45)),
                              ("line", 0.62, 0.30, 0.82, 0.22, 0.03, (0.2, 0.3, 0.45)), ("line", 0.64, 0.45, 0.86, 0.45, 0.03, (0.2, 0.3, 0.45)),
                              ("line", 0.62, 0.60, 0.82, 0.68, 0.03, (0.2, 0.3, 0.45))], 0.5)


# ================================================================================================ sanitary ware

@asset("wc_toilet", "wc", "Close-coupled toilet with cistern, seat and lid", dims=(0.43, 0.70, 0.80), tol=0.08, collider="box", budget=9000,
       interact="lid and seat lift (parts lid, seat: hinge about X, -95 deg); flush button on the cistern (part flush, slides 6 mm down)",
       notes="back of the cistern at y = +0.35 stands against the wall; replaces the old wall-hung Toilet model (examine text stays)")
def wc_toilet():
    cer, sc = M("Ceramic"), (0.96, 1.22, 1)
    c = (0, -0.09, 0)
    T.lathe([(0, 0), (0.115, 0), (0.12, 0.012), (0.105, 0.05), (0.10, 0.18), (0.13, 0.28), (0.178, 0.385), (0.19, 0.40), (0.186, 0.41), (0.16, 0.405), (0.145, 0.38),
             (0.09, 0.25), (0.05, 0.21), (0, 0.20)], c, cer, seg=28, scale=sc)
    T.lathe([(0, 0.262), (0.092, 0.262), (0, 0.263)], c, M("Water"), seg=20, scale=sc)
    T.box((0.24, 0.28, 0.38), (0, 0.17, 0.19), cer, bevel=0.04, seg=3)                                  # trap housing
    T.box((0.34, 0.14, 0.035), (0, 0.19, 0.392), cer, bevel=0.012, seg=2)                              # seat ledge
    for sx in (-1, 1):
        T.cyl(0.012, 0.01, (sx * 0.10, 0.07, 0.03), M("PlasticWhite"), seg=10, axis='x', bevel=0.003, rot=(0, 0, sx * 20))
    # cistern
    T.rbox((0.39, 0.17, 0.34), (0, 0.265, 0.585), cer, radius=0.03, bevel=0.01)
    T.rbox((0.40, 0.18, 0.03), (0, 0.265, 0.767), cer, radius=0.014, bevel=0.006)
    T.cyl(0.03, 0.006, (0, 0.265, 0.785), M("Chrome"), seg=20, bevel=0.002)
    T.part("flush", (0, 0.265, 0.79), slide=(0, 0, -0.006))
    T.cyl(0.026, 0.008, (0, 0.265, 0.79), M("Chrome"), seg=20, bevel=0.003, part="flush")
    T.box((0.002, 0.05, 0.002), (0.006, 0.265, 0.7945), M("SteelDark"), bevel=0, part="flush")
    # water supply with angle valve
    T.tube([(0.16, 0.30, 0.44), (0.21, 0.30, 0.40), (0.215, 0.32, 0.25), (0.215, 0.348, 0.22)], 0.006, (0, 0, 0), M("Chrome"), seg=6)
    T.cyl(0.02, 0.006, (0.215, 0.347, 0.22), M("Chrome"), seg=12, axis='y', bevel=0.001)
    T.cyl(0.011, 0.022, (0.215, 0.325, 0.205), M("Chrome"), seg=8, bevel=0.002)
    # seat and lid
    hinge = (0, 0.125, 0.418)
    for sx in (-1, 1):
        T.cyl(0.012, 0.03, (sx * 0.085, 0.13, 0.418), M("Chrome"), seg=10, axis='x', bevel=0.003)
    T.part("seat", hinge, (1, 0, 0), angle=-95)
    T.lathe([(0.125, 0.411), (0.188, 0.411), (0.196, 0.418), (0.19, 0.428), (0.13, 0.428), (0.12, 0.42), (0.125, 0.411)], c, M("PlasticGlossWhite"), seg=28, scale=sc, part="seat")
    T.box((0.20, 0.04, 0.016), (0, 0.125, 0.42), M("PlasticGlossWhite"), bevel=0.005, part="seat")
    T.part("lid", hinge, (1, 0, 0), angle=-95)
    T.lathe([(0, 0.430), (0.186, 0.430), (0.196, 0.437), (0.186, 0.448), (0.10, 0.454), (0, 0.455)], c, M("PlasticGlossWhite"), seg=28, scale=sc, part="lid")
    T.box((0.22, 0.035, 0.018), (0, 0.128, 0.44), M("PlasticGlossWhite"), bevel=0.005, part="lid")


@asset("wc_basin", "wc", "Pedestal wash basin with mixer tap, trap and angle valves", dims=(0.56, 0.47, 0.99), tol=0.08, collider="compound", budget=8000,
       interact="tap runs (lever is part lever, about X, 25 deg)", notes="the back (y = +0.235) stands against the wall; rim height 0.85 m")
def wc_basin():
    cer, chrome = M("Ceramic"), M("Chrome")
    c = (0, -0.045, 0.69)
    T.lathe([(0, 0), (0.05, 0), (0.15, 0.05), (0.205, 0.13), (0.215, 0.16), (0.21, 0.167), (0.19, 0.155), (0.13, 0.075), (0.04, 0.045), (0, 0.045)], c, cer, seg=28,
            scale=(1.28, 0.88, 1))
    T.box((0.52, 0.13, 0.075), (0, 0.17, 0.818), cer, bevel=0.02, seg=3)
    T.lathe([(0, 0.0), (0.085, 0.0), (0.09, 0.01), (0.07, 0.10), (0.075, 0.55), (0.10, 0.70), (0, 0.70)], (0, 0.09, 0), cer, seg=20, scale=(1, 1.1, 1))
    T.cyl(0.022, 0.006, (0, -0.045, 0.737), chrome, seg=14, bevel=0.002)
    T.cyl(0.008, 0.004, (0, -0.045, 0.742), chrome, seg=8, bevel=0.001)
    T.cyl(0.007, 0.012, (0, 0.085, 0.80), chrome, seg=8, axis='y', bevel=0.001)                         # overflow
    # mixer tap
    T.cyl(0.026, 0.012, (0, 0.17, 0.861), chrome, seg=16, bevel=0.003)
    T.cyl(0.02, 0.09, (0, 0.17, 0.905), chrome, seg=14, bevel=0.004)
    T.tube([(0, 0.165, 0.915), (0, 0.11, 0.935), (0, 0.055, 0.925), (0, 0.04, 0.905)], 0.011, (0, 0, 0), chrome, seg=8)
    T.cyl(0.012, 0.01, (0, 0.04, 0.902), chrome, seg=10, bevel=0.002)
    T.part("lever", (0, 0.17, 0.95), (1, 0, 0), angle=25)
    T.cyl(0.021, 0.016, (0, 0.17, 0.957), chrome, seg=14, bevel=0.005, part="lever")
    T.box((0.016, 0.085, 0.008), (0, 0.13, 0.972), chrome, bevel=0.003, rot=(-12, 0, 0), part="lever")
    T.box((0.004, 0.003, 0.004), (-0.006, 0.149, 0.95), M("PlasticRed"), bevel=0)
    T.box((0.004, 0.003, 0.004), (0.006, 0.149, 0.95), M("PlasticBlue"), bevel=0)
    # trap behind the pedestal, angle valves with hoses
    T.tube([(0, -0.02, 0.69), (0, 0.0, 0.60), (0.0, 0.17, 0.57), (0, 0.19, 0.62), (0, 0.233, 0.62)], 0.016, (0, 0, 0), chrome, seg=8)
    T.cyl(0.03, 0.006, (0, 0.231, 0.62), chrome, seg=12, axis='y', bevel=0.001)
    for sx in (-1, 1):
        T.cyl(0.02, 0.006, (sx * 0.12, 0.231, 0.55), chrome, seg=12, axis='y', bevel=0.001)
        T.cyl(0.011, 0.03, (sx * 0.12, 0.215, 0.55), chrome, seg=8, axis='y', bevel=0.002)
        T.box((0.02, 0.012, 0.012), (sx * 0.12, 0.20, 0.535), chrome, bevel=0.003)
        T.tube([(sx * 0.12, 0.205, 0.56), (sx * 0.10, 0.19, 0.68), (sx * 0.03, 0.175, 0.78)], 0.005, (0, 0, 0), M("SteelBrushed"), seg=6)
    # bar of soap on the ledge
    T.box((0.07, 0.045, 0.02), (0.18, 0.165, 0.866), M.plastic("WCSoapBar", (0.86, 0.80, 0.62)), bevel=0.008, seg=3, rot=(0, 0, 12))
    T.collider((0, 0, 0.77), (0.56, 0.47, 0.20))
    T.collider((0, 0.10, 0.35), (0.22, 0.26, 0.70))


@asset("wc_mirror", "wc", "Wall mirror in an aluminium frame with glass shelf", dims=(0.45, 0.125, 0.69), tol=0.08, wall=True, collider="box", budget=2000,
       interact="mirror face is part 'mirror' (0.41 x 0.56 m, UV 0..1) for a reflection / scare material",
       notes="z = 0 is the underside of the shelf brackets; mirror centre at z = 0.39 - mount with z0 = 1.10 m")
def wc_mirror():
    alu = M("Aluminium")
    T.box((0.45, 0.012, 0.60), (0, -0.006, 0.39), M("PaintGrey"), bevel=0.002)
    T.frame((0.45, 0.60), 0.02, 0.02, (0, -0.012, 0.39), alu, bevel=0.004)
    T.part("mirror", (0, -0.0135, 0.39), (0, 0, 1), angle=0)
    quad(0.41, 0.56, (0, -0.0135, 0.39), M("Chrome"), part="mirror", name="mirror")
    quad(0.41, 0.56, (0, -0.0128, 0.39), M("Chrome"), rot=(0, 0, 180), part="mirror", name="mirror_back")
    T.box((0.40, 0.11, 0.006), (0, -0.065, 0.04), M("GlassFrosted"), bevel=0.002)
    for x in (-0.15, 0.15):
        T.box((0.02, 0.10, 0.012), (x, -0.05, 0.03), alu, bevel=0.003)
        T.cyl(0.012, 0.008, (x, -0.004, 0.03), alu, seg=10, axis='y', bevel=0.002)
        T.box((0.02, 0.006, 0.02), (x, -0.118, 0.04), alu, bevel=0.003)


@asset("soap_dispenser", "wc", "Wall-mounted liquid soap dispenser", dims=(0.10, 0.105, 0.225), tol=0.1, wall=True, collider="box", budget=2500,
       interact="press the bar (part lever, about X, 12 deg)", notes="z = 0 is the nozzle tip; mount with z0 = 1.05 m")
def soap_dispenser():
    white = M("PlasticWhite")
    T.box((0.10, 0.012, 0.19), (0, -0.006, 0.125), M("PlasticGrey"), bevel=0.003)
    T.rbox((0.10, 0.085, 0.19), (0, -0.0545, 0.125), white, radius=0.02, bevel=0.006)
    T.box((0.022, 0.004, 0.09), (0, -0.0975, 0.15), M("ClearSmoke"), bevel=0.001)
    T.box((0.018, 0.002, 0.05), (0, -0.0965, 0.132), M.plastic("WCSoapPink", (0.85, 0.45, 0.60)), bevel=0)
    lab("wc_badge_soap", 0.07, 0.026, (0, -0.0975, 0.075))
    T.cyl(0.006, 0.004, (0.035, -0.0975, 0.205), M("Chrome"), seg=8, axis='y', bevel=0.001)
    T.cyl(0.008, 0.03, (0, -0.06, 0.015), M("PlasticGrey"), seg=8, bevel=0.002, r2=0.011)
    T.part("lever", (0, -0.03, 0.035), (1, 0, 0), angle=12)
    T.box((0.085, 0.07, 0.012), (0, -0.068, 0.027), M("PlasticGrey"), bevel=0.005, part="lever")
    T.box((0.085, 0.012, 0.03), (0, -0.099, 0.036), M("PlasticGrey"), bevel=0.005, part="lever")


@asset("towel_dispenser", "wc", "Paper towel dispenser with a towel hanging out", dims=(0.28, 0.13, 0.42), tol=0.1, wall=True, collider="box", budget=3000,
       interact="pull a towel (part towel slides down 0.10 m)", notes="z = 0 is the end of the towel; body from z = 0.06; mount with z0 = 1.10 m")
def towel_dispenser():
    white = M("PlasticWhite")
    T.box((0.28, 0.012, 0.35), (0, -0.006, 0.24), M("PlasticGrey"), bevel=0.003)
    T.rbox((0.28, 0.115, 0.35), (0, -0.0695, 0.24), white, radius=0.025, bevel=0.008)
    T.box((0.20, 0.004, 0.03), (0, -0.127, 0.09), M("ScreenOff"), bevel=0.001)                        # slot shadow
    T.box((0.035, 0.004, 0.16), (0.09, -0.1275, 0.27), M("ClearSmoke"), bevel=0.001)                  # level window
    T.box((0.03, 0.002, 0.10), (0.09, -0.1262, 0.25), M("Paper"), bevel=0)
    lab("wc_badge_towel", 0.12, 0.03, (-0.03, -0.1275, 0.33))
    T.cyl(0.008, 0.005, (0, -0.128, 0.39), M("Chrome"), seg=10, axis='y', bevel=0.001)
    T.box((0.002, 0.003, 0.007), (0, -0.131, 0.39), M("SteelDark"), bevel=0)
    T.part("towel", (0, -0.07, 0.07), slide=(0, 0, -0.10))

    def fold(u, v):
        return (0, 0.006 * math.sin(u * 2.0) + 0.012 * (1 - v) * 0.5 * (1 + u * 0.2), 0.004 * u * (1 - v))
    T.sheet(0.19, 0.10, fold, (0, -0.085, 0.05), M("Paper"), res=(8, 6), thickness=0.0015, rot=(90, 0, 0), part="towel")
    T.box((0.19, 0.012, 0.01), (0, -0.08, 0.10), M("Paper"), bevel=0.002, part="towel")


@asset("hand_dryer", "wc", "Warm-air hand dryer with sensor", dims=(0.26, 0.146, 0.28), tol=0.1, wall=True, collider="box", budget=3500,
       interact="runs when hands are near (sound + LED)", notes="z = 0 is the nozzle tip; mount with z0 = 1.05 m")
def hand_dryer():
    white = M("EnamelWhite")
    T.box((0.24, 0.014, 0.24), (0, -0.007, 0.155), M("PlasticGrey"), bevel=0.003)
    T.rbox((0.26, 0.13, 0.25), (0, -0.079, 0.155), white, radius=0.05, bevel=0.012, n=6)
    T.cyl(0.036, 0.05, (0, -0.10, 0.025), M("Chrome"), seg=16, bevel=0.004, r2=0.042)
    T.cyl(0.028, 0.004, (0, -0.10, 0.001), M("ScreenOff"), seg=14, bevel=0)
    T.grille(0.05, 0.04, 4, (0, -0.10, 0.0015), M("Chrome"), depth=0.003, rot=(90, 0, 0), tilt=0)
    T.box((0.03, 0.004, 0.012), (0.06, -0.143, 0.05), M("ScreenOff"), bevel=0.001)                   # sensor
    T.box((0.006, 0.004, 0.006), (0.085, -0.143, 0.05), M("LedGreen"), bevel=0)
    lab("wc_badge_dryer", 0.10, 0.025, (0, -0.1445, 0.21))
    lab("wc_dryer_icon", 0.05, 0.05, (0, -0.1445, 0.135))
    for sx in (-1, 1):
        T.grille(0.10, 0.05, 6, (sx * 0.1305, -0.08, 0.20), M("PlasticGrey"), depth=0.003, rot=(0, 0, sx * 90))
    for x in (-0.09, 0.09):
        T.cyl(0.005, 0.003, (x, -0.1445, 0.26), M("Chrome"), seg=6, axis='y', bevel=0.001)


def _roll(at, axis='x', r=0.055, w=0.098, part="main", core=True):
    """Toilet roll; `at` = centre."""
    prof = [(0.021, -w / 2), (r, -w / 2), (r + 0.001, -w / 2 + 0.004), (r + 0.001, w / 2 - 0.004), (r, w / 2), (0.021, w / 2), (0.021, -w / 2)]
    rot = (0, 90, 0) if axis == 'x' else ((90, 0, 0) if axis == 'y' else (0, 0, 0))
    T.lathe(prof, at, M("Paper"), seg=18, rot=rot, part=part, name="roll")
    if core:
        T.lathe([(0.0185, -w / 2 + 0.001), (0.021, -w / 2 + 0.001), (0.021, w / 2 - 0.001), (0.0185, w / 2 - 0.001), (0.0185, -w / 2 + 0.001)], at, M("PaperBrown"), seg=12, rot=rot,
                part=part, name="core")


@asset("wc_toilet_roll_holder", "wc", "Toilet roll holder with cover flap and roll", dims=(0.15, 0.13, 0.17), tol=0.12, wall=True, collider="box", budget=2500,
       notes="z = 0 is the end of the hanging sheet; mount with z0 = 0.62 m beside the toilet")
def toilet_roll_holder():
    chrome = M("Chrome")
    zc = 0.105
    T.box((0.15, 0.006, 0.05), (0, -0.003, zc + 0.045), chrome, bevel=0.002)
    for x in (-0.05, 0.05):
        T.cyl(0.005, 0.003, (x, -0.007, zc + 0.045), M("SteelDark"), seg=6, axis='y', bevel=0.001)
    T.tube([(0.066, -0.006, zc + 0.04), (0.066, -0.05, zc + 0.03), (0.066, -0.065, zc), (-0.058, -0.065, zc)], 0.005, (0, 0, 0), chrome, seg=8, smooth=0)
    T.cyl(0.007, 0.008, (-0.06, -0.065, zc), chrome, seg=8, axis='x', bevel=0.003)
    _roll((0.003, -0.065, zc))
    T.box((0.13, 0.115, 0.003), (0, -0.063, zc + 0.063), chrome, bevel=0.001, rot=(-6, 0, 0))             # cover flap
    T.box((0.13, 0.003, 0.03), (0, -0.121, zc + 0.043), chrome, bevel=0.001)

    def hang(u, v):
        return (0, 0.004 * math.sin(v * 3 + u), 0.0)
    T.sheet(0.098, 0.105, hang, (0.003, -0.121, 0.0525), M("Paper"), res=(4, 8), thickness=0.0012, rot=(90, 0, 0))


@asset("toilet_roll_stand", "wc", "Spare toilet rolls on a chrome floor stand", dims=(0.16, 0.16, 0.52), tol=0.1, collider="box", budget=3500)
def toilet_roll_stand():
    chrome = M("Chrome")
    T.lathe([(0, 0), (0.078, 0), (0.08, 0.006), (0.07, 0.012), (0.012, 0.018), (0, 0.018)], (0, 0, 0), chrome, seg=24)
    T.cyl(0.008, 0.49, (0, 0, 0.26), chrome, seg=10, bevel=0.002)
    T.cyl(0.014, 0.014, (0, 0, 0.512), chrome, seg=12, bevel=0.005)
    for i in range(4):
        _roll((0.004 * (-1) ** i, 0.003 * (i % 3 - 1), 0.018 + 0.05 + i * 0.1), axis='z', w=0.098)


@asset("toilet_brush_set", "wc", "Toilet brush in its holder", dims=(0.125, 0.125, 0.42), tol=0.1, collider="box", budget=3000)
def toilet_brush_set():
    white = M("PlasticWhite")
    T.lathe([(0, 0), (0.058, 0), (0.062, 0.006), (0.052, 0.14), (0.055, 0.145), (0.05, 0.15), (0.046, 0.14), (0.054, 0.01), (0, 0.01)], (0, 0, 0), white, seg=20)
    T.cyl(0.011, 0.27, (0, 0, 0.275), white, seg=10, bevel=0.003)
    T.lathe([(0, 0.40), (0.014, 0.40), (0.017, 0.41), (0.012, 0.42), (0, 0.42)], (0, 0, 0), white, seg=10)
    T.lathe([(0.011, 0.148), (0.05, 0.15), (0.052, 0.156), (0.011, 0.17), (0.011, 0.148)], (0, 0, 0), white, seg=20)        # splash cap
    br = M.fabric("WCBristle", (0.80, 0.80, 0.76), rough=0.95)
    for k in range(8):
        T.box((0.07, 0.006, 0.075), (0, 0, 0.065), br, bevel=0.001, seg=1, rot=(0, 0, k * 22.5))


@asset("sanitary_bin", "wc", "Slim sanitary bin with flap lid and pedal", dims=(0.17, 0.33, 0.50), tol=0.1, collider="box", budget=3000,
       interact="flap opens (part flap, about X, 60 deg)", notes="stands beside the toilet, flap towards -Y")
def sanitary_bin():
    white, grey = M("PlasticWhite"), M("PlasticGrey")
    taper((0.15, 0.27), (0.17, 0.30), 0.42, (0, 0.01, 0), white, bevel=0.012, seg=2)
    T.box((0.172, 0.305, 0.03), (0, 0.01, 0.43), grey, bevel=0.008)
    T.box((0.172, 0.14, 0.05), (0, 0.09, 0.47), grey, bevel=0.012, seg=2)
    T.part("flap", (0, 0.02, 0.455), (1, 0, 0), angle=-60)
    T.box((0.16, 0.16, 0.012), (0, -0.06, 0.452), M("PlasticLight"), bevel=0.004, rot=(-8, 0, 0), part="flap")
    T.box((0.07, 0.014, 0.012), (0, -0.142, 0.446), grey, bevel=0.004, part="flap")
    T.box((0.07, 0.05, 0.012), (0, -0.15, 0.012), grey, bevel=0.004, rot=(8, 0, 0))                     # pedal
    T.box((0.02, 0.04, 0.01), (0, -0.125, 0.012), M("SteelDark"), bevel=0.002)


@asset("wc_pedal_bin", "wc", "Round pedal bin, brushed steel, with liner", dims=(0.27, 0.32, 0.37), tol=0.1, collider="box", budget=4000,
       interact="lid opens (part lid, hinge at the back about X, 70 deg)", notes="pedal towards -Y; replaces the WCBin lathe")
def pedal_bin():
    steel = M("SteelBrushed")
    T.lathe([(0, 0.01), (0.118, 0.01), (0.12, 0.03), (0.125, 0.31), (0.121, 0.31), (0.116, 0.035), (0, 0.03)], (0, 0.02, 0), steel, seg=28)
    T.cyl(0.123, 0.03, (0, 0.02, 0.015), M("PlasticBlack"), seg=28, bevel=0.006)
    T.lathe([(0.116, 0.295), (0.128, 0.30), (0.131, 0.312), (0.124, 0.318), (0.114, 0.312), (0.116, 0.295)], (0, 0.02, 0), M("PlasticBlack"), seg=28)   # liner rim
    T.box((0.07, 0.06, 0.012), (0, -0.125, 0.014), M("PlasticBlack"), bevel=0.004, rot=(10, 0, 0))
    T.box((0.03, 0.05, 0.008), (0, -0.095, 0.01), M("SteelDark"), bevel=0.002)
    T.box((0.03, 0.02, 0.30), (0, 0.15, 0.17), M("PlasticBlack"), bevel=0.005)
    T.part("lid", (0, 0.145, 0.322), (1, 0, 0), angle=70)
    T.lathe([(0, 0.365), (0.05, 0.362), (0.10, 0.348), (0.126, 0.33), (0.13, 0.322), (0.126, 0.318), (0, 0.318)], (0, 0.02, 0), steel, seg=28, part="lid")
    T.box((0.04, 0.03, 0.02), (0, 0.15, 0.326), M("PlasticBlack"), bevel=0.005, part="lid")


# ================================================================================================ cubicle, signs

@asset("wc_cubicle_front", "wc", "Toilet cubicle front: two pilasters, door with lock indicator, head rail", dims=(1.00, 0.126, 2.03), tol=0.06, collider="compound",
       budget=6000, interact="door opens inwards on the right pilaster (part door, 95 deg); the indicator disc is part 'indicator' (turn 180 deg about Y: green / red)",
       notes="stands on adjustable legs, 0.15 m floor gap; outside faces -Y; origin in the middle of the front")
def wc_cubicle_front():
    lam = M("LaminateGrey")
    door = M.paint("WCCubicleBlue", (0.16, 0.30, 0.42))
    alu = M("Aluminium")
    for x, w in ((-0.41, 0.18), (0.41, 0.18)):
        T.box((w, 0.03, 1.83), (x, 0, 0.15 + 0.915), lam, bevel=0.003)
        T.cyl(0.012, 0.15, (x, 0, 0.075), alu, seg=10, bevel=0.002)
        T.cyl(0.028, 0.012, (x, 0, 0.006), alu, seg=14, bevel=0.003)
        T.box((0.06, 0.04, 0.03), (x, 0, 0.165), alu, bevel=0.004)
    T.box((1.00, 0.045, 0.045), (0, 0, 2.005), alu, bevel=0.006)
    T.box((1.00, 0.035, 0.012), (0, 0, 1.977), alu, bevel=0.002)
    for x in (-0.499, 0.499):                                                                    # wall channels
        T.box((0.004, 0.04, 1.83), (x, 0, 1.065), alu, bevel=0.001)
    p = "door"
    hx = 0.318
    T.part(p, (hx, 0.0, 0), (0, 0, 1), angle=95)
    T.box((0.63, 0.03, 1.80), (0, 0, 0.16 + 0.90), door, bevel=0.003, part=p)
    for z in (0.40, 1.06, 1.72):
        T.cyl(0.009, 0.09, (hx, -0.02, z), alu, seg=10, bevel=0.002, part=p)
        T.box((0.05, 0.004, 0.07), (hx - 0.03, -0.017, z), alu, bevel=0.001, part=p)
    # lock: outside rose with indicator, inside thumb turn and bolt
    lx, lz = -0.26, 1.02
    T.cyl(0.03, 0.01, (lx, -0.02, lz), alu, seg=18, axis='y', bevel=0.003, part=p)
    T.box((0.004, 0.004, 0.024), (lx, -0.0265, lz), M("SteelDark"), bevel=0, part=p)                 # emergency release slot
    T.part("indicator", (lx, -0.0255, lz + 0.055), (0, 1, 0), angle=180)
    T.box((0.036, 0.003, 0.009), (lx, -0.0255, lz + 0.0595), M("PlasticGreen"), bevel=0, part="indicator")
    T.box((0.036, 0.003, 0.009), (lx, -0.0255, lz + 0.0505), M("PlasticRed"), bevel=0, part="indicator")
    T.frame((0.046, 0.016), 0.004, 0.006, (lx, -0.0265, lz + 0.0595), alu, bevel=0.001, part=p)
    T.box((0.046, 0.006, 0.012), (lx, -0.0265, lz + 0.0485), alu, bevel=0.001, part=p)               # cover hides the unused colour
    T.cyl(0.026, 0.01, (lx, 0.02, lz), alu, seg=16, axis='y', bevel=0.003, part=p)
    T.box((0.012, 0.016, 0.045), (lx, 0.03, lz), alu, bevel=0.004, part=p)
    T.box((0.05, 0.012, 0.02), (lx - 0.045, 0.021, lz), alu, bevel=0.003, part=p)
    T.box((0.02, 0.016, 0.05), (-0.325, 0.021, lz), alu, bevel=0.003)                                # keep on the pilaster
    T.tube([(lx + 0.04, -0.015, lz - 0.06), (lx + 0.04, -0.05, lz - 0.06), (lx + 0.04, -0.05, lz - 0.16), (lx + 0.04, -0.015, lz - 0.16)], 0.007, (0, 0, 0), alu, seg=8,
           smooth=2, part=p)                                                                        # pull handle
    T.tube([(0.0, 0.015, 1.70), (0.0, 0.05, 1.695), (0.0, 0.06, 1.72)], 0.005, (0, 0, 0), alu, seg=6, part=p)   # coat hook inside
    T.cyl(0.014, 0.006, (0, 0.018, 1.70), alu, seg=10, axis='y', bevel=0.002, part=p)
    T.collider((-0.41, 0, 1.06), (0.18, 0.04, 1.84))
    T.collider((0.41, 0, 1.06), (0.18, 0.04, 1.84))
    T.collider((0, 0, 2.0), (1.0, 0.05, 0.06))


@asset("sign_wc_door", "wc", "WC door sign with ladies / gents and baby-changing pictograms", dims=(0.24, 0.008, 0.15), tol=0.2, wall=True, collider="none", budget=600,
       notes="z = 0 is the bottom edge; mount on the door leaf at 1.50 m (replaces the 'WC  STAFF' SignPlate + text)")
def sign_wc_door():
    T.box((0.24, 0.004, 0.15), (0, -0.002, 0.075), M("Aluminium"), bevel=0.0015)
    lab("wc_sign", 0.232, 0.145, (0, -0.0045, 0.075), balance=True)
    for sx in (-1, 1):
        for sz in (-1, 1):
            T.cyl(0.005, 0.004, (sx * 0.108, -0.005, 0.075 + sz * 0.063), M("Chrome"), seg=10, axis='y', bevel=0.0015)


@asset("cleaning_schedule_sleeve", "wc", "Cleaning schedule in a plastic sleeve with a pen on a string", dims=(0.245, 0.02, 0.37), tol=0.15, wall=True, collider="none",
       budget=1500, interact="read the Reinigungsplan (Readable target; from night 3 a third set of initials appears - swap the sheet material)",
       notes="z = 0 is the end of the pen; sheet centre at z = 0.21; mount with z0 = 1.25 m")
def cleaning_schedule_sleeve():
    zc = 0.21
    T.box((0.21, 0.001, 0.297), (0, -0.0005, zc), M("Paper"), bevel=0)
    lab("wc_cleaning", 0.21, 0.297, (0, -0.0012, zc), balance=True)
    T.box((0.235, 0.0004, 0.315), (0, -0.0002, zc - 0.002), M("ClearPlastic"), bevel=0)
    T.box((0.225, 0.003, 0.016), (0, -0.0015, zc + 0.152), M("PlasticWhite"), bevel=0.001)
    for x in (-0.08, 0.0, 0.08):
        ring(0.004, 0.0008, (x, -0.0032, zc + 0.152), M("Chrome"), seg=8, rseg=3, rot=(90, 0, 0))
    for sx in (-1, 1):
        T.box((0.04, 0.0008, 0.018), (sx * 0.10, -0.0036, zc + 0.165), M("TapeBrown"), bevel=0, rot=(0, sx * 20, 0))
    T.tube([(0.11, -0.003, zc + 0.15), (0.125, -0.006, zc + 0.02), (0.118, -0.008, 0.13)], 0.0008, (0, 0, 0), M("FabricWhite"), seg=3)
    T.cyl(0.004, 0.13, (0.118, -0.009, 0.066), M("PlasticBlue"), seg=8, bevel=0.001)
    T.cyl(0.004, 0.012, (0.118, -0.009, 0.006), M("Chrome"), seg=8, bevel=0.0005, r2=0.001, rot=(180, 0, 0))


@asset("wc_notice_sign", "wc", "Printed notice 'please leave the WC clean' in a snap frame", dims=(0.30, 0.012, 0.16), tol=0.15, wall=True, collider="none", budget=600,
       notes="z = 0 is the bottom edge; mount above the cistern at 1.30 m")
def wc_notice_sign():
    T.box((0.30, 0.006, 0.16), (0, -0.003, 0.08), M("PlasticWhite"), bevel=0.001)
    lab("wc_notice", 0.28, 0.14, (0, -0.0065, 0.08), balance=True)
    T.frame((0.30, 0.16), 0.012, 0.012, (0, -0.006, 0.08), M("Aluminium"), bevel=0.003)


# ================================================================================================ heating, air, small fittings

@asset("wc_radiator_panel", "wc", "Panel radiator with thermostatic valve", dims=(0.86, 0.135, 0.60), tol=0.08, wall=True, collider="box", budget=8000,
       interact="thermostat head turns (part valve, about X)", notes="z = 0 is the bottom edge of the panel; mount 0.15 m above the floor; valve on the right")
def radiator_panel():
    white = M("EnamelWhite")
    T.box((0.80, 0.012, 0.58), (0, -0.092, 0.29), white, bevel=0.004)
    T.box((0.80, 0.012, 0.58), (0, -0.045, 0.29), white, bevel=0.004)
    for i in range(24):                                                                          # pressed water channels
        T.box((0.018, 0.006, 0.52), (-0.38 + i * 0.033, -0.099, 0.29), white, bevel=0.003, seg=2)
    for i in range(22):                                                                          # convector fins seen from above
        T.box((0.003, 0.03, 0.50), (-0.365 + i * 0.0347, -0.069, 0.29), M("PaintWhite"), bevel=0, name="fin")
    T.box((0.80, 0.066, 0.006), (0, -0.0685, 0.585), white, bevel=0.002)
    T.grille(0.76, 0.05, 30, (0, -0.0685, 0.589), white, depth=0.004, rot=(-90, 0, 0), tilt=0, vertical=True)
    for sx in (-1, 1):
        T.box((0.006, 0.07, 0.58), (sx * 0.401, -0.0685, 0.29), white, bevel=0.002)
    for x in (-0.25, 0.25):
        for z in (0.12, 0.48):
            T.box((0.03, 0.04, 0.04), (x, -0.02, z), M("PaintWhite"), bevel=0.004)
    # valve and return on the right
    chrome = M("Chrome")
    T.cyl(0.011, 0.05, (0.42, -0.07, 0.52), chrome, seg=8, axis='x', bevel=0.002)
    T.tube([(0.432, -0.07, 0.52), (0.432, -0.04, 0.52), (0.432, -0.0, 0.52)], 0.008, (0, 0, 0), chrome, seg=8, smooth=0)
    T.part("valve", (0.432, -0.07, 0.52), (0, 1, 0), angle=120)
    T.cyl(0.022, 0.05, (0.432, -0.11, 0.52), M("PlasticWhite"), seg=16, axis='y', bevel=0.006, part="valve")
    for k in range(8):
        a = k * math.pi / 4
        T.box((0.004, 0.04, 0.004), (0.432 + 0.022 * math.cos(a), -0.11, 0.52 + 0.022 * math.sin(a)), M("PlasticLight"), bevel=0.001, part="valve")
    T.cyl(0.011, 0.04, (0.42, -0.07, 0.06), chrome, seg=8, axis='x', bevel=0.002)
    T.tube([(0.432, -0.07, 0.06), (0.432, -0.03, 0.06), (0.432, 0.0, 0.06)], 0.008, (0, 0, 0), chrome, seg=8, smooth=0)
    T.cyl(0.007, 0.012, (-0.39, -0.07, 0.566), chrome, seg=8, axis='x', bevel=0.002)             # bleed valve


@asset("air_freshener", "wc", "Automatic air freshener unit", dims=(0.085, 0.075, 0.20), tol=0.12, wall=True, collider="box", budget=2000,
       interact="sprays with a hiss at intervals (sound cue)", notes="z = 0 is the bottom edge; mount high, at 2.0 m")
def air_freshener():
    white = M("PlasticWhite")
    T.box((0.08, 0.01, 0.19), (0, -0.005, 0.10), M("PlasticGrey"), bevel=0.002)
    T.rbox((0.085, 0.062, 0.20), (0, -0.041, 0.10), white, radius=0.03, bevel=0.006, n=6)
    T.cyl(0.008, 0.006, (0, -0.072, 0.165), M("ScreenOff"), seg=10, axis='y', bevel=0.001)        # nozzle
    T.grille(0.04, 0.03, 4, (0, -0.0725, 0.125), M("PlasticLight"), depth=0.002)
    lab("wc_badge_fresh", 0.05, 0.025, (0, -0.0725, 0.07))
    T.box((0.005, 0.003, 0.005), (0.02, -0.0725, 0.035), M("LedGreen"), bevel=0)
    T.box((0.012, 0.003, 0.006), (-0.015, -0.0725, 0.035), M("PlasticGrey"), bevel=0.001)


@asset("coat_hook_wall", "wc", "Double coat hook, chrome", dims=(0.07, 0.055, 0.085), tol=0.2, wall=True, collider="none", budget=2000,
       notes="z = 0 is the bottom of the back plate; mount at 1.70 m (door or wall)")
def coat_hook_wall():
    chrome = M("Chrome")
    T.rbox((0.05, 0.005, 0.07), (0, -0.0025, 0.035), chrome, radius=0.012, bevel=0.0015)
    for z in (0.018, 0.052):
        T.cyl(0.004, 0.003, (0, -0.006, z), M("SteelDark"), seg=8, axis='y', bevel=0.001)
    for sx in (-1, 1):
        T.tube([(sx * 0.008, -0.005, 0.035), (sx * 0.018, -0.03, 0.03), (sx * 0.027, -0.045, 0.045), (sx * 0.03, -0.048, 0.072)], 0.0045, (0, 0, 0), chrome, seg=8)
        T.cyl(0.0065, 0.008, (sx * 0.03, -0.048, 0.078), chrome, seg=10, bevel=0.003)


@asset("floor_drain", "wc", "Floor drain with slotted stainless grate", dims=(0.15, 0.15, 0.012), tol=0.2, collider="none", budget=1200,
       notes="sits on the floor (4 mm proud frame); slots are real cut-outs over a dark sump")
def floor_drain():
    steel = M("SteelBrushed")
    T.frame((0.15, 0.15), 0.014, 0.008, (0, 0, 0.004), steel, bevel=0.002, rot=(90, 0, 0))
    T.box((0.124, 0.124, 0.002), (0, 0, 0.001), M("ScreenOff"), bevel=0)
    g = T.box((0.124, 0.124, 0.005), (0, 0, 0.0065), steel, bevel=0.001)
    for i in range(5):
        cut(g, T.cutter_box((0.09, 0.008, 0.02), (0, -0.04 + i * 0.02, 0.006)))
    for sx in (-1, 1):
        T.cyl(0.005, 0.002, (sx * 0.052, sx * 0.052, 0.0095), M("SteelDark"), seg=8, bevel=0.0005)
    T.box((0.008, 0.0015, 0.0006), (0.052, 0.052, 0.0107), M("ScreenOff"), bevel=0)


@asset("wc_ceiling_lamp", "wc", "Ceiling dome lamp with opal glass", dims=(0.32, 0.32, 0.105), tol=0.08, hang=True, collider="none", budget=2500,
       interact="light source (emissive opal dome; flicker)", notes="ceiling at z = 0; replaces the WCLamp lathe")
def wc_ceiling_lamp():
    T.lathe([(0, 0), (0.16, 0), (0.16, -0.022), (0.152, -0.03), (0, -0.03)], (0, 0, 0), M("PaintWhite"), seg=32)
    T.lathe([(0, -0.03), (0.146, -0.03), (0.14, -0.055), (0.11, -0.085), (0.06, -0.10), (0, -0.104)], (0, 0, 0), M.glow("WCLampOpal", (1.0, 0.92, 0.78)), seg=32)
    for k in range(3):
        a = k * 2.094 + 0.4
        T.box((0.012, 0.016, 0.014), (0.153 * math.cos(a), 0.153 * math.sin(a), -0.03), M("Chrome"), bevel=0.003, rot=(0, 0, math.degrees(a) + 90))
    # a dead fly inside the dome - the lamp has not been opened for years
    T.box((0.006, 0.004, 0.002), (0.05, -0.03, -0.097), M("ScreenOff"), bevel=0.001)
