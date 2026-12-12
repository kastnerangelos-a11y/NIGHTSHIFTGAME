"""
NIGHT SHIFT - human anatomy generator.

Body: a joint graph turned into a quad mesh with the Skin modifier, subdivided, then shaped with anatomical
displacement fields (glutes, chest, belly, calves, scapulae). Head: a quad sphere sculpted with landmark-driven
displacement fields (sockets, brow, nose, cheekbones, lips, chin, jaw), separate eyeballs, parametric eyelids
with a blink shape key, and modelled ears. All dimensions in metres, character faces -Y, feet at z = 0.
"""
import bpy, bmesh, math
import numpy as np
from mathutils import Vector, Matrix, noise
from mathutils.bvhtree import BVHTree
from ns_common import *

BASE_H = 1.78


# ======================================================================================== skeleton

def joints(P):
    """Joint graph for the body mesh AND the armature. Returns {name: (pos, (rx, ry), parent)}."""
    H = P['height'] / BASE_H
    fem = P.get('female', False)
    sw = P.get('shoulders', 0.9 if fem else 1.0)
    hw = P.get('hips', 1.08 if fem else 1.0)
    b = P.get('build', 1.0)          # limb / torso girth
    belly = P.get('belly', 0.0)
    hand = P.get('hand', 0.92 if fem else 1.0)
    J = {}

    def add(n, parent, p, r):
        J[n] = (Vector(p) * 1.0, (r[0], r[1]), parent)

    # spine (radii: x = side to side, y = front to back)
    add('pelvis', None, (0, 0.0, 0.95), (0.150 * hw * b, 0.112 * b))
    add('waist', 'pelvis', (0, 0.0, 1.06), ((0.128 if fem else 0.138) * b + belly * 0.04, 0.098 * b + belly * 0.05))
    add('belly', 'waist', (0, -0.005, 1.17), (0.142 * b + belly * 0.035, 0.103 * b + belly * 0.045))
    add('chest', 'belly', (0, 0.0, 1.29), (0.160 * sw * b, 0.112 * b))
    add('chest_up', 'chest', (0, 0.012, 1.39), (0.165 * sw * b, 0.098 * b))
    add('neck_base', 'chest_up', (0, 0.022, 1.475), (0.060 * (0.88 if fem else 1.0), 0.058 * (0.9 if fem else 1.0)))
    add('neck_top', 'neck_base', (0, 0.03, 1.585), (0.052 * (0.88 if fem else 1.0), 0.054 * (0.9 if fem else 1.0)))
    for s, side in ((1, 'L'), (-1, 'R')):
        # leg
        add(f'hip{side}', 'pelvis', (s * 0.088 * hw, 0.0, 0.905), (0.092 * b, 0.094 * b))
        add(f'thigh{side}', f'hip{side}', (s * 0.094 * hw, -0.004, 0.72), (0.078 * b, 0.080 * b))
        add(f'knee{side}', f'thigh{side}', (s * 0.097, 0.0, 0.50), (0.052 * b, 0.055 * b))
        add(f'calf{side}', f'knee{side}', (s * 0.098, 0.012, 0.37), (0.054 * b, 0.060 * b))
        add(f'shin{side}', f'calf{side}', (s * 0.098, 0.014, 0.22), (0.040 * b, 0.042 * b))
        add(f'ankle{side}', f'shin{side}', (s * 0.098, 0.022, 0.085), (0.033, 0.036))
        add(f'ball{side}', f'ankle{side}', (s * 0.102, -0.10, 0.028), (0.042, 0.020))
        add(f'toe{side}', f'ball{side}', (s * 0.104, -0.168, 0.022), (0.036, 0.015))
        # arm (T pose along +-X)
        add(f'clav{side}', 'chest_up', (s * 0.085 * sw, 0.018, 1.43), (0.060, 0.058))
        add(f'shoulder{side}', f'clav{side}', (s * 0.175 * sw, 0.02, 1.425), (0.056 * b, 0.058 * b))
        add(f'uarm{side}', f'shoulder{side}', (s * (0.175 * sw + 0.13), 0.02, 1.425), (0.046 * b, 0.048 * b))
        add(f'elbow{side}', f'uarm{side}', (s * (0.175 * sw + 0.27), 0.02, 1.425), (0.034 * b, 0.036 * b))
        add(f'farm{side}', f'elbow{side}', (s * (0.175 * sw + 0.36), 0.02, 1.425), (0.037 * b, 0.033 * b))
        ex = 0.175 * sw + 0.27
        wx = ex + 0.25 * (0.94 if fem else 1.0)
        add(f'wrist{side}', f'farm{side}', (s * wx, 0.02, 1.425), (0.026 * hand, 0.019 * hand))
        add(f'palm{side}', f'wrist{side}', (s * (wx + 0.045 * hand), 0.02, 1.423), (0.040 * hand, 0.015 * hand))
        # fingers: index (front, -y) ... little (back)
        fy = [-0.024, -0.008, 0.008, 0.023]
        lens = [(0.044, 0.026, 0.021), (0.048, 0.029, 0.023), (0.045, 0.028, 0.022), (0.035, 0.021, 0.019)]
        rad = [0.0098, 0.0102, 0.0096, 0.0084]
        names = ['Index', 'Middle', 'Ring', 'Little']
        for fi in range(4):
            kx = wx + (0.088 - abs(fi - 1.3) * 0.006) * hand
            p = Vector((s * kx, 0.02 + fy[fi] * hand, 1.423))
            add(f'{names[fi]}0{side}', f'palm{side}', p, (rad[fi] * hand * 1.08, rad[fi] * hand))
            for k in range(3):
                p = p + Vector((s * lens[fi][k] * hand, 0, -0.002))
                r = rad[fi] * hand * (0.92 - 0.1 * k)
                add(f'{names[fi]}{k + 1}{side}', f'{names[fi]}{k}{side}', p, (r, r * 0.95))
        tb = Vector((s * (wx + 0.012 * hand), 0.02 - 0.018 * hand, 1.414))
        add(f'Thumb0{side}', f'wrist{side}', tb, (0.016 * hand, 0.015 * hand))
        tl = [(0.030, -0.022), (0.026, -0.016), (0.022, -0.012)]
        p = tb
        for k in range(3):
            p = p + Vector((s * tl[k][0] * hand, tl[k][1] * hand, -0.004))
            r = 0.0115 * hand * (0.95 - 0.1 * k)
            add(f'Thumb{k + 1}{side}', f'Thumb{k}{side}', p, (r, r))

    # global scale to the character's height (radii scale less: tall people are not proportionally wider)
    out = {}
    for n, (p, r, par) in J.items():
        out[n] = (Vector((p.x * H, p.y * H, p.z * H)), (r[0] * (0.5 + 0.5 * H), r[1] * (0.5 + 0.5 * H)), par)
    return out


