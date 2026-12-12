"""
NIGHT SHIFT - station hero props, modelled in Blender (bevelled hard-surface parts, lathed spouts and knobs,
curve-swept hoses and cables), exported as FBX + material manifest for PropAssets.cs.

Run:  blender -b --factory-startup -P build_props.py -- [pump coffee till ...]
Out:  Assets/_Project/Art/Models/Props/<id>.fbx / <id>.json, BlenderSource/props/<id>.blend,
      BlenderSource/previews/prop_<id>.png

Coordinates: Blender metres, Z up, the prop's FRONT faces -Y (Unity +Z after export). U(x, y, z) converts a Unity
local position (x right, y up, z forward) to Blender so the Unity builders' text/collider offsets still line up.
"""
import sys, os, math, json
import bpy, bmesh
import numpy as np
from mathutils import Vector, Matrix, Euler

sys.path.append(os.path.dirname(os.path.abspath(__file__)))
from ns_common import *

OUT = os.path.join(ASSETS, "Props")
OUT_TEX = os.path.join(OUT, "Textures")
BLEND = os.path.join(SOURCE, "props")


def U(x, y, z):
    return Vector((-x, -z, y))


# ----------------------------------------------------------------------------------------- manifest + materials

class Prop:
    def __init__(self, pid):
        self.id = pid
        self.parts = []
        self.manifest = {"id": pid, "materials": {}}

    def M(self, name, color, rough=0.5, metal=0.0, normal=None, emission=None):
        full = f"{self.id}_{name}"
        m = material(full, color, rough, metal=metal, normal=normal, emission=emission)
        rel = lambda p: os.path.relpath(p, PROJECT).replace("\\", "/") if p else None
        self.manifest["materials"][full] = dict(color=list(color[:3]), smoothness=round(1 - rough, 3), metallic=metal,
                                                albedo=None, normal=rel(normal),
                                                emission=list(emission[:3]) if emission else None)
        return m

    def add(self, ob, mat):
        assign(ob, mat)
        self.parts.append(ob)
        return ob


def grain_normal():
    """Fine orange-peel / brushed grain shared by painted and plastic parts (tileable)."""
    p = os.path.join(OUT_TEX, "Prop_Grain_Normal.png")
    rng = np.random.default_rng(11)
    h = fbm(512, 48, 3, rng) * 0.6 + fbm(512, 8, 2, rng) * 0.4
    save_png(normal_from_height(h * 0.05, 3.0), p)
    p2 = os.path.join(OUT_TEX, "Prop_Brushed_Normal.png")
    h2 = fbm(512, 6, 2, rng, aspect=(1, 64))
    save_png(normal_from_height(h2 * 0.04, 3.0), p2)
    return p, p2


# ----------------------------------------------------------------------------------------- modelling helpers

def _finish(name, bm, bevel=0.0, segs=2, coll=None):
    ob = obj_from_bmesh(name, bm, coll)
    if bevel > 0:
        m = ob.modifiers.new("Bevel", 'BEVEL')
        m.width = bevel
        m.segments = segs
        m.limit_method = 'ANGLE'
        m.angle_limit = math.radians(40)
        m.miter_outer = 'MITER_ARC'
        apply_modifiers(ob)
    return ob


