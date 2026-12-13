"""
Core of the environment asset pipeline: registry, finishing, validation, preview render, export.

A builder module registers assets:

    @asset("fridge_upright", "refrigeration", "Upright drinks refrigerator", dims=(0.70, 0.72, 2.00),
           interact="door opens (part door)", collider="box")
    def fridge_upright():
        ... mesh_tools calls ...

build(id) runs the builder and then
  1. gives every face without atlas UVs box-projected UVs in metres (materials tile in metres),
  2. joins the pieces per movable part, sets smooth shading with weighted normals,
  3. moves each movable part's origin to its hinge / slide pivot,
  4. makes a decimated LOD1 for heavier assets,
  5. derives colliders (one box, or the compound the builder declared),
  6. validates (dimensions, budget, materials, UVs, floor contact, normals),
  7. saves <Category>/<id>.blend, renders Exports/previews/<id>.png, exports Unity FBX + JSON.
"""
import bpy, bmesh, os, json, math, time, traceback
import numpy as np
from mathutils import Vector, Matrix
import env_common as E
import mesh_tools as T
import material_library as ML

ASSETS = {}          # id -> dict(meta..., fn)
ORDER = []
RESULTS = {}


def asset(aid, category, name, dims=None, interact="", collider="box", budget=None, wall=False, notes="", lod=True,
          tol=0.08, hang=False, story="", maxmats=12):
    """dims = (width X, depth Y, height Z) the asset must have, within `tol` (relative)."""
    def deco(fn):
        ASSETS[aid] = dict(id=aid, category=category, name=name, dims=dims, interact=interact, collider=collider,
                           budget=budget, wall=wall, notes=notes, fn=fn, lod=lod, tol=tol, hang=hang, story=story,
                           module=fn.__module__, maxmats=maxmats)
        ORDER.append(aid)
        return fn
    return deco


# ------------------------------------------------------------------------------------------------ finishing

def _auto_uv(ob):
    me = ob.data
    bm = bmesh.new()
    bm.from_mesh(me)
    uv = bm.loops.layers.uv.get("UVMap") or bm.loops.layers.uv.new("UVMap")
    lock = bm.faces.layers.int.get("uvlock") or bm.faces.layers.int.new("uvlock")
    if bm.verts:
        co = np.array([v.co[:] for v in bm.verts])
        ext = co.max(0) - co.min(0)
    else:
        ext = np.zeros(3)
    for f in bm.faces:
        if f[lock]:
            continue
        n = f.normal
        ax = max(range(3), key=lambda k: abs(n[k]))
        a, b = [k for k in range(3) if k != ax]
        if ext[b] > ext[a] * 1.15:      # grain / brushing runs along the longer side of the piece
            a, b = b, a
        for l in f.loops:
            l[uv].uv = (l.vert.co[a], l.vert.co[b])
    bm.to_mesh(me)
    bm.free()


def _join(obs, name):
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in obs:
        o.select_set(True)
    bpy.context.view_layer.objects.active = obs[0]
    if len(obs) > 1:
        bpy.ops.object.join()
    ob = bpy.context.view_layer.objects.active
    ob.name = name
    ob.data.name = name
    return ob


def _shade(ob, angle=50):
    me = ob.data
    for p in me.polygons:
        p.use_smooth = True
    try:
        me.set_sharp_from_angle(angle=math.radians(angle))
    except Exception:
        pass
    m = ob.modifiers.new("wn", 'WEIGHTED_NORMAL')
    m.keep_sharp = True
    m.weight = 50
    deps = bpy.context.evaluated_depsgraph_get()
    new = bpy.data.meshes.new_from_object(ob.evaluated_get(deps), preserve_all_data_layers=True, depsgraph=deps)
    old = ob.data
    ob.modifiers.clear()
    ob.data = new
    new.name = ob.name
    bpy.data.meshes.remove(old)


def _tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def _bounds(obs):
    lo = np.full(3, 1e9); hi = np.full(3, -1e9)
    for ob in obs:
        if not ob.data.vertices:
            continue
        co = np.empty(len(ob.data.vertices) * 3, np.float32)
        ob.data.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3) + np.array(ob.location[:], np.float32)
        lo = np.minimum(lo, co.min(0)); hi = np.maximum(hi, co.max(0))
    return lo, hi


