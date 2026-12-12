"""
NIGHT SHIFT - humanoid rig, skin weights, face shape keys and keyframed animation library.

Bone names follow Unity's HumanBodyBones so the Unity importer can map the avatar explicitly.
Animation poses are authored as rotations in armature axes about each joint (character faces -Y,
+X = character's left) and converted to bone-local keys, so the same clip definitions work on any rig
built from ns_body.joints().
"""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix, Quaternion, Euler
from mathutils.bvhtree import BVHTree
from mathutils.kdtree import KDTree
from ns_common import *

FINGERS = ['Thumb', 'Index', 'Middle', 'Ring', 'Little']
SEG = ['Proximal', 'Intermediate', 'Distal']


def bone_specs(J, head_top, eye_l, eye_r):
    """(name, head, tail, parent, roll_axis)"""
    fwd = Vector((0, -1, 0)); up = Vector((0, 0, 1))
    p = lambda n: J[n][0].copy()
    B = [
        ('Hips', p('pelvis'), p('waist'), None, fwd),
        ('Spine', p('waist'), p('belly'), 'Hips', fwd),
        ('Chest', p('belly'), p('chest'), 'Spine', fwd),
        ('UpperChest', p('chest'), p('chest_up'), 'Chest', fwd),
        ('Neck', p('neck_base'), p('neck_top'), 'UpperChest', fwd),
        ('Head', p('neck_top'), Vector((0, p('neck_top').y, head_top)), 'Neck', fwd),
        ('LeftEye', eye_l, eye_l + Vector((0, -0.025, 0)), 'Head', up),
        ('RightEye', eye_r, eye_r + Vector((0, -0.025, 0)), 'Head', up),
    ]
    for side, S in (('L', 'Left'), ('R', 'Right')):
        sx = 1 if side == 'L' else -1
        B += [
            (f'{S}Shoulder', Vector((sx * 0.025, p(f'clav{side}').y, p(f'clav{side}').z)), p(f'shoulder{side}'), 'UpperChest', fwd),
            (f'{S}UpperArm', p(f'shoulder{side}'), p(f'elbow{side}'), f'{S}Shoulder', fwd),
            (f'{S}LowerArm', p(f'elbow{side}'), p(f'wrist{side}'), f'{S}UpperArm', fwd),
            (f'{S}Hand', p(f'wrist{side}'), p(f'Middle0{side}'), f'{S}LowerArm', up),
            (f'{S}UpperLeg', p(f'hip{side}'), p(f'knee{side}'), 'Hips', fwd),
            (f'{S}LowerLeg', p(f'knee{side}'), p(f'ankle{side}'), f'{S}UpperLeg', fwd),
            (f'{S}Foot', p(f'ankle{side}'), p(f'ball{side}'), f'{S}LowerLeg', up),
            (f'{S}Toes', p(f'ball{side}'), p(f'toe{side}'), f'{S}Foot', up),
        ]
        for fi, f in enumerate(FINGERS):
            par = f'{S}Hand'
            for k in range(3):
                h = p(f'{f}{k}{side}'); t = p(f'{f}{k + 1}{side}')
                n = f'{S}{f}{SEG[k]}'
                B.append((n, h, t, par, up))
                par = n
    return B


def build_armature(J, head_top, eye_l, eye_r, name="Armature"):
    ad = bpy.data.armatures.new(name)
    arm = link(bpy.data.objects.new(name, ad))
    set_active(arm)
    bpy.ops.object.mode_set(mode='EDIT')
    eb = {}
    for n, h, t, par, roll in bone_specs(J, head_top, eye_l, eye_r):
        b = ad.edit_bones.new(n)
        b.head = h; b.tail = t
        if (t - h).length < 0.004:
            b.tail = h + (t - h).normalized() * 0.004 if (t - h).length > 0 else h + Vector((0, 0, 0.004))
        b.align_roll(roll)
        if par:
            b.parent = eb[par]
        eb[n] = b
    bpy.ops.object.mode_set(mode='OBJECT')
    ad.display_type = 'STICK'
    return arm


def bind(ob, arm):
    ob.parent = arm
    m = ob.modifiers.new("Armature", 'ARMATURE')
    m.object = arm


def auto_weights(body, arm):
    set_active(arm)
    body.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.parent_set(type='ARMATURE_AUTO')
    # sanity: every vertex must be weighted
    unweighted = [v.index for v in body.data.vertices if sum(g.weight for g in v.groups) < 1e-4]
    if unweighted:
        print(f"[rig] {len(unweighted)} unweighted body vertices -> nearest bone")
        assign_nearest_bone(body, arm, unweighted)


def bone_segments(arm, names=None):
    segs = []
    for b in arm.data.bones:
        if names and b.name not in names:
            continue
        if b.name.endswith('Eye'):
            continue
        segs.append((b.name, arm.matrix_world @ b.head_local, arm.matrix_world @ b.tail_local))
    return segs