def box(name, c, size, bevel=0.0, segs=2, rot=None):
    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=1.0)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    if rot:
        bmesh.ops.rotate(bm, cent=Vector(), matrix=Euler([math.radians(a) for a in rot]).to_matrix(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    return _finish(name, bm, min(bevel, min(size) * 0.45), segs)


def lathe(name, c, prof, segs=24, rot=None, cap_bottom=True, cap_top=True):
    """prof: [(r, z), ...] bottom to top around the local Z axis; r == 0 closes to a point."""
    bm = bmesh.new()
    rings = []
    for r, z in prof:
        if r <= 1e-6:
            rings.append([bm.verts.new((0, 0, z))])
        else:
            rings.append([bm.verts.new((r * math.cos(2 * math.pi * i / segs), r * math.sin(2 * math.pi * i / segs), z))
                          for i in range(segs)])
    for a, b in zip(rings, rings[1:]):
        if len(a) == 1 and len(b) == 1:
            continue
        for i in range(segs):
            j = (i + 1) % segs
            if len(a) == 1:
                bm.faces.new((a[0], b[i], b[j]))
            elif len(b) == 1:
                bm.faces.new((a[i], b[0], a[j]))
            else:
                bm.faces.new((a[i], b[i], b[j], a[j]))
    if cap_bottom and len(rings[0]) > 1:
        bm.faces.new(list(reversed(rings[0])))
    if cap_top and len(rings[-1]) > 1:
        bm.faces.new(rings[-1])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if rot:
        bmesh.ops.rotate(bm, cent=Vector(), matrix=Euler([math.radians(a) for a in rot]).to_matrix(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    return _finish(name, bm)


def cyl(name, c, r, h, segs=24, rot=None, bevel=0.0):
    """Cylinder centred on c along local Z (rot to lay it down)."""
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=True, cap_tris=False, segments=segs, radius1=r, radius2=r, depth=h)
    if rot:
        bmesh.ops.rotate(bm, cent=Vector(), matrix=Euler([math.radians(a) for a in rot]).to_matrix(), verts=bm.verts)
    bmesh.ops.translate(bm, vec=Vector(c), verts=bm.verts)
    return _finish(name, bm, min(bevel, r * 0.4), 2)


def tube(name, pts, r, res=6, sides=10):
    """Curve-swept tube (hoses, cables) through pts with automatic Bezier handles."""
    cu = bpy.data.curves.new(name, 'CURVE')
    cu.dimensions = '3D'
    cu.resolution_u = res
    cu.bevel_depth = r
    cu.bevel_resolution = max(1, sides // 4)
    cu.use_fill_caps = True
    sp = cu.splines.new('BEZIER')
    sp.bezier_points.add(len(pts) - 1)
    for bp, p in zip(sp.bezier_points, pts):
        bp.co = Vector(p)
        bp.handle_left_type = bp.handle_right_type = 'AUTO'
    tmp = bpy.data.objects.new(name + "_c", cu)
    link(tmp)
    deps = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(tmp.evaluated_get(deps), depsgraph=deps)
    bpy.data.objects.remove(tmp)
    bpy.data.curves.remove(cu)
    ob = bpy.data.objects.new(name, me)
    return link(ob)


def finish_prop(P, shade_angle=34):
    ob = join(P.parts, P.id)
    set_active(ob)
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(shade_angle), keep_sharp_edges=True)
    bm = bm_from_obj(ob)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-5)
    bm.to_mesh(ob.data); bm.free()
    uv_smart(ob, 0.35)
    tris = sum(len(p.vertices) - 2 for p in ob.data.polygons)
    P.manifest["triangles"] = tris
    bb = [ob.matrix_world @ Vector(c) for c in ob.bound_box]
    P.manifest["size"] = [round(max(v[i] for v in bb) - min(v[i] for v in bb), 3) for i in range(3)]
    export_fbx(os.path.join(OUT, f"{P.id}.fbx"), [ob])
    with open(os.path.join(OUT, f"{P.id}.json"), "w") as f:
        json.dump(P.manifest, f, indent=1)
    ensure_dir(BLEND)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, f"{P.id}.blend"))
    print(f"[prop] {P.id}: {tris} triangles, {len(P.manifest['materials'])} materials, size {P.manifest['size']}")
    return ob


def preview(ob, pid, height, views=(("front", 0), ("three_quarter", 40), ("side", 90)), lens=50, dist=None):
    cam = preview_setup(height)
    paths = render_views(cam, os.path.join(PREVIEWS, f"_prop_{pid}"), height, views=views, lens=lens,
                         focus=Vector((0, 0, height * 0.5)), dist=dist or max(height, 0.6) * 2.3)
    contact_sheet(paths, os.path.join(PREVIEWS, f"prop_{pid}.png"))
    for p in paths:
        try: os.remove(p)
        except OSError: pass


# ----------------------------------------------------------------------------------------- fuel pump

