"""
Shared PBR material library of the environment assets.

Every asset uses materials from this one library, so Unity ends up with a small set of shared materials
(batching, GPU instancing). A material is: tint colour, roughness, metallic, optional tiling detail textures
(albedo variation + normal map, generated here with numpy), optional emission, optional transparency.

  M("SteelBrushed")                 library material by name
  M.paint("ShopGreen", (r, g, b))   painted-metal variant in a colour (cached by name)
  M.plastic(...), M.fabric(...), M.atlas("Products0")

Textures are written to Assets/_Project/Art/Models/Env/Textures; materials.json describes the library for the
Unity importer (EnvAssets.cs). Texture albedos are neutral (about white) unless noted, the tint gives the colour.
"""
import bpy, os, json, sys
import numpy as np
import env_common as E
from ns_common import fbm, value_noise, normal_from_height, save_png

TEX = os.path.join(E.UNITY_ENV, "Textures")
SIZE = 512

# name -> dict(color, rough, metal, tex, tile (metres per repeat), mode, alpha, emission, nstr)
LIB = {}
_cache = {}


def define(name, color=(0.8, 0.8, 0.8), rough=0.5, metal=0.0, tex=None, tile=0.5, mode="opaque", alpha=1.0, emission=None,
           nstr=1.0, albedo=None, two_sided=False, smooth_alpha=False):
    LIB[name] = dict(color=tuple(color), rough=rough, metal=metal, tex=tex, tile=tile, mode=mode, alpha=alpha,
                     emission=tuple(emission) if emission else None, nstr=nstr, albedo=albedo, two_sided=two_sided,
                     smooth_alpha=smooth_alpha)
    return name


