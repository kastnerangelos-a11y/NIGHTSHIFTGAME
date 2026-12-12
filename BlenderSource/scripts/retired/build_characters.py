raise SystemExit('retired: use BlenderSource/Characters/Python/character_generator.py (see retired/README.txt)')
"""
NIGHT SHIFT - builds every character: model -> UV -> textures -> rig -> weights -> .blend + FBX + manifest + previews.

  blender -b --factory-startup -P build_characters.py -- [ids...]

Outputs
  BlenderSource/characters/<id>.blend               editable source
  Assets/_Project/Art/Models/Characters/<id>.fbx    rigged mesh (T pose, humanoid bone names)
  Assets/_Project/Art/Models/Characters/Textures/   albedo + normal maps
  Assets/_Project/Art/Models/Characters/<id>.json   material manifest for the Unity importer
  BlenderSource/previews/<id>_sheet.png             front / three-quarter / side renders
All characters are fictional.
"""
import sys, os, json, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ns_common import *
from ns_body import *
from ns_outfit import *
from ns_rig import *

OUT_FBX = os.path.join(ASSETS, "Characters")
OUT_TEX = os.path.join(OUT_FBX, "Textures")
OUT_BLEND = os.path.join(SOURCE, "characters")

GREEN = (0.07, 0.27, 0.17)