def seg_dist(p, a, b):
    ab = b - a
    t = max(0.0, min(1.0, (p - a).dot(ab) / max(ab.length_squared, 1e-9)))
    return (a + ab * t - p).length


def assign_nearest_bone(ob, arm, indices):
    segs = bone_segments(arm)
    for i in indices:
        p = ob.matrix_world @ ob.data.vertices[i].co
        n = min(segs, key=lambda s: seg_dist(p, s[1], s[2]))[0]
        g = ob.vertex_groups.get(n) or ob.vertex_groups.new(name=n)
        g.add([i], 1.0, 'REPLACE')


def set_weights(ob, fn):
    """fn(world_co) -> {bone: weight}."""
    ob.vertex_groups.clear()
    groups = {}
    for v in ob.data.vertices:
        w = fn(ob.matrix_world @ v.co)
        tot = sum(w.values()) or 1.0
        for n, x in w.items():
            if x <= 0:
                continue
            g = groups.get(n) or ob.vertex_groups.new(name=n)
            groups[n] = g
            g.add([v.index], x / tot, 'REPLACE')


def transfer_weights(src, dst, max_inf=4):
    """Nearest-surface interpolated weights from the body to a garment."""
    bm = bm_from_obj(src)
    bm.transform(src.matrix_world)
    bm.faces.ensure_lookup_table()
    tree = BVHTree.FromBMesh(bm)
    names = [g.name for g in src.vertex_groups]
    vw = [{} for _ in src.data.vertices]
    for v in src.data.vertices:
        for g in v.groups:
            vw[v.index][names[g.group]] = g.weight
    dst.vertex_groups.clear()
    groups = {}
    for v in dst.data.vertices:
        p = dst.matrix_world @ v.co
        loc, nrm, fi, d = tree.find_nearest(p)
        if fi is None:
            continue
        f = bm.faces[fi]
        acc = {}
        ws = []
        for fv in f.verts:
            dd = (fv.co - loc).length
            ws.append((fv.index, 1.0 / (dd + 1e-4)))
        tot = sum(w for _, w in ws)
        for idx, w in ws:
            for n, x in vw[idx].items():
                acc[n] = acc.get(n, 0) + x * w / tot
        top = sorted(acc.items(), key=lambda kv: -kv[1])[:max_inf]
        s = sum(x for _, x in top) or 1.0
        for n, x in top:
            g = groups.get(n) or dst.vertex_groups.new(name=n)
            groups[n] = g
            g.add([v.index], x / s, 'REPLACE')
    bm.free()


def limit_weights(ob, max_inf=4):
    names = [g.name for g in ob.vertex_groups]
    for v in ob.data.vertices:
        gs = sorted([(g.group, g.weight) for g in v.groups], key=lambda x: -x[1])
        if len(gs) <= max_inf:
            continue
        for gi, _ in gs[max_inf:]:
            ob.vertex_groups[gi].remove([v.index])
        s = sum(w for _, w in gs[:max_inf]) or 1.0
        for gi, w in gs[:max_inf]:
            ob.vertex_groups[gi].add([v.index], w / s, 'REPLACE')


def delete_covered(body, covers, keep_rings=2, max_dist=0.07):
    """Removes body faces hidden under clothing (raycast along the normal), keeping a margin under hems."""
    trees = []
    for c in covers:
        bm = bm_from_obj(c); bm.transform(c.matrix_world)
        trees.append(BVHTree.FromBMesh(bm)); bm.free()
    bm = bm_from_obj(body)
    bm.normal_update()
    covered = set()
    for v in bm.verts:
        hit = False
        for d in (v.normal, (v.normal + Vector((0, 0, 0.6))).normalized(), (v.normal - Vector((0, 0, 0.6))).normalized()):
            ok = False
            for t in trees:
                loc, _, _, dist = t.ray_cast(v.co + d * 0.0005, d, max_dist)
                if loc is not None:
                    ok = True; break
            if not ok:
                hit = False; break
            hit = True
        if hit:
            covered.add(v.index)
    keep = set(v.index for v in bm.verts if v.index not in covered)
    bm.verts.ensure_lookup_table()
    for _ in range(keep_rings):
        grow = set()
        for i in keep:
            for e in bm.verts[i].link_edges:
                grow.add(e.other_vert(bm.verts[i]).index)
        keep |= grow
    dead = [bm.verts[i] for i in range(len(bm.verts)) if i not in keep]
    bmesh.ops.delete(bm, geom=dead, context='VERTS')
    bm.to_mesh(body.data)
    bm.free()
    print(f"[rig] removed {len(dead)} hidden body vertices")


