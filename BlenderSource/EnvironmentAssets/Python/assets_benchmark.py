"""
Benchmark assets (milestone 2): the quality bar every other asset is measured against.
Upright drinks refrigerator, bean-to-cup coffee machine, POS cash register, two-seat sofa, office computer,
stocked gondola shelf. The component functions are reused by the other modules.
"""
import math
import numpy as np
from mathutils import Vector
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog, signage


def screen_quad(lid, w, h, at, rot=(0, 0, 0), part="main"):
    m, r = LP.use(lid)
    return T.quad(w, h, at, m, r, rot=rot, part=part, name="screen")


def offset(at, rot, local):
    """World position of a point given in the local frame of something placed with (at, rot)."""
    return tuple(T.xf(at, rot) @ Vector(local))


# ================================================================================================ refrigerator

def wire_shelf(w, d, at, part="main", rods=14):
    """Coated wire shelf: outer frame, cross rods, front product stop."""
    m = M("PaintWhite")
    x, y = w / 2, d / 2
    T.tube([(-x, -y, 0), (x, -y, 0), (x, y, 0), (-x, y, 0)], 0.0045, at, m, seg=6, closed=True, smooth=0, part=part, name="shelf_frame")
    for i in range(rods):
        px = -x + (i + 0.5) * w / rods
        T.tube([(px, -y, 0.004), (px, y, 0.004)], 0.0022, at, m, seg=4, smooth=0, part=part, name="shelf_rod")
    for py in (-y * 0.33, y * 0.33):
        T.tube([(-x, py, 0), (x, py, 0)], 0.0035, at, m, seg=5, smooth=0, part=part, name="shelf_bar")
    T.tube([(-x, -y, 0), (-x, -y, 0.035), (x, -y, 0.035), (x, -y, 0)], 0.003, at, m, seg=5, smooth=0, part=part, name="shelf_stop")


FRIDGE_SHELVES = (0.205, 0.515, 0.82, 1.125, 1.43)


def fridge_body(W=0.70, H=2.00, header="fridge_header"):
    body, liner = M("PaintAnthracite"), M("PlasticWhite")
    T.box((0.035, 0.65, H), (-W / 2 + 0.0175, 0.025, H / 2), body, bevel=0.004)
    T.box((0.035, 0.65, H), (W / 2 - 0.0175, 0.025, H / 2), body, bevel=0.004)
    T.box((W - 0.07, 0.04, H), (0, 0.33, H / 2), body, bevel=0.003)
    T.box((W - 0.07, 0.61, 0.04), (0, 0.005, H - 0.02), body, bevel=0.003)
    T.box((W - 0.07, 0.61, 0.045), (0, 0.005, 0.18), liner, bevel=0.003)
    T.box((0.004, 0.60, 1.60), (-W / 2 + 0.037, 0.0, 0.99), liner, bevel=0.001)
    T.box((0.004, 0.60, 1.60), (W / 2 - 0.037, 0.0, 0.99), liner, bevel=0.001)
    T.box((W - 0.078, 0.004, 1.60), (0, 0.308, 0.99), liner, bevel=0.001)
    # plinth with compressor grille, header light box
    T.box((W, 0.05, 0.155), (0, -0.325, 0.0775), body, bevel=0.004)
    T.box((W - 0.16, 0.006, 0.095), (0, -0.349, 0.08), M("PlasticBlack"), bevel=0.001)
    T.grille(W - 0.18, 0.085, 9, (0, -0.353, 0.08), M("PlasticBlack"), depth=0.008)
    T.cyl(0.011, 0.006, (W / 2 - 0.045, -0.353, 0.13), M("Chrome"), seg=12, axis='y', bevel=0.001)
    T.box((W, 0.05, 0.19), (0, -0.325, H - 0.095), body, bevel=0.004)
    T.box((W - 0.07, 0.004, 0.15), (0, -0.351, H - 0.095), M("PlasticGlossBlack"), bevel=0.001)
    screen_quad(header, W - 0.10, (W - 0.10) * 150 / 640, (0, -0.3535, H - 0.09))
    screen_quad("temp_display", 0.05, 0.022, (W / 2 - 0.07, -0.3535, H - 0.168))
    # interior: light strips, evaporator cover with fan grille, shelf rails
    for sx in (-1, 1):
        T.box((0.014, 0.01, 1.56), (sx * (W / 2 - 0.047), -0.288, 0.99), M("LightCool"), bevel=0.002)
        for y in (-0.2, 0.2):
            T.box((0.006, 0.012, 1.50), (sx * (W / 2 - 0.042), y, 0.99), M("PaintWhite"), bevel=0.001)
    T.box((W - 0.12, 0.30, 0.07), (0, 0.14, H - 0.26), liner, bevel=0.006)
    T.grille(0.30, 0.05, 6, (0, -0.012, H - 0.26), M("PlasticWhite"), depth=0.006)
    for z in FRIDGE_SHELVES[1:]:
        wire_shelf(W - 0.094, 0.54, (0, 0.02, z))
        T.box((W - 0.10, 0.004, 0.03), (0, -0.262, z + 0.008), M("PlasticWhite"), bevel=0.001)
        m, r = LP.use("price_a")
        T.quad(W - 0.11, 0.026, (0, -0.2645, z + 0.008), m, r)
    for x in (-W / 2 + 0.06, W / 2 - 0.06):
        for y in (-0.26, 0.30):
            T.cyl(0.02, 0.012, (x, y, 0.006), M("PlasticBlack"), seg=12, bevel=0.002)