def build_pump(GRAIN, BRUSHED):
    """Origin on the island top. Display faces on +-X, payment terminals on both ends (+-Y)."""
    P = Prop("FuelPump")
    body = P.M("Body", (0.78, 0.79, 0.78), 0.42, 0.15, GRAIN)
    dark = P.M("Dark", (0.022, 0.023, 0.025), 0.6, 0.0, GRAIN)
    black = P.M("Black", (0.006, 0.006, 0.007), 0.5)
    green = P.M("Brand", (0.012, 0.13, 0.05), 0.4, 0.0, GRAIN, emission=(0.002, 0.04, 0.015))
    steel = P.M("Steel", (0.6, 0.6, 0.58), 0.35, 1.0, BRUSHED)
    rubber = P.M("Hose", (0.012, 0.012, 0.013), 0.75)
    screen = P.M("Screen", (0.01, 0.025, 0.012), 0.1, 0.0, None, emission=(0.04, 0.3, 0.08))
    keypad = P.M("Terminal", (0.012, 0.03, 0.045), 0.1, 0.0, None, emission=(0.02, 0.06, 0.1))
    grades = [P.M("Grade95", (0.01, 0.3, 0.06), 0.4), P.M("Grade98", (0.015, 0.07, 0.48), 0.4),
              P.M("GradeD", (0.012, 0.012, 0.012), 0.4)]
    A = P.add

    A(box("plinth", (0, 0, 0.05), (0.68, 1.18, 0.10), 0.02), dark)
    A(box("cabinet", (0, 0, 0.52), (0.54, 1.04, 0.84), 0.03, 3), body)
    A(box("waist", (0, 0, 0.955), (0.57, 1.07, 0.05), 0.012), green)
    A(box("head", (0, 0, 1.17), (0.60, 1.10, 0.38), 0.04, 3), body)
    A(box("header", (0, 0, 1.49), (0.64, 1.14, 0.24), 0.03, 3), green)
    A(box("cap", (0, 0, 1.625), (0.60, 1.10, 0.03), 0.012), body)
    # header light strip under the brand band
    A(box("headerlip", (0, 0, 1.365), (0.655, 1.155, 0.015), 0.006), black)

    for s in (-1, 1):
        # service door: slightly proud panel with a shadow gap, louvres, lock barrel
        A(box(f"door{s}", (s * 0.272, -0.02, 0.48), (0.012, 0.86, 0.62), 0.004), body)
        A(box(f"doorgap{s}", (s * 0.2705, -0.02, 0.48), (0.006, 0.875, 0.635), 0.0), black)
        for i in range(6):
            A(box(f"louvre{s}{i}", (s * 0.279, -0.02, 0.22 + i * 0.024), (0.006, 0.52, 0.010), 0.002, rot=(0, s * 25, 0)), dark)
        A(lathe(f"lock{s}", (s * 0.278, -0.38, 0.7), [(0.014, 0), (0.014, 0.006), (0.009, 0.01), (0, 0.011)], 16,
                rot=(0, s * 90, 0)), steel)
        # display: bezel, glass screen, two small price windows
        A(box(f"bezel{s}", (s * 0.302, 0, 1.16), (0.018, 0.5, 0.3), 0.008, 3), dark)
        A(box(f"screen{s}", (s * 0.311, 0, 1.16), (0.004, 0.44, 0.24), 0.0), screen)
        for k in range(3):
            y = 0.3 - k * 0.3     # Unity z = -0.3 + k*0.3  ->  Blender y = 0.3 - k*0.3
            g = grades[k]
            A(box(f"btn{s}{k}", (s * 0.276, y, 0.87), (0.02, 0.16, 0.05), 0.008), g)
            # nozzle holster (cup) and the nozzle resting in it
            A(box(f"holster{s}{k}", (s * 0.30, y, 0.70), (0.07, 0.085, 0.14), 0.016, 3), dark)
            A(box(f"holsterlip{s}{k}", (s * 0.334, y, 0.765), (0.012, 0.09, 0.014), 0.004), steel)
            tilt = (0, s * 14, 0)
            A(box(f"grip{s}{k}", (s * 0.352, y, 0.76), (0.042, 0.05, 0.16), 0.017, 3, rot=tilt), g)
            A(box(f"collar{s}{k}", (s * 0.338, y, 0.685), (0.05, 0.055, 0.02), 0.006, 2, rot=tilt), black)
            A(tube(f"guard{s}{k}", [(s * 0.335, y, 0.69), (s * 0.385, y, 0.665), (s * 0.392, y, 0.72)], 0.006, 4, 8), steel)
            A(tube(f"spout{s}{k}", [(s * 0.345, y, 0.685), (s * 0.33, y, 0.64), (s * 0.322, y, 0.60)], 0.011, 4, 10), steel)
            # hose: out of the head, sagging below the holster, up into the grip
            A(tube(f"hose{s}{k}", [(s * 0.29, y * 0.85, 1.0), (s * 0.40, y, 0.97), (s * 0.56, y - 0.04, 0.6),
                                   (s * 0.50, y - 0.02, 0.3), (s * 0.41, y, 0.52), (s * 0.365, y, 0.84)], 0.014, 8, 10), rubber)
            A(cyl(f"swivel{s}{k}", (s * 0.295, y * 0.85, 1.0), 0.02, 0.03, 16, rot=(0, 90, 0), bevel=0.004), steel)

    # payment terminals on both ends
    for e in (-1, 1):
        yf = e * 0.55
        A(box(f"term{e}", (0, yf + e * 0.012, 1.12), (0.26, 0.025, 0.22), 0.01, 3), dark)
        A(box(f"termscr{e}", (0, yf + e * 0.026, 1.19), (0.13, 0.004, 0.05), 0.0), keypad)
        for row in range(4):
            for c in range(3):
                A(box(f"key{e}{row}{c}", (-0.04 + c * 0.04, yf + e * 0.028, 1.145 - row * 0.026), (0.03, 0.008, 0.019), 0.003), steel)
        A(box(f"slot{e}", (-0.095 * e, yf + e * 0.027, 1.10), (0.012, 0.004, 0.09), 0.0), black)
        A(box(f"num{e}", (0, yf + e * 0.021, 1.49), (0.3, 0.004, 0.2), 0.0), green)
    return P


