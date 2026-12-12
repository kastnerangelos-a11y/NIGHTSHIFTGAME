"""
Clothing.

1. Pack garments: artist-made CC0 MakeHuman clothes, fitted to the individual body by MPFB (which also hides the
   skin underneath), optionally re-dyed.
2. Tailored garments: coats, jackets, vests and fleeces that the packs do not contain (the green raincoat, the station
   uniform, hi-vis). They are cut from MakeHuman's clothing helper surface of the same body - so they fit and carry
   the body's skin weights - then loosened, smoothed, given hems, collars and cuffs, a cylindrical UV layout and a
   painted fabric texture with zips, pockets, seams, reflective bands and the station logo.
"""
import bpy, bmesh, math, os
import numpy as np
from mathutils import Vector
import nsc_env as env
from nsc_env import svc, asset, activate
import material_builder as mb
from ns_common import fbm, value_noise, normal_from_height

TRUNK = {"pelvis", "spine_01", "spine_02", "spine_03", "clavicle_l", "clavicle_r", "neck_01", "head"}
LEGS = {f"{b}_{s}" for b in ("thigh", "calf", "foot", "ball") for s in "lr"}


def arm_bones(s):
    out = {f"upperarm_{s}", f"lowerarm_{s}", f"hand_{s}"}
    for f in ("thumb", "index", "middle", "ring", "pinky"):
        for i in (1, 2, 3):
            out.add(f"{f}_{i:02d}_{s}")
    return out


# ------------------------------------------------------------------------------------------------ pack garments

def add_pack_item(base, cid, item, manifest):
    Human = svc("HumanService")
    kind = item.get("kind", "clothes")
    ob = Human.add_mhclo_asset(asset(kind, item["asset"]), base, asset_type="Clothes" if kind == "clothes" else kind.capitalize(),
                               subdiv_levels=0, material_type="GAMEENGINE")
    part = item.get("part") or item["asset"].split("_")[-1].capitalize()
    ob.name = part
    mb.export_pack_material(ob, cid, part, kind="cloth", rough=item.get("rough", 0.8), metal=item.get("metal", 0.0),
                            dye_color=item.get("dye"), dye_hue=item.get("dye_hue"), dye_contrast=item.get("contrast", 1.0),
                            tint=item.get("tint"), saturation=item.get("saturation", 1.0), brightness=item.get("brightness", 1.0),
                            mode=item.get("mode"), two_sided=item.get("two_sided", False), manifest=manifest)
    return ob


# ------------------------------------------------------------------------------------------------ tailored garments

def _dominant_names(base, rig):
    bones = set(b.name for b in rig.data.bones)
    return {g.index: g.name for g in base.vertex_groups if g.name in bones}


def _dom(v, dl, names):
    best, bw = None, 0.0
    for gi, w in v[dl].items():
        if w > bw and gi in names:
            best, bw = names[gi], w
    return best


def _bone_head(rig, name):
    return rig.matrix_world @ rig.data.bones[name].head_local