def fridge_door(W=0.70, part="door", z0=0.165, z1=1.805):
    T.part(part, (W / 2 - 0.012, -0.325, 0), (0, 0, 1), angle=105)
    h = z1 - z0
    zc = (z0 + z1) / 2
    T.frame((W, h), 0.052, 0.046, (0, -0.325, zc), M("SteelDark"), bevel=0.004, part=part)
    T.box((W - 0.10, 0.014, h - 0.10), (0, -0.325, zc), M("GlassFridge"), bevel=0, part=part, name="glass")
    T.frame((W - 0.02, h - 0.02), 0.022, 0.007, (0, -0.2985, zc), M("Rubber"), bevel=0.002, part=part)
    T.frame((W - 0.094, h - 0.094), 0.008, 0.02, (0, -0.325, zc), M("Rubber"), bevel=0.001, part=part)
    # handle on the side opposite the hinge
    hx = -W / 2 + 0.03
    T.cyl(0.012, 0.52, (hx, -0.392, zc + 0.02), M("Chrome"), seg=14, bevel=0.004, part=part)
    for dz in (-0.2, 0.2):
        T.cyl(0.008, 0.045, (hx, -0.37, zc + 0.02 + dz), M("Chrome"), seg=10, axis='y', bevel=0.001, part=part)
    for z in (z0 + 0.03, z1 - 0.03):
        T.cyl(0.012, 0.03, (W / 2 - 0.012, -0.325, z), M("SteelDark"), seg=10, bevel=0.002, part=part)


FRIDGE_STOCK = (["cola_pet", "cola_zero_pet", "soda_orange_pet", "icetea_pet"], ["water_still_pet", "water_sparkling_pet", "soda_lemon_pet", "icetea_lemon_pet"],
                ["cola_can", "soda_orange_can", "energy_can", "energy_blue_can", "icecoffee_can"], ["beer_bottle", "beer_can", "beer_dark_can", "smoothie_berry", "smoothie_mango"],
                ["milk_carton", "juice_carton", "choco_milk_brick", "yoghurt_cup"])


def fridge_stock(W=0.70, deep=3, seed=3, fill=0.9):
    order = [3, 2, 1, 0, 4]
    for k, z in enumerate(FRIDGE_SHELVES):
        zz = z + (0.024 if k == 0 else 0.008)
        PL.row(FRIDGE_STOCK[order[k]], -W / 2 + 0.055, W / 2 - 0.055, -0.24, zz, depth=0.5, seg=8, max_deep=deep, seed=seed + k, fill=fill)


@asset("fridge_upright", "refrigeration", "Upright glass-door drinks refrigerator (empty, for restocking)", dims=(0.70, 0.754, 2.00),
       interact="glass door opens on the right hinge (part door, 105 deg)", collider="box", budget=16000)
def fridge_upright():
    fridge_body()
    fridge_door()


@asset("fridge_upright_stocked", "refrigeration", "Upright drinks refrigerator, fully stocked", dims=(0.70, 0.754, 2.00),
       interact="glass door opens (part door)", collider="box", budget=60000, notes="benchmark", maxmats=20)
def fridge_upright_stocked():
    fridge_body()
    fridge_door()
    fridge_stock()


# ================================================================================================ coffee machine

@asset("coffee_machine", "coffee", "Bean-to-cup self-service coffee machine", dims=(0.41, 0.525, 0.735), collider="box", budget=14000, maxmats=16,
       interact="touch screen / buttons start a brew; cup stands on the drip tray", notes="benchmark")