# ======================================================================================== body mesh

def push(verts, center, radius, amount, direction=None, side_check=True):
    """Gaussian displacement field. direction None = along vertex normal."""
    c = Vector(center); r = Vector(radius)
    d = Vector(direction).normalized() if direction is not None else None
    for v in verts:
        q = v.co - c
        e = (q.x / r.x) ** 2 + (q.y / r.y) ** 2 + (q.z / r.z) ** 2
        if e > 9.0:
            continue
        w = math.exp(-e)
        if d is None:
            v.co += v.normal * (amount * w)
        else:
            if side_check and v.normal.dot(d) < -0.15:
                continue
            v.co += d * (amount * w)


def build_body(P, J):
    names = list(J.keys())
    idx = {n: i for i, n in enumerate(names)}
    verts = [J[n][0] for n in names]
    edges = [(idx[J[n][2]], idx[n]) for n in names if J[n][2] is not None]
    me = bpy.data.meshes.new("BodySkel")
    me.from_pydata([tuple(v) for v in verts], edges, [])
    ob = link(bpy.data.objects.new("Body", me))
    sk = ob.modifiers.new("Skin", 'SKIN')
    sk.branch_smoothing = 0.6
    sk.use_smooth_shade = True
    sv = me.skin_vertices[0].data
    for n, i in idx.items():
        sv[i].radius = J[n][1]
    sv[idx['pelvis']].use_root = True
    sub = ob.modifiers.new("Sub", 'SUBSURF')
    sub.levels = 2
    sub.render_levels = 2
    apply_modifiers(ob)

    bm = bm_from_obj(ob)
    bm.normal_update()
    H = P['height'] / BASE_H
    fem = P.get('female', False)
    V = bm.verts
    s = H
    # anatomy fields
    for x in (1, -1):
        push(V, (x * 0.072 * s, 0.085 * s, 0.875 * s), (0.07 * s, 0.06 * s, 0.07 * s), (0.030 if fem else 0.022), (0, 1, -0.2))   # glutes
        push(V, (x * 0.098 * s, 0.05 * s, 0.38 * s), (0.04 * s, 0.04 * s, 0.07 * s), 0.012, (0, 1, 0))                          # calves
        push(V, (x * 0.10 * s, -0.045 * s, 0.70 * s), (0.05 * s, 0.05 * s, 0.10 * s), 0.008, (0, -1, 0))                       # quads
        push(V, (x * 0.07 * s, 0.10 * s, 1.36 * s), (0.05 * s, 0.04 * s, 0.07 * s), 0.008, (0, 1, 0))                           # scapulae
        push(V, (x * 0.19 * s, 0.02 * s, 1.43 * s), (0.05 * s, 0.05 * s, 0.05 * s), 0.008, None)                                # deltoids
        if fem:
            push(V, (x * 0.082 * s, -0.10 * s, 1.30 * s), (0.055 * s, 0.05 * s, 0.05 * s), 0.040 * P.get('bust', 1.0), (0, -1, -0.25))
        else:
            push(V, (x * 0.075 * s, -0.10 * s, 1.335 * s), (0.06 * s, 0.05 * s, 0.045 * s), 0.010, (0, -1, 0))                 # pecs
        push(V, (x * 0.165 * s, -0.01 * s, 1.475 * s), (0.06 * s, 0.05 * s, 0.03 * s), -0.006, (0, 0, 1))                      # slope of the trapezius
    if P.get('belly', 0) > 0:
        push(V, (0, -0.11 * s, 1.07 * s), (0.10 * s, 0.06 * s, 0.09 * s), 0.035 * P['belly'], (0, -1, 0.1))
    push(V, (0, 0.10 * s, 1.08 * s), (0.08 * s, 0.05 * s, 0.10 * s), -0.010, (0, 1, 0))                                       # lumbar curve
    bm.normal_update()
    bm.to_mesh(ob.data)
    bm.free()
    smooth_shade(ob)
    return ob