def tailor(base, rig, cid, g, manifest):
    """Build one tailored garment. g: dict, see character_registry.GARMENT_DEFAULTS."""
    part = g["part"]
    names = _dominant_names(base, rig)
    bm = bmesh.new()
    bm.from_mesh(base.data)
    dl = bm.verts.layers.deform.verify()
    tg = base.vertex_groups["helper-tights"].index
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if tg not in v[dl]], context='VERTS')

    hips = _bone_head(rig, "pelvis")
    neck = _bone_head(rig, "neck_01")
    crotch = min(_bone_head(rig, "thigh_l").z, _bone_head(rig, "thigh_r").z) - 0.075
    knee = _bone_head(rig, "calf_l").z
    cut_z = max(g.get("hem", crotch + 0.03), crotch + 0.03) if g.get("skirt_to") is not None else g.get("hem", crotch + 0.05)
    if g.get("hem_rel") is not None and g.get("skirt_to") is None:
        cut_z = crotch + g["hem_rel"]
    collar_z = neck.z + g.get("collar_base", 0.012)

    def faces_of(pred):
        return [f for f in bm.faces if sum(1 for v in f.verts if pred(_dom(v, dl, names))) * 2 > len(f.verts)]

    def geom_of(faces):
        vs = {v for f in faces for v in f.verts}
        es = {e for f in faces for e in f.edges}
        return list(vs) + list(es) + list(faces)

    # ---- cuts: hem, collar, sleeves
    not_arm = lambda d: d is not None and d in TRUNK | LEGS
    bmesh.ops.bisect_plane(bm, geom=geom_of(faces_of(not_arm)), plane_co=Vector((0, 0, cut_z)), plane_no=Vector((0, 0, 1)),
                           clear_inner=True, clear_outer=False)
    bmesh.ops.bisect_plane(bm, geom=geom_of(faces_of(not_arm)), plane_co=Vector((0, 0, collar_z)), plane_no=Vector((0, 0, 1)),
                           clear_inner=False, clear_outer=True)
    tagl = bm.verts.layers.int.new("ns_edge")           # 1 = hem loop, 2 = collar loop
    for v in bm.verts:
        if abs(v.co.z - cut_z) < 1e-4:
            v[tagl] = 1
        elif abs(v.co.z - collar_z) < 1e-4:
            v[tagl] = 2
    arms = {}
    for s in "lr":
        sh, ha = _bone_head(rig, f"upperarm_{s}"), _bone_head(rig, f"hand_{s}")
        axis = (ha - sh)
        length = axis.length
        axis.normalize()
        arms[s] = (sh, axis, length)
        ab = arm_bones(s)
        is_arm = lambda d, ab=ab: d in ab
        sleeve = g.get("sleeve", 0.97)
        if sleeve <= 0.0:
            fs = faces_of(is_arm)
            bmesh.ops.delete(bm, geom=fs, context='FACES')
        else:
            bmesh.ops.bisect_plane(bm, geom=geom_of(faces_of(is_arm)), plane_co=sh + axis * (length * sleeve), plane_no=axis,
                                   clear_inner=False, clear_outer=True)
    loose = [v for v in bm.verts if not v.link_faces]
    bmesh.ops.delete(bm, geom=loose, context='VERTS')
    for v in bm.verts:                                   # cut vertices without weights take their neighbours'
        if not any(gi in names for gi in v[dl].keys()):
            acc = {}
            for e in v.link_edges:
                for gi, w in e.other_vert(v)[dl].items():
                    if gi in names:
                        acc[gi] = acc.get(gi, 0.0) + w
            for gi, w in acc.items():
                v[dl][gi] = w / max(1, len(v.link_edges))

    # ---- loosen: offset along the normal, smooth away anatomy, A-line below the waist
    bm.normal_update()
    off = g.get("offset", 0.016)
    arm_off = g.get("arm_offset", off * 0.8)
    for v in bm.verts:
        d = _dom(v, dl, names)
        v.co += v.normal * (arm_off if (d in arm_bones("l") or d in arm_bones("r")) else off)
    boundary = {v for e in bm.edges if e.is_boundary for v in e.verts}
    inner = [v for v in bm.verts if v not in boundary]
    for _ in range(g.get("smooth", 8)):
        bmesh.ops.smooth_vert(bm, verts=inner, factor=0.5, use_axis_x=True, use_axis_y=True, use_axis_z=True)
    bm.normal_update()
    for v in inner:
        v.co += v.normal * g.get("reinflate", 0.004)
    for v in bm.verts:                                   # the cut lines stay level
        if v[tagl] == 1:
            v.co.z = cut_z
        elif v[tagl] == 2:
            v.co.z = collar_z
    waist_z = hips.z + g.get("waist_above_hips", 0.30 if g.get("skirt_to") is not None else 0.14)
    hem_loop = [v for v in bm.verts if v[tagl] == 1]
    if not hem_loop:
        raise RuntimeError(f"tailor {part}: no hem loop at z={cut_z:.3f}")
    cx = sum(v.co.x for v in hem_loop) / max(1, len(hem_loop))
    cy = sum(v.co.y for v in hem_loop) / max(1, len(hem_loop))
    ea = max(abs(v.co.x - cx) for v in hem_loop) + g.get("flare", 0.02)
    eb = max(abs(v.co.y - cy) for v in hem_loop) + g.get("flare", 0.02)
    aline = g.get("a_line", 1.0)

    def ellipse_xy(x, y, a, b):
        th = math.atan2(y - cy, x - cx)
        r = (a * b) / math.sqrt((b * math.cos(th)) ** 2 + (a * math.sin(th)) ** 2)
        return cx + r * math.cos(th), cy + r * math.sin(th), r

    for v in bm.verts:
        d = _dom(v, dl, names)
        if d in TRUNK | LEGS and v.co.z < waist_z:
            t = (waist_z - v.co.z) / max(1e-4, waist_z - cut_z)
            t = t * t * (3 - 2 * t) * aline
            ex, ey, r = ellipse_xy(v.co.x, v.co.y, ea, eb)
            if r > math.hypot(v.co.x - cx, v.co.y - cy):
                v.co.x += (ex - v.co.x) * t
                v.co.y += (ey - v.co.y) * t

    # ---- skirt: extend the hem downwards as a coat
    gi_of = {n: i for i, n in names.items()}
    if g.get("skirt_to") is not None:
        end_z = knee + g["skirt_to"]                      # relative to the knee: negative = below it
        rings = g.get("skirt_rings", 6)
        flare_end = g.get("skirt_flare", 0.05)
        loop_edges = [e for e in bm.edges if e.is_boundary and all(v[tagl] == 1 for v in e.verts)]
        start = {v: (v.co.copy(), dict(v[dl].items())) for e in loop_edges for v in e.verts}
        origin = dict((v, v) for v in start)
        cur = loop_edges
        for k in range(1, rings + 1):
            t = k / rings
            res = bmesh.ops.extrude_edge_only(bm, edges=cur)
            new_v = [x for x in res["geom"] if isinstance(x, bmesh.types.BMVert)]
            cur = [x for x in res["geom"] if isinstance(x, bmesh.types.BMEdge) and x.is_boundary]
            nxt = {}
            for nv in new_v:
                src = min(origin, key=lambda o: (o.co.x - nv.co.x) ** 2 + (o.co.y - nv.co.y) ** 2 + (o.co.z - nv.co.z) ** 2)
                root = origin[src]
                p0, w0 = start[root]
                ex, ey, _ = ellipse_xy(p0.x, p0.y, ea + flare_end * t, eb + flare_end * t)
                nv.co = Vector((ex, ey, cut_z + (end_z - cut_z) * t))
                side = max(0.0, min(1.0, 0.5 + p0.x / 0.10))            # 1 = the character's left leg
                m = min(1.0, t * 1.6) * g.get("skirt_leg_follow", 0.8)
                nv[dl].clear()
                for gi, w in w0.items():
                    if gi in names:
                        nv[dl][gi] = w * (1 - m)
                for bone, share in (("thigh_l", side), ("thigh_r", 1 - side)):
                    if share > 0.01:
                        nv[dl][gi_of[bone]] = nv[dl].get(gi_of[bone], 0.0) + m * share
                nxt[nv] = root
            origin = nxt
        cut_bottom = end_z
    else:
        cut_bottom = cut_z

    # ---- stand collar / hood base
    top_edges = [e for e in bm.edges if e.is_boundary and all(v[tagl] == 2 for v in e.verts)]
    collar_h = g.get("collar", 0.035)
    top_z = collar_z
    if collar_h > 0 and top_edges:
        res = bmesh.ops.extrude_edge_only(bm, edges=top_edges)
        for nv in (x for x in res["geom"] if isinstance(x, bmesh.types.BMVert)):
            out = Vector((nv.co.x - neck.x, nv.co.y - neck.y, 0))
            if out.length > 1e-5:
                out.normalize()
            nv.co += Vector((0, 0, collar_h)) + out * g.get("collar_lean", 0.004) - Vector((out.x, out.y, 0)) * g.get("collar_tight", 0.006)
        top_z = collar_z + collar_h

    # ---- rims: a short inward fold at every open edge so the garment has visible thickness
    rim = g.get("rim", 0.012)
    if rim > 0:
        bm.normal_update()
        res = bmesh.ops.extrude_edge_only(bm, edges=[e for e in bm.edges if e.is_boundary])
        for nv in (x for x in res["geom"] if isinstance(x, bmesh.types.BMVert)):
            nv.co -= nv.normal * rim if nv.normal.length > 0 else Vector((0, 0, 0))
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)

    # ---- UVs: trunk = full width x lower 60 %, sleeves = two strips above
    uv = bm.loops.layers.uv.verify()
    z_lo, z_hi = cut_bottom - 0.02, top_z + 0.02
    frames = {}
    for s in "lr":
        sh, axis, length = arms[s]
        ref = Vector((0, -1, 0))
        xa = (ref - axis * ref.dot(axis)).normalized()
        ya = axis.cross(xa)
        frames[s] = (sh, axis, length, xa, ya)
    for f in bm.faces:
        ds = [_dom(v, dl, names) for v in f.verts]
        strip = None
        for s in "lr":
            if sum(1 for d in ds if d in arm_bones(s)) * 2 > len(ds):
                strip = s
        us = []
        for l in f.loops:
            p = l.vert.co
            if strip is None:
                u = 0.5 + math.atan2(p.x - cx, -(p.y - cy)) / (2 * math.pi)
                vv = (p.z - z_lo) / (z_hi - z_lo) * 0.60
            else:
                sh, axis, length, xa, ya = frames[strip]
                r = p - sh
                u = 0.5 + math.atan2(r.dot(ya), r.dot(xa)) / (2 * math.pi)
                sv = max(-0.1, min(1.05, r.dot(axis) / length))
                vv = (0.63 if strip == "l" else 0.82) + (sv + 0.1) / 1.15 * 0.17
            us.append([u, vv])
        if max(u for u, _ in us) - min(u for u, _ in us) > 0.5:
            for q in us:
                if q[0] < 0.5:
                    q[0] += 1.0
        for l, q in zip(f.loops, us):
            l[uv].uv = q

    me = bpy.data.meshes.new(part)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(part, me)
    bpy.context.scene.collection.objects.link(ob)
    for vg in base.vertex_groups:
        ob.vertex_groups.new(name=vg.name)
    for p in me.polygons:
        p.use_smooth = True
    ob.parent = rig
    m = ob.modifiers.new("Armature", 'ARMATURE')
    m.object = rig

    # ---- fabric texture
    info = dict(z_lo=z_lo, z_hi=z_hi, circumference=2 * math.pi * math.sqrt((ea * ea + eb * eb) / 2), waist_z=waist_z,
                hem_z=cut_bottom, collar_z=collar_z, top_z=top_z, chest_z=_bone_head(rig, "spine_03").z + 0.02, hips_z=hips.z)
    alb, nrm = paint_fabric(g, info)
    pa = os.path.join(mb.tex_dir(), f"{cid}_{part}_Albedo.png")
    pn = os.path.join(mb.tex_dir(), f"{cid}_{part}_Normal.png")
    mb.save_pixels(alb, pa, alpha=False)
    mb.save_pixels(nrm, pn, alpha=False)
    mb.new_material(ob, cid, part, pa, pn, rough=g.get("rough", 0.75), metal=0.0, two_sided=True, manifest=manifest)

    # ---- the skin under the garment is not needed (and would poke through in motion)
    region = dict(cut_z=cut_z + 0.04, collar_z=collar_z - 0.025, sleeve=g.get("sleeve", 0.97) - 0.06, arms=arms)
    return ob, region