def face_shape_keys(head, c, hs, L):
    """Head shape keys: MouthOpen (jaw drop, lips part) and Smile."""
    me = head.data
    if not me.shape_keys:
        head.shape_key_add(name="Basis")
    mo = head.shape_key_add(name="MouthOpen")
    sm = head.shape_key_add(name="Smile")
    mz = c.z + L['mouth_z']
    for i, v in enumerate(me.vertices):
        q = v.co - c
        if q.y > 0.02 or abs(q.x) > 0.075 * hs:
            continue
        below = smoothstep(mz + 0.002, mz - 0.012 * hs, v.co.z)
        front = smoothstep(0.02, -0.06 * hs, q.y)
        side = 1 - smoothstep(0.045 * hs, 0.07 * hs, abs(q.x))
        w = below * front * side
        mo.data[i].co = v.co + Vector((0, 0.0025 * w, -0.0085 * hs * w))
        corner = math.exp(-(((abs(q.x) - 0.024 * hs) / 0.009) ** 2 + ((v.co.z - mz) / 0.008) ** 2)) * front
        sm.data[i].co = v.co + Vector((math.copysign(0.0025, q.x) * corner, 0.002 * corner, 0.003 * corner))
    mo.value = 0.0
    sm.value = 0.0


# ================================================================================ animation authoring

def R(rx=0, ry=0, rz=0):
    return (Matrix.Rotation(math.radians(rz), 4, 'Z') @ Matrix.Rotation(math.radians(ry), 4, 'Y')
            @ Matrix.Rotation(math.radians(rx), 4, 'X'))


def key_pose(arm, frame, pose, hip_offset=Vector((0, 0, 0))):
    """pose: {bone: (rx, ry, rz)} degrees in armature axes about each joint, relative to the parent chain."""
    bones = arm.data.bones
    G, P = {}, {}
    for b in bones:          # parents come before children in this collection
        B0 = b.matrix_local.copy()
        rot = R(*pose.get(b.name, (0, 0, 0)))
        h = b.head_local
        local = Matrix.Translation(h) @ rot @ Matrix.Translation(-h)
        if b.parent is None:
            G[b.name] = Matrix.Translation(hip_offset) @ local
        else:
            G[b.name] = G[b.parent.name] @ local
        P[b.name] = G[b.name] @ B0
    for b in bones:
        pb = arm.pose.bones[b.name]
        if b.parent is None:
            basis = b.matrix_local.inverted() @ P[b.name]
        else:
            rel = b.parent.matrix_local.inverted() @ b.matrix_local
            basis = rel.inverted() @ P[b.parent.name].inverted() @ P[b.name]
        pb.rotation_mode = 'QUATERNION'
        pb.rotation_quaternion = basis.to_quaternion()
        pb.keyframe_insert("rotation_quaternion", frame=frame)
        if b.parent is None:
            pb.location = basis.to_translation()
            pb.keyframe_insert("location", frame=frame)


def merge(*poses):
    out = {}
    for p in poses:
        for k, v in p.items():
            a = out.get(k, (0, 0, 0))
            out[k] = (a[0] + v[0], a[1] + v[1], a[2] + v[2])
    return out


def g(x, mu, s):
    return math.exp(-((x - mu) / s) ** 2)


def relaxed(arm_down=76, elbow=12, fingers=14, spread=0):
    """Arms hanging naturally, slight elbow bend, fingers relaxed."""
    p = {'LeftShoulder': (0, 6, 0), 'RightShoulder': (0, -6, 0),
         'LeftUpperArm': (-4, arm_down, 0), 'RightUpperArm': (-4, -arm_down, 0),
         'LeftLowerArm': (0, 0, -elbow), 'RightLowerArm': (0, 0, elbow),
         'LeftHand': (0, 6, -4), 'RightHand': (0, -6, 4)}
    for S, sg in (('Left', 1), ('Right', -1)):
        for f in FINGERS:
            for k, sgm in enumerate(SEG):
                a = fingers * (0.8 if f == 'Thumb' else 1.0) * (1.0 + 0.25 * k)
                p[f'{S}{f}{sgm}'] = (0, sg * a, 0) if f != 'Thumb' else (0, sg * a * 0.4, -sg * a * 0.3)
    return p


def fingers_curl(side, amount):
    S, sg = ('Left', 1) if side == 'L' else ('Right', -1)
    p = {}
    for f in FINGERS:
        for k, sgm in enumerate(SEG):
            a = amount * (1.0 + 0.2 * k) * (0.5 if f == 'Thumb' else 1.0)
            p[f'{S}{f}{sgm}'] = (0, sg * a, 0)
    return p


CLIPS = {}


def clip(name, frames, loop=True):
    def deco(fn):
        CLIPS[name] = (frames, loop, fn)
        return fn
    return deco