# ======================================================================================== head

def head_frame(P, J):
    """Head centre (world) and size. The neck top joint sits inside the lower skull."""
    hs = P.get('head', 1.0) * (0.96 if P.get('female') else 1.0)
    top = P['height']
    hh = 0.113 * hs
    c = Vector((0, J['neck_top'][0].y - 0.02, top - hh))
    return c, hs


def head_landmarks(P, hs):
    """Feature points in head-local metres (y < 0 = face)."""
    L = {}
    es = P.get('eye_spacing', 1.0)
    L['eye'] = Vector((0.0315 * es * hs, -0.071 * hs, 0.004 * hs))
    L['mouth_z'] = -0.059 * hs
    L['brow_z'] = 0.027 * hs
    L['nose_tip'] = Vector((0, -0.108 * hs * P.get('nose_len', 1.0), -0.025 * hs))
    return L


def build_head(P, J, cuts=22):
    c, hs = head_frame(P, J)
    W = 0.074 * hs * P.get('head_w', 1.0)
    D = 0.097 * hs
    Hh = 0.113 * hs
    fem = P.get('female', False)
    age = P.get('age', 0.3)                 # 0 young .. 1 very old
    L = head_landmarks(P, hs)

    bm = bmesh.new()
    bmesh.ops.create_cube(bm, size=2.0)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=cuts, use_grid_fill=True)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
    # Anatomical profiles over normalised height zt (-1 chin .. +1 crown): width, face depth, skull depth.
    jt = P.get('jaw_taper', 0.34 if fem else 0.26)
    chin_fwd = P.get('chin_fwd', 1.0)
    wk = [(-1.0, 0.60 - jt * 0.3), (-0.72, 0.87 - jt * 0.42), (-0.40, 0.93 - jt * 0.2), (-0.10, 0.965), (0.25, 1.02), (0.60, 1.04), (1.0, 1.0)]
    fk = [(-1.0, 0.72 * chin_fwd), (-0.78, 0.93 * chin_fwd), (-0.50, 0.955), (-0.20, 0.93), (0.05, 0.94), (0.40, 1.0), (0.75, 0.985), (1.0, 0.92)]
    bk = [(-1.0, 0.10), (-0.70, 0.30), (-0.40, 0.66), (-0.10, 0.98), (0.20, 1.08), (0.55, 1.06), (0.85, 0.98), (1.0, 0.92)]

    def prof(keys, z):
        for i in range(len(keys) - 1):
            z0, a0 = keys[i]; z1, a1 = keys[i + 1]
            if z <= z1:
                t = (z - z0) / (z1 - z0)
                t = t * t * (3 - 2 * t)
                return a0 + (a1 - a0) * t
        return keys[-1][1]

    for v in bm.verts:
        n = v.co.normalized()
        zt = n.z
        env = max(0.0, 1 - zt * zt) ** 0.40 if zt > 0 else max(0.0, 1 - zt * zt) ** 0.32
        rho = math.hypot(n.x, n.y)
        if rho < 1e-6:
            v.co = Vector((0, 0, Hh * zt)); continue
        sphi, cphi = n.x / rho, -n.y / rho          # cphi > 0 = toward the face
        front = cphi > 0
        a = D * env * prof(fk if front else bk, zt)
        bw = W * env * prof(wk, zt)
        p = 2.7 if front else 2.1
        r = 1.0 / ((abs(cphi) ** p + abs(sphi) ** p) ** (1.0 / p))
        v.co = Vector((bw * sphi * r, -a * cphi * r, Hh * zt))
    bm.normal_update()
    # sculpt-by-field (subdivide first so small features have vertices)
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True, smooth=1.0)
    bm.normal_update()
    V = bm.verts
    ex, ey, ez = L['eye']
    nl = P.get('nose_len', 1.0); nw = P.get('nose_w', 1.0); nb = P.get('nose_bridge', 1.0)
    lip = P.get('lips', 1.0); chin = P.get('chin', 1.0); brow = P.get('brow', 1.0); cheek = P.get('cheek', 1.0)
    for sx in (1, -1):
        push(V, (sx * ex * 1.02, ey - 0.018 * hs, L['brow_z']), (0.022 * hs, 0.02 * hs, 0.0075 * hs), 0.0055 * hs * brow, (0, -1, 0.25))
        push(V, (sx * 0.051 * hs, -0.068 * hs, -0.010 * hs), (0.02 * hs, 0.03 * hs, 0.014 * hs), 0.0065 * hs * cheek, None)  # cheekbone
        push(V, (sx * 0.047 * hs, -0.07 * hs, -0.046 * hs), (0.018 * hs, 0.03 * hs, 0.016 * hs), -0.004 * hs * (0.4 + age), None)  # cheek hollow
        push(V, (sx * 0.06 * hs, -0.03 * hs, -0.078 * hs), (0.013 * hs, 0.022 * hs, 0.013 * hs), 0.004 * hs * P.get('jaw', 1.0), (sx, 0, -0.2))  # jaw angle
        push(V, (sx * 0.07 * hs, -0.04 * hs, 0.032 * hs), (0.012 * hs, 0.02 * hs, 0.016 * hs), -0.003 * hs, None)     # temples
        push(V, (sx * 0.0125 * hs * nw, -0.094 * hs, -0.031 * hs), (0.0062 * hs * nw, 0.02 * hs, 0.0062 * hs), 0.0068 * hs, (sx * 0.35, -1, 0))  # alae
        push(V, (sx * 0.0068 * hs, -0.104 * hs * nl, -0.0365 * hs), (0.003 * hs, 0.012 * hs, 0.002 * hs), -0.0022 * hs, (0, 0.3, 1))  # nostrils
        push(V, (sx * 0.024 * hs, -0.088 * hs, L['mouth_z']), (0.004 * hs, 0.02 * hs, 0.004 * hs), -0.0022 * hs, None)  # mouth corners
        push(V, (sx * 0.0048 * hs, -0.1 * hs, -0.045 * hs), (0.0024 * hs, 0.02 * hs, 0.005 * hs), 0.0011 * hs, (0, -1, 0))  # philtrum ridges
        if age > 0.35:
            push(V, (sx * 0.022 * hs, -0.094 * hs, -0.041 * hs), (0.0035 * hs, 0.02 * hs, 0.011 * hs), -0.003 * hs * age, None)  # nasolabial fold
    # midline: forehead, glabella, nose, muzzle, lips, chin
    push(V, (0, -0.09 * hs, 0.055 * hs), (0.05 * hs, 0.03 * hs, 0.03 * hs), 0.003 * hs, (0, -1, 0))
    push(V, (0, -0.095 * hs, 0.022 * hs), (0.010 * hs, 0.02 * hs, 0.008 * hs), 0.002 * hs * brow, (0, -1, 0))
    push(V, (0, -0.092 * hs, 0.010 * hs), (0.0072 * hs * nb, 0.03 * hs, 0.012 * hs), 0.0065 * hs * nb, (0, -1, 0))
    push(V, (0, -0.098 * hs, -0.008 * hs), (0.0068 * hs * nw, 0.03 * hs, 0.014 * hs), 0.0095 * hs * nl, (0, -1, 0))
    push(V, (0, -0.103 * hs, -0.025 * hs), (0.0088 * hs * nw, 0.03 * hs, 0.0085 * hs), 0.0135 * hs * nl * P.get('nose_tip', 1.0), (0, -1, 0.05))
    push(V, (0, -0.10 * hs, -0.035 * hs), (0.005 * hs, 0.02 * hs, 0.004 * hs), 0.004 * hs, (0, -1, 0))                 # columella
    push(V, (0, -0.09 * hs, -0.052 * hs), (0.030 * hs, 0.03 * hs, 0.026 * hs), 0.0035 * hs, (0, -1, 0))               # muzzle
    push(V, (0, -0.098 * hs, -0.0515 * hs), (0.019 * hs, 0.02 * hs, 0.0055 * hs), 0.0042 * hs * lip, (0, -1, 0.15))  # upper lip
    push(V, (0, -0.097 * hs, -0.066 * hs), (0.017 * hs, 0.02 * hs, 0.0062 * hs), 0.0048 * hs * lip, (0, -1, -0.1))   # lower lip
    push(V, (0, -0.104 * hs, L['mouth_z']), (0.023 * hs, 0.03 * hs, 0.0021 * hs), -0.0026 * hs, (0, -1, 0))            # lip line
    push(V, (0, -0.10 * hs, -0.081 * hs), (0.015 * hs, 0.02 * hs, 0.0045 * hs), -0.0022 * hs, (0, -1, 0))             # mentolabial sulcus
    push(V, (0, -0.094 * hs, -0.099 * hs), (0.018 * hs * P.get('chin_w', 1.0), 0.03 * hs, 0.014 * hs), 0.0085 * hs * chin, (0, -1, -0.3))
    bm.normal_update()
    conform_eyes(bm, P, L, hs)
    bm.normal_update()
    for v in bm.verts:
        v.co += c
    head = obj_from_bmesh("Head", bm)

    ears = build_ears(P, c, W, hs)
    lids = build_lids(P, c, L, hs)
    head = join([head, ears], "Head")
    smooth_shade(head)
    smooth_shade(lids)
    eyes = build_eyes(P, c, L, hs)
    return head, eyes + [lids], c, hs, L


