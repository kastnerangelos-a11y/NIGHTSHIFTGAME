"""
Rigiblick station, last code-built pieces replaced (2026-12-18): forecourt canopy roof, the waist-high staff gate leaf at
the till, the office radio, the broken-bottle spill, the chained emergency exit, Sandra's cardigan on its hook and the
photo frame (flat + office). Atlas "StationFinish". Conventions as everywhere: metres, front = -Y, z = 0 floor / bottom.
"""
import math
import numpy as np
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK
from assets_apartment_rooms import garment

A = "StationFinish"
GREEN = (0.08, 0.35, 0.22)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, A)


def lab(lid, w, h, at, rot=(0, 0, 0), part="main"):
    m, r = LP.use(lid)
    return T.quad(w, h, at, m, r, rot=rot, part=part, name="label")


# ================================================================================================ artwork

L("sf_canopy_band", 1200, 60, [("fill", GREEN), ("rect", 0.0, 0.0, 1.0, 0.06, (0.05, 0.25, 0.15), 0),
                               ("line", 0.335, 0.30, 0.355, 0.72, 0.05, WHITE), ("line", 0.355, 0.72, 0.372, 0.48, 0.05, WHITE),
                               ("line", 0.372, 0.48, 0.385, 0.62, 0.05, WHITE), ("line", 0.385, 0.62, 0.405, 0.30, 0.05, WHITE),
                               ("text", "RIGIBLICK", 0.53, 0.52, 0.62, WHITE, "black", "c", 0.22),
                               ("text", "Tankstelle · Shop 24h", 0.80, 0.48, 0.34, (0.80, 0.92, 0.84), "bold", "c", 0.2)], 0.3)
L("sf_staff_only", 200, 44, [("fill", (0.95, 0.95, 0.93)), ("rect", 0.03, 0.1, 0.94, 0.8, (0.95, 0.95, 0.93), 0.1),
                             ("text", "STAFF ONLY", 0.5, 0.5, 0.58, (0.72, 0.08, 0.07), "black", "c", 0.9)], 0.2)
L("sf_radio_dial", 220, 60, [("fill", (0.95, 0.78, 0.45))] +
  [("line", 0.08 + i * 0.0525, 0.62, 0.08 + i * 0.0525, 0.88 if i % 4 == 0 else 0.76, 0.012, (0.25, 0.15, 0.05)) for i in range(17)] +
  [("text", s, 0.08 + k * 0.21, 0.32, 0.26, (0.25, 0.15, 0.05), "bold", "c", 0.2) for k, s in enumerate(("88", "92", "96", "100", "104"))] +
  [("line", 0.47, 0.10, 0.47, 0.95, 0.018, (0.75, 0.08, 0.05))], 0.2)
L("sf_radio_brand", 120, 30, [("fill", (0.12, 0.12, 0.12)), ("text", "ALPINA  RT-2", 0.5, 0.5, 0.6, (0.85, 0.78, 0.55), "bold", "c", 0.9)], 0.2)
L("sf_kola_scrap", 80, 60, [("fill", (0.78, 0.07, 0.06)), ("text", "KO", 0.45, 0.5, 0.7, WHITE, "impact", "c", 0.8)], 0.2)
_ph = [("fill", (0.62, 0.72, 0.80)), ("rect", 0.0, 0.0, 1.0, 0.45, (0.55, 0.60, 0.52), 0),
       ("line", 0.0, 0.45, 0.30, 0.78, 0.10, (0.50, 0.55, 0.58)), ("line", 0.30, 0.78, 0.55, 0.52, 0.10, (0.50, 0.55, 0.58)),
       ("line", 0.45, 0.52, 0.75, 0.88, 0.10, (0.58, 0.62, 0.66)), ("line", 0.75, 0.88, 1.0, 0.60, 0.10, (0.58, 0.62, 0.66)),
       ("line", 0.70, 0.84, 0.80, 0.84, 0.03, (0.92, 0.93, 0.94)),
       ("circle", 0.40, 0.58, 0.045, (0.80, 0.66, 0.55)), ("rect", 0.355, 0.20, 0.09, 0.34, (0.70, 0.20, 0.15), 0.2),
       ("circle", 0.58, 0.60, 0.045, (0.82, 0.68, 0.56)), ("rect", 0.535, 0.20, 0.09, 0.36, (0.15, 0.25, 0.45), 0.2)]
