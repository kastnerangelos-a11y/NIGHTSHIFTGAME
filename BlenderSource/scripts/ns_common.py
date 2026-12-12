"""
NIGHT SHIFT - shared Blender helpers (Blender 5.3, run headless: blender -b --factory-startup -P <script>).

Conventions: metres, Z up, characters and props face -Y (Blender "front" view). FBX export bakes the
space transform so Unity receives +Z forward / +Y up at scale 1.
"""
import bpy, bmesh, math, os, json
import numpy as np
from mathutils import Vector, Matrix

HERE = os.path.dirname(os.path.abspath(__file__))
SOURCE = os.path.abspath(os.path.join(HERE, ".."))                    # NightShift/BlenderSource
PROJECT = os.path.abspath(os.path.join(SOURCE, ".."))                 # NightShift (Unity project)
ASSETS = os.path.join(PROJECT, "Assets", "_Project", "Art", "Models")
PREVIEWS = os.path.join(SOURCE, "previews")


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)
    return p


def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    sc.render.fps = 30


def link(ob, collection=None):
    (collection or bpy.context.scene.collection).objects.link(ob)
    return ob


def obj_from_bmesh(name, bm, collection=None):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(name, me)
    return link(ob, collection)


def bm_from_obj(ob):
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    return bm


def set_active(ob):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)


def apply_modifiers(ob):
    """Bakes the modifier stack into the mesh (keeps vertex groups)."""
    deps = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(deps)
    me = bpy.data.meshes.new_from_object(ev, preserve_all_data_layers=True, depsgraph=deps)
    old = ob.data
    ob.modifiers.clear()
    ob.data = me
    if old.users == 0:
        bpy.data.meshes.remove(old)
    return ob


def smooth_shade(ob, auto_angle=None):
    ob.data.shade_smooth()
    if auto_angle is not None:
        m = ob.modifiers.new("WeightedNormal", 'WEIGHTED_NORMAL')
        m.keep_sharp = True
        m.weight = 50


def join(objs, name):
    objs = [o for o in objs if o is not None]
    set_active(objs[0])
    for o in objs:
        o.select_set(True)
    bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


def smoothstep(e0, e1, x):
    t = np.clip((x - e0) / (e1 - e0), 0.0, 1.0) if isinstance(x, np.ndarray) else max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


# ----------------------------------------------------------------------------------------- UVs

def uv_smart(ob, metres_per_uv=0.25, angle=66.0):
    """Smart-project, then rescale so 1 UV unit = metres_per_uv of surface (tiled fabric textures)."""
    set_active(ob)
    bpy.ops.object.mode_set(mode='EDIT')
    bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=math.radians(angle), island_margin=0.003, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode='OBJECT')
    me = ob.data
    uv = me.uv_layers.active.data
    area3, areauv = 0.0, 0.0
    for p in me.polygons:
        area3 += p.area
        pts = [uv[li].uv for li in p.loop_indices]
        a = 0.0
        for i in range(1, len(pts) - 1):
            a += abs((pts[i] - pts[0]).cross(pts[i + 1] - pts[0])) * 0.5
        areauv += a
    if areauv > 1e-9:
        s = math.sqrt(area3 / areauv) / metres_per_uv
        for d in uv:
            d.uv = d.uv * s


def uv_cylindrical(ob, center, zmin, zmax, verts_filter=None):
    """u = angle around the Z axis through center (front -Y = 0.5), v = height. Fixes the back seam per face."""
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    uv = me.uv_layers.active.data
    for p in me.polygons:
        us, vs = [], []
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co - center
            us.append(0.5 + math.atan2(co.x, -co.y) / (2 * math.pi))
            vs.append((co.z - zmin) / (zmax - zmin))
        if max(us) - min(us) > 0.5:
            us = [u + 1.0 if u < 0.5 else u for u in us]
        for li, u, v in zip(p.loop_indices, us, vs):
            uv[li].uv = (u, v)


