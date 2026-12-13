"""
Label painter: original packaging artwork, signs, device screens and stickers, rendered by Blender itself.

A label is a small layout (background, shapes, illustrations, real typography, barcode, nutrition table) defined
in code. All labels of an atlas are packed into 2048 x 2048 pages and rendered with an orthographic camera
(emission only, Standard view transform, so the PNG holds exactly the colours given). The alpha channel carries
smoothness, so glossy foil and matt cardboard can share one material.

Builder modules define labels when they are imported:

    label("chips_paprika", 512, 700, [("grad", RED, DARKRED), ("text", "ZWEIFACH", .5, .8, .09, WHITE), ...])

and use them while modelling:   mat, rect = use("chips_paprika")

All brands are invented for this game. Fonts are the system fonts of the build machine (only rendered pixels
end up in the project).
"""
import bpy, bmesh, os, json, math, hashlib, sys
import numpy as np
import env_common as E
from mathutils import Vector, Euler
import material_library as ML

PAGE = 2048
PAD = 6
ATLAS_DIR = os.path.join(E.UNITY_ENV, "Textures")
CACHE = os.path.join(E.EXPORTS, "_atlas")
LABELS = {}      # id -> dict(w, h, el, smooth, atlas)
_layout = {}     # atlas -> {id: (page, x, y, w, h)}

FONTS = {"bold": "arialbd.ttf", "black": "ariblk.ttf", "regular": "arial.ttf", "impact": "impact.ttf", "serif": "georgiab.ttf",
         "cond": "bahnschrift.ttf", "script": "BRUSHSCI.TTF", "mono": "consola.ttf", "hand": "segoesc.ttf", "round": "trebucbd.ttf",
         "ui": "segoeui.ttf", "uib": "segoeuib.ttf", "verdana": "verdanab.ttf", "times": "times.ttf"}

WHITE = (1, 1, 1); BLACK = (0.02, 0.02, 0.02); CREAM = (0.96, 0.93, 0.84)


def label(lid, w, h, el, smooth=0.45, atlas="Products"):
    LABELS[lid] = dict(w=int(w), h=int(h), el=el, smooth=smooth, atlas=atlas)
    return lid


def swatch(color, smooth=0.45, atlas="Products"):
    """A plain colour in the atlas (caps, can tops, bag seams): lets a whole product use one material."""
    lid = "sw_%02x%02x%02x_%02d_%s" % (int(color[0] * 255), int(color[1] * 255), int(color[2] * 255), int(smooth * 99), atlas)
    if lid not in LABELS:
        LABELS[lid] = dict(w=12, h=12, el=[("fill", color)], smooth=smooth, atlas=atlas)
    return lid


# ------------------------------------------------------------------------------------------------ packing

def _pack(atlas):
    ids = sorted((i for i, l in LABELS.items() if l["atlas"] == atlas), key=lambda i: (-LABELS[i]["h"], -LABELS[i]["w"], i))
    out = {}
    # colour swatches first: they sit at the same place on every page (page -1), so any label's material has them
    x, y = PAD, PAD
    sws = [i for i in ids if i.startswith("sw_")]
    for i in sws:
        if x + 12 + PAD > PAGE:
            x, y = PAD, y + 12 + PAD
        out[i] = (-1, x, y, 12, 12)
        x += 12 + PAD
    top = y + 12 + PAD if sws else PAD
    ids = [i for i in ids if not i.startswith("sw_")]
    page, x, y, rowh = 0, PAD, top, 0
    for i in ids:
        w, h = LABELS[i]["w"], LABELS[i]["h"]
        if x + w + PAD > PAGE:
            x, y, rowh = PAD, y + rowh + PAD, 0
        if y + h + PAD > PAGE:
            page, x, y, rowh = page + 1, PAD, top, 0
        out[i] = (page, x, y, w, h)
        x += w + PAD
        rowh = max(rowh, h)
    return out


