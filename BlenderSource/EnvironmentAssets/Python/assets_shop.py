"""
Shop floor fixtures of the Rigiblick Tankstelle & Shop: shelving system, refrigeration, and the small things
that make a 24 h shop believable (baskets, signs, ceiling fittings, safety equipment, the Bancomat).

Printed artwork of this module lives in the atlas 'Shop'. All brands, papers, banks and texts are invented.
"""
import math
import numpy as np
import bpy, bmesh
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
import products_lib as PL
import catalog, signage
from label_painter import WHITE, BLACK, CREAM
from assets_benchmark import wire_shelf, offset, FRIDGE_SHELVES, FRIDGE_STOCK

G = signage.G
RED = (0.78, 0.08, 0.07); YEL = (0.97, 0.82, 0.10); NAVY = (0.06, 0.12, 0.30); SKY = (0.36, 0.66, 0.86)
GOLD = (0.90, 0.75, 0.20); TEAL = (0.05, 0.45, 0.46); ORANGE = (0.93, 0.47, 0.06); PAPER = (0.90, 0.89, 0.84)
INK = (0.10, 0.10, 0.11); GREY = (0.45, 0.46, 0.47); EXITG = (0.02, 0.52, 0.26); PURPLE = (0.38, 0.14, 0.46)
BANK = (0.05, 0.27, 0.50)


def L(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, "Shop")


# ================================================================================================ own tools
# T.quad recalculates the normal of its single face, which flips quads that face +Y or lean back. These tools
# keep the winding they are built with, so printed faces are correct in Unity (back-face culling) as well.

def _emit(name, bm, mat, at, rot, part):
    lay = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
    for f in bm.faces:
        f[lay] = 1
    bm.transform(T.xf(at, rot))
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(mat)
    ob["part"] = part
    T.CUR.objs.append(ob)
    return ob


def glow_use(lid):
    """(material, rect) of a label of this module as a self-lit face (light boxes, screens)."""
    _, r = LP.use(lid)
    l = LP.LABELS[lid]
    page = max(0, LP._layout[l["atlas"]][lid][0])
    return M.atlas(f"Atlas_{l['atlas']}{page}Glow", LP.page_path(l["atlas"], page), emission=True), r


def _mr(lid, glow, crop):
    m, r = (glow_use if glow and LP.LABELS[lid]["atlas"] != "Screens" else LP.use)(lid)
    return m, (LP.sub(r, *crop) if crop else r)


def quad(w, h, at, lid, rot=(0, 0, 0), part="main", glow=False, crop=None):
    """Printed face in the XZ plane facing -Y; rot=(-90, 0, 0) lays it face-up with its top towards +Y."""
    m, (u0, v0, u1, v1) = _mr(lid, glow, crop)
    bm = bmesh.new()
    uv = T._uv(bm)
    f = bm.faces.new([bm.verts.new(c) for c in ((-w / 2, 0, -h / 2), (w / 2, 0, -h / 2), (w / 2, 0, h / 2), (-w / 2, 0, h / 2))])
    for l, c in zip(f.loops, ((u0, v0), (u1, v0), (u1, v1), (u0, v1))):
        l[uv].uv = c
    return _emit("print", bm, m, at, rot, part)


def disc(r, at, lid, rot=(0, 0, 0), part="main", glow=False, n=32):
    """Round printed face (the circle inscribed in the label) facing -Y."""
    m, (u0, v0, u1, v1) = _mr(lid, glow, None)
    bm = bmesh.new()
    uv = T._uv(bm)
    ring = [bm.verts.new((r * math.cos(2 * math.pi * i / n), 0, r * math.sin(2 * math.pi * i / n))) for i in range(n)]
    f = bm.faces.new(ring)
    for l in f.loops:
        l[uv].uv = (u0 + (u1 - u0) * (0.5 + l.vert.co.x / (2 * r)), v0 + (v1 - v0) * (0.5 + l.vert.co.z / (2 * r)))
    return _emit("print", bm, m, at, rot, part)


def price_rail(x0, x1, y, z, strip="price_a", part="main"):
    """Shelf-edge ticket rail with its price strip. y = front edge of the shelf, z = shelf surface."""
    w, xc = x1 - x0, (x0 + x1) / 2
    T.box((w, 0.005, 0.032), (xc, y - 0.0025, z - 0.014), M("PlasticLight"), bevel=0.001, part=part)
    quad(w - 0.006, 0.027, (xc, y - 0.0053, z - 0.014), strip, part=part, crop=(0, 0, min(1.0, w / 0.94), 1))


def shelf(w, d, y_back, z, strip, mat=None):
    """Steel shelf on two brackets: surface at z, rear edge at y_back, ticket rail in front."""
    T.box((w, d, 0.02), (0, y_back - d / 2, z - 0.01), mat or M("PaintWhite"), bevel=0.003)
    for sx in (-1, 1):
        T.extrude([(0, 0), (d - 0.02, 0), (d - 0.02, -0.02), (0, -0.085)], 0.003, (sx * (w / 2 - 0.004), y_back, z - 0.02), M("ZincShelf"),
                  bevel=0.0006, rot=(0, 0, -90))
    price_rail(-w / 2, w / 2, y_back - d, z, strip)


def lay(pid, c, yaw, tilt=(0.0, 0.0), seg=8, part="main"):
    """Lays a bag face-up: c = middle of the bag at its underside, yaw in degrees."""
    w, d, h = PL.size(pid)
    a = math.radians(yaw)
    at = (c[0] + math.sin(a) * h / 2, c[1] - math.cos(a) * h / 2, c[2] + d / 2)
    return PL.put(pid, at, (-90 + tilt[0], tilt[1], yaw), seg, part)


def lay_box(pid, c, yaw=0.0, seg=8, part="main"):
    """Lays a printed box on its back (artwork up): c = middle of the underside."""
    return lay(pid, c, yaw, seg=seg, part=part)        # products turn about their foot point, boxes included


# ================================================================================================ artwork: shelving

def _header(lid, text, base=G, ink=WHITE, bar=GOLD):
    L(lid, 900, 130, [("fill", base), ("rect", 0, 0, 1, 0.08, bar), ("text", text, 0.5, 0.55, 0.40, ink, "black", "c", 0.92)])


_header("shop_hdr_wall", "VORRAT  ·  FRÜHSTÜCK  ·  KONSERVEN")
_header("shop_hdr_peg", "KIOSK  ·  ZUBEHÖR  ·  SÜSSES")
L("shop_hdr_mag", 900, 80, [("fill", G), ("text", "ZEITUNGEN  ·  ZEITSCHRIFTEN  ·  JOURNAUX", 0.5, 0.5, 0.42, WHITE, "black", "c", 0.92)])
L("shop_hdr_imp", 760, 76, [("fill", G), ("rect", 0, 0, 1, 0.1, GOLD), ("text", "FÜR UNTERWEGS  ·  POUR LA ROUTE", 0.5, 0.56, 0.42, WHITE, "black", "c", 0.9)])
L("shop_hdr_promo", 640, 200, [("fill", RED), ("stripes", -0.02, 0.0, 1.04, 1.0, 16, (0.70, 0.06, 0.06), 0.04), ("rect", 0, 0, 1, 0.09, YEL),
                               ("text", "AKTION", 0.36, 0.56, 0.52, YEL, "impact", "c", 0.60), ("circle", 0.84, 0.55, 0.40, YEL),
                               ("text", "2 für", 0.84, 0.74, 0.13, RED, "black", "c", 0.18), ("text", "5.–", 0.84, 0.46, 0.30, RED, "impact", "c", 0.20)])
L("shop_price_card", 300, 200, [("fill", YEL), ("rect", 0, 0.76, 1, 0.24, RED), ("text", "CHNUSPERLI CHIPS", 0.5, 0.88, 0.11, WHITE, "black", "c", 0.9),
                                ("text", "2 für", 0.26, 0.46, 0.16, INK, "black", "c", 0.36), ("text", "5.–", 0.68, 0.44, 0.44, RED, "impact", "c", 0.5),
                                ("text", "statt 7.90  ·  nur solange Vorrat", 0.5, 0.09, 0.07, INK, "bold", "c", 0.9)])
L("shop_wobbler", 160, 160, [("fill", YEL), ("circle", 0.5, 0.5, 0.46, RED), ("circle", 0.5, 0.5, 0.40, YEL), ("text", "NEU", 0.5, 0.56, 0.24, RED, "impact", "c", 0.6),
                             ("text", "im Sortiment", 0.5, 0.32, 0.08, INK, "bold", "c", 0.56)])
L("shop_dump_sign", 300, 150, [("fill", RED), ("rect", 0.03, 0.06, 0.94, 0.88, YEL, 0.05), ("text", "RESTPOSTEN", 0.5, 0.74, 0.17, RED, "black", "c", 0.84),
                               ("text", "jedes Stück", 0.3, 0.36, 0.12, INK, "bold", "c", 0.4), ("text", "1.–", 0.72, 0.34, 0.40, RED, "impact", "c", 0.4)])
L("shop_pegholes", 250, 250, [("fill", (0.84, 0.83, 0.78))] + [("circle", (i + 0.5) / 10, (j + 0.5) / 10, 0.013, (0.10, 0.10, 0.10)) for i in range(10) for j in range(10)], 0.2)


def _blister(lid, brand, sub, base, accent, ink, extra):
    L(lid, 200, 310, [("fill", base), ("rect", 0, 0.70, 1, 0.20, accent), ("rect", 0.36, 0.925, 0.28, 0.035, (0.25, 0.25, 0.25), 0.017),
                      ("text", brand, 0.5, 0.80, 0.085, ink, "impact", "c", 0.86), ("text", sub, 0.5, 0.045, 0.036, ink, "bold", "c", 0.9)] + extra, 0.5)


_blister("shop_bl_batt", "VOLTA", "4 × AA  Alkaline  1.5 V", (0.07, 0.07, 0.09), ORANGE, WHITE, [("icon", "bolt", 0.84, 0.62, 0.05, ORANGE)])
_blister("shop_bl_cable", "LADIX", "USB-C Ladekabel  1 m", (0.92, 0.93, 0.95), (0.10, 0.35, 0.75), WHITE,
         [("text", "USB-C Ladekabel  1 m", 0.5, 0.045, 0.036, NAVY, "bold", "c", 0.9), ("rect", 0, 0, 1, 0.012, (0.10, 0.35, 0.75))])
_blister("shop_bl_lighter", "ZÜNDI", "2 Feuerzeuge  nachfüllbar", (0.80, 0.10, 0.08), YEL, INK, [("icon", "flame", 0.5, 0.62, 0.045, YEL, RED)])
_blister("shop_bl_air", "TANNEDUFT", "Duftbaum fürs Auto", (0.88, 0.92, 0.84), (0.08, 0.36, 0.18), WHITE,
         [("poly", [(0.5, 0.64), (0.30, 0.46), (0.42, 0.46), (0.22, 0.30), (0.40, 0.30), (0.18, 0.13), (0.82, 0.13), (0.60, 0.30), (0.78, 0.30), (0.58, 0.46), (0.70, 0.46)], (0.08, 0.36, 0.18)),
          ("rect", 0.46, 0.08, 0.08, 0.06, (0.30, 0.17, 0.09)), ("text", "Duftbaum fürs Auto", 0.5, 0.045, 0.036, (0.08, 0.36, 0.18), "bold", "c", 0.9)])


def _mag(lid, title, sub, base, accent, ink, font, icon, lines, price):
    el = [("grad", tuple(v * 0.7 for v in base), base), ("rect", 0.06, 0.20, 0.88, 0.52, accent), ("icon", icon, 0.5, 0.46, 0.17, base, ink),
          ("text", title, 0.5, 0.88, 0.105, ink, font, "c", 0.9), ("text", sub, 0.5, 0.775, 0.032, ink, "bold", "c", 0.88),
          ("barcode", 0.70, 0.02, 0.26, 0.10), ("text", price, 0.08, 0.05, 0.034, ink, "bold", "l", 0.4)]
    for k, s in enumerate(lines):
        el.append(("text", s, 0.08, 0.165 - k * 0.045, 0.028, ink, "bold", "l", 0.6))
    L(lid, 240, 330, el, 0.55)


_mag("shop_mag0", "ALPENBLICK", "Wandern  ·  Natur  ·  Heimat", SKY, WHITE, NAVY, "serif", "mountain", ["12 Touren rund um die Rigi", "Hüttenznacht"], "CHF 8.90")
_mag("shop_mag1", "GANG & GAS", "Auto  ·  Töff  ·  Technik", RED, (0.10, 0.10, 0.11), WHITE, "impact", "bolt", ["Test: 9 Winterpneus", "Occasionen ab 5000.–"], "CHF 6.50")
_mag("shop_mag2", "Hof & Herd", "Rezepte und Geschichten vom Land", (0.93, 0.89, 0.74), (0.20, 0.42, 0.20), (0.18, 0.30, 0.14), "script", "wheat", ["Zopf wie bei Grosi", "Garten im Herbst"], "CHF 7.20")
_mag("shop_mag3", "RÄTSELKÖNIG", "120 Kreuzworträtsel  ·  Sudoku", YEL, RED, INK, "black", "star", ["Gewinne 1000 Franken!", "Extra: Schwedenrätsel"], "CHF 3.90")
_mag("shop_mag4", "SEEZEIT", "Leben am Vierwaldstättersee", TEAL, (0.80, 0.91, 0.96), WHITE, "cond", "drop", ["Die letzten Fischer", "Nebelmeer: wo es aufreisst"], "CHF 9.50")
_mag("shop_mag5", "FLIMMER", "Das TV-Programm für 14 Tage", PURPLE, YEL, WHITE, "round", "sun", ["Krimi-Herbst: alle Folgen", "Kino daheim"], "CHF 3.20")


def _paper(lid, name, font, date, head1, head2, photo, tint):
    el = [("fill", tint), ("text", name, 0.5, 0.875, 0.13, INK, font, "c", 0.9), ("rect", 0.04, 0.785, 0.92, 0.008, INK),
          ("text", date, 0.5, 0.745, 0.028, INK, "regular", "c", 0.9), ("rect", 0.04, 0.705, 0.92, 0.004, INK),
          ("text", head1, 0.04, 0.615, 0.085, INK, "black", "l", 0.92), ("text", head2, 0.04, 0.50, 0.085, INK, "black", "l", 0.92),
          ("rect", 0.04, 0.05, 0.46, 0.38, photo)]
    for k in range(9):
        el.append(("rect", 0.54, 0.40 - k * 0.042, 0.42 if k % 4 != 3 else 0.30, 0.012, (0.42, 0.42, 0.42)))
    return el


L("shop_np_rigi", 420, 300, _paper("shop_np_rigi", "RIGI KURIER", "serif", "Küssnacht am Rigi  ·  Donnerstag  ·  CHF 2.80  ·  AZ 6403",
                                   "VERMISST: SUCHE NACH", "17-JÄHRIGER GEHT WEITER", (0.10, 0.11, 0.14), PAPER)
  + [("rect", 0.08, 0.27, 0.38, 0.035, (0.75, 0.76, 0.74)), ("rect", 0.13, 0.11, 0.02, 0.16, (0.45, 0.46, 0.46)), ("rect", 0.39, 0.11, 0.02, 0.16, (0.45, 0.46, 0.46)),
     ("rect", 0.22, 0.10, 0.07, 0.10, (0.60, 0.61, 0.60)), ("rect", 0.04, 0.05, 0.46, 0.055, (0.22, 0.23, 0.25)),
     ("text", "Zuletzt gesehen an der Luzernerstrasse", 0.27, 0.02, 0.022, INK, "regular", "c", 0.46)], 0.15)
L("shop_np_see", 420, 300, _paper("shop_np_see", "Seeblatt", "times", "Unabhängige Tageszeitung der Zentralschweiz  ·  CHF 3.20",
                                  "STURMWARNUNG AM SEE:", "FÖHN BRINGT BÖEN BIS 110", (0.30, 0.42, 0.52), (0.92, 0.90, 0.83))
  + [("icon", "mountain", 0.27, 0.22, 0.13, (0.16, 0.24, 0.32), (0.85, 0.90, 0.92)), ("rect", 0.04, 0.05, 0.46, 0.07, (0.14, 0.26, 0.36))], 0.15)


def _card(i, el, caption, ink=WHITE, font="script"):
    L(f"shop_pc{i}", 222, 157, el + [("text", caption, 0.5, 0.10, 0.10, ink, font, "c", 0.9)], 0.6)