def coffee_machine():
    body, steel, black = M("PaintAnthracite"), M("SteelBrushed"), M("PlasticBlack")
    T.box((0.40, 0.37, 0.56), (0, 0.065, 0.30), body, bevel=0.012, seg=3)                    # rear block
    T.box((0.40, 0.135, 0.25), (0, -0.185, 0.455), body, bevel=0.012, seg=3)                  # head with the screen
    T.box((0.40, 0.135, 0.06), (0, -0.185, 0.05), body, bevel=0.008, seg=2)                   # base under the tray
    for sx in (-1, 1):
        T.box((0.022, 0.13, 0.26), (sx * 0.189, -0.185, 0.205), body, bevel=0.004)
        T.box((0.004, 0.30, 0.42), (sx * 0.201, 0.07, 0.31), steel, bevel=0.0015)
        T.grille(0.16, 0.10, 8, (sx * 0.2035, 0.12, 0.16), M("PlasticDark"), depth=0.004, rot=(0, 0, 90))
    for x in (-0.16, 0.16):
        for y in (-0.21, 0.21):
            T.cyl(0.02, 0.02, (x, y, 0.01), M("Rubber"), seg=12, bevel=0.003)
    # fascia: glass front, touch screen, buttons with light rings, badge
    T.box((0.37, 0.006, 0.215), (0, -0.2545, 0.458), M("PlasticGlossBlack"), bevel=0.002)
    screen_quad("coffee_ui", 0.215, 0.14, (-0.06, -0.258, 0.47))
    for i, z in enumerate((0.53, 0.49, 0.45, 0.41)):
        T.cyl(0.0165, 0.004, (0.125, -0.2585, z), M("LedBlue" if i else "LedAmber"), seg=16, axis='y', bevel=0.0008)
        T.cyl(0.013, 0.009, (0.125, -0.2605, z), M("Chrome"), seg=16, axis='y', bevel=0.002)
    m, r = LP.use("coffee_brand")
    T.quad(0.11, 0.022, (-0.06, -0.258, 0.375), m, r)
    # dispensing bay: steel back, height-adjustable outlet with two spouts, hot-water spout
    T.box((0.354, 0.004, 0.245), (0, -0.121, 0.205), steel, bevel=0.001)
    T.box((0.10, 0.075, 0.05), (0, -0.165, 0.302), black, bevel=0.008, seg=2)
    T.box((0.075, 0.06, 0.035), (0, -0.172, 0.265), M("PlasticDark"), bevel=0.006, seg=2)
    for x in (-0.017, 0.017):
        T.cyl(0.0065, 0.03, (x, -0.18, 0.238), M("Chrome"), seg=10, r2=0.0085, bevel=0.001)
    T.tube([(0.13, -0.14, 0.325), (0.13, -0.17, 0.31), (0.13, -0.185, 0.27), (0.13, -0.185, 0.215)], 0.006, (0, 0, 0), M("Chrome"), seg=8)
    T.cyl(0.011, 0.02, (0.13, -0.14, 0.325), black, seg=10, axis='y', bevel=0.002)
    # drip tray with slatted steel grid and level float
    T.box((0.345, 0.15, 0.03), (0, -0.19, 0.095), black, bevel=0.004)
    T.frame((0.33, 0.135), 0.012, 0.006, (0, -0.19, 0.112), steel, bevel=0.001, rot=(90, 0, 0))
    T.grille(0.306, 0.111, 11, (0, -0.19, 0.111), steel, depth=0.004, rot=(90, 0, 0), tilt=0)
    T.cyl(0.006, 0.012, (0.15, -0.135, 0.116), M("PlasticRed"), seg=8, bevel=0.001)
    # bean hoppers with visible beans, lids
    beans = M.plastic("CoffeeBeans", (0.045, 0.024, 0.012), rough=0.5, nstr=3.0)
    for sx in (-1, 1):
        T.rbox((0.165, 0.20, 0.13), (sx * 0.095, 0.07, 0.645), M("ClearSmoke"), radius=0.02, bevel=0.002)
        T.soft((0.14, 0.17, 0.09), (sx * 0.095, 0.07, 0.625), beans, puff=0.9, wrinkle=0.012, seed=5 + sx, res=12, pinch=0.6)
        T.box((0.172, 0.207, 0.014), (sx * 0.095, 0.07, 0.716), black, bevel=0.004)
        T.box((0.05, 0.02, 0.008), (sx * 0.095, -0.02, 0.727), M("PlasticDark"), bevel=0.002)
    T.box((0.36, 0.11, 0.012), (0, -0.185, 0.586), M("PlasticDark"), bevel=0.003)                # cup warmer plate
    T.grille(0.32, 0.08, 9, (0, -0.185, 0.593), steel, depth=0.003, rot=(90, 0, 0), tilt=0)


# ================================================================================================ cash register

def pos_screen(at, tilt=-22, part="main"):
    """15 inch touch terminal on a hinged stand. `at` = foot of the stand."""
    black = M("PlasticBlack")
    T.box((0.22, 0.20, 0.014), (at[0], at[1], at[2] + 0.007), black, bevel=0.004, part=part)
    T.box((0.07, 0.035, 0.19), (at[0], at[1] + 0.05, at[2] + 0.10), black, bevel=0.006, rot=(12, 0, 0), part=part)
    T.cyl(0.02, 0.10, (at[0], at[1] + 0.03, at[2] + 0.195), M("PlasticDark"), seg=14, axis='x', bevel=0.003, part=part)
    c = (at[0], at[1] - 0.005, at[2] + 0.245)
    rot = (tilt, 0, 0)
    T.box((0.37, 0.034, 0.265), c, black, bevel=0.006, seg=2, rot=rot, part=part)
    T.box((0.30, 0.02, 0.19), offset(c, rot, (0, 0.022, 0)), M("PlasticDark"), bevel=0.006, rot=rot, part=part)
    T.box((0.352, 0.002, 0.247), offset(c, rot, (0, -0.0172, 0)), M("PlasticGlossBlack"), bevel=0.0005, rot=rot, part=part)
    screen_quad("pos_ui", 0.325, 0.206, offset(c, rot, (0, -0.0186, 0.006)), rot, part)
    T.box((0.006, 0.003, 0.003), offset(c, rot, (0.15, -0.0186, -0.115)), M("LedGreen"), bevel=0, rot=rot, part=part)
    # card swipe rail on the right edge
    T.box((0.024, 0.036, 0.21), offset(c, rot, (0.197, 0.0, 0)), M("PlasticDark"), bevel=0.004, rot=rot, part=part)
    T.box((0.004, 0.04, 0.19), offset(c, rot, (0.197, -0.004, 0)), M("PlasticBlack"), bevel=0.0005, rot=rot, part=part)