def _hash(atlas):
    src = json.dumps({i: l for i, l in sorted(LABELS.items()) if l["atlas"] == atlas}, sort_keys=True, default=str)
    return hashlib.md5((src + "v4").encode()).hexdigest()


def page_path(atlas, page):
    return os.path.join(ATLAS_DIR, f"Atlas_{atlas}{page}.png")


def ensure(force=False):
    """Packs every atlas and repaints the ones whose label definitions changed."""
    os.makedirs(CACHE, exist_ok=True)
    os.makedirs(ATLAS_DIR, exist_ok=True)
    for atlas in sorted(set(l["atlas"] for l in LABELS.values())):
        _layout[atlas] = _pack(atlas)
        hp = os.path.join(CACHE, atlas + ".hash")
        h = _hash(atlas)
        pages = max(p[0] for p in _layout[atlas].values()) + 1
        fresh = os.path.exists(hp) and open(hp).read() == h and all(os.path.exists(page_path(atlas, p)) for p in range(pages))
        if force or not fresh:
            for p in range(pages):
                _paint(atlas, p)
            with open(hp, "w") as f:
                f.write(h)
            print(f"[labels] painted atlas {atlas}: {len(_layout[atlas])} labels on {pages} page(s)")


def rect(lid, inset=0.6):
    l = LABELS[lid]
    if l["atlas"] not in _layout:
        _layout[l["atlas"]] = _pack(l["atlas"])
    page, x, y, w, h = _layout[l["atlas"]][lid]
    return ((x + inset) / PAGE, (y + inset) / PAGE, (x + w - inset) / PAGE, (y + h - inset) / PAGE)


def sub(r, x0, y0, x1, y1):
    """Part of a rectangle (fractions)."""
    return (r[0] + (r[2] - r[0]) * x0, r[1] + (r[3] - r[1]) * y0, r[0] + (r[2] - r[0]) * x1, r[1] + (r[3] - r[1]) * y1)


def point(lid):
    r = rect(lid)
    return ((r[0] + r[2]) / 2, (r[1] + r[3]) / 2)


def use(lid):
    """(material, uv rectangle) of a label."""
    l = LABELS[lid]
    if l["atlas"] not in _layout:
        _layout[l["atlas"]] = _pack(l["atlas"])
    page = max(0, _layout[l["atlas"]][lid][0])
    glow = l["atlas"] == "Screens"
    m = ML.M.atlas(f"Atlas_{l['atlas']}{page}", page_path(l["atlas"], page), emission=glow)
    return m, rect(lid)


def flat(color, smooth=0.45, atlas="Products"):
    """(material, uv point) of a plain colour in the atlas."""
    lid = swatch(color, smooth, atlas)
    m, _ = use(lid)
    return m, point(lid)


# ------------------------------------------------------------------------------------------------ painting

def _lin(c):
    c = np.asarray(c[:3], np.float32)
    return tuple(np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4))