# ----------------------------------------------------------------------------------------- textures (numpy)

def value_noise(size, cells, rng, aspect=(1, 1)):
    """Tileable bilinear value noise, size x size, cells per axis (cx, cy)."""
    cx, cy = max(1, int(cells * aspect[0])), max(1, int(cells * aspect[1]))
    g = rng.random((cy, cx)).astype(np.float32)
    ys = np.linspace(0, cy, size, endpoint=False)
    xs = np.linspace(0, cx, size, endpoint=False)
    y0 = np.floor(ys).astype(int); x0 = np.floor(xs).astype(int)
    fy = (ys - y0)[:, None]; fx = (xs - x0)[None, :]
    fy = fy * fy * (3 - 2 * fy); fx = fx * fx * (3 - 2 * fx)
    y1 = (y0 + 1) % cy; x1 = (x0 + 1) % cx
    a = g[y0][:, x0]; b = g[y0][:, x1]; c = g[y1][:, x0]; d = g[y1][:, x1]
    return (a * (1 - fx) + b * fx) * (1 - fy) + (c * (1 - fx) + d * fx) * fy


def fbm(size, base, octaves, rng, gain=0.5, aspect=(1, 1)):
    out = np.zeros((size, size), np.float32)
    amp, tot = 1.0, 0.0
    for i in range(octaves):
        out += amp * value_noise(size, base * (2 ** i), rng, aspect)
        tot += amp
        amp *= gain
    return out / tot


def normal_from_height(h, strength):
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-dx, -dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return n * 0.5 + 0.5


def save_png(arr, path, alpha=None):
    """arr: (H, W, 3) floats 0..1, row 0 = bottom (Blender image convention)."""
    h, w = arr.shape[:2]
    rgba = np.ones((h, w, 4), np.float32)
    rgba[..., :3] = np.clip(arr, 0, 1)
    if alpha is not None:
        rgba[..., 3] = np.clip(alpha, 0, 1)
    name = os.path.splitext(os.path.basename(path))[0]
    img = bpy.data.images.get(name) or bpy.data.images.new(name, w, h, alpha=alpha is not None)
    if img.size[0] != w or img.size[1] != h:
        img.scale(w, h)
    img.pixels.foreach_set(rgba.ravel())
    img.filepath_raw = path
    img.file_format = 'PNG'
    ensure_dir(os.path.dirname(path))
    img.save()
    return img


def srgb_to_linear(c):
    c = np.asarray(c, np.float32)
    return np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)


# ----------------------------------------------------------------------------------------- materials

def material(name, color=(0.8, 0.8, 0.8), rough=0.6, metal=0.0, albedo=None, normal=None, normal_strength=1.0,
             emission=None, alpha_tex=None, sss=0.0):
    """Principled material; image paths are kept so the FBX references them (Unity remaps by name anyway)."""
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    nt = m.node_tree
    nt.nodes.clear()
    out = nt.nodes.new('ShaderNodeOutputMaterial')
    bsdf = nt.nodes.new('ShaderNodeBsdfPrincipled')
    nt.links.new(bsdf.outputs[0], out.inputs[0])
    bsdf.inputs['Base Color'].default_value = (*color[:3], 1.0)
    bsdf.inputs['Roughness'].default_value = rough
    bsdf.inputs['Metallic'].default_value = metal
    if sss > 0 and 'Subsurface Weight' in bsdf.inputs:
        bsdf.inputs['Subsurface Weight'].default_value = sss
        bsdf.inputs['Subsurface Radius'].default_value = (0.6, 0.25, 0.15)
        bsdf.inputs['Subsurface Scale'].default_value = 0.006
    if albedo:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(albedo, check_existing=True)
        nt.links.new(t.outputs['Color'], bsdf.inputs['Base Color'])
        if alpha_tex:
            nt.links.new(t.outputs['Alpha'], bsdf.inputs['Alpha'])
    if normal:
        t = nt.nodes.new('ShaderNodeTexImage')
        t.image = bpy.data.images.load(normal, check_existing=True)
        t.image.colorspace_settings.name = 'Non-Color'
        nm = nt.nodes.new('ShaderNodeNormalMap')
        nm.inputs['Strength'].default_value = normal_strength
        nt.links.new(t.outputs['Color'], nm.inputs['Color'])
        nt.links.new(nm.outputs['Normal'], bsdf.inputs['Normal'])
    if emission:
        bsdf.inputs['Emission Color'].default_value = (*emission[:3], 1.0)
        bsdf.inputs['Emission Strength'].default_value = 1.0
    m.diffuse_color = (*color[:3], 1.0)
    return m