@clip("Idle", 120)
def idle(t):
    ph = 2 * math.pi * t
    br = math.sin(ph * 2)                    # two breaths per loop
    sway = math.sin(ph)
    p = merge(relaxed(), {
        'Hips': (0, 1.2 * sway, 0.8 * sway), 'Spine': (1.0 + 0.4 * br, -0.6 * sway, 0),
        'Chest': (0.5 + 0.8 * br, -0.5 * sway, 0), 'UpperChest': (0.8 * br, 0, 0),
        'Neck': (2, 0, 1.5 * math.sin(ph * 1 + 1)), 'Head': (1 + 2.5 * math.sin(ph * 1.0 + 2), 0.8 * sway, 4 * math.sin(ph + 0.6)),
        'LeftShoulder': (0, -0.8 * br, 0), 'RightShoulder': (0, 0.8 * br, 0),
        'LeftUpperLeg': (-1, -1.2 * sway, 0), 'RightUpperLeg': (-1, -1.2 * sway, 0),
        'LeftLowerLeg': (2 + 1.5 * max(0, -sway), 0, 0), 'RightLowerLeg': (2 + 1.5 * max(0, sway), 0, 0),
        'LeftFoot': (-1, 0, 0), 'RightFoot': (-1, 0, 0),
    })
    return p, Vector((0.012 * sway, 0, -0.006 - 0.002 * abs(sway)))


# -------------------------------------------------------------------------------- gait (planted feet, solved legs)
# The walk is authored from where the feet are, not from joint angles: each foot follows a path in the body's frame -
# during stance it travels straight back at the walking speed (so on a moving character it stands still on the ground),
# rolls from heel to ball, lifts off, swings forward and lands on the heel. Pelvis height, sway, rotation and list are
# set per phase, and the hip and knee angles are then solved so that each ankle is exactly where the path says.

SKEL = {}          # joint positions of the reference skeleton, filled by bake_clips


def skeleton_dims(arm):
    b = arm.data.bones
    d = {}
    for S in ('Left', 'Right'):
        d[S] = dict(hip=b[f'{S}UpperLeg'].head_local.copy(), knee=b[f'{S}LowerLeg'].head_local.copy(),
                    ankle=b[f'{S}Foot'].head_local.copy(), ball=b[f'{S}Toes'].head_local.copy())
    d['hips'] = b['Hips'].head_local.copy()
    return d


def _hermite(p0, p1, m0, m1, u):
    u2, u3 = u * u, u * u * u
    return (2 * u3 - 3 * u2 + 1) * p0 + (u3 - 2 * u2 + u) * m0 + (-2 * u3 + 3 * u2) * p1 + (u3 - u2) * m1


def _smooth(u):
    u = max(0.0, min(1.0, u))
    return u * u * (3 - 2 * u)


def foot_path(tt, stride, stance=0.62, lift=0.075, strike=17.0, toeoff=52.0, ankle_h=0.085, heel_back=0.055, ball_fwd=0.125, centre=-0.09):
    """Ankle position (forward, up) and sole pitch (deg, toes-up positive) in the body frame; tt = 0 at heel strike."""
    front = centre + stride * stance * 0.5

    def stance_pose(x):
        s = front - stride * x                       # the point under the ankle, moving back with the ground
        if x < 0.1:
            phi = strike * (1 - _smooth(x / 0.1))
        elif x < 0.36:
            phi = 0.0
        else:
            phi = -toeoff * _smooth((x - 0.36) / (stance - 0.36)) ** 1.35
        r = math.radians(phi)
        if phi >= 0:                                  # rolling over the heel
            px, pz, ox, oz = s - heel_back, 0.0, heel_back, ankle_h
        else:                                         # rolling over the ball
            px, pz, ox, oz = s + ball_fwd, 0.0, -ball_fwd, ankle_h
        return (px + ox * math.cos(r) - oz * math.sin(r), pz + ox * math.sin(r) + oz * math.cos(r), phi)

    if tt < stance:
        return stance_pose(tt)
    u = (tt - stance) / (1 - stance)
    f0, z0, p0 = stance_pose(stance - 1e-6)
    f1, z1, p1 = stance_pose(0.0)
    f1 += stride                                      # one stride ahead in ground terms = same body-frame point one cycle later
    f1 -= stride                                      # (body frame: the landing spot is simply 'front')
    back = -stride * (1 - stance)                     # end tangents: the foot leaves and meets the ground at ground speed
    f = _hermite(f0, f1, back * 0.6, back, u)
    z = z0 + (z1 - z0) * _smooth(u) + lift * math.sin(math.pi * min(1.0, u * 1.15)) ** 2 * (1 - 0.35 * u)
    phi = p0 + (p1 - p0) * _smooth((u - 0.12) / 0.8) + 6 * math.sin(math.pi * u)
    return (f, z, phi)