_card(0, [("grad", (0.55, 0.78, 0.92), (0.20, 0.48, 0.80)), ("icon", "mountain", 0.5, 0.56, 0.36, (0.30, 0.38, 0.44), WHITE), ("rect", 0, 0, 1, 0.34, (0.10, 0.34, 0.56)),
          ("rect", 0.1, 0.24, 0.5, 0.012, (0.55, 0.75, 0.90))], "Grüsse vom Vierwaldstättersee")
_card(1, [("grad", (0.96, 0.62, 0.20), (0.50, 0.14, 0.30)), ("icon", "sun", 0.68, 0.62, 0.16, (1.0, 0.90, 0.50)), ("icon", "mountain", 0.36, 0.44, 0.30, (0.12, 0.07, 0.14), (0.30, 0.16, 0.26)),
          ("rect", 0, 0, 1, 0.24, (0.12, 0.07, 0.14))], "Abendrot an der Rigi")
_card(2, [("grad", (0.40, 0.66, 0.26), (0.60, 0.84, 0.94)), ("icon", "cow", 0.5, 0.56, 0.24, WHITE, (0.90, 0.70, 0.66)), ("rect", 0, 0, 1, 0.22, (0.22, 0.48, 0.16))],
      "Muuh aus der Innerschweiz", WHITE, "round")
_card(3, [("grad", (0.05, 0.08, 0.20), (0.01, 0.02, 0.07))] + [("icon", "star", 0.1 + 0.16 * k, 0.86 - 0.11 * ((k * 3) % 4), 0.022, (1.0, 0.95, 0.70)) for k in range(6)]
      + [("rect", 0, 0, 1, 0.30, (0.01, 0.01, 0.03)), ("rect", 0.30, 0.30, 0.34, 0.16, (0.04, 0.05, 0.08)), ("rect", 0.26, 0.45, 0.42, 0.03, (0.85, 0.90, 0.80)),
         ("rect", 0.33, 0.32, 0.06, 0.07, (0.95, 0.85, 0.45)), ("rect", 0.45, 0.32, 0.06, 0.07, (0.95, 0.85, 0.45))], "Merlischachen bei Nacht", (0.95, 0.90, 0.60))
_card(4, [("grad", (0.70, 0.86, 0.95), (0.36, 0.62, 0.86)), ("rect", 0, 0, 1, 0.40, (0.10, 0.36, 0.56)),
          ("poly", [(0.16, 0.44), (0.84, 0.44), (0.78, 0.33), (0.24, 0.33)], WHITE), ("rect", 0.28, 0.44, 0.44, 0.10, (0.94, 0.92, 0.86)),
          ("rect", 0.46, 0.54, 0.07, 0.20, RED), ("rect", 0.46, 0.70, 0.07, 0.04, INK), ("rect", 0.16, 0.435, 0.68, 0.016, RED)], "Dampfschiff ahoi!")
_card(5, [("grad", (0.80, 0.90, 0.96), (0.42, 0.66, 0.88)), ("rect", 0, 0, 1, 0.30, (0.30, 0.52, 0.22)), ("rect", 0.36, 0.30, 0.30, 0.28, (0.95, 0.93, 0.88)),
          ("poly", [(0.33, 0.58), (0.69, 0.58), (0.51, 0.76)], (0.50, 0.18, 0.12)), ("rect", 0.60, 0.58, 0.06, 0.20, (0.95, 0.93, 0.88)),
          ("poly", [(0.59, 0.78), (0.67, 0.78), (0.63, 0.95)], (0.50, 0.18, 0.12)), ("rect", 0.47, 0.30, 0.08, 0.14, (0.30, 0.17, 0.09))],
      "Küssnacht am Rigi", (0.12, 0.25, 0.10), "round")
L("shop_spin_top", 300, 150, [("fill", RED), ("text", "POSTKARTEN", 0.5, 0.68, 0.24, WHITE, "black", "c", 0.9), ("text", "cartes postales", 0.5, 0.40, 0.11, YEL, "bold", "c", 0.9),
                              ("text", "Stück  CHF 1.50", 0.5, 0.16, 0.13, WHITE, "bold", "c", 0.9)])


# ================================================================================================ shelving system

def bay_frame(W, H, levels, depths, yb, header=None, hh=0.20, board="PaintGreen", hw=None):
    """Single-sided shelf bay that stands against a wall (or closes a gondola): yb = y of its rear face."""
    zinc, white, grey = M("ZincShelf"), M("PaintWhite"), M("PaintGrey")
    ybk = yb - 0.072
    d0 = depths[0]
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.015)
        T.box((0.03, 0.06, H), (x, yb - 0.03, H / 2), zinc, bevel=0.003)
        T.box((0.008, 0.002, H - 0.30), (x, yb - 0.0605, H / 2 + 0.06), M("SteelDark"), bevel=0)                  # slotted strip
        T.box((0.03, d0 + 0.01, 0.10), (x, yb - 0.06 - (d0 + 0.01) / 2, 0.062), zinc, bevel=0.003)                # base leg
        T.cyl(0.016, 0.014, (x, ybk - d0 + 0.04, 0.007), M("PlasticBlack"), seg=10, bevel=0.002)
        T.cyl(0.016, 0.014, (x, yb - 0.03, 0.007), M("PlasticBlack"), seg=10, bevel=0.002)
    T.box((W - 0.06, 0.012, H - 0.14), (0, yb - 0.066, 0.13 + (H - 0.14) / 2), white, bevel=0.001)                # back panel
    T.box((W - 0.06, 0.012, 0.11), (0, ybk - d0 + 0.008, 0.062), grey, bevel=0.002)                               # kick plate
    T.box((W - 0.06, d0, 0.022), (0, ybk - d0 / 2, levels[0] - 0.011), white, bevel=0.003)                        # base deck
    price_rail(-W / 2 + 0.03, W / 2 - 0.03, ybk - d0, levels[0], "price_d")
    for i, z in enumerate(levels[1:]):
        shelf(W - 0.064, depths[i + 1], ybk, z, ("price_a", "price_b", "price_c", "price_a")[i % 4])
    if header:
        T.box((W, 0.03, hh), (0, yb - 0.075, H + hh / 2), M(board), bevel=0.004)
        quad(hw or (W - 0.03), hh - 0.03, (0, yb - 0.0905, H + hh / 2), header)


def bay_stock(W, levels, depths, yb, plan, deep=2, seed=5, fill=0.9):
    ybk = yb - 0.072
    for i, z in enumerate(levels):
        d = depths[i]
        PL.row(plan[i], -W / 2 + 0.05, W / 2 - 0.05, ybk - d + 0.02, z + 0.001, depth=d - 0.04, seg=8, max_deep=deep, seed=seed + i, fill=fill)


WALL_LEVELS = (0.145, 0.56, 0.95, 1.30, 1.63)
WALL_DEPTHS = (0.39, 0.37, 0.37, 0.32, 0.32)
WALL_PLAN = (["water_still_pet15", "cola_pet15", "icetea_pet15", "water_sparkling_pet15"], ["cereal_box", "coffee_beans_bag", "pasta_bag"],
             ["ravioli_tin", "soup_tin", "jam_jar", "instant_coffee_jar", "tuna_tin"], ["tea_box", "biscuits_box", "noodle_cup", "noodle_cup_hot"],
             ["chips_paprika", "peanut_flips", "chips_nature"])


@asset("wall_shelf_bay", "shelves", "Wall shelf bay 1.0 m, five levels (empty, for restocking)", dims=(1.0, 0.47, 2.2), tol=0.05, collider="box", budget=7000,
       interact="restock target: five levels", notes="stands against a wall, rear face at y = +0.235; bays butt together at 1.0 m pitch")
def wall_shelf_bay():
    bay_frame(1.0, 2.0, WALL_LEVELS, WALL_DEPTHS, 0.235, "shop_hdr_wall")


@asset("wall_shelf_bay_stocked", "shelves", "Wall shelf bay 1.0 m, fully stocked (groceries)", dims=(1.0, 0.47, 2.2), tol=0.05, collider="box", budget=60000, maxmats=16,
       notes="rear face at y = +0.235")
def wall_shelf_bay_stocked():
    bay_frame(1.0, 2.0, WALL_LEVELS, WALL_DEPTHS, 0.235, "shop_hdr_wall")
    bay_stock(1.0, WALL_LEVELS, WALL_DEPTHS, 0.235, WALL_PLAN, fill=0.96)


END_LEVELS = (0.145, 0.50, 0.84, 1.16)
END_DEPTHS = (0.36, 0.32, 0.32, 0.28)


@asset("gondola_endcap_promo", "shelves", "Gondola end-cap promo display, stocked (cola, crisps, energy drinks)", dims=(0.88, 0.47, 1.76), tol=0.05, collider="box",
       budget=45000, maxmats=16, notes="closes the 0.88 m end of gondola_shelf; rear face at y = +0.218 (the wobbler sticks out 3 cm in front)")
def gondola_endcap_promo():
    yb = 0.218
    bay_frame(0.88, 1.50, END_LEVELS, END_DEPTHS, yb, "shop_hdr_promo", hh=0.26, board="PaintRed", hw=0.74)
    bay_stock(0.88, END_LEVELS, END_DEPTHS, yb, (["cola_pet15"], ["chips_paprika", "chips_nature"], ["cola_can", "cola_zero_can"], ["energy_can", "energy_blue_can"]), seed=31, fill=0.93)
    yf = yb - 0.072 - 0.32
    T.box((0.156, 0.003, 0.106), (0.22, yf - 0.012, 0.84 - 0.075), M("PlasticWhite"), bevel=0.001)                 # price card clipped to the rail
    quad(0.15, 0.10, (0.22, yf - 0.0137, 0.84 - 0.075), "shop_price_card")
    T.tube([(-0.30, yf - 0.004, 1.16 - 0.01), (-0.30, yf - 0.05, 1.16 + 0.03), (-0.30, yf - 0.075, 1.16 + 0.075)], 0.0015, (0, 0, 0), M("ClearPlastic"), seg=4)
    T.cyl(0.04, 0.0012, (-0.30, yf - 0.075, 1.16 + 0.10), M("PlasticWhite"), seg=24, axis='y', bevel=0)           # wobbler
    disc(0.04, (-0.30, yf - 0.0758, 1.16 + 0.10), "shop_wobbler")


def blister(lid, x, y, z, kind=None, part="main"):
    """Blister card 0.09 x 0.14 hanging from a hook at (x, y, z); kind = modelled contents of the front card."""
    zc = z + 0.012 - 0.07
    T.box((0.09, 0.0016, 0.14), (x, y, zc), M("Paper"), bevel=0.0003, seg=1, part=part)
    quad(0.09, 0.14, (x, y - 0.0011, zc), lid, part=part)
    if lid == "shop_bl_air":
        return
    if kind == "shop_bl_batt":
        for k in range(4):
            T.cyl(0.0065, 0.046, (x - 0.021 + k * 0.014, y - 0.008, zc - 0.022), M("Brass" if k % 2 else "PlasticBlack"), seg=6, bevel=0, part=part)
    elif kind == "shop_bl_cable":
        T.torus(0.019, 0.0035, (x, y - 0.007, zc - 0.022), M("PlasticBlack"), seg=12, rseg=4, rot=(90, 0, 0), part=part)
    elif kind == "shop_bl_lighter":
        for k, c in enumerate(("PlasticBlack", "Chrome")):
            T.box((0.02, 0.009, 0.056), (x - 0.013 + k * 0.026, y - 0.007, zc - 0.022), M(c), bevel=0.003, seg=1, part=part)
    T.box((0.064, 0.014, 0.066), (x, y - 0.008, zc - 0.022), M("ClearPlastic"), bevel=0.004, seg=1, part=part)


PEG_ROWS = ((1.86, "bl", ["shop_bl_batt", "shop_bl_cable", "shop_bl_lighter", "shop_bl_air"], 0.115),
            (1.62, "pl", ["gummy_bears", "sour_sweets"], 0.15),
            (1.33, "pl", ["peanuts_bag"], 0.16),
            (1.06, "bl", ["shop_bl_air", "shop_bl_lighter", "shop_bl_batt", "shop_bl_cable"], 0.115),
            (0.82, "pl", ["sour_sweets", "gummy_bears"], 0.15),
            (0.54, "bl", ["shop_bl_cable", "shop_bl_batt", "shop_bl_air", "shop_bl_lighter"], 0.115))


@asset("pegboard_bay", "shelves", "Pegboard hook bay 1.0 m with hanging blister packs and bags", dims=(1.0, 0.30, 2.2), tol=0.05, collider="box", budget=40000, maxmats=16,
       notes="stands against a wall, rear face at y = +0.15; same pitch and header height as wall_shelf_bay")
def pegboard_bay():
    W, H, yb = 1.0, 2.0, 0.15
    zinc, white = M("ZincShelf"), M("PaintWhite")
    for sx in (-1, 1):
        x = sx * (W / 2 - 0.015)
        T.box((0.03, 0.06, H), (x, yb - 0.03, H / 2), zinc, bevel=0.003)
        T.box((0.008, 0.002, H - 0.30), (x, yb - 0.0605, H / 2 + 0.06), M("SteelDark"), bevel=0)
    T.box((W - 0.06, 0.275, 0.15), (0, 0.0, 0.075), zinc, bevel=0.003)                                              # plinth
    T.box((W - 0.06, 0.285, 0.022), (0, -0.003, 0.161), white, bevel=0.003)
    price_rail(-W / 2 + 0.03, W / 2 - 0.03, -0.1455, 0.172, "price_c")
    PL.row(["tea_box", "biscuits_box", "gum_pack"], -0.44, 0.44, -0.125, 0.173, depth=0.19, seg=8, max_deep=2, seed=77, fill=0.9)
    m, r = LP.use("shop_pegholes")
    plain = LP.sub(r, 0.01, 0.01, 0.03, 0.03)
    for c in range(4):
        for k in range(7):
            T.mapped_box((0.235, 0.012, 0.25), (-0.3525 + c * 0.235, yb - 0.066, 0.35 + k * 0.25), m, dict(front=r, back=plain, left=plain, right=plain, top=plain, bottom=plain),
                         bevel=0.0006)
    yp = yb - 0.072
    chrome = M("Chrome")
    rng = np.random.default_rng(8)
    for z, kind, ids, pitch in PEG_ROWS:
        n = int((W - 0.14) / pitch)
        for i in range(n):
            x = -(n - 1) / 2 * pitch + i * pitch
            T.box((0.022, 0.004, 0.034), (x, yp - 0.002, z + 0.004), chrome, bevel=0.001, seg=1)
            T.tube([(x, yp, z), (x, yp - 0.165, z - 0.004), (x, yp - 0.178, z + 0.014)], 0.0028, (0, 0, 0), chrome, seg=5, smooth=0)
            T.box((0.032, 0.0015, 0.02), (x, yp - 0.1795, z + 0.024), M("Paper"), bevel=0.0004, seg=1)              # price flag
            pid = ids[i % len(ids)]
            count = 3 if rng.random() < 0.8 else int(rng.integers(0, 3))
            for j in range(3 - count, 3):
                y = yp - 0.150 + j * 0.045
                if kind == "bl":
                    blister(pid, x, y, z, pid if j == 3 - count else None)
                else:
                    h = PL.size(pid)[2]
                    PL.put(pid, (x, y + 0.004, z + 0.014 - h), (0, 0, rng.uniform(-3, 3)), seg=8)
    T.box((W, 0.03, 0.20), (0, yb - 0.075, H + 0.10), M("PaintGreen"), bevel=0.004)
    quad(W - 0.03, 0.17, (0, yb - 0.0905, H + 0.10), "shop_hdr_peg")


@asset("dump_bin_wire", "shelves", "Wire dump bin on castors with loose bargain sweets and a price sign", dims=(0.63, 0.66, 1.16), tol=0.05, collider="box",
       budget=20000, maxmats=14)