def assign(ob, mat):
    ob.data.materials.clear()
    ob.data.materials.append(mat)


# ----------------------------------------------------------------------------------------- export + preview

def export_fbx(path, objects, anim=False):
    ensure_dir(os.path.dirname(path))
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False, object_types={'ARMATURE', 'MESH', 'EMPTY'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=True, add_leaf_bones=False,
        primary_bone_axis='Y', secondary_bone_axis='X', use_armature_deform_only=True,
        bake_anim=anim, bake_anim_use_all_actions=anim, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        path_mode='STRIP', embed_textures=False)


def preview_setup(target_height=1.8, bg=(0.18, 0.18, 0.19)):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.resolution_x, sc.render.resolution_y = 720, 960
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'AgX'
    sc.view_settings.look = 'AgX - Medium High Contrast'
    if sc.world is None:
        sc.world = bpy.data.worlds.new("World")
    w = sc.world
    w.use_nodes = True
    bgn = w.node_tree.nodes.get('Background')
    bgn.inputs[0].default_value = (*bg, 1)
    bgn.inputs[1].default_value = 0.6

    def area(name, loc, energy, size, color=(1, 1, 1)):
        ld = bpy.data.lights.new(name, 'AREA')
        ld.energy = energy; ld.size = size; ld.color = color
        lo = bpy.data.objects.new(name, ld); link(lo)
        lo.location = loc
        d = Vector((0, 0, target_height * 0.6)) - Vector(loc)
        lo.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
        return lo
    area("Key", (-1.6, -2.6, 2.6), 420, 1.6, (1.0, 0.96, 0.9))
    area("Fill", (2.2, -1.8, 1.4), 120, 2.0, (0.85, 0.9, 1.0))
    area("Rim", (0.6, 2.4, 2.4), 260, 1.2)
    cam_d = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_d); link(cam)
    sc.camera = cam
    return cam


def render_views(cam, path_base, height, views=(("front", 0), ("three_quarter", 35), ("side", 90)), lens=50, focus=None,
                 dist=None):
    sc = bpy.context.scene
    cam.data.lens = lens
    focus = focus or Vector((0, 0, height * 0.52))
    dist = dist or height * 2.15
    paths = []
    for name, yaw in views:
        a = math.radians(yaw)
        cam.location = focus + Vector((math.sin(a) * dist, -math.cos(a) * dist, 0.05))
        cam.rotation_euler = (focus - cam.location).to_track_quat('-Z', 'Y').to_euler()
        p = f"{path_base}_{name}.png"
        sc.render.filepath = p
        bpy.ops.render.render(write_still=True)
        paths.append(p)
    return paths


def contact_sheet(paths, out):
    imgs = []
    for p in paths:
        im = bpy.data.images.load(p)
        w, h = im.size
        a = np.array(im.pixels[:], np.float32).reshape(h, w, 4)
        imgs.append(a)
        bpy.data.images.remove(im)
    h = max(i.shape[0] for i in imgs)
    sheet = np.concatenate([np.pad(i, ((0, h - i.shape[0]), (0, 0), (0, 0))) for i in imgs], axis=1)
    save_png(sheet[..., :3], out)