def gait(t, stride=1.36, lift=0.075, arm=1.0, bob=0.018, drop=0.032, sway=0.018, yaw=5.0, lst=3.2, lean=2.5, strike=17.0, toeoff=52.0,
         width=0.075, toe_out=6.0, _depth=0, _z=0.0):
    """Full-body pose at cycle phase t (0 = left heel strike). Returns (pose, hip_offset)."""
    ph = 2 * math.pi * t
    k = min(1.0, stride / 1.36)                        # smaller steps: everything gentler
    # pelvis: lowest in double support, highest over the standing leg; shifts over the standing leg; turns with the stepping leg
    hips_rot = (lean * (0.5 + 0.5 * k), lst * k * math.sin(ph - 0.3), -yaw * k * math.cos(ph))
    key = (stride, lift, sway, yaw, lst, lean, strike, toeoff, width, drop)
    if _depth == 0:
        # pelvis height: as high as both legs allow at every instant (that IS the natural rise and fall of a walk:
        # lowest when both feet are down and far apart, highest over the standing leg)
        tab = _PELVIS.get(key)
        if tab is None:
            tab = _PELVIS[key] = _pelvis_table(lambda tt, zz: gait(tt, stride, lift, arm, bob, drop, sway, yaw, lst, lean, strike, toeoff, width, toe_out,
                                                              _depth=1, _z=zz), drop)
        x = (t % 1.0) * len(tab); i = int(x) % len(tab); fz = x - int(x)
        pz = -(tab[i] * (1 - fz) + tab[(i + 1) % len(tab)] * fz)
    else:
        pz = -_z
    off = Vector(((sway * k) * math.sin(ph - 0.35), 0.0, pz))
    Rh = R(*hips_rot)
    h0 = SKEL['hips']
    G = Matrix.Translation(off) @ Matrix.Translation(h0) @ Rh @ Matrix.Translation(-h0)
    Rh3 = Rh.to_3x3()
    pose = relaxed(arm_down=78, elbow=12, fingers=16)
    legs = {}
    for S, sx, ofs in (('Left', 1, 0.0), ('Right', -1, 0.5)):
        tt = (t + ofs) % 1.0
        f, z, phi = foot_path(tt, stride, lift=lift * (0.45 + 0.55 * k), strike=strike * k, toeoff=toeoff * (0.35 + 0.65 * k))
        J = SKEL[S]
        L1 = (J['knee'] - J['hip']).length; L2 = (J['ankle'] - J['knee']).length
        hip_w = G @ J['hip']
        ankle_w = Vector((sx * width, -f, z))          # forward is -y
        d = Rh3.inverted() @ (ankle_w - hip_w)
        if _depth == 1:
            legs[S] = d.length - (L1 + L2) * 0.993       # > 0: this leg cannot reach its foot at this pelvis height
            continue
        D = min(d.length, L1 + L2 - 0.0015)
        d = d.normalized() * D
        cosK = max(-1.0, min(1.0, (L1 * L1 + L2 * L2 - D * D) / (2 * L1 * L2)))
        kn = math.pi - math.acos(cosK)                 # knee flexion
        uy, uz = L2 * math.sin(kn), -L1 - L2 * math.cos(kn)
        wz = -math.sqrt(max(1e-9, D * D - d.y * d.y))
        a = math.atan2(d.y, -wz) - math.atan2(uy, -uz)
        b = math.atan2(d.x / wz, d.z / wz)
        # refine on the real bone vectors (the rest leg is not exactly vertical): a few Newton steps to sub-millimetre
        v1 = J['knee'] - J['hip']; v2 = J['ankle'] - J['knee']

        def fk(a_, b_, k_):
            return R(math.degrees(a_), math.degrees(b_), 0).to_3x3() @ (v1 + R(math.degrees(k_), 0, 0).to_3x3() @ v2)
        for _ in range(8):
            e0 = fk(a, b, kn) - d
            if e0.length < 2e-5:
                break
            h = 1e-4
            Jm = Matrix(((0, 0, 0), (0, 0, 0), (0, 0, 0)))
            cols = [(fk(a + h, b, kn) - fk(a, b, kn)) / h, (fk(a, b + h, kn) - fk(a, b, kn)) / h, (fk(a, b, kn + h) - fk(a, b, kn)) / h]
            for r_ in range(3):
                for c_ in range(3):
                    Jm[r_][c_] = cols[c_][r_]
            try:
                step = Jm.inverted() @ e0
            except ValueError:
                break
            a -= step.x; b -= step.y; kn = max(0.02, kn - step.z)
        legs[f'{S}UpperLeg'] = (math.degrees(a), math.degrees(b), 0)
        legs[f'{S}LowerLeg'] = (math.degrees(kn), 0, 0)
        # the sole: pitched as the path says, toes slightly out, whatever the leg above it does
        Rleg = Rh3 @ R(math.degrees(a), math.degrees(b), 0).to_3x3() @ R(math.degrees(kn), 0, 0).to_3x3()
        want = R(-phi, 0, sx * toe_out).to_3x3()
        e = (Rleg.inverted() @ want).to_euler('XYZ')
        legs[f'{S}Foot'] = (math.degrees(e.x), math.degrees(e.y), math.degrees(e.z))
        legs[f'{S}Toes'] = (min(0.0, phi) * 0.85, 0, 0)   # toes stay flat while the heel comes up
        # arm swings against the same-side leg, a touch late; the elbow bends more on the way forward
        pp = 2 * math.pi * (tt - 0.04)
        sw = math.cos(pp)                               # +1 when this leg is forward -> this arm is back
        fwd = max(0.0, -sw); bck = max(0.0, sw)
        legs[f'{S}UpperArm'] = ((22 * fwd - 17 * bck) * -1 * arm * k, 0, 0)
        legs[f'{S}LowerArm'] = (0, 0, -sx * (8 + 20 * fwd * arm * k))
        legs[f'{S}Shoulder'] = (0, 0, sx * 2.0 * sw * arm * k)
    if _depth == 1:
        return max(legs['Left'], legs['Right'])
    c = math.cos(ph)
    pose = merge(pose, legs, {
        'Hips': hips_rot,
        'Spine': (1.0, -lst * 0.55 * k * math.sin(ph - 0.3), yaw * 0.75 * k * c),
        'Chest': (0.5, -lst * 0.25 * k * math.sin(ph - 0.3), yaw * 0.85 * k * c),
        'UpperChest': (0, 0, yaw * 0.4 * k * c),
        'Neck': (-1.5, 0, -yaw * 0.5 * k * c),
        'Head': (-1.5 + 1.0 * k * math.cos(2 * ph), 0, -yaw * 0.5 * k * c),
    })
    return pose, off


