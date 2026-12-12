"""
Final assembly and export: strips MakeHuman helper geometry and the skin hidden by clothes, merges the face parts
into the body (one skinned mesh carries all facial shape keys), merges the clothes, scales the figure to its target
height, writes the FBX + material manifest for Unity, the .blend and the metadata.
"""
import bpy, bmesh, os, json
from mathutils import Matrix
import nsc_env as env
from nsc_env import activate
import rig_builder
from ns_common import export_fbx


def strip_body(base, extra_hidden=()):
    """Delete helper geometry, vertices masked by fitted clothes (MPFB delete groups) and those under tailored garments."""
    kill = set(int(i) for i in extra_hidden)
    body_gi = base.vertex_groups["body"].index
    mask_groups = []
    for m in list(base.modifiers):
        if m.type == 'MASK':
            if m.vertex_group and m.vertex_group != "body" and m.vertex_group in base.vertex_groups:
                mask_groups.append(base.vertex_groups[m.vertex_group].index)
            base.modifiers.remove(m)
    mg = set(mask_groups)
    for v in base.data.vertices:
        gs = {g.group for g in v.groups}
        if body_gi not in gs or (gs & mg):
            kill.add(v.index)
    bm = bmesh.new()
    bm.from_mesh(base.data)
    bm.verts.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.verts[i] for i in kill], context='VERTS')
    bm.to_mesh(base.data)
    bm.free()
    base.data.update()
    return len(kill)


def join(target, others):
    others = [o for o in others if o is not None]
    if not others:
        return target
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    for o in others:
        for m in list(o.modifiers):
            if m.type != 'ARMATURE':
                o.modifiers.remove(m)
        o.select_set(True)
    target.select_set(True)
    bpy.context.view_layer.objects.active = target
    bpy.ops.object.join()
    return target


def scale_character(rig, meshes, s):
    M = Matrix.Scale(s, 4)
    for m in meshes:
        m.data.transform(M, shape_keys=True)
        m.data.update()
    rig.data.transform(M)


def ground_character(rig, meshes):
    zmin = min(v.co.z for m in meshes for v in m.data.vertices)
    if abs(zmin) < 1e-5:
        return
    M = Matrix.Translation((0, 0, -zmin))
    for m in meshes:
        m.data.transform(M, shape_keys=True)
        m.data.update()
    rig.data.transform(M)


def tris(ob):
    return sum(len(p.vertices) - 2 for p in ob.data.polygons)


def make_lods(meshes, ratios=(0.45, 0.18)):
    """Decimated copies without shape keys: <name>_LOD1, <name>_LOD2."""
    out = []
    for level, ratio in enumerate(ratios, start=1):
        for src in meshes:
            ob = src.copy()
            ob.data = src.data.copy()
            bpy.context.scene.collection.objects.link(ob)
            ob.name = f"{src.name}_LOD{level}"
            if ob.data.shape_keys:
                activate(ob)
                ob.shape_key_clear()
            activate(ob)
            arm = [m for m in ob.modifiers if m.type == 'ARMATURE']
            d = ob.modifiers.new("Decimate", 'DECIMATE')
            d.ratio = ratio
            d.use_collapse_triangulate = True
            bpy.ops.object.modifier_move_to_index(modifier=d.name, index=0)
            bpy.ops.object.modifier_apply(modifier=d.name)
            out.append(ob)
    return out


def export(cid, spec, rig, meshes, lods, manifest):
    env.ensure_dir(env.UNITY_CHAR)
    for o in meshes + lods:
        o.name = f"{cid}_{o.name}"
        o.data.name = o.name
        manifest["objects"].append(o.name)
    rig.name = f"{cid}_Rig"
    manifest["triangles"] = sum(tris(o) for o in meshes)
    manifest["triangles_lod"] = [sum(tris(o) for o in lods if o.name.endswith(f"_LOD{i}")) for i in (1, 2)]
    export_fbx(os.path.join(env.UNITY_CHAR, f"{cid}.fbx"), [rig] + meshes + lods, anim=False)
    with open(os.path.join(env.UNITY_CHAR, f"{cid}.json"), "w", encoding="utf-8") as f:
        json.dump(manifest, f, indent=1)
    group = env.GROUP_DIR[spec["group"]]
    blend_dir = env.ensure_dir(os.path.join(env.CHAR_ROOT, group))
    bpy.ops.file.pack_all() if False else None
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(blend_dir, f"{cid}.blend"))
    return os.path.join(blend_dir, f"{cid}.blend")
