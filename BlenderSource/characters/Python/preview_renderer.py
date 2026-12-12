"""
Preview renders: neutral studio light on a mid-grey backdrop (nothing is hidden by darkness or fog).
Full body front / three-quarter / side / back, face close-ups, and a sheet with the facial expressions.
"""
import bpy, math, os
from mathutils import Vector
import numpy as np
import nsc_env as env


def studio(height):
    sc = bpy.context.scene
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'Standard'
    sc.view_settings.look = 'None'
    sc.view_settings.exposure = 0.0
    w = sc.world or bpy.data.worlds.new("World")
    sc.world = w
    w.use_nodes = True
    bg = w.node_tree.nodes.get('Background')
    bg.inputs[0].default_value = (0.21, 0.21, 0.22, 1)
    bg.inputs[1].default_value = 0.55
    for n in ("PV_Key", "PV_Fill", "PV_Rim", "PV_Cam", "PV_Floor"):
        o = bpy.data.objects.get(n)
        if o:
            bpy.data.objects.remove(o)

    def area(name, loc, energy, size, color=(1, 1, 1)):
        ld = bpy.data.lights.new(name, 'AREA')
        ld.energy, ld.size, ld.color = energy, size, color
        lo = bpy.data.objects.new(name, ld)
        sc.collection.objects.link(lo)
        lo.location = loc
        lo.rotation_euler = (Vector((0, 0, height * 0.62)) - Vector(loc)).to_track_quat('-Z', 'Y').to_euler()
    area("PV_Key", (-1.7, -2.6, 2.5), 150, 2.2, (1.0, 0.97, 0.93))
    area("PV_Fill", (2.3, -2.0, 1.3), 55, 2.6, (0.9, 0.94, 1.0))
    area("PV_Rim", (0.8, 2.5, 2.5), 90, 1.4)
    me = bpy.data.meshes.new("PV_Floor")
    me.from_pydata([(-60, -60, 0), (60, -60, 0), (60, 60, 0), (-60, 60, 0)], [], [(0, 1, 2, 3)])
    fl = bpy.data.objects.new("PV_Floor", me)
    sc.collection.objects.link(fl)
    m = bpy.data.materials.new("PV_Floor")
    m.diffuse_color = (0.2, 0.2, 0.21, 1)
    m.use_nodes = True
    m.node_tree.nodes["Principled BSDF"].inputs["Base Color"].default_value = (0.2, 0.2, 0.21, 1)
    m.node_tree.nodes["Principled BSDF"].inputs["Roughness"].default_value = 0.9
    me.materials.append(m)
    cd = bpy.data.cameras.new("PV_Cam")
    cam = bpy.data.objects.new("PV_Cam", cd)
    sc.collection.objects.link(cam)
    sc.camera = cam
    return cam


def shot(cam, path, focus, dist, yaw, lens, res=(720, 1080), lift=0.0):
    sc = bpy.context.scene
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    cam.data.lens = lens
    a = math.radians(yaw)
    cam.location = Vector(focus) + Vector((math.sin(a) * dist, -math.cos(a) * dist, lift))
    cam.rotation_euler = (Vector(focus) - cam.location).to_track_quat('-Z', 'Y').to_euler()
    sc.render.image_settings.file_format = 'PNG'
    sc.render.image_settings.color_mode = 'RGB'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)
    return path


def sheet(paths, out, cols=None):
    imgs = []
    for p in paths:
        im = bpy.data.images.load(p, check_existing=False)
        w, h = im.size
        a = np.empty(w * h * 4, np.float32)
        im.pixels.foreach_get(a)
        imgs.append(a.reshape(h, w, 4))
        bpy.data.images.remove(im)
    cols = cols or len(imgs)
    rows = (len(imgs) + cols - 1) // cols
    h, w = imgs[0].shape[:2]
    canvas = np.zeros((rows * h, cols * w, 4), np.float32)
    canvas[..., 3] = 1
    for i, a in enumerate(imgs):
        r, c = i // cols, i % cols
        canvas[(rows - 1 - r) * h:(rows - r) * h, c * w:(c + 1) * w] = a
    o = bpy.data.images.new("sheet", cols * w, rows * h, alpha=False)
    o.pixels.foreach_set(canvas.ravel())
    o.filepath_raw = out
    o.file_format = 'PNG'
    o.save()
    bpy.data.images.remove(o)
    return out


def render_character(cid, rig, body, height, out_dir, expressions=("Friendly", "Tired", "Confused", "Nervous", "Surprised", "Concerned", "Annoyed", "Blink", "MouthOpen")):
    env.ensure_dir(out_dir)
    cam = studio(height)
    head = rig.data.bones["Head"].head_local
    face = (0, head.y - 0.02, head.z + 0.085 * height / 1.75)
    tmp = []
    full = [shot(cam, os.path.join(out_dir, f"_{cid}_b{i}.png"), (0, 0, height * 0.52), height * 2.3, yaw, 60)
            for i, yaw in enumerate((0, 35, 90, 180))]
    sheet(full, os.path.join(out_dir, f"{cid}_body.png"))
    faces = [shot(cam, os.path.join(out_dir, f"_{cid}_f{i}.png"), face, 0.95, yaw, 85, res=(720, 900))
             for i, yaw in enumerate((0, 35, 90))]
    sheet(faces, os.path.join(out_dir, f"{cid}_face.png"))
    tmp += full + faces
    if body.data.shape_keys:
        kb = body.data.shape_keys.key_blocks
        ex = []
        for name in expressions:
            if name not in kb:
                continue
            kb[name].value = 1.0
            ex.append(shot(cam, os.path.join(out_dir, f"_{cid}_e_{name}.png"), face, 0.95, 12, 85, res=(480, 600)))
            kb[name].value = 0.0
        if ex:
            sheet(ex, os.path.join(out_dir, f"{cid}_expressions.png"), cols=5 if len(ex) > 5 else len(ex))
            tmp += ex
    for p in tmp:
        try:
            os.remove(p)
        except OSError:
            pass
    for n in ("PV_Key", "PV_Fill", "PV_Rim", "PV_Cam", "PV_Floor"):
        o = bpy.data.objects.get(n)
        if o:
            bpy.data.objects.remove(o)