# ---------------------------------------------------------------------------------------- the library
# metals
define("SteelBrushed", (0.62, 0.63, 0.64), 0.34, 1.0, "brushed", 0.35)
define("SteelDark", (0.20, 0.21, 0.22), 0.42, 1.0, "brushed", 0.35)
define("Chrome", (0.86, 0.87, 0.88), 0.08, 1.0)
define("Aluminium", (0.74, 0.75, 0.76), 0.3, 1.0, "brushed", 0.3)
define("ZincShelf", (0.70, 0.71, 0.72), 0.45, 0.9, "paint", 0.6)
define("PaintWhite", (0.86, 0.86, 0.84), 0.42, 0.0, "paint", 0.8, nstr=0.3)
define("PaintCream", (0.80, 0.77, 0.69), 0.45, 0.0, "paint", 0.8, nstr=0.3)
define("PaintGrey", (0.42, 0.43, 0.44), 0.45, 0.0, "paint", 0.8, nstr=0.3)
define("PaintAnthracite", (0.105, 0.11, 0.12), 0.42, 0.0, "paint", 0.8, nstr=0.3)
define("PaintBlack", (0.035, 0.035, 0.04), 0.38, 0.0, "paint", 0.8, nstr=0.3)
define("PaintGreen", (0.07, 0.30, 0.19), 0.4, 0.0, "paint", 0.8, nstr=0.3)          # Rigiblick green
define("PaintRed", (0.62, 0.07, 0.06), 0.4, 0.0, "paint", 0.8, nstr=0.3)
define("PaintYellow", (0.86, 0.66, 0.06), 0.45, 0.0, "paint", 0.8, nstr=0.3)
define("PaintBlue", (0.10, 0.22, 0.46), 0.42, 0.0, "paint", 0.8, nstr=0.3)
define("EnamelWhite", (0.90, 0.90, 0.89), 0.18, 0.0, "paint", 1.2, nstr=0.4)
define("Brass", (0.72, 0.56, 0.26), 0.3, 1.0, "brushed", 0.3)
define("CastIron", (0.07, 0.07, 0.075), 0.6, 0.6, "plastic", 0.2)
# plastics and rubber
define("PlasticBlack", (0.03, 0.03, 0.033), 0.48, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticDark", (0.10, 0.10, 0.11), 0.5, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticGrey", (0.45, 0.46, 0.47), 0.5, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticLight", (0.74, 0.74, 0.72), 0.48, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticWhite", (0.88, 0.88, 0.86), 0.42, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticGlossBlack", (0.02, 0.02, 0.022), 0.12, 0.0)
define("PlasticGlossWhite", (0.90, 0.90, 0.89), 0.14, 0.0)
define("PlasticRed", (0.66, 0.07, 0.06), 0.4, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticBlue", (0.08, 0.24, 0.56), 0.4, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticGreen", (0.08, 0.36, 0.20), 0.4, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticYellow", (0.88, 0.70, 0.08), 0.4, 0.0, "plastic", 0.2, nstr=0.35)
define("PlasticOrange", (0.86, 0.36, 0.05), 0.4, 0.0, "plastic", 0.2, nstr=0.35)
define("Rubber", (0.025, 0.025, 0.027), 0.82, 0.0, "plastic", 0.12, nstr=0.5)
define("RubberGrey", (0.22, 0.22, 0.23), 0.8, 0.0, "plastic", 0.12, nstr=0.5)
# glass and clear plastic
define("GlassClear", (0.82, 0.90, 0.88), 0.04, 0.0, mode="transparent", alpha=0.16)
define("GlassFridge", (0.80, 0.90, 0.92), 0.05, 0.0, mode="transparent", alpha=0.12)
define("GlassFrosted", (0.86, 0.90, 0.90), 0.55, 0.0, mode="transparent", alpha=0.55)
define("GlassDark", (0.03, 0.035, 0.04), 0.06, 0.0, mode="transparent", alpha=0.75)
define("ClearPlastic", (0.90, 0.93, 0.95), 0.1, 0.0, mode="transparent", alpha=0.22)
define("ClearBrown", (0.30, 0.15, 0.05), 0.08, 0.0, mode="transparent", alpha=0.78)
define("ClearSmoke", (0.55, 0.50, 0.45), 0.08, 0.0, mode="transparent", alpha=0.3)
define("ClearGreen", (0.10, 0.32, 0.14), 0.08, 0.0, mode="transparent", alpha=0.72)
define("Water", (0.80, 0.90, 0.95), 0.05, 0.0, mode="transparent", alpha=0.25)
define("ScreenOff", (0.012, 0.014, 0.018), 0.07, 0.0)
# wood and laminate
define("WoodOak", (1, 1, 1), 0.55, 0.0, "wood_oak", 0.9)
define("WoodWalnut", (1, 1, 1), 0.5, 0.0, "wood_walnut", 0.9)
define("WoodPine", (1, 1, 1), 0.62, 0.0, "wood_pine", 0.9)
define("WoodPallet", (1, 1, 1), 0.85, 0.0, "wood_rough", 0.7)
define("LaminateWhite", (0.86, 0.86, 0.84), 0.35, 0.0, "paint", 1.0, nstr=0.3)
define("LaminateGrey", (0.50, 0.51, 0.52), 0.4, 0.0, "paint", 1.0, nstr=0.3)
define("LaminateBeech", (1, 1, 1), 0.4, 0.0, "wood_beech", 1.0, nstr=0.4)
define("WorktopStone", (1, 1, 1), 0.3, 0.0, "stone", 0.8)
# soft
define("FabricGrey", (0.36, 0.37, 0.39), 0.92, 0.0, "fabric", 0.12)
define("FabricBlue", (0.16, 0.22, 0.34), 0.92, 0.0, "fabric", 0.12)
define("FabricBeige", (0.66, 0.60, 0.50), 0.92, 0.0, "fabric", 0.12)
define("FabricGreen", (0.20, 0.30, 0.22), 0.92, 0.0, "fabric", 0.12)
define("FabricRed", (0.50, 0.12, 0.10), 0.92, 0.0, "fabric", 0.12)
define("FabricWhite", (0.86, 0.85, 0.82), 0.9, 0.0, "fabric", 0.1)
define("FabricDark", (0.07, 0.075, 0.085), 0.92, 0.0, "fabric", 0.12)
define("FabricMustard", (0.70, 0.52, 0.16), 0.92, 0.0, "fabric", 0.12)
define("Towel", (0.80, 0.82, 0.84), 0.97, 0.0, "terry", 0.08)
define("TowelBlue", (0.22, 0.36, 0.50), 0.97, 0.0, "terry", 0.08)
define("Leather", (0.10, 0.07, 0.05), 0.5, 0.0, "leather", 0.15)
define("LeatherBlack", (0.03, 0.03, 0.032), 0.46, 0.0, "leather", 0.15)
define("Carpet", (0.32, 0.26, 0.22), 0.98, 0.0, "terry", 0.1)
define("Foam", (0.80, 0.74, 0.50), 0.95, 0.0, "plastic", 0.1)
# paper and cardboard
define("Cardboard", (1, 1, 1), 0.86, 0.0, "cardboard", 0.5)
define("Paper", (0.90, 0.89, 0.85), 0.8, 0.0, "paper", 0.3)
define("PaperBrown", (0.60, 0.47, 0.32), 0.85, 0.0, "paper", 0.3)
define("TapeBrown", (0.52, 0.38, 0.20), 0.3, 0.0)
# mineral
define("Ceramic", (0.91, 0.91, 0.89), 0.1, 0.0)
define("CeramicDark", (0.12, 0.13, 0.14), 0.14, 0.0)
define("Concrete", (1, 1, 1), 0.88, 0.0, "concrete", 1.2)
define("Terracotta", (0.58, 0.30, 0.18), 0.8, 0.0, "plastic", 0.2, nstr=0.35)
define("Soil", (0.08, 0.06, 0.045), 0.95, 0.0, "terry", 0.1)
define("Leaf", (0.12, 0.30, 0.10), 0.5, 0.0, "paint", 0.2, two_sided=True)
# light
define("LightWarm", (1, 1, 1), 0.4, 0.0, emission=(1.0, 0.82, 0.58))
define("LightCool", (1, 1, 1), 0.4, 0.0, emission=(0.82, 0.92, 1.0))
define("LedGreen", (0.1, 0.9, 0.3), 0.3, 0.0, emission=(0.1, 0.95, 0.3))
define("LedRed", (0.9, 0.1, 0.08), 0.3, 0.0, emission=(1.0, 0.1, 0.06))
define("LedAmber", (0.9, 0.55, 0.08), 0.3, 0.0, emission=(1.0, 0.6, 0.08))
define("LedBlue", (0.1, 0.4, 0.95), 0.3, 0.0, emission=(0.15, 0.45, 1.0))


# ---------------------------------------------------------------------------------------- textures

def _neutral(v, lo=0.86):
    """value 0..1 -> near-white albedo (lo..1) as RGB"""
    a = lo + (1 - lo) * v
    return np.dstack([a, a, a])


def _wood(rng, base, dark, rings=9.0, contrast=0.5):
    s = SIZE
    y = np.linspace(0, 1, s, endpoint=False)[:, None] * np.ones((1, s), np.float32)
    warp = fbm(s, 3, 4, rng, aspect=(1, 6)) * 0.35 + fbm(s, 2, 2, rng) * 0.2
    g = (np.sin((y.T * 0 + np.linspace(0, 1, s, endpoint=False)[None, :] + warp) * rings * 2 * np.pi) * 0.5 + 0.5)
    fine = fbm(s, 6, 4, rng, aspect=(1, 24))
    t = np.clip(g * contrast + fine * (1 - contrast), 0, 1)
    col = np.asarray(dark, np.float32)[None, None, :] * (1 - t[..., None]) + np.asarray(base, np.float32)[None, None, :] * t[..., None]
    # grain runs along image y: swap so the grain runs along u (x)
    h = np.swapaxes(t * 0.6 + fine * 0.4, 0, 1)
    return np.swapaxes(col, 0, 1), h


def generate_textures(force=False):
    os.makedirs(TEX, exist_ok=True)
    rng = np.random.default_rng(7)

    def need(name):
        return force or not os.path.exists(os.path.join(TEX, f"Env_{name}_Albedo.png"))

    def put(name, albedo, height, strength):
        save_png(albedo, os.path.join(TEX, f"Env_{name}_Albedo.png"))
        save_png(normal_from_height(height.astype(np.float32), strength), os.path.join(TEX, f"Env_{name}_Normal.png"))

    s = SIZE
    if need("brushed"):
        h = fbm(s, 4, 5, rng, aspect=(1, 48))
        sm = fbm(s, 3, 3, rng)
        put("brushed", _neutral(h * 0.6 + sm * 0.4, 0.80), h, 1.6)
    if need("paint"):
        peel = fbm(s, 48, 2, rng)
        sm = fbm(s, 3, 4, rng)
        scr = (fbm(s, 5, 4, rng, aspect=(1, 20)) > 0.74).astype(np.float32) * 0.35
        put("paint", _neutral(np.clip(sm * 0.9 + 0.1 - scr * 0.3, 0, 1), 0.88), peel * 0.5 + scr * 0.3, 0.9)
    if need("plastic"):
        g = rng.random((s, s)).astype(np.float32)
        g = (g + np.roll(g, 1, 0) + np.roll(g, 1, 1)) / 3
        sm = fbm(s, 3, 3, rng)
        put("plastic", _neutral(sm, 0.90), g, 1.2)
    if need("fabric"):
        x = np.arange(s)[None, :]; y = np.arange(s)[:, None]
        weave = (np.sin(x * 2 * np.pi / 8) * np.sin(y * 2 * np.pi / 8)) * 0.5 + 0.5
        weave = weave * 0.7 + rng.random((s, s)).astype(np.float32) * 0.3
        var = fbm(s, 4, 4, rng)
        put("fabric", _neutral(weave * 0.5 + var * 0.5, 0.74), weave, 2.4)
    if need("terry"):
        g = fbm(s, 64, 2, rng)
        var = fbm(s, 5, 3, rng)
        put("terry", _neutral(g * 0.6 + var * 0.4, 0.72), g, 3.0)
    if need("leather"):
        a = fbm(s, 28, 3, rng)
        cells = np.abs(a - 0.5) * 2
        var = fbm(s, 3, 3, rng)
        put("leather", _neutral(var * 0.6 + cells * 0.4, 0.78), cells, 2.2)
    if need("paper"):
        g = fbm(s, 40, 3, rng)
        put("paper", _neutral(g, 0.92), g, 0.6)
    if need("cardboard"):
        x = np.arange(s)[None, :] * np.ones((s, 1), np.float32)
        flute = (np.sin(x * 2 * np.pi / 10) * 0.5 + 0.5)
        fib = fbm(s, 10, 4, rng, aspect=(8, 1))
        v = fib * 0.75 + flute * 0.08 + fbm(s, 3, 3, rng) * 0.17
        base = np.array((0.60, 0.44, 0.27), np.float32); dark = np.array((0.46, 0.32, 0.18), np.float32)
        col = dark[None, None, :] * (1 - v[..., None]) + base[None, None, :] * v[..., None]
        put("cardboard", col, fib * 0.6 + flute * 0.4, 1.2)
    if need("concrete"):
        a = fbm(s, 5, 6, rng)
        pores = (rng.random((s, s)) > 0.992).astype(np.float32)
        v = np.clip(a - pores * 0.4, 0, 1)
        col = np.dstack([0.42 + v * 0.16, 0.42 + v * 0.155, 0.41 + v * 0.15])
        put("concrete", col, v, 2.0)
    if need("stone"):
        a = fbm(s, 8, 5, rng)
        sp = (rng.random((s, s)) > 0.97).astype(np.float32)
        v = np.clip(a * 0.5 + sp * 0.5, 0, 1)
        col = np.dstack([0.13 + v * 0.14, 0.13 + v * 0.14, 0.14 + v * 0.14])
        put("stone", col, a, 0.4)
    for name, base, dark, rings, con in (("wood_oak", (0.60, 0.44, 0.26), (0.42, 0.29, 0.16), 7, 0.45),
                                         ("wood_walnut", (0.30, 0.19, 0.11), (0.16, 0.10, 0.06), 8, 0.5),
                                         ("wood_pine", (0.76, 0.62, 0.40), (0.60, 0.44, 0.24), 6, 0.5),
                                         ("wood_beech", (0.74, 0.58, 0.40), (0.64, 0.48, 0.32), 10, 0.3),
                                         ("wood_rough", (0.56, 0.45, 0.31), (0.34, 0.26, 0.17), 5, 0.6)):
        if need(name):
            col, h = _wood(rng, base, dark, rings, con)
            put(name, col, h, 2.2 if name == "wood_rough" else 1.0)


# ---------------------------------------------------------------------------------------- Blender materials

def M(name):
    if name in _cache and _cache[name].name in bpy.data.materials:
        return _cache[name]
    d = LIB[name]
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    b = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(b.outputs[0], out.inputs[0])
    b.inputs['Base Color'].default_value = (*d["color"], 1)
    b.inputs['Roughness'].default_value = d["rough"]
    b.inputs['Metallic'].default_value = d["metal"]
    albedo = d["albedo"] or (os.path.join(TEX, f"Env_{d['tex']}_Albedo.png") if d["tex"] else None)
    normal = os.path.join(TEX, f"Env_{d['tex']}_Normal.png") if d["tex"] else None
    mapping = None
    if d["tex"]:
        tc = nt.nodes.new('ShaderNodeTexCoord')
        mapping = nt.nodes.new('ShaderNodeMapping')
        s = 1.0 / d["tile"]
        mapping.inputs['Scale'].default_value = (s, s, s)
        nt.links.new(tc.outputs['UV'], mapping.inputs['Vector'])
    if albedo and os.path.exists(albedo):
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(albedo, check_existing=True)
        if mapping:
            nt.links.new(mapping.outputs[0], t.inputs[0])
        mix = nt.nodes.new('ShaderNodeMix')
        mix.data_type = 'RGBA'; mix.blend_type = 'MULTIPLY'
        mix.inputs[0].default_value = 1.0
        nt.links.new(t.outputs['Color'], mix.inputs[6])
        mix.inputs[7].default_value = (*d["color"], 1)
        nt.links.new(mix.outputs[2], b.inputs['Base Color'])
        if d["smooth_alpha"]:
            t.image.alpha_mode = 'CHANNEL_PACKED'
            inv = nt.nodes.new('ShaderNodeMath')
            inv.operation = 'SUBTRACT'
            inv.inputs[0].default_value = 1.0
            nt.links.new(t.outputs['Alpha'], inv.inputs[1])
            nt.links.new(inv.outputs[0], b.inputs['Roughness'])
        if d.get("emission_map"):
            nt.links.new(t.outputs['Color'], b.inputs['Emission Color'])
            b.inputs['Emission Strength'].default_value = 1.6
    if normal and os.path.exists(normal):
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(normal, check_existing=True)
        t.image.colorspace_settings.name = 'Non-Color'
        if mapping:
            nt.links.new(mapping.outputs[0], t.inputs[0])
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nm.inputs['Strength'].default_value = d["nstr"]
        nt.links.new(t.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    if d["emission"]:
        b.inputs['Emission Color'].default_value = (*d["emission"], 1)
        b.inputs['Emission Strength'].default_value = 2.0
    if d["mode"] == "transparent":
        b.inputs['Alpha'].default_value = d["alpha"]
        if 'Transmission Weight' in b.inputs:
            b.inputs['Transmission Weight'].default_value = 0.0
        m.surface_render_method = 'BLENDED' if hasattr(m, "surface_render_method") else m.surface_render_method
    m.diffuse_color = (*d["color"], d["alpha"] if d["mode"] == "transparent" else 1)
    _cache[name] = m
    return m


def _variant(name, like, color, **kw):
    if name not in LIB:
        d = dict(LIB[like]); d.update(kw); d["color"] = tuple(color)
        LIB[name] = d
    return M(name)


M.paint = lambda name, color, **kw: _variant(name, "PaintWhite", color, **kw)
M.plastic = lambda name, color, **kw: _variant(name, "PlasticGrey", color, **kw)
M.gloss = lambda name, color, **kw: _variant(name, "PlasticGlossBlack", color, **kw)
M.fabric = lambda name, color, **kw: _variant(name, "FabricGrey", color, **kw)
M.glow = lambda name, color, **kw: _variant(name, "LightWarm", (1, 1, 1), emission=tuple(color), **kw)
M.clear = lambda name, color, alpha=0.3, **kw: _variant(name, "ClearPlastic", color, alpha=alpha, **kw)


def atlas(name, path, smooth_alpha=True, mode="opaque", emission=False, rough=0.5):
    """Material that shows an atlas image painted by label_painter (products, decals, screens)."""
    if name not in LIB:
        define(name, (1, 1, 1), rough, 0.0, albedo=path, mode=mode, smooth_alpha=smooth_alpha,
               emission=(1, 1, 1) if emission else None)
        LIB[name]["emission_map"] = bool(emission)
        LIB[name]["tile"] = 1.0
    return M(name)


M.atlas = atlas


def write_manifest():
    """materials.json for Unity: every library material that exists (assets list the names they use)."""
    out = {}
    for name, d in LIB.items():
        e = dict(color=list(d["color"]), smoothness=round(1 - d["rough"], 3), metallic=d["metal"], mode=d["mode"],
                 alpha=d["alpha"], tile=d["tile"], normalStrength=d["nstr"], twoSided=d["two_sided"],
                 smoothnessFromAlbedoAlpha=d["smooth_alpha"])
        if d["tex"]:
            e["albedo"] = f"{E.UNITY_ENV_REL}/Textures/Env_{d['tex']}_Albedo.png"
            e["normal"] = f"{E.UNITY_ENV_REL}/Textures/Env_{d['tex']}_Normal.png"
        if d["albedo"]:
            e["albedo"] = E.unity_rel(d["albedo"])
            e["tile"] = 0
        if d["emission"]:
            e["emission"] = list(d["emission"])
            e["emissionMap"] = bool(d.get("emission_map"))
        out[name] = e
    p = os.path.join(E.UNITY_ENV, "materials.json")
    old = {}
    if os.path.exists(p):
        with open(p, encoding="utf-8") as f:
            old = json.load(f)
    old.update(out)
    with open(p, "w", encoding="utf-8") as f:
        json.dump(old, f, indent=1)
