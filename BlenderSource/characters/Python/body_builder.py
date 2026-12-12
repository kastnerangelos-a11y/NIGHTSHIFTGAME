"""
Body: a MakeHuman base mesh shaped by macro values (gender, age, weight, muscle, height, proportions, ethnicity mix)
and by individual detail targets (nose, jaw, cheeks, belly ...). Everything is baked into the mesh so that the only
shape keys left afterwards are the facial ones added by face_builder.
"""
import bpy
import numpy as np
from nsc_env import svc, activate


def build_body(spec):
    Human, Target = svc("HumanService"), svc("TargetService")
    macros = Target.get_default_macro_info_dict()
    b = spec["body"]
    for k in ("gender", "age", "muscle", "weight", "proportions", "height", "cupsize", "firmness"):
        if k in b:
            macros[k] = float(b[k])
    race = b.get("race", {"caucasian": 1.0})
    tot = sum(race.values()) or 1.0
    macros["race"] = {k: race.get(k, 0.0) / tot for k in ("asian", "caucasian", "african")}
    base = Human.create_human(mask_helpers=True, detailed_helpers=True, extra_vertex_groups=True, feet_on_ground=True,
                              scale=0.1, macro_detail_dict=macros)
    base.name = "Human"
    missing = []
    for name, w in spec.get("targets", {}).items():
        try:
            path = Target.target_full_path(name)
            if not path:
                raise IOError(name)
            Target.load_target(base, path, weight=float(w), name=name)
        except Exception:
            missing.append(name)
    if missing:
        raise RuntimeError(f"unknown detail targets for {spec['id']}: {missing}")
    Target.bake_targets(base)
    ground(base)
    return base


def body_verts(base):
    """Indices of the real body (no helper geometry)."""
    gi = base.vertex_groups["body"].index
    return np.array([v.index for v in base.data.vertices if any(g.group == gi for g in v.groups)])


def coords(ob, key=None):
    n = len(ob.data.vertices)
    a = np.empty(n * 3, dtype=np.float32)
    (key.data if key else ob.data.vertices).foreach_get("co", a)
    return a.reshape(n, 3)


def ground(base):
    """Soles on z = 0 after the detail targets changed the proportions."""
    idx = body_verts(base)
    co = coords(base)
    dz = float(co[idx, 2].min())
    if abs(dz) > 1e-5:
        co[:, 2] -= dz
        base.data.vertices.foreach_set("co", co.ravel())
        base.data.update()


def height_of(base):
    idx = body_verts(base)
    return float(coords(base)[idx, 2].max())


def landmark(base, group):
    """Centre of a MakeHuman joint/helper cube, e.g. 'joint-l-eye'."""
    gi = base.vertex_groups[group].index
    pts = [v.co for v in base.data.vertices if any(g.group == gi for g in v.groups)]
    c = np.mean(np.array([tuple(p) for p in pts]), axis=0)
    return c