def build_ears(P, c, W, hs):
    bm = bmesh.new()
    rings, segs = 7, 22
    es = P.get('ears', 1.0)
    a, b = 0.031 * hs * es, 0.0185 * hs * es
    for side in (1, -1):
        grid = []
        for i in range(rings + 1):
            r = i / rings
            row = []
            for j in range(segs):
                t = j / segs * 2 * math.pi
                # ear outline: wider at top, lobe at the bottom
                ry = b * (1.0 + 0.15 * math.sin(t))
                yy = math.cos(t) * ry * r
                zz = math.sin(t) * a * r
                if math.sin(t) < -0.5:
                    yy *= 0.8
                # relief: concha bowl, antihelix ridge, helix rim curling back
                h = (-0.0045 * (1 - smoothstep(0.0, 0.5, r)) + 0.0022 * math.exp(-((r - 0.62) / 0.12) ** 2)
                     + 0.0055 * math.exp(-((r - 0.9) / 0.08) ** 2) - 0.002 * smoothstep(0.95, 1.0, r))
                if math.sin(t) < -0.6:
                    h *= 0.4  # lobe is flat
                row.append(bm.verts.new((h, yy, zz)))
            grid.append(row)
        for i in range(rings):
            for j in range(segs):
                bm.faces.new((grid[i][j], grid[i][(j + 1) % segs], grid[i + 1][(j + 1) % segs], grid[i + 1][j]))
        bm.normal_update()
        ear = obj_from_bmesh("Ear", bm)
        sol = ear.modifiers.new("Solid", 'SOLIDIFY'); sol.thickness = 0.0035 * hs; sol.offset = -1
        sub = ear.modifiers.new("Sub", 'SUBSURF'); sub.levels = 1
        apply_modifiers(ear)
        # stick out ~18 deg, tilt back ~15 deg, sit just behind the jaw hinge
        ear.matrix_world = (Matrix.Translation(c + Vector((side * W * 0.93, 0.008 * hs, -0.006 * hs)))
                            @ Matrix.Rotation(math.radians(side * -18), 4, 'Z') @ Matrix.Rotation(math.radians(-15), 4, 'X')
                            @ Matrix.Scale(side, 4, Vector((1, 0, 0))))
        set_active(ear)
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        if side == -1:
            bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.flip_normals(); bpy.ops.object.mode_set(mode='OBJECT')
        if side == 1:
            first = ear
        else:
            second = ear
        bm = bmesh.new()
    bm.free()
    return join([first, second], "Ears")