L("sf_photo_rigi", 120, 160, _ph, 0.6)


# ================================================================================================ canopy roof

@asset("canopy_roof", "exterior", "Forecourt canopy roof 17 x 11 m: composite fascia with brand band, coping, drip edge, panelled soffit",
       dims=(17.0, 11.0, 0.73), tol=0.03, collider="box", budget=20000, maxmats=8,
       notes="origin = centre of the soffit (underside); sits on the four canopy_column_cladding at 5.15 m; downlights are separate (canopy_downlight)")
def canopy_roof():
    W, D, H = 17.0, 11.0, 0.70
    white, alu, dark = M.paint("CanopyFasciaWhite", (0.88, 0.88, 0.86)), M("Aluminium"), M("SteelDark")
    soffit = M.paint("CanopySoffit", (0.80, 0.80, 0.78))
    T.box((W - 0.1, D - 0.1, 0.52), (0, 0, 0.09 + 0.26), M.paint("CanopyCore", (0.55, 0.55, 0.55)), bevel=0.01, name="slab")
    # fascia: four composite panels, the long sides carry the brand band
    for sy in (-1, 1):
        T.box((W, 0.05, H), (0, sy * (D / 2 - 0.025), H / 2), white, bevel=0.006, name="fascia")
        T.box((W - 0.3, 0.012, 0.42), (0, sy * (D / 2 + 0.006), 0.36), M.paint("CanopyGreen", GREEN), bevel=0.003, name="band")
        for k in (-1, 1):
            lab("sf_canopy_band", 7.6, 0.38, (k * 4.1, sy * (D / 2 + 0.0135), 0.36), rot=(0, 0, 0 if sy < 0 else 180))
    for sx in (-1, 1):
        T.box((0.05, D - 0.1, H), (sx * (W / 2 - 0.025), 0, H / 2), white, bevel=0.006, name="fascia")
        T.box((0.012, D - 0.4, 0.10), (sx * (W / 2 + 0.006), 0, 0.36), M.paint("CanopyGreen", GREEN), bevel=0.003, name="stripe")
    # coping on top, drip edge below, panel joints in the fascia
    for sy in (-1, 1):
        T.box((W + 0.04, 0.09, 0.03), (0, sy * (D / 2 - 0.025), H + 0.015), alu, bevel=0.004, name="coping")
        T.box((W + 0.02, 0.07, 0.025), (0, sy * (D / 2 - 0.02), 0.0125), alu, bevel=0.004, name="drip")
        for x in np.linspace(-W / 2 + 2.125, W / 2 - 2.125, 7):
            if abs(x) > 0.5:
                T.box((0.012, 0.004, H - 0.02), (x, sy * (D / 2 + 0.002), H / 2), dark, bevel=0, name="joint")
    for sx in (-1, 1):
        T.box((0.09, D + 0.04, 0.03), (sx * (W / 2 - 0.025), 0, H + 0.015), alu, bevel=0.004, name="coping")
        T.box((0.07, D, 0.025), (sx * (W / 2 - 0.02), 0, 0.0125), alu, bevel=0.004, name="drip")
    # soffit: long panels with shadow gaps, a service hatch and four corner spouts
    T.box((W - 0.12, D - 0.12, 0.02), (0, 0, 0.01), soffit, bevel=0.002, name="soffit")
    for x in np.arange(-W / 2 + 0.6, W / 2 - 0.3, 0.6):
        T.box((0.008, D - 0.14, 0.003), (x, 0, 0.0015), dark, bevel=0, name="gap")
    T.box((0.62, 0.62, 0.006), (6.0, -4.0, 0.003), M.paint("CanopyHatch", (0.74, 0.74, 0.72)), bevel=0.002, name="hatch")
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.tube([(sx * (W / 2 - 0.3), sy * (D / 2 - 0.3), 0.3), (sx * (W / 2 + 0.05), sy * (D / 2 - 0.3), 0.3), (sx * (W / 2 + 0.18), sy * (D / 2 - 0.3), 0.22)],
                   0.035, (0, 0, 0), alu, seg=10, smooth=3, name="spout")


# ================================================================================================ till: staff gate leaf