class _Painter:
    def __init__(self):
        self.sc = bpy.data.scenes.new("atlas")
        self.mats = {}
        self.fonts = {}
        self.z = 0.0
        self.col = self.sc.collection

    def mat(self, color):
        key = tuple(round(float(c), 4) for c in color[:3])
        if key not in self.mats:
            m = bpy.data.materials.new("lp")
            m.use_nodes = True
            nt = m.node_tree
            nt.nodes.clear()
            out = nt.nodes.new('ShaderNodeOutputMaterial')
            em = nt.nodes.new('ShaderNodeEmission')
            em.inputs[0].default_value = (*_lin(key), 1)
            nt.links.new(em.outputs[0], out.inputs[0])
            self.mats[key] = m
        return self.mats[key]

    def font(self, name):
        if name not in self.fonts:
            p = os.path.join(os.environ.get("WINDIR", "C:\\Windows"), "Fonts", FONTS.get(name, FONTS["bold"]))
            self.fonts[name] = bpy.data.fonts.load(p, check_existing=True) if os.path.exists(p) else None
        return self.fonts[name]

    def up(self):
        self.z += 0.0004
        return self.z

    def poly(self, pts, color):
        me = bpy.data.meshes.new("p")
        bm = bmesh.new()
        z = self.up()
        try:
            bm.faces.new([bm.verts.new((x, y, z)) for x, y in pts])
        except Exception:
            bm.free(); return
        bmesh.ops.triangulate(bm, faces=bm.faces[:])
        bm.to_mesh(me); bm.free()
        ob = bpy.data.objects.new("p", me)
        me.materials.append(self.mat(color))
        self.col.objects.link(ob)

    def text(self, s, x, y, size, color, font, align, maxw, rot):
        cu = bpy.data.curves.new("t", 'FONT')
        cu.body = s
        f = self.font(font)
        if f:
            cu.font = f
        cu.size = size / 0.72
        cu.align_x = {"c": 'CENTER', "l": 'LEFT', "r": 'RIGHT'}[align]
        cu.align_y = 'BOTTOM_BASELINE'
        ob = bpy.data.objects.new("t", cu)
        cu.materials.append(self.mat(color))
        self.col.objects.link(ob)
        sc = 1.0
        if maxw:
            me = ob.to_mesh()
            xs = [v.co.x for v in me.vertices]
            wdt = (max(xs) - min(xs)) if xs else 0.0
            ob.to_mesh_clear()
            if wdt > maxw and wdt > 1e-9:
                sc = maxw / wdt
        a = math.radians(rot)
        # centre the cap height on y
        off = Vector((0, -size * sc * 0.5, 0))
        off.rotate(Euler((0, 0, a)))
        ob.location = (x + off.x, y + off.y, self.up())
        ob.rotation_euler = (0, 0, a)
        ob.scale = (sc, sc, 1)


def _ellipse(cx, cy, rx, ry, n=40, a0=0, a1=360):
    return [(cx + rx * math.cos(math.radians(a0 + (a1 - a0) * i / n)), cy + ry * math.sin(math.radians(a0 + (a1 - a0) * i / n))) for i in range(n + (0 if a1 - a0 >= 360 else 1))]


def _rrect(x, y, w, h, r, n=6):
    r = min(r, w / 2, h / 2)
    if r <= 1e-6:
        return [(x, y), (x + w, y), (x + w, y + h), (x, y + h)]
    pts = []
    for cx, cy, a0 in ((x + w - r, y + h - r, 0), (x + r, y + h - r, 90), (x + r, y + r, 180), (x + w - r, y + r, 270)):
        for k in range(n + 1):
            a = math.radians(a0 + 90 * k / n)
            pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    return pts