_PELVIS = {}


def _pelvis_table(deficit, min_drop, n=96):
    req = []
    for i in range(n):
        t = i / n
        lo, hi = 0.0, 0.3
        if deficit(t, lo) <= 0:
            req.append(0.0); continue
        for _ in range(22):
            mid = (lo + hi) / 2
            if deficit(t, mid) > 0: lo = mid
            else: hi = mid
        req.append(hi)
    dil = [max(req[(i + j) % n] for j in range(-2, 3)) for i in range(n)]
    cur = dil
    for _ in range(3):
        cur = [sum(cur[(i + j) % n] for j in range(-3, 4)) / 7 for i in range(n)]
    lift = max(0.0, max(req[i] - cur[i] for i in range(n)))
    return [max(min_drop * 0.3, c + lift + 0.004) for c in cur]


def gait_check(stride, frames, **kw):
    """Largest ankle error of the leg solve, and how far a planted foot drifts on the ground over stance (metres)."""
    worst = 0.0; drift = 0.0
    for S, sx, ofs in (('Left', 1, 0.0), ('Right', -1, 0.5)):
        ground = []; bobz = []
        for fr in range(frames):
            t = fr / frames
            pose, off = gait(t, stride=stride, **kw)
            h0 = SKEL['hips']
            G = Matrix.Translation(off) @ Matrix.Translation(h0) @ R(*pose['Hips']) @ Matrix.Translation(-h0)
            J = SKEL[S]
            Gt = G @ Matrix.Translation(J['hip']) @ R(*pose[f'{S}UpperLeg']) @ Matrix.Translation(-J['hip'])
            Gs = Gt @ Matrix.Translation(J['knee']) @ R(*pose[f'{S}LowerLeg']) @ Matrix.Translation(-J['knee'])
            ank = Gs @ J['ankle']
            tt = (t + ofs) % 1.0
            f, z, phi = foot_path(tt, stride, lift=kw.get('lift', 0.075) * (0.45 + 0.55 * min(1, stride / 1.36)),
                                  strike=kw.get('strike', 17.0) * min(1, stride / 1.36), toeoff=kw.get('toeoff', 52.0) * (0.35 + 0.65 * min(1, stride / 1.36)))
            worst = max(worst, (ank - Vector((sx * 0.075, -f, z))).length)
            if 0.1 <= tt <= 0.36:                       # flat-foot part of stance: ankle in ground coordinates
                bobz.append(off.z)
                ground.append(-ank.y + stride * tt)
        if ground:
            drift = max(drift, max(ground) - min(ground))
    return worst, drift


GAITS = {"Walk": (1.36, 30), "WalkSlow": (0.92, 36), "WalkFast": (1.5, 25)}    # stride metres per cycle, frames @ 30 fps


@clip("Walk", 30)
def walk(t):
    return gait(t, stride=1.36)


@clip("WalkSlow", 36)
def walk_slow(t):
    """Strolling, 0.77 m/s: short steps, hands barely moving."""
    return gait(t, stride=0.92, arm=0.7)


@clip("WalkFast", 25)
def walk_fast(t):
    """In a hurry, 1.8 m/s: long steps, more arm, more lean."""
    return gait(t, stride=1.5, arm=1.25, lean=4.5, lift=0.085)


@clip("TurnStep", 30)
def turn_step(t):
    """Stepping on the spot while turning round: small lifts, weight changing from foot to foot, no travel."""
    return gait(t, stride=0.04, lift=0.11, arm=0.3, sway=0.03, drop=0.02, bob=0.004, yaw=0.0, lst=0.0, lean=1.0, strike=0.0, toeoff=40.0)