@asset("staff_gate_leaf", "checkout", "Waist-high swing leaf of the till-area saloon gate: steel hinge post, green panel, laminate top rail, STAFF ONLY plate",
       dims=(0.70, 0.07, 1.01), tol=0.06, collider="box", budget=3000,
       notes="hinge post at the origin, the leaf runs towards -X (Unity +X); SwingGate turns the parent about the post; both faces carry the plate")
def staff_gate_leaf():
    Lw = 0.68
    green = M.paint("CounterGreen", (0.10, 0.30, 0.20))
    T.cyl(0.018, 1.0, (0, 0, 0.5), M("SteelBrushed"), seg=14, bevel=0.003, name="post")
    T.cyl(0.021, 0.012, (0, 0, 1.0), M("SteelBrushed"), seg=14, bevel=0.003, name="cap")
    for z in (0.20, 0.85):
        T.box((0.05, 0.034, 0.04), (-0.025, 0, z), M("SteelBrushed"), bevel=0.004, name="hinge_strap")
    T.box((Lw - 0.02, 0.028, 0.72), (-(Lw / 2 + 0.01), 0, 0.56), green, bevel=0.006, name="panel")
    T.box((Lw - 0.01, 0.07, 0.035), (-(Lw / 2 + 0.005), 0, 0.955), M("LaminateBeech"), bevel=0.008, name="top_rail")
    T.box((Lw - 0.04, 0.032, 0.03), (-Lw / 2, 0, 0.19), M("SteelBrushed"), bevel=0.003, name="kick_rail")
    T.box((Lw - 0.06, 0.006, 0.006), (-Lw / 2, 0, 0.20), M("Rubber"), bevel=0, name="bumper")
    for sy in (-1, 1):
        T.box((0.42, 0.003, 0.09), (-Lw / 2, sy * 0.0155, 0.72), M("PaintWhite"), bevel=0.001, name="plate")
        lab("sf_staff_only", 0.40, 0.085, (-Lw / 2, sy * 0.0172, 0.72), rot=(0, 0, 0 if sy < 0 else 180))
        for dx in (-0.19, 0.19):
            T.cyl(0.004, 0.003, (-Lw / 2 + dx, sy * 0.0172, 0.72), M("Chrome"), seg=8, axis='y', bevel=0.001, name="screw")


# ================================================================================================ office radio

@asset("radio_portable", "office", "Old portable radio: red-brown cabinet, speaker grille, tuning scale, knobs, carry handle, telescopic aerial",
       dims=(0.30, 0.11, 0.27), tol=0.12, collider="box", budget=4000,
       notes="front -Y; the dial window is at x +0.07 (Unity -0.07), z 0.11; Unity adds the dial glow light in front of it")
def radio_portable():
    body = M.paint("RadioCabinet", (0.50, 0.17, 0.12))
    T.rbox((0.28, 0.10, 0.16), (0, 0, 0.08), body, radius=0.018, name="cabinet")
    T.box((0.272, 0.094, 0.006), (0, 0, 0.003), M("Rubber"), bevel=0.002, name="foot")
    T.frame((0.135, 0.12), 0.008, 0.006, (-0.06, -0.051, 0.08), M("Chrome"), name="grille_frame")
    T.box((0.122, 0.004, 0.108), (-0.06, -0.049, 0.08), M.paint("RadioCloth", (0.10, 0.09, 0.08)), bevel=0.001, name="grille")
    for i in range(9):
        T.box((0.118, 0.002, 0.003), (-0.06, -0.0515, 0.035 + i * 0.011), M("Chrome"), bevel=0, name="bar")
    T.box((0.10, 0.004, 0.04), (0.07, -0.050, 0.115), M.glow("RadioDialGlow", (0.9, 0.6, 0.25)), bevel=0.001, name="dial_back")
    lab("sf_radio_dial", 0.094, 0.034, (0.07, -0.0525, 0.115))
    lab("sf_radio_brand", 0.06, 0.014, (0.07, -0.0505, 0.150))
    for x in (0.045, 0.095):
        T.cyl(0.013, 0.014, (x, -0.057, 0.055), M("PlasticBlack"), seg=16, axis='y', bevel=0.002, name="knob")
        T.box((0.002, 0.003, 0.010), (x, -0.0645, 0.06), M("Chrome"), bevel=0, name="knob_mark")
    for x in (-0.02, 0.02, 0.06):
        T.box((0.016, 0.012, 0.008), (x + 0.05, 0.0, 0.163), M("PlasticBlack"), bevel=0.002, name="key")
    T.tube([(-0.11, 0, 0.16), (-0.10, 0, 0.215), (0.10, 0, 0.215), (0.11, 0, 0.16)], 0.007, (0, 0, 0), M("Chrome"), seg=8, smooth=4, name="handle")
    # telescopic aerial, pushed in and tilted back (the radio stands under the CCTV monitors)
    a = math.radians(20)
    x0, z0 = 0.12, 0.16
    T.cyl(0.0035, 0.10, (x0 + math.sin(a) * 0.05, 0.03, z0 + math.cos(a) * 0.05), M("Chrome"), seg=8, rot=(0, 20, 0), bevel=0.0005, name="aerial")
    T.cyl(0.004, 0.004, (x0 + math.sin(a) * 0.10, 0.03, z0 + math.cos(a) * 0.10), M("Chrome"), seg=8, rot=(0, 20, 0), bevel=0.001, name="tip")

