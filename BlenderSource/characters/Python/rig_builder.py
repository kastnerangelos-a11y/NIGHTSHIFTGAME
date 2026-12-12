"""
Rig: MPFB's game-engine skeleton (53 deform bones, weights shipped with MakeHuman), plus two eye bones.
Bones are renamed to Unity's humanoid names so the Unity importer can map them without a lookup table.
"""
import bpy
import numpy as np
from mathutils import Vector
from nsc_env import svc, activate
from body_builder import landmark

UNITY_NAMES = {
    "pelvis": "Hips", "spine_01": "Spine", "spine_02": "Chest", "spine_03": "UpperChest", "neck_01": "Neck", "head": "Head",
}
for s, S in (("l", "Left"), ("r", "Right")):
    UNITY_NAMES.update({
        f"clavicle_{s}": f"{S}Shoulder", f"upperarm_{s}": f"{S}UpperArm", f"lowerarm_{s}": f"{S}LowerArm", f"hand_{s}": f"{S}Hand",
        f"thigh_{s}": f"{S}UpperLeg", f"calf_{s}": f"{S}LowerLeg", f"foot_{s}": f"{S}Foot", f"ball_{s}": f"{S}Toes",
    })
    for mh, un in (("thumb", "Thumb"), ("index", "Index"), ("middle", "Middle"), ("ring", "Ring"), ("pinky", "Little")):
        for i, seg in ((1, "Proximal"), (2, "Intermediate"), (3, "Distal")):
            UNITY_NAMES[f"{mh}_{i:02d}_{s}"] = f"{S}{un}{seg}"


def build_rig(base):
    Human = svc("HumanService")
    rig = Human.add_builtin_rig(base, "game_engine", import_weights=True)
    rig.name = "Rig"
    # eye bones (MakeHuman's eye joints), children of the head
    le, re = landmark(base, "joint-l-eye"), landmark(base, "joint-r-eye")
    activate(rig)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = rig.data.edit_bones
    for name, c in (("LeftEye", le), ("RightEye", re)):
        b = eb.new(name)
        b.head = Vector(c)
        b.tail = Vector(c) + Vector((0, -0.03, 0))
        b.parent = eb["head"]
        b.use_deform = True
    bpy.ops.object.mode_set(mode='OBJECT')
    return rig


def rename_for_unity(rig, meshes):
    for b in rig.data.bones:
        new = UNITY_NAMES.get(b.name)
        if new:
            b.name = new                    # Blender renames the matching vertex groups of child meshes itself
    for m in meshes:                         # ...but only for objects bound by an armature modifier; make sure
        for g in m.vertex_groups:
            if g.name in UNITY_NAMES:
                g.name = UNITY_NAMES[g.name]


def bone_names(rig):
    return set(b.name for b in rig.data.bones)


def bind_eyes(eyes_ob):
    """The eyeballs follow the eye bones instead of the head, so the game can turn them."""
    for g in list(eyes_ob.vertex_groups):
        eyes_ob.vertex_groups.remove(g)
    gl = eyes_ob.vertex_groups.new(name="LeftEye")
    gr = eyes_ob.vertex_groups.new(name="RightEye")
    gl.add([v.index for v in eyes_ob.data.vertices if v.co.x > 0], 1.0, 'REPLACE')
    gr.add([v.index for v in eyes_ob.data.vertices if v.co.x <= 0], 1.0, 'REPLACE')


def clean_weights(ob, rig, limit=4):
    """Unity skins with four influences: keep the strongest four deform weights per vertex, normalised.
    Non-bone vertex groups (MakeHuman helpers, masks) are removed."""
    bones = bone_names(rig)
    for g in list(ob.vertex_groups):
        if g.name not in bones:
            ob.vertex_groups.remove(g)
    names = [g.name for g in ob.vertex_groups]
    worst = 0
    unweighted = 0
    for v in ob.data.vertices:
        ws = sorted(((g.weight, g.group) for g in v.groups if g.weight > 1e-4), reverse=True)
        worst = max(worst, len(ws))
        if not ws:
            unweighted += 1
            continue
        keep = ws[:limit]
        tot = sum(w for w, _ in keep)
        drop = [gi for _, gi in ws[limit:]] + [g.group for g in v.groups if g.weight <= 1e-4]
        for gi in drop:
            ob.vertex_groups[gi].remove([v.index])
        for w, gi in keep:
            ob.vertex_groups[gi].add([v.index], w / tot, 'REPLACE')
    return dict(max_influences_before=worst, unweighted=unweighted, groups=len(names))


def ensure_armature_mod(ob, rig):
    for m in ob.modifiers:
        if m.type == 'ARMATURE':
            m.object = rig
            return m
    m = ob.modifiers.new("Armature", 'ARMATURE')
    m.object = rig
    return m