def eye_radii(P, hs):
    er = 0.0123 * hs * P.get('eye_size', 1.0)
    return er, er * 1.10


def conform_eyes(bm, P, L, hs):
    """Skin around each eye flows onto the eyeball sphere (lid surface); inside the almond opening it tucks
    behind the eyeball, so the eye reads as set into the face instead of a ball in a crater."""
    er, rl = eye_radii(P, hs)
    lp = lid_params(P)
    for side in (1, -1):
        ec = Vector((side * L['eye'].x, L['eye'].y, L['eye'].z))
        for v in bm.verts:
            d = v.co - ec
            r = d.length
            if r > 0.034 * hs or r < 1e-6:
                continue
            dr = d / r
            if dr.y > 0.2:
                continue
            ang = math.degrees(math.acos(max(-1, min(1, -dr.y))))
            w = 1.0 - smoothstep(48, 88, ang)
            w *= 1.0 - smoothstep(0.022 * hs, 0.034 * hs, r)
            if w <= 0:
                continue
            alpha = math.atan2(dr.x * side, -dr.y)
            s = alpha / math.radians(78)
            beta = math.asin(max(-1, min(1, dr.z)))
            inside = abs(s) < 0.92 and math.asin(max(-0.95, min(0.95, lp['lower'](s)))) < beta < math.asin(max(-0.95, min(0.95, lp['upper'](s))))
            target = er * 0.75 if inside else rl * 0.985
            v.co = ec + dr * (r + (target - r) * w)