def customer_display(at, part="main"):
    """Pole display that faces the customer (+Y)."""
    T.cyl(0.03, 0.012, (at[0], at[1], at[2] + 0.006), M("PlasticBlack"), seg=16, bevel=0.003, part=part)
    T.cyl(0.011, 0.24, (at[0], at[1], at[2] + 0.13), M("SteelDark"), seg=12, bevel=0.001, part=part)
    c = (at[0], at[1], at[2] + 0.275)
    rot = (-12, 0, 180)
    T.box((0.215, 0.04, 0.072), c, M("PlasticBlack"), bevel=0.006, seg=2, rot=rot, part=part)
    screen_quad("pos_customer", 0.19, 0.057, offset(c, rot, (0, -0.0205, 0)), rot, part)


def cash_tray(at, part):
    """Insert of the cash drawer: five note bays with clips, eight coin cups, notes and coins."""
    grey = M("PlasticGrey")
    w, d = 0.36, 0.34
    T.box((w, d, 0.004), (at[0], at[1], at[2] + 0.002), grey, bevel=0.001, part=part)
    T.frame((w, d), 0.005, 0.05, (at[0], at[1], at[2] + 0.027), grey, bevel=0.001, rot=(90, 0, 0), part=part)
    T.box((w, 0.004, 0.05), (at[0], at[1] - 0.02, at[2] + 0.027), grey, bevel=0.001, part=part)        # notes behind, coins in front
    rng = np.random.default_rng(4)
    for i in range(5):
        x = at[0] - w / 2 + (i + 0.5) * w / 5
        if i:
            T.box((0.004, 0.185, 0.05), (x - w / 10, at[1] + 0.075, at[2] + 0.027), grey, bevel=0.001, part=part)
        if i < 4:
            m, r = LP.use(("note_10", "note_20", "note_50", "note_100")[i])
            n = (9, 7, 4, 2)[i]
            T.box((0.062, 0.13, 0.0012 * n), (x, at[1] + 0.075, at[2] + 0.004 + 0.0006 * n), M("Paper"), bevel=0.0003, seg=1, part=part)
            T.quad(0.062, 0.13, (x, at[1] + 0.075, at[2] + 0.0045 + 0.0012 * n), m, (r[2], r[1], r[0], r[3]), rot=(90, 0, 90), part=part)
            T.tube([(x, at[1] + 0.155, at[2] + 0.04), (x, at[1] + 0.10, at[2] + 0.012 + 0.0012 * n), (x, at[1] + 0.06, at[2] + 0.01 + 0.0012 * n)], 0.0018,
                   (0, 0, 0), M("Chrome"), seg=5, part=part)
    for i in range(8):
        x = at[0] - w / 2 + (i + 0.5) * w / 8
        if i:
            T.box((0.004, 0.145, 0.05), (x - w / 16, at[1] - 0.095, at[2] + 0.027), grey, bevel=0.001, part=part)
        coin = M("Brass") if i in (0, 1, 2) else M("Chrome")
        cr = (0.0085, 0.0095, 0.0105, 0.0092, 0.0105, 0.0115, 0.0135, 0.0155)[i]
        for k in range(int(rng.integers(3, 7))):
            T.cyl(cr, 0.0017, (x + rng.uniform(-0.006, 0.006), at[1] - 0.095 + rng.uniform(-0.045, 0.045), at[2] + 0.005 + k * 0.0018), coin, seg=10, bevel=0.0003,
                  bseg=1, rot=(rng.uniform(-6, 6), rng.uniform(-6, 6), 0), part=part)


def cash_drawer(at=(0, 0, 0)):
    """Steel cash drawer housing with a sliding drawer (part drawer)."""
    x, y, z = at
    steel = M("PaintAnthracite")
    T.box((0.41, 0.42, 0.012), (x, y, z + 0.104), steel, bevel=0.003)
    T.box((0.41, 0.42, 0.008), (x, y, z + 0.012), steel, bevel=0.002)
    T.box((0.012, 0.42, 0.10), (x - 0.199, y, z + 0.058), steel, bevel=0.003)
    T.box((0.012, 0.42, 0.10), (x + 0.199, y, z + 0.058), steel, bevel=0.003)
    T.box((0.386, 0.012, 0.10), (x, y + 0.204, z + 0.058), steel, bevel=0.002)
    for sx in (-0.17, 0.17):
        for sy in (-0.17, 0.17):
            T.cyl(0.014, 0.008, (x + sx, y + sy, z + 0.004), M("Rubber"), seg=10, bevel=0.002)
    T.part("drawer", (x, y, z), slide=(0, -0.30, 0))
    T.box((0.384, 0.016, 0.084), (x, y - 0.204, z + 0.058), M("PlasticDark"), bevel=0.004, seg=2, part="drawer")
    T.box((0.14, 0.012, 0.012), (x, y - 0.214, z + 0.03), M("PlasticBlack"), bevel=0.003, part="drawer")           # finger pull
    T.cyl(0.011, 0.006, (x, y - 0.214, z + 0.075), M("Chrome"), seg=14, axis='y', bevel=0.001, part="drawer")      # lock
    T.box((0.0025, 0.004, 0.008), (x, y - 0.2165, z + 0.075), M("SteelDark"), bevel=0, part="drawer")
    T.box((0.07, 0.004, 0.006), (x - 0.11, y - 0.2125, z + 0.085), M("SteelDark"), bevel=0.0005, part="drawer")    # cheque slot
    T.box((0.372, 0.39, 0.004), (x, y - 0.002, z + 0.02), M("SteelDark"), bevel=0.001, part="drawer")
    for sx in (-1, 1):
        T.box((0.004, 0.39, 0.06), (x + sx * 0.186, y - 0.002, z + 0.05), M("SteelDark"), bevel=0.001, part="drawer")
    T.box((0.372, 0.004, 0.06), (x, y + 0.193, z + 0.05), M("SteelDark"), bevel=0.001, part="drawer")
    cash_tray((x, y - 0.01, z + 0.022), "drawer")