# ----------------------------------------------------------------------------------------- coffee machine

def build_coffee(GRAIN, BRUSHED):
    """Bean-to-cup machine. Origin at the bottom centre, front (-Y) = Unity +Z (labels at z 0.25)."""
    P = Prop("CoffeeMachine")
    shell = P.M("Shell", (0.012, 0.012, 0.013), 0.35, 0.0, GRAIN)
    recess = P.M("Recess", (0.004, 0.004, 0.004), 0.7)
    steel = P.M("Steel", (0.62, 0.62, 0.6), 0.3, 1.0, BRUSHED)
    smoke = P.M("Smoke", (0.025, 0.02, 0.016), 0.06)
    beans = P.M("Beans", (0.05, 0.018, 0.007), 0.55, 0.0, GRAIN)
    disp = P.M("Display", (0.005, 0.015, 0.03), 0.1, 0.0, None, emission=(0.02, 0.1, 0.25))
    btn = P.M("Button", (0.3, 0.31, 0.32), 0.35, 0.6)
    A = P.add

    A(box("base", U(0, 0.06, 0), (0.46, 0.48, 0.12), 0.02, 3), shell)
    A(box("upper", U(0, 0.48, 0), (0.46, 0.48, 0.48), 0.03, 3), shell)
    A(box("column", U(0, 0.18, -0.09), (0.46, 0.30, 0.26), 0.01), shell)
    for s in (-1, 1):
        A(box(f"cheek{s}", U(s * 0.205, 0.18, 0.12), (0.05, 0.24, 0.26), 0.012, 3), shell)
        for i in range(5):
            A(box(f"vent{s}{i}", U(s * 0.231, 0.52 + i * 0.026, -0.05), (0.004, 0.24, 0.009), 0.0), recess)
    A(box("cupwall", U(0, 0.18, 0.062), (0.36, 0.004, 0.24), 0.0), recess)
    A(box("fascia", U(0, 0.49, 0.243), (0.42, 0.012, 0.42), 0.008, 3), steel)
    A(box("dispbezel", U(0, 0.62, 0.251), (0.22, 0.006, 0.09), 0.004), recess)
    A(box("display", U(0, 0.62, 0.2545), (0.19, 0.002, 0.065), 0.0), disp)
    for r in range(2):
        for c in range(3):
            A(lathe(f"btn{r}{c}", U(-0.11 + c * 0.11, 0.5 - r * 0.075, 0.249), [(0.017, 0), (0.017, 0.005), (0.014, 0.009), (0, 0.0095)],
                    20, rot=(90, 0, 0)), btn)
    A(box("outlet", U(0, 0.226, 0.15), (0.11, 0.07, 0.03), 0.01, 3), steel)
    for s in (-1, 1):
        A(lathe(f"spout{s}", U(s * 0.022, 0.178, 0.15), [(0, 0), (0.005, 0), (0.009, 0.008), (0.008, 0.02)], 16, cap_bottom=False), steel)
    A(box("tray", U(0, 0.135, 0.165), (0.33, 0.17, 0.03), 0.008, 2), steel)
    for i in range(9):
        A(box(f"grid{i}", U(-0.14 + i * 0.035, 0.1505, 0.165), (0.012, 0.14, 0.003), 0.0), recess)
    A(box("beans", U(0, 0.77, -0.06), (0.26, 0.22, 0.08), 0.02, 3), beans)
    A(box("hopper", U(0, 0.79, -0.06), (0.29, 0.25, 0.13), 0.03, 3), smoke)
    A(box("lid", U(0, 0.865, -0.06), (0.30, 0.26, 0.025), 0.012, 2), shell)
    A(lathe("knob", U(0, 0.877, -0.06), [(0.025, 0), (0.025, 0.008), (0.012, 0.014), (0.012, 0.03), (0, 0.034)], 20), steel)
    A(tube("wand", [U(0.225, 0.34, 0.18), U(0.26, 0.33, 0.2), U(0.27, 0.22, 0.22), U(0.27, 0.15, 0.22)], 0.006, 6, 8), steel)
    A(lathe("wandknob", U(0.225, 0.34, 0.18), [(0.012, 0), (0.012, 0.03), (0, 0.03)], 16, rot=(0, -90, 0)), recess)
    return P


