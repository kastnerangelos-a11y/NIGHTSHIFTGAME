"""
Face: eyes, brows, lashes, teeth and the facial shape keys.

The MakeHuman face-unit targets (ARKit set) and visemes are loaded onto the base mesh, mixed into a small, fixed set
of named expressions the game drives (see EXPRESSIONS), and then removed again. The fitted face parts (lashes, brows,
teeth) receive the same keys through their MHCLO vertex bindings, so lashes follow the lids and teeth follow the jaw.
"""
import bpy, importlib
import numpy as np
from nsc_env import svc, asset, MPFB_MODULE, activate
from body_builder import coords

LR = lambda n, w: {n + "Left": w, n + "Right": w}


def _mix(*parts):
    d = {}
    for p in parts:
        d.update(p)
    return d


# name -> {face unit: weight}. The first three names are the ones NpcFace has always used.
EXPRESSIONS = {
    "Blink": _mix(LR("eyeBlink", 1.0)),
    "MouthOpen": _mix({"jawOpen": 0.75}, LR("mouthLowerDown", 0.2)),
    "Smile": _mix(LR("mouthSmile", 0.85), LR("cheekSquint", 0.45), LR("eyeSquint", 0.2)),
    "Friendly": _mix(LR("mouthSmile", 0.45), LR("cheekSquint", 0.25), LR("eyeSquint", 0.1), {"browInnerUp": 0.15}),
    "Tired": _mix(LR("eyeBlink", 0.38), LR("mouthFrown", 0.25), LR("browOuterUp", -0.0), {"browInnerUp": 0.2}, LR("browDown", 0.1)),
    "Confused": _mix({"browDownLeft": 0.75, "browOuterUpRight": 0.85, "browInnerUp": 0.3, "mouthLeft": 0.3,
                      "mouthPressLeft": 0.3, "eyeSquintLeft": 0.3}),
    "Nervous": _mix({"browInnerUp": 0.75}, LR("eyeWide", 0.4), LR("mouthStretch", 0.45), LR("mouthPress", 0.3)),
    "Surprised": _mix({"browInnerUp": 0.8, "jawOpen": 0.32}, LR("eyeWide", 0.95), LR("browOuterUp", 0.8)),
    "Concerned": _mix({"browInnerUp": 0.95}, LR("mouthFrown", 0.45), LR("eyeSquint", 0.15), LR("browDown", 0.15)),
    "Annoyed": _mix(LR("browDown", 0.9), LR("eyeSquint", 0.45), LR("noseSneer", 0.35), LR("mouthPress", 0.5), LR("mouthFrown", 0.3)),
    "Stare": _mix(LR("eyeWide", 1.0), LR("browDown", 0.25)),
    "Grin": _mix(LR("mouthSmile", 1.0), LR("mouthStretch", 0.55), LR("eyeWide", 0.6), LR("mouthUpperUp", 0.4)),
    "V_AA": {"aa_02": 1.0}, "V_E": {"ey_eh_uh_04": 1.0}, "V_O": {"ow_08": 1.0}, "V_U": {"w_uw_07": 1.0},
    "V_MBP": {"p_b_m_21": 1.0}, "V_FV": {"f_v_18": 1.0},
}


def add_face_parts(base, spec):
    Human = svc("HumanService")
    f = spec["face"]
    parts = {}
    parts["Eyes"] = Human.add_mhclo_asset(asset("eyes", "low-poly"), base, asset_type="Eyes", subdiv_levels=0, material_type="GAMEENGINE")
    parts["Brows"] = Human.add_mhclo_asset(asset("eyebrows", f.get("brows", "eyebrow006")), base, asset_type="Eyebrows", subdiv_levels=0, material_type="GAMEENGINE")
    parts["Lashes"] = Human.add_mhclo_asset(asset("eyelashes", f.get("lashes", "eyelashes01")), base, asset_type="Eyelashes", subdiv_levels=0, material_type="GAMEENGINE")
    parts["Teeth"] = Human.add_mhclo_asset(asset("teeth", f.get("teeth", "teeth_base")), base, asset_type="Teeth", subdiv_levels=0, material_type="GAMEENGINE")
    return parts


def build_expressions(base):
    Face = svc("FaceService")
    before = set(k.name for k in base.data.shape_keys.key_blocks) if base.data.shape_keys else set()
    Face.load_targets(base, load_microsoft_visemes=True, load_meta_visemes=False, load_arkit_faceunits=True)
    kb = base.data.shape_keys.key_blocks
    raw = [k.name for k in kb if k.name not in before and k.name != "Basis"]
    if "jawOpen" not in raw or "aa_02" not in raw:
        raise RuntimeError("face unit / viseme targets missing: install faceunits01.zip and visemes01.zip into MPFB")
    for k in kb:
        k.value = 0.0
    made = []
    for name, mix in EXPRESSIONS.items():
        for unit, w in mix.items():
            if w == 0:
                continue
            if unit not in kb:
                raise RuntimeError(f"expression {name}: unknown face unit {unit}")
            kb[unit].slider_max = 2.0
            kb[unit].value = w
        nk = base.shape_key_add(name="__" + name, from_mix=True)
        nk.value = 0.0
        for unit in mix:
            kb[unit].value = 0.0
        made.append(nk.name)
    for n in raw:
        base.shape_key_remove(kb[n])
    for n in made:
        kb[n].name = n[2:]
    return [n[2:] for n in made]


def transfer_keys(base, proxy, names):
    """Give a fitted MHCLO part the base mesh's shape keys via its vertex bindings (delta = sum w_i * delta_base[v_i])."""
    Mhclo = importlib.import_module(MPFB_MODULE + ".entities.clothes.mhclo").Mhclo
    Clothes = svc("ClothesService")
    path = Clothes.find_clothes_absolute_path(proxy)
    mh = Mhclo()
    mh.load(str(path))
    n = len(proxy.data.vertices)
    if len(mh.verts) != n:
        raise RuntimeError(f"{proxy.name}: MHCLO has {len(mh.verts)} bindings for {n} vertices")
    vi = np.array([mh.verts[i]["verts"] for i in range(n)], dtype=np.int64)
    vw = np.array([mh.verts[i]["weights"] for i in range(n)], dtype=np.float32)
    kb = base.data.shape_keys.key_blocks
    basis = coords(base, kb["Basis"])
    if proxy.data.shape_keys is None:
        proxy.shape_key_add(name="Basis")
    pc = coords(proxy)
    moved = 0
    for name in names:
        d = coords(base, kb[name]) - basis
        pd = (d[vi] * vw[:, :, None]).sum(axis=1)
        if float(np.abs(pd).max()) < 2e-5:
            continue                                  # this part does not move in this expression
        k = proxy.shape_key_add(name=name)
        k.data.foreach_set("co", (pc + pd).ravel())
        k.value = 0.0
        moved += 1
    return moved