def dump_bin_wire():
    wire = M("ZincShelf")
    a = 0.30
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.tube([(sx * a, sy * a, 0.065), (sx * a, sy * a, 0.86)], 0.009, (0, 0, 0), wire, seg=6, smooth=0)
            T.box((0.03, 0.045, 0.012), (sx * a, sy * a, 0.062), M("SteelDark"), bevel=0.002)
            T.cyl(0.03, 0.022, (sx * a, sy * a, 0.03), M("RubberGrey"), seg=14, axis='x', bevel=0.004)
            T.cyl(0.011, 0.03, (sx * a, sy * a, 0.03), M("SteelDark"), seg=8, axis='x', bevel=0.001)
    sq = [(-a, -a, 0), (a, -a, 0), (a, a, 0), (-a, a, 0)]
    for z, r in ((0.16, 0.006), (0.46, 0.006), (0.59, 0.004), (0.72, 0.004), (0.86, 0.007)):
        T.tube(sq, r, (0, 0, z), wire, seg=5, closed=True, smooth=0)
    for k in range(1, 10):
        t = -a + k * 0.06
        for p0, p1 in (((t, -a), (t, -a)), ((t, a), (t, a)), ((-a, t), (-a, t)), ((a, t), (a, t))):
            T.tube([(p0[0], p0[1], 0.46), (p1[0], p1[1], 0.86)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, caps=False)
        T.tube([(t, -a, 0.46), (t, a, 0.46)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, caps=False)
        T.tube([(-a, t, 0.46), (a, t, 0.46)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, caps=False)
    rng = np.random.default_rng(12)
    pids = ["gummy_bears", "sour_sweets", "peanuts_bag", "gummy_bears", "sour_sweets", "pasta_bag"]
    for layer in range(4):
        for i in range(3):
            for j in range(3):
                if layer == 3 and rng.random() < 0.45:
                    continue
                pid = pids[int(rng.integers(0, len(pids)))]
                c = ((i - 1) * 0.165 + rng.uniform(-0.03, 0.03), (j - 1) * 0.165 + rng.uniform(-0.03, 0.03), 0.466 + layer * 0.042 + rng.uniform(0, 0.008))
                lay(pid, c, rng.uniform(0, 360), (rng.uniform(-9, 9), rng.uniform(-9, 9)))
    for c, yaw in (((-0.08, 0.05, 0.64), 20), ((0.10, -0.06, 0.645), 115)):
        lay("chips_paprika", c, yaw, (6, -5))
    # sign holder
    T.tube([(0, a, 0.86), (0, a, 1.01)], 0.006, (0, 0, 0), wire, seg=6, smooth=0)
    T.box((0.32, 0.012, 0.165), (0, a, 1.0775), M("PlasticRed"), bevel=0.003)
    quad(0.30, 0.15, (0, a - 0.0065, 1.0775), "shop_dump_sign")
    quad(0.30, 0.15, (0, a + 0.0065, 1.0775), "shop_dump_sign", rot=(0, 0, 180))


@asset("magazine_rack", "shelves", "Magazine and newspaper rack: four magazine tiers, two newspaper stacks", dims=(0.90, 0.42, 1.50), tol=0.05, collider="box",
       budget=9000, maxmats=14, interact="examine the newspapers (front page of the Rigi Kurier)",
       story="front page of the local paper: the search for the missing 17-year-old, with a photo of a petrol station forecourt at night")
def magazine_rack():
    white = M("PaintWhite")
    for sx in (-1, 1):
        T.extrude([(-0.21, 0), (0.21, 0), (0.21, 1.40), (0.10, 1.40), (-0.21, 0.34)], 0.02, (sx * 0.44, 0, 0), M("PaintAnthracite"), bevel=0.003, rot=(0, 0, 90))
    T.box((0.86, 0.012, 1.36), (0, 0.20, 0.70), white, bevel=0.001)
    T.box((0.86, 0.36, 0.08), (0, 0.02, 0.04), M("PaintGrey"), bevel=0.003)
    # sloping newspaper shelf
    mk = T.mark()
    T.box((0.86, 0.30, 0.012), (0, -0.05, 0.134), white, bevel=0.002)
    T.box((0.86, 0.008, 0.04), (0, -0.196, 0.152), white, bevel=0.002)
    for sx, lid, n in ((-0.215, "shop_np_rigi", 0.06), (0.215, "shop_np_see", 0.042)):
        T.box((0.32, 0.235, n), (sx, -0.07, 0.14 + n / 2), M("Paper"), bevel=0.004)
        for k in range(1, int(n / 0.007)):
            T.box((0.322, 0.237, 0.0008), (sx, -0.07, 0.14 + k * 0.007), M("PaperBrown"), bevel=0, seg=1)                # folds of the copies
        quad(0.32, 0.235, (sx, -0.07, 0.1406 + n), lid, rot=(-90, 0, 0))
    T.move(T.since(mk), rot=(18, 0, 0), about=(0, -0.20, 0.134))
    order = [0, 3, 1, 4, 2, 5, 4, 0, 5, 2, 3, 1, 1, 5, 0, 3]
    for i in range(4):
        z = 0.44 + i * 0.24
        yf = -0.15 + i * 0.085
        T.box((0.86, 0.065, 0.012), (0, yf + 0.03, z - 0.006), white, bevel=0.002)
        T.tube([(-0.43, yf, z + 0.05), (0.43, yf, z + 0.05)], 0.003, (0, 0, 0), M("Chrome"), seg=6, smooth=0)
        rot = (-10, 0, 0)
        T.box((0.86, 0.008, 0.245), offset((0, yf + 0.06, z), rot, (0, 0, 0.12)), white, bevel=0.001, rot=rot)
        for k in range(4):
            if i == 1 and k == 2:
                continue                                                                                                # sold out
            x = -0.315 + k * 0.21
            for j in range(2):
                at = (x + j * 0.004, yf + 0.046 - j * 0.008, z + 0.001)
                T.box((0.20, 0.006, 0.275), offset(at, rot, (0, 0, 0.1375)), M("Paper"), bevel=0.0008, seg=1, rot=rot)
            quad(0.20, 0.275, offset((x + 0.004, yf + 0.038, z + 0.001), rot, (0, -0.0034, 0.1375)), f"shop_mag{order[i * 4 + k]}", rot=rot)
    T.box((0.90, 0.03, 0.10), (0, 0.195, 1.45), M("PaintGreen"), bevel=0.004)
    quad(0.87, 0.077, (0, 0.1795, 1.45), "shop_hdr_mag")


@asset("impulse_shelf_low", "shelves", "Low impulse shelf with chocolate, bars and chewing gum on sloping trays", dims=(0.80, 0.40, 1.05), tol=0.05, collider="box",
       budget=16000, maxmats=14)
def impulse_shelf_low():
    white = M("PaintWhite")
    for sx in (-1, 1):
        T.extrude([(-0.20, 0), (0.20, 0), (0.20, 0.95), (0.06, 0.95), (-0.20, 0.42)], 0.018, (sx * 0.391, 0, 0), M("PaintGreen"), bevel=0.003, rot=(0, 0, 90))
    T.box((0.764, 0.012, 0.93), (0, 0.19, 0.475), white, bevel=0.001)
    T.box((0.764, 0.34, 0.10), (0, 0.02, 0.05), M("PaintGrey"), bevel=0.003)
    trays = ((0.30, -0.19, 0.30, ["chocolate_bar", "chocolate_bar_dark"], 4, 0.0113, "price_a"),
             (0.56, -0.11, 0.26, ["candy_bar", "candy_bar_nut"], 3, 0.0163, "price_b"),
             (0.80, -0.03, 0.20, ["gum_pack", "gum_pack"], 1, 0.0, "price_c"))
    for z, yf, d, pids, layers, step, strip in trays:
        mk = T.mark()
        T.box((0.764, d, 0.012), (0, yf + d / 2, z - 0.006), white, bevel=0.002)
        T.box((0.764, 0.004, 0.045), (0, yf + 0.002, z + 0.014), M("ClearPlastic"), bevel=0.001)
        price_rail(-0.382, 0.382, yf, z - 0.004, strip)
        for x in (-0.19, 0.0, 0.19):
            T.box((0.003, d - 0.02, 0.05), (x, yf + d / 2, z + 0.025), M("ClearPlastic"), bevel=0.001)
        for l in range(layers):
            PL.row(pids, -0.37, 0.37, yf + 0.012, z + 0.001 + l * step, depth=d - 0.03, seg=8, max_deep=3, seed=40 + int(z * 10), fill=1.0 if l < layers - 1 else 0.8)
        T.move(T.since(mk), rot=(14, 0, 0), about=(0, yf, z))
    T.box((0.80, 0.02, 0.10), (0, 0.19, 1.0), M("PaintGreen"), bevel=0.004)
    quad(0.76, 0.076, (0, 0.1795, 1.0), "shop_hdr_imp")


@asset("spinner_rack_postcards", "shelves", "Postcard spinner rack with lake-region postcards", dims=(0.44, 0.44, 1.80), tol=0.05, collider="box", budget=12000,
       maxmats=10, interact="the rack turns (part spinner, about the pole)")
def spinner_rack_postcards():
    black, chrome = M("PaintBlack"), M("Chrome")
    T.lathe([(0, 0), (0.21, 0), (0.22, 0.008), (0.22, 0.02), (0.06, 0.045), (0.03, 0.06), (0.03, 0.30), (0, 0.30)], (0, 0, 0), black, seg=24)
    T.cyl(0.014, 1.40, (0, 0, 0.95), chrome, seg=12, bevel=0.002)
    p = "spinner"
    T.part(p, (0, 0, 0), (0, 0, 1), angle=360)
    T.cyl(0.022, 1.22, (0, 0, 1.0), black, seg=12, bevel=0.002, part=p)
    for z in (0.40, 1.60):
        T.cyl(0.118, 0.01, (0, 0, z), black, seg=20, bevel=0.002, part=p)
    y0 = -0.115
    wire = M("PaintWhite")
    for f in range(4):
        mk = T.mark()
        for sx in (-0.085, 0.085):
            T.tube([(sx, y0, 0.40), (sx, y0, 1.60)], 0.003, (0, 0, 0), wire, seg=5, smooth=0, part=p)
        for r in range(6):
            z = 0.44 + r * 0.19
            T.tube([(-0.085, y0, z + 0.062), (-0.085, y0 - 0.024, z + 0.045), (-0.085, y0 - 0.024, z), (0.085, y0 - 0.024, z), (0.085, y0 - 0.024, z + 0.045),
                    (0.085, y0, z + 0.062)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, part=p)
            T.tube([(-0.085, y0, z), (0.085, y0, z)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, part=p)
            T.tube([(0, y0, z), (0, y0 - 0.024, z)], 0.0025, (0, 0, 0), wire, seg=4, smooth=0, part=p)
            rot = (-8, 0, 0)
            at = (0, y0 - 0.017, z + 0.004)
            T.box((0.148, 0.010, 0.105), offset(at, rot, (0, 0, 0.0525)), M("Paper"), bevel=0.0006, seg=1, rot=rot, part=p)
            quad(0.148, 0.105, offset(at, rot, (0, -0.0056, 0.0525)), f"shop_pc{(f * 2 + r) % 6}", rot=rot, part=p)
        quad(0.18, 0.09, (0, -0.1005, 1.685), "shop_spin_top", part=p)
        T.move(T.since(mk), rot=(0, 0, 90 * f))
    T.box((0.20, 0.20, 0.11), (0, 0, 1.685), M("PaintRed"), bevel=0.004, part=p)
    T.lathe([(0, 0), (0.02, 0), (0.03, 0.02), (0.03, 0.04), (0.02, 0.058), (0, 0.06)], (0, 0, 1.74), chrome, seg=14, part=p)


@asset("shelf_divider_kit", "shelves", "Shelf-edge kit 1.0 m: price rail, clear front riser, four dividers, promo wobbler", dims=(1.0, 0.345, 0.135), tol=0.06,
       collider="none", budget=3000, notes="modular part: lies on any 1.0 m shelf, front edge at y = -0.17")
def shelf_divider_kit():
    clear, light = M("ClearPlastic"), M("PlasticLight")
    T.box((1.0, 0.006, 0.04), (0, -0.167, 0.02), light, bevel=0.001)
    T.box((1.0, 0.014, 0.004), (0, -0.158, 0.002), light, bevel=0.001)
    quad(0.99, 0.033, (0, -0.1702, 0.021), "price_b")
    T.box((1.0, 0.003, 0.055), (0, -0.1525, 0.0315), clear, bevel=0.001)
    T.box((1.0, 0.014, 0.012), (0, 0.165, 0.006), light, bevel=0.002)
    for x in (-0.36, -0.12, 0.12, 0.36):
        T.box((0.003, 0.31, 0.07), (x, 0.004, 0.035), clear, bevel=0.001)
        T.box((0.034, 0.31, 0.003), (x, 0.004, 0.0015), clear, bevel=0.001)
        T.box((0.034, 0.004, 0.03), (x, -0.149, 0.015), clear, bevel=0.001)
    T.tube([(0.30, -0.166, 0.038), (0.30, -0.171, 0.07), (0.30, -0.170, 0.10)], 0.0015, (0, 0, 0), clear, seg=4)
    T.cyl(0.035, 0.0012, (0.30, -0.1705, 0.10), M("PlasticWhite"), seg=24, axis='y', bevel=0)
    disc(0.035, (0.30, -0.1713, 0.10), "shop_wobbler")


# ================================================================================================ artwork: refrigeration

L("shop_md_hdr", 900, 100, [("grad", (0.02, 0.30, 0.34), (0.10, 0.62, 0.60), True), ("icon", "snow", 0.05, 0.5, 0.30, WHITE), ("icon", "snow", 0.95, 0.5, 0.30, WHITE),
                            ("text", "FRISCH & GEKÜHLT", 0.33, 0.52, 0.42, WHITE, "impact", "c", 0.46),
                            ("text", "Sandwiches  ·  Milch  ·  Jogurt  ·  Säfte", 0.72, 0.5, 0.20, (0.85, 1.0, 0.95), "bold", "c", 0.38)], 0.8)
L("shop_ice_front", 700, 200, [("grad", (0.05, 0.25, 0.62), (0.30, 0.62, 0.92)), ("circle", 0.12, 0.52, 0.34, (1.0, 0.92, 0.55)), ("circle", 0.105, 0.60, 0.20, (0.98, 0.72, 0.80)),
                               ("poly", [(0.065, 0.50), (0.145, 0.50), (0.105, 0.14)], (0.80, 0.58, 0.30)), ("text", "FROSTLI", 0.52, 0.58, 0.44, WHITE, "impact", "c", 0.5),
                               ("text", "Glacé  ·  Eis  ·  Gelati", 0.52, 0.20, 0.15, (0.90, 0.97, 1.0), "bold", "c", 0.5), ("icon", "snow", 0.90, 0.5, 0.26, WHITE)], 0.6)


def _ice(lid, flavour, base, scoop, ink):
    L(lid, 300, 190, [("fill", base), ("circle", 0.80, 0.42, 0.24, scoop), ("circle", 0.66, 0.34, 0.20, tuple(v * 0.88 for v in scoop)),
                      ("text", "FROSTLI", 0.36, 0.76, 0.20, ink, "impact", "c", 0.52), ("text", flavour, 0.36, 0.50, 0.11, ink, "bold", "c", 0.52),
                      ("text", "Rahmglacé  ·  6 Stück", 0.36, 0.32, 0.07, ink, "regular", "c", 0.5), ("icon", "snow", 0.9, 0.86, 0.07, ink)], 0.5)


_ice("shop_ice_van", "Vanille", (0.96, 0.90, 0.66), (1.0, 0.97, 0.84), (0.30, 0.17, 0.09))
_ice("shop_ice_choc", "Schoggi", (0.34, 0.19, 0.11), (0.52, 0.30, 0.16), CREAM)
_ice("shop_ice_erd", "Erdbeer", (0.93, 0.50, 0.60), (0.99, 0.78, 0.82), WHITE)


# ================================================================================================ refrigeration

def glass_door(w, xc, hinge, part, z0=0.165, z1=1.805, y=-0.325, handle=0.52, bar=0.052):
    """Glass door of a refrigerator: hinge = +1 hinged on its right edge, -1 on its left edge."""
    hx = xc + hinge * (w / 2 - 0.012)
    T.part(part, (hx, y, 0), (0, 0, 1), angle=105 * hinge)
    h, zc, chrome = z1 - z0, (z0 + z1) / 2, M("Chrome")
    T.frame((w, h), bar, 0.046, (xc, y, zc), M("SteelDark"), bevel=0.004, part=part)
    T.box((w - 2 * bar + 0.004, 0.014, h - 2 * bar + 0.004), (xc, y, zc), M("GlassFridge"), bevel=0, part=part, name="glass")
    T.frame((w - 0.02, h - 0.02), 0.022, 0.007, (xc, y + 0.0265, zc), M("Rubber"), bevel=0.002, part=part)
    T.frame((w - 2 * bar + 0.01, h - 2 * bar + 0.01), 0.008, 0.02, (xc, y, zc), M("Rubber"), bevel=0.001, part=part)
    gx = xc - hinge * (w / 2 - bar / 2 - 0.004)
    T.cyl(0.012, handle, (gx, y - 0.067, zc + 0.02), chrome, seg=14, bevel=0.004, part=part)
    for dz in (-handle * 0.385, handle * 0.385):
        T.cyl(0.008, 0.045, (gx, y - 0.045, zc + 0.02 + dz), chrome, seg=10, axis='y', bevel=0.001, part=part)
    for z in (z0 + 0.03, z1 - 0.03):
        T.cyl(0.012, 0.03, (hx, y, z), M("SteelDark"), seg=10, bevel=0.002, part=part)


def fridge_wide_body(W=1.30, H=2.00):
    """Two-door version of the benchmark drinks refrigerator (same depth, height and shelf levels)."""
    body, liner, black = M("PaintAnthracite"), M("PlasticWhite"), M("PlasticBlack")
    for sx in (-1, 1):
        T.box((0.035, 0.65, H), (sx * (W / 2 - 0.0175), 0.025, H / 2), body, bevel=0.004)
        T.box((0.004, 0.60, 1.60), (sx * (W / 2 - 0.037), 0.0, 0.99), liner, bevel=0.001)
        T.box((0.014, 0.01, 1.56), (sx * (W / 2 - 0.047), -0.288, 0.99), M("LightCool"), bevel=0.002)
        for y in (-0.2, 0.2):
            T.box((0.006, 0.012, 1.50), (sx * (W / 2 - 0.042), y, 0.99), M("PaintWhite"), bevel=0.001)
        T.grille(0.30, 0.05, 6, (sx * 0.31, -0.012, H - 0.26), liner, depth=0.006)
        quad(0.54, 0.1266, (sx * 0.305, -0.3535, H - 0.085), "fridge_header")
    T.box((W - 0.07, 0.04, H), (0, 0.33, H / 2), body, bevel=0.003)
    T.box((W - 0.07, 0.61, 0.04), (0, 0.005, H - 0.02), body, bevel=0.003)
    T.box((W - 0.07, 0.61, 0.045), (0, 0.005, 0.18), liner, bevel=0.003)
    T.box((W - 0.078, 0.004, 1.60), (0, 0.308, 0.99), liner, bevel=0.001)
    T.box((W, 0.05, 0.155), (0, -0.325, 0.0775), body, bevel=0.004)                                               # plinth, compressor grille
    T.box((W - 0.16, 0.006, 0.095), (0, -0.349, 0.08), black, bevel=0.001)
    T.grille(W - 0.18, 0.085, 9, (0, -0.353, 0.08), black, depth=0.008)
    T.cyl(0.011, 0.006, (W / 2 - 0.045, -0.353, 0.13), M("Chrome"), seg=12, axis='y', bevel=0.001)
    T.box((W, 0.05, 0.19), (0, -0.325, H - 0.095), body, bevel=0.004)                                             # header light box
    T.box((W - 0.07, 0.004, 0.15), (0, -0.351, H - 0.095), M("PlasticGlossBlack"), bevel=0.001)
    quad(0.05, 0.022, (0, -0.3535, H - 0.085), "temp_display")
    T.box((0.045, 0.035, 1.64), (0, -0.3075, 0.985), body, bevel=0.003)                                           # centre mullion
    T.box((0.014, 0.01, 1.56), (0, -0.286, 0.99), M("LightCool"), bevel=0.002)
    T.box((0.006, 0.012, 1.50), (0, 0.30, 0.99), M("PaintWhite"), bevel=0.001)
    T.box((W - 0.12, 0.30, 0.07), (0, 0.14, H - 0.26), liner, bevel=0.006)                                        # evaporator cover
    for z in FRIDGE_SHELVES[1:]:
        wire_shelf(W - 0.094, 0.54, (0, 0.02, z), rods=26)
        T.box((W - 0.10, 0.004, 0.03), (0, -0.262, z + 0.008), liner, bevel=0.001)
        for sx, strip in ((-1, "price_a"), (1, "price_c")):
            quad(W / 2 - 0.07, 0.026, (sx * (W / 4 - 0.02), -0.2645, z + 0.008), strip, crop=(0, 0, 0.75, 1))
    for x in (-W / 2 + 0.06, W / 2 - 0.06):
        for y in (-0.26, 0.30):
            T.cyl(0.02, 0.012, (x, y, 0.006), black, seg=12, bevel=0.002)


def fridge_wide_doors(W=1.30):
    glass_door(W / 2 - 0.002, -W / 4, -1, "door_l")
    glass_door(W / 2 - 0.002, W / 4, 1, "door_r")


@asset("fridge_double", "refrigeration", "Double-door upright glass refrigerator 1.3 m (empty, for restocking)", dims=(1.30, 0.754, 2.00), collider="box", budget=22000,
       interact="two glass doors open outwards from the centre (parts door_l hinged left, door_r hinged right, 105 deg)",
       notes="same depth / height / shelf levels as fridge_upright, so both line up along a wall")
def fridge_double():
    fridge_wide_body()
    fridge_wide_doors()


@asset("fridge_double_stocked", "refrigeration", "Double-door upright drinks refrigerator 1.3 m, fully stocked", dims=(1.30, 0.754, 2.00), collider="box", budget=75000,
       maxmats=20, interact="two glass doors open (parts door_l, door_r)")
def fridge_double_stocked():
    fridge_wide_body()
    fridge_wide_doors()
    order = [3, 2, 1, 0, 4]
    for k, z in enumerate(FRIDGE_SHELVES):
        PL.row(FRIDGE_STOCK[order[k]], -0.595, 0.595, -0.24, z + (0.024 if k == 0 else 0.008), depth=0.5, seg=8, max_deep=2, seed=23 + k, fill=0.9)


MD_SHELVES = ((0.56, 0.60), (0.88, 0.42), (1.16, 0.38), (1.42, 0.34))      # (surface z, depth); the rear edge is at y = 0.325
MD_PLAN = (["milk_carton", "juice_carton", "juice_apple_carton", "milk_carton"], ["sandwich_ham", "sandwich_cheese"],
           ["yoghurt_cup", "choco_milk_brick", "smoothie_berry", "smoothie_mango"], ["icecoffee_can", "water_still_pet", "icetea_pet", "soda_lemon_pet"])


def multideck_body(W=1.25, blind_down=False):
    white, dark, liner, alu = M("PaintWhite"), M("PaintAnthracite"), M("PlasticWhite"), M("Aluminium")
    sp = 0.035
    for sx in (-1, 1):
        x = sx * (W / 2 - sp / 2)
        T.box((sp, 0.38, 2.0), (x, 0.21, 1.0), white, bevel=0.004)
        T.extrude([(-0.40, 0), (0.02, 0), (0.02, 0.64), (-0.40, 0.54)], sp, (x, 0, 0), white, bevel=0.004, rot=(0, 0, 90))
        T.extrude([(-0.28, 1.78), (0.02, 1.70), (0.02, 2.0), (-0.28, 2.0)], sp, (x, 0, 0), white, bevel=0.004, rot=(0, 0, 90))
        T.extrude([(-0.385, 0.55), (0.02, 0.645), (0.02, 1.695), (-0.27, 1.772)], 0.008, (x, 0, 0), M("GlassClear"), bevel=0.001, rot=(0, 0, 90))
        for y in (-0.33, 0.33):
            T.cyl(0.022, 0.02, (sx * (W / 2 - 0.08), y, 0.01), M("PlasticBlack"), seg=12, bevel=0.003)
    wi = W - 2 * sp
    T.box((wi, 0.74, 0.30), (0, 0.0, 0.17), dark, bevel=0.003)                                                    # machine compartment
    T.box((wi, 0.05, 0.50), (0, -0.365, 0.27), white, bevel=0.008, seg=3)                                         # front wall
    T.box((wi, 0.012, 0.11), (0, -0.392, 0.075), dark, bevel=0.002)
    T.grille(wi - 0.20, 0.07, 7, (0, -0.399, 0.075), M("PlasticBlack"), depth=0.006)
    T.box((W, 0.03, 0.05), (0, -0.388, 0.44), M("PlasticGrey"), bevel=0.012, seg=3)                               # bumper rail
    T.grille(wi - 0.06, 0.036, 4, (0, -0.365, 0.522), M("PlasticBlack"), depth=0.005, rot=(90, 0, 0), tilt=0)      # air return
    T.box((wi, 0.66, 0.02), (0, -0.01, 0.55), liner, bevel=0.003)                                                 # well deck
    price_rail(-wi / 2, wi / 2, -0.338, 0.562, "price_d")
    T.box((wi, 0.05, 2.0), (0, 0.375, 1.0), white, bevel=0.003)                                                   # back
    T.box((wi, 0.004, 1.14), (0, 0.327, 1.13), liner, bevel=0.001)
    T.box((wi, 0.30, 0.21), (0, -0.13, 1.895), white, bevel=0.006)                                                # canopy
    T.box((wi, 0.34, 0.03), (0, 0.19, 1.985), white, bevel=0.003)
    T.box((wi, 0.33, 0.02), (0, 0.185, 1.705), liner, bevel=0.002)
    T.box((wi - 0.02, 0.006, 0.15), (0, -0.283, 1.90), dark, bevel=0.001)
    quad(wi - 0.08, (wi - 0.08) / 9.0, (0, -0.2865, 1.905), "shop_md_hdr", glow=True)
    quad(0.05, 0.022, (wi / 2 - 0.07, -0.2805, 1.812), "temp_display")
    T.box((wi - 0.06, 0.03, 0.012), (0, -0.19, 1.782), M("LightCool"), bevel=0.003)
    for i, (z, d) in enumerate(MD_SHELVES[1:]):
        T.box((wi - 0.01, d, 0.02), (0, 0.325 - d / 2, z - 0.01), white, bevel=0.003)
        for sx in (-1, 1):
            T.extrude([(0, 0), (d - 0.02, 0), (d - 0.02, -0.02), (0, -0.07)], 0.003, (sx * (wi / 2 - 0.012), 0.325, z - 0.02), M("ZincShelf"), bevel=0.0006, rot=(0, 0, -90))
        price_rail(-wi / 2 + 0.005, wi / 2 - 0.005, 0.325 - d, z, ("price_a", "price_b", "price_c")[i])
        T.box((wi - 0.01, 0.003, 0.04), (0, 0.325 - d + 0.0015, z + 0.021), M("ClearPlastic"), bevel=0.001)
        T.grille(wi - 0.16, 0.03, 3, (0, 0.324, z + 0.16), M("PlasticGrey"), depth=0.004)
    # night blind: cassette under the canopy, blind with a pull bar
    blind = M.fabric("ShopNightBlind", (0.60, 0.64, 0.68))
    T.cyl(0.028, wi - 0.01, (0, -0.25, 1.752), alu, seg=12, axis='x', bevel=0.003)
    if blind_down:
        T.box((wi - 0.03, 0.003, 1.156), (0, -0.2975, 1.175), blind, bevel=0, rot=(-4.72, 0, 0))
        zb, yb = 0.592, -0.346
    else:
        T.box((wi - 0.03, 0.003, 0.10), (0, -0.25, 1.69), blind, bevel=0)
        zb, yb = 1.635, -0.25
    T.box((wi - 0.02, 0.014, 0.022), (0, yb, zb), alu, bevel=0.004)
    T.tube([(-0.05, yb - 0.006, zb), (-0.04, yb - 0.03, zb - 0.01), (0.04, yb - 0.03, zb - 0.01), (0.05, yb - 0.006, zb)], 0.004, (0, 0, 0), M("PlasticBlack"), seg=6, smooth=3)


def multideck_stock(W=1.25, deep=3, seed=60):
    x0, x1 = -W / 2 + 0.06, W / 2 - 0.06
    for i, (z, d) in enumerate(MD_SHELVES):
        yf = (0.325 - d + 0.03) if i else -0.29
        PL.row(MD_PLAN[i], x0, x1, yf, z + 0.001, depth=min(d, 0.50) - 0.06, seg=8, max_deep=deep, seed=seed + i, fill=0.9)


@asset("multideck_chiller", "refrigeration", "Open multideck chiller 1.25 m with night blind (empty, for restocking)", dims=(1.25, 0.81, 2.00), collider="box",
       budget=9000, maxmats=16, interact="restock target: well deck and three shelves")
def multideck_chiller():
    multideck_body()


@asset("multideck_chiller_stocked", "refrigeration", "Open multideck chiller 1.25 m, stocked with sandwiches, dairy and drinks", dims=(1.25, 0.81, 2.00), collider="box",
       budget=60000, maxmats=20)
def multideck_chiller_stocked():
    multideck_body()
    multideck_stock()


@asset("multideck_chiller_night", "refrigeration", "Open multideck chiller 1.25 m with the night blind pulled down", dims=(1.25, 0.81, 2.00), collider="box",
       budget=30000, maxmats=20, notes="variant of multideck_chiller_stocked (blind closed, front facings only)")
def multideck_chiller_night():
    multideck_body(blind_down=True)
    multideck_stock(deep=1)


FRZ_W = 1.55


def freezer_body(W=FRZ_W):
    white, liner, grey, alu = M("EnamelWhite"), M("PlasticWhite"), M("PlasticGrey"), M("Aluminium")
    T.box((W - 0.04, 0.64, 0.07), (0, 0, 0.035), M("PlasticDark"), bevel=0.004)
    for sy in (-1, 1):
        T.box((W, 0.05, 0.77), (0, sy * 0.325, 0.455), white, bevel=0.012, seg=3)
        T.box((W - 0.10, 0.004, 0.52), (0, sy * 0.298, 0.58), liner, bevel=0.001)
        T.box((W - 0.12, 0.012, 0.012), (0, sy * 0.30, 0.886), alu, bevel=0.002)                                    # lid runners
    for sx in (-1, 1):
        T.box((0.05, 0.60, 0.77), (sx * (W / 2 - 0.025), 0, 0.455), white, bevel=0.004)
        T.box((0.004, 0.60, 0.52), (sx * (W / 2 - 0.052), 0, 0.58), liner, bevel=0.001)
        for sy in (-1, 1):
            T.box((0.07, 0.07, 0.06), (sx * (W / 2 - 0.03), sy * 0.32, 0.86), grey, bevel=0.012, seg=3)             # corner bumpers
    T.box((W - 0.10, 0.60, 0.25), (0, 0, 0.195), white, bevel=0.002)
    T.box((W - 0.10, 0.60, 0.006), (0, 0, 0.323), liner, bevel=0.001)
    T.frame((W, 0.70), 0.06, 0.045, (0, 0, 0.8575), grey, bevel=0.006, rot=(90, 0, 0))
    # two wire dividers
    for x in (-0.25, 0.25):
        T.tube([(x, -0.29, 0.33), (x, 0.29, 0.33), (x, 0.29, 0.78), (x, -0.29, 0.78)], 0.004, (0, 0, 0), M("PaintWhite"), seg=5, closed=True, smooth=0)
        for k in range(1, 8):
            T.tube([(x, -0.29 + k * 0.0725, 0.33), (x, -0.29 + k * 0.0725, 0.78)], 0.002, (0, 0, 0), M("PaintWhite"), seg=4, smooth=0, caps=False)
    # front: brand panel, compressor vent, thermostat, drain, lock
    quad(0.84, 0.24, (-0.17, -0.3505, 0.50), "shop_ice_front")
    T.box((0.26, 0.004, 0.17), (W / 2 - 0.21, -0.3505, 0.22), M("PlasticDark"), bevel=0.001)
    T.grille(0.24, 0.15, 9, (W / 2 - 0.21, -0.354, 0.22), grey, depth=0.006)
    T.cyl(0.02, 0.012, (W / 2 - 0.21, -0.354, 0.40), grey, seg=16, axis='y', bevel=0.003)
    T.box((0.004, 0.006, 0.016), (W / 2 - 0.21, -0.361, 0.408), M("PlasticWhite"), bevel=0)
    T.box((0.006, 0.003, 0.006), (W / 2 - 0.15, -0.3505, 0.40), M("LedGreen"), bevel=0)
    T.cyl(0.012, 0.008, (0, -0.352, 0.80), M("Chrome"), seg=12, axis='y', bevel=0.002)
    T.cyl(0.012, 0.01, (-W / 2 + 0.12, -0.353, 0.12), grey, seg=10, axis='y', bevel=0.002)
    # sliding glass lids, one above the other
    for part, xc, z, sl in (("lid_l", -0.36, 0.892, 0.66), ("lid_r", 0.36, 0.906, -0.66)):
        T.part(part, (xc, 0, z), slide=(sl, 0, 0))
        T.box((0.74, 0.585, 0.005), (xc, 0, z + 0.0025), M("GlassFridge"), bevel=0, part=part, name="glass")
        for sx in (-1, 1):
            T.box((0.02, 0.60, 0.012), (xc + sx * 0.375, 0, z + 0.003), alu, bevel=0.003, part=part)
        for sy in (-1, 1):
            T.box((0.74, 0.012, 0.01), (xc, sy * 0.298, z + 0.003), alu, bevel=0.002, part=part)
        T.box((0.26, 0.03, 0.012), (xc, -0.25, z + 0.009), grey, bevel=0.004, part=part)                           # grip


def ice_box(lid, c, yaw=0.0):
    m, r = LP.use(lid)
    plain = LP.sub(r, 0.01, 0.02, 0.05, 0.08)
    T.mapped_box((0.19, 0.12, 0.058), (c[0], c[1], c[2] + 0.029), m, dict(front=plain, back=plain, left=plain, right=plain, bottom=plain, top=r), bevel=0.003, rot=(0, 0, yaw))


def freezer_stock(seed=21):
    rng = np.random.default_rng(seed)
    for sy, n in ((-0.145, 12), (0.145, 10)):
        for k in range(n):
            lay_box("frozen_pizza", (-0.585 + rng.uniform(-0.008, 0.008), sy + rng.uniform(-0.006, 0.006), 0.328 + k * 0.0356), rng.uniform(-4, 4))
    lids = ("shop_ice_van", "shop_ice_choc", "shop_ice_erd")
    cols = [(-0.345, 90)] + [(x, 0) for x in (-0.13, 0.08)] + [(x, 0) for x in (0.385, 0.595)]
    for ci, (x, yaw) in enumerate(cols):
        ys = (-0.20, 0.0, 0.20) if yaw else (-0.21, -0.07, 0.07, 0.21)
        for y in ys:
            for k in range(int(rng.integers(5, 9))):
                ice_box(lids[(ci + (k // 3)) % 3], (x + rng.uniform(-0.006, 0.006), y + rng.uniform(-0.004, 0.004), 0.328 + k * 0.059), yaw + rng.uniform(-3, 3))


@asset("chest_freezer", "refrigeration", "Ice-cream chest freezer with two sliding glass lids (empty)", dims=(1.55, 0.72, 0.92), collider="box", budget=9000, maxmats=14,
       interact="glass lids slide sideways over each other (parts lid_l +0.66 m, lid_r -0.66 m along X)")
def chest_freezer():
    freezer_body()


@asset("chest_freezer_stocked", "refrigeration", "Ice-cream chest freezer, stocked with ice-cream boxes and frozen pizza", dims=(1.55, 0.72, 0.92), collider="box",
       budget=22000, maxmats=16, interact="glass lids slide sideways (parts lid_l, lid_r)")
def chest_freezer_stocked():
    freezer_body()
    freezer_stock()


@asset("countertop_cooler", "refrigeration", "Countertop glass-door drinks cooler, stocked with cans", dims=(0.43, 0.49, 0.72), collider="box", budget=30000, maxmats=16,
       interact="glass door opens on the right hinge (part door, 105 deg)", notes="stands on a counter or on the impulse shelf")
def countertop_cooler():
    W, H = 0.43, 0.72
    body, liner, black = M("PaintAnthracite"), M("PlasticWhite"), M("PlasticBlack")
    for sx in (-1, 1):
        T.box((0.03, 0.40, H), (sx * (W / 2 - 0.015), 0.03, H / 2), body, bevel=0.004)
        T.box((0.003, 0.36, 0.52), (sx * (W / 2 - 0.032), 0.02, 0.36), liner, bevel=0.001)
        for y in (-0.12, 0.19):
            T.cyl(0.016, 0.012, (sx * (W / 2 - 0.05), y, 0.006), black, seg=10, bevel=0.002)
    T.box((W - 0.06, 0.03, H - 0.012), (0, 0.215, H / 2 + 0.006), body, bevel=0.003)
    T.box((W - 0.06, 0.37, 0.03), (0, 0.015, H - 0.015), body, bevel=0.003)
    T.box((W - 0.06, 0.37, 0.088), (0, 0.015, 0.056), liner, bevel=0.003)
    T.box((W - 0.064, 0.004, 0.52), (0, 0.198, 0.36), liner, bevel=0.001)
    T.box((W, 0.03, 0.10), (0, -0.185, H - 0.05), body, bevel=0.004)
    quad(0.38, 0.089, (0, -0.2005, H - 0.05), "fridge_header")
    T.box((W, 0.03, 0.088), (0, -0.185, 0.056), body, bevel=0.004)
    T.grille(W - 0.10, 0.05, 5, (0, -0.2015, 0.056), black, depth=0.005)
    T.box((0.01, 0.008, 0.48), (W / 2 - 0.038, -0.155, 0.36), M("LightCool"), bevel=0.002)
    for z in (0.27, 0.44):
        wire_shelf(W - 0.072, 0.32, (0, 0.03, z), rods=8)
    glass_door(W, 0, 1, "door", z0=0.10, z1=0.62, y=-0.185, handle=0.22, bar=0.036)
    for z, pids, s in ((0.101, ["energy_can", "energy_blue_can"], 1), (0.279, ["icecoffee_can", "energy_can"], 2), (0.449, ["cola_can", "soda_orange_can", "cola_zero_can"], 3)):
        PL.row(pids, -0.17, 0.17, -0.125, z, depth=0.30, seg=8, max_deep=3, seed=90 + s, fill=0.9)


# ================================================================================================ artwork: shop details

EXT_RED = (0.74, 0.06, 0.05)
LP.swatch(EXT_RED, 0.7, "Shop")
L("shop_mat_logo", 600, 200, [("fill", (0.07, 0.07, 0.08)), ("icon", "mountain", 0.13, 0.5, 0.26, (0.50, 0.51, 0.50), (0.30, 0.31, 0.30)),
                              ("text", "RIGIBLICK", 0.60, 0.60, 0.34, (0.56, 0.57, 0.56), "black", "c", 0.68),
                              ("text", "Tankstelle & Shop  ·  24 h", 0.60, 0.20, 0.12, (0.45, 0.46, 0.45), "bold", "c", 0.66)], 0.08)
L("shop_wet", 300, 600, [("fill", YEL), ("poly", [(0.5, 0.93), (0.10, 0.58), (0.90, 0.58)], INK), ("poly", [(0.5, 0.875), (0.19, 0.605), (0.81, 0.605)], YEL),
                         ("circle", 0.585, 0.80, 0.018, INK), ("line", 0.56, 0.775, 0.47, 0.70, 0.024, INK), ("line", 0.47, 0.70, 0.60, 0.665, 0.02, INK),
                         ("line", 0.60, 0.665, 0.64, 0.69, 0.016, INK), ("line", 0.47, 0.70, 0.38, 0.655, 0.02, INK), ("line", 0.38, 0.655, 0.33, 0.69, 0.016, INK),
                         ("line", 0.54, 0.755, 0.40, 0.775, 0.016, INK), ("line", 0.55, 0.75, 0.66, 0.73, 0.016, INK), ("line", 0.28, 0.635, 0.72, 0.635, 0.008, INK),
                         ("text", "ACHTUNG", 0.5, 0.47, 0.075, INK, "impact", "c", 0.86), ("text", "RUTSCHGEFAHR", 0.5, 0.385, 0.046, INK, "black", "c", 0.86),
                         ("rect", 0.1, 0.33, 0.8, 0.006, INK), ("text", "Nasser Boden", 0.5, 0.275, 0.04, INK, "bold", "c", 0.86),
                         ("text", "Sol mouillé", 0.5, 0.21, 0.034, INK, "bold", "c", 0.86), ("text", "Pavimento bagnato", 0.5, 0.155, 0.03, INK, "bold", "c", 0.86),
                         ("rect", 0, 0, 1, 0.07, INK)], 0.45)
L("shop_bin_lbl", 240, 140, [("fill", WHITE), ("rect", 0, 0, 1, 0.14, G), ("text", "ABFALL", 0.5, 0.66, 0.30, INK, "black", "c", 0.86),
                             ("text", "Déchets  ·  Rifiuti", 0.5, 0.32, 0.13, INK, "bold", "c", 0.86)])
L("shop_ext_lbl", 520, 250, [("fill", EXT_RED), ("view", 0.36, 0, 0.64, 1), ("rect", 0.04, 0.06, 0.92, 0.88, (0.95, 0.94, 0.90), 0.04),
                             ("text", "FEUERLÖSCHER", 0.5, 0.84, 0.10, EXT_RED, "black", "c", 0.84), ("text", "6 kg ABC-Pulver  ·  Brandklassen A B C", 0.5, 0.72, 0.045, INK, "bold", "c", 0.84)]
  + [("rect", 0.10 + k * 0.28, 0.40, 0.24, 0.24, EXT_RED, 0.02) for k in range(3)]
  + [("icon", ic, 0.22 + k * 0.28, 0.52, 0.08, WHITE, YEL) for k, ic in enumerate(("ring", "arrow", "flame"))]
  + [("text", t, 0.22 + k * 0.28, 0.34, 0.036, INK, "bold", "c", 0.26) for k, t in enumerate(("1. Stift ziehen", "2. Zielen", "3. Drücken"))]
  + [("text", "Nur aufrecht verwenden. Mindestabstand 1 m.", 0.5, 0.24, 0.034, INK, "regular", "c", 0.84), ("rect", 0.10, 0.09, 0.36, 0.10, (0.30, 0.62, 0.30), 0.02),
     ("text", "geprüft 03/24", 0.28, 0.14, 0.04, WHITE, "bold", "c", 0.32), ("text", "FLAMMEX AG", 0.72, 0.14, 0.05, INK, "black", "c", 0.36)], 0.6)
L("shop_ext_sign", 200, 200, [("fill", (0.80, 0.06, 0.05)), ("rect", 0.36, 0.14, 0.24, 0.46, WHITE, 0.04), ("rect", 0.44, 0.60, 0.08, 0.10, WHITE),
                              ("line", 0.38, 0.74, 0.62, 0.77, 0.045, WHITE), ("line", 0.38, 0.68, 0.56, 0.68, 0.035, WHITE), ("line", 0.52, 0.66, 0.70, 0.56, 0.03, WHITE),
                              ("line", 0.70, 0.56, 0.70, 0.38, 0.03, WHITE), ("icon", "flame", 0.80, 0.22, 0.11, WHITE, (0.80, 0.06, 0.05))], 0.4)
L("shop_exit", 400, 200, [("fill", EXITG), ("rect", 0.66, 0.10, 0.22, 0.80, WHITE), ("circle", 0.435, 0.80, 0.07, WHITE),
                          ("line", 0.42, 0.70, 0.35, 0.44, 0.10, WHITE), ("line", 0.40, 0.66, 0.50, 0.54, 0.055, WHITE), ("line", 0.50, 0.54, 0.57, 0.58, 0.05, WHITE),
                          ("line", 0.39, 0.66, 0.30, 0.60, 0.055, WHITE), ("line", 0.30, 0.60, 0.27, 0.46, 0.05, WHITE),
                          ("line", 0.35, 0.44, 0.45, 0.32, 0.065, WHITE), ("line", 0.45, 0.32, 0.45, 0.12, 0.06, WHITE), ("line", 0.45, 0.12, 0.51, 0.12, 0.05, WHITE),
                          ("line", 0.35, 0.44, 0.26, 0.28, 0.065, WHITE), ("line", 0.26, 0.28, 0.16, 0.24, 0.06, WHITE),
                          ("icon", "arrow", 0.12, 0.74, 0.09, WHITE)], 0.7)
L("shop_clock", 400, 400, [("fill", (0.95, 0.95, 0.93))]
  + [("line", 0.5 + (0.38 if k % 5 == 0 else 0.435) * math.sin(math.radians(k * 6)), 0.5 + (0.38 if k % 5 == 0 else 0.435) * math.cos(math.radians(k * 6)),
      0.5 + 0.465 * math.sin(math.radians(k * 6)), 0.5 + 0.465 * math.cos(math.radians(k * 6)), 0.016 if k % 5 == 0 else 0.005, INK) for k in range(60)]
  + [("text", str(h or 12), 0.5 + 0.30 * math.sin(math.radians(h * 30)), 0.5 + 0.30 * math.cos(math.radians(h * 30)), 0.085, INK, "bold", "c", 0.2) for h in (0, 3, 6, 9)]
  + [("text", "RIGI QUARZ", 0.5, 0.36, 0.028, GREY, "bold", "c", 0.3)], 0.5)


def _poster_art(lid, el):
    L(lid, 420, 594, el + [("rect", 0, 0, 1, 0.075, G), ("text", "RIGIBLICK  Tankstelle & Shop", 0.5, 0.037, 0.026, WHITE, "black", "c", 0.9)], 0.5)


_poster_art("shop_poster_a", [("grad", (0.20, 0.11, 0.06), (0.50, 0.30, 0.15)), ("icon", "cup", 0.36, 0.50, 0.17, CREAM, (0.80, 0.62, 0.40)),
                              ("ellipse", 0.36, 0.72, 0.03, 0.05, (0.80, 0.70, 0.60)), ("ellipse", 0.44, 0.76, 0.025, 0.04, (0.80, 0.70, 0.60)),
                              ("text", "KAFI +", 0.5, 0.92, 0.075, CREAM, "impact", "c", 0.86), ("text", "GIPFELI", 0.5, 0.835, 0.075, YEL, "impact", "c", 0.86),
                              ("circle", 0.74, 0.34, 0.13, RED), ("text", "4.50", 0.74, 0.35, 0.07, WHITE, "impact", "c", 0.3), ("text", "CHF", 0.74, 0.27, 0.025, WHITE, "bold", "c", 0.2),
                              ("text", "jeden Morgen 5 bis 10 Uhr", 0.5, 0.13, 0.034, CREAM, "bold", "c", 0.86)])
_poster_art("shop_poster_b", [("fill", (0.93, 0.88, 0.70)), ("rect", 0.06, 0.10, 0.88, 0.84, (0.10, 0.36, 0.18), 0.03), ("icon", "wheat", 0.5, 0.56, 0.15, GOLD),
                              ("text", "HOPFENHANS", 0.5, 0.86, 0.066, CREAM, "serif", "c", 0.8), ("text", "Lager hell  ·  6 × 50 cl", 0.5, 0.775, 0.032, GOLD, "bold", "c", 0.8),
                              ("rect", 0.18, 0.15, 0.64, 0.17, YEL, 0.03), ("text", "9.90", 0.56, 0.235, 0.10, RED, "impact", "c", 0.4), ("text", "nur", 0.28, 0.235, 0.04, INK, "black", "c", 0.2),
                              ("text", "Kein Verkauf an unter 16-Jährige", 0.5, 0.115, 0.02, CREAM, "bold", "c", 0.8)])
_poster_art("shop_poster_c", [("grad", (0.20, 0.06, 0.30), (0.46, 0.16, 0.56))] + [("icon", "star", 0.12 + 0.19 * k, 0.90 - 0.05 * (k % 2), 0.03, YEL) for k in range(5)]
              + [("text", "GLÜCKSLOS", 0.5, 0.76, 0.085, YEL, "impact", "c", 0.88), ("text", "JACKPOT", 0.5, 0.60, 0.06, WHITE, "black", "c", 0.8),
                 ("text", "2,4 Mio.", 0.5, 0.47, 0.12, WHITE, "impact", "c", 0.86), ("rect", 0.12, 0.20, 0.76, 0.14, YEL, 0.03),
                 ("text", "Hier an der Kasse!", 0.5, 0.27, 0.05, PURPLE, "black", "c", 0.7), ("text", "Teilnahme ab 18 Jahren", 0.5, 0.125, 0.024, WHITE, "bold", "c", 0.8)])
_poster_art("shop_aboard", [("fill", YEL), ("poly", [(0, 1), (1, 1), (1, 0.62), (0, 0.72)], RED), ("text", "HEISSI", 0.5, 0.90, 0.08, YEL, "impact", "c", 0.86),
                            ("text", "WURSCHT", 0.5, 0.79, 0.09, WHITE, "impact", "c", 0.86), ("icon", "flame", 0.24, 0.47, 0.11, RED, YEL),
                            ("text", "+ Brot", 0.62, 0.54, 0.05, INK, "black", "c", 0.5), ("text", "+ Getränk", 0.62, 0.45, 0.05, INK, "black", "c", 0.5),
                            ("circle", 0.5, 0.23, 0.12, RED), ("text", "6.50", 0.5, 0.235, 0.075, WHITE, "impact", "c", 0.3), ("text", "Tag und Nacht", 0.5, 0.105, 0.03, INK, "bold", "c", 0.8)])
L("shop_24h", 400, 400, [("fill", G), ("circle", 0.5, 0.5, 0.47, WHITE), ("circle", 0.5, 0.5, 0.44, G), ("text", "24h", 0.5, 0.56, 0.30, WHITE, "impact", "c", 0.66),
                         ("text", "OFFEN  ·  OUVERT", 0.5, 0.30, 0.06, YEL, "black", "c", 0.6), ("text", "APERTO", 0.5, 0.21, 0.05, YEL, "black", "c", 0.4),
                         ("icon", "mountain", 0.5, 0.81, 0.08, WHITE, G)], 0.7)
L("shop_hours", 400, 260, [("fill", (0.96, 0.96, 0.94)), ("rect", 0, 0.80, 1, 0.20, G), ("text", "ÖFFNUNGSZEITEN", 0.5, 0.90, 0.10, WHITE, "black", "c", 0.9)]
  + [e for k, (a, b) in enumerate((("Shop", "täglich 0 – 24 Uhr"), ("Tankstelle", "täglich 0 – 24 Uhr"), ("Waschanlage", "7 – 20 Uhr"), ("Nachtschalter", "23 – 5 Uhr")))
     for e in (("text", a, 0.07, 0.68 - k * 0.16, 0.07, INK, "bold", "l", 0.4), ("text", b, 0.93, 0.68 - k * 0.16, 0.07, INK, "regular", "r", 0.45),
               ("rect", 0.07, 0.605 - k * 0.16, 0.86, 0.004, GREY))], 0.6)
L("shop_sani", 210, 280, [("fill", WHITE), ("rect", 0, 0.74, 1, 0.26, (0.10, 0.40, 0.72)), ("text", "Bitte Hände", 0.5, 0.91, 0.065, WHITE, "black", "c", 0.86),
                          ("text", "desinfizieren", 0.5, 0.81, 0.065, WHITE, "black", "c", 0.86), ("icon", "drop", 0.5, 0.48, 0.13, (0.10, 0.40, 0.72)),
                          ("icon", "plus", 0.5, 0.44, 0.05, WHITE), ("text", "Merci!  Grazie!", 0.5, 0.14, 0.06, INK, "bold", "c", 0.86)], 0.5)
L("shop_atm_screen", 400, 300, [("grad", (0.02, 0.10, 0.22), BANK), ("rect", 0, 0.86, 1, 0.14, (0.02, 0.08, 0.18)), ("icon", "mountain", 0.07, 0.93, 0.045, WHITE, SKY),
                                ("text", "BERGKASSE", 0.14, 0.93, 0.06, WHITE, "black", "l", 0.4), ("text", "23:47", 0.96, 0.93, 0.05, WHITE, "ui", "r", 0.2),
                                ("text", "Willkommen", 0.5, 0.70, 0.11, WHITE, "uib", "c", 0.8), ("text", "Bienvenue  ·  Benvenuti  ·  Welcome", 0.5, 0.58, 0.04, (0.75, 0.86, 0.96), "ui", "c", 0.8),
                                ("rect", 0.36, 0.26, 0.28, 0.20, (0.90, 0.92, 0.95), 0.03), ("rect", 0.36, 0.38, 0.28, 0.04, (0.25, 0.27, 0.30)),
                                ("rect", 0.40, 0.29, 0.07, 0.05, GOLD, 0.01), ("text", "Bitte Karte einführen", 0.5, 0.15, 0.06, WHITE, "uib", "c", 0.8),
                                ("icon", "arrow", 0.80, 0.36, 0.05, YEL)], 0.9)
L("shop_atm_top", 560, 160, [("fill", BANK), ("rect", 0, 0, 1, 0.08, YEL), ("icon", "mountain", 0.10, 0.54, 0.22, WHITE, SKY),
                             ("text", "BANCOMAT", 0.58, 0.62, 0.36, WHITE, "impact", "c", 0.70), ("text", "BERGKASSE  ·  Geld rund um die Uhr", 0.58, 0.24, 0.12, (0.80, 0.90, 1.0), "bold", "c", 0.70)], 0.8)
L("shop_atm_logo", 300, 100, [("fill", (0.62, 0.64, 0.66)), ("icon", "mountain", 0.13, 0.52, 0.26, BANK, WHITE), ("text", "BERGKASSE", 0.62, 0.62, 0.30, BANK, "black", "c", 0.66),
                              ("text", "Genossenschaftsbank seit 1891", 0.62, 0.24, 0.11, INK, "bold", "c", 0.66)], 0.4)
L("shop_atm_cards", 240, 70, [("fill", WHITE), ("circle", 0.11, 0.5, 0.30, TEAL), ("circle", 0.20, 0.5, 0.30, ORANGE), ("rect", 0.37, 0.18, 0.26, 0.64, NAVY, 0.1),
                              ("text", "KARTA", 0.50, 0.5, 0.26, WHITE, "black", "c", 0.22), ("rect", 0.70, 0.18, 0.26, 0.64, YEL, 0.1), ("text", "GIRA", 0.83, 0.5, 0.28, INK, "black", "c", 0.2)], 0.6)
L("shop_ac_badge", 160, 40, [("fill", (0.88, 0.88, 0.86)), ("text", "FRIGORA  inverter", 0.5, 0.5, 0.42, GREY, "cond", "c", 0.9)], 0.5)
L("shop_height", 80, 800, [("fill", WHITE)]
  + [("rect", 0, k / 6, 1, 1 / 6, c) for k, c in enumerate(((0.80, 0.12, 0.10), ORANGE, YEL, (0.30, 0.62, 0.30), (0.20, 0.45, 0.75), PURPLE))]
  + [e for k in range(6) for e in (("rect", 0, (k + 0.5) / 6 - 0.0015, 0.34, 0.003, WHITE), ("rect", 0, k / 6 - 0.001, 0.18, 0.002, WHITE),
                                   ("text", str(150 + 10 * k), 0.66, (k + 0.5) / 6, 0.026, WHITE if k != 2 else INK, "black", "c", 0.56))], 0.5)
L("shop_basket_sign", 300, 130, [("fill", G), ("text", "KÖRBE  ·  PANIERS", 0.5, 0.66, 0.24, WHITE, "black", "c", 0.9),
                                 ("text", "Bitte nach dem Einkauf zurückstellen", 0.5, 0.26, 0.11, YEL, "bold", "c", 0.9)])


# ================================================================================================ shop details

def basket(at, col, handles="down", part="main"):
    """Plastic lattice shopping basket 0.44 x 0.30 x 0.22 with two steel wire handles. `at` = middle of its underside."""
    x0, y0, z0 = at
    wt, dt, wb, db, h = 0.44, 0.30, 0.37, 0.235, 0.22
    T.box((wb, db, 0.006), (x0, y0, z0 + 0.003), col, bevel=0.002, seg=1, part=part)
    T.frame((wt, dt), 0.016, 0.018, (x0, y0, z0 + h - 0.009), col, bevel=0.004, rot=(90, 0, 0), part=part)

    def P(u, v, t):
        return (x0 + u * (wb / 2 + (wt - 0.016 - wb) / 2 * t), y0 + v * (db / 2 + (dt - 0.016 - db) / 2 * t), z0 + 0.004 + (h - 0.014) * t)
    uv = [(u, s) for s in (-1, 1) for u in np.linspace(-1, 1, 10)] + [(s, v) for s in (-1, 1) for v in np.linspace(-1, 1, 6)[1:-1]]
    for u, v in uv:
        T.tube([P(u, v, 0), P(u, v, 1)], 0.0035, (0, 0, 0), col, seg=4, smooth=0, caps=False, part=part)
    for t in (0.36, 0.70):
        T.tube([P(-1, -1, t), P(1, -1, t), P(1, 1, t), P(-1, 1, t)], 0.003, (0, 0, 0), col, seg=4, closed=True, smooth=0, part=part)
    zr = z0 + h - 0.008
    steel = M("Chrome")
    for s, hp in ((-1, "handle_a"), (1, "handle_b")):
        p = part
        if handles == "up":
            p = hp
            T.part(p, (x0, y0, zr), (1, 0, 0), angle=-86 * s)
            pts = [(x0 - 0.214, y0 + s * 0.006, zr), (x0 - 0.200, y0 + s * 0.006, zr + 0.15), (x0 + 0.200, y0 + s * 0.006, zr + 0.15), (x0 + 0.214, y0 + s * 0.006, zr)]
            T.cyl(0.009, 0.13, (x0, y0 + s * 0.006, zr + 0.15), M("PlasticBlack"), seg=10, axis='x', bevel=0.003, part=p)
        else:
            pts = [(x0 - 0.214, y0, zr), (x0 - 0.212, y0 + s * 0.156, zr - 0.012), (x0 + 0.212, y0 + s * 0.156, zr - 0.012), (x0 + 0.214, y0, zr)]
            T.cyl(0.009, 0.13, (x0, y0 + s * 0.156, zr - 0.012), M("PlasticBlack"), seg=8, axis='x', bevel=0.003, part=p)
        T.tube(pts, 0.003, (0, 0, 0), steel, seg=5, smooth=0, part=p)


@asset("shopping_basket", "shop", "Shopping basket, plastic lattice with two folding wire handles", dims=(0.44, 0.30, 0.37), tol=0.06, collider="box", budget=4000,
       interact="carryable; handles fold down (parts handle_a / handle_b turn about X, 86 deg to the front / rear)")
def shopping_basket():
    basket((0, 0, 0), M("PlasticGreen"), "up")


@asset("basket_stack_stand", "shop", "Stack of shopping baskets on a wheeled stand with sign", dims=(0.44, 0.36, 0.99), tol=0.06, collider="box", budget=16000, maxmats=10,
       interact="take a basket", notes="stands beside the entrance")
def basket_stack_stand():
    steel = M("Chrome")
    T.tube([(-0.19, -0.12, 0.09), (0.19, -0.12, 0.09), (0.19, 0.12, 0.09), (-0.19, 0.12, 0.09)], 0.009, (0, 0, 0), steel, seg=6, closed=True, smooth=0)
    T.box((0.38, 0.24, 0.006), (0, 0, 0.101), M("PaintAnthracite"), bevel=0.002)
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.cyl(0.028, 0.02, (sx * 0.17, sy * 0.11, 0.028), M("RubberGrey"), seg=12, axis='x', bevel=0.004)
            T.box((0.03, 0.04, 0.03), (sx * 0.17, sy * 0.11, 0.068), M("SteelDark"), bevel=0.003)
    T.tube([(-0.17, 0.12, 0.09), (-0.17, 0.17, 0.16), (-0.17, 0.17, 0.95), (-0.14, 0.17, 0.98), (0.14, 0.17, 0.98), (0.17, 0.17, 0.95), (0.17, 0.17, 0.16), (0.17, 0.12, 0.09)],
           0.009, (0, 0, 0), steel, seg=6, smooth=0)
    T.box((0.31, 0.008, 0.135), (0, 0.158, 0.88), M("PaintGreen"), bevel=0.002)
    quad(0.30, 0.13, (0, 0.1538, 0.88), "shop_basket_sign")
    for k in range(7):
        basket((0.003 * ((k * 5) % 3 - 1), 0.002 * ((k * 3) % 3 - 1), 0.105 + k * 0.05), M("PlasticRed" if k == 4 else "PlasticGreen"))


@asset("floor_mat_entrance", "shop", "Entrance floor mat, ribbed rubber and aluminium with logo plate", dims=(1.8, 1.0, 0.016), collider="none", budget=4000, tol=0.05,
       notes="lies inside the sliding door; walkable (no collider)")
def floor_mat_entrance():
    rub = M("Rubber")
    pile = M.fabric("ShopMatPile", (0.09, 0.09, 0.10))
    T.box((1.8, 1.0, 0.006), (0, 0, 0.003), rub, bevel=0.002, seg=1)
    T.frame((1.8, 1.0), 0.06, 0.010, (0, 0, 0.008), rub, bevel=0.004, rot=(90, 0, 0))
    for i in range(27):
        y = -0.42 + i * 0.84 / 26
        T.box((1.66, 0.021 if i % 2 else 0.012, 0.008), (0, y, 0.010), pile if i % 2 else M("Aluminium"), bevel=0.002, seg=1)
    T.box((0.76, 0.27, 0.010), (0, 0, 0.0105), rub, bevel=0.003)
    quad(0.72, 0.24, (0, 0, 0.0157), "shop_mat_logo", rot=(-90, 0, 0))


@asset("wet_floor_sign", "shop", "Wet-floor A-sign, yellow folding plastic (Achtung Rutschgefahr)", dims=(0.30, 0.30, 0.64), tol=0.06, collider="box", budget=3000,
       interact="carryable: put it next to a spill")
def wet_floor_sign():
    yel = M("PlasticYellow")
    drop = 0.0157
    for s in (-1, 1):
        mk = T.mark()
        T.extrude(T.rounded_rect(0.30, 0.64, 0.035), 0.006, (0, 0, 0.32), yel, bevel=0.0015, holes=[T.cutter_box((0.11, 0.05, 0.032), (0, 0, 0.585))])
        quad(0.26, 0.52, (0, -0.0032, 0.285), "shop_wet")
        for sx in (-1, 1):
            T.box((0.05, 0.012, 0.012), (sx * 0.11, 0, 0.004), M("Rubber"), bevel=0.003)
        obs = T.since(mk)
        if s > 0:
            T.move(obs, rot=(0, 0, 180))
        T.move(obs, rot=(13 * s, 0, 0), about=(0, 0, 0.64))
        T.move(obs, by=(0, 0, -drop))
    for sx in (-1, 1):
        T.cyl(0.011, 0.05, (sx * 0.09, 0, 0.64 - drop), yel, seg=10, axis='x', bevel=0.003)
        T.box((0.004, 0.19, 0.014), (sx * 0.152, 0, 0.26), M("PlasticBlack"), bevel=0.001)


@asset("waste_bin_swing", "shop", "Shop waste bin with swing flap, brushed steel", dims=(0.346, 0.346, 0.774), tol=0.06, collider="box", budget=4000,
       interact="flap swings inwards (part flap, hinge along X at its top edge, 55 deg)")
def waste_bin_swing():
    steel = M("SteelBrushed")
    T.box((0.32, 0.32, 0.03), (0, 0, 0.015), M("PlasticBlack"), bevel=0.004)
    T.box((0.34, 0.34, 0.53), (0, 0, 0.295), steel, bevel=0.012, seg=3)
    T.box((0.346, 0.346, 0.014), (0, 0, 0.567), M("PlasticBlack"), bevel=0.003)                                    # edge of the liner bag
    hood = T.box((0.34, 0.34, 0.20), (0, 0, 0.674), M("PaintAnthracite"), bevel=0.03, seg=3)
    T.cut(hood, T.cutter_box((0.25, 0.22, 0.13), (0, -0.10, 0.665)))
    T.part("flap", (0, -0.163, 0.728), (1, 0, 0), angle=55)
    T.box((0.244, 0.006, 0.126), (0, -0.163, 0.666), steel, bevel=0.002, part="flap")
    T.cyl(0.005, 0.25, (0, -0.163, 0.728), M("SteelDark"), seg=8, axis='x', bevel=0.001, part="flap")
    quad(0.13, 0.076, (0, -0.1662, 0.662), "shop_bin_lbl", part="flap")
    T.box((0.10, 0.004, 0.012), (0, -0.172, 0.50), M("PlasticBlack"), bevel=0.002)                                 # door pull of the body
    T.box((0.002, 0.003, 0.50), (0.12, -0.1705, 0.30), M("SteelDark"), bevel=0)


@asset("fire_extinguisher_wall", "shop", "Fire extinguisher 6 kg on a wall bracket with location sign", dims=(0.205, 0.178, 0.90), tol=0.08, wall=True, collider="box",
       budget=5000, notes="z = 0 is the underside of the extinguisher: mount 0.75 m above the floor (sign then at 1.45 - 1.65 m)")
def fire_extinguisher_wall():
    m, r = LP.use("shop_ext_lbl")                     # swatches sit at the same place on every atlas page
    pt = LP.flat(EXT_RED, 0.7, "Shop")[1]
    cy = -0.098
    black, dark, chrome = M("PlasticBlack"), M("SteelDark"), M("Chrome")
    T.lathe([(0, 0.012), (0.068, 0.012), (0.075, 0.02), (0.075, 0.13), (0.075, 0.37), (0.075, 0.40), (0.070, 0.435), (0.050, 0.47), (0.024, 0.488), (0.024, 0.50), (0, 0.50)],
            (0, cy, 0), m, seg=24, flat=pt, bands=[(0.13, 0.37, r)])
    T.cyl(0.078, 0.022, (0, cy, 0.011), black, seg=24, bevel=0.004)
    T.cyl(0.02, 0.05, (0, cy, 0.522), chrome, seg=12, bevel=0.003)
    T.box((0.115, 0.022, 0.008), (0.04, cy, 0.532), black, bevel=0.003, rot=(0, 6, 0))
    T.box((0.125, 0.022, 0.008), (0.045, cy, 0.562), M("PaintRed"), bevel=0.003, rot=(0, -14, 0))
    T.torus(0.012, 0.002, (-0.028, cy - 0.013, 0.548), chrome, seg=12, rseg=4, rot=(90, 0, 0))
    T.cyl(0.015, 0.012, (0, cy - 0.024, 0.52), chrome, seg=14, axis='y', bevel=0.002)
    T.cyl(0.012, 0.002, (0, cy - 0.031, 0.52), M("PlasticWhite"), seg=14, axis='y', bevel=0)
    T.box((0.008, 0.002, 0.004), (0.003, cy - 0.0325, 0.526), M("LedGreen"), bevel=0)
    T.tube([(-0.018, cy, 0.52), (-0.07, cy - 0.01, 0.50), (-0.094, cy - 0.02, 0.40), (-0.092, cy - 0.03, 0.26), (-0.088, cy - 0.035, 0.16)], 0.008, (0, 0, 0),
           M("Rubber"), seg=8)
    T.cyl(0.016, 0.055, (-0.088, cy - 0.036, 0.135), black, seg=12, r2=0.010, bevel=0.002)
    T.box((0.022, 0.03, 0.012), (-0.082, cy - 0.022, 0.21), black, bevel=0.003)
    T.box((0.045, 0.004, 0.40), (0, -0.002, 0.31), dark, bevel=0.001)
    T.torus(0.077, 0.004, (0, cy, 0.30), dark, seg=24, rseg=4)
    T.box((0.03, 0.03, 0.006), (0, -0.017, 0.506), dark, bevel=0.001)
    T.box((0.07, 0.035, 0.006), (0, -0.019, 0.004), dark, bevel=0.001)
    T.box((0.20, 0.003, 0.20), (0, -0.0015, 0.80), M("PlasticWhite"), bevel=0.001)
    quad(0.19, 0.19, (0, -0.0032, 0.80), "shop_ext_sign")


@asset("exit_sign_lit", "shop", "Illuminated emergency exit sign, ceiling mounted, double sided", dims=(0.42, 0.052, 0.282), tol=0.08, hang=True, collider="none",
       budget=2500, notes="self-lit faces (material Atlas_Shop0Glow); stays on in a power cut")
def exit_sign_lit():
    white = M("PlasticWhite")
    T.box((0.30, 0.05, 0.012), (0, 0, -0.006), white, bevel=0.003)
    for x in (-0.12, 0.12):
        T.cyl(0.006, 0.052, (x, 0, -0.037), M("Chrome"), seg=10, bevel=0.001)
    T.box((0.42, 0.05, 0.215), (0, 0, -0.1695), white, bevel=0.006)
    quad(0.39, 0.195, (0, -0.0255, -0.166), "shop_exit", glow=True)
    quad(0.39, 0.195, (0, 0.0255, -0.166), "shop_exit", rot=(0, 0, 180), glow=True)
    T.box((0.36, 0.03, 0.006), (0, 0, -0.279), M("LightCool"), bevel=0.002)
    T.box((0.005, 0.003, 0.005), (0.197, -0.0255, -0.268), M("LedGreen"), bevel=0)
    T.cyl(0.004, 0.004, (0.212, 0, -0.25), M("PlasticDark"), seg=8, axis='x', bevel=0.001)


@asset("cctv_dome", "shop", "CCTV dome camera, ceiling mounted", dims=(0.132, 0.132, 0.09), tol=0.1, hang=True, collider="none", budget=2500,
       story="the red LED shows that the camera records")
def cctv_dome():
    T.cyl(0.066, 0.03, (0, 0, -0.015), M("PlasticWhite"), seg=24, bevel=0.004)
    T.cyl(0.058, 0.008, (0, 0, -0.033), M("PlasticBlack"), seg=24, bevel=0.002)
    c, rot = (0, -0.006, -0.056), (125, 0, 20)
    T.cyl(0.027, 0.034, c, M("PlasticBlack"), seg=14, bevel=0.004, rot=rot)
    T.cyl(0.014, 0.01, offset(c, rot, (0, 0, 0.02)), M("Chrome"), seg=12, bevel=0.002, rot=rot)
    T.cyl(0.010, 0.004, offset(c, rot, (0, 0, 0.0245)), M("ScreenOff"), seg=12, bevel=0.001, rot=rot)
    R = 0.054
    T.lathe([(0, 0)] + [(R * math.cos(math.radians(a)), -R * math.sin(math.radians(a))) for a in range(0, 90, 10)] + [(0, -R)], (0, 0, -0.035), M("GlassDark"), seg=24)
    T.cyl(0.003, 0.003, (0.03, -0.0585, -0.02), M("LedRed"), seg=8, axis='y', bevel=0)


def led_panel(w, d):
    white = M("PaintWhite")
    T.frame((w, d), 0.022, 0.045, (0, 0, -0.0225), white, bevel=0.003, rot=(90, 0, 0))
    T.box((w - 0.04, d - 0.04, 0.03), (0, 0, -0.016), white, bevel=0.002)
    T.box((w - 0.044, d - 0.044, 0.004), (0, 0, -0.040), M("LightCool"), bevel=0.001)
    for sx in (-1, 1):
        for sy in (-1, 1):
            T.cyl(0.004, 0.002, (sx * (w / 2 - 0.011), sy * (d / 2 - 0.011), -0.0455), M("Chrome"), seg=8, bevel=0.0005)
    for k in range(1, int(round(w / 0.62))):
        T.box((0.012, d - 0.044, 0.006), (-w / 2 + k * w / round(w / 0.62), 0, -0.042), white, bevel=0.001)


@asset("ceiling_led_panel", "shop", "Ceiling LED light panel 0.6 x 0.6 m, surface mounted", dims=(0.62, 0.62, 0.046), tol=0.08, hang=True, collider="none", budget=1500,
       notes="diffuser uses the emissive material LightCool; add the Unity light below it")
def ceiling_led_panel():
    led_panel(0.62, 0.62)


@asset("ceiling_led_panel_120", "shop", "Ceiling LED light panel 1.2 x 0.6 m, surface mounted", dims=(1.24, 0.62, 0.046), tol=0.08, hang=True, collider="none", budget=1500,
       notes="variant of ceiling_led_panel in the size of the existing shop lights")
def ceiling_led_panel_120():
    led_panel(1.24, 0.62)


@asset("fluorescent_batten", "shop", "Twin fluorescent batten light 1.2 m with reflector", dims=(1.29, 0.15, 0.082), tol=0.08, hang=True, collider="none", budget=3000,
       notes="tubes use the emissive material LightCool (flicker candidates: storage, corridor)")
def fluorescent_batten():
    white = M("PaintWhite")
    T.box((1.25, 0.07, 0.04), (0, 0, -0.02), white, bevel=0.004)
    for s in (-1, 1):
        T.box((1.25, 0.05, 0.003), (0, s * 0.052, -0.046), white, bevel=0.001, rot=(-25 * s, 0, 0))
        T.cyl(0.013, 1.18, (0, s * 0.035, -0.068), M("LightCool"), seg=12, axis='x', bevel=0.001)
        for sx in (-1, 1):
            T.box((0.018, 0.03, 0.04), (sx * 0.612, s * 0.035, -0.056), M("PlasticWhite"), bevel=0.003)
            T.cyl(0.0135, 0.014, (sx * 0.596, s * 0.035, -0.068), M("Aluminium"), seg=12, axis='x', bevel=0.001)
    for sx in (-1, 1):
        T.box((0.02, 0.15, 0.06), (sx * 0.635, 0, -0.03), M("PlasticWhite"), bevel=0.004)
    T.box((0.10, 0.04, 0.004), (0, 0, -0.042), M("PlasticWhite"), bevel=0.001)                                     # starter cover


@asset("ceiling_vent_diffuser", "shop", "Ceiling ventilation diffuser 0.6 m, four-way louvres", dims=(0.595, 0.595, 0.05), tol=0.08, hang=True, collider="none",
       budget=3000)
def ceiling_vent_diffuser():
    white = M("PaintWhite")
    T.frame((0.56, 0.56), 0.012, 0.044, (0, 0, -0.022), white, bevel=0.002, rot=(90, 0, 0))
    T.frame((0.595, 0.595), 0.035, 0.008, (0, 0, -0.046), white, bevel=0.003, rot=(90, 0, 0))
    T.box((0.54, 0.54, 0.004), (0, 0, -0.004), M("PlasticBlack"), bevel=0)
    for k, s in enumerate((0.47, 0.36, 0.25, 0.14)):
        T.frame((s, s), 0.034, 0.005, (0, 0, -0.041 + k * 0.008), white, bevel=0.002, rot=(90, 0, 0))
    T.box((0.07, 0.07, 0.005), (0, 0, -0.011), white, bevel=0.002)
    for a in (45, -45):
        T.box((0.70, 0.008, 0.004), (0, 0, -0.008), white, bevel=0.001, rot=(0, 0, a))


@asset("smoke_detector", "shop", "Ceiling smoke detector with test button and LED", dims=(0.112, 0.112, 0.052), tol=0.1, hang=True, collider="none", budget=2000)
def smoke_detector():
    white = M("PlasticWhite")
    T.cyl(0.056, 0.012, (0, 0, -0.006), white, seg=24, bevel=0.003)
    T.lathe([(0, -0.012), (0.050, -0.012), (0.050, -0.030), (0.044, -0.037), (0.030, -0.046), (0, -0.050)], (0, 0, 0), white, seg=24)
    for k in range(12):
        a = math.radians(k * 30)
        for dz in (0.0, 0.006):
            T.box((0.016, 0.002, 0.003), (0.0502 * math.cos(a), 0.0502 * math.sin(a), -0.019 - dz), M("PlasticDark"), bevel=0, rot=(0, 0, k * 30 + 90))
    T.cyl(0.009, 0.004, (0, 0, -0.050), M("PlasticLight"), seg=12, bevel=0.001)
    T.cyl(0.0025, 0.003, (0.026, 0, -0.0475), M("LedRed"), seg=8, bevel=0)


@asset("shop_wall_clock", "shop", "Round wall clock, black rim, quartz", dims=(0.314, 0.043, 0.314), tol=0.08, wall=True, collider="none", budget=3000,
       interact="hands are parts (hand_h, hand_m, hand_s turn about Y through the centre, clockwise positive); modelled at 11:47",
       notes="z = 0 is the lower edge of the rim: mount about 2.2 m above the floor")
def wall_clock():
    c = 0.157
    black = M("PlasticBlack")
    T.cyl(0.15, 0.03, (0, -0.015, c), black, seg=32, axis='y', bevel=0.004)
    T.torus(0.146, 0.011, (0, -0.032, c), black, seg=32, rseg=6, rot=(90, 0, 0))
    disc(0.138, (0, -0.0305, c), "shop_clock")
    for part, size, y, off, ang, mat in (("hand_h", (0.012, 0.002, 0.085), -0.033, 0.028, 353.5, black), ("hand_m", (0.008, 0.002, 0.125), -0.0355, 0.048, 282.0, black),
                                         ("hand_s", (0.003, 0.0015, 0.135), -0.0375, 0.045, 96.0, M("PlasticRed"))):
        T.part(part, (0, y, c), (0, 1, 0), angle=360)
        ob = T.box(size, (0, y, c + off), mat, bevel=0.0005, seg=1, part=part)
        hub = T.cyl(0.009 if part != "hand_s" else 0.005, 0.002, (0, y, c), mat, seg=12, axis='y', bevel=0, part=part)
        T.move([ob, hub], rot=(0, ang, 0), about=(0, y, c))
    T.cyl(0.139, 0.002, (0, -0.041, c), M("GlassClear"), seg=32, axis='y', bevel=0)


def _poster(letter, lid, what, extra):
    @asset(f"poster_promo_{letter}", "shop", f"Framed promo poster A2 in an aluminium snap frame: {what}", dims=(0.46, 0.017, 0.634), tol=0.08, wall=True, collider="none",
           budget=1500, notes=extra + "z = 0 is the lower edge of the frame: mount about 1.2 m above the floor")
    def fn():
        alu = M("Aluminium")
        T.frame((0.46, 0.634), 0.024, 0.016, (0, -0.008, 0.317), alu, bevel=0.004)
        T.box((0.42, 0.004, 0.60), (0, -0.002, 0.317), M("PlasticGrey"), bevel=0.001)
        quad(0.415, 0.587, (0, -0.0045, 0.317), lid)
        T.box((0.414, 0.0012, 0.588), (0, -0.0058, 0.317), M.clear("ShopPosterCover", (1, 1, 1), alpha=0.05), bevel=0)
        for sx in (-1, 1):
            for sz in (-1, 1):
                T.box((0.034, 0.001, 0.002), (sx * 0.212, -0.0162, 0.317 + sz * 0.299), M("SteelDark"), bevel=0, rot=(0, 45 * sx * sz, 0))      # mitre joints
    return fn


_poster("a", "shop_poster_a", "coffee and croissant offer", "")
_poster("b", "shop_poster_b", "beer six-pack offer", "variant of poster_promo_a; ")
_poster("c", "shop_poster_c", "lottery jackpot", "variant of poster_promo_a; ")


@asset("sign_open_24h", "shop", "Illuminated round 24 h sign with opening-hours plate", dims=(0.42, 0.066, 0.72), tol=0.08, wall=True, collider="none", budget=3000,
       notes="z = 0 is the lower edge of the hours plate: mount about 1.3 m above the floor, beside the entrance; the round face is self-lit")
def sign_open_24h():
    T.cyl(0.21, 0.06, (0, -0.03, 0.51), M("PlasticWhite"), seg=36, axis='y', bevel=0.006)
    T.torus(0.205, 0.008, (0, -0.058, 0.51), M("Aluminium"), seg=36, rseg=5, rot=(90, 0, 0))
    disc(0.198, (0, -0.0605, 0.51), "shop_24h", glow=True)
    disc(0.198, (0, -0.0300, 0.51), "shop_24h", rot=(0, 0, 180), glow=True)        # inner face of the light box (closes the printed surface)
    T.box((0.40, 0.006, 0.26), (0, -0.018, 0.13), M("PlasticGlossWhite"), bevel=0.002)
    quad(0.39, 0.2535, (0, -0.0212, 0.13), "shop_hours")
    for sx in (-1, 1):
        for sz in (-1, 1):
            T.cyl(0.006, 0.016, (sx * 0.18, -0.008, 0.13 + sz * 0.11), M("Chrome"), seg=10, axis='y', bevel=0.001)
            T.cyl(0.009, 0.005, (sx * 0.18, -0.0235, 0.13 + sz * 0.11), M("Chrome"), seg=12, axis='y', bevel=0.0015)


@asset("aboard_promo", "shop", "Pavement A-board, two aluminium snap frames with promo posters", dims=(0.64, 0.73, 1.09), tol=0.06, collider="box", budget=5000,
       notes="two-sided; stands at the shop door or on the forecourt")
def aboard_promo():
    alu = M("Aluminium")
    drop = 0.0488
    for s, lid in ((-1, "shop_aboard"), (1, "shop_poster_a")):
        mk = T.mark()
        T.frame((0.62, 0.86), 0.035, 0.028, (0, 0, 0.70), alu, bevel=0.006)
        T.box((0.56, 0.008, 0.80), (0, 0.004, 0.70), M("PlasticGrey"), bevel=0.001)
        quad(0.55, 0.778, (0, -0.0005, 0.70), lid)
        T.box((0.55, 0.0015, 0.78), (0, -0.002, 0.70), M.clear("ShopPosterCover", (1, 1, 1), alpha=0.05), bevel=0)
        for sx in (-1, 1):
            T.box((0.035, 0.026, 0.28), (sx * 0.2925, 0, 0.135), alu, bevel=0.004)
            T.box((0.045, 0.036, 0.02), (sx * 0.2925, 0, 0.01), M("Rubber"), bevel=0.004)
        obs = T.since(mk)
        T.move(obs, by=(0, -0.016, 0))
        if s > 0:
            T.move(obs, rot=(0, 0, 180))
        T.move(obs, rot=(17 * s, 0, 0), about=(0, 0, 1.13))
        T.move(obs, by=(0, 0, -drop))
    T.cyl(0.008, 0.52, (0, 0, 1.13 - drop - 0.004), M("SteelDark"), seg=10, axis='x', bevel=0.002)
    for sx in (-1, 1):
        T.box((0.004, 0.40, 0.016), (sx * 0.315, 0, 0.50), M("SteelDark"), bevel=0.001)


@asset("sanitiser_stand", "shop", "Hand-sanitiser dispenser on a floor stand with sign and drip tray", dims=(0.32, 0.32, 1.535), tol=0.06, collider="box", budget=4000)
def sanitiser_stand():
    dark = M("PaintAnthracite")
    T.box((0.32, 0.32, 0.012), (0, 0, 0.006), dark, bevel=0.004)
    T.box((0.05, 0.03, 1.38), (0, 0.05, 0.70), dark, bevel=0.004)
    T.box((0.12, 0.10, 0.24), (0, -0.015, 1.13), M("PlasticWhite"), bevel=0.015, seg=3)
    T.box((0.044, 0.002, 0.07), (0, -0.0652, 1.135), M("PlasticBlue"), bevel=0)
    T.box((0.052, 0.004, 0.11), (0, -0.0665, 1.15), M("ClearPlastic"), bevel=0.001)
    T.box((0.04, 0.02, 0.006), (0, -0.04, 1.008), M("ScreenOff"), bevel=0.001)
    T.cyl(0.006, 0.016, (0, -0.02, 1.003), M("PlasticGrey"), seg=8, bevel=0.001)
    T.box((0.02, 0.10, 0.008), (0, 0.0, 0.862), dark, bevel=0.002)
    T.box((0.14, 0.12, 0.010), (0, -0.03, 0.871), M("PlasticBlack"), bevel=0.003)
    T.frame((0.14, 0.12), 0.006, 0.014, (0, -0.03, 0.881), M("PlasticBlack"), bevel=0.002, rot=(90, 0, 0))
    T.box((0.22, 0.006, 0.29), (0, 0.032, 1.39), M("PlasticWhite"), bevel=0.002)
    quad(0.21, 0.28, (0, 0.0288, 1.39), "shop_sani")


@asset("bancomat_kiosk", "shop", "Bancomat cash machine kiosk (Bergkasse): screen, keypad, card and cash slots, lit top sign", dims=(0.56, 0.63, 1.80), tol=0.05,
       collider="box", budget=8000, maxmats=16, interact="examine / use: screen is the interaction target",
       notes="self-lit screen and top sign (material Atlas_Shop0Glow)", story="the screen clock shows 23:47")
def bancomat_kiosk():
    body, blue = M.paint("ShopAtmGrey", (0.62, 0.64, 0.66)), M.paint("ShopBankBlue", BANK)
    black, alu = M("PlasticBlack"), M("Aluminium")
    T.box((0.54, 0.52, 0.06), (0, 0.03, 0.03), black, bevel=0.003)
    T.box((0.56, 0.56, 0.92), (0, 0.03, 0.52), body, bevel=0.006)
    T.box((0.46, 0.004, 0.74), (0, -0.252, 0.50), body, bevel=0.002)
    T.cyl(0.012, 0.008, (0.18, -0.256, 0.62), M("Chrome"), seg=12, axis='y', bevel=0.002)
    quad(0.30, 0.10, (0, -0.2545, 0.72), "shop_atm_logo")
    T.extrude([(-0.31, 0.98), (0.0, 0.98), (0.0, 1.12), (-0.09, 1.12), (-0.31, 1.02)], 0.56, (0, 0, 0), body, bevel=0.004, rot=(0, 0, 90))
    c, rot = (0, -0.20, 1.0705), (24.4, 0, 0)
    T.box((0.16, 0.14, 0.004), offset(c, rot, (0.13, 0, 0.002)), alu, bevel=0.001, rot=rot)
    keycol = {(3, 0): "PlasticRed", (3, 1): "PlasticYellow", (3, 3): "PlasticGreen"}
    for i in range(4):
        for j in range(4):
            T.box((0.026, 0.022, 0.007), offset(c, rot, (0.13 + (i - 1.5) * 0.034, (1.5 - j) * 0.029, 0.0065)), M(keycol.get((i, j), "PlasticLight")), bevel=0.002, seg=1, rot=rot)
    for sx in (-1, 1):
        T.box((0.004, 0.15, 0.05), offset(c, rot, (0.13 + sx * 0.086, 0.0, 0.025)), black, bevel=0.001, rot=rot)                 # keypad privacy shield
    T.box((0.17, 0.004, 0.05), offset(c, rot, (0.13, 0.075, 0.025)), black, bevel=0.001, rot=rot)
    T.box((0.24, 0.08, 0.006), offset(c, rot, (-0.13, 0.0, 0.003)), black, bevel=0.002, rot=rot)                                 # cash dispenser
    T.box((0.21, 0.035, 0.005), offset(c, rot, (-0.13, 0.0, 0.007)), alu, bevel=0.001, rot=rot)
    T.box((0.56, 0.40, 0.52), (0, 0.11, 1.38), body, bevel=0.006)
    T.box((0.50, 0.008, 0.44), (0, -0.093, 1.38), black, bevel=0.002)
    T.box((0.33, 0.012, 0.26), (-0.07, -0.098, 1.42), M("PlasticDark"), bevel=0.004)
    quad(0.30, 0.225, (-0.07, -0.1045, 1.42), "shop_atm_screen", glow=True)
    for k in range(4):
        T.box((0.022, 0.008, 0.014), (0.112, -0.099, 1.345 + k * 0.05), alu, bevel=0.002)
    T.box((0.09, 0.02, 0.05), (0.195, -0.103, 1.50), M("PlasticDark"), bevel=0.004)                                              # card reader
    T.box((0.06, 0.004, 0.005), (0.195, -0.1135, 1.495), M("ScreenOff"), bevel=0)
    T.box((0.06, 0.003, 0.004), (0.195, -0.1135, 1.512), M("LedGreen"), bevel=0)
    T.box((0.09, 0.012, 0.03), (0.195, -0.099, 1.40), M("PlasticDark"), bevel=0.003)                                             # receipt printer
    T.box((0.07, 0.003, 0.004), (0.195, -0.1055, 1.40), M("ScreenOff"), bevel=0)
    T.box((0.058, 0.0008, 0.024), (0.195, -0.109, 1.39), M("Paper"), bevel=0, rot=(-18, 0, 0))
    quad(0.12, 0.035, (0.195, -0.0975, 1.31), "shop_atm_cards")
    T.cyl(0.008, 0.004, (-0.07, -0.098, 1.58), M("ScreenOff"), seg=10, axis='y', bevel=0.001)                                    # camera
    for sx in (-1, 1):
        T.box((0.014, 0.24, 0.56), (sx * 0.273, -0.20, 1.40), blue, bevel=0.004)                                                 # privacy wings
    T.box((0.56, 0.44, 0.16), (0, 0.09, 1.72), blue, bevel=0.006)
    quad(0.52, 0.1486, (0, -0.1305, 1.72), "shop_atm_top", glow=True)
    T.grille(0.30, 0.10, 7, (0.2805, 0.12, 0.30), black, depth=0.004, rot=(0, 0, 90))


@asset("aircon_wall_unit", "shop", "Air-conditioning wall unit (split indoor unit) with outlet flap and pipe trunking", dims=(0.86, 0.204, 0.55), tol=0.08, wall=True,
       collider="box", budget=4000, interact="outlet flap tilts (part flap, about X, 40 deg)",
       notes="z = 0 is the underside of the unit: mount about 2.3 m above the floor; the trunking runs 0.26 m up to the ceiling")
def aircon_wall_unit():
    white = M("PlasticWhite")
    T.extrude([(0, 0), (-0.13, 0.0), (-0.185, 0.04), (-0.20, 0.10), (-0.195, 0.25), (-0.165, 0.29), (0, 0.29)], 0.86, (0, 0, 0), white, bevel=0.004, rot=(0, 0, 90))
    T.box((0.80, 0.004, 0.13), (0, -0.1985, 0.175), M("PlasticGlossWhite"), bevel=0.002, rot=(1.9, 0, 0))
    T.box((0.76, 0.058, 0.012), (0, -0.160, 0.0185), M("PlasticBlack"), bevel=0.002, rot=(-36, 0, 0))
    T.part("flap", (0, -0.185, 0.04), (1, 0, 0), angle=40)
    T.box((0.75, 0.05, 0.005), (0, -0.166, 0.0125), white, bevel=0.001, rot=(-36, 0, 0), part="flap")
    T.box((0.76, 0.11, 0.002), (0, -0.085, 0.2905), M("PlasticBlack"), bevel=0)
    T.grille(0.76, 0.11, 9, (0, -0.085, 0.2925), M("PlasticLight"), depth=0.004, rot=(90, 0, 0), tilt=0)
    T.box((0.07, 0.003, 0.022), (0.33, -0.2005, 0.125), M("ScreenOff"), bevel=0.001)
    T.box((0.005, 0.002, 0.005), (0.31, -0.2025, 0.125), M("LedGreen"), bevel=0)
    T.box((0.005, 0.002, 0.005), (0.33, -0.2025, 0.125), M("LedAmber"), bevel=0)
    quad(0.07, 0.0175, (-0.33, -0.2012, 0.125), "shop_ac_badge")
    T.box((0.07, 0.05, 0.262), (0.36, -0.025, 0.419), white, bevel=0.004)
    for sx in (-1, 1):
        T.box((0.002, 0.17, 0.25), (sx * 0.4305, -0.09, 0.15), M("PlasticLight"), bevel=0)


@asset("security_mirror_convex", "shop", "Convex security mirror on a ceiling arm", dims=(0.47, 0.172, 0.49), tol=0.1, hang=True, collider="none", budget=4000,
       notes="faces -Y and 20 deg downwards; hang it in a ceiling corner that the till cannot see")
def security_mirror_convex():
    dark = M("SteelDark")
    T.cyl(0.04, 0.008, (0, 0, -0.004), dark, seg=16, bevel=0.002)
    T.cyl(0.008, 0.235, (0, 0, -0.1255), dark, seg=10, bevel=0.001)
    T.lathe([(0, -0.018), (0.012, -0.013), (0.018, 0), (0.012, 0.013), (0, 0.018)], (0, 0, -0.245), dark, seg=12)
    at, rot = (0, -0.014, -0.252), (110, 0, 0)
    T.lathe([(0, 0), (0.20, 0), (0.228, 0.010), (0.228, 0.022), (0, 0.022)], at, M("PlasticBlack"), seg=32, rot=rot)
    Rs, hh, R = 0.4475, 0.055, 0.215
    a0 = math.asin(R / Rs)
    prof = [(0, 0.020)] + [(Rs * math.sin(a), 0.022 + hh - Rs * (1 - math.cos(a))) for a in np.linspace(a0, 0.0, 9)[:-1]] + [(0, 0.022 + hh)]
    T.lathe(prof, at, M("Chrome"), seg=32, rot=rot)
    T.torus(0.221, 0.008, offset(at, rot, (0, 0, 0.022)), M("Rubber"), seg=32, rseg=5, rot=rot)


@asset("height_strip_door", "shop", "Height strip at the door (150 - 200 cm scale on an aluminium plate)", dims=(0.10, 0.004, 0.66), tol=0.08, wall=True, collider="none",
       budget=600, lod=False, notes="z = 0 is 1.42 m above the floor (the scale then reads true); fix to the door frame on the inside",
       story="lets the till camera estimate how tall someone leaving the shop is")
def height_strip_door():
    T.box((0.10, 0.003, 0.66), (0, -0.0015, 0.33), M("Aluminium"), bevel=0.001)
    quad(0.06, 0.60, (0, -0.0032, 0.33), "shop_height")
    for z in (0.012, 0.648):
        T.cyl(0.004, 0.002, (0, -0.0035, z), M("Chrome"), seg=8, axis='y', bevel=0.0005)


L("shop_pfs_hdr", 600, 320, [("fill", RED), ("stripes", -0.02, 0.0, 1.04, 0.22, 10, (0.66, 0.05, 0.05), 0.05), ("rect", 0, 0.20, 1, 0.025, YEL),
                             ("text", "CHNUSPERLI", 0.44, 0.66, 0.26, YEL, "impact", "c", 0.80), ("text", "Paprika  ·  Nature  ·  Flips", 0.44, 0.38, 0.09, WHITE, "bold", "c", 0.78),
                             ("circle", 0.89, 0.80, 0.15, YEL), ("text", "NEU", 0.89, 0.81, 0.09, RED, "impact", "c", 0.2),
                             ("text", "knusprig wie vom Berg", 0.5, 0.08, 0.08, WHITE, "script", "c", 0.9)])
L("shop_pfs_lip", 900, 100, [("fill", YEL), ("rect", 0, 0, 1, 0.12, RED), ("text", "CHNUSPERLI", 0.24, 0.56, 0.52, RED, "impact", "c", 0.40),
                             ("text", "2 für 5.–", 0.76, 0.56, 0.52, INK, "black", "c", 0.36)])
L("shop_pfs_side", 380, 260, [("fill", RED), ("poly", [(0, 0.0), (1, 0.0), (1, 0.30), (0.5, 0.42), (0, 0.32)], YEL), ("icon", "mountain", 0.5, 0.66, 0.22, YEL, WHITE),
                              ("text", "CHNUSPERLI", 0.5, 0.16, 0.14, RED, "impact", "c", 0.86)])
L("shop_pfs_base", 600, 250, [("fill", YEL), ("rect", 0.03, 0.06, 0.94, 0.88, RED, 0.04), ("text", "AKTION", 0.30, 0.62, 0.26, YEL, "impact", "c", 0.46),
                              ("text", "2 für", 0.30, 0.28, 0.16, WHITE, "black", "c", 0.40), ("circle", 0.74, 0.50, 0.34, YEL),
                              ("text", "5.–", 0.74, 0.47, 0.30, RED, "impact", "c", 0.30), ("text", "statt 7.90", 0.74, 0.22, 0.07, INK, "bold", "c", 0.3)])


@asset("promo_floor_stand", "shop", "Cardboard promo floor display (Chnusperli crisps), three stepped trays and header board", dims=(0.60, 0.40, 1.46), tol=0.06,
       collider="box", budget=26000, maxmats=14, notes="free-standing, e.g. beside the till or at a gondola end; front faces -Y",
       story="a printed carton display, the header slightly bent back from being bumped by the mop bucket")
def promo_floor_stand():
    red, card = M.paint("ShopCartonRed", (0.74, 0.08, 0.07)), M("Cardboard")
    side = [(-0.20, 0.0), (0.20, 0.0), (0.20, 1.16), (0.07, 1.16), (-0.20, 0.30)]
    for sx in (-1, 1):
        T.extrude(side, 0.008, (sx * 0.296, 0, 0), red, bevel=0.0015, rot=(0, 0, 90))
        quad(0.38, 0.26, (sx * 0.3006, 0, 0.14), "shop_pfs_side", rot=(0, 0, 90 * sx))
        T.box((0.006, 0.40, 0.012), (sx * 0.288, 0, 0.006), card, bevel=0.001)                                         # raw carton foot fold
    T.box((0.584, 0.008, 1.16), (0, 0.196, 0.58), red, bevel=0.0015)                                                   # back
    T.box((0.584, 0.008, 0.24), (0, -0.196, 0.12), red, bevel=0.0015)                                                  # base front
    quad(0.57, 0.225, (0, -0.2005, 0.12), "shop_pfs_base")
    trays = ((0.24, -0.19), (0.54, -0.095), (0.84, 0.0))
    for k, (z, yf) in enumerate(trays):
        d = 0.192 - yf
        T.box((0.584, d, 0.008), (0, yf + d / 2, z - 0.004), card, bevel=0.001)                                        # tray floor
        T.box((0.584, 0.006, 0.075), (0, yf - 0.003, z + 0.0275), red, bevel=0.001)                                   # front lip
        T.box((0.584, 0.02, 0.006), (0, yf + 0.004, z + 0.065), red, bevel=0.001)                                     # folded lip edge
        quad(0.574, 0.064, (0, yf - 0.0065, z + 0.0275), "shop_pfs_lip")
        if k:
            T.box((0.584, 0.006, 0.30), (0, yf + 0.003, z - 0.15), red, bevel=0.001)                                  # riser under the tray
        ids = (["chips_paprika", "chips_nature", "chips_paprika"], ["peanut_flips", "chips_paprika", "chips_nature"], ["chips_nature", "peanut_flips", "peanut_flips"])[k]
        n = min(3, int((d - 0.02) / 0.082))
        for c, x in enumerate((-0.194, 0.0, 0.194)):
            for j in range(n):
                if (k, c, j) in ((0, 1, 0), (1, 2, 0), (2, 0, 0)):
                    continue                                                                                            # sold from the front
                PL.put(ids[c], (x + 0.004 * ((j + c) % 2), yf + 0.05 + j * 0.082, z), (-5, 0, 2 * ((c + j + k) % 3 - 1)), seg=8)
    mk = T.mark()
    T.box((0.60, 0.006, 0.30), (0, 0.19, 1.31), red, bevel=0.0015)                                                    # header board
    quad(0.59, 0.29, (0, 0.1865, 1.31), "shop_pfs_hdr")
    for sx in (-0.2, 0.2):
        T.box((0.05, 0.016, 0.06), (sx, 0.19, 1.17), card, bevel=0.001)                                               # slot clips
    T.move(T.since(mk), rot=(-4, 0, 0), about=(0, 0.19, 1.16))


# ---- end of module (marker for edits) ----