# ----------------------------------------------------------------------------------------- POS till

def build_till(GRAIN, BRUSHED):
    """POS base + tilted staff screen (faces the staff side, Unity -Z) + customer pole display. Origin on the counter."""
    P = Prop("Till")
    dark = P.M("Dark", (0.02, 0.021, 0.023), 0.5, 0.0, GRAIN)
    black = P.M("Black", (0.005, 0.005, 0.006), 0.35)
    steel = P.M("Steel", (0.6, 0.6, 0.58), 0.35, 1.0, BRUSHED)
    glow = P.M("Screen", (0.004, 0.012, 0.008), 0.08, 0.0, None, emission=(0.01, 0.05, 0.025))
    pole = P.M("Pole", (0.004, 0.01, 0.014), 0.08, 0.0, None, emission=(0.01, 0.04, 0.05))
    A = P.add
    A(box("base", U(0, 0.045, 0), (0.42, 0.38, 0.09), 0.018, 3), dark)
    A(box("seam", U(0, 0.06, -0.191), (0.38, 0.002, 0.004), 0.0), black)
    A(lathe("neck", U(0, 0.09, 0.08), [(0.06, 0), (0.06, 0.008), (0.02, 0.014), (0.018, 0.16), (0, 0.16)], 24), steel)
    # screen tilted back towards the staff (Unity rot X -15 about the pivot)
    piv = U(0, 0.3, 0.06)
    for nm, off, size, mat, bev in (("frame", (0, 0, 0), (0.37, 0.26, 0.03), black, 0.012),
                                    ("back", (0, -0.01, 0.025), (0.2, 0.14, 0.03), black, 0.015),
                                    ("glass", (0, 0.005, -0.0155), (0.33, 0.21, 0.002), glow, 0.0)):
        o = box(nm, U(*off), (size[0], size[2], size[1]), bev, 3)
        o.matrix_world = Matrix.Translation(piv) @ Matrix.Rotation(math.radians(-15), 4, 'X')
        apply_modifiers(o)
        o.data.transform(o.matrix_world); o.matrix_world = Matrix()
        A(o, mat)
    A(lathe("pole", U(-0.3, 0, 0.25), [(0.06, 0), (0.06, 0.01), (0.015, 0.016), (0.015, 0.4), (0, 0.4)], 20), dark)
    A(box("poledisp", U(-0.3, 0.45, 0.25), (0.3, 0.05, 0.11), 0.016, 3), black)
    A(box("polescr", U(-0.3, 0.45, 0.2755), (0.26, 0.002, 0.07), 0.0), pole)
    A(tube("cable", [U(0.0, 0.02, -0.19), U(0.05, 0.0, -0.26), U(0.15, 0.005, -0.3)], 0.004, 6, 8), black)
    return P


