"""
Materials and textures.

Every material ends up as: albedo PNG (+ optional normal PNG) inside the Unity project, a Blender material that
uses exactly those files (so preview renders show what the game gets), and one manifest entry the Unity importer
turns into a Standard / cutout material. Textures from the CC0 MakeHuman packs are resized, optionally re-dyed
and, for skin, graded and painted (stubble, tired eyes, pallor ...) per character.
"""
import bpy, os
import numpy as np
import nsc_env as env

MAX_SIZE = {"skin": 2048, "cloth": 1024, "hair": 1024, "face": 512, "eyes": 512}
_cache = {}


def tex_dir():
    return env.ensure_dir(os.path.join(env.UNITY_CHAR, "Textures"))


def rel(path):
    return env.UNITY_REL + "/Textures/" + os.path.basename(path)


def load_pixels(path, max_size=None):
    """RGBA float array (H, W, 4), row 0 = bottom, sRGB values as stored."""
    img = bpy.data.images.load(path, check_existing=False)
    img.colorspace_settings.name = 'sRGB'
    w, h = img.size
    if max_size and max(w, h) > max_size:
        s = max_size / max(w, h)
        img.scale(max(1, int(w * s)), max(1, int(h * s)))
        w, h = img.size
    a = np.empty(w * h * 4, dtype=np.float32)
    img.pixels.foreach_get(a)
    bpy.data.images.remove(img)
    return a.reshape(h, w, 4)


def save_pixels(arr, path, alpha=True):
    h, w = arr.shape[:2]
    if arr.shape[2] == 3:
        arr = np.dstack([arr, np.ones((h, w), np.float32)])
    name = os.path.splitext(os.path.basename(path))[0]
    old = bpy.data.images.get(name)
    if old:
        bpy.data.images.remove(old)
    img = bpy.data.images.new(name, w, h, alpha=True)
    img.colorspace_settings.name = 'sRGB'
    img.alpha_mode = 'STRAIGHT'
    img.pixels.foreach_set(np.clip(arr, 0, 1).astype(np.float32).ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    sc = bpy.context.scene
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGBA' if alpha else 'RGB'
    sc.render.image_settings.compression = 60
    img.save_render(path) if False else img.save()
    return img


def luminance(rgb):
    return rgb[..., 0] * 0.30 + rgb[..., 1] * 0.59 + rgb[..., 2] * 0.11


def dye(px, color, contrast=1.0, hue=None):
    """Re-colour a fabric: keep the weave/shading (luminance), replace the colour. hue=(lo, hi) limits the change to
    pixels whose hue lies in that range (0..1), e.g. only the blue denim of a shirt-and-jeans texture."""
    rgb = px[..., :3]
    lum = luminance(rgb)
    opaque = px[..., 3] > 0.5
    sel = opaque
    if hue is not None:
        mx, mn = rgb.max(axis=2), rgb.min(axis=2)
        d = mx - mn + 1e-6
        hch = np.where(mx == rgb[..., 0], ((rgb[..., 1] - rgb[..., 2]) / d) % 6,
                       np.where(mx == rgb[..., 1], (rgb[..., 2] - rgb[..., 0]) / d + 2, (rgb[..., 0] - rgb[..., 1]) / d + 4)) / 6.0
        sat = d / (mx + 1e-6)
        lo, hi = hue
        inr = (hch >= lo) & (hch <= hi) if lo <= hi else (hch >= lo) | (hch <= hi)
        sel = opaque & inr & (sat > 0.18)
    if not sel.any():
        return px
    mean = float(lum[sel].mean()) + 1e-6
    rel_l = np.clip(lum / mean, 0, 3) ** contrast
    out = px.copy()
    col = np.asarray(color, np.float32)
    new = np.clip(rel_l[..., None] * col[None, None, :], 0, 1)
    m = sel[..., None].astype(np.float32)
    out[..., :3] = rgb * (1 - m) + new * m
    return out


def grade(px, tint=(1, 1, 1), saturation=1.0, brightness=1.0):
    rgb = px[..., :3] * np.asarray(tint, np.float32)[None, None, :]
    lum = luminance(rgb)[..., None]
    rgb = (lum + (rgb - lum) * saturation) * brightness
    out = px.copy()
    out[..., :3] = np.clip(rgb, 0, 1)
    return out


def image_of(mat, node_name):
    if not mat or not mat.use_nodes:
        return None
    for n in mat.node_tree.nodes:
        if n.type == 'TEX_IMAGE' and n.image and node_name.lower() in n.name.lower():
            return bpy.path.abspath(n.image.filepath)
    return None


def diffuse_and_normal(mat):
    d = image_of(mat, "Diffuse")
    n = image_of(mat, "NormalMap")
    if d is None:
        for nd in mat.node_tree.nodes:
            if nd.type == 'TEX_IMAGE' and nd.image:
                d = bpy.path.abspath(nd.image.filepath)
                break
    return d, n


def base_color_of(mat):
    for n in mat.node_tree.nodes:
        if n.type == 'BSDF_PRINCIPLED':
            return tuple(n.inputs['Base Color'].default_value[:3])
    return (0.8, 0.8, 0.8)


def rebuild(mat, name, albedo=None, normal=None, color=(1, 1, 1), rough=0.7, metal=0.0, mode="opaque", two_sided=False):
    """Replace the node tree by a plain Principled set-up on the exported textures."""
    mat.name = name
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    b = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(b.outputs['BSDF'], out.inputs['Surface'])
    b.inputs['Base Color'].default_value = (*color, 1)
    b.inputs['Roughness'].default_value = rough
    b.inputs['Metallic'].default_value = metal
    if albedo:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.name = "DiffuseTexture"
        t.image = bpy.data.images.load(albedo, check_existing=True)
        nt.links.new(t.outputs['Color'], b.inputs['Base Color'])
        if mode != "opaque":
            nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    if normal:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.name = "NormalMapTexture"
        t.image = bpy.data.images.load(normal, check_existing=True)
        t.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nt.links.new(t.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], b.inputs['Normal'])
    mat.use_backface_culling = not two_sided
    try:
        mat.surface_render_method = 'DITHERED'
    except Exception:
        pass
    mat.diffuse_color = (*color, 1)
    return mat