def _icon(P, T, kind, cx, cy, s, color, color2=None):
    """Small illustrations built from polygons. T maps label coords to atlas coords, s = size (label height units)."""
    c2 = color2 or color
    def pl(pts, col=color): P.poly([T(cx + x * s, cy + y * s, True) for x, y in pts], col)
    if kind == "mountain":
        pl([(-1, -0.5), (-0.35, 0.45), (-0.1, 0.12), (0.3, 0.7), (1, -0.5)])
        pl([(0.3, 0.7), (0.12, 0.42), (0.25, 0.34), (0.33, 0.46), (0.45, 0.36), (0.5, 0.42)], c2)
    elif kind == "sun":
        pl(_ellipse(0, 0, 0.55, 0.55))
        for k in range(8):
            a = math.radians(k * 45)
            ca, sa = math.cos(a), math.sin(a)
            pl([(ca * 0.68 - sa * 0.07, sa * 0.68 + ca * 0.07), (ca * 1.0, sa * 1.0), (ca * 0.68 + sa * 0.07, sa * 0.68 - ca * 0.07)])
    elif kind == "leaf":
        pl([(-0.9, -0.2)] + [(-0.9 + 1.8 * t, 0.55 * math.sin(math.pi * t) ** 0.8 - 0.2) for t in np.linspace(0.05, 1, 12)] +
           [(0.9 - 1.8 * t, -0.45 * math.sin(math.pi * t) ** 0.8 - 0.2) for t in np.linspace(0.05, 0.95, 12)])
    elif kind == "drop":
        pl([(0, 1.0)] + _ellipse(0, -0.25, 0.62, 0.62, 24, -20, 200))
    elif kind == "bean":
        pl(_ellipse(0, 0, 0.55, 0.85, 28))
        pl([(-0.05, -0.75), (0.1, -0.3), (-0.08, 0.2), (0.06, 0.75), (0.0, 0.75), (-0.16, 0.2), (0.02, -0.3), (-0.12, -0.75)], c2)
    elif kind == "star":
        pl([(math.cos(math.radians(90 + k * 36)) * (1.0 if k % 2 == 0 else 0.42), math.sin(math.radians(90 + k * 36)) * (1.0 if k % 2 == 0 else 0.42)) for k in range(10)])
    elif kind == "flame":
        pl([(0, 1.0), (0.35, 0.45), (0.3, 0.2), (0.6, -0.1), (0.5, -0.6), (0.2, -0.95), (-0.25, -0.95), (-0.55, -0.55), (-0.5, -0.05), (-0.2, 0.3), (-0.15, 0.6)])
        pl([(0.02, 0.2), (0.25, -0.2), (0.2, -0.65), (0, -0.85), (-0.22, -0.6), (-0.2, -0.2)], c2)
    elif kind == "bolt":
        pl([(0.25, 1.0), (-0.55, -0.05), (-0.05, -0.05), (-0.3, -1.0), (0.55, 0.18), (0.05, 0.18)])
    elif kind == "snow":
        for k in range(3):
            a = math.radians(k * 60)
            ca, sa = math.cos(a), math.sin(a)
            pl([(-ca - sa * 0.07, -sa + ca * 0.07), (ca - sa * 0.07, sa + ca * 0.07), (ca + sa * 0.07, sa - ca * 0.07), (-ca + sa * 0.07, -sa - ca * 0.07)])
    elif kind == "wheat":
        pl([(-0.04, -1), (0.04, -1), (0.04, 0.2), (-0.04, 0.2)])
        for k in range(5):
            y = -0.1 + k * 0.22
            for sx in (-1, 1):
                pl([(0, y), (sx * 0.3, y + 0.12), (sx * 0.34, y + 0.34), (0, y + 0.22)])
    elif kind == "cherry":
        pl(_ellipse(-0.4, -0.4, 0.42, 0.42, 24)); pl(_ellipse(0.42, -0.5, 0.42, 0.42, 24))
        pl([(-0.42, -0.02), (0.1, 0.95), (0.16, 0.92), (-0.36, 0.0)], c2); pl([(0.4, -0.1), (0.1, 0.95), (0.17, 0.9), (0.46, -0.1)], c2)
    elif kind == "citrus":
        pl(_ellipse(0, 0, 1.0, 1.0, 32)); pl(_ellipse(0, 0, 0.86, 0.86, 32), c2)
        for k in range(8):
            a = math.radians(k * 45)
            ca, sa = math.cos(a), math.sin(a)
            pl([(-sa * 0.03, ca * 0.03), (ca * 0.86 - sa * 0.03, sa * 0.86 + ca * 0.03), (ca * 0.86 + sa * 0.03, sa * 0.86 - ca * 0.03), (sa * 0.03, -ca * 0.03)])
    elif kind == "cup":
        pl([(-0.6, 0.6), (0.6, 0.6), (0.42, -0.8), (-0.42, -0.8)])
        pl([(-0.68, 0.6), (0.68, 0.6), (0.68, 0.78), (-0.68, 0.78)], c2)
    elif kind == "plus":
        pl([(-0.22, -0.7), (0.22, -0.7), (0.22, -0.22), (0.7, -0.22), (0.7, 0.22), (0.22, 0.22), (0.22, 0.7), (-0.22, 0.7), (-0.22, 0.22), (-0.7, 0.22), (-0.7, -0.22), (-0.22, -0.22)])
    elif kind == "chip":
        pl(_ellipse(0, 0, 1.0, 0.72, 28))
        for k in range(4):
            x = -0.6 + k * 0.4
            pl([(x, -0.5), (x + 0.07, -0.5), (x + 0.2, 0.5), (x + 0.13, 0.5)], c2)
    elif kind == "heart":
        pl([(0, -0.9), (0.9, 0.1), (0.85, 0.55), (0.5, 0.82), (0.15, 0.7), (0, 0.45), (-0.15, 0.7), (-0.5, 0.82), (-0.85, 0.55), (-0.9, 0.1)])
    elif kind == "cow":
        pl(_ellipse(0, 0, 0.75, 0.6, 24)); pl(_ellipse(0, -0.35, 0.42, 0.3, 20), c2)
        pl([(-0.7, 0.35), (-1.0, 0.7), (-0.55, 0.55)]); pl([(0.7, 0.35), (1.0, 0.7), (0.55, 0.55)])
    elif kind == "arrow":
        pl([(-1, -0.2), (0.3, -0.2), (0.3, -0.6), (1, 0), (0.3, 0.6), (0.3, 0.2), (-1, 0.2)])
    elif kind == "ring":
        pl(_ellipse(0, 0, 1, 1, 36)); pl(_ellipse(0, 0, 0.78, 0.78, 36), c2)
    elif kind == "noodle":
        for k in range(5):
            y = -0.6 + k * 0.3
            pl([(-1 + 2 * t, y + 0.12 * math.sin(t * 9 + k)) for t in np.linspace(0, 1, 16)] + [(1 - 2 * t, y + 0.1 + 0.12 * math.sin((1 - t) * 9 + k)) for t in np.linspace(0, 1, 16)])