@asset("pos_register", "checkout", "POS cash register: touch terminal, cash drawer, customer display", dims=(0.475, 0.47, 0.47), tol=0.1, maxmats=16,
       collider="box", budget=16000, interact="cash drawer slides open (part drawer, 0.30 m); screen shows the sale", notes="benchmark")
def pos_register():
    cash_drawer()
    pos_screen((-0.02, 0.0, 0.11))
    customer_display((0.16, 0.16, 0.11))
    T.tube([(-0.02, 0.085, 0.24), (-0.03, 0.14, 0.20), (-0.06, 0.19, 0.13), (-0.08, 0.205, 0.112)], 0.004, (0, 0, 0), M("Rubber"), seg=6)


# ================================================================================================ sofa

@asset("sofa_two_seat", "apt_living", "Two-seat fabric sofa with loose cushions and a throw", dims=(1.70, 0.90, 0.80), tol=0.06,
       collider="compound", budget=14000, notes="benchmark")
def sofa_two_seat():
    fab = M("FabricGrey")
    T.box((1.66, 0.84, 0.17), (0, 0.01, 0.205), fab, bevel=0.03, seg=3)
    for sx in (-1, 1):
        T.rbox((0.19, 0.86, 0.43), (sx * 0.755, 0.0, 0.415), fab, radius=0.075, bevel=0.012, n=6)
        for sy in (-0.36, 0.37):
            T.cyl(0.024, 0.12, (sx * 0.76, sy, 0.06), M("WoodWalnut"), seg=12, r2=0.03, bevel=0.003)
    T.box((1.33, 0.2, 0.50), (0, 0.335, 0.53), fab, bevel=0.05, seg=3, rot=(-6, 0, 0))
    for sx in (-1, 1):
        T.soft((0.655, 0.63, 0.17), (sx * 0.332, -0.085, 0.365), fab, puff=0.35, wrinkle=0.004, seed=3 + sx, res=12, pinch=0.45)
        T.soft((0.645, 0.40, 0.17), (sx * 0.332, 0.185, 0.60), fab, puff=0.55, wrinkle=0.005, seed=8 + sx, res=12, pinch=0.6, rot=(74, 0, 0))
        # piping along the front edge of the seat cushions
        T.tube([(sx * 0.332 - 0.31, -0.395, 0.385), (sx * 0.332 + 0.31, -0.395, 0.385)], 0.005, (0, 0, 0), M("FabricDark"), seg=5, smooth=0)
    T.soft((0.40, 0.40, 0.13), (-0.47, -0.02, 0.585), M("FabricMustard"), puff=0.8, wrinkle=0.006, seed=21, res=10, pinch=0.93, rot=(62, 0, 18))

    # woollen throw over the right arm
    def drape(u, v):
        x = u * 0.30
        y = v * 0.32
        top = 0.636 + 0.004 * math.sin(v * 9 + u * 3)
        edge = 0.103
        fold = 0.012 * math.sin(v * 11.0 + u * 2.0) * min(1.0, max(0.0, (abs(x) - edge) * 10))
        if abs(x) <= edge:
            return (0, 0.012 * math.sin(u * 7), top - 0.016 * (abs(x) / edge) ** 4)
        hang = abs(x) - edge
        return (math.copysign(edge + 0.006 + fold, x) - x, 0.012 * math.sin(u * 7), top - 0.016 - hang * (0.92 if x < 0 else 1.25))
    T.sheet(0.60, 0.64, drape, (0.755, -0.05, 0), M("FabricRed"), res=(26, 18), thickness=0.007)
    T.collider((0, 0.01, 0.2), (1.70, 0.86, 0.40))
    T.collider((0, 0.33, 0.58), (1.70, 0.24, 0.44))
    T.collider((-0.755, 0, 0.42), (0.19, 0.86, 0.44))
    T.collider((0.755, 0, 0.42), (0.19, 0.86, 0.44))


# ================================================================================================ office computer