def hidden_body_verts(base, rig, region):
    """Body vertices safely inside a tailored garment (trunk between hem and collar, arms down to the cuff)."""
    names = _dominant_names(base, rig)
    out = []
    la, ra = arm_bones("l"), arm_bones("r")
    for v in base.data.vertices:
        best, bw = None, 0.0
        for ge in v.groups:
            if ge.weight > bw and ge.group in names:
                best, bw = names[ge.group], ge.weight
        if best is None:
            continue
        if best in TRUNK | LEGS:
            if best in ("neck_01", "head"):
                continue
            if region["cut_z"] < v.co.z < region["collar_z"]:
                out.append(v.index)
        else:
            s = "l" if best in la else "r" if best in ra else None
            if s is None or region["sleeve"] <= 0:
                continue
            sh, axis, length = region["arms"][s]
            t = (v.co - sh).dot(axis) / length
            if t < region["sleeve"]:
                out.append(v.index)
    return out


def trim_under(ob, base, rig, region, margin=0.035):
    """Removes the part of a pack garment (shirt, trousers top) that lies under a tailored garment, so loose shirt
    sleeves cannot poke through a jacket. A margin stays at hem, collar and cuffs so nothing looks cut off."""
    import bmesh
    r = dict(region)
    r["cut_z"] = region["cut_z"] + margin
    r["collar_z"] = region["collar_z"] - margin * 1.6
    r["sleeve"] = region["sleeve"] - 0.10 if region["sleeve"] > 0 else 0
    kill = set(hidden_body_verts(ob, rig, r))
    if not kill:
        return 0
    bm = bmesh.new(); bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    # world space == object space here (pack clothes are created at the origin, unscaled)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if v.index in kill], context="VERTS")
    bm.to_mesh(ob.data); bm.free()
    return len(kill)