def _lod(ob, ratio):
    me = ob.data.copy()
    lo = bpy.data.objects.new(ob.name + "_LOD1", me)
    bpy.context.scene.collection.objects.link(lo)
    lo.location = ob.location
    m = lo.modifiers.new("dec", 'DECIMATE')
    m.ratio = ratio
    m.use_collapse_triangulate = True
    deps = bpy.context.evaluated_depsgraph_get()
    new = bpy.data.meshes.new_from_object(lo.evaluated_get(deps), preserve_all_data_layers=True, depsgraph=deps)
    lo.modifiers.clear()
    lo.data = new
    new.name = lo.name
    bpy.data.meshes.remove(me)
    return lo


def finish(A, meta):
    """Turns the loose pieces of asset A into final objects. Returns (root, parts{name: obj}, lods[list], info)."""
    for ob in A.objs:
        if ob.data.materials and ob.data.materials[0] is None or not ob.data.materials:
            raise RuntimeError(f"piece '{ob.name}' has no material")
        _auto_uv(ob)
    groups = {}
    for ob in A.objs:
        groups.setdefault(ob["part"], []).append(ob)
    if "main" not in groups:
        raise RuntimeError("asset has no 'main' part")
    own_lod = groups.pop("__lod1", None)      # pieces built with part="__lod1": a hand-made low version of the asset
    parts = {}
    for pname, obs in groups.items():
        ob = _join(obs, meta["id"] if pname == "main" else f"{meta['id']}__{pname}")
        _shade(ob)
        parts[pname] = ob
    root = parts["main"]
    for pname, ob in parts.items():
        if pname == "main":
            continue
        if pname not in A.pivots:
            raise RuntimeError(f"part '{pname}' has no pivot (mesh_tools.part)")
        pv = Vector(A.pivots[pname]["pivot"])
        ob.data.transform(Matrix.Translation(-pv))
        ob.location = pv
        ob.parent = root
    lo, hi = _bounds(parts.values())
    tris = sum(_tris(o) for o in parts.values())
    lods = []
    if own_lod:
        l = _join(own_lod, meta["id"] + "_LOD1")
        _shade(l)
        l.parent = root
        lods.append(l)
    elif meta["lod"] and tris > 1800:
        ratio = 0.5 if tris < 5000 else (0.36 if tris < 15000 else 0.25)
        for pname, ob in parts.items():
            if _tris(ob) < 120:
                continue
            l = _lod(ob, ratio)
            l.parent = root
            lods.append(l)
    # colliders
    cols = []
    if A.colliders is not None:
        cols = [dict(part="main", center=list(c), size=list(s)) for c, s in A.colliders]
    elif meta["collider"] == "box":
        mlo, mhi = _bounds([root])
        cols.append(dict(part="main", center=[float(v) for v in (mlo + mhi) / 2], size=[float(v) for v in (mhi - mlo)]))
    if meta["collider"] != "none":
        for pname, ob in parts.items():
            if pname == "main":
                continue
            plo, phi = _bounds([ob])
            cols.append(dict(part=pname, center=[float(v) for v in (plo + phi) / 2], size=[float(max(v, 0.01)) for v in (phi - plo)]))
    info = dict(tris=tris, lod1=sum(_tris(o) for o in lods) if lods else 0, lo=[float(v) for v in lo], hi=[float(v) for v in hi],
                dims=[float(v) for v in (hi - lo)], colliders=cols,
                parts={p: dict(pivot=list(A.pivots[p]["pivot"]), axis=list(A.pivots[p]["axis"]), angle=A.pivots[p]["angle"],
                               slide=list(A.pivots[p]["slide"]) if A.pivots[p]["slide"] else None) for p in parts if p != "main"},
                materials=sorted({m.name for o in parts.values() for m in o.data.materials if m}))
    return root, parts, lods, info


def default_budget(dims):
    v = max(dims) if dims else 1.0
    return 3000 if v < 0.15 else (9000 if v < 0.6 else (22000 if v < 1.5 else 40000))