def _paint(atlas, page):
    P = _Painter()
    sc = P.sc
    rng = np.random.default_rng(sum(ord(c) for c in atlas) + page)
    win = bpy.context.window
    prev = win.scene if win else None
    if win:
        win.scene = sc
    items = [(i, v) for i, v in _layout[atlas].items() if v[0] in (page, -1)]
    alpha = np.full((PAGE, PAGE), 0.4, np.float32)
    for lid, (pg, px, py, pw, ph) in items:
        L = LABELS[lid]
        x0, y0, sw, sh = px / PAGE, py / PAGE, pw / PAGE, ph / PAGE
        alpha[py:py + ph, px:px + pw] = L["smooth"]
        # bleed: the background is painted slightly beyond the rectangle, so mip-maps do not show seams
        bl = 3 / PAGE

        def T(x, y, as_tuple=True):
            return (x0 + x * sw, y0 + y * sh)
        X0, Y0, SW, SH = x0, y0, sw, sh
        for e in L["el"]:
            k = e[0]
            if k == "view":          # ("view", x0, y0, x1, y1): following elements are laid out in this part of the label
                x0, y0, sw, sh = X0 + e[1] * SW, Y0 + e[2] * SH, (e[3] - e[1]) * SW, (e[4] - e[2]) * SH
            elif k == "fill":
                P.poly([(x0 - bl, y0 - bl), (x0 + sw + bl, y0 - bl), (x0 + sw + bl, y0 + sh + bl), (x0 - bl, y0 + sh + bl)], e[1])
            elif k == "grad":          # ("grad", bottom, top[, horizontal])
                n = 24
                hor = len(e) > 3 and e[3]
                for s in range(n):
                    t = (s + 0.5) / n
                    c = tuple(e[1][j] * (1 - t) + e[2][j] * t for j in range(3))
                    a, b = s / n, (s + 1) / n + 0.002
                    if hor:
                        P.poly([T(a, -0.01), T(b, -0.01), T(b, 1.01), T(a, 1.01)], c)
                    else:
                        P.poly([T(-0.01, a), T(1.01, a), T(1.01, b), T(-0.01, b)], c)
            elif k == "rect":          # ("rect", x, y, w, h, color[, radius])
                r = e[6] if len(e) > 6 else 0
                P.poly(_rrect(x0 + e[1] * sw, y0 + e[2] * sh, e[3] * sw, e[4] * sh, r * sh), e[5])
            elif k == "ellipse":       # ("ellipse", cx, cy, rx, ry, color)  rx in label widths, ry in label heights
                P.poly(_ellipse(x0 + e[1] * sw, y0 + e[2] * sh, e[3] * sw, e[4] * sh), e[5])
            elif k == "circle":        # ("circle", cx, cy, r (label heights), color)
                P.poly(_ellipse(x0 + e[1] * sw, y0 + e[2] * sh, e[3] * sh, e[3] * sh), e[4])
            elif k == "poly":
                P.poly([T(x, y) for x, y in e[1]], e[2])
            elif k == "line":          # ("line", x0, y0, x1, y1, width (label heights), color)
                a = Vector(T(e[1], e[2])); b = Vector(T(e[3], e[4]))
                d = (b - a)
                n = Vector((-d.y, d.x)).normalized() * e[5] * sh / 2
                P.poly([tuple(a - n), tuple(b - n), tuple(b + n), tuple(a + n)], e[6])
            elif k == "text":          # ("text", s, x, y, size, color[, font, align, maxw, rot])
                font = e[6] if len(e) > 6 else "bold"
                align = e[7] if len(e) > 7 else "c"
                maxw = (e[8] if len(e) > 8 and e[8] else 0.92) * sw
                rot = e[9] if len(e) > 9 else 0
                if rot in (90, -90, 270):
                    maxw = (e[8] if len(e) > 8 and e[8] else 0.92) * sh
                P.text(e[1], x0 + e[2] * sw, y0 + e[3] * sh, e[4] * sh, e[5], font, align, maxw, rot)
            elif k == "icon":          # ("icon", kind, cx, cy, size, color[, color2])
                def TI(x, y, _=True, e=e):
                    # icon coordinates: square in pixels
                    return (x0 + e[2] * sw + (x - e[2]) * sh, y0 + y * sh)
                _icon(P, TI, e[1], e[2], e[3], e[4], e[5], e[6] if len(e) > 6 else None)
            elif k == "barcode":       # ("barcode", x, y, w, h)
                bx, by, bw, bh = e[1], e[2], e[3], e[4]
                P.poly([T(bx, by), T(bx + bw, by), T(bx + bw, by + bh), T(bx, by + bh)], WHITE)
                x = bx + bw * 0.06
                while x < bx + bw * 0.94:
                    wdt = bw * rng.choice([0.012, 0.012, 0.022, 0.034])
                    P.poly([T(x, by + bh * 0.26), T(min(x + wdt, bx + bw * 0.94), by + bh * 0.26), T(min(x + wdt, bx + bw * 0.94), by + bh * 0.94), T(x, by + bh * 0.94)], BLACK)
                    x += wdt + bw * rng.choice([0.012, 0.02, 0.03])
                P.text("7 6%05d %05d" % (rng.integers(0, 99999), rng.integers(0, 99999)), x0 + (bx + bw / 2) * sw, y0 + (by + bh * 0.13) * sh, bh * 0.14 * sh, BLACK, "mono", "c", bw * 0.9 * sw, 0)
            elif k == "nutri":         # ("nutri", x, y, w, h, ink[, paper])
                bx, by, bw, bh, ink = e[1], e[2], e[3], e[4], e[5]
                if len(e) > 6:
                    P.poly([T(bx, by), T(bx + bw, by), T(bx + bw, by + bh), T(bx, by + bh)], e[6])
                rows = ["Nährwerte / Valeurs  100 g", "Energie  %d kJ / %d kcal" % (rng.integers(600, 2300), rng.integers(150, 560)),
                        "Fett / Lipides  %.1f g" % rng.uniform(0.2, 34), "Kohlenhydrate  %.1f g" % rng.uniform(4, 70),
                        "davon Zucker  %.1f g" % rng.uniform(0.5, 50), "Eiweiss / Protéines  %.1f g" % rng.uniform(0.5, 22),
                        "Salz / Sel  %.2f g" % rng.uniform(0.01, 2.4)]
                n = len(rows)
                for r_i, row in enumerate(rows):
                    yy = by + bh * (1 - (r_i + 0.5) / n)
                    P.text(row, x0 + (bx + bw * 0.04) * sw, y0 + yy * sh, bh / n * 0.5 * sh, ink, "regular" if r_i else "bold", "l", bw * 0.92 * sw, 0)
                    if r_i:
                        yl = by + bh * (1 - r_i / n)
                        P.poly([T(bx, yl - 0.0008), T(bx + bw, yl - 0.0008), T(bx + bw, yl + 0.0008), T(bx, yl + 0.0008)], ink)
            elif k == "stripes":       # ("stripes", x, y, w, h, n, color[, slant])
                bx, by, bw, bh, n = e[1], e[2], e[3], e[4], e[5]
                sl = e[7] if len(e) > 7 else 0
                for s in range(n):
                    a = bx + bw * (s + 0.25) / n; b = bx + bw * (s + 0.75) / n
                    P.poly([T(a, by), T(b, by), T(b + sl, by + bh), T(a + sl, by + bh)], e[6])
            elif k == "gloss":         # ("gloss", x, y, w, h, smoothness)  alpha only
                ax0, ay0 = int(px + e[1] * pw), int(py + e[2] * ph)
                alpha[ay0:int(ay0 + e[4] * ph), ax0:int(ax0 + e[3] * pw)] = e[5]
    # camera and render
    cam_d = bpy.data.cameras.new("lpcam")
    cam_d.type = 'ORTHO'; cam_d.ortho_scale = 1.0; cam_d.clip_start = 0.1; cam_d.clip_end = 50
    cam = bpy.data.objects.new("lpcam", cam_d)
    sc.collection.objects.link(cam)
    cam.location = (0.5, 0.5, 10)
    sc.camera = cam
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x = sc.render.resolution_y = PAGE
    sc.render.resolution_percentage = 100
    sc.render.film_transparent = False
    sc.render.dither_intensity = 0
    sc.render.filter_size = 0.9
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.world = bpy.data.worlds.new("lpw")
    sc.world.use_nodes = True
    sc.world.node_tree.nodes["Background"].inputs[0].default_value = (0.2, 0.2, 0.2, 1)
    sc.world.node_tree.nodes["Background"].inputs[1].default_value = 1.0
    try:
        sc.eevee.taa_render_samples = 16
    except Exception:
        pass
    tmp = os.path.join(CACHE, f"{atlas}{page}_rgb.png")
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    sc.render.filepath = tmp
    bpy.ops.render.render(write_still=True, scene=sc.name)
    if win and prev:
        win.scene = prev
    img = bpy.data.images.load(tmp)
    px = np.empty(PAGE * PAGE * 4, np.float32)
    img.pixels.foreach_get(px)
    px = px.reshape(PAGE, PAGE, 4)
    px[..., 3] = alpha
    out = bpy.data.images.new(f"Atlas_{atlas}{page}", PAGE, PAGE, alpha=True)
    out.pixels.foreach_set(px.ravel())
    out.filepath_raw = page_path(atlas, page)
    out.file_format = 'PNG'
    out.save()
    bpy.data.images.remove(img); bpy.data.images.remove(out)
    # clean up
    for ob in list(sc.collection.objects):
        d = ob.data
        bpy.data.objects.remove(ob)
        if isinstance(d, bpy.types.Mesh):
            bpy.data.meshes.remove(d)
        elif isinstance(d, bpy.types.Curve):
            bpy.data.curves.remove(d)
    for m in P.mats.values():
        bpy.data.materials.remove(m)
    bpy.data.scenes.remove(sc)