CAST = {
    # ------------------------------------------------------------------ staff
    "sandra": dict(
        P=dict(height=1.66, female=True, age=0.55, skin=(0.87, 0.72, 0.64), hair='bun', hair_color=(0.34, 0.19, 0.12),
               iris=(0.33, 0.37, 0.27), nose_len=0.95, nose_w=0.95, lips=1.0, cheek=1.15, jaw_taper=0.36, tired=0.55,
               brow_thick=0.75, brow_color=(0.28, 0.17, 0.11), flush=0.8, chin=0.9, bust=0.9, build=1.02, eye_size=1.02),
        top=dict(name="Fleece", kind='fleece', color=GREEN, hem=0.91, sleeve=0.97, zip=True, collar='stand', logo=True,
                 nametag=True, offset=0.014, thickness=0.006, pockets=[('hip', 0.10, 0.99, 0.13, 0.1)]),
        pants=dict(name="Trousers", kind='cotton', color=(0.09, 0.09, 0.11), belt=True),
        shoes=dict(kind='leather', color=(0.05, 0.05, 0.05))),
    "marco": dict(
        P=dict(height=1.80, age=0.45, belly=0.45, skin=(0.85, 0.67, 0.56), hair='side_part', hair_color=(0.21, 0.17, 0.14),
               stubble=0.6, beard_color=(0.18, 0.15, 0.13), tired=0.9, nose_len=1.08, nose_w=1.12, jaw=1.15, brow=1.1,
               iris=(0.30, 0.20, 0.11), chin=1.1, cheek=0.95, part=0.42, ears=1.05),
        top=dict(name="Shirt", kind='cotton', color=(0.62, 0.7, 0.8), hem=0.93, sleeve=0.92, collar='shirt', buttons=6,
                 nametag=True, offset=0.009, thickness=0.004, folds=1.2, pockets=[('chest', 0.075, 1.33, 0.1, 0.11)]),
        pants=dict(name="Trousers", kind='wool', color=(0.16, 0.16, 0.18), belt=True),
        shoes=dict(kind='leather', color=(0.06, 0.05, 0.05))),
    # ------------------------------------------------------------------ the man in the green raincoat
    "walter": dict(
        P=dict(height=1.86, age=0.92, skin=(0.78, 0.70, 0.66), hair='bald_fringe', hair_color=(0.78, 0.78, 0.76),
               stubble=0.5, beard_color=(0.74, 0.74, 0.72), tired=0.75, cheek=1.25, lips=0.8, nose_len=1.15, nose_w=1.0,
               ears=1.18, brow=1.3, eye_open=0.82, jaw_taper=0.3, iris=(0.38, 0.42, 0.45), flush=0.5, build=0.94,
               shoulders=1.02, brow_color=(0.7, 0.7, 0.68)),
        top=dict(name="Raincoat", kind='waxed', color=(0.17, 0.25, 0.14), hem=0.93, sleeve=0.99, collar='stand', collar_h=0.06,
                 buttons=6, offset=0.022, thickness=0.007, folds=1.4, flare=1.0,
                 pockets=[('flap', 0.11, 0.99, 0.15, 0.13), ('chest', 0.085, 1.33, 0.11, 0.1)]),
        skirt=dict(skirt_top=0.97, skirt_hem=0.48, offset=0.024, thickness=0.007),
        hood_up=True,
        pants=dict(name="Trousers", kind='wool', color=(0.24, 0.24, 0.25)),
        shoes=dict(kind='rubber', color=(0.08, 0.09, 0.08), boot=True)),
    # ------------------------------------------------------------------ the girl from 2019
    "lea": dict(
        P=dict(height=1.64, female=True, age=0.05, skin=(0.85, 0.78, 0.75), hair='long', hair_color=(0.06, 0.05, 0.045),
               hair_len=0.40, tired=0.85, lips=0.95, iris=(0.16, 0.12, 0.10), eye_open=0.78, jaw_taper=0.38, flush=0.15,
               lip_tint=0.25, build=0.9, bust=0.8, nose_len=0.92, chin=0.9),
        top=dict(name="Hoodie", kind='fleece', color=(0.42, 0.43, 0.44), hem=0.88, sleeve=1.02, hood='down', drawstrings=True,
                 collar='crew', offset=0.016, thickness=0.006, folds=1.3, pockets=[('kangaroo', 0.0, 1.02, 0.24, 0.12)]),
        pants=dict(name="Leggings", kind='cotton', color=(0.11, 0.11, 0.13), offset=0.004, loose=0.0, folds=0.5),
        barefoot=True),
    # ------------------------------------------------------------------ regulars
    "kaelin": dict(
        P=dict(height=1.58, female=True, age=0.88, skin=(0.88, 0.76, 0.70), hair='short', hair_color=(0.82, 0.80, 0.78),
               glasses=True, tired=0.4, cheek=0.9, lips=0.8, nose_tip=1.1, flush=1.25, belly=0.3, iris=(0.4, 0.45, 0.5),
               headwear='beanie', headwear_color=(0.45, 0.15, 0.18), brow_color=(0.7, 0.68, 0.66)),
        top=dict(name="Coat", kind='wool', color=(0.62, 0.55, 0.43), hem=0.93, sleeve=0.98, collar='shirt', buttons=5,
                 offset=0.02, thickness=0.007, pockets=[('hip', 0.1, 0.98, 0.13, 0.12)]),
        skirt=dict(skirt_top=0.97, skirt_hem=0.56, offset=0.022),
        pants=dict(name="Trousers", kind='wool', color=(0.30, 0.28, 0.26)),
        shoes=dict(kind='leather', color=(0.22, 0.14, 0.09))),
    "reto": dict(
        P=dict(height=1.80, age=0.32, skin=(0.84, 0.67, 0.56), hair='short', hair_color=(0.2, 0.15, 0.1), beard='short',
               beard_color=(0.18, 0.13, 0.09), nose_w=1.05, jaw=1.2, brow=1.05, iris=(0.25, 0.3, 0.38), tired=0.45, build=1.05),
        top=dict(name="HiVisJacket", kind='hivis', color=(0.95, 0.42, 0.08), hem=0.92, sleeve=0.98, zip=True, collar='stand',
                 offset=0.018, thickness=0.006, pockets=[('flap', 0.1, 0.99, 0.14, 0.12)],
                 bands=[(1.00, 1.035, 'reflective'), (1.17, 1.205, 'reflective')]),
        pants=dict(name="CargoTrousers", kind='cotton', color=(0.1, 0.12, 0.2), cargo=True, loose=0.8),
        shoes=dict(kind='leather', color=(0.07, 0.07, 0.07), boot=True)),
    "ulrich": dict(
        P=dict(height=1.76, age=0.58, belly=0.6, skin=(0.80, 0.68, 0.60), hair='short', hair_color=(0.36, 0.33, 0.30),
               stubble=0.35, beard_color=(0.4, 0.37, 0.34), nose_len=1.0, nose_tip=1.2, cheek=1.0, chin=0.85, iris=(0.3, 0.25, 0.18),
               headwear='cap', headwear_color=(0.2, 0.21, 0.23), tired=0.6, flush=1.2),
        top=dict(name="Softshell", kind='nylon', color=(0.14, 0.30, 0.26), hem=0.92, sleeve=0.98, zip=True, collar='stand',
                 offset=0.016, pockets=[('hip', 0.1, 0.99, 0.13, 0.1)]),
        pants=dict(name="Jeans", kind='denim', color=(0.18, 0.24, 0.38)),
        shoes=dict(kind='leather', color=(0.3, 0.3, 0.32))),
    "goran": dict(
        P=dict(height=1.84, age=0.42, skin=(0.80, 0.63, 0.50), hair='crop', hair_color=(0.08, 0.06, 0.05), stubble=0.75,
               beard_color=(0.07, 0.06, 0.05), nose_len=1.12, brow=1.25, jaw=1.15, iris=(0.2, 0.14, 0.08), headwear='cap',
               headwear_color=(0.06, 0.06, 0.07), build=1.06, shoulders=1.05),
        top=dict(name="WorkJacket", kind='nylon', color=(0.42, 0.43, 0.44), hem=0.92, sleeve=0.98, zip=True, collar='stand',
                 offset=0.018, pockets=[('chest2', 0.08, 1.32, 0.11, 0.12), ('hip', 0.1, 0.99, 0.13, 0.1)]),
        pants=dict(name="CargoTrousers", kind='cotton', color=(0.16, 0.17, 0.2), cargo=True, loose=0.7),
        shoes=dict(kind='leather', color=(0.12, 0.1, 0.08), boot=True)),
    "jasmin": dict(
        P=dict(height=1.66, female=True, age=0.22, skin=(0.86, 0.72, 0.62), hair='ponytail', hair_color=(0.1, 0.06, 0.04),
               lips=1.1, eye_size=1.05, tired=0.65, iris=(0.22, 0.15, 0.09), lip_tint=0.6, jaw_taper=0.37, nose_len=0.95),
        top=dict(name="Puffer", kind='nylon', color=(0.08, 0.08, 0.09), hem=0.91, sleeve=0.99, zip=True, collar='stand',
                 collar_h=0.06, offset=0.024, puffer=1.0, folds=0.6, thickness=0.007),
        pants=dict(name="Leggings", kind='cotton', color=(0.07, 0.07, 0.08), offset=0.004, loose=0.0, folds=0.4),
        shoes=dict(kind='leather', color=(0.86, 0.86, 0.84))),
    "lorry": dict(
        P=dict(height=1.88, age=0.5, build=1.12, belly=0.75, skin=(0.82, 0.64, 0.52), hair='short', hair_color=(0.25, 0.22, 0.2),
               beard='full', beard_color=(0.27, 0.23, 0.2), headwear='beanie', headwear_color=(0.17, 0.17, 0.18), nose_w=1.15,
               jaw=1.2, brow=1.1, iris=(0.3, 0.32, 0.36), flush=1.3, shoulders=1.06),
        top=dict(name="WorkJacket", kind='nylon', color=(0.2, 0.24, 0.3), hem=0.92, sleeve=0.98, zip=True, collar='stand',
                 offset=0.02, pockets=[('flap', 0.11, 0.99, 0.15, 0.12)]),
        pants=dict(name="Jeans", kind='denim', color=(0.16, 0.2, 0.3), loose=0.6),
        shoes=dict(kind='leather', color=(0.15, 0.1, 0.07), boot=True)),
    # ------------------------------------------------------------------ anonymous customers
    "office": dict(
        P=dict(height=1.78, age=0.38, skin=(0.84, 0.70, 0.62), hair='side_part', hair_color=(0.36, 0.27, 0.18), stubble=0.15,
               glasses=True, nose_len=1.02, nose_w=0.95, jaw=1.0, iris=(0.3, 0.38, 0.45), tired=0.5, part=-0.4),
        top=dict(name="WoolCoat", kind='wool', color=(0.29, 0.30, 0.32), hem=0.93, sleeve=0.98, collar='shirt', buttons=4,
                 offset=0.02, thickness=0.007, pockets=[('flap', 0.1, 0.98, 0.14, 0.04)]),
        skirt=dict(skirt_top=0.97, skirt_hem=0.62, offset=0.022),
        pants=dict(name="Trousers", kind='wool', color=(0.12, 0.12, 0.14)),
        shoes=dict(kind='leather', color=(0.05, 0.04, 0.04))),
    "commuter": dict(
        P=dict(height=1.70, female=True, age=0.3, skin=(0.88, 0.75, 0.68), hair='bob', hair_color=(0.55, 0.42, 0.25),
               tired=0.75, lips=1.0, iris=(0.28, 0.4, 0.33), nose_len=1.0, cheek=1.1),
        top=dict(name="Parka", kind='nylon', color=(0.36, 0.35, 0.24), hem=0.89, sleeve=0.99, zip=True, collar='stand',
                 hood='down', offset=0.02, pockets=[('flap', 0.1, 0.97, 0.14, 0.13)]),
        pants=dict(name="Jeans", kind='denim', color=(0.2, 0.27, 0.42)),
        shoes=dict(kind='leather', color=(0.75, 0.74, 0.72)),
        backpack=(0.12, 0.13, 0.15)),
}