def validate(meta, parts, info):
    """Returns (checks ok, list of problems)."""
    bad = []
    n = 0

    def check(ok, msg):
        nonlocal n
        n += 1
        if not ok:
            bad.append(msg)
    d = info["dims"]
    if meta["dims"]:
        for k, ax in enumerate("XYZ"):
            want = meta["dims"][k]
            check(abs(d[k] - want) <= max(0.012, want * meta["tol"]), f"size {ax} {d[k]:.3f} m, expected {want:.3f} m")
    check(all(math.isfinite(v) for v in d) and max(d) < 30, "bounds not finite")
    if not meta["wall"] and not meta["hang"]:
        check(abs(info["lo"][2]) < 0.004, f"does not stand on the floor (lowest point z = {info['lo'][2]:.4f})")
    if meta["hang"]:
        check(abs(info["hi"][2]) < 0.004, f"hanging asset must end at z = 0 (top z = {info['hi'][2]:.4f})")
    if meta["wall"]:
        check(abs(info["hi"][1]) < 0.006, f"wall asset must touch the wall plane y = 0 (back y = {info['hi'][1]:.4f})")
    budget = meta["budget"] or default_budget(meta["dims"] or d)
    check(info["tris"] <= budget, f"{info['tris']} triangles, budget {budget}")
    check(info["tris"] >= 40, f"only {info['tris']} triangles - a primitive, not a model")
    check(len(info["materials"]) <= meta["maxmats"], f"{len(info['materials'])} materials (max {meta['maxmats']})")
    for pname, ob in parts.items():
        me = ob.data
        check(len(me.uv_layers) >= 1, f"part {pname}: no UV map")
        areas = np.empty(len(me.polygons), np.float32)
        me.polygons.foreach_get("area", areas)
        check(float((areas < 1e-10).mean()) < 0.02, f"part {pname}: {int((areas < 1e-10).sum())} degenerate faces")
        mi = np.empty(len(me.polygons), np.int32)
        me.polygons.foreach_get("material_index", mi)
        check(mi.max(initial=0) < len(me.materials) and all(m is not None for m in me.materials), f"part {pname}: faces without material")
        # closed-surface test: normals of a closed, consistently wound mesh sum to about zero
        nrm = np.empty(len(me.polygons) * 3, np.float32)
        me.polygons.foreach_get("normal", nrm)
        s = (nrm.reshape(-1, 3) * areas[:, None]).sum(0)
        check(float(np.linalg.norm(s)) < max(0.25 * float(areas.sum()), 1e-6), f"part {pname}: inconsistent normals / open surface")
    return n, bad


# ------------------------------------------------------------------------------------------------ studio

def studio(size):
    """Neutral inspection lighting sized to the asset: soft key, fill, rim, light grey floor."""
    sc = bpy.context.scene
    col = bpy.data.collections.get("Studio")
    if col:
        for ob in list(col.objects):
            bpy.data.objects.remove(ob)
    else:
        col = bpy.data.collections.new("Studio")
        sc.collection.children.link(col)
    sc.render.engine = 'BLENDER_EEVEE'
    sc.render.film_transparent = False
    sc.view_settings.view_transform = 'AgX'
    try:
        sc.view_settings.look = 'AgX - Base Contrast'
    except Exception:
        pass
    try:
        sc.eevee.taa_render_samples = 32
        sc.eevee.use_raytracing = True
        sc.eevee.use_shadows = True
    except Exception:
        pass
    if sc.world is None:
        sc.world = bpy.data.worlds.new("World")
    sc.world.use_nodes = True
    bg = sc.world.node_tree.nodes.get('Background')
    bg.inputs[0].default_value = (0.62, 0.64, 0.66, 1)
    bg.inputs[1].default_value = 0.55
    s = max(size, 0.12)

    def area(name, loc, energy, sz, color=(1, 1, 1)):
        ld = bpy.data.lights.new(name, 'AREA')
        ld.energy = energy * s * s
        ld.size = sz * s
        ld.color = color
        lo = bpy.data.objects.new(name, ld)
        col.objects.link(lo)
        lo.location = Vector(loc) * s
        d = Vector((0, 0, s * 0.4)) - lo.location
        lo.rotation_euler = d.to_track_quat('-Z', 'Y').to_euler()
    area("Key", (-1.3, -1.9, 2.1), 170, 1.6, (1.0, 0.97, 0.93))
    area("Fill", (2.0, -1.4, 1.0), 60, 2.2, (0.9, 0.94, 1.0))
    area("Rim", (0.7, 2.0, 1.9), 110, 1.3)
    fm = bpy.data.materials.get("StudioFloor")
    if not fm:
        fm = bpy.data.materials.new("StudioFloor")
        fm.use_nodes = True
        b = fm.node_tree.nodes["Principled BSDF"]
        b.inputs['Base Color'].default_value = (0.52, 0.53, 0.54, 1)
        b.inputs['Roughness'].default_value = 0.75
    me = bpy.data.meshes.new("StudioFloor")
    r = 40 * s
    me.from_pydata([(-r, -r, 0), (r, -r, 0), (r, r, 0), (-r, r, 0)], [], [(0, 1, 2, 3)])
    fl = bpy.data.objects.new("StudioFloor", me)
    me.materials.append(fm)
    col.objects.link(fl)
    cd = bpy.data.cameras.new("StudioCam")
    cam = bpy.data.objects.new("StudioCam", cd)
    col.objects.link(cam)
    sc.camera = cam
    return cam, fl