# ----------------------------------------------------------------------------------------- scooter (rideable)

SC = dict(r_wheel=0.24, yf=-0.66, yr=0.60, rake=24.0)   # wheel radius, front/rear axle y, steering rake (deg)


def wheel_parts(P, name, y, tyre, rim, hub):
    r = SC['r_wheel']
    parts = []
    # tyre: lathed cross-section around the axle (local Z), turned so the axle lies along X
    prof = [(0.150, -0.050), (0.185, -0.058), (0.222, -0.052), (r, -0.028), (r + 0.004, 0.0), (r, 0.028),
            (0.222, 0.052), (0.185, 0.058), (0.150, 0.050)]
    parts.append((lathe(f"{name}_tyre", (0, y, r), prof, 36, rot=(0, 90, 0), cap_bottom=False, cap_top=False), tyre))
    parts.append((lathe(f"{name}_rim", (0, y, r), [(0.142, -0.05), (0.152, -0.044), (0.152, 0.044), (0.142, 0.05)], 36, rot=(0, 90, 0), cap_bottom=False, cap_top=False), rim))
    parts.append((cyl(f"{name}_hub", (0, y, r), 0.05, 0.11, 20, rot=(0, 90, 0), bevel=0.01), hub))
    for k in range(5):     # spokes of the cast rim
        a = k * 2 * math.pi / 5
        parts.append((box(f"{name}_spoke{k}", (0, y + math.cos(a) * 0.1, r + math.sin(a) * 0.1), (0.03, 0.03, 0.105), 0.008,
                          rot=(math.degrees(a) - 90, 0, 0)), rim))
    return parts