@clip("CarryWalk", 30)
def carry_walk(t):
    """Walking with a box / crate held in front with both hands (delivery driver, restocking)."""
    p, off = gait(t, stride=1.2, arm=0.0)
    hold = {'LeftUpperArm': (-38, -58, 0), 'RightUpperArm': (-38, 58, 0), 'LeftLowerArm': (0, 0, -62), 'RightLowerArm': (0, 0, 62),
            'LeftHand': (0, 0, 10), 'RightHand': (0, 0, -10), 'Spine': (-3, 0, 0), 'Chest': (-2, 0, 0)}
    for k in ('LeftUpperArm', 'RightUpperArm', 'LeftLowerArm', 'RightLowerArm'):
        p[k] = relaxed()[k]          # remove the arm swing, then add the holding pose on top of the relaxed arm
    p = merge(p, hold, fingers_curl('L', 30), fingers_curl('R', 30))
    return p, off

@clip("Talk", 90)
def talk(t):
    ph = 2 * math.pi * t
    base, off = idle(t * 0.75)
    g1 = math.sin(ph * 2) * 0.5 + 0.5
    g2 = math.sin(ph * 3 + 1.2) * 0.5 + 0.5
    p = merge(base, {
        'RightUpperArm': (-14 - 10 * g1, 18, 6), 'RightLowerArm': (0, 0, 45 + 25 * g1), 'RightHand': (10 * g2, 0, 12 * g1),
        'LeftUpperArm': (-6 - 4 * g2, 4, 0), 'LeftLowerArm': (0, 0, -(22 + 14 * g2)),
        'Head': (2 * math.sin(ph * 4), 0, 5 * math.sin(ph * 1.5)), 'Neck': (1.5 * math.sin(ph * 4 + 0.5), 0, 0),
    })
    return p, off


@clip("Phone", 120)
def phone(t):
    ph = 2 * math.pi * t
    base, off = idle(t)
    tap = max(0, math.sin(ph * 10)) * 6
    p = merge(base, {
        'LeftUpperArm': (-26, -46, -12), 'LeftLowerArm': (0, 0, -96), 'LeftHand': (-14, 0, -10),
        'RightUpperArm': (-22, -38, 14), 'RightLowerArm': (0, 0, 88), 'RightHand': (0, 0, 8),
        'RightThumbProximal': (0, -tap, 0), 'RightThumbIntermediate': (0, -tap, 0),
        'Neck': (14, 0, 0), 'Head': (16 + 2 * math.sin(ph * 2), 0, 2 * math.sin(ph)), 'UpperChest': (3, 0, 0),
    })
    return p, off


@clip("Wait", 150)
def wait(t):
    ph = 2 * math.pi * t
    base, off = idle(t)
    look = g(t, 0.62, 0.08)
    p = merge(base, {
        'LeftUpperArm': (-16, -18, -14), 'LeftLowerArm': (0, 0, -58), 'RightUpperArm': (-16, 18, 14), 'RightLowerArm': (0, 0, 58),
        'LeftHand': (0, 0, 10), 'RightHand': (0, 0, -10),
        'Head': (8 * look, 0, -10 * g(t, 0.3, 0.1)), 'Hips': (0, 2 * math.sin(ph), 0),
    })
    return p, off


@clip("Browse", 120)
def browse(t):
    ph = 2 * math.pi * t
    base, off = idle(t)
    scan = math.sin(ph)
    chin = g(t, 0.55, 0.12)
    p = merge(base, {
        'Spine': (5, 0, 0), 'Chest': (3, 0, 6 * scan), 'Neck': (4, 0, 8 * scan), 'Head': (6 + 4 * math.sin(ph * 2), 0, 14 * scan),
        'RightUpperArm': (-30 * chin, 30 * chin, 20 * chin), 'RightLowerArm': (0, 0, 100 * chin), 'RightHand': (0, 0, 10 * chin),
    })
    return p, off


@clip("PickUp", 60, loop=False)
def pickup(t):
    reach = math.sin(min(1, t / 0.45) * math.pi * 0.5) if t < 0.55 else 1 - smoothstep(0.55, 1.0, t)
    hold = smoothstep(0.55, 1.0, t)
    base, off = idle(0.2)
    p = merge(base, {
        'Spine': (6 * reach, 0, -4 * reach), 'Chest': (4 * reach, 0, 0), 'Head': (8 * reach, 0, 0),
        'RightUpperArm': (-62 * reach - 28 * hold, 40 * reach, 10 * hold), 'RightLowerArm': (0, 0, 18 * reach + 70 * hold),
        'RightHand': (0, -10 * reach, 0),
    }, fingers_curl('R', 50 * smoothstep(0.35, 0.5, t)))
    return p, off


@clip("PlaceItems", 60, loop=False)
def place(t):
    r = math.sin(min(1.0, t / 0.5) * math.pi * 0.5) * (1 - smoothstep(0.65, 1.0, t))
    base, off = idle(0.1)
    p = merge(base, {
        'Spine': (10 * r, 0, 0), 'Chest': (6 * r, 0, 0), 'Head': (12 * r, 0, 0),
        'LeftUpperArm': (-48 * r, -26 * r, -8 * r), 'LeftLowerArm': (0, 0, -30 * r),
        'RightUpperArm': (-48 * r, 26 * r, 8 * r), 'RightLowerArm': (0, 0, 30 * r),
    })
    return p, off