def lid_params(P):
    op = P.get('eye_open', 1.0)
    return dict(upper=lambda s: 0.30 * op - 0.42 * s * s, lower=lambda s: -0.50 * op + 0.22 * s * s)


def build_lids(P, c, L, hs):
    """Parametric eyelid sheets around each eyeball. Shape key 'Blink' closes the upper lid onto the lower."""
    er, rl = eye_radii(P, hs)
    rl *= 1.012
    lp = lid_params(P)
    cols, rows = 20, 5
    bm = bmesh.new()
    blink = {}
    for side in (1, -1):
        ec = c + Vector((side * L['eye'].x, L['eye'].y, L['eye'].z))
        for which in ('upper', 'lower'):
            grid = []
            for i in range(cols + 1):
                s = -1 + 2 * i / cols
                alpha = s * math.radians(74)
                edge = math.asin(max(-0.95, min(0.95, lp[which](s))))
                # a narrow lid band: it starts at the opening and sinks into the skin ~30 degrees further out
                bmax = edge + math.radians(34 if which == 'upper' else -26)
                col = []
                for k in range(rows + 1):
                    f = k / rows
                    beta = edge + (bmax - edge) * f
                    rr = rl * (0.955 if k == 0 else 1.0 + 0.035 * math.sin(f * math.pi * 0.8) - 0.03 * f * f)
                    d = Vector((math.sin(alpha) * math.cos(beta), -math.cos(alpha) * math.cos(beta), math.sin(beta)))
                    d.x *= side
                    v = bm.verts.new(ec + d * rr)
                    col.append(v)
                    if which == 'upper':
                        # blink: edge travels down to the lower lid line, the top stays
                        lo = math.asin(max(-0.95, min(0.95, lp['lower'](s)))) + math.radians(2)
                        b2 = lo + (bmax - lo) * (f ** 1.25)
                        d2 = Vector((math.sin(alpha) * math.cos(b2), -math.cos(alpha) * math.cos(b2), math.sin(b2)))
                        d2.x *= side
                        blink[v] = ec + d2 * rr
                grid.append(col)
            for i in range(cols):
                for k in range(rows):
                    q = (grid[i][k], grid[i + 1][k], grid[i + 1][k + 1], grid[i][k + 1])
                    f = bm.faces.new(q if (which == 'upper') == (side == 1) else q[::-1])
                    f.material_index = 1 if k == 0 else 0      # dark lash line on the lid edge
    bm.normal_update()
    centres = [c + Vector((sd * L['eye'].x, L['eye'].y, L['eye'].z)) for sd in (1, -1)]
    for f in bm.faces:
        fc = f.calc_center_median()
        ec = min(centres, key=lambda e: (e - fc).length)
        if f.normal.dot(fc - ec) < 0:
            f.normal_flip()
    order = list(bm.verts)
    targets = [blink.get(v, v.co.copy()) for v in order]
    lash = [f.index for f in bm.faces if f.material_index == 1]
    ob = obj_from_bmesh("Lids", bm)
    ob["lash_faces"] = lash
    ob.shape_key_add(name="Basis")
    kb = ob.shape_key_add(name="Blink")
    for i, t in enumerate(targets):
        kb.data[i].co = t
    kb.value = 0.0          # Blender 5.x creates new keys at 1.0
    return ob