def entry(albedo=None, normal=None, color=(1, 1, 1), rough=0.7, metal=0.0, mode="opaque", two_sided=False, cutoff=0.4):
    return dict(color=[float(c) for c in color], smoothness=round(1 - rough, 3), metallic=metal,
                albedo=rel(albedo) if albedo else "", normal=rel(normal) if normal else "",
                mode=mode, twoSided=bool(two_sided), cutoff=cutoff)


def export_pack_material(ob, cid, part, kind="cloth", rough=0.75, metal=0.0, dye_color=None, dye_hue=None, dye_contrast=1.0,
                         tint=None, saturation=1.0, brightness=1.0, mode=None, two_sided=False, painter=None, manifest=None,
                         unique=False):
    """Export the (single) MakeHuman material of a fitted asset. Returns the material name."""
    mat = ob.data.materials[0] if ob.data.materials else None
    if mat is None:
        mat = bpy.data.materials.new("m")
        ob.data.materials.append(mat)
    if mat.users > 1:
        mat = mat.copy()
        ob.data.materials[0] = mat
    src_d, src_n = diffuse_and_normal(mat) if mat.use_nodes else (None, None)
    flat = base_color_of(mat) if mat.use_nodes else (0.8, 0.8, 0.8)
    name = f"{cid}_{part}"
    processed = bool(dye_color or tint or saturation != 1.0 or brightness != 1.0 or painter or unique)
    albedo = normal = None
    if src_d and os.path.exists(src_d):
        asset_name = os.path.splitext(os.path.basename(src_d))[0]
        albedo = os.path.join(tex_dir(), (f"{cid}_{part}" if processed else f"mh_{asset_name}") + "_Albedo.png")
        key = (albedo,)
        if key not in _cache or processed:
            px = load_pixels(src_d, MAX_SIZE.get(kind, 1024))
            if dye_color:
                px = dye(px, dye_color, dye_contrast, dye_hue)
            if tint or saturation != 1.0 or brightness != 1.0:
                px = grade(px, tint or (1, 1, 1), saturation, brightness)
            if painter:
                px = painter(px)
            has_alpha = float((px[..., 3] < 0.5).mean()) > 0.004
            if mode is None:
                mode_here = "cutout" if has_alpha else "opaque"
            else:
                mode_here = mode
            if mode_here == "opaque":
                px[..., 3] = 1.0
            save_pixels(px, albedo, alpha=mode_here != "opaque")
            _cache[key] = mode_here
        mode = mode or _cache[key]
    else:
        mode = mode or "opaque"
        if dye_color:
            flat = dye_color
    if src_n and os.path.exists(src_n):
        asset_name = os.path.splitext(os.path.basename(src_n))[0]
        normal = os.path.join(tex_dir(), f"mh_{asset_name.replace('_normal', '')}_Normal.png")
        if not os.path.exists(normal) or (normal,) not in _cache:
            px = load_pixels(src_n, MAX_SIZE.get(kind, 1024))
            px[..., 3] = 1.0
            save_pixels(px, normal, alpha=False)
            _cache[(normal,)] = True
    color = (1, 1, 1) if albedo else flat
    rebuild(mat, name, albedo, normal, color, rough, metal, mode, two_sided)
    if manifest is not None:
        manifest["materials"][name] = entry(albedo, normal, color, rough, metal, mode, two_sided)
    return name