def frame_camera(cam, lo, hi, yaw=32, pitch=16, lens=70, margin=1.12, aspect=1.0):
    lo = Vector(lo); hi = Vector(hi)
    c = (lo + hi) / 2
    cam.data.lens = lens
    a, p = math.radians(yaw), math.radians(pitch)
    d = Vector((math.sin(a) * math.cos(p), -math.cos(a) * math.cos(p), math.sin(p)))
    rot = (-d).to_track_quat('-Z', 'Y')
    inv = rot.to_matrix().inverted()
    hfov = 2 * math.atan(18 / lens)
    vfov = hfov if aspect >= 1 else hfov
    if aspect >= 1:
        vfov = 2 * math.atan(math.tan(hfov / 2) / aspect)
    else:
        hfov = 2 * math.atan(math.tan(vfov / 2) * aspect)
    need = 0.0
    for x in (lo.x, hi.x):
        for y in (lo.y, hi.y):
            for z in (lo.z, hi.z):
                v = inv @ (Vector((x, y, z)) - c)
                need = max(need, abs(v.x) / math.tan(hfov / 2) - v.z, abs(v.y) / math.tan(vfov / 2) - v.z)
    cam.location = c + d * need * margin
    cam.rotation_euler = rot.to_euler()
    cam.data.clip_start = max(0.005, need * 0.02)
    cam.data.clip_end = need * 40 + 50


def render(path, lo, hi, res=(900, 900), yaw=32, pitch=16, wire=False):
    sc = bpy.context.scene
    size = float(max(Vector(hi) - Vector(lo)))
    cam, floor = studio(size)
    floor.location.z = min(0.0, lo[2]) - 0.0005
    sc.render.resolution_x, sc.render.resolution_y = res
    sc.render.resolution_percentage = 100
    frame_camera(cam, lo, hi, yaw, pitch, aspect=res[0] / res[1])
    sc.render.image_settings.file_format = 'PNG'
    sc.render.filepath = path
    bpy.ops.render.render(write_still=True)


# ------------------------------------------------------------------------------------------------ export

def export_fbx(path, objects):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    bpy.context.view_layer.update()
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in objects:
        o.select_set(True)
    bpy.context.view_layer.objects.active = objects[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL',
        axis_forward='-Z', axis_up='Y', bake_space_transform=False, object_types={'MESH'},
        use_mesh_modifiers=True, mesh_smooth_type='FACE', use_tspace=True, bake_anim=False,
        path_mode='STRIP', embed_textures=False)


