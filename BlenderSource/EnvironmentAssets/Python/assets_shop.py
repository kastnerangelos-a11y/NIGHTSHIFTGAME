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
    T.box((W - 0.06, 0.275, 0.15), (0, 0.0, 0.075), M("PaintGrey"), bevel=0.003)                                    # plinth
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
    for sy, n in ((-0.145, 8), (0.145, 5)):
        for k in range(n):
            lay_box("frozen_pizza", (-0.585 + rng.uniform(-0.008, 0.008), sy + rng.uniform(-0.006, 0.006), 0.328 + k * 0.0356), rng.uniform(-4, 4))
    lids = ("shop_ice_van", "shop_ice_choc", "shop_ice_erd")
    cols = [(-0.345, 90)] + [(x, 0) for x in (-0.13, 0.08)] + [(x, 0) for x in (0.385, 0.595)]
    for ci, (x, yaw) in enumerate(cols):
        ys = (-0.20, 0.0, 0.20) if yaw else (-0.21, -0.07, 0.07, 0.21)
        for y in ys:
            for k in range(int(rng.integers(3, 8))):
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


# ---- end of module (marker for edits) ----