def new_material(ob, cid, part, albedo=None, normal=None, color=(1, 1, 1), rough=0.7, metal=0.0, mode="opaque",
                 two_sided=False, manifest=None):
    name = f"{cid}_{part}"
    mat = bpy.data.materials.new(name)
    rebuild(mat, name, albedo, normal, color, rough, metal, mode, two_sided)
    ob.data.materials.clear()
    ob.data.materials.append(mat)
    if manifest is not None:
        manifest["materials"][name] = entry(albedo, normal, color, rough, metal, mode, two_sided)
    return name


# ----------------------------------------------------------------------------------------- painting on the skin

def vertex_mask_to_uv(ob, values, size=512, blur=3):
    """Rasterise per-vertex values (0..1) into the UV layout: a soft mask image (size x size, row 0 = bottom)."""
    me = ob.data
    uvl = me.uv_layers.active.data
    acc = np.zeros((size, size), np.float32)
    cnt = np.zeros((size, size), np.float32)
    for p in me.polygons:
        vs = list(p.vertices)
        vals = [values[i] for i in vs]
        if max(vals) <= 0.001:
            continue
        uvs = [np.array(uvl[li].uv) * size for li in p.loop_indices]
        for k in range(1, len(vs) - 1):
            tri = np.array([uvs[0], uvs[k], uvs[k + 1]])
            tv = np.array([vals[0], vals[k], vals[k + 1]], np.float32)
            x0, y0 = np.floor(tri.min(axis=0)).astype(int)
            x1, y1 = np.ceil(tri.max(axis=0)).astype(int)
            x0, y0, x1, y1 = max(x0, 0), max(y0, 0), min(x1, size - 1), min(y1, size - 1)
            if x1 < x0 or y1 < y0:
                continue
            xs, ys = np.meshgrid(np.arange(x0, x1 + 1) + 0.5, np.arange(y0, y1 + 1) + 0.5)
            a, b, c = tri
            den = (b[1] - c[1]) * (a[0] - c[0]) + (c[0] - b[0]) * (a[1] - c[1])
            if abs(den) < 1e-9:
                continue
            w0 = ((b[1] - c[1]) * (xs - c[0]) + (c[0] - b[0]) * (ys - c[1])) / den
            w1 = ((c[1] - a[1]) * (xs - c[0]) + (a[0] - c[0]) * (ys - c[1])) / den
            w2 = 1 - w0 - w1
            inside = (w0 >= -0.02) & (w1 >= -0.02) & (w2 >= -0.02)
            val = w0 * tv[0] + w1 * tv[1] + w2 * tv[2]
            acc[y0:y1 + 1, x0:x1 + 1][inside] += val[inside]
            cnt[y0:y1 + 1, x0:x1 + 1][inside] += 1
    m = acc / np.maximum(cnt, 1)
    for _ in range(blur):
        m = (m + np.roll(m, 1, 0) + np.roll(m, -1, 0) + np.roll(m, 1, 1) + np.roll(m, -1, 1)) / 5.0
    return np.clip(m, 0, 1)


def upscale(mask, h, w):
    ys = (np.arange(h) * mask.shape[0] / h).astype(int)
    xs = (np.arange(w) * mask.shape[1] / w).astype(int)
    return mask[ys][:, xs]