def logo_textures(out_dir):
    N = 256
    y, x = np.mgrid[0:N, 0:N] / (N - 1)
    col = np.ones((N, N, 3)) * np.array([0.07, 0.27, 0.17])
    # Rigiblick mark: two white peaks over a lake line (fictional brand)
    peak1 = (y > 0.25) & (y < 0.25 + 0.55 * (1 - np.abs(x - 0.42) / 0.3))
    peak2 = (y > 0.25) & (y < 0.25 + 0.4 * (1 - np.abs(x - 0.66) / 0.22))
    lake = (y > 0.14) & (y < 0.2) & (x > 0.12) & (x < 0.88)
    m = peak1 | peak2 | lake
    col[m] = (0.92, 0.92, 0.88)
    save_png(col, f"{out_dir}/Rigiblick_Logo.png")
    tag = np.ones((64, 256, 3)) * 0.92
    tag[22:30, 30:200] = 0.25
    tag[36:42, 30:140] = 0.5
    tag[:, :20] = (0.07, 0.27, 0.17)
    save_png(tag, f"{out_dir}/NameTag.png")


SPECIAL = {
    'zip': dict(color=(0.08, 0.08, 0.09), rough=0.35, metal=0.6),
    'button': dict(color=(0.07, 0.06, 0.05), rough=0.4, metal=0.0),
    'reflective': dict(color=(0.75, 0.76, 0.76), rough=0.25, metal=0.0, kind='reflective'),
    'belt': dict(color=(0.08, 0.06, 0.05), rough=0.5, kind='leather'),
    'string': dict(color=(0.85, 0.85, 0.84), rough=0.8),
}