def monitor(at=(0, 0, 0), screen="desktop", part="main"):
    """24 inch office monitor on a tilt stand. `at` = middle of the foot."""
    x, y, z = at
    black = M("PlasticBlack")
    T.rbox((0.25, 0.012, 0.19), (x, y, z + 0.006), black, radius=0.03, bevel=0.002, rot=(90, 0, 0), part=part)
    T.box((0.055, 0.028, 0.27), (x, y + 0.045, z + 0.14), black, bevel=0.006, rot=(8, 0, 0), part=part)
    T.cyl(0.02, 0.07, (x, y + 0.035, z + 0.27), M("PlasticDark"), seg=12, axis='x', bevel=0.003, part=part)
    c = (x, y - 0.005, z + 0.315)
    rot = (-5, 0, 0)
    T.box((0.545, 0.014, 0.325), c, black, bevel=0.004, seg=2, rot=rot, part=part)
    T.box((0.40, 0.034, 0.22), offset(c, rot, (0, 0.018, 0.0)), black, bevel=0.012, seg=2, rot=rot, part=part)
    T.grille(0.30, 0.03, 6, offset(c, rot, (0, 0.036, 0.07)), M("PlasticDark"), depth=0.003, rot=(rot[0], 0, 180))
    T.box((0.535, 0.002, 0.30), offset(c, rot, (0, -0.0072, 0.008)), M("PlasticGlossBlack"), bevel=0.0005, rot=rot, part=part)
    screen_quad(screen, 0.525, 0.295, offset(c, rot, (0, -0.0086, 0.008)), rot, part)
    T.box((0.004, 0.002, 0.004), offset(c, rot, (0.25, -0.0075, -0.153)), M("LedBlue"), bevel=0, rot=rot, part=part)
    for i in range(4):
        T.box((0.008, 0.003, 0.004), offset(c, rot, (0.21 - i * 0.016, -0.004, -0.1635)), M("PlasticDark"), bevel=0.0008, rot=rot, part=part)


def pc_tower(at=(0, 0, 0), part="main"):
    """Mid-tower office PC. `at` = middle of the footprint."""
    x, y, z = at
    case, black = M("PaintBlack"), M("PlasticBlack")
    T.box((0.18, 0.40, 0.385), (x, y + 0.01, z + 0.2075), case, bevel=0.003, part=part)
    T.box((0.184, 0.022, 0.392), (x, y - 0.198, z + 0.208), black, bevel=0.006, seg=2, part=part)
    for sx in (-0.06, 0.06):
        for sy in (-0.15, 0.17):
            T.cyl(0.014, 0.015, (x + sx, y + sy, z + 0.0075), M("Rubber"), seg=10, bevel=0.002, part=part)
    T.box((0.15, 0.004, 0.042), (x, y - 0.2095, z + 0.36), M("PlasticDark"), bevel=0.001, part=part)          # optical drive
    T.box((0.02, 0.003, 0.005), (x + 0.05, y - 0.2118, z + 0.346), M("PlasticGrey"), bevel=0.001, part=part)
    T.box((0.15, 0.004, 0.022), (x, y - 0.2095, z + 0.315), M("PlasticDark"), bevel=0.001, part=part)          # card reader bay
    T.cyl(0.011, 0.006, (x, y - 0.211, z + 0.272), M("Chrome"), seg=14, axis='y', bevel=0.0015, part=part)    # power button
    T.cyl(0.014, 0.003, (x, y - 0.2098, z + 0.272), M("LedGreen"), seg=14, axis='y', bevel=0.0005, part=part)
    T.box((0.004, 0.002, 0.004), (x - 0.03, y - 0.21, z + 0.272), M("LedAmber"), bevel=0, part=part)
    for i in range(2):
        T.box((0.013, 0.004, 0.0055), (x - 0.02 + i * 0.022, y - 0.2095, z + 0.245), M("ScreenOff"), bevel=0.0008, part=part)   # USB
    for i in range(2):
        T.cyl(0.0035, 0.004, (x + 0.035 + i * 0.016, y - 0.2095, z + 0.245), M("ScreenOff"), seg=8, axis='y', bevel=0, part=part)  # audio
    T.grille(0.15, 0.16, 14, (x, y - 0.2105, z + 0.12), M("PlasticDark"), depth=0.005, part=part)
    m, r = LP.use("pc_badge")
    T.quad(0.04, 0.0133, (x, y - 0.2096, z + 0.218), m, r, part=part)
    # side panel with vent, rear: PSU, fan, slots
    T.box((0.002, 0.34, 0.33), (x - 0.0905, y + 0.02, z + 0.21), case, bevel=0.0005, part=part)
    T.grille(0.12, 0.12, 12, (x - 0.092, y + 0.05, z + 0.17), M("PlasticDark"), depth=0.003, rot=(0, 0, -90), part=part)
    T.box((0.15, 0.004, 0.085), (x, y + 0.211, z + 0.34), M("SteelDark"), bevel=0.001, part=part)
    T.cyl(0.04, 0.005, (x + 0.025, y + 0.2125, z + 0.34), M("PlasticBlack"), seg=16, axis='y', bevel=0.001, part=part)
    T.cyl(0.045, 0.005, (x - 0.03, y + 0.2125, z + 0.22), M("PlasticBlack"), seg=16, axis='y', bevel=0.001, part=part)
    T.box((0.045, 0.004, 0.15), (x + 0.05, y + 0.211, z + 0.2), M("SteelBrushed"), bevel=0.001, part=part)
    for i in range(6):
        T.box((0.11, 0.004, 0.012), (x - 0.02, y + 0.211, z + 0.04 + i * 0.02), M("SteelBrushed"), bevel=0.001, part=part)


