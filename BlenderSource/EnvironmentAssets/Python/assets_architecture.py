"""
Reusable architectural details: doors and frames, windows, skirting, ceiling tiles, sockets and switches, radiators,
ceiling lamps, grilles, wall tiles, curtains and blinds, trunking, alarm point, thermostat, letterboxes, the flat's
entrance door. Category `architecture`, label atlas `Arch`.
"""
import math
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK

ATLAS = "Arch"
RED = (0.78, 0.08, 0.07)
G = (0.07, 0.30, 0.19)
GREY = (0.45, 0.45, 0.46)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, ATLAS)


def lab(lid, w, h, at, rot=(0, 0, 0), part="main"):
    m, r = LP.use(lid)
    return T.quad(w, h, at, m, r, rot=rot, part=part, name="label")


def screw(at, axis='y', r=0.004, part="main", mat="Chrome"):
    T.cyl(r, 0.003, at, M(mat), seg=8, axis=axis, bevel=0.001, part=part, name="screw")


# ================================================================================================ labels

def _tile_art(seed, stain):
    rng = np.random.default_rng(seed)
    el = [("fill", (0.90, 0.90, 0.87))]
    if stain:
        for cx, cy, rx, ry in ((0.62, 0.40, 0.30, 0.26), (0.38, 0.62, 0.20, 0.17), (0.74, 0.70, 0.13, 0.11)):
            el += [("ellipse", cx, cy, rx, ry, (0.66, 0.56, 0.36)), ("ellipse", cx, cy, rx * 0.93, ry * 0.93, (0.80, 0.74, 0.58)),
                   ("ellipse", cx + 0.01, cy, rx * 0.70, ry * 0.72, (0.74, 0.67, 0.48)), ("ellipse", cx + 0.01, cy, rx * 0.62, ry * 0.63, (0.84, 0.80, 0.68))]
    for k in range(230):
        x, y = rng.uniform(0.02, 0.98), rng.uniform(0.02, 0.98)
        if rng.random() < 0.3:
            a = rng.uniform(0, math.pi)
            ln = rng.uniform(0.01, 0.035)
            el.append(("line", x, y, x + ln * math.cos(a), y + ln * math.sin(a), 0.005, (0.55, 0.55, 0.52)))
        else:
            el.append(("circle", x, y, rng.uniform(0.002, 0.005), (0.50, 0.50, 0.47)))
    return el


L("arch_tile", 300, 300, _tile_art(1, False), 0.1)
L("arch_tile_stained", 300, 300, _tile_art(2, True), 0.1)
L("arch_fire_door", 300, 100, [("fill", RED), ("text", "BRANDSCHUTZTÜR", 0.5, 0.66, 0.26, WHITE, "black", "c", 0.9),
                               ("text", "geschlossen halten  ·  tenir fermée", 0.5, 0.24, 0.15, WHITE, "bold", "c", 0.9)])
L("arch_call_point", 200, 200, [("fill", (0.80, 0.06, 0.05)), ("rect", 0.14, 0.26, 0.72, 0.46, WHITE, 0.03), ("circle", 0.5, 0.49, 0.07, BLACK),
                                ("poly", [(0.22, 0.49), (0.34, 0.56), (0.34, 0.42)], BLACK), ("poly", [(0.78, 0.49), (0.66, 0.56), (0.66, 0.42)], BLACK),
                                ("text", "FEUER", 0.5, 0.86, 0.13, WHITE, "black", "c", 0.8), ("text", "Scheibe einschlagen", 0.5, 0.13, 0.075, WHITE, "bold", "c", 0.9)], 0.6)