def build_character(cid, spec):
    reset()
    FABRICS.clear()
    P = dict(spec['P'])
    manifest = {"id": cid, "height": P['height'], "materials": {}, "objects": []}
    tex = ensure_dir(OUT_TEX)

    def M(name, color, rough, albedo=None, normal=None, metal=0.0, sss=0.0):
        m = material(name, color, rough, metal=metal, albedo=albedo, normal=normal, sss=sss)
        rel = lambda p: os.path.relpath(p, PROJECT).replace("\\", "/") if p else None
        manifest["materials"][name] = dict(color=list(color[:3]), smoothness=round(1 - rough, 3), metallic=metal,
                                           albedo=rel(albedo), normal=rel(normal))
        return m

    J = joints(P)
    body = build_body(P, J)
    head, eyeparts, c, hs, L = build_head(P, J, cuts=18)
    lids = eyeparts.pop()
    eyes = eyeparts

    hm = hair_mask_fn(P.get('hair', 'short'), hs) if P.get('hair', 'none') != 'none' else None
    skin_textures(P, tex, cid, hs, L, hair_mask=hm, seed=sum(ord(ch) for ch in cid))
    eye_texture(P, tex, cid)
    uv_cylindrical(head, c, -0.13, 0.13)
    uv_cylindrical(lids, c, -0.13, 0.13)
    uv_smart(body, 0.5)
    face = M(f"{cid}_Face", P['skin'], 0.58, f"{tex}/{cid}_Face_Albedo.png", f"{tex}/{cid}_Face_Normal.png", sss=0.15)
    lash = M(f"{cid}_Lash", (0.05, 0.035, 0.03), 0.7)
    skin = M(f"{cid}_Skin", P['skin'], 0.6, f"{tex}/{cid}_Skin_Albedo.png", f"{tex}/{cid}_Skin_Normal.png", sss=0.15)
    head.data.materials.clear(); head.data.materials.append(face)
    lids.data.materials.clear(); lids.data.materials.append(face); lids.data.materials.append(lash)
    lash_set = set(lids.get("lash_faces", []))
    for p in lids.data.polygons:
        p.material_index = 1 if p.index in lash_set else 0
    assign(body, skin)
    eyem = M(f"{cid}_Eye", (1, 1, 1), 0.12, f"{tex}/{cid}_Eye_Albedo.png")
    for e in eyes:
        assign(e, eyem)
    eyes_ob = join(eyes, "Eyes")

    head_objs = []
    head_objs += build_hair(P, head, c, hs, tex, cid)
    head_objs += build_beard(P, head, c, hs, tex, cid)
    head_objs += build_headwear(P, head, c, hs, tex, cid)
    for o in head_objs:
        for m in o.data.materials:
            a = m.node_tree.nodes.get('Image Texture')
            manifest["materials"][m.name] = dict(color=list(m.diffuse_color[:3]), smoothness=0.5, metallic=0.0,
                                                 albedo=None, normal=None)
    # re-register hair/headwear materials with their textures
    for o in head_objs:
        m = o.data.materials[0]
        imgs = [n.image for n in m.node_tree.nodes if n.type == 'TEX_IMAGE' and n.image]
        alb = next((i.filepath_raw for i in imgs if i.colorspace_settings.name != 'Non-Color'), None)
        nrm = next((i.filepath_raw for i in imgs if i.colorspace_settings.name == 'Non-Color'), None)
        bsdf = m.node_tree.nodes.get('Principled BSDF')
        rough = bsdf.inputs['Roughness'].default_value
        M(m.name, tuple(m.diffuse_color[:3]), rough, alb, nrm)
    if P.get('glasses'):
        gl = build_glasses(P, c, hs, L)
        assign(gl, M(f"{cid}_GlassesFrame", (0.04, 0.04, 0.045), 0.3, metal=0.3))
        head_objs.append(gl)

    garments, covers = [], []

    def dress(ob, kind, color, extras):
        a, n, r = fabric(kind, color, tex, cid)
        mat = M(f"{cid}_{ob.name}", color, r, a, n)
        ob.data.materials.clear(); ob.data.materials.append(mat)
        objs = [ob]
        slots = {None: 0}
        for e, what in extras:
            if what in ('seam',):
                m2 = M(f"{cid}_{ob.name}_Seam", tuple(x * 0.72 for x in color), min(1, r + 0.05), a, n)
            elif what == 'logo':
                m2 = M(f"{cid}_Logo", (0.9, 0.9, 0.9), 0.6, f"{tex}/Rigiblick_Logo.png")
                uv_planar_front(e)
            elif what == 'nametag':
                m2 = M(f"{cid}_NameTag", (0.92, 0.92, 0.9), 0.4, f"{tex}/NameTag.png")
                uv_planar_front(e)
            else:
                s = SPECIAL[what]
                if 'kind' in s:
                    a2, n2, r2 = fabric(s['kind'], s['color'], tex, cid)
                    m2 = M(f"{cid}_{what}", s['color'], r2, a2, n2)
                else:
                    m2 = M(f"{cid}_{what}", s['color'], s['rough'], metal=s.get('metal', 0.0))
                if not e.data.uv_layers:
                    uv_smart(e)
            assign(e, m2)
            objs.append(e)
        for o in objs[1:]:
            if not o.data.uv_layers:
                uv_smart(o)
        return join(objs, ob.name) if len(objs) > 1 else ob

    T = spec.get('top')
    if T:
        ob, extras = build_top(P, T, body, J, tex, cid)
        ob = dress(ob, T['kind'], T['color'], extras)
        garments.append(ob); covers.append(ob)
    if spec.get('skirt'):
        S = dict(spec['skirt']); S.setdefault('offset', T.get('offset', 0.02))
        sk = build_skirt(P, S, J, tex, cid)
        sk = dress(sk, T['kind'], T['color'], [])
        sk.name = "CoatSkirt"
        garments.append(sk); covers.append(sk)
    if spec.get('hood_up'):
        hood = build_hood_up(P, head, c, hs, J, tex, cid, T['color'], T['kind'])
        hood = dress(hood, T['kind'], T['color'], [])
        head_objs.append(hood)
    Pn = spec.get('pants')
    if Pn:
        ob, extras = build_pants(P, Pn, body, J, tex, cid)
        ob = dress(ob, Pn['kind'], Pn['color'], extras)
        garments.append(ob); covers.append(ob)
    shoes = None
    if spec.get('shoes'):
        Sh = spec['shoes']
        up, so = build_shoes(P, Sh, J, tex, cid)
        a, n, r = fabric(Sh['kind'], Sh['color'], tex, cid)
        assign(up, M(f"{cid}_Shoes", Sh['color'], r, a, n))
        a2, n2, r2 = fabric('rubber', (0.06, 0.06, 0.06) if Sh['color'][0] < 0.5 else (0.85, 0.85, 0.83), tex, cid)
        assign(so, M(f"{cid}_Soles", (0.06, 0.06, 0.06), r2, a2, n2))
        shoes = join([up, so], "Shoes")
        covers.append(shoes)
    if spec.get('backpack'):
        bp = build_backpack(P, J, spec['backpack'], tex, cid)
        a, n, r = fabric('nylon', spec['backpack'], tex, cid)
        assign(bp, M(f"{cid}_Backpack", spec['backpack'], r, a, n))
        garments.append(bp)

    # ---------------------------------------------------------------- triangle budget (game-ready)
    def tri_count(o):
        return sum(len(p.vertices) - 2 for p in o.data.polygons)

    # (resolution is controlled at the source: shells are thinned before they are solidified)
    for o in head_objs + garments + ([shoes] if shoes else []):
        if tri_count(o) > 16000:
            print(f"[budget] heavy part {o.name}: {tri_count(o)} triangles")

    # ---------------------------------------------------------------- rig + weights
    eye_l = c + Vector((L['eye'].x, L['eye'].y, L['eye'].z))
    eye_r = c + Vector((-L['eye'].x, L['eye'].y, L['eye'].z))
    arm = build_armature(J, P['height'], eye_l, eye_r)
    auto_weights(body, arm)
    for gmt in garments:
        if gmt.name.startswith("CoatSkirt"):
            continue
        if gmt.name.startswith("Backpack"):
            set_weights(gmt, lambda p: {'UpperChest': 0.7, 'Chest': 0.3})
        else:
            transfer_weights(body, gmt)
    for gmt in garments:
        if gmt.name.startswith("CoatSkirt"):
            top_z, hem_z = spec['skirt'].get('skirt_top', 0.97) * P['height'] / 1.78, spec['skirt'].get('skirt_hem', 0.5) * P['height'] / 1.78

            def wsk(p, top_z=top_z, hem_z=hem_z):
                k = smoothstep(top_z, hem_z, p.z) * 0.8
                lft = 1.0 / (1.0 + math.exp(-p.x / 0.035))
                return {'Hips': 1 - k, 'LeftUpperLeg': k * lft, 'RightUpperLeg': k * (1 - lft)}
            set_weights(gmt, wsk)
    neck_z = J['neck_top'][0].z

    def whead(p):
        q = p - c
        k = smoothstep(c.z - 0.06 * hs, c.z - 0.115 * hs, p.z) * smoothstep(-0.03, 0.03, q.y)
        return {'Head': 1 - k, 'Neck': k}
    set_weights(head, whead)
    set_weights(lids, lambda p: {'Head': 1.0})
    set_weights(eyes_ob, lambda p: {'LeftEye': 1.0} if p.x > 0 else {'RightEye': 1.0})
    for o in head_objs:
        if o.name.startswith("HoodUp"):
            def whood(p):
                k = smoothstep(c.z - 0.05, c.z - 0.2, p.z)
                return {'Head': (1 - k), 'Neck': k * 0.6, 'UpperChest': k * 0.4}
            set_weights(o, whood)
        elif o.name.startswith("Hair") and P.get('hair') in ('long', 'ponytail'):
            def whair(p):
                k = smoothstep(c.z - 0.08, c.z - 0.3, p.z)
                return {'Head': 1 - k, 'Neck': k * 0.5, 'UpperChest': k * 0.5}
            set_weights(o, whair)
        else:
            set_weights(o, lambda p: {'Head': 1.0})
    if shoes:
        def wshoe(p):
            side = 'Left' if p.x > 0 else 'Right'
            ball = J['ballL' if p.x > 0 else 'ballR'][0]
            k = smoothstep(ball.y + 0.02, ball.y - 0.03, p.y)
            return {f'{side}Foot': 1 - k, f'{side}Toes': k}
        set_weights(shoes, wshoe)

    if covers:
        delete_covered(body, covers)
    if shoes:
        # the foot is never seen inside a shoe: remove it so nothing pokes through the upper
        top = (0.15 if spec['shoes'].get('boot') else 0.075) * P['height'] / 1.78
        bm = bm_from_obj(body)
        dead = [v for v in bm.verts if v.co.z < top]
        bmesh.ops.delete(bm, geom=dead, context='VERTS')
        bm.to_mesh(body.data); bm.free()
    face_shape_keys(head, c, hs, L)

    meshes = [body, head, lids, eyes_ob] + head_objs + garments + ([shoes] if shoes else [])
    for o in meshes:
        if o.parent != arm:
            bind(o, arm)
        limit_weights(o)
        o.name = f"{cid}_{o.name.split('.')[0]}"
        manifest["objects"].append(o.name)
    arm.name = f"{cid}_Rig"

    # ---------------------------------------------------------------- save, export, preview
    ensure_dir(OUT_BLEND)
    ensure_dir(OUT_FBX)
    tris = sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in meshes)
    manifest["triangles"] = tris
    export_fbx(os.path.join(OUT_FBX, f"{cid}.fbx"), [arm] + meshes, anim=False)
    with open(os.path.join(OUT_FBX, f"{cid}.json"), "w") as f:
        json.dump(manifest, f, indent=1)

    cam = preview_setup(P['height'])
    pose_relaxed(arm)
    out = ensure_dir(PREVIEWS)
    paths = render_views(cam, f"{out}/{cid}", P['height'])
    contact_sheet(paths, f"{out}/{cid}_sheet.png")
    fp = render_views(cam, f"{out}/{cid}_face", P['height'], lens=85, focus=Vector((0, 0, c.z - 0.01)), dist=0.8,
                      views=(("front", 0), ("three_quarter", 35), ("side", 90)))
    contact_sheet(fp, f"{out}/{cid}_face_sheet.png")
    for p in paths + fp:
        try:
            os.remove(p)
        except OSError:
            pass
    clear_pose(arm)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT_BLEND, f"{cid}.blend"))
    print(f"[character] {cid}: {tris} triangles, {len(manifest['materials'])} materials")