def build_eyes(P, c, L, hs):
    er = 0.0123 * hs * P.get('eye_size', 1.0)
    objs = []
    for side in (1, -1):
        bm = bmesh.new()
        bmesh.ops.create_uvsphere(bm, u_segments=24, v_segments=16, radius=er)
        # pole forward (-Y), planar UV from the front
        rot = Matrix.Rotation(math.radians(90), 4, 'X')
        bmesh.ops.transform(bm, matrix=rot, verts=bm.verts)
        uvl = bm.loops.layers.uv.new("UVMap")
        for f in bm.faces:
            for lo in f.loops:
                co = lo.vert.co
                lo[uvl].uv = (0.5 + co.x / (2 * er), 0.5 + co.z / (2 * er))
        ec = c + Vector((side * L['eye'].x, L['eye'].y, L['eye'].z))
        for v in bm.verts:
            v.co += ec
        ob = obj_from_bmesh("Eye" + ("L" if side == 1 else "R"), bm)
        smooth_shade(ob)
        objs.append(ob)
    return objs


# ======================================================================================== textures

def skin_textures(P, out_dir, cid, hs, L, hair_mask=None, size=1024, seed=1):
    """Face texture in cylindrical projection: u = angle (front 0.5), v = height over head-local z -0.13..0.13."""
    rng = np.random.default_rng(seed)
    N = size
    skin = srgb_to_linear(P['skin'])
    v = np.linspace(0, 1, N)[:, None] * np.ones((1, N))
    u = np.ones((N, 1)) * np.linspace(0, 1, N)[None, :]
    th = (u - 0.5) * 2 * math.pi
    zz = -0.13 + v * 0.26
    R = 0.085

    def blob(t0, z0, rt, rz):
        return np.exp(-(((th - t0) * R / rt) ** 2 + ((zz - z0) / rz) ** 2))

    def sym(t0, z0, rt, rz):
        return np.maximum(blob(t0, z0, rt, rz), blob(-t0, z0, rt, rz))

    n1 = fbm(N, 6, 5, rng)
    n2 = fbm(N, 48, 3, rng)
    col = np.ones((N, N, 3), np.float32) * skin
    col *= (0.94 + 0.10 * n1)[..., None]
    col *= (0.97 + 0.05 * n2)[..., None]
    red = np.array([1.0, 0.62, 0.58])
    flush = P.get('flush', 1.0)
    eye_t = math.atan2(L['eye'].x, -L['eye'].y)
    m = 0.28 * sym(0.62, -0.02 * hs, 0.028, 0.03) * flush + 0.30 * blob(0, -0.025 * hs, 0.012, 0.012) * flush \
        + 0.25 * sym(math.pi / 2, -0.005, 0.03, 0.03)
    col = col * (1 - m[..., None]) + (col * red) * m[..., None]
    # lips
    lw = 0.023 * hs / 0.1
    lipm = np.clip(1 - ((th / lw) ** 2), 0, 1) ** 0.5 * (smoothstep(-0.0725 * hs, -0.0665 * hs, zz) * (1 - smoothstep(-0.0505 * hs, -0.046 * hs, zz)))
    lipc = srgb_to_linear(P.get('lip_color', (P['skin'][0] * 0.86, P['skin'][1] * 0.64, P['skin'][2] * 0.62)))
    lipm = np.clip(lipm * 1.6, 0, 1) * P.get('lip_tint', 0.5)
    col = col * (1 - lipm[..., None]) + lipc * lipm[..., None]
    linem = np.clip(1 - (th / lw) ** 2, 0, 1) * np.exp(-((zz - L['mouth_z']) / 0.0009) ** 2)
    col *= (1 - 0.5 * linem)[..., None]
    # tired eyes
    bags = P.get('tired', 0.3)
    m = bags * 0.35 * sym(eye_t, L['eye'].z - 0.013 * hs, 0.012, 0.006)
    col = col * (1 - m[..., None]) + (col * np.array([0.72, 0.62, 0.70])) * m[..., None]
    # stubble / beard shadow
    st = P.get('stubble', 0.0)
    if st > 0:
        jaw = smoothstep(-0.03 * hs, -0.055 * hs, zz) * (1 - smoothstep(1.15, 1.45, np.abs(th)))
        upper = np.exp(-((zz + 0.043 * hs) / 0.005) ** 2) * (np.abs(th) < 0.25)
        mask = np.clip(jaw + upper, 0, 1) * (1 - lipm)
        dots = (rng.random((N, N)) < 0.35 * st).astype(np.float32)
        dots = np.clip(dots * 0.7 + fbm(N, 64, 2, rng) * 0.3, 0, 1)
        sc = srgb_to_linear(P.get('beard_color', P.get('hair_color', (0.1, 0.08, 0.07))))
        k = (mask * st * (0.35 + 0.65 * dots))[..., None] * 0.55
        col = col * (1 - k) + sc * k
    # eyebrows (painted strands)
    bc = srgb_to_linear(P.get('brow_color', P.get('hair_color', (0.15, 0.1, 0.07))))
    bt0, bt1 = 0.12, 0.66
    for sgn in (1, -1):
        tt = sgn * th
        f = np.clip((tt - bt0) / (bt1 - bt0), 0, 1)
        inside = ((tt > bt0) & (tt < bt1)).astype(np.float32)
        zc = L['brow_z'] + 0.006 * hs * np.sin(f * math.pi * 0.9) - 0.002 * hs * f
        thick = (0.0055 - 0.0035 * f) * hs * P.get('brow_thick', 1.0)
        bm = inside * np.exp(-((zz - zc) / thick) ** 4)
        strands = fbm(N, 90, 2, rng, aspect=(1.0, 0.25))
        bm *= np.clip(0.55 + 0.6 * strands, 0, 1)
        col = col * (1 - bm[..., None] * 0.9) + bc * (bm[..., None] * 0.9)
    # scalp under the hair, so hairline gaps read as hair
    if hair_mask is not None:
        hm = hair_mask(th, zz)
        hc = srgb_to_linear(P.get('hair_color', (0.15, 0.1, 0.07))) * 0.8
        col = col * (1 - hm[..., None] * 0.9) + hc * (hm[..., None] * 0.9)
    # age spots
    if P.get('age', 0) > 0.6:
        spots = (fbm(N, 30, 3, rng) > 0.72).astype(np.float32) * 0.15
        col *= (1 - spots)[..., None]

    # height for the normal map: pores, wrinkles
    hgt = fbm(N, 220, 2, rng) * 0.12
    age = P.get('age', 0.3)
    if age > 0.4:
        fh = (zz > 0.035 * hs) & (zz < 0.07 * hs) & (np.abs(th) < 0.7)
        wob = fbm(N, 12, 2, rng) * 0.004
        hgt += fh * np.sin((zz + wob) * 700) * 0.18 * (age - 0.3)
        for sgn in (1, -1):
            dt = sgn * th - 0.74
            crow = np.exp(-((dt * R) / 0.007) ** 2) * np.exp(-((zz - 0.004 * hs) / 0.01) ** 2)
            hgt += crow * np.sin((zz + dt * R * 0.4) * 1400) * 0.25 * age
    nrm = normal_from_height(hgt, 2.0)
    a = save_png(col_to_srgb(col), f"{out_dir}/{cid}_Face_Albedo.png")
    b = save_png(nrm, f"{out_dir}/{cid}_Face_Normal.png")
    # body skin tile (same tone, no features)
    bcol = np.ones((512, 512, 3), np.float32) * skin * (0.95 + 0.08 * fbm(512, 8, 4, rng))[..., None]
    save_png(col_to_srgb(bcol), f"{out_dir}/{cid}_Skin_Albedo.png")
    save_png(normal_from_height(fbm(512, 160, 2, rng) * 0.08, 2.0), f"{out_dir}/{cid}_Skin_Normal.png")