_th = [("fill", (0.90, 0.89, 0.85)), ("circle", 0.5, 0.5, 0.47, (0.82, 0.81, 0.77))]
for _k in range(13):
    _a = math.radians(225 - _k * 22.5)
    _th.append(("line", 0.5 + 0.36 * math.cos(_a), 0.5 + 0.36 * math.sin(_a), 0.5 + 0.44 * math.cos(_a), 0.5 + 0.44 * math.sin(_a), 0.02 if _k % 2 == 0 else 0.01, BLACK))
    if _k % 4 == 0:
        _th.append(("text", str(10 + _k * 5 // 4 * 1), 0.5 + 0.27 * math.cos(_a), 0.5 + 0.27 * math.sin(_a), 0.07, BLACK, "bold", "c", 0.2))
_th.append(("text", "°C", 0.5, 0.22, 0.07, GREY, "bold", "c", 0.2))
L("arch_thermostat", 200, 200, _th, 0.4)
L("arch_no17", 160, 100, [("fill", (0.72, 0.56, 0.26)), ("rect", 0.04, 0.07, 0.92, 0.86, (0.80, 0.65, 0.32), 0.08), ("text", "17", 0.5, 0.5, 0.56, (0.10, 0.07, 0.03), "serif", "c", 0.7)], 0.7)
L("arch_bell", 140, 60, [("fill", (0.92, 0.91, 0.86)), ("text", "L. Arnold", 0.5, 0.5, 0.42, (0.10, 0.12, 0.35), "hand", "c", 0.9)], 0.2)
_NAMES = (("11", "Fam. Gisler", "regular"), ("12", "A. Odermatt", "serif"), ("13", "Zurfluh / Betschart", "regular"), ("14", "M. Camenzind", "hand"),
          ("15", "R. Inderbitzin", "regular"), ("16", "Hauswart  B. Schuler", "bold"), ("17", "L. Arnold", "hand"), ("18", "", "regular"))
for _n, _name, _font in _NAMES:
    L("arch_lb_" + _n, 260, 60, [("fill", (0.80, 0.80, 0.78)), ("rect", 0.02, 0.12, 0.22, 0.76, (0.08, 0.08, 0.09), 0.1), ("text", _n, 0.13, 0.5, 0.46, WHITE, "black", "c", 0.2),
                                 ("rect", 0.28, 0.12, 0.70, 0.76, (0.93, 0.92, 0.86) if _name else (0.70, 0.70, 0.68), 0.06),
                                 ("text", _name or " ", 0.63, 0.5, 0.36, (0.10, 0.12, 0.35) if _font == "hand" else BLACK, _font, "c", 0.64)], 0.4)
L("arch_no_ads", 160, 70, [("fill", (0.95, 0.85, 0.12)), ("text", "Bitte keine Werbung", 0.5, 0.66, 0.24, BLACK, "bold", "c", 0.92),
                           ("text", "Pas de publicité, merci", 0.5, 0.26, 0.18, BLACK, "regular", "c", 0.92)])
L("arch_flyer", 150, 200, [("fill", (0.90, 0.25, 0.10)), ("text", "PIZZA", 0.5, 0.80, 0.16, WHITE, "impact", "c", 0.9), ("text", "KURIER", 0.5, 0.60, 0.14, (1, 0.9, 0.2), "impact", "c", 0.9),
                           ("circle", 0.5, 0.30, 0.16, (0.95, 0.80, 0.35)), ("circle", 0.45, 0.33, 0.035, (0.7, 0.1, 0.08)), ("circle", 0.57, 0.26, 0.035, (0.7, 0.1, 0.08))])


# ================================================================================================ doors

def _frame_wood(w, h, d, mat):
    """Lined door frame with architraves on both faces; opening w x h, wall + lining depth d, centred on y = 0."""
    for sx in (-1, 1):
        T.box((0.05, d, h + 0.05), (sx * (w / 2 + 0.025), 0, (h + 0.05) / 2), mat, bevel=0.003, name="jamb")
        T.box((0.012, 0.016, h), (sx * (w / 2 - 0.006), -d / 2 + 0.05, h / 2), mat, bevel=0.003, name="stop")
        for sy in (-1, 1):
            T.box((0.07, 0.014, h + 0.045), (sx * (w / 2 + 0.04), sy * (d / 2 + 0.007), (h + 0.045) / 2), mat, bevel=0.005, seg=2, name="architrave")
    T.box((w, d, 0.05), (0, 0, h + 0.025), mat, bevel=0.003, name="head")
    T.box((w, 0.016, 0.012), (0, -d / 2 + 0.05, h - 0.006), mat, bevel=0.003, name="stop")
    for sy in (-1, 1):
        T.box((w + 0.15, 0.014, 0.07), (0, sy * (d / 2 + 0.007), h + 0.04), mat, bevel=0.005, seg=2, name="architrave")


def _lever(x, yface, z, sy, toward, part, mat, plate=False):
    """Lever handle on the face at yface that looks towards sy; the lever points to `toward` (the hinge side)."""
    if plate:
        T.box((0.042, 0.008, 0.23), (x, yface + sy * 0.004, z - 0.045), mat, bevel=0.003, part=part, name="handle_plate")
        T.cyl(0.009, 0.004, (x, yface + sy * 0.009, z - 0.115), M("Brass"), seg=10, axis='y', bevel=0.001, part=part, name="cylinder")
    else:
        T.cyl(0.026, 0.008, (x, yface + sy * 0.004, z), mat, seg=16, axis='y', bevel=0.002, part=part, name="rose")
        T.cyl(0.02, 0.006, (x, yface + sy * 0.003, z - 0.09), mat, seg=14, axis='y', bevel=0.002, part=part, name="key_rose")
        T.box((0.006, 0.002, 0.016), (x, yface + sy * 0.0065, z - 0.092), M("ScreenOff"), bevel=0, part=part, name="keyhole")
    T.cyl(0.009, 0.045, (x, yface + sy * 0.028, z), mat, seg=10, axis='y', bevel=0.002, part=part, name="neck")
    T.tube([(x, yface + sy * 0.05, z), (x + toward * 0.03, yface + sy * 0.052, z), (x + toward * 0.115, yface + sy * 0.048, z)], 0.009, (0, 0, 0), mat, seg=8, smooth=3,
           part=part, name="lever")


def _door_flat(w, h=2.0, d=0.15):
    white = M.paint("ArchDoorWhite", (0.84, 0.83, 0.79))
    _frame_wood(w, h, d, M.paint("ArchFrameWhite", (0.86, 0.85, 0.82)))
    yc = -d / 2 + 0.02
    p = "leaf"
    T.part(p, (-w / 2 + 0.002, -d / 2, 0), (0, 0, 1), angle=-100)
    T.box((w - 0.008, 0.04, h - 0.012), (0, yc, 0.007 + (h - 0.012) / 2), white, bevel=0.003, part=p, name="leaf")
    T.box((0.003, 0.022, 0.20), (w / 2 - 0.0045, yc, 1.0), M("SteelBrushed"), bevel=0.0005, part=p, name="lock_face")
    hx = w / 2 - 0.075
    for sy in (-1, 1):
        _lever(hx, yc + sy * 0.02, 1.05, sy, -1, p, M("Aluminium"))
    for z in (0.22, 1.05, 1.80):
        T.cyl(0.008, 0.09, (-w / 2 + 0.002, -d / 2 - 0.008, z), M("Chrome"), seg=10, bevel=0.002, part=p, name="hinge")
        T.box((0.03, 0.003, 0.085), (-w / 2 - 0.016, -d / 2 - 0.0015, z), M("Chrome"), bevel=0.001, name="hinge_leaf")
    T.collider((-(w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider(((w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider((0, 0, h + 0.025), (w + 0.1, d, 0.05))


_FLAT_NOTE = ("y = 0 is the wall centre (wall 0.12 thick); front (-Y) is the side the leaf swings to; hinge on the left seen from the front. "
              "Door component: hinge = part leaf, openAngle -100 (or mirror the asset for the other hand)")


@asset("door_interior_flat", "architecture", "Interior flush door 0.80 x 2.00 m with lined frame and lever handle", dims=(0.95, 0.23, 2.075), tol=0.06,
       collider="compound", budget=5000, interact="leaf swings 100 deg about the left hinge (part leaf)", notes=_FLAT_NOTE)
def door_interior_flat():
    _door_flat(0.80)


@asset("door_interior_flat_085", "architecture", "Interior flush door 0.85 x 2.00 m (flat: hall to main room)", dims=(1.00, 0.23, 2.075), tol=0.06,
       collider="compound", budget=5000, interact="leaf swings 100 deg (part leaf)", notes="width variant of door_interior_flat for RoomDoor, hinge (0.6, 0, 3); " + _FLAT_NOTE)
def door_interior_flat_085():
    _door_flat(0.85)


@asset("door_interior_flat_075", "architecture", "Interior flush door 0.75 x 2.00 m (flat: bathroom)", dims=(0.90, 0.23, 2.075), tol=0.06,
       collider="compound", budget=5000, interact="leaf swings 100 deg (part leaf)", notes="width variant of door_interior_flat for BathDoor, hinge (3.6, 0, 1.55); " + _FLAT_NOTE)
def door_interior_flat_075():
    _door_flat(0.75)


@asset("door_frame_only", "architecture", "Lined door frame 0.80 x 2.00 m without a leaf (open passage)", dims=(0.95, 0.178, 2.075), tol=0.06,
       collider="compound", budget=2500, notes="replaces PropKit.DoorFrame for passages without a door; wall 0.12 thick, y = 0 wall centre; scale X for other widths")
def door_frame_only():
    w, h, d = 0.80, 2.0, 0.15
    mat = M.paint("ArchFrameWhite", (0.86, 0.85, 0.82))
    _frame_wood(w, h, d, mat)
    for z in (0.22, 1.05, 1.80):
        T.box((0.003, 0.03, 0.085), (-w / 2 - 0.0005, -d / 2 + 0.02, z), mat, bevel=0.0005, name="old_hinge_recess")
    T.box((0.003, 0.022, 0.07), (w / 2 + 0.0005, -d / 2 + 0.02, 1.02), M("Brass"), bevel=0.0005, name="strike_plate")
    T.collider((-(w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider(((w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider((0, 0, h + 0.025), (w + 0.1, d, 0.05))


def _door_steel(w, h=2.1, d=0.18):
    """Steel corner frame + grey fire door with kick plates, plate handles and an overhead closer."""
    frame = M.paint("ArchSteelFrame", (0.20, 0.22, 0.24))
    grey = M.paint("ArchSteelDoor", (0.50, 0.53, 0.55))
    steel = M("SteelBrushed")
    for sx in (-1, 1):
        T.box((0.045, d, h + 0.045), (sx * (w / 2 + 0.0225), 0, (h + 0.045) / 2), frame, bevel=0.003, name="jamb")
        for sy in (-1, 1):
            T.box((0.06, 0.008, h + 0.05), (sx * (w / 2 + 0.03), sy * (d / 2 + 0.004), (h + 0.05) / 2), frame, bevel=0.002, name="flange")
        T.box((0.014, 0.02, h), (sx * (w / 2 - 0.007), -d / 2 + 0.065, h / 2), M("Rubber"), bevel=0.003, name="seal")
    T.box((w, d, 0.045), (0, 0, h + 0.0225), frame, bevel=0.003, name="head")
    for sy in (-1, 1):
        T.box((w + 0.12, 0.008, 0.06), (0, sy * (d / 2 + 0.004), h + 0.03), frame, bevel=0.002, name="flange")
    T.box((w, 0.02, 0.014), (0, -d / 2 + 0.065, h - 0.007), M("Rubber"), bevel=0.003, name="seal")
    yc = -d / 2 + 0.027
    p = "leaf"
    T.part(p, (-w / 2 + 0.002, -d / 2, 0), (0, 0, 1), angle=-100)
    T.box((w - 0.008, 0.052, h - 0.012), (0, yc, 0.007 + (h - 0.012) / 2), grey, bevel=0.003, part=p, name="leaf")
    hx = w / 2 - 0.08
    for sy in (-1, 1):
        yf = yc + sy * 0.026
        T.box((w - 0.07, 0.002, 0.20), (0, yf + sy * 0.001, 0.12), steel, bevel=0.0005, part=p, name="kick_plate")
        _lever(hx, yf, 1.05, sy, -1, p, steel, plate=True)
        for dx in (-1, 1):
            for z in (0.035, 0.205):
                screw((dx * (w / 2 - 0.06), yf + sy * 0.0025, z), part=p)
    T.box((0.004, 0.024, 0.24), (w / 2 - 0.0045, yc, 1.02), steel, bevel=0.0005, part=p, name="lock_face")
    for z in (0.25, 1.05, 1.85):
        T.cyl(0.011, 0.12, (-w / 2 + 0.002, -d / 2 - 0.011, z), M("SteelDark"), seg=10, bevel=0.002, part=p, name="hinge")
    T.box((0.30, 0.004, 0.10), (0, yc - 0.027, 1.62), M("PaintWhite"), bevel=0.001, part=p, name="sign_plate")
    lab("arch_fire_door", 0.29, 0.097, (0, yc - 0.0295, 1.62), part=p)
    # overhead closer on the back face, arm to the frame head
    T.box((0.26, 0.05, 0.065), (-w / 2 + 0.24, yc + 0.051, h - 0.09), M("Aluminium"), bevel=0.008, seg=2, part=p, name="closer")
    T.cyl(0.012, 0.02, (-w / 2 + 0.17, yc + 0.051, h - 0.05), M("SteelDark"), seg=10, bevel=0.002, part=p, name="closer_pivot")
    T.tube([(-w / 2 + 0.17, yc + 0.051, h - 0.038), (-w / 2 + 0.36, yc + 0.11, h - 0.034), (-w / 2 + 0.50, yc + 0.075, h - 0.03)], 0.007, (0, 0, 0), M("Aluminium"),
           seg=6, smooth=0, part=p, name="closer_arm")
    T.collider((-(w / 2 + 0.0225), 0, h / 2), (0.045, d, h))
    T.collider(((w / 2 + 0.0225), 0, h / 2), (0.045, d, h))
    T.collider((0, 0, h + 0.0225), (w + 0.09, d, 0.045))


_STEEL_NOTE = ("station back rooms (openings 2.1 m high, partition 0.15 thick, corridor wall 0.12): y = 0 wall centre, leaf swings to the front (-Y), hinge left; "
               "Door.openAngle -100, mirror for the other hand; the Unity sign plates (Lager, Personal, Büro, WC) go on the leaf at 1.62 m instead of the fire sign if wanted")


@asset("door_steel_fire", "architecture", "Steel fire door 1.00 x 2.10 m with steel frame, closer and kick plates", dims=(1.12, 0.248, 2.16), tol=0.06,
       collider="compound", budget=6000, maxmats=14, interact="leaf swings 100 deg about the left hinge (part leaf)",
       notes="replaces DetailedDoor for Door_Storage, Door_Staff, Door_Office; " + _STEEL_NOTE)
def door_steel_fire():
    _door_steel(1.0)


@asset("door_steel_fire_090", "architecture", "Steel fire door 0.90 x 2.10 m", dims=(1.02, 0.248, 2.16), tol=0.06, collider="compound", budget=6000, maxmats=14,
       interact="leaf swings 100 deg (part leaf)", notes="width variant for Door_StorageBack; " + _STEEL_NOTE)
def door_steel_fire_090():
    _door_steel(0.9)


@asset("door_steel_fire_080", "architecture", "Steel fire door 0.80 x 2.10 m", dims=(0.92, 0.248, 2.16), tol=0.06, collider="compound", budget=6000, maxmats=14,
       interact="leaf swings 100 deg (part leaf)", notes="width variant for Door_WC; " + _STEEL_NOTE)
def door_steel_fire_080():
    _door_steel(0.8)


L("arch_doormat", 300, 180, [("fill", (0.30, 0.22, 0.14)), ("rect", 0.04, 0.07, 0.92, 0.86, (0.36, 0.27, 0.17), 0.05), ("text", "Grüezi", 0.5, 0.5, 0.36, (0.14, 0.10, 0.06), "script", "c", 0.8)], 0.05)


@asset("entrance_door_apartment", "architecture", "Flat entrance door no. 17: veneered leaf, peephole, number plate, lock, deadbolt and chain",
       dims=(1.05, 0.242, 2.075), tol=0.06, collider="compound", budget=8000, maxmats=16,
       interact="leaf swings 95 deg into the flat about the left hinge (part leaf); chain = part chain (unhook: turn 80 deg)",
       notes="replaces FrontDoor + Peephole + DoorHandle + DoorLock + SecurityChain at (0.8, 0, 0) (opening 0.9 x 2.0): -Y is the stairwell side with "
             "the number 17, +Y the flat side with chain, deadbolt and handle -> rotate 180 deg so +Y points into the flat (+Z); SceneDoor stays on the leaf",
       story="the brass 17 hangs slightly crooked; a handwritten name strip under the bell")
def entrance_door_apartment():
    w, h, d = 0.90, 2.0, 0.15
    frame = M.paint("ArchFrameWhite", (0.86, 0.85, 0.82))
    _frame_wood(w, h, d, frame)
    T.box((w, d, 0.014), (0, 0, 0.007), M("WoodOak"), bevel=0.004, name="threshold")
    wood = M("LaminateBeech")
    yc = d / 2 - 0.0225
    p = "leaf"
    T.part(p, (-w / 2 + 0.002, d / 2, 0), (0, 0, 1), angle=95)
    T.box((w - 0.008, 0.045, h - 0.022), (0, yc, 0.017 + (h - 0.022) / 2), wood, bevel=0.003, part=p, name="leaf")
    yo, yi = yc - 0.0225, yc + 0.0225            # stairwell face, flat face
    T.frame((w - 0.20, 0.72), 0.02, 0.006, (0, yo - 0.002, 1.48), wood, bevel=0.002, part=p, name="moulding")
    T.frame((w - 0.20, 0.80), 0.02, 0.006, (0, yo - 0.002, 0.58), wood, bevel=0.002, part=p, name="moulding")
    # peephole
    T.cyl(0.014, 0.05, (0, yc, 1.52), M("Brass"), seg=14, axis='y', bevel=0.002, part=p, name="peephole")
    T.cyl(0.008, 0.052, (0, yc, 1.52), M("GlassDark"), seg=10, axis='y', bevel=0.001, part=p, name="peephole_lens")
    T.cyl(0.02, 0.005, (0, yi + 0.006, 1.535), M("Brass"), seg=12, axis='y', bevel=0.001, rot=(0, 30, 0), part=p, name="peephole_cover")
    # number plate, slightly crooked
    T.box((0.11, 0.004, 0.07), (0, yo - 0.002, 1.66), M("Brass"), bevel=0.002, rot=(0, 4, 0), part=p, name="number_plate")
    lab("arch_no17", 0.104, 0.065, (0, yo - 0.0045, 1.66), rot=(0, 4, 0), part=p)
    # handles: knob outside, lever inside, cylinder, deadbolt with thumb turn
    hx = w / 2 - 0.075
    T.box((0.045, 0.008, 0.24), (hx, yo - 0.004, 1.02), M("Brass"), bevel=0.003, part=p, name="plate_out")
    T.cyl(0.009, 0.04, (hx, yo - 0.026, 1.06), M("Brass"), seg=10, axis='y', bevel=0.002, part=p)
    T.lathe([(0, 0), (0.018, 0.0), (0.03, 0.012), (0.03, 0.025), (0.02, 0.034), (0, 0.036)], (hx, yo - 0.045, 1.06), M("Brass"), seg=16, rot=(90, 0, 0), part=p, name="knob")
    T.cyl(0.010, 0.006, (hx, yo - 0.009, 0.96), M("Chrome"), seg=10, axis='y', bevel=0.001, part=p, name="cylinder")
    _lever(hx, yi, 1.06, 1, -1, p, M("Brass"), plate=True)
    T.cyl(0.024, 0.008, (hx, yo - 0.004, 1.32), M("Chrome"), seg=14, axis='y', bevel=0.002, part=p, name="deadbolt_cylinder")
    T.box((0.07, 0.03, 0.11), (hx, yi + 0.015, 1.32), M("Brass"), bevel=0.006, part=p, name="deadbolt_case")
    T.box((0.012, 0.02, 0.04), (hx, yi + 0.04, 1.32), M("Brass"), bevel=0.004, part=p, name="thumb_turn")
    for z in (0.22, 1.05, 1.80):
        T.cyl(0.009, 0.10, (-w / 2 + 0.002, d / 2 + 0.009, z), M("Brass"), seg=10, bevel=0.002, part=p, name="hinge")
    T.box((w - 0.03, 0.012, 0.02), (0, yi + 0.006, 0.03), M("Rubber"), bevel=0.003, part=p, name="draught_strip")
    # security chain: slide rail on the leaf, anchor on the frame, chain part hooked across
    T.box((0.14, 0.008, 0.028), (hx - 0.07, yi + 0.004, 1.48), M("Brass"), bevel=0.003, part=p, name="chain_rail")
    T.box((0.10, 0.004, 0.008), (hx - 0.07, yi + 0.009, 1.48), M("ScreenOff"), bevel=0.001, part=p, name="chain_slot")
    T.box((0.03, 0.012, 0.045), (w / 2 + 0.04, d / 2 + 0.02, 1.48), M("Brass"), bevel=0.004, name="chain_anchor")
    T.part("chain", (w / 2 + 0.04, d / 2 + 0.03, 1.47), (0, 1, 0), angle=-80)
    n = 9
    for k in range(n):
        t = k / (n - 1)
        x = w / 2 + 0.035 - t * 0.15
        z = 1.47 - 0.03 * math.sin(math.pi * t)
        T.torus(0.008, 0.0022, (x, d / 2 + 0.03 - t * 0.012, z), M("Chrome"), seg=8, rseg=4, rot=(90, 0, 0) if k % 2 else (0, 0, 0),
                part="chain", name="link")
    T.cyl(0.008, 0.012, (w / 2 - 0.115, yi + 0.014, 1.47), M("Brass"), seg=10, axis='y', bevel=0.002, part="chain", name="chain_knob")
    # bell push with name strip on the stairwell side of the frame
    T.box((0.05, 0.012, 0.095), (w / 2 + 0.042, -d / 2 - 0.02, 1.25), M("PlasticWhite"), bevel=0.004, name="bell")
    T.cyl(0.012, 0.006, (w / 2 + 0.042, -d / 2 - 0.028, 1.27), M("Brass"), seg=12, axis='y', bevel=0.002, name="bell_button")
    lab("arch_bell", 0.042, 0.018, (w / 2 + 0.042, -d / 2 - 0.0265, 1.225))
    T.collider((-(w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider(((w / 2 + 0.025), 0, h / 2), (0.05, d, h))
    T.collider((0, 0, h + 0.025), (w + 0.1, d, 0.05))


# ================================================================================================ windows

def _window(w, h=1.3):
    """Two-light PVC window: left light fixed, right sash opens into the room (-Y). z = 0 is the underside of the inner sill board."""
    pvc = M("PlasticWhite")
    z0 = 0.03
    zc = z0 + h / 2
    T.frame((w, h), 0.055, 0.07, (0, 0, zc), pvc, bevel=0.004, name="frame")
    T.box((0.06, 0.07, h - 0.11), (0, 0, zc), pvc, bevel=0.004, name="mullion")
    lw = w / 2 - 0.085
    lh = h - 0.11
    # fixed light on the left
    T.box((lw, 0.024, lh), (-(w / 4 + 0.0125), 0.005, zc), M("GlassClear"), bevel=0, name="glass")
    T.frame((lw + 0.004, lh + 0.004), 0.018, 0.02, (-(w / 4 + 0.0125), -0.022, zc), pvc, bevel=0.004, name="glazing_bead")
    # opening sash on the right, hinged on the right jamb
    p = "sash"
    cx = w / 4 + 0.0125
    T.part(p, (w / 2 - 0.05, -0.04, zc), (0, 0, 1), angle=95)
    T.frame((lw + 0.03, lh + 0.03), 0.06, 0.06, (cx, -0.03, zc), pvc, bevel=0.005, part=p, name="sash_frame")
    T.box((lw - 0.085, 0.024, lh - 0.085), (cx, -0.025, zc), M("GlassClear"), bevel=0, part=p, name="sash_glass")
    T.frame((lw - 0.085, lh - 0.085), 0.012, 0.012, (cx, -0.055, zc), M("RubberGrey"), bevel=0.002, part=p, name="sash_gasket")
    hx = cx - (lw + 0.03) / 2 + 0.03
    T.box((0.03, 0.012, 0.075), (hx, -0.066, zc), M("PlasticWhite"), bevel=0.004, part=p, name="handle_base")
    T.cyl(0.008, 0.03, (hx, -0.085, zc + 0.012), M("Aluminium"), seg=8, axis='y', bevel=0.002, part=p, name="handle_neck")
    T.box((0.02, 0.016, 0.125), (hx, -0.10, zc - 0.04), M("Aluminium"), bevel=0.006, seg=2, part=p, name="handle")
    for z in (z0 + 0.16, z0 + h - 0.16):
        T.cyl(0.008, 0.07, (w / 2 - 0.05, -0.068, z), pvc, seg=8, bevel=0.002, name="hinge")
    # inner sill board, outer weather sill, drainage caps
    T.box((w + 0.14, 0.21, 0.03), (0, -0.14, 0.015), M.paint("ArchSillWhite", (0.88, 0.87, 0.84)), bevel=0.008, seg=2, name="sill_board")
    T.box((w + 0.06, 0.14, 0.006), (0, 0.10, 0.012), M("Aluminium"), bevel=0.002, rot=(-7, 0, 0), name="weather_sill")
    for x in (-w / 4, w / 4):
        T.box((0.03, 0.006, 0.008), (x, 0.037, z0 + 0.02), M("PlasticLight"), bevel=0.002, name="drain_cap")
    T.collider((0, 0, zc), (w, 0.07, h))
    T.collider((0, -0.14, 0.015), (w + 0.14, 0.21, 0.03))


_WIN_NOTE = ("front (-Y) is the room; y = 0 is the frame centre (set it 3 cm behind the inner wall face); z = 0 is the underside of the sill board, "
             "the frame fills an opening from z = 0.03 upward; sash handle on the meeting stile")


@asset("window_casement", "architecture", "PVC window 1.20 x 1.30 m: fixed light, opening sash, sill board, handle", dims=(1.34, 0.42, 1.33), tol=0.07,
       collider="compound", budget=5000, interact="right sash opens 95 deg into the room (part sash, hinge on the right jamb)", notes=_WIN_NOTE)
def window_casement():
    _window(1.2)


@asset("window_casement_180", "architecture", "PVC window 1.80 x 1.30 m (the flat's main window)", dims=(1.94, 0.42, 1.33), tol=0.07, collider="compound",
       budget=5000, interact="right sash opens 95 deg into the room (part sash)",
       notes="replaces Window_Glass, FrameMid/Top/Bot, Handle and Sill of the flat (opening x 2.3..4.1, y 0.85..2.15, wall z = 7): place at (3.2, 0.82, 6.97) "
             "rotated so -Y points to -Z; keep the rain quad outside. " + _WIN_NOTE)
def window_casement_180():
    _window(1.8)


# ================================================================================================ skirting, tiles, trunking, strips

_SKIRT = [(-0.015, 0.0), (0.0, 0.0), (0.0, 0.08), (-0.005, 0.08), (-0.011, 0.077), (-0.015, 0.068)]


@asset("skirting_board", "architecture", "Skirting board, oak, 1 m piece", dims=(1.0, 0.017, 0.08), wall=True, tol=0.15, collider="none", budget=600,
       notes="replaces PropKit.Skirting (0.015 x 0.08): wall face at y = 0, floor at z = 0; butt pieces, scale X for the remainder, skirting_corner in room corners")
def skirting_board():
    oak = M("WoodOak")
    T.extrude(_SKIRT, 1.0, (0, 0, 0), oak, bevel=0.0015, seg=1, rot=(0, 0, 90), name="board")
    T.box((1.0, 0.004, 0.004), (0, -0.002, 0.081), M.paint("ArchCaulk", (0.80, 0.79, 0.75)), bevel=0.001, name="caulk")
    for x in (-0.38, 0.05, 0.41):
        T.cyl(0.0025, 0.002, (x, -0.0152, 0.045), M("WoodWalnut"), seg=6, axis='y', bevel=0, name="nail_filler")


@asset("skirting_corner", "architecture", "Skirting board inner corner piece (two 0.25 m legs)", dims=(0.25, 0.25, 0.08), wall=True, tol=0.15, collider="none",
       budget=600, notes="inner room corner: walls at y = 0 and x = +0.125 (corner at the +X end); legs run to -X and -Y")
def skirting_corner():
    oak = M("WoodOak")
    T.extrude(_SKIRT, 0.25, (0, 0, 0), oak, bevel=0.0015, seg=1, rot=(0, 0, 90), name="leg_a")
    T.extrude(_SKIRT, 0.235, (0.125, -0.1325, 0), oak, bevel=0.0015, seg=1, name="leg_b")
    T.box((0.004, 0.004, 0.08), (0.109, -0.016, 0.04), M.paint("ArchCaulk", (0.80, 0.79, 0.75)), bevel=0.001, name="corner_caulk")
    T.box((0.25, 0.004, 0.004), (0, -0.002, 0.081), M.paint("ArchCaulk", (0.80, 0.79, 0.75)), bevel=0.001, name="caulk")


def _ceiling_tile(lid):
    grid = M.paint("ArchGridWhite", (0.84, 0.84, 0.82))
    T.box((0.576, 0.576, 0.015), (0, 0, -0.0075), M.paint("ArchTileBack", (0.80, 0.78, 0.72), rough=0.95), bevel=0.002, name="tile")
    lab(lid, 0.574, 0.574, (0, 0, -0.0153), rot=(90, 0, 0))
    # T-grid: half a bar on every side, so neighbouring tiles complete the 24 mm grid
    for sx in (-1, 1):
        T.box((0.012, 0.60, 0.004), (sx * 0.294, 0, -0.020), grid, bevel=0.001, seg=1, name="grid_flange")
        T.box((0.003, 0.60, 0.022), (sx * 0.2985, 0, -0.011), grid, bevel=0, name="grid_web")
    for sy in (-1, 1):
        T.box((0.576, 0.012, 0.004), (0, sy * 0.294, -0.020), grid, bevel=0.001, seg=1, name="grid_flange")
        T.box((0.576, 0.003, 0.022), (0, sy * 0.2985, -0.011), grid, bevel=0, name="grid_web")
    T.box((0.596, 0.596, 0.002), (0, 0, -0.001), M.paint("ArchTileBack", (0.80, 0.78, 0.72), rough=0.95), bevel=0, name="top")


@asset("ceiling_tile", "architecture", "Suspended ceiling tile 0.6 x 0.6 m with T-grid", dims=(0.60, 0.60, 0.022), hang=True, tol=0.15, collider="none", budget=600,
       notes="tile the shop ceiling (16 x 11 m at y 3.2) on a 0.6 m raster instead of the textured slab; z = 0 is the top; the visible face is 2 cm lower")
def ceiling_tile():
    _ceiling_tile("arch_tile")


@asset("ceiling_tile_stained", "architecture", "Suspended ceiling tile with water stains", dims=(0.60, 0.60, 0.022), hang=True, tol=0.15, collider="none",
       budget=600, notes="variant of ceiling_tile: a few over the storage room, the WC and under the flickering light",
       story="the roof has leaked here more than once")
def ceiling_tile_stained():
    _ceiling_tile("arch_tile_stained")


@asset("wall_tile_panel", "architecture", "Ceramic wall tiles, 1 x 1 m panel of 15 cm tiles with grout", dims=(1.0, 0.012, 1.0), wall=True, tol=0.3, collider="none",
       budget=4000, notes="bathroom / WC / kitchen splashback; z = 0 bottom edge; one chipped tile and one replaced in a slightly different white",
       story="one tile was replaced with the wrong shade")
def wall_tile_panel():
    T.box((1.0, 0.006, 1.0), (0, -0.003, 0.5), M.paint("ArchGrout", (0.55, 0.54, 0.51), rough=0.9), bevel=0, name="grout")
    white = M("Ceramic")
    other = M.gloss("ArchTileOther", (0.84, 0.86, 0.84))
    n = 6
    s = 1.0 / n
    for i in range(n):
        for j in range(n):
            m = other if (i, j) == (4, 2) else white
            if (i, j) == (1, 4):
                T.extrude([(-s / 2 + 0.002, -s / 2 + 0.002), (s / 2 - 0.002, -s / 2 + 0.002), (s / 2 - 0.002, s / 2 - 0.03), (s / 2 - 0.045, s / 2 - 0.002), (-s / 2 + 0.002, s / 2 - 0.002)],
                          0.006, (-0.5 + (i + 0.5) * s, -0.008, (j + 0.5) * s), m, bevel=0.0015, seg=1, name="tile_chipped")
            else:
                T.box((s - 0.004, 0.006, s - 0.004), (-0.5 + (i + 0.5) * s, -0.008, (j + 0.5) * s), m, bevel=0.0015, seg=1, name="tile")


@asset("threshold_strip", "architecture", "Aluminium threshold / floor transition strip 0.9 m", dims=(0.90, 0.04, 0.007), tol=0.4, collider="none", budget=1200,
       notes="under every interior door between two floor coverings; scale X to the door width")
def threshold_strip():
    alu = M("Aluminium")
    prof = [(-0.02, 0.0), (0.02, 0.0), (0.019, 0.002), (0.008, 0.0062), (-0.008, 0.0062), (-0.019, 0.002)]
    T.extrude(prof, 0.90, (0, 0, 0), alu, bevel=0.0006, seg=1, rot=(0, 0, 90), name="strip")
    for y in (-0.005, 0.0, 0.005):
        T.box((0.89, 0.0015, 0.0008), (0, y, 0.0064), M("SteelDark"), bevel=0, name="groove")
    for x in (-0.38, -0.19, 0.0, 0.19, 0.38):
        T.cyl(0.004, 0.0012, (x, 0.0125, 0.0046), M("Brass"), seg=8, bevel=0, rot=(-20, 0, 0), name="screw")


@asset("cable_trunking", "architecture", "PVC cable trunking, 1 m piece with joint cover and cable outlet", dims=(1.0, 0.03, 0.062), wall=True, tol=0.3,
       collider="none", budget=1500, notes="surface wiring in the back rooms and the flat's hall; z = 0 is the bottom edge of the trunking; cable_trunking_corner at turns")
def cable_trunking():
    pvc = M("PlasticWhite")
    T.box((1.0, 0.016, 0.04), (0, -0.008, 0.02), pvc, bevel=0.002, name="base")
    T.box((1.0, 0.006, 0.034), (0, -0.018, 0.02), M("PlasticGlossWhite"), bevel=0.002, name="lid")
    T.box((0.05, 0.024, 0.046), (0.30, -0.012, 0.02), pvc, bevel=0.003, name="joint_cover")
    for x in (-0.4, 0.05):
        screw((x, -0.0215, 0.02), r=0.003, mat="SteelDark")
    T.box((0.03, 0.018, 0.016), (-0.2, -0.011, 0.047), pvc, bevel=0.003, name="outlet")
    T.tube([(-0.2, -0.012, 0.05), (-0.2, -0.014, 0.058), (-0.19, -0.02, 0.06)], 0.0035, (0, 0, 0), M("PlasticLight"), seg=6, name="cable_stub")


@asset("cable_trunking_corner", "architecture", "PVC cable trunking, flat 90 degree corner", dims=(0.14, 0.03, 0.14), wall=True, tol=0.3, collider="none",
       budget=800, notes="joins a horizontal run arriving from -X (at z 0 .. 0.04) to a vertical run going up")
def cable_trunking_corner():
    pvc = M("PlasticWhite")
    T.box((0.10, 0.016, 0.04), (-0.02, -0.008, 0.02), pvc, bevel=0.002, name="leg_h")
    T.box((0.04, 0.016, 0.10), (0.05, -0.008, 0.09), pvc, bevel=0.002, name="leg_v")
    T.box((0.10, 0.006, 0.034), (-0.02, -0.018, 0.02), M("PlasticGlossWhite"), bevel=0.002, name="lid_h")
    T.box((0.034, 0.006, 0.10), (0.05, -0.018, 0.09), M("PlasticGlossWhite"), bevel=0.002, name="lid_v")
    T.box((0.058, 0.026, 0.058), (0.045, -0.013, 0.025), pvc, bevel=0.006, seg=2, name="corner_cover")


# ================================================================================================ electrical and small wall devices

def _plate(size=0.086, part="main"):
    T.rbox((size, 0.004, size), (0, -0.002, size / 2), M("PlasticLight"), radius=0.006, bevel=0.0004, part=part, name="wall_frame", n=3)
    T.rbox((size - 0.006, 0.009, size - 0.006), (0, -0.0075, size / 2), M("PlasticWhite"), radius=0.008, bevel=0.0008, part=part, name="plate", n=3)


@asset("wall_socket_t13", "architecture", "Swiss wall socket, type 13 style, three round pins", dims=(0.086, 0.018, 0.086), wall=True, tol=0.25, collider="none",
       budget=2000, notes="replaces PropKit.Socket (per gang): mount at 0.26 m (z = 0 bottom edge), kitchen splashback at 1.06 m; place side by side for 2 / 3 gangs")
def wall_socket_t13():
    _plate()
    c = 0.043
    hexa = [(0.023 * math.cos(math.radians(a)), 0.023 * math.sin(math.radians(a))) for a in range(0, 360, 60)]
    T.extrude(hexa, 0.004, (0, -0.013, c), M("PlasticWhite"), bevel=0.0008, seg=1, name="collar")
    T.extrude([(x * 0.84, z * 0.84) for x, z in hexa], 0.004, (0, -0.0125, c), M("PlasticLight"), bevel=0.0005, seg=1, name="recess")
    for dx, dz in ((-0.0095, 0.0), (0.0095, 0.0), (0.0, -0.005)):
        T.cyl(0.0026, 0.004, (dx, -0.0135, c + dz), M("ScreenOff"), seg=8, axis='y', bevel=0, name="pin_hole")
    T.box((0.012, 0.001, 0.004), (0.026, -0.0122, 0.012), M("PlasticLight"), bevel=0, name="maker_mark")


@asset("light_switch", "architecture", "Rocker light switch", dims=(0.086, 0.02, 0.086), wall=True, tol=0.25, collider="box", budget=2000,
       interact="rocker tilts 7 deg (part rocker); LightSwitch target", notes="replaces MakeSwitch plates (0.08 square): mount at 1.06 m (z = 0 bottom edge)")
def light_switch():
    _plate()
    c = 0.043
    T.box((0.056, 0.004, 0.056), (0, -0.012, c), M("PlasticLight"), bevel=0.001, name="rocker_well")
    T.part("rocker", (0, -0.012, c), (1, 0, 0), angle=7)
    T.box((0.052, 0.007, 0.052), (0, -0.0155, c), M("PlasticWhite"), bevel=0.003, seg=2, rot=(-3.5, 0, 0), part="rocker", name="rocker")
    T.box((0.010, 0.001, 0.003), (0, -0.0196, c + 0.017), M.glow("ArchSwitchGlow", (1.0, 0.45, 0.15)), bevel=0, rot=(-3.5, 0, 0), part="rocker", name="locator_lamp")


@asset("fire_alarm_call_point", "architecture", "Manual fire alarm call point", dims=(0.095, 0.05, 0.095), wall=True, tol=0.25, collider="box", budget=1500,
       interact="examine / press (story trigger)", notes="new: corridor by the staff door (7.9, 1.35, -14.6) and beside the shop entrance inside; z = 0 bottom edge, mount at 1.35 m")
def fire_alarm_call_point():
    red = M.plastic("ArchCallRed", (0.72, 0.06, 0.05), rough=0.35)
    T.rbox((0.095, 0.04, 0.095), (0, -0.02, 0.0475), red, radius=0.01, bevel=0.001, name="body", n=3)
    T.rbox((0.085, 0.008, 0.085), (0, -0.042, 0.0475), red, radius=0.01, bevel=0.001, name="bezel", n=3)
    lab("arch_call_point", 0.078, 0.078, (0, -0.0465, 0.0475))
    T.box((0.06, 0.002, 0.04), (0, -0.0475, 0.0465), M("ClearPlastic"), bevel=0, name="break_glass")
    T.cyl(0.004, 0.003, (0, -0.0465, 0.008), M("ScreenOff"), seg=8, axis='y', bevel=0, name="test_key")
    T.box((0.006, 0.003, 0.006), (0.034, -0.0465, 0.086), M("LedRed"), bevel=0.001, name="led")


@asset("thermostat_wall", "architecture", "Room thermostat with dial", dims=(0.085, 0.036, 0.085), wall=True, tol=0.25, collider="box", budget=2000,
       interact="dial turns (part dial, 270 deg)", notes="new: flat main room beside Switch_Main (1.75, 1.4, 3.07) and station office; z = 0 bottom edge, mount at 1.4 m",
       story="yellowed plastic; set to 17 degrees to save money")
def thermostat_wall():
    cream = M.plastic("ArchOldPlastic", (0.80, 0.77, 0.66), rough=0.5)
    T.rbox((0.085, 0.022, 0.085), (0, -0.011, 0.0425), cream, radius=0.012, bevel=0.001, name="body", n=3)
    for i in range(5):
        T.box((0.006, 0.014, 0.002), (-0.02 + i * 0.01, -0.011, 0.0852), M("ScreenOff"), bevel=0, name="vent")
    lab("arch_thermostat", 0.066, 0.066, (0, -0.0224, 0.0425))
    T.part("dial", (0, -0.022, 0.0425), (0, 1, 0), angle=270)
    T.cyl(0.021, 0.012, (0, -0.028, 0.0425), cream, seg=24, axis='y', bevel=0.003, part="dial", name="dial")
    T.box((0.003, 0.002, 0.016), (0, -0.0345, 0.052), M("PlasticRed"), bevel=0, part="dial", name="pointer")
    for k in range(12):
        a = 2 * math.pi * k / 12
        T.box((0.003, 0.010, 0.003), (0.0215 * math.cos(a), -0.028, 0.0425 + 0.0215 * math.sin(a)), cream, bevel=0.001, seg=1, part="dial", name="grip")


@asset("vent_grille", "architecture", "Ventilation grille with louvres and dust", dims=(0.26, 0.022, 0.26), wall=True, tol=0.2, collider="none", budget=2500,
       notes="new: bathroom (5.9, 2.1, 1.5), WC, storage room and office, high on the wall; z = 0 bottom edge, mount at 2.1 m; also fits a ceiling (rotate)")
def vent_grille():
    white = M.paint("ArchVentWhite", (0.82, 0.81, 0.77))
    T.box((0.20, 0.004, 0.20), (0, -0.002, 0.13), M("ScreenOff"), bevel=0, name="duct")
    T.frame((0.26, 0.26), 0.032, 0.014, (0, -0.007, 0.13), white, bevel=0.004, name="frame")
    T.grille(0.20, 0.20, 9, (0, -0.012, 0.13), white, depth=0.018, tilt=35, name="louvre")
    T.box((0.006, 0.014, 0.20), (0, -0.011, 0.13), white, bevel=0.001, name="centre_bar")
    for sx in (-0.113, 0.113):
        for z in (0.017, 0.243):
            screw((sx, -0.0145, z), r=0.004, mat="SteelDark")
    dust = M.paint("ArchDust", (0.30, 0.29, 0.27), rough=1.0)
    for i in range(4):
        T.box((0.19, 0.003, 0.004), (0, -0.0205, 0.052 + i * 0.044), dust, bevel=0.001, seg=1, name="dust")


# ================================================================================================ radiators

def _radiator(Lr):
    white = M("EnamelWhite")
    z0, h = 0.07, 0.55
    zc = z0 + h / 2
    T.box((Lr, 0.012, h), (0, -0.040, zc), white, bevel=0.004, name="back_panel")
    T.box((Lr, 0.012, h), (0, -0.098, zc), white, bevel=0.004, name="front_panel")
    T.box((Lr - 0.03, 0.044, h - 0.06), (0, -0.069, zc - 0.01), M.paint("ArchRadiatorFins", (0.55, 0.55, 0.53)), bevel=0.002, name="fins")
    n = int(Lr / 0.0333)
    for i in range(n):
        x = -Lr / 2 + (i + 0.5) * Lr / n
        T.box((0.016, 0.005, h - 0.05), (x, -0.105, zc), white, bevel=0.002, seg=1, name="rib")
    for sx in (-1, 1):
        T.box((0.008, 0.074, h), (sx * (Lr / 2 + 0.002), -0.069, zc), white, bevel=0.003, name="side_cap")
    T.frame((Lr, 0.07), 0.01, 0.008, (0, -0.069, z0 + h + 0.002), white, bevel=0.002, rot=(90, 0, 0), name="top_frame")
    T.grille(Lr - 0.02, 0.05, int(Lr / 0.022), (0, -0.069, z0 + h + 0.002), white, depth=0.006, vertical=True, rot=(90, 0, 0), name="top_grille")
    for x in (-Lr / 2 + 0.15, Lr / 2 - 0.15):
        T.box((0.03, 0.036, 0.09), (x, -0.018, z0 + h - 0.10), M("SteelDark"), bevel=0.003, name="bracket")
        T.box((0.03, 0.036, 0.05), (x, -0.018, z0 + 0.08), M("SteelDark"), bevel=0.003, name="bracket")
    # thermostatic valve (top right), lockshield (bottom left), pipes to the floor
    vx = Lr / 2 + 0.035
    vz = z0 + h - 0.05
    chrome = M("Chrome")
    T.cyl(0.011, 0.04, (Lr / 2 + 0.018, -0.069, vz), chrome, seg=10, axis='x', bevel=0.002, name="tail")
    T.cyl(0.016, 0.034, (vx, -0.069, vz), chrome, seg=12, bevel=0.003, name="valve_body")
    T.lathe([(0, 0), (0.017, 0.0), (0.021, 0.006), (0.024, 0.05), (0.021, 0.064), (0, 0.066)], (vx + 0.012, -0.069, vz), M("PlasticWhite"), seg=16, rot=(0, 90, 0), name="thermo_head")
    for k in range(10):
        a = 2 * math.pi * k / 10
        T.box((0.04, 0.003, 0.003), (vx + 0.045, -0.069 + 0.0235 * math.cos(a), vz + 0.0235 * math.sin(a)), M("PlasticWhite"), bevel=0.001, seg=1, rot=(math.degrees(a), 0, 0), name="head_rib")
    T.cyl(0.0075, vz - 0.016, (vx, -0.069, (vz - 0.016) / 2), M.paint("ArchPipeWhite", (0.84, 0.83, 0.79)), seg=10, bevel=0.001, name="flow_pipe")
    lx = -Lr / 2 - 0.03
    lz = z0 + 0.05
    T.cyl(0.011, 0.04, (-Lr / 2 - 0.016, -0.069, lz), chrome, seg=10, axis='x', bevel=0.002, name="tail")
    T.cyl(0.014, 0.03, (lx, -0.069, lz), chrome, seg=12, bevel=0.003, name="lockshield")
    T.cyl(0.011, 0.016, (lx, -0.069, lz + 0.022), M("PlasticWhite"), seg=10, bevel=0.003, name="lockshield_cap")
    T.cyl(0.0075, lz - 0.014, (lx, -0.069, (lz - 0.014) / 2), M.paint("ArchPipeWhite", (0.84, 0.83, 0.79)), seg=10, bevel=0.001, name="return_pipe")
    for x in (vx, lx):
        T.cyl(0.02, 0.006, (x, -0.069, 0.003), M("PlasticWhite"), seg=14, bevel=0.002, name="floor_rose")
    T.cyl(0.006, 0.012, (-Lr / 2 - 0.008, -0.069, z0 + h - 0.04), chrome, seg=8, axis='x', bevel=0.002, name="bleed_valve")


_RAD_NOTE = "wall face at y = 0, floor at z = 0 (panel from 0.07 to 0.62); thermostatic valve on the right (+X); box collider"


@asset("radiator_panel", "architecture", "Panel radiator 1.0 m with thermostatic valve and pipes", dims=(1.14, 0.108, 0.63), wall=True, tol=0.08, collider="box",
       budget=7000, notes="replaces PropKit.Radiator(length 1.0); " + _RAD_NOTE)
def radiator_panel():
    _radiator(1.0)


@asset("radiator_panel_140", "architecture", "Panel radiator 1.4 m (under the flat's window)", dims=(1.54, 0.108, 0.63), wall=True, tol=0.08, collider="box",
       budget=9000, notes="replaces PropKit.Radiator((3.2, 0.08, 6.86), length 1.4) under the main-room window; " + _RAD_NOTE)
def radiator_panel_140():
    _radiator(1.4)


# ================================================================================================ ceiling lamps

def _rose(cord_to, sag=0.0, mat="PlasticWhite"):
    T.lathe([(0, 0), (0.045, 0), (0.045, -0.008), (0.03, -0.03), (0.012, -0.036), (0, -0.036)], (0, 0, 0), M(mat), seg=18, name="ceiling_rose")
    T.tube([(0, 0, -0.034), (sag * 0.4, 0, cord_to * 0.35), (sag, 0, cord_to * 0.7), (sag * 0.3, 0, cord_to)], 0.003, (0, 0, 0), M("PlasticLight" if mat == "PlasticWhite" else "Rubber"),
           seg=6, smooth=5, name="cord")


@asset("pendant_lamp", "architecture", "Pendant ceiling lamp: cord, metal shade, bulb", dims=(0.38, 0.38, 0.72), hang=True, tol=0.08, collider="none", budget=4000,
       notes="replaces CeilingCord + Bulb_Main at (3, 2.45, 5): ceiling at z = 0, bulb centre at z = -0.60 (put Light_Main there); shade opening 0.38 m",
       story="the shade is dented and hangs a little off centre")
def pendant_lamp():
    _rose(-0.44, 0.0)
    T.cyl(0.021, 0.06, (0, 0, -0.47), M("Brass"), seg=14, bevel=0.004, name="lamp_holder")
    T.cyl(0.026, 0.012, (0, 0, -0.495), M("Brass"), seg=14, bevel=0.003, name="shade_ring")
    enamel = M.paint("ArchShadeGreen", (0.10, 0.22, 0.17), rough=0.3)
    prof = [(0.028, -0.485), (0.06, -0.50), (0.15, -0.60), (0.185, -0.685), (0.19, -0.70), (0.186, -0.702), (0.18, -0.686), (0.146, -0.604), (0.058, -0.506), (0.028, -0.492), (0.028, -0.485)]
    T.lathe(prof, (0, 0, 0), enamel, seg=28, rot=(0, 2.5, 0), name="shade")
    T.lathe([(0.027, -0.493), (0.057, -0.5075), (0.145, -0.6055), (0.179, -0.6875)], (0, 0, 0), M("EnamelWhite"), seg=28, rot=(0, 2.5, 0), name="shade_inside")
    T.lathe([(0, -0.50), (0.014, -0.505), (0.016, -0.53), (0.03, -0.575), (0.031, -0.60), (0.022, -0.625), (0, -0.635)], (0, 0, 0), M("LightWarm"), seg=16, name="bulb")


@asset("bare_bulb_cord", "architecture", "Bare bulb on a cord", dims=(0.09, 0.09, 0.52), hang=True, tol=0.3, collider="none", budget=2500,
       notes="replaces BulbCord + BareBulb (storage room (-2.7, 3.2, -16)) and Socket_Hall + Bulb_Hall (flat hall): ceiling at z = 0, bulb centre at z = -0.455; "
             "name the bulb renderer 'BareBulb' for the power-cut rig",
       story="nobody ever fitted a proper lamp here")
def bare_bulb_cord():
    T.lathe([(0, 0), (0.045, 0), (0.045, -0.008), (0.03, -0.03), (0.012, -0.036), (0, -0.036)], (0, 0, 0), M("PlasticWhite"), seg=18, name="ceiling_rose")
    T.tube([(0, 0, -0.034), (0.006, 0, -0.14), (-0.004, 0.003, -0.25), (0.0, 0, -0.34)], 0.003, (0, 0, 0), M("Rubber"), seg=6, smooth=5, name="cord")
    T.lathe([(0, -0.335), (0.012, -0.34), (0.019, -0.352), (0.019, -0.395), (0.017, -0.40), (0, -0.40)], (0, 0, 0), M("PlasticBlack"), seg=14, name="lamp_holder")
    for z in (-0.365, -0.378):
        T.torus(0.0195, 0.0015, (0, 0, z), M("PlasticBlack"), seg=14, rseg=4, name="holder_ring")
    T.lathe([(0, -0.398), (0.013, -0.40), (0.0135, -0.415), (0.02, -0.435), (0.03, -0.455), (0.0305, -0.47), (0.024, -0.49), (0.012, -0.502), (0, -0.505)], (0, 0, 0), M("LightWarm"),
            seg=18, name="bulb")


# ================================================================================================ curtains, blinds

@asset("curtain_rail_curtains", "architecture", "Curtain rail with a pair of drawn-back curtains", dims=(2.20, 0.124, 1.66), wall=True, tol=0.08, collider="none",
       budget=9000, notes="new: over the flat's 1.8 m window on the room side (3.2, 0.72, 6.94): z = 0 is the curtain hem, the rail is at 1.62 (10 cm above the "
       "window head); the shutter strap stays reachable at x 2.15", story="faded fabric, one glider missing so the right curtain sags")
def curtain_rail_curtains():
    alu = M("Aluminium")
    W = 2.20
    T.box((W, 0.022, 0.028), (0, -0.075, 1.64), M("PaintWhite"), bevel=0.004, name="rail")
    T.box((W - 0.01, 0.008, 0.004), (0, -0.075, 1.6245), M("ScreenOff"), bevel=0, name="rail_slot")
    for x in (-0.95, 0.0, 0.95):
        T.box((0.03, 0.075, 0.02), (x, -0.0375, 1.648), alu, bevel=0.003, name="bracket")
        T.box((0.04, 0.006, 0.05), (x, -0.003, 1.64), alu, bevel=0.002, name="bracket_plate")
    for sx in (-1, 1):
        T.box((0.012, 0.03, 0.036), (sx * (W / 2 + 0.004), -0.075, 1.64), M("PlasticWhite"), bevel=0.003, name="end_stop")
    fab = M.fabric("ArchCurtain", (0.55, 0.47, 0.36))
    for sx in (-1, 1):
        cw = 0.44

        def fold(u, v, sx=sx):
            t = (v + 1) / 2                       # 0 hem .. 1 rail
            wave = 0.045 * math.sin(u * math.pi * 4.5 + sx * 0.6) * (0.55 + 0.45 * (1 - t))
            spread = u * 0.07 * (1 - t) ** 1.5      # wider at the hem
            sag = -0.03 * (1 - abs(u)) * (1 if (sx > 0 and u > 0.2 and t > 0.9) else 0)
            return (spread, sag, wave)
        T.sheet(cw, 1.60, fold, (sx * (W / 2 - 0.06 - cw / 2), -0.075, 0.81), fab, res=(36, 10), thickness=0.004, rot=(90, 0, 0), name="curtain")
        n = 7
        for k in range(n):
            if sx > 0 and k == 5:
                continue
            x = sx * (W / 2 - 0.06 - cw / 2) + (-cw / 2 + (k + 0.5) * cw / n)
            T.box((0.008, 0.006, 0.02), (x, -0.075, 1.617), M("PlasticWhite"), bevel=0.001, seg=1, name="glider")
    T.cyl(0.005, 0.6, (-W / 2 + 0.52, -0.105, 1.31), M("PlasticWhite"), seg=8, bevel=0.001, name="draw_rod")

@asset("roller_blind", "architecture", "Roller blind, half lowered, with bead chain", dims=(1.30, 0.075, 0.86), wall=True, tol=0.1, collider="none", budget=4000,
       interact="fabric part (pivot on the roller): scale Z to raise or lower", notes="new: office window / bathroom window, 1.2 m wide windows; z = 0.86 is the "
       "top of the brackets (window head), the bottom bar hangs at z = 0", story="a stain at the hem where it touched the radiator")
def roller_blind():
    white = M("PlasticWhite")
    W = 1.30
    for sx in (-1, 1):
        T.box((0.006, 0.07, 0.07), (sx * (W / 2 - 0.003), -0.035, 0.825), white, bevel=0.002, name="bracket")
        T.cyl(0.012, 0.012, (sx * (W / 2 - 0.012), -0.04, 0.82), M("PlasticLight"), seg=10, axis='x', bevel=0.002, name="end_plug")
    T.cyl(0.021, W - 0.03, (0, -0.04, 0.82), M("Aluminium"), seg=16, axis='x', bevel=0.002, name="roller_tube")
    fab = M.fabric("ArchBlind", (0.80, 0.77, 0.68))
    T.cyl(0.0245, W - 0.06, (0, -0.04, 0.82), fab, seg=16, axis='x', bevel=0.001, name="rolled_fabric")
    T.part("fabric", (0, -0.064, 0.82), slide=(0, 0, 0.70))
    T.box((W - 0.06, 0.0016, 0.80), (0, -0.064, 0.42), fab, bevel=0, part="fabric", name="fabric")
    T.box((W - 0.05, 0.012, 0.026), (0, -0.064, 0.013), white, bevel=0.004, part="fabric", name="bottom_bar")
    T.box((0.22, 0.0006, 0.06), (0.25, -0.0652, 0.06), M.fabric("ArchBlindStain", (0.62, 0.54, 0.40)), bevel=0, part="fabric", name="stain")
    # bead chain loop on the right
    x = W / 2 - 0.018
    T.cyl(0.024, 0.01, (x, -0.04, 0.82), white, seg=14, axis='x', bevel=0.002, name="chain_wheel")
    T.tube([(x, -0.064, 0.82), (x, -0.066, 0.45), (x, -0.06, 0.26), (x, -0.045, 0.235), (x, -0.03, 0.26), (x, -0.02, 0.45), (x, -0.017, 0.82)], 0.0022, (0, 0, 0),
           M("PlasticLight"), seg=5, name="bead_chain")

# ================================================================================================ letterboxes

@asset("letterbox_block", "architecture", "Letterbox block for eight flats (11 - 18) with parcel compartments", dims=(1.12, 0.307, 0.86), wall=True, tol=0.08,
       collider="box", budget=14000, maxmats=16, interact="eight doors door_11 .. door_18 (hinge left, 100 deg); the player's box is 17",
       notes="new: the flat's hallway / house entrance wall, z = 0 bottom edge, mount at 0.75 m; 4 columns x 2 rows, numbers left to right, top row 11 - 14",
       story="17 has a handwritten name taped over the old one; 18 is empty and stuffed with flyers")
def letterbox_block():
    alu = M("Aluminium")
    anth = M.paint("ArchLetterboxGrey", (0.24, 0.26, 0.28))
    cw, ch, D = 0.27, 0.40, 0.25
    W, H = 4 * cw + 0.04, 2 * ch + 0.06
    T.box((W, 0.012, H), (0, -0.006, H / 2), anth, bevel=0.002, name="back")
    for z in (0.01, H - 0.01):
        T.box((W, D, 0.02), (0, -D / 2, z), anth, bevel=0.003, name="top_bottom")
    for i in range(5):
        T.box((0.02 if i in (0, 4) else 0.012, D, H), (-W / 2 + 0.01 + i * (W - 0.02) / 4, -D / 2, H / 2), anth, bevel=0.003, name="divider")
    T.box((W, D, 0.012), (0, -D / 2, H / 2), anth, bevel=0.002, name="mid_shelf")
    for r in range(2):
        for c in range(4):
            num = _NAMES[r * 4 + c][0]
            cx = -W / 2 + 0.01 + (c + 0.5) * (W - 0.02) / 4
            zb = 0.02 + (1 - r) * (ch + 0.01)                      # bottom of this unit's opening
            T.box((cw - 0.016, D - 0.02, 0.006), (cx, -D / 2, zb + 0.255), anth, bevel=0.001, name="inner_shelf")
            # letter flap (fixed fascia with slot) and name strip
            T.box((cw - 0.014, 0.012, 0.125), (cx, -D + 0.006, zb + 0.322), alu, bevel=0.003, name="flap_fascia")
            T.box((cw - 0.05, 0.004, 0.028), (cx, -D - 0.001, zb + 0.34), M("ScreenOff"), bevel=0.001, name="slot")
            T.box((cw - 0.04, 0.01, 0.006), (cx, -D - 0.004, zb + 0.358), alu, bevel=0.002, name="slot_hood")
            lab("arch_lb_" + num, 0.19, 0.044, (cx, -D - 0.0005, zb + 0.292))
            # parcel compartment door
            p = "door_" + num
            T.part(p, (cx - (cw - 0.014) / 2, -D + 0.006, zb + 0.125), (0, 0, 1), angle=-100)
            T.box((cw - 0.014, 0.012, 0.245), (cx, -D + 0.006, zb + 0.125), alu, bevel=0.003, part=p, name="door")
            T.cyl(0.009, 0.006, (cx + cw / 2 - 0.035, -D - 0.002, zb + 0.125), M("Chrome"), seg=10, axis='y', bevel=0.0015, part=p, name="lock")
            T.box((0.002, 0.003, 0.007), (cx + cw / 2 - 0.035, -D - 0.0055, zb + 0.125), M("ScreenOff"), bevel=0, part=p, name="keyway")
            T.box((0.05, 0.008, 0.012), (cx, -D - 0.003, zb + 0.215), alu, bevel=0.003, part=p, name="finger_pull")
            for dz in (0.05, 0.20):
                T.cyl(0.004, 0.03, (cx - (cw - 0.014) / 2, -D - 0.002, zb + dz), M("SteelDark"), seg=6, bevel=0.001, part=p, name="hinge")
            if num == "13":
                lab("arch_no_ads", 0.10, 0.044, (cx, -D - 0.0005, zb + 0.07), part=p)
            if num in ("17", "18"):
                T.box((0.16, 0.11, 0.004 if num == "17" else 0.02), (cx, -D / 2 - 0.02, zb + 0.262 + (0.002 if num == "17" else 0.01)), M("Paper"), bevel=0.001, name="mail")
            if num == "18":
                m, rr = LP.use("arch_flyer")
                T.quad(0.10, 0.13, (cx + 0.02, -D - 0.012, zb + 0.30), m, rr, rot=(-38, 0, 6), name="flyer")
                T.box((0.10, 0.002, 0.13), (cx + 0.02, -D - 0.0105, zb + 0.299), M("Paper"), bevel=0, rot=(-38, 0, 6), name="flyer_paper")
    T.box((W + 0.02, 0.02, 0.02), (0, -D / 2, H + 0.006), anth, bevel=0.003, name="cap_strip")


# ================================================================================================ pipes, conduit, railings, roof drainage

def _ccw(pts):
    a = sum(x0 * z1 - x1 * z0 for (x0, z0), (x1, z1) in zip(pts, pts[1:] + pts[:1]))
    return pts if a > 0 else pts[::-1]


def _profile_x(outline, length, at, mat, name, part="main"):
    """Thin sheet-metal profile: outline given as [(y, z), ...], run along X."""
    T.extrude(_ccw(outline), length, at, mat, bevel=0.0004, seg=1, rot=(0, 0, 90), part=part, name=name)


@asset("heating_pipes", "architecture", "Exposed heating flow / return pipes, 1 m run with wall clips and a coupling", dims=(1.0, 0.058, 0.115), wall=True,
       tol=0.15, collider="none", budget=3000,
       notes="surface-run pipes along the flat's walls above the skirting (z = 0 at 0.10 m) and to the radiators; butt pieces, z = 0 is the lower clip edge",
       story="painted over so often that the clips are half buried in paint")
def heating_pipes():
    paint = M.paint("ArchPipeCream", (0.88, 0.86, 0.78), rough=0.35)
    rust = M.paint("ArchPipeRust", (0.40, 0.22, 0.10), rough=0.8)
    for z in (0.03, 0.085):
        T.cyl(0.0135, 1.0, (0, -0.042, z), paint, seg=14, axis='x', bevel=0, name="pipe")
    for x in (-0.33, 0.37):
        T.box((0.022, 0.006, 0.115), (x, -0.003, 0.0575), paint, bevel=0.002, name="clip_plate")
        screw((x, -0.0065, 0.006), r=0.0035, mat="SteelDark")
        screw((x, -0.0065, 0.109), r=0.0035, mat="SteelDark")
        for z in (0.03, 0.085):
            T.cyl(0.004, 0.026, (x, -0.019, z), paint, seg=8, axis='y', bevel=0.001, name="clip_stem")
            T.torus(0.0155, 0.0028, (x, -0.042, z), paint, seg=16, rseg=5, rot=(0, 90, 0), name="clip_ring")
            T.box((0.008, 0.008, 0.012), (x, -0.042, z + 0.019), paint, bevel=0.002, name="clip_lug")
    T.cyl(0.0165, 0.042, (0.08, -0.042, 0.085), paint, seg=14, axis='x', bevel=0.002, name="coupling")
    T.cyl(0.0165, 0.012, (-0.12, -0.042, 0.03), paint, seg=6, axis='x', bevel=0.001, name="union_nut")
    T.box((0.03, 0.004, 0.01), (-0.06, -0.0555, 0.03), rust, bevel=0.001, name="paint_chip")
    T.box((0.014, 0.004, 0.006), (0.25, -0.0555, 0.086), rust, bevel=0.001, name="paint_chip")


@asset("conduit_junction", "architecture", "Grey electrical conduit with junction box and riser, 1 m", dims=(1.0, 0.046, 0.30), wall=True, tol=0.12,
       collider="none", budget=2500, notes="surface wiring in the shop's storage room, the cellar and the flat's hall; z = 0 is the lower edge of the box "
       "(conduit centre at z 0.04); the riser goes up to a switch or the ceiling")
def conduit_junction():
    grey = M("PlasticGrey")
    zc, yc = 0.04, -0.024
    T.cyl(0.010, 0.44, (-0.28, yc, zc), grey, seg=12, axis='x', bevel=0, name="conduit")
    T.cyl(0.010, 0.40, (0.30, yc, zc), grey, seg=12, axis='x', bevel=0, name="conduit")
    T.cyl(0.010, 0.22, (0.06, yc, 0.19), grey, seg=12, bevel=0, name="riser")
    T.box((0.08, 0.040, 0.08), (0.06, -0.020, 0.04), grey, bevel=0.004, seg=2, name="junction_box")
    T.box((0.084, 0.006, 0.084), (0.06, -0.043, 0.04), M("PlasticLight"), bevel=0.003, name="box_lid")
    for dx in (-0.03, 0.03):
        for dz in (-0.03, 0.03):
            screw((0.06 + dx, -0.0465, 0.04 + dz), r=0.0035, mat="SteelBrushed")
    for x, z, ax in ((0.0, zc, 'x'), (0.12, zc, 'x'), (0.06, 0.095, 'z')):
        T.cyl(0.0125, 0.018, (x - (0.01 if x == 0.0 else -0.01 if x == 0.12 else 0), yc, z), grey, seg=12, axis=ax, bevel=0.002, name="gland")
    for x, z, vert in ((-0.38, zc, False), (-0.12, zc, False), (0.30, zc, False), (0.45, zc, False), (0.06, 0.25, True)):
        if vert:
            pts = [(x - 0.016, -0.001, z), (x - 0.014, -0.02, z), (x, -0.036, z), (x + 0.014, -0.02, z), (x + 0.016, -0.001, z)]
        else:
            pts = [(x, -0.001, z - 0.016), (x, -0.02, z - 0.014), (x, -0.036, z), (x, -0.02, z + 0.014), (x, -0.001, z + 0.016)]
        T.tube(pts, 0.0022, (0, 0, 0), M("ZincShelf"), seg=5, smooth=3, name="saddle")
    lab("arch_conduit", 0.05, 0.02, (0.06, -0.0462, 0.068))


L("arch_conduit", 200, 80, [("fill", (0.95, 0.80, 0.10)), ("icon", "bolt", 0.18, 0.5, 0.36, BLACK), ("text", "230 V", 0.62, 0.5, 0.42, BLACK, "black", "c", 0.6)])


def _railing(L_, rise):
    steel = M.paint("ArchRailSteel", (0.16, 0.17, 0.18), rough=0.45, metal=0.6)
    oak = M("WoodOak")
    ang = math.degrees(math.atan2(rise, L_))
    slen = math.hypot(L_, rise)

    def zb(x):
        return rise * (x / L_ + 0.5)
    for sx in (-1, 1):
        x = sx * (L_ / 2 - 0.05)
        z0 = zb(sx * L_ / 2) if rise else 0.0
        T.box((0.10, 0.10, 0.008), (x, 0, z0 + 0.004), steel, bevel=0.002, name="base_plate")
        for dx in (-0.035, 0.035):
            screw((x + dx, -0.035, z0 + 0.009), axis='z', r=0.006, mat="SteelDark")
            screw((x + dx, 0.035, z0 + 0.009), axis='z', r=0.006, mat="SteelDark")
        T.box((0.04, 0.04, 0.93), (x, 0, z0 + 0.473), steel, bevel=0.003, name="newel")
    rot = (0, -ang, 0)
    for zo, h in ((0.10, 0.04), (0.86, 0.04)):
        T.box((slen - 0.12, 0.012, h), (0, 0, rise / 2 + zo), steel, bevel=0.002, rot=rot, name="rail")
    n = max(2, int((L_ - 0.10) / 0.11))
    for i in range(n):
        x = -L_ / 2 + 0.10 + (i + 0.5) * (L_ - 0.20) / n
        T.box((0.014, 0.014, 0.74), (x, 0, zb(x) + 0.48), steel, bevel=0.0015, seg=1, name="baluster")
    T.box((slen, 0.055, 0.045), (0, 0, rise / 2 + 0.915), oak, bevel=0.012, seg=3, rot=rot, name="handrail")
    T.box((slen - 0.02, 0.02, 0.01), (0, 0, rise / 2 + 0.888), steel, bevel=0.002, rot=rot, name="handrail_flat")


@asset("stair_railing", "architecture", "Staircase landing railing, 1 m: steel balusters, oak handrail", dims=(1.0, 0.10, 0.95), tol=0.08, collider="box",
       budget=3000, notes="stairwell landing of the flat's house; long axis X; butt pieces end to end (newels double up, or scale X)")
def stair_railing():
    _railing(1.0, 0.0)


@asset("stair_railing_flight", "architecture", "Staircase railing for a flight: 1.2 m run, 0.70 m rise", dims=(1.2, 0.10, 1.65), tol=0.08, collider="box",
       budget=3500, notes="along a stair flight rising towards +X (about 30 deg, 4 steps of 17.5 cm); the lower newel stands at z 0, the upper one at z 0.70; "
       "scale X/Z together for other flights")
def stair_railing_flight():
    _railing(1.2, 0.70)


def _half_ring(r, t, yc, n=16):
    outer = [(yc + r * math.cos(math.radians(180 + 180 * k / n)), r * math.sin(math.radians(180 + 180 * k / n))) for k in range(n + 1)]
    inner = [(yc + (r - t) * math.cos(math.radians(360 - 180 * k / n)), (r - t) * math.sin(math.radians(360 - 180 * k / n))) for k in range(n + 1)]
    return outer + inner


@asset("gutter_section", "architecture", "Half-round titanium-zinc gutter, 1 m piece with hangers, joint and outlet", dims=(1.0, 0.174, 0.24), wall=True, tol=0.1,
       collider="none", budget=3000,
       notes="eaves of the shop and the flat's house: y = 0 is the fascia face, z = 0 the gutter rim (put it ~3 cm below the roof edge, under roof_drip_flashing); "
             "outlet at x = +0.30 feeds downpipe_section (same y); butt pieces end to end")
def gutter_section():
    zinc = M.paint("ArchTitanZinc", (0.55, 0.57, 0.58), rough=0.45, metal=0.7)
    steel = M("ZincShelf")
    yc, r = -0.085, 0.075
    _profile_x(_half_ring(r, 0.0025, yc), 1.0, (0, 0, 0), zinc, "gutter")
    T.cyl(0.008, 1.0, (0, yc - r - 0.006, 0.004), zinc, seg=10, axis='x', bevel=0, name="bead")
    _profile_x(_half_ring(r + 0.003, 0.003, yc), 0.05, (-0.475, 0, 0), zinc, "joint_sleeve")
    for x in (-0.30, 0.20):
        pts = [(x, yc + (r + 0.004) * math.cos(math.radians(a)), (r + 0.004) * math.sin(math.radians(a))) for a in range(0, -181, -20)]
        T.tube(pts, 0.003, (0, 0, 0), steel, seg=5, smooth=0, name="hanger")
        T.tube([(x, -0.006, 0.0), (x, -0.006, 0.075)], 0.003, (0, 0, 0), steel, seg=5, smooth=0, name="hanger_strap")
        T.box((0.025, 0.004, 0.09), (x, -0.002, 0.035), steel, bevel=0.001, name="hanger_plate")
        for z in (0.01, 0.06):
            screw((x, -0.005, z), r=0.004, mat="SteelBrushed")
    T.cyl(0.045, 0.085, (0.30, yc, -0.115), zinc, seg=16, bevel=0.002, name="outlet")
    T.torus(0.05, 0.004, (0.30, yc, -0.075), zinc, seg=16, rseg=5, name="outlet_collar")
    T.box((0.60, 0.02, 0.004), (-0.10, yc + 0.03, -0.072), M.paint("ArchGutterSilt", (0.22, 0.20, 0.15), rough=1.0), bevel=0.001, name="silt")


@asset("downpipe_section", "architecture", "Rain downpipe 2 m with wall brackets, socket and cast-iron ground boot", dims=(0.13, 0.15, 2.0), wall=True,
       tol=0.12, collider="box", budget=3000,
       notes="y = 0 is the wall face, z = 0 the ground; pipe centre at y -0.085 to line up with gutter_section's outlet; stack a plain pipe (scale Z) above "
             "for taller walls; the boot ends in the ground (no open outlet)")
def downpipe_section():
    zinc = M.paint("ArchTitanZinc", (0.55, 0.57, 0.58), rough=0.45, metal=0.7)
    iron = M.paint("ArchBootIron", (0.12, 0.12, 0.12), rough=0.6, metal=0.4)
    steel = M("ZincShelf")
    yc = -0.085
    T.cyl(0.05, 1.56, (0, yc, 1.22), zinc, seg=18, bevel=0, name="pipe")
    T.cyl(0.0535, 0.07, (0, yc, 1.25), zinc, seg=18, bevel=0.003, name="socket")
    T.cyl(0.062, 0.50, (0, yc, 0.25), iron, seg=18, bevel=0.004, name="ground_boot")
    T.cyl(0.066, 0.05, (0, yc, 0.475), iron, seg=18, bevel=0.006, name="boot_collar")
    T.box((0.05, 0.004, 0.10), (0, yc - 0.063, 0.30), iron, bevel=0.003, name="cleaning_hatch")
    screw((0, yc - 0.066, 0.34), r=0.005, mat="SteelDark")
    for z in (0.80, 1.75):
        T.torus(0.053, 0.0045, (0, yc, z), steel, seg=20, rseg=5, name="bracket_ring")
        T.cyl(0.007, 0.032, (0, -0.016, z), steel, seg=8, axis='y', bevel=0.001, name="bracket_pin")
        T.box((0.022, 0.012, 0.014), (0, yc + 0.056, z), steel, bevel=0.002, name="bracket_lug")
        T.cyl(0.004, 0.03, (0, yc + 0.056, z), M("SteelDark"), seg=6, axis='x', bevel=0.001, name="bracket_bolt")
        T.cyl(0.02, 0.004, (0, -0.002, z), steel, seg=12, axis='y', bevel=0.001, name="pin_rosette")
    T.cyl(0.051, 0.01, (0, yc, 1.995), zinc, seg=18, bevel=0.002, name="top_rim")


@asset("roof_drip_flashing", "architecture", "Eaves drip flashing, 1 m: flange under the membrane, fascia face, kicked drip", dims=(1.0, 0.142, 0.107),
       tol=0.12, collider="none", budget=800,
       notes="roof edge of the shop / flat's house: y = 0 is the fascia face, the flange lies on the roof deck (+Y) at z 0.10, the drip kicks out "
             "2 cm in front and ends at z 0; closed sheet geometry only (no openings) - the roof collider, not this piece, keeps rain out")
def roof_drip_flashing():
    alu = M.paint("ArchFlashing", (0.30, 0.31, 0.32), rough=0.4, metal=0.6)
    prof = [(0.10, 0.1025), (-0.0045, 0.1025), (-0.0045, 0.022), (-0.022, 0.002), (-0.020, 0.0), (-0.002, 0.0195), (-0.002, 0.100), (0.10, 0.100)]
    _profile_x(prof, 1.0, (0, 0, 0), alu, "flashing")
    _profile_x([(0.10, 0.1055), (-0.0075, 0.1055), (-0.0075, 0.068), (-0.0045, 0.068), (-0.0045, 0.1025), (0.10, 0.1025)], 0.08, (-0.46, 0, 0), alu, "lap_strap")
    T.box((1.0, 0.12, 0.0045), (0, 0.06, 0.1048), M.paint("ArchMembrane", (0.08, 0.08, 0.085), rough=0.85), bevel=0.001, name="membrane")
    T.box((1.0, 0.014, 0.0035), (0, 0.003, 0.1045), M.paint("ArchMembrane", (0.08, 0.08, 0.085), rough=0.85), bevel=0.001, name="membrane_seal")
    for x in (-0.30, 0.0, 0.30):
        T.cyl(0.006, 0.003, (x, 0.04, 0.1085), M("SteelBrushed"), seg=8, bevel=0.0008, name="nail_head")
    T.box((0.95, 0.002, 0.006), (0, -0.0052, 0.05), M.paint("ArchStreak", (0.22, 0.22, 0.21), rough=0.7), bevel=0, name="weather_streak")


@asset("parapet_coping", "architecture", "Flat-roof parapet coping, 1 m: sloped cap with drip edges on both sides", dims=(1.0, 0.37, 0.07), tol=0.12,
       collider="none", budget=1000,
       notes="caps the shop's 0.30 m parapet wall: z = 0 is the drip edge (put it 4 cm below the parapet top), the cap falls towards +Y (roof side); "
             "the -Y drip faces the street; closed sheet geometry, no gaps between pieces (joint strap at -X)")
def parapet_coping():
    alu = M.paint("ArchFlashing", (0.30, 0.31, 0.32), rough=0.4, metal=0.6)
    prof = [(-0.184, 0.0), (-0.172, 0.012), (-0.172, 0.0625), (0.172, 0.0525), (0.172, 0.012), (0.184, 0.0),
            (0.181, 0.0005), (0.1695, 0.0115), (0.1695, 0.0500), (-0.1695, 0.0600), (-0.1695, 0.0115), (-0.181, 0.0005)]
    _profile_x(prof, 1.0, (0, 0, 0), alu, "coping")
    _profile_x([(-0.175, 0.0125), (-0.175, 0.0655), (0.175, 0.0555), (0.175, 0.0125), (0.172, 0.0125), (0.172, 0.0525), (-0.172, 0.0625), (-0.172, 0.0125)],
               0.10, (-0.45, 0, 0), alu, "joint_strap")
    T.box((1.0, 0.003, 0.004), (0, -0.172, 0.064), M.paint("ArchStreak", (0.22, 0.22, 0.21), rough=0.7), bevel=0, name="dirt_line")
    for x in (-0.25, 0.25):
        T.box((0.04, 0.30, 0.004), (x, 0, 0.0475), M("ZincShelf"), bevel=0.001, name="fixing_clip")