# ------------------------------------------------------------------------------------------------ fabric painting

def paint_fabric(g, info, size=1024):
    """Albedo + normal for the tailored UV layout. Rows: 0..60 % trunk (bottom = hem), 63..80 % left sleeve,
    82..99 % right sleeve; u = 0.5 is the front centre line."""
    rng = np.random.default_rng(g.get("seed", 7))
    col = np.asarray(g.get("color", (0.3, 0.3, 0.32)), np.float32)
    H = W = size
    v = (np.arange(H) + 0.5) / H
    u = (np.arange(W) + 0.5) / W
    U, V = np.meshgrid(u, v)
    trunk = V < 0.61
    zspan = info["z_hi"] - info["z_lo"]
    Z = info["z_lo"] + V / 0.60 * zspan                      # world height of a trunk texel
    px_m = info["circumference"] / W                         # metres per texel around the body

    weave = fbm(size, g.get("weave_cells", 180), 2, rng)
    mott = fbm(size, 5, 4, rng)
    folds = fbm(size, 7, 3, rng, aspect=(1, 3))
    albedo = np.ones((H, W, 3), np.float32) * col
    albedo *= (0.90 + 0.14 * mott)[..., None] * (0.96 + 0.08 * weave)[..., None]
    height = 0.25 * weave * g.get("weave_depth", 0.3) + folds * g.get("fold_depth", 0.9)

    def stripe_u(center, width_m, soft=1.5):
        d = np.abs(U - center) * W * px_m
        return np.clip((width_m / 2 - d) / (soft * px_m) + 0.5, 0, 1) * trunk

    def band_z(z0, z1):
        return ((Z >= z0) & (Z <= z1) & trunk).astype(np.float32)

    def rect(uc, z0, z1, width_m):
        return stripe_u(uc, width_m) * band_z(z0, z1)

    dark = np.zeros((H, W), np.float32)
    # side seams and hem stitch
    for uc in (0.25, 0.75):
        s = stripe_u(uc, 0.004)
        dark += 0.25 * s
        height -= 0.25 * s
    hem = band_z(info["hem_z"] + 0.022, info["hem_z"] + 0.026)
    dark += 0.3 * hem
    height -= 0.3 * hem
    front = g.get("front", "zip")
    if front == "zip":
        flap = stripe_u(0.5, 0.034)
        zipl = stripe_u(0.5, 0.008)
        teeth = (np.sin(Z * 2 * math.pi / 0.004) > 0).astype(np.float32)
        albedo = albedo * (1 - zipl[..., None]) + (np.array(g.get("zip_color", (0.12, 0.12, 0.13)), np.float32) * (0.7 + 0.5 * teeth)[..., None]) * zipl[..., None]
        height += 0.35 * flap - 0.5 * zipl + 0.15 * zipl * teeth
        edge = stripe_u(0.5 - 0.017 / info["circumference"], 0.003) + stripe_u(0.5 + 0.017 / info["circumference"], 0.003)
        dark += 0.25 * edge
    elif front == "buttons":
        flap_c = 0.5 + 0.02 / info["circumference"]
        edge = stripe_u(flap_c, 0.004)
        dark += 0.35 * edge
        height -= 0.5 * edge
        n = g.get("buttons", 6)
        z0, z1 = max(info["hem_z"] + 0.12, info["hips_z"] - 0.25), info["collar_z"] - 0.05
        for i in range(n):
            zc = z0 + (z1 - z0) * i / max(1, n - 1)
            d = np.sqrt(((U - 0.5) * W * px_m) ** 2 + (Z - zc) ** 2)
            b = np.clip((0.011 - d) / 0.002, 0, 1) * trunk
            albedo = albedo * (1 - b[..., None]) + np.array(g.get("button_color", (0.1, 0.1, 0.1)), np.float32) * b[..., None]
            height += 0.8 * b
    # pockets: (side offset in metres from the front line, centre height relative to the hips, width, height, flap?)
    for (dx, zrel, pw, ph, flap) in g.get("pockets", []):
        zc = info["hips_z"] + zrel                           # pocket heights are relative to the hip joint
        for sgn in ((-1, 1) if dx > 0.02 else (1,)):
            uc = 0.5 + sgn * dx / info["circumference"]
            body = rect(uc, zc - ph / 2, zc + ph / 2, pw)
            inner = rect(uc, zc - ph / 2 + 0.004, zc + ph / 2 - 0.004, pw - 0.008)
            outline = np.clip(body - inner, 0, 1)
            dark += 0.35 * outline
            height += 0.25 * body - 0.3 * outline
            if flap:
                fl = rect(uc, zc + ph / 2 - 0.045, zc + ph / 2 + 0.004, pw + 0.008)
                fo = np.clip(fl - rect(uc, zc + ph / 2 - 0.041, zc + ph / 2, pw), 0, 1)
                dark += 0.3 * fo
                height += 0.3 * fl
    # reflective bands (hi-vis): around the trunk and around the sleeves
    for (r0, r1) in g.get("bands", []):
        b = band_z(info["hips_z"] + r0, info["hips_z"] + r1)
        refl = np.array((0.78, 0.79, 0.76), np.float32) * (0.9 + 0.1 * (np.sin(U * W * 0.9) * np.sin(V * H * 0.9) > 0))[..., None]
        albedo = albedo * (1 - b[..., None]) + refl * b[..., None]
        height += 0.2 * b
    for (s0, s1) in g.get("sleeve_bands", []):
        for v0 in (0.63, 0.82):
            sv = (V - v0) / 0.17 * 1.15 - 0.1
            b = ((sv >= s0) & (sv <= s1) & (V > v0) & (V < v0 + 0.17)).astype(np.float32)
            albedo = albedo * (1 - b[..., None]) + np.array((0.78, 0.79, 0.76), np.float32) * b[..., None]
    # contrast panels (shoulder yoke, side panels)
    if g.get("yoke_color") is not None:
        yz = info["chest_z"] + g.get("yoke_drop", 0.03)
        y = ((Z > yz) & trunk).astype(np.float32)
        y = np.maximum(y, ((V > 0.62)).astype(np.float32) if g.get("yoke_sleeves", False) else 0)
        yc = np.asarray(g["yoke_color"], np.float32) * (0.9 + 0.14 * mott)[..., None]
        albedo = albedo * (1 - y[..., None]) + yc * y[..., None]
        seam = band_z(yz - 0.002, yz + 0.002)
        dark += 0.3 * seam
    # station logo on the left chest (the wearer's left = u > 0.5) and a name tag on the right
    if g.get("logo"):
        uc = 0.5 + 0.095 / info["circumference"]
        zc = info["chest_z"] + 0.035
        patch = rect(uc, zc - 0.022, zc + 0.022, 0.075)
        lc = np.asarray(g.get("logo_color", (0.93, 0.9, 0.82)), np.float32)
        albedo = albedo * (1 - patch[..., None]) + lc * patch[..., None]
        # a small mountain + sun, the Rigiblick mark
        xm = (U - uc) * W * px_m
        zm = Z - zc
        mountain = ((zm < 0.012 - np.abs(xm + 0.008) * 0.9) & (zm > -0.016) & (np.abs(xm) < 0.032)).astype(np.float32) * patch
        sun = (np.sqrt((xm - 0.018) ** 2 + (zm - 0.008) ** 2) < 0.006).astype(np.float32) * patch
        albedo = albedo * (1 - mountain[..., None]) + np.array((0.10, 0.33, 0.22), np.float32) * mountain[..., None]
        albedo = albedo * (1 - sun[..., None]) + np.array((0.85, 0.55, 0.12), np.float32) * sun[..., None]
        height += 0.3 * patch
    if g.get("nametag"):
        uc = 0.5 - 0.095 / info["circumference"]
        zc = info["chest_z"] + 0.035
        tag = rect(uc, zc - 0.011, zc + 0.011, 0.06)
        albedo = albedo * (1 - tag[..., None]) + np.array((0.92, 0.92, 0.9), np.float32) * tag[..., None]
        line = rect(uc, zc - 0.002, zc + 0.003, 0.04)
        albedo = albedo * (1 - 0.75 * line[..., None])
        height += 0.5 * tag
    # cuffs
    for v0 in (0.63, 0.82):
        cuff = ((V > v0 + 0.17 * 0.93) & (V < v0 + 0.17 * 0.945)).astype(np.float32)
        dark += 0.3 * cuff
    # wet / worn look
    if g.get("wet", 0) > 0:
        streak = fbm(size, 40, 3, rng, aspect=(3, 0.15))
        albedo *= (1 - g["wet"] * 0.35 * streak)[..., None]
    if g.get("dirt", 0) > 0:
        low = np.clip(1 - (Z - info["hem_z"]) / 0.35, 0, 1) * trunk
        grime = fbm(size, 9, 4, rng)
        albedo = albedo * (1 - (g["dirt"] * low * grime)[..., None]) + np.array((0.16, 0.14, 0.11), np.float32) * (g["dirt"] * low * grime)[..., None] * 0.6
    albedo *= (1 - np.clip(dark, 0, 0.6))[..., None]
    normal = normal_from_height(height.astype(np.float32), g.get("normal_strength", 3.0))
    return np.clip(albedo, 0, 1), normal
