"""
Automatic checks on a finished character (run before export; the result is stored in the metadata and a failed
check fails the build). These are technical checks - the visual judgement is done on the preview renders.
"""
import bpy, os
import numpy as np
import nsc_env as env

REQUIRED_KEYS = ("Blink", "MouthOpen", "Smile", "Friendly", "Tired", "Confused", "Nervous", "Surprised", "Concerned", "Annoyed",
                 "V_AA", "V_E", "V_O", "V_U", "V_MBP", "V_FV")
REQUIRED_BONES = ("Hips", "Spine", "Chest", "UpperChest", "Neck", "Head", "LeftEye", "RightEye",
                  "LeftShoulder", "LeftUpperArm", "LeftLowerArm", "LeftHand", "RightShoulder", "RightUpperArm", "RightLowerArm", "RightHand",
                  "LeftUpperLeg", "LeftLowerLeg", "LeftFoot", "LeftToes", "RightUpperLeg", "RightLowerLeg", "RightFoot", "RightToes",
                  "LeftThumbProximal", "LeftIndexProximal", "LeftMiddleProximal", "LeftRingProximal", "LeftLittleProximal",
                  "RightThumbProximal", "RightIndexProximal", "RightMiddleProximal", "RightRingProximal", "RightLittleProximal")


def validate(cid, spec, rig, meshes, manifest, tri_budget=90000):
    checks = []

    def add(name, ok, detail=""):
        checks.append(dict(check=name, ok=bool(ok), detail=str(detail)))

    bones = set(b.name for b in rig.data.bones)
    missing = [b for b in REQUIRED_BONES if b not in bones]
    add("humanoid bones present", not missing, missing or f"{len(bones)} bones")
    body = next((m for m in meshes if m.name.endswith("Body")), None)
    add("body mesh exists", body is not None)
    if body:
        keys = set(k.name for k in body.data.shape_keys.key_blocks) if body.data.shape_keys else set()
        mk = [k for k in REQUIRED_KEYS if k not in keys]
        add("facial shape keys present", not mk, mk or f"{len(keys) - 1} keys")
        if body.data.shape_keys:
            kb = body.data.shape_keys.key_blocks
            n = len(body.data.vertices)
            b0 = np.empty(n * 3, np.float32); kb["Basis"].data.foreach_get("co", b0)
            dead = []
            for k in REQUIRED_KEYS:
                if k in kb:
                    a = np.empty(n * 3, np.float32); kb[k].data.foreach_get("co", a)
                    if float(np.abs(a - b0).max()) < 1e-4:
                        dead.append(k)
            add("every expression moves the face", not dead, dead)
    zmax = max((m.matrix_world @ v.co).z for m in meshes if m.name.endswith("Body") for v in m.data.vertices)
    zmin = min((m.matrix_world @ v.co).z for m in meshes for v in m.data.vertices)
    target = spec["height"]
    add("height matches the registry", abs(zmax - target) < 0.01, f"{zmax:.3f} m (target {target:.2f})")
    add("stands on the ground", abs(zmin) < 0.02, f"lowest point {zmin:.3f} m")
    total = 0
    for m in meshes:
        t = sum(len(p.vertices) - 2 for p in m.data.polygons)
        total += t
        infl = 0
        unw = 0
        for v in m.data.vertices:
            c = sum(1 for g in v.groups if g.weight > 0)
            infl = max(infl, c)
            if c == 0:
                unw += 1
        add(f"{m.name}: skin weights (max 4, none missing)", infl <= 4 and unw == 0, f"max {infl} influences, {unw} unweighted of {len(m.data.vertices)}")
        stray = [g.name for g in m.vertex_groups if g.name not in bones]
        add(f"{m.name}: only bone vertex groups", not stray, stray[:5])
        add(f"{m.name}: has UVs", len(m.data.uv_layers) > 0)
        add(f"{m.name}: has materials", len(m.data.materials) > 0 and all(mt is not None for mt in m.data.materials))
    add("triangle budget (LOD0)", total <= tri_budget, f"{total} triangles (budget {tri_budget})")
    for name, e in manifest["materials"].items():
        for k in ("albedo", "normal"):
            if e.get(k):
                p = os.path.join(env.PROJECT, e[k].replace("/", os.sep))
                add(f"texture exists: {os.path.basename(p)}", os.path.exists(p))
    used = set(mt.name for m in meshes for mt in m.data.materials if mt)
    add("every material is in the manifest", used <= set(manifest["materials"]), sorted(used - set(manifest["materials"])))
    ok = all(c["ok"] for c in checks)
    return ok, checks