def build_scooter(GRAIN, BRUSHED):
    """Step-through 50cc scooter (original design). Separate objects: Body, Steer (bars, fork, front guard),
    WheelF, WheelR. Front faces -Y; in Unity: front +Z, wheels at z = +0.66 / -0.60, axle height 0.24."""
    P = Prop("Scooter")
    paint = P.M("Paint", (0.05, 0.16, 0.17), 0.32, 0.25, GRAIN)
    cream = P.M("Cream", (0.62, 0.57, 0.46), 0.45, 0.0, GRAIN)
    black = P.M("Black", (0.012, 0.012, 0.013), 0.55, 0.0, GRAIN)
    seat = P.M("Seat", (0.03, 0.022, 0.018), 0.62, 0.0, GRAIN)
    chrome = P.M("Chrome", (0.75, 0.75, 0.74), 0.12, 1.0)
    alu = P.M("Alu", (0.55, 0.55, 0.55), 0.3, 1.0, BRUSHED)
    tyre = P.M("Tyre", (0.015, 0.015, 0.016), 0.8)
    glass = P.M("Headlight", (0.8, 0.8, 0.75), 0.05, 0.0, None, emission=(0.9, 0.85, 0.7))
    red = P.M("TailLight", (0.35, 0.01, 0.01), 0.1, 0.0, None, emission=(0.5, 0.0, 0.0))
    amber = P.M("Indicator", (0.6, 0.3, 0.02), 0.15)
    plate = P.M("Plate", (0.85, 0.85, 0.82), 0.4)
    groups = {"Body": [], "Steer": [], "WheelF": [], "WheelR": []}

    def G(g, ob, m):
        assign(ob, m)
        groups[g].append(ob)
        return ob

    yf, yr, r = SC['yf'], SC['yr'], SC['r_wheel']
    rake = math.radians(SC['rake'])
    # ---- body
    G("Body", box("floor", (0, -0.10, 0.27), (0.34, 0.62, 0.06), 0.02, 3), black)
    G("Body", box("tunnel", (0, -0.12, 0.31), (0.16, 0.5, 0.06), 0.03, 3), paint)
    # leg shield: tall curved apron in front of the knees (two tilted bevelled panels)
    G("Body", box("apron", (0, -0.44, 0.62), (0.40, 0.06, 0.62), 0.03, 4, rot=(-14, 0, 0)), paint)
    G("Body", box("apron_in", (0, -0.40, 0.60), (0.34, 0.03, 0.54), 0.012, 2, rot=(-14, 0, 0)), cream)
    # rear body: engine cover and side panels, rounded, tapering to the tail
    G("Body", box("rear_body", (0, 0.40, 0.54), (0.40, 0.64, 0.40), 0.14, 6), paint)
    G("Body", box("panel_seam", (0, 0.40, 0.52), (0.405, 0.50, 0.006), 0.0), black)
    G("Body", box("tail", (0, 0.72, 0.62), (0.22, 0.20, 0.14), 0.06, 4, rot=(12, 0, 0)), paint)
    G("Body", box("grab", (0, 0.66, 0.80), (0.26, 0.10, 0.025), 0.01, 2), alu)
    G("Body", box("seat", (0, 0.28, 0.79), (0.31, 0.66, 0.11), 0.05, 5), seat)
    G("Body", box("seatbase", (0, 0.28, 0.725), (0.32, 0.64, 0.03), 0.01, 2), black)
    G("Body", box("rearguard", (0, yr + 0.02, r + 0.22), (0.16, 0.36, 0.04), 0.02, 3, rot=(-8, 0, 0)), black)
    G("Body", box("taillight", (0, 0.83, 0.62), (0.14, 0.02, 0.05), 0.012, 2), red)
    G("Body", box("plate", (0, 0.86, 0.50), (0.16, 0.008, 0.11), 0.004), plate)
    for s in (-1, 1):
        G("Body", box(f"rind{s}", (s * 0.11, 0.82, 0.63), (0.04, 0.02, 0.03), 0.008), amber)
    # engine / swing arm, exhaust on the right (Blender -X = rider's right when facing -Y)
    G("Body", box("swingarm", (0.12, yr - 0.12, r + 0.04), (0.08, 0.42, 0.14), 0.035, 3), alu)
    G("Body", tube("exhaust", [(-0.13, 0.25, 0.30), (-0.16, 0.45, 0.27), (-0.16, 0.72, 0.30)], 0.035, 8, 12), chrome)
    G("Body", lathe("muffler_tip", (-0.16, 0.74, 0.30), [(0.03, 0), (0.035, 0.01), (0.0, 0.012)], 16, rot=(-90, 0, 0)), black)
    G("Body", tube("stand", [(0.1, 0.05, 0.25), (0.15, 0.08, 0.12), (0.17, 0.10, 0.01)], 0.012, 4, 8), black)
    # ---- steering assembly (turns about the rake axis through the head tube)
    top = Vector((0, -0.50, 1.04))
    axis = Vector((0, -math.sin(rake), -math.cos(rake)))     # pointing down and forward
    bottom = top + axis * ((top.z - r) / math.cos(rake))
    G("Steer", tube("column", [tuple(top), tuple(top + axis * 0.35)], 0.03, 2, 12), black)
    for s in (-1, 1):
        G("Steer", tube(f"fork{s}", [tuple(top + axis * 0.32 + Vector((s * 0.07, 0, 0))), tuple(Vector((s * 0.07, yf, r)))], 0.018, 3, 10), alu)
    G("Steer", box("headset", tuple(top + Vector((0, -0.01, 0.02))), (0.26, 0.20, 0.13), 0.05, 4), paint)
    G("Steer", box("headlight", tuple(top + Vector((0, -0.11, 0.0))), (0.13, 0.02, 0.09), 0.03, 3), glass)
    G("Steer", box("gauge", tuple(top + Vector((0, 0.07, 0.085))), (0.12, 0.06, 0.02), 0.01, 2), black)
    G("Steer", tube("bar", [(-0.34, top.y + 0.04, top.z + 0.04), (0, top.y + 0.02, top.z + 0.02), (0.34, top.y + 0.04, top.z + 0.04)], 0.012, 6, 10), chrome)
    for s in (-1, 1):
        G("Steer", cyl(f"grip{s}", (s * 0.30, top.y + 0.04, top.z + 0.04), 0.017, 0.11, 16, rot=(0, 90, 0), bevel=0.004), black)
        G("Steer", tube(f"lever{s}", [(s * 0.22, top.y + 0.02, top.z + 0.05), (s * 0.30, top.y - 0.05, top.z + 0.04)], 0.006, 4, 6), alu)
        G("Steer", tube(f"mirrorstalk{s}", [(s * 0.2, top.y + 0.03, top.z + 0.05), (s * 0.25, top.y + 0.05, top.z + 0.2)], 0.006, 4, 6), chrome)
        G("Steer", lathe(f"mirror{s}", (s * 0.26, top.y + 0.05, top.z + 0.24), [(0, -0.008), (0.03, -0.006), (0.034, 0.0), (0.0, 0.005)], 20, rot=(90, 0, 0)), black)
        G("Steer", box(f"find{s}", (s * 0.12, top.y - 0.10, top.z - 0.02), (0.05, 0.03, 0.03), 0.01), amber)
    G("Steer", box("frontguard", (0, yf - 0.02, r + 0.16), (0.15, 0.40, 0.04), 0.02, 3, rot=(10, 0, 0)), paint)
    # ---- wheels
    for ob, m in wheel_parts(P, "wf", yf, tyre, alu, black):
        G("WheelF", ob, m)
    for ob, m in wheel_parts(P, "wr", yr, tyre, alu, black):
        G("WheelR", ob, m)

    objs, tris = [], 0
    for g, parts in groups.items():
        ob = join(parts, f"Scooter_{g}")
        set_active(ob)
        bpy.ops.object.shade_smooth_by_angle(angle=math.radians(34), keep_sharp_edges=True)
        uv_smart(ob, 0.35)
        tris += sum(len(p.vertices) - 2 for p in ob.data.polygons)
        objs.append(ob)
    P.manifest["triangles"] = tris
    # pivots in Unity holder space (x = -bx, y = bz, z = -by)
    U2 = lambda v: [round(-v[0], 4), round(v[2], 4), round(-v[1], 4)]
    P.manifest["pivots"] = {"WheelF": U2((0, yf, r)), "WheelR": U2((0, yr, r)), "SteerTop": U2(tuple(top)),
                            "SteerBottom": U2(tuple(bottom)), "Seat": U2((0, 0.28, 0.85))}
    export_fbx(os.path.join(OUT, "Scooter.fbx"), objs)
    with open(os.path.join(OUT, "Scooter.json"), "w") as f:
        json.dump(P.manifest, f, indent=1)
    ensure_dir(BLEND)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(BLEND, "Scooter.blend"))
    print(f"[prop] Scooter: {tris} triangles, {len(P.manifest['materials'])} materials, pivots {P.manifest['pivots']}")
    return objs


BUILDERS = {"pump": (build_pump, 1.7), "coffee": (build_coffee, 0.9), "till": (build_till, 0.6), "scooter": (build_scooter, 1.2)}


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ids = argv or list(BUILDERS.keys())
    for pid in ids:
        reset()
        GRAIN, BRUSHED = grain_normal()
        fn, h = BUILDERS[pid]
        P = fn(GRAIN, BRUSHED)
        if isinstance(P, Prop):
            ob = finish_prop(P)
            preview(ob, P.id, h)
        else:
            preview(P, "Scooter", h, views=(("side", 90), ("three_quarter", 35), ("front", 0), ("rear_three_quarter", 145)), dist=4.2)