def uv_planar_front(ob):
    me = ob.data
    if not me.uv_layers:
        me.uv_layers.new(name="UVMap")
    xs = [v.co.x for v in me.vertices]; zs = [v.co.z for v in me.vertices]
    x0, x1, z0, z1 = min(xs), max(xs), min(zs), max(zs)
    uv = me.uv_layers.active.data
    for p in me.polygons:
        for li in p.loop_indices:
            co = me.vertices[me.loops[li].vertex_index].co
            uv[li].uv = ((co.x - x0) / max(1e-6, x1 - x0), (co.z - z0) / max(1e-6, z1 - z0))


def pose_relaxed(arm):
    pose, off = CLIPS['Idle'][2](0.0)
    arm.animation_data_create()
    act = bpy.data.actions.new("PreviewPose")
    arm.animation_data.action = act
    key_pose(arm, 1, pose, off)
    bpy.context.scene.frame_set(1)


def clear_pose(arm):
    if arm.animation_data:
        a = arm.animation_data.action
        arm.animation_data.action = None
        if a:
            bpy.data.actions.remove(a)
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)


if __name__ == "__main__":
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ids = argv or list(CAST.keys())
    reset()
    logo_textures(ensure_dir(OUT_TEX))
    for cid in ids:
        build_character(cid, CAST[cid])