# ================================================================================================ spill: broken bottle

@asset("glass_shards_cap", "shop", "Broken cola bottle on the floor: base, neck, scattered shards, red cap and a torn label scrap",
       dims=(0.62, 0.46, 0.06), tol=0.25, collider="none", budget=3000,
       notes="lies on the floor (z = 0) in the cola puddle; Unity keeps the Spill trigger and puddle")
def glass_shards_cap():
    T.no_collider()
    g = M("GlassFrosted")
    rng = np.random.default_rng(31)
    # bottle base (a jagged ring) and the neck with its thread
    T.cyl(0.033, 0.045, (0.05, 0.02, 0.0225), g, seg=16, bevel=0.002, name="base")
    T.tube([(-0.18, 0.12, 0.016), (-0.10, 0.13, 0.018)], 0.014, (0, 0, 0), g, seg=10, smooth=0, name="neck")
    T.cyl(0.016, 0.012, (-0.185, 0.12, 0.016), M("GlassClear"), seg=12, axis='x', bevel=0.001, name="lip")
    for i in range(14):
        a, rr = rng.uniform(0, 2 * math.pi), rng.uniform(0.05, 0.28)
        x, y = 0.05 + math.cos(a) * rr, 0.02 + math.sin(a) * rr * 0.8
        s = rng.uniform(0.012, 0.035)
        pts = [(math.cos(t) * s * rng.uniform(0.5, 1.2), math.sin(t) * s * rng.uniform(0.4, 1.0)) for t in np.linspace(0, 2 * math.pi, 4, endpoint=False)]
        T.extrude(pts, 0.002, (x, y, 0.0005 + (i % 3) * 0.0015), g, bevel=0, rot=(90 + rng.uniform(-6, 6), rng.uniform(-6, 6), rng.uniform(0, 360)), name="shard")
    T.lathe([(0.0, 0.0), (0.0145, 0.0), (0.0145, 0.011), (0.012, 0.0125), (0.0, 0.0125)], (0.26, -0.15, 0), M.paint("CapRed", (0.75, 0.1, 0.1)), seg=18, name="cap")
    lab("sf_kola_scrap", 0.06, 0.045, (-0.06, -0.12, 0.0012), rot=(-90, 0, 23))


# ================================================================================================ chained exit

@asset("chain_padlock", "storage", "Steel chain looped through the panic bar of the emergency exit, closed with a brass padlock",
       dims=(0.98, 0.026, 0.13), tol=0.2, collider="none", budget=7000, hang=True,
       notes="origin = middle of the chain line at the bar height; the chain sags 6 cm; the lock hangs at x -0.30 (Unity +0.30)")