def keyboard(at=(0, 0, 0), part="main", tilt=4):
    """Full-size keyboard, every key modelled. `at` = middle of the footprint."""
    mk = T.mark()
    T.box((0.445, 0.135, 0.014), (0, 0, 0.011), M("PlasticBlack"), bevel=0.004, seg=2, part=part)
    T.box((0.44, 0.02, 0.012), (0, 0.055, 0.008), M("PlasticBlack"), bevel=0.003, part=part)
    key = M("PlasticDark")
    p = 0.019

    def k(x, y, w=1.0, d=1.0):
        T.box((p * w - 0.003, p * d - 0.003, 0.008), (x, y, 0.021), key, bevel=0.0018, seg=1, part=part, name="key")
    x0 = -0.2135
    rows = [(0.0475, [1] * 0), (0.0235, [1] * 13 + [2]), (0.0045, [1.5] + [1] * 12 + [1.5]), (-0.0145, [1.75] + [1] * 11 + [2.25]),
            (-0.0335, [2.25] + [1] * 10 + [2.75]), (-0.0525, [1.25, 1.25, 1.25, 6.25, 1.25, 1.25, 1.25, 1.25])]
    for y, widths in rows:
        x = x0
        for w in widths:
            k(x + p * w / 2, y, w)
            x += p * w
    for i, gx in enumerate((0, 2, 3, 4, 5, 6.5, 7.5, 8.5, 9.5, 11, 12, 13, 14)):       # escape and function keys
        k(x0 + p * (gx + 0.5), 0.0475)
    nx = x0 + p * 15.25
    for r in range(3):                                                                  # navigation block
        for c in range(3):
            if r < 2:
                k(nx + p * (c + 0.5), 0.0235 - r * p)
    for c, r in ((1, 3), (0, 4), (1, 4), (2, 4)):
        k(nx + p * (c + 0.5), 0.0235 - r * p)
    px = x0 + p * 18.5
    for r in range(4):                                                                  # number pad
        for c in range(3):
            k(px + p * (c + 0.5), 0.0235 - r * p)
    k(px + p * 3.5, 0.0235)
    k(px + p * 3.5, 0.0235 - 1.5 * p, 1, 2)
    k(px + p * 3.5, 0.0235 - 3.5 * p, 1, 2)
    k(px + p * 1.0, 0.0235 - 4 * p, 2)
    k(px + p * 2.5, 0.0235 - 4 * p)
    for i in range(3):
        T.box((0.003, 0.003, 0.002), (px + 0.02 + i * 0.012, 0.0475, 0.0185), M("LedGreen"), bevel=0, part=part)
    obs = T.since(mk)
    # keyboard built 0.46 wide including the number pad: centre it, tilt it, place it
    T.move(obs, by=(-0.022, 0, 0))
    T.move(obs, rot=(tilt, 0, 0), about=(0, -0.0675, 0))
    T.move(obs, by=at)
    return obs


def mouse(at=(0, 0, 0), part="main", cable=True):
    x, y, z = at
    T.lathe([(0, 0), (0.05, 0), (0.054, 0.004), (0.053, 0.012), (0.048, 0.022), (0.038, 0.030), (0.022, 0.035), (0, 0.0365)], (x, y - 0.004, z), M("PlasticBlack"),
            seg=18, scale=(0.58, 1.0, 1.0), part=part, name="mouse")
    T.cyl(0.009, 0.007, (x, y + 0.024, z + 0.027), M("RubberGrey"), seg=12, axis='x', bevel=0.001, part=part)
    T.box((0.0012, 0.03, 0.004), (x, y + 0.036, z + 0.0225), M("PlasticDark"), bevel=0, rot=(-38, 0, 0), part=part)
    if cable:
        T.tube([(x, y + 0.052, z + 0.012), (x + 0.01, y + 0.10, z + 0.004), (x - 0.03, y + 0.19, z + 0.003), (x - 0.02, y + 0.28, z + 0.003)], 0.0018,
               (0, 0, 0), M("Rubber"), seg=5, part=part)


@asset("office_pc", "office", "Office computer: 24 inch monitor, tower, keyboard, mouse", dims=(0.86, 0.60, 0.48), tol=0.12, collider="box",
       budget=22000, maxmats=16, interact="use the computer (screen is the interaction target)", notes="benchmark; components also exist as single assets")
def office_pc():
    monitor((-0.10, 0.12, 0))
    pc_tower((0.33, 0.07, 0))
    keyboard((-0.10, -0.17, 0))
    mouse((0.19, -0.20, 0))
    T.tube([(-0.10, 0.17, 0.10), (-0.02, 0.24, 0.02), (0.15, 0.27, 0.004), (0.30, 0.285, 0.06)], 0.003, (0, 0, 0), M("Rubber"), seg=6)
    T.tube([(-0.10, -0.105, 0.012), (-0.06, 0.02, 0.004), (0.10, 0.22, 0.004), (0.28, 0.285, 0.05)], 0.002, (0, 0, 0), M("Rubber"), seg=5)


# ================================================================================================ gondola shelf

GONDOLA_LEVELS = (0.145, 0.50, 0.80, 1.08, 1.34)


