"""
NIGHT SHIFT - shop fittings and product shapes, modelled in Blender.

  DrinksFridge  five-door glass-front cooler (6 m run): carcass, mullions, wire shelves, door frames, handles, kick grille
  Gondola       double-sided centre shelving (4 m): plinth, slotted uprights, back panels, shelves with lips and brackets
  WallShelf     single-sided wall shelving (3.25 m, five levels)
  Safe          floor safe behind the counter: door, hinges, keypad, spoke handle
  Products      unit product shapes (Bottle, Can, Cup, Bag, Jug, Cap) that the shop builder scales and stamps on the shelves

Run:  blender -b --factory-startup -P build_shop.py -- [fridge gondola wallshelf safe products]
Out:  Assets/_Project/Art/Models/Props/<id>.fbx / .json, BlenderSource/props/<id>.blend, BlenderSource/previews/prop_<id>.png

All dimensions are written in the Unity builder's local frame (x right, y up, z towards the customer) through ub()/U()
so shelf heights and depths match what VillageShop.cs fills with products. The glass panes, light strips, header boards
and price rails stay in the Unity builder (transparency, power cuts and text live there).
"""
import sys, os, math, json
import bpy, bmesh
from mathutils import Vector

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from ns_common import *
from build_props import Prop, U, box, lathe, cyl, tube, finish_prop, preview, grain_normal, OUT, BLEND


def ub(name, c, size, bevel=0.0, segs=2):
    """Box given by its Unity-frame centre and size (x, y, z)."""
    return box(name, tuple(U(*c)), (size[0], size[2], size[1]), bevel, segs)