def col_to_srgb(c):
    c = np.clip(c, 0, 1)
    return np.where(c <= 0.0031308, c * 12.92, 1.055 * np.power(c, 1 / 2.4) - 0.055)


def eye_texture(P, out_dir, cid, seed=3):
    rng = np.random.default_rng(seed)
    N = 256
    y, x = np.mgrid[0:N, 0:N] / (N - 1) - 0.5
    r = np.sqrt(x * x + y * y)
    ang = np.arctan2(y, x)
    sclera = np.array([0.80, 0.77, 0.73])
    col = np.ones((N, N, 3)) * sclera
    veins = np.clip(fbm(N, 20, 3, rng) - 0.55, 0, 1) * smoothstep(0.25, 0.48, r) * 1.5
    col = col * (1 - veins[..., None] * 0.4) + np.array([0.7, 0.3, 0.3]) * veins[..., None] * 0.4
    iris_r, pupil_r = 0.235, 0.08 * P.get('pupil', 1.0)
    ic = np.array(P.get('iris', (0.32, 0.22, 0.12)))
    streak = 0.75 + 0.35 * np.sin(ang * 40 + fbm(N, 24, 2, rng) * 6)
    irisc = ic[None, None, :] * (streak * (0.75 + 0.5 * smoothstep(iris_r, pupil_r, r)))[..., None]
    m = (r < iris_r).astype(float)
    col = col * (1 - m[..., None]) + irisc * m[..., None]
    limbal = np.exp(-((r - iris_r) / 0.012) ** 2) * 0.7
    col *= (1 - limbal)[..., None]
    col[r < pupil_r] = 0.015
    save_png(col, f"{out_dir}/{cid}_Eye_Albedo.png")