def chain_padlock():
    T.no_collider()
    mk = T.mark()
    steel = M("SteelBrushed")
    n = 44
    for i in range(n):
        u = i / (n - 1)
        x = -0.47 + 0.94 * u
        z = -0.06 * (1 - (2 * u - 1) ** 2)
        slope = math.degrees(math.atan2(-0.06 * -2 * (2 * u - 1) * 2, 0.94))
        T.torus(0.011, 0.0028, (x, 0, z), steel, seg=10, rseg=5, rot=(90 if i % 2 else 0, -slope, 0), name="link")
    # padlock hanging from the chain
    lx, lz = -0.30, -0.06 * (1 - (2 * ((-0.30 + 0.47) / 0.94) - 1) ** 2)
    T.torus(0.016, 0.0035, (lx, 0, lz - 0.012), steel, seg=14, rseg=6, rot=(90, 0, 0), arc=200, name="shackle")
    T.rbox((0.05, 0.022, 0.055), (lx, 0, lz - 0.055), M("Brass"), radius=0.008, name="lock_body")
    T.box((0.004, 0.002, 0.012), (lx, -0.0115, lz - 0.065), M("SteelDark"), bevel=0, name="keyway")
    T.move(T.since(mk), by=(0, 0, -0.0137))      # hanging asset: the top of the links at z = 0


# ================================================================================================ Sandra's cardigan

@asset("cardigan_on_hook", "office", "Beige knitted cardigan with buttons and pockets hanging by its collar on a single wall hook",
       dims=(0.62, 0.16, 0.74), tol=0.15, collider="box", budget=8000, wall=True,
       notes="wall asset: back at y = 0, z = 0 the hem; the hook sits at z 0.70")
def cardigan_on_hook():
    knit = M.fabric("CardiganKnit", (0.52, 0.42, 0.30))
    rib = M.fabric("CardiganRib", (0.44, 0.35, 0.25))
    T.box((0.05, 0.006, 0.09), (0, -0.003, 0.70), M("SteelBrushed"), bevel=0.002, name="hook_plate")
    T.tube([(0, -0.006, 0.68), (0, -0.05, 0.68), (0, -0.065, 0.70), (0, -0.06, 0.72)], 0.004, (0, 0, 0), M("SteelBrushed"), seg=6, smooth=3, name="hook")
    t = 0.06
    garment((0, -0.075, 0.665), knit, w=0.42, h=0.60, t=t, sleeve=0.55, so=0.03, collar=rib, hem=rib, seed=11, swing=4, lean=-4)
    for k in range(5):
        T.cyl(0.007, 0.004, (0.018, -0.075 - t / 2 - 0.012, 0.56 - k * 0.11), M.paint("ButtonBrown", (0.30, 0.20, 0.12)), seg=10, axis='y', bevel=0.001, name="button")
    T.box((0.006, 0.004, 0.56), (0.0, -0.075 - t / 2 - 0.009, 0.33), rib, bevel=0.001, name="placket")
    for sx in (-1, 1):
        T.box((0.12, 0.006, 0.12), (sx * 0.11, -0.075 - t / 2 - 0.008, 0.16), knit, bevel=0.004, name="pocket")
    T.box((0.05, 0.012, 0.03), (0, -0.075 - t / 2 - 0.006, 0.08 + 0.13), M.paint("ReceiptPaper", (0.95, 0.94, 0.90)), bevel=0.001, rot=(0, 0, 8), name="receipt_corner")


# ================================================================================================ photo frame

@asset("photo_frame_desk", "office", "Desk photo frame with easel back: you and Dome on the Rigi Kulm, slightly faded",
       dims=(0.135, 0.09, 0.17), tol=0.15, collider="box", budget=1500,
       notes="front -Y, tilted back 10 deg on its easel; used in the flat (PhotoFrame) and on bad nights in the station office")
def photo_frame_desk():
    wood = M.paint("FrameWalnut", (0.25, 0.16, 0.10))
    mk = T.mark()
    T.frame((0.13, 0.165), 0.014, 0.014, (0, 0, 0.0825), wood, name="frame")
    lab("sf_photo_rigi", 0.102, 0.137, (0, -0.002, 0.0825))
    (T.box((0.104, 0.003, 0.139), (0, 0.004, 0.0825), M.paint("FrameBack", (0.30, 0.24, 0.18)), bevel=0.0005, name="back"))
    T.move(T.since(mk), rot=(-10, 0, 0))
    T.box((0.03, 0.004, 0.10), (0, 0.068, 0.05), M.paint("FrameBack", (0.30, 0.24, 0.18)), bevel=0.001, rot=(28, 0, 0), name="easel")