def build(aid, do_render=True, do_export=True):
    meta = ASSETS[aid]
    t0 = time.time()
    E.clear_objects()
    A = T.begin(aid)
    res = dict(id=aid, category=meta["category"], name=meta["name"], status="failed", problems=[])
    try:
        meta["fn"]()
        root, parts, lods, info = finish(A, meta)
        n, bad = validate(meta, parts, info)
        folder = os.path.join(E.ROOT, *E.FOLDERS[meta["category"]].split("/"))
        os.makedirs(folder, exist_ok=True)
        blend = os.path.join(folder, aid + ".blend")
        preview = os.path.join(E.EXPORTS, "previews", aid + ".png")
        os.makedirs(os.path.dirname(preview), exist_ok=True)
        if do_render:
            for l in lods:
                l.hide_render = True
            render(preview, info["lo"], info["hi"])
            for l in lods:
                l.hide_render = False
        bpy.ops.wm.save_as_mainfile(filepath=blend, copy=True, compress=True)
        fbx_rel = f"{E.UNITY_ENV_REL}/{meta['category']}/{aid}.fbx"
        if do_export:
            fbx = os.path.join(E.PROJECT, *fbx_rel.split("/"))
            export_fbx(fbx, list(parts.values()) + lods)
            out = dict(id=aid, name=meta["name"], category=meta["category"], dims=info["dims"], lo=info["lo"], hi=info["hi"],
                       tris=info["tris"], lod1=info["lod1"], materials=info["materials"], colliders=info["colliders"],
                       parts=info["parts"], wall=meta["wall"], hang=meta["hang"], interact=meta["interact"],
                       collider=meta["collider"])
            with open(fbx[:-4] + ".json", "w", encoding="utf-8") as f:
                json.dump(out, f, indent=1)
        res.update(status="ok" if not bad else "invalid", problems=bad, checks=n, tris=info["tris"], lod1=info["lod1"],
                   dims=info["dims"], materials=info["materials"], parts=sorted(info["parts"]), colliders=len(info["colliders"]),
                   blend=E.unity_rel(blend), fbx=fbx_rel, prefab=f"{E.UNITY_ENV_REL}/Prefabs/{aid}.prefab",
                   preview=E.unity_rel(preview), seconds=round(time.time() - t0, 1))
    except Exception as e:
        res["problems"] = [f"{type(e).__name__}: {e}"]
        traceback.print_exc()
    res.update(interact=meta["interact"], notes=meta["notes"], collider_type=meta["collider"], wall=meta["wall"], story=meta["story"])
    RESULTS[aid] = res
    flag = {"ok": "OK ", "invalid": "BAD", "failed": "ERR"}[res["status"]]
    print(f"[env] {flag} {aid:28s} {res.get('tris', 0):6d} tris  {res.get('checks', 0)} checks  " + "; ".join(res["problems"]))
    return res


def write_registry(prune=False):
    """registry.json (merged with earlier runs) and Documentation/ASSET_REGISTRY.md."""
    p = os.path.join(E.UNITY_ENV, "registry.json")
    os.makedirs(E.UNITY_ENV, exist_ok=True)
    reg = {}
    if os.path.exists(p):
        with open(p, encoding="utf-8") as f:
            reg = json.load(f)
    reg.update(RESULTS)
    if prune:
        reg = {k: v for k, v in reg.items() if k in ASSETS}
    with open(p, "w", encoding="utf-8") as f:
        json.dump(reg, f, indent=1)
    os.makedirs(E.DOCS, exist_ok=True)
    lines = ["# Environment asset registry", "",
             f"{len(reg)} assets built by `BlenderSource/EnvironmentAssets/Python` (generated file, do not edit).", ""]
    cats = {}
    for aid in ORDER:
        if aid in reg:
            cats.setdefault(reg[aid]["category"], []).append(reg[aid])
    for cat, items in cats.items():
        lines += [f"## {E.FOLDERS[cat]}  ({len(items)})", "",
                  "| id | asset | size W x D x H (m) | tris (LOD1) | materials | parts / interaction | collider | status |",
                  "|---|---|---|---|---|---|---|---|"]
        for r in items:
            d = r.get("dims") or [0, 0, 0]
            inter = ", ".join(r.get("parts") or []) or "-"
            if r.get("interact"):
                inter += " - " + r["interact"]
            lines.append(f"| `{r['id']}` | {r['name']} | {d[0]:.2f} x {d[1]:.2f} x {d[2]:.2f} | {r.get('tris', 0)} ({r.get('lod1', 0)}) | "
                         f"{len(r.get('materials') or [])} | {inter} | {r.get('collider_type', '')} x{r.get('colliders', 0)} | "
                         f"{r['status']}{(': ' + '; '.join(r['problems'])) if r['problems'] else ''} |")
        lines.append("")
    with open(os.path.join(E.DOCS, "ASSET_REGISTRY.md"), "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    return reg
