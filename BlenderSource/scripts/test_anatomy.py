import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ns_common import *
from ns_body import *

reset()
P = dict(height=1.78, skin=(0.86, 0.68, 0.58), hair_color=(0.2, 0.14, 0.1), stubble=0.6, age=0.45, tired=0.6)
J = joints(P)
body = build_body(P, J)
head, eyes, c, hs, L = build_head(P, J)
tex = ensure_dir(os.path.join(SOURCE, "test_tex"))
skin_textures(P, tex, "Test", hs, L)
eye_texture(P, tex, "Test")
uv_cylindrical(head, c, -0.13, 0.13)
mskin = material("Skin", P['skin'], 0.55, albedo=f"{tex}/Test_Face_Albedo.png", normal=f"{tex}/Test_Face_Normal.png", sss=0.2)
mlash = material("Lash", (0.05, 0.03, 0.03), 0.6)
head.data.materials.clear(); head.data.materials.append(mskin); head.data.materials.append(mlash)
assign(body, material("Body", P['skin'], 0.55, sss=0.2))
lids = eyes.pop()
lids.data.materials.clear(); lids.data.materials.append(mskin); lids.data.materials.append(mlash)
uv_cylindrical(lids, c, -0.13, 0.13)
for e in eyes:
    assign(e, material("Eye", (1, 1, 1), 0.15, albedo=f"{tex}/Test_Eye_Albedo.png"))
dg = bpy.context.evaluated_depsgraph_get()
for dz in (0.0, 0.004, -0.004, 0.008):
    o = c + Vector((L['eye'].x, -0.5, L['eye'].z + dz))
    hit, loc, nrm, fi, ob, mx = bpy.context.scene.ray_cast(dg, o, Vector((0, 1, 0)))
    print("RAY", dz, hit, ob.name if ob else None, tuple(round(x, 4) for x in loc))
print("EYEC", tuple(c + L['eye']))
print("BODY verts", len(body.data.vertices), "HEAD verts", len(head.data.vertices))
cam = preview_setup(1.78)
out = ensure_dir(PREVIEWS)
p = render_views(cam, f"{out}/test_body", 1.78)
p2 = render_views(cam, f"{out}/test_face", 1.78, views=(("front", 0), ("three_quarter", 35), ("side", 90)), lens=85,
                  focus=Vector((0, 0, c.z - 0.01)), dist=0.75)
contact_sheet(p, f"{out}/test_body_sheet.png")
contact_sheet(p2, f"{out}/test_face_sheet.png")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE, "test_anatomy.blend"))