@clip("Pay", 90, loop=False)
def pay(t):
    dig = g(t, 0.25, 0.12)                 # hand into the back pocket
    offer = smoothstep(0.38, 0.55, t) * (1 - smoothstep(0.82, 1.0, t))
    base, off = idle(0.4)
    p = merge(base, {
        'RightUpperArm': (22 * dig - 50 * offer, 20 * offer - 6 * dig, 8 * offer), 'RightLowerArm': (0, 0, 40 * dig + 35 * offer),
        'RightHand': (0, 0, -20 * dig), 'Chest': (0, 0, -6 * dig + 3 * offer), 'Head': (6 * offer, 0, -10 * dig),
    }, fingers_curl('R', 35 * offer))
    return p, off


@clip("LookAround", 90, loop=False)
def lookaround(t):
    a = math.sin(t * 2 * math.pi)
    base, off = idle(t)
    p = merge(base, {'Chest': (0, 0, 8 * a), 'Neck': (0, 0, 12 * a), 'Head': (-2, 0, 22 * a)})
    return p, off


@clip("OpenDoor", 36, loop=False)
def opendoor(t):
    r = math.sin(min(1.0, t / 0.4) * math.pi * 0.5) * (1 - smoothstep(0.6, 1.0, t))
    base, off = idle(0.0)
    p = merge(base, {'RightUpperArm': (-70 * r, 50 * r, 10 * r), 'RightLowerArm': (0, 0, 20 * r), 'RightHand': (-30 * r, 0, 0), 'Chest': (2 * r, 0, -8 * r)})
    return p, off


@clip("Sit", 90)
def sit(t):
    ph = 2 * math.pi * t
    br = math.sin(ph * 2)
    p = merge(relaxed(arm_down=70, elbow=40), {
        'Hips': (-4, 0, 0), 'Spine': (6 + 0.6 * br, 0, 0), 'Chest': (4 + 0.8 * br, 0, 0), 'Head': (6, 0, 4 * math.sin(ph)),
        'LeftUpperLeg': (-86, 0, -4), 'RightUpperLeg': (-86, 0, 4), 'LeftLowerLeg': (88, 0, 0), 'RightLowerLeg': (88, 0, 0),
        'LeftFoot': (-4, 0, 0), 'RightFoot': (-4, 0, 0),
        'LeftUpperArm': (-30, 64, 0), 'RightUpperArm': (-30, -64, 0), 'LeftLowerArm': (0, 0, -50), 'RightLowerArm': (0, 0, 50),
    })
    return p, Vector((0, 0.06, -0.43))


def bake_clips(arm, names=None):
    arm.animation_data_create()
    SKEL.clear(); SKEL.update(skeleton_dims(arm))
    print('[gait] leg', {S: round((SKEL[S]['knee'] - SKEL[S]['hip']).length + (SKEL[S]['ankle'] - SKEL[S]['knee']).length, 4) for S in ('Left', 'Right')}, 'hip', tuple(round(v, 3) for v in SKEL['Left']['hip']), 'knee', tuple(round(v, 3) for v in SKEL['Left']['knee']), 'ankle', tuple(round(v, 3) for v in SKEL['Left']['ankle']), 'ball', tuple(round(v, 3) for v in SKEL['Left']['ball']))
    for gname, (stride, frames) in GAITS.items():
        err, drift = gait_check(stride, frames)
        tabs = [v for kk, v in _PELVIS.items() if kk[0] == stride]
        if tabs: print(f"[gait] {gname}: pelvis height varies {1000 * (max(tabs[0]) - min(tabs[0])):.0f} mm over the cycle (lowest {1000 * max(tabs[0]):.0f} mm below standing)")
        print(f"[gait] {gname}: stride {stride} m, {stride / (frames / 30):.2f} m/s, leg-solve error {err * 1000:.2f} mm, planted-foot drift {drift * 1000:.2f} mm")
    made = []
    for name, (frames, loop, fn) in CLIPS.items():
        if names and name not in names:
            continue
        act = bpy.data.actions.new(name)
        act.use_fake_user = True
        arm.animation_data.action = act
        step = 1 if name in ('Walk', 'WalkSlow', 'WalkFast', 'CarryWalk', 'TurnStep') else (3 if frames <= 60 else 5)   # gaits: every frame, so planted feet stay planted
        fr = list(range(0, frames + 1, step))
        if fr[-1] != frames:
            fr.append(frames)
        for f in fr:
            t = (f / frames) if not loop else (f % frames) / frames
            if not loop:
                t = min(1.0, f / frames)
            pose, off = fn(t)
            key_pose(arm, f + 1, pose, off)
        act.frame_range = (1, frames + 1)
        act.use_frame_range = True
        made.append(act)
    # rest/bind pose stays as the T-pose; no action assigned on export of the character meshes
    arm.animation_data.action = None
    return made