def gondola_frame(W=1.25, H=1.60, header=True):
    white, grey = M("PaintWhite"), M("PaintGrey")
    for sx in (-1, 1):
        T.box((0.03, 0.07, H), (sx * (W / 2 - 0.015), 0, H / 2), M("ZincShelf"), bevel=0.003)
        for sy in (-1, 1):
            T.box((0.03, 0.40, 0.11), (sx * (W / 2 - 0.015), sy * 0.235, 0.055), M("ZincShelf"), bevel=0.003)    # base legs
            T.cyl(0.016, 0.012, (sx * (W / 2 - 0.015), sy * 0.40, 0.006), M("PlasticBlack"), seg=10, bevel=0.002)
    T.box((W - 0.06, 0.012, H - 0.16), (0, 0, 0.13 + (H - 0.16) / 2), white, bevel=0.001)                         # back panel
    for sy in (-1, 1):
        T.box((W - 0.06, 0.012, 0.11), (0, sy * 0.432, 0.062), grey, bevel=0.002)                                 # kick plate
        T.box((W - 0.06, 0.435, 0.022), (0, sy * 0.2215, 0.132), white, bevel=0.003)                              # base deck
        _edge(W, sy, 0.132, 0.439, "price_d")
        for i, z in enumerate(GONDOLA_LEVELS[1:]):
            d = 0.34 if i < 2 else 0.30
            T.box((W - 0.064, d, 0.02), (0, sy * (0.006 + d / 2), z - 0.012), white, bevel=0.003)
            _edge(W, sy, z - 0.012, 0.006 + d, ("price_a", "price_b", "price_c", "price_a")[i])
            for sx in (-1, 1):                                                                                     # shelf brackets
                ob = T.extrude([(0, 0), (d - 0.02, 0), (d - 0.02, -0.02), (0, -0.085)], 0.003, (sx * (W / 2 - 0.034), sy * 0.006, z - 0.022),
                               M("ZincShelf"), bevel=0.0006, rot=(0, 0, 90 * sy))
    if header:
        m, r = LP.use("gondola_header")
        T.box((W, 0.03, 0.16), (0, 0, H + 0.08), M("PaintGreen"), bevel=0.004)
        T.quad(W - 0.03, 0.13, (0, -0.0155, H + 0.08), m, r)
        T.quad(W - 0.03, 0.13, (0, 0.0155, H + 0.08), m, r, rot=(0, 0, 180))


def _edge(W, sy, z, y, strip):
    """Shelf-edge ticket rail with its price strip, on the side that faces sy."""
    T.box((W - 0.064, 0.005, 0.032), (0, sy * (y + 0.0025), z - 0.004), M("PlasticLight"), bevel=0.001)
    m, r = LP.use(strip)
    T.quad(W - 0.07, 0.027, (0, sy * (y + 0.0053), z - 0.004), m, r, rot=(0, 0, 0 if sy < 0 else 180))


GONDOLA_A = (["cola_pet15", "water_still_pet15", "icetea_pet15", "water_sparkling_pet15"], ["chips_paprika", "chips_nature", "peanut_flips"],
             ["cereal_box", "noodle_cup", "noodle_cup_hot", "ravioli_tin", "soup_tin"], ["gummy_bears", "sour_sweets", "peanuts_bag", "pasta_bag"],
             ["biscuits_box", "tea_box", "jam_jar", "instant_coffee_jar", "tuna_tin"])
GONDOLA_B = (["beer_can", "beer_dark_can", "wine_red", "wine_white", "spirit_herb"], ["coffee_beans_bag", "cereal_box", "juice_apple_carton", "milk_carton"],
             ["chips_nature", "peanut_flips", "chips_paprika"], ["chocolate_bar", "chocolate_bar_dark", "candy_bar", "candy_bar_nut", "gum_pack"],
             ["energy_can", "icecoffee_can", "soda_lemon_can", "cola_zero_can", "smoothie_mango"])


def gondola_stock(W=1.25, deep=2, seed=11, fill=0.88):
    for side, plan in ((-1, GONDOLA_A), (1, GONDOLA_B)):
        mk = T.mark()
        for i, z in enumerate(GONDOLA_LEVELS):
            d = 0.43 if i == 0 else (0.34 if i < 3 else 0.30)
            PL.row(plan[i], -W / 2 + 0.05, W / 2 - 0.05, -(0.006 + d) + 0.025, z if i == 0 else z - 0.001, depth=d - 0.04, seg=8, max_deep=deep,
                   seed=seed + i + (side > 0) * 10, fill=fill)
        if side > 0:
            T.move(T.since(mk), rot=(0, 0, 180))


@asset("gondola_shelf", "shelves", "Double-sided gondola shelf bay 1.25 m (empty, for restocking)", dims=(1.25, 0.88, 1.76), tol=0.06, collider="box",
       budget=6000, interact="restock target: five levels per side")
def gondola_shelf():
    gondola_frame()


@asset("gondola_shelf_stocked", "shelves", "Double-sided gondola shelf bay, fully stocked", dims=(1.25, 0.88, 1.76), tol=0.06, collider="box",
       budget=90000, notes="benchmark", maxmats=16)
def gondola_shelf_stocked():
    gondola_frame()
    gondola_stock()