def prism(name, poly_zy, x, thick):
    """Flat plate: polygon in the Unity (z, y) plane, centred on x, extruded thick along x (brackets, gussets)."""
    bm = bmesh.new()
    a = [bm.verts.new(U(x - thick / 2, y, z)) for z, y in poly_zy]
    b = [bm.verts.new(U(x + thick / 2, y, z)) for z, y in poly_zy]
    n = len(a)
    bm.faces.new(a)
    bm.faces.new(list(reversed(b)))
    for i in range(n):
        j = (i + 1) % n
        bm.faces.new((a[j], a[i], b[i], b[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bmesh(name, bm)


# ----------------------------------------------------------------------------------------- drinks fridge

FRIDGE_LEVELS = (0.16, 0.6, 1.04, 1.48)


def build_fridge(GRAIN, BRUSHED):
    """Origin on the floor at the middle of the run, doors face Unity +Z. Run 6.0 m, five 1.2 m doors."""
    P = Prop("DrinksFridge")
    body = P.M("Body", (0.022, 0.024, 0.027), 0.45, 0.3, GRAIN)
    inner = P.M("Inner", (0.72, 0.75, 0.78), 0.35, 0.0, GRAIN)
    wire = P.M("Wire", (0.62, 0.62, 0.62), 0.3, 1.0)
    rubber = P.M("Gasket", (0.008, 0.008, 0.009), 0.8)
    alu = P.M("Alu", (0.5, 0.51, 0.52), 0.35, 1.0, BRUSHED)
    dark = P.M("Grille", (0.008, 0.008, 0.009), 0.6)
    strip = P.M("PriceStrip", (0.78, 0.78, 0.75), 0.4)
    A = P.add
    L, n, dw = 6.0, 5, 1.2
    # carcass
    A(ub("plinth", (0, 0.07, 0.0), (L + 0.04, 0.14, 0.80), 0.006), body)
    for s in (-1, 1):
        A(ub(f"end{s}", (s * (L / 2 + 0.02), 1.155, 0.03), (0.04, 2.31, 0.88), 0.006), body)
        A(ub(f"endin{s}", (s * (L / 2 - 0.006), 1.115, -0.01), (0.012, 1.93, 0.74)), inner)
    A(ub("back", (0, 1.115, -0.38), (L, 1.95, 0.02)), inner)
    A(ub("floor", (0, 0.147, -0.01), (L, 0.014, 0.76)), inner)
    A(ub("ceiling", (0, 2.08, -0.01), (L, 0.02, 0.76)), inner)
    A(ub("canopy", (0, 2.2, 0.0), (L + 0.04, 0.22, 0.82), 0.008), body)
    A(ub("canopytrim", (0, 2.086, 0.40), (L, 0.012, 0.03), 0.003), alu)
    # evaporator housing along the inside top back, with a slotted face
    A(ub("evap", (0, 1.98, -0.30), (L - 0.04, 0.18, 0.14), 0.01), inner)
    for i in range(int(L / 0.1) - 1):
        x = -L / 2 + 0.1 + i * 0.1
        if abs((x + L / 2) % dw) < 0.09 or abs((x + L / 2) % dw - dw) < 0.09:
            continue
        A(ub(f"evslot{i}", (x, 1.98, -0.229), (0.06, 0.012, 0.004)), dark)
        A(ub(f"evslotb{i}", (x, 1.945, -0.229), (0.06, 0.012, 0.004)), dark)
    # mullions and shelf standards
    for i in range(n + 1):
        x = -L / 2 + i * dw
        xm = max(-L / 2 + 0.025, min(L / 2 - 0.025, x))
        A(ub(f"mullion{i}", (xm, 1.12, 0.385), (0.05, 1.94, 0.05), 0.004), body)
        A(ub(f"standard{i}", (xm, 1.1, -0.362), (0.028, 1.86, 0.014)), alu)
    for d in range(n):
        xc = -L / 2 + dw * (d + 0.5)
        w = dw - 0.08
        # wire shelves
        for li, y in enumerate(FRIDGE_LEVELS):
            top = y - 0.002
            for k, z in enumerate((0.335, -0.345)):
                A(ub(f"rail{d}_{li}_{k}", (xc, top - 0.004, z), (w, 0.008, 0.008)), wire)
            A(ub(f"under{d}_{li}", (xc, top - 0.011, 0.0), (w, 0.006, 0.006)), wire)
            nw = 16
            for k in range(nw):
                x = xc - w / 2 + 0.02 + (w - 0.04) * k / (nw - 1)
                A(ub(f"w{d}_{li}_{k}", (x, top - 0.0025, -0.005), (0.005, 0.005, 0.68)), wire)
            A(ub(f"strip{d}_{li}", (xc, top - 0.016, 0.343), (w, 0.034, 0.004)), strip)
            for s in (-1, 1):
                A(prism(f"br{d}_{li}_{s}", [(-0.35, top - 0.008), (0.33, top - 0.008), (0.33, top - 0.022), (-0.35, top - 0.06)],
                        xc + s * (w / 2 + 0.006), 0.004), alu)
        # door: aluminium frame around the pane (pane itself is built in Unity), gasket, handle, hinges
        fw, fz = 0.045, 0.44
        half = dw / 2 - 0.025 - fw / 2
        for s in (-1, 1):
            A(ub(f"dv{d}_{s}", (xc + s * half, 1.12, fz), (fw, 1.95, 0.04), 0.006), body)
            A(ub(f"dh{d}_{s}", (xc, 1.12 + s * (0.975 - fw / 2), fz), (2 * half - fw, fw, 0.04), 0.006), body)
            A(ub(f"gv{d}_{s}", (xc + s * (half - 0.005), 1.12, 0.414), (0.02, 1.9, 0.012)), rubber)
            A(ub(f"gh{d}_{s}", (xc, 1.12 + s * 0.94, 0.414), (2 * half, 0.02, 0.012)), rubber)
        hx = xc + half - 0.005
        A(tube(f"handle{d}", [tuple(U(hx, 0.86, 0.50)), tuple(U(hx, 1.15, 0.503)), tuple(U(hx, 1.44, 0.50))], 0.011, 4, 10), alu)
        for y in (0.9, 1.4):
            A(cyl(f"standoff{d}_{y}", tuple(U(hx, y, 0.48)), 0.007, 0.05, 10, rot=(90, 0, 0)), alu)
        for y in (0.2, 2.04):
            A(cyl(f"hinge{d}_{y}", tuple(U(xc - half - fw / 2 - 0.004, y, 0.452)), 0.011, 0.07, 12, bevel=0.002), alu)
        A(cyl(f"lock{d}", tuple(U(xc + half, 0.26, 0.461)), 0.009, 0.006, 12, rot=(90, 0, 0)), alu)
        # kick grille
        A(ub(f"grille{d}", (xc, 0.07, 0.4005), (dw - 0.12, 0.09, 0.003)), dark)
        for k in range(5):
            A(ub(f"louvre{d}_{k}", (xc, 0.036 + 0.017 * k, 0.404), (dw - 0.14, 0.005, 0.008)), body)
    return P


# ----------------------------------------------------------------------------------------- gondola

GONDOLA_LEVELS = (0.14, 0.54, 0.94, 1.34)


def build_gondola(GRAIN, BRUSHED):
    """Origin on the floor at the centre. Run 4.0 m along x, shelves on both faces (Unity +-Z), 0.96 m wide."""
    P = Prop("Gondola")
    white = P.M("Metal", (0.62, 0.62, 0.6), 0.5, 0.1, GRAIN)
    panel = P.M("BackPanel", (0.5, 0.5, 0.48), 0.6, 0.0, GRAIN)
    dark = P.M("Kick", (0.03, 0.03, 0.032), 0.6, 0.0, GRAIN)
    slot = P.M("Slot", (0.01, 0.01, 0.01), 0.7)
    A = P.add
    L = 4.0
    A(ub("kick", (0, 0.05, 0), (L - 0.02, 0.10, 0.84), 0.004), dark)
    A(ub("toprail", (0, 1.675, 0), (L + 0.04, 0.03, 0.09), 0.006), white)
    xs = [-2.0 + 0.015, -1.0, 0.0, 1.0, 2.0 - 0.015]
    for i, x in enumerate(xs):
        A(ub(f"upright{i}", (x, 0.88, 0), (0.03, 1.58, 0.08), 0.003), white)
        for s in (-1, 1):
            # the row of slots the brackets hook into
            for k in range(30):
                A(ub(f"slot{i}_{s}_{k}", (x, 0.2 + k * 0.048, s * 0.0405), (0.008, 0.022, 0.001)), slot)
    for i in range(4):
        xm = -1.5 + i
        A(ub(f"panel{i}", (xm, 0.88, 0), (0.97, 1.56, 0.014)), panel)
    for s in (-1, 1):
        A(ub(f"endcap{s}", (s * (L / 2 + 0.02), 0.85, 0), (0.04, 1.6, 0.96), 0.008), white)
        A(ub(f"endfoot{s}", (s * (L / 2 + 0.02), 0.03, 0), (0.05, 0.06, 0.98), 0.006), dark)
        for lv, y in enumerate(GONDOLA_LEVELS):
            top = y - 0.002
            A(ub(f"shelf{s}_{lv}", (0, top - 0.006, s * 0.242), (L - 0.02, 0.012, 0.426), 0.002), white)
            A(ub(f"lip{s}_{lv}", (0, top - 0.024, s * 0.447), (L - 0.02, 0.048, 0.006), 0.002), white)
            A(ub(f"backlip{s}_{lv}", (0, top + 0.012, s * 0.036), (L - 0.06, 0.024, 0.004)), white)
            if lv == 0:
                continue
            for i, x in enumerate(xs):
                xo = x + (0.02 if i == 0 else -0.02 if i == len(xs) - 1 else 0.0)
                A(prism(f"bracket{s}_{lv}_{i}", [(s * 0.04, top - 0.012), (s * 0.43, top - 0.012), (s * 0.43, top - 0.03), (s * 0.04, top - 0.13)],
                        xo, 0.004), white)
    return P


# ----------------------------------------------------------------------------------------- wall shelf

WALL_LEVELS = (0.12, 0.6, 1.05, 1.45, 1.85)


def build_wallshelf(GRAIN, BRUSHED):
    """Origin on the floor at the wall, middle of the run. 3.25 m wide, shelves reach 0.43 m into the room (+Z)."""
    P = Prop("WallShelf")
    white = P.M("Metal", (0.62, 0.62, 0.6), 0.5, 0.1, GRAIN)
    panel = P.M("BackPanel", (0.5, 0.5, 0.48), 0.6, 0.0, GRAIN)
    dark = P.M("Kick", (0.03, 0.03, 0.032), 0.6, 0.0, GRAIN)
    slot = P.M("Slot", (0.01, 0.01, 0.01), 0.7)
    A = P.add
    W = 3.25
    A(ub("kick", (0, 0.05, 0.21), (W - 0.02, 0.10, 0.38), 0.004), dark)
    A(ub("back", (0, 1.12, 0.017), (W, 2.2, 0.014)), panel)
    A(ub("cornice", (0, 2.235, 0.06), (W + 0.02, 0.05, 0.12), 0.008), white)
    xs = [-W / 2 + 0.015, -W / 6, W / 6, W / 2 - 0.015]
    for i, x in enumerate(xs):
        A(ub(f"upright{i}", (x, 1.12, 0.045), (0.03, 2.2, 0.04), 0.003), white)
        for k in range(42):
            A(ub(f"slot{i}_{k}", (x, 0.16 + k * 0.048, 0.0655), (0.008, 0.022, 0.001)), slot)
    for s in (-1, 1):
        A(ub(f"side{s}", (s * (W / 2 + 0.01), 1.12, 0.22), (0.02, 2.24, 0.44), 0.004), white)
    for lv, y in enumerate(WALL_LEVELS):
        top = y - 0.002
        A(ub(f"shelf{lv}", (0, top - 0.006, 0.222), (W - 0.02, 0.012, 0.416), 0.002), white)
        A(ub(f"lip{lv}", (0, top - 0.024, 0.427), (W - 0.02, 0.048, 0.006), 0.002), white)
        if lv == 0:
            continue
        for i, x in enumerate(xs):
            xo = x + (0.02 if i == 0 else -0.02 if i == len(xs) - 1 else 0.0)
            A(prism(f"bracket{lv}_{i}", [(0.065, top - 0.012), (0.42, top - 0.012), (0.42, top - 0.03), (0.065, top - 0.13)], xo, 0.004), white)
    return P


# ----------------------------------------------------------------------------------------- safe

def build_safe(GRAIN, BRUSHED):
    """Origin on the floor at the centre, door faces Unity +Z. 0.5 x 0.6 x 0.5 m."""
    P = Prop("Safe")
    paint = P.M("Paint", (0.05, 0.058, 0.055), 0.55, 0.35, GRAIN)
    door = P.M("Door", (0.07, 0.08, 0.076), 0.5, 0.4, GRAIN)
    black = P.M("Black", (0.008, 0.008, 0.009), 0.5)
    steel = P.M("Steel", (0.55, 0.55, 0.53), 0.3, 1.0, BRUSHED)
    key = P.M("Keys", (0.18, 0.18, 0.18), 0.5)
    lcd = P.M("Display", (0.01, 0.05, 0.02), 0.2, 0.0, None, emission=(0.02, 0.22, 0.06))
    led = P.M("Led", (0.3, 0.01, 0.01), 0.3, 0.0, None, emission=(0.5, 0.02, 0.02))
    brass = P.M("Brass", (0.55, 0.4, 0.14), 0.35, 1.0, BRUSHED)
    A = P.add
    A(ub("feet", (0, 0.02, -0.01), (0.46, 0.04, 0.42), 0.004), black)
    A(ub("body", (0, 0.32, -0.013), (0.5, 0.56, 0.466), 0.012, 3), paint)
    # door sits in a shadow gap: a dark recess plate, then the door slab proud of the body
    A(ub("recess", (0, 0.32, 0.2205), (0.456, 0.516, 0.003)), black)
    A(ub("door", (0, 0.32, 0.236), (0.44, 0.50, 0.03), 0.008, 3), door)
    for y in (0.16, 0.48):
        A(cyl(f"hinge{y}", tuple(U(-0.232, y, 0.238)), 0.012, 0.075, 14, bevel=0.003), steel)
    # keypad
    kx, ky = 0.105, 0.435
    A(ub("pad", (kx, ky, 0.253), (0.12, 0.19, 0.008), 0.004), black)
    A(ub("display", (kx, ky + 0.068, 0.2575), (0.09, 0.026, 0.002)), lcd)
    for r in range(4):
        for c in range(3):
            A(ub(f"k{r}{c}", (kx + (c - 1) * 0.032, ky + 0.03 - r * 0.028, 0.258), (0.024, 0.02, 0.005), 0.003), key)
    A(cyl("led", tuple(U(kx + 0.045, ky - 0.082, 0.2575)), 0.004, 0.003, 10, rot=(90, 0, 0)), led)
    # spoke handle
    hx, hy = -0.07, 0.33
    A(lathe("hub", tuple(U(hx, hy, 0.251)), [(0.034, 0), (0.034, 0.012), (0.024, 0.024), (0.012, 0.03), (0, 0.03)], 20, rot=(90, 0, 0)), steel)
    for k in range(3):
        a = math.radians(90 + 120 * k)
        ex, ey = hx + math.cos(a) * 0.085, hy + math.sin(a) * 0.085
        A(tube(f"spoke{k}", [tuple(U(hx, hy, 0.268)), tuple(U(ex, ey, 0.272))], 0.007, 2, 10), steel)
        A(lathe(f"knob{k}", tuple(U(ex, ey, 0.260)), [(0, 0), (0.011, 0.004), (0.014, 0.012), (0.011, 0.02), (0, 0.024)], 12, rot=(90, 0, 0)), black)
    A(ub("plate", (-0.07, 0.5, 0.2518), (0.13, 0.032, 0.002), 0.001), brass)
    A(cyl("keyhole", tuple(U(-0.07, 0.19, 0.2525)), 0.012, 0.004, 14, rot=(90, 0, 0)), steel)
    A(ub("keyslot", (-0.07, 0.19, 0.2548), (0.003, 0.012, 0.001)), black)
    return P


# ----------------------------------------------------------------------------------------- product shapes

def _u_around(bx, by):
    """Same wrap as MeshBuilder.Lathe with ModelKit.FrontStart: seam at the back, 0.5 at the front."""
    ux, uz = -bx, -by
    return ((math.atan2(uz, ux) + math.pi / 2) / (2 * math.pi)) % 1.0


def _uv_layer(me):
    lay = me.uv_layers.active or (me.uv_layers[0] if len(me.uv_layers) else me.uv_layers.new(name="UVMap"))
    me.uv_layers.active = lay
    return lay.data


def _uv_wrap(ob, vfun):
    me = ob.data
    uv = _uv_layer(me)
    for p in me.polygons:
        cos = [me.vertices[me.loops[li].vertex_index].co for li in p.loop_indices]
        us = [_u_around(c.x, c.y) if (abs(c.x) + abs(c.y)) > 1e-6 else None for c in cos]
        known = [u for u in us if u is not None]
        mid = sum(known) / len(known) if known else 0.5
        us = [mid if u is None else u for u in us]
        if max(us) - min(us) > 0.5:
            us = [u + 1.0 if u < 0.5 else u for u in us]
        for li, u, c in zip(p.loop_indices, us, cos):
            uv[li].uv = (u, vfun(c))


def _piecewise(pairs):
    def f(z):
        if z <= pairs[0][0]:
            return pairs[0][1]
        for (z0, v0), (z1, v1) in zip(pairs, pairs[1:]):
            if z <= z1:
                return v0 + (v1 - v0) * (z - z0) / max(z1 - z0, 1e-6)
        return pairs[-1][1]
    return f


def shape_bottle():
    """PET bottle in a unit box (r 0.5, height 1): petaloid-style base, recessed label panel, shoulder, neck ring, cap."""
    prof = [(0, 0.03), (0.2, 0.012), (0.34, 0.0), (0.45, 0.012), (0.5, 0.045), (0.5, 0.2), (0.482, 0.215), (0.482, 0.535),
            (0.5, 0.55), (0.5, 0.6), (0.47, 0.66), (0.39, 0.73), (0.28, 0.79), (0.2, 0.835), (0.168, 0.862), (0.168, 0.876),
            (0.2, 0.881), (0.2, 0.89), (0.168, 0.895), (0.168, 0.905), (0.212, 0.905), (0.218, 0.915), (0.218, 0.985),
            (0.2, 1.0), (0, 1.0)]
    ob = lathe("Bottle", (0, 0, 0), prof, 14)
    body = _piecewise([(0, 0.02), (0.215, 0.3), (0.535, 0.66), (0.9, 0.86)])
    def v(c):
        r = math.hypot(c.x, c.y)
        if c.z > 0.9049 and (r > 0.205 or c.z > 0.91):
            return 0.9 + (c.z - 0.905) / 0.095 * 0.09
        return body(c.z)
    _uv_wrap(ob, v)
    return ob


def shape_can():
    """Drinks can: domed base rim, straight wall, necked shoulder, seamed rim, recessed lid with a pull tab."""
    prof = [(0, 0.02), (0.3, 0.012), (0.36, 0.0), (0.41, 0.0), (0.47, 0.028), (0.5, 0.06), (0.5, 0.88), (0.47, 0.925),
            (0.43, 0.955), (0.43, 0.985), (0.445, 1.0), (0.42, 1.0), (0.405, 0.972), (0, 0.972)]
    can = lathe("Can", (0, 0, 0), prof, 14)
    wall = _piecewise([(0, 0.0), (0.06, 0.055), (0.88, 0.93), (1.0, 1.0)])
    _uv_wrap(can, lambda c: wall(c.z))
    tab = box("tab", (0.0, -0.12, 0.978), (0.16, 0.3, 0.01), 0.004)
    rivet = cyl("rivet", (0, 0.03, 0.977), 0.04, 0.012, 8)
    for o in (tab, rivet):
        _uv_wrap(o, lambda c: 0.975)
    ob = join([can, tab, rivet], "Can")
    return ob


def shape_cup():
    """Instant-noodle cup: stepped foot, tapered wall, rolled rim, foil lid with a pull flap."""
    prof = [(0, 0.012), (0.3, 0.012), (0.33, 0.0), (0.36, 0.0), (0.37, 0.03), (0.385, 0.035), (0.47, 0.9), (0.5, 0.905),
            (0.5, 0.94), (0.485, 0.955), (0.46, 0.955), (0, 0.965)]
    cup = lathe("Cup", (0, 0, 0), prof, 14)
    _uv_wrap(cup, lambda c: min(c.z, 0.97))
    flap = box("flap", (0.0, -0.5, 0.95), (0.2, 0.1, 0.006), 0.002, rot=(-25, 0, 0))
    _uv_wrap(flap, lambda c: 0.95)
    return join([cup, flap], "Cup")


def shape_bag():
    """Pillow bag: puffed faces with creases towards the seals, crimped saw-tooth seals top and bottom."""
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    nx, nz, seal = 10, 12, 0.07
    def depth(u, v):
        fx = 1.0 - abs(u * 2 - 1) ** 3
        fz = 1.0 - abs(v * 2 - 1) ** 4
        d = 0.5 * math.sqrt(max(0.0, fx * fz))
        crease = 1.0 - 0.16 * (abs(v * 2 - 1) ** 2) * (0.5 + 0.5 * math.cos(u * math.pi * 9))
        sag = 1.0 + 0.12 * (0.5 - v)                 # the contents sit low
        return d * crease * sag
    for side in (1, -1):                              # 1 = front (Blender -Y)
        grid = [[bm.verts.new(((i / nx) - 0.5, -side * depth(i / nx, j / nz), seal + (j / nz) * (1 - 2 * seal)))
                 for i in range(nx + 1)] for j in range(nz + 1)]
        for j in range(nz):
            for i in range(nx):
                q = (grid[j][i], grid[j][i + 1], grid[j + 1][i + 1], grid[j + 1][i])
                f = bm.faces.new(q if side == 1 else tuple(reversed(q)))
                for l in f.loops:
                    bx = l.vert.co.x
                    u = 0.5 + bx if side == 1 else 0.5 - bx
                    l[uvl].uv = (u, 0.06 + (l.vert.co.z - seal) / (1 - 2 * seal) * 0.88)
        # seals: thin strips with a saw-tooth outer edge
        for top in (True, False):
            z0 = 1 - seal if top else seal
            ns = nx * 2
            for i in range(ns):
                xa, xb = i / ns - 0.5, (i + 1) / ns - 0.5
                ta = (0.012 if i % 2 == 0 else 0.0)
                tb = (0.012 if (i + 1) % 2 == 0 else 0.0)
                za = (1.0 - ta) if top else ta
                zb = (1.0 - tb) if top else tb
                y = -side * 0.012
                vs = [bm.verts.new((xa, y, z0)), bm.verts.new((xb, y, z0)), bm.verts.new((xb, y, zb)), bm.verts.new((xa, y, za))]
                if not top:
                    vs = [vs[3], vs[2], vs[1], vs[0]]
                f = bm.faces.new(vs if side == 1 else list(reversed(vs)))
                for l in f.loops:
                    bx = l.vert.co.x
                    l[uvl].uv = (0.5 + bx if side == 1 else 0.5 - bx, l.vert.co.z)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    return obj_from_bmesh("Bag", bm)


def _uv_front(ob):
    """Planar label projection: front and back faces read left to right, sides take the edge columns."""
    me = ob.data
    uv = _uv_layer(me)
    for p in me.polygons:
        back = p.normal.y > 0.3
        for li in p.loop_indices:
            c = me.vertices[me.loops[li].vertex_index].co
            u = 0.5 - c.x if back else 0.5 + c.x
            uv[li].uv = (min(max(u, 0.02), 0.98), min(max(c.z, 0.0), 1.0) * 0.86)


def shape_jug():
    """Oil / washer-fluid canister body in a unit box: rounded body, sloped shoulder, grip. The cap is a separate shape."""
    parts = [box("jbody", (0, 0, 0.39), (1.0, 1.0, 0.78), 0.09, 3)]
    # shoulder: rises to the neck on the Unity +X side (Blender -X)
    bm = bmesh.new()
    poly = [(-0.5, 0.74), (0.5, 0.74), (0.5, 0.79), (-0.02, 0.92), (-0.42, 0.92), (-0.5, 0.86)]
    a = [bm.verts.new((x, -0.42, z)) for x, z in poly]
    b = [bm.verts.new((x, 0.42, z)) for x, z in poly]
    bm.faces.new(a); bm.faces.new(list(reversed(b)))
    for i in range(len(a)):
        j = (i + 1) % len(a)
        bm.faces.new((a[j], a[i], b[i], b[j]))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    parts.append(obj_from_bmesh("jshoulder", bm))
    parts.append(tube("jgrip", [(0.44, 0, 0.74), (0.4, 0, 0.9), (0.2, 0, 0.985), (-0.02, 0, 0.9)], 0.06, 5, 8))
    # moulded label panel edges on the faces
    for s in (-1, 1):
        parts.append(box(f"jpanel{s}", (0, s * 0.5, 0.36), (0.8, 0.02, 0.52), 0.008))
    ob = join(parts, "Jug")
    _uv_front(ob)
    return ob


def shape_cap():
    """Screw cap, unit box (r 0.5, height 1), knurled wall. Maps to the accent band at the top of a label."""
    segs = 20
    prof = [(0.5, 0.0), (0.5, 0.86), (0.44, 1.0), (0, 1.0)]
    ob = lathe("Cap", (0, 0, 0), prof, segs, cap_bottom=True)
    me = ob.data
    for v in me.vertices:                              # knurl: every other column pulled in
        r = math.hypot(v.co.x, v.co.y)
        if r > 0.49 and 0.0 <= v.co.z <= 0.87:
            k = round(math.atan2(v.co.y, v.co.x) / (2 * math.pi) * segs)
            if k % 2 == 0:
                v.co.x *= 0.93; v.co.y *= 0.93
    _uv_wrap(ob, lambda c: 0.9 + c.z * 0.09)
    return ob


def build_products(GRAIN, BRUSHED):
    P = Prop("Products")
    label = P.M("Label", (0.7, 0.7, 0.7), 0.5)
    P.manifest["readable"] = True
    objs, spacing = [], 1.6
    for i, fn in enumerate((shape_bottle, shape_can, shape_cup, shape_bag, shape_jug, shape_cap)):
        ob = fn()
        assign(ob, label)
        set_active(ob)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50 if ob.name == "Bag" else 34), keep_sharp_edges=True)
        objs.append(ob)
    P.manifest["shapes"] = {o.name: sum(len(p.vertices) - 2 for p in o.data.polygons) for o in objs}
    export_fbx(os.path.join(OUT, "Products.fbx"), objs)
    with open(os.path.join(OUT, "Products.json"), "w") as f:
        json.dump(P.manifest, f, indent=1)
    for i, o in enumerate(objs):                       # spread out for the .blend and the preview only
        o.location.x = (i - (len(objs) - 1) / 2) * spacing
    ensure_dir(BLEND)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, "Products.blend"))
    print(f"[prop] Products: {P.manifest['shapes']}")
    return objs


BUILDERS = {"fridge": (build_fridge, 2.3, 14.0), "gondola": (build_gondola, 1.7, 6.5), "wallshelf": (build_wallshelf, 2.3, 6.0),
            "safe": (build_safe, 0.6, 1.7), "products": (build_products, 1.0, 19.0)}


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    for pid in argv or list(BUILDERS.keys()):
        reset()
        GRAIN, BRUSHED = grain_normal()
        fn, h, dist = BUILDERS[pid]
        P = fn(GRAIN, BRUSHED)
        if isinstance(P, Prop):
            ob = finish_prop(P)
            preview(ob, P.id, h, views=(("front", 0), ("three_quarter", 35), ("side", 90)), dist=dist)
        else:
            preview(P[0], "Products", h, views=(("front", 0), ("three_quarter", 30)), dist=dist)
