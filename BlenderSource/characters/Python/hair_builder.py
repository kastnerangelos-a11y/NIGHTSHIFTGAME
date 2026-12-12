"""
Hair, headwear and glasses (CC0 MakeHuman assets fitted to the head), plus painted skin details that belong to
the head: stubble, tired eyes, flushed cheeks, pallor.
"""
import bpy, math
import numpy as np
from nsc_env import svc, asset
import material_builder as mb
from body_builder import landmark, coords


def add_hair(base, cid, spec, manifest):
    h = spec.get("hair")
    if not h or not h.get("asset"):
        return None
    Human = svc("HumanService")
    ob = Human.add_mhclo_asset(asset("hair", h["asset"]), base, asset_type="Hair", subdiv_levels=0, material_type="GAMEENGINE")
    ob.name = "Hair"
    mb.export_pack_material(ob, cid, "Hair", kind="hair", rough=h.get("rough", 0.55), dye_color=h.get("color"),
                            dye_contrast=h.get("contrast", 1.0), brightness=h.get("brightness", 1.0),
                            saturation=h.get("saturation", 1.0), mode="cutout", two_sided=True, manifest=manifest,
                            unique=True)
    return ob


def skin_painter(base, spec):
    """Returns a function that paints this character's skin details into the (already graded) skin texture."""
    s = spec.get("skin_fx", {})
    if not s:
        return None
    co = coords(base)
    le, re = landmark(base, "joint-l-eye"), landmark(base, "joint-r-eye")
    mouth = landmark(base, "lips")                             # centre of the lips (joint-mouth is the jaw pivot inside the head)
    jaw = landmark(base, "joint-jaw")                          # tip of the chin
    head = landmark(base, "joint-head")
    eye_mid = (le + re) / 2
    face_h = float(eye_mid[2] - mouth[2])                      # eye line to mouth: the unit for everything below
    gi = base.vertex_groups["body"].index
    is_body = np.zeros(len(co), bool)
    for v in base.data.vertices:
        if any(g.group == gi for g in v.groups):
            is_body[v.index] = True
    front = co[:, 1] < head[1] + 0.02                           # the face side of the head (character looks along -Y)

    def blob(center, rx, ry, rz):
        d = ((co[:, 0] - center[0]) / rx) ** 2 + ((co[:, 1] - center[1]) / ry) ** 2 + ((co[:, 2] - center[2]) / rz) ** 2
        return np.clip(1 - d, 0, 1) * is_body

    masks = {}
    if s.get("stubble", 0) > 0:
        # jaw, chin, upper lip: below the nose base, in front of the ears, above the Adam's apple
        z_top = mouth[2] + face_h * 0.24
        z_bot = jaw[2] - 0.035
        zz = np.clip((z_top - co[:, 2]) / (face_h * 0.12), 0, 1) * np.clip((co[:, 2] - z_bot) / 0.025, 0, 1)
        fr = np.clip((head[1] + 0.005 - co[:, 1]) / 0.03, 0, 1)        # in front of the ears
        lips = blob(mouth + np.array([0, -0.005, 0.0]), face_h * 0.40, 0.04, face_h * 0.17)
        masks["stubble"] = zz * fr * (1 - np.clip(lips * 1.6, 0, 1)) * is_body * (np.abs(co[:, 0]) < face_h * 1.25)
    if s.get("tired", 0) > 0:
        m = np.zeros(len(co), np.float32)
        for e in (le, re):
            m = np.maximum(m, blob(e + np.array([0, -0.012, -face_h * 0.2]), face_h * 0.33, 0.035, face_h * 0.17))
        masks["tired"] = m * front
    if s.get("flush", 0) > 0:
        m = np.zeros(len(co), np.float32)
        for sx in (-1, 1):
            m = np.maximum(m, blob(eye_mid + np.array([sx * face_h * 0.55, -0.03, -face_h * 0.5]), face_h * 0.4, 0.06, face_h * 0.33))
        m = np.maximum(m, 0.7 * blob(eye_mid + np.array([0, -0.04, -face_h * 0.55]), face_h * 0.16, 0.04, face_h * 0.22))
        masks["flush"] = m * front
    if s.get("lips", None) is not None:
        masks["lips"] = blob(mouth + np.array([0, -0.004, 0.0]), face_h * 0.40, 0.03, face_h * 0.17) * front
    if s.get("hollow", 0) > 0:
        m = np.zeros(len(co), np.float32)
        for sx in (-1, 1):
            m = np.maximum(m, blob(mouth + np.array([sx * face_h * 0.6, 0.01, face_h * 0.3]), face_h * 0.3, 0.05, face_h * 0.4))
            m = np.maximum(m, 0.8 * blob(np.array([sx * face_h * 0.95, eye_mid[1] + 0.03, eye_mid[2] + face_h * 0.3]), face_h * 0.25, 0.05, face_h * 0.35))
        masks["hollow"] = m * front
    tex = {k: mb.vertex_mask_to_uv(base, v, 512, blur=4) for k, v in masks.items()}
    rng = np.random.default_rng(spec.get("seed", 1))

    def paint(px):
        h, w = px.shape[:2]
        rgb = px[..., :3]
        if "stubble" in tex:
            m = mb.upscale(tex["stubble"], h, w)
            speck = (rng.random((h, w)) > 0.55).astype(np.float32) * 0.5 + 0.5
            c = np.asarray(s.get("stubble_color", (0.16, 0.13, 0.11)), np.float32)
            a = np.clip(m * s["stubble"] * speck, 0, 0.85)[..., None]
            rgb = rgb * (1 - a) + c * a
        if "tired" in tex:
            a = (mb.upscale(tex["tired"], h, w) * s["tired"] * 0.55)[..., None]
            rgb = rgb * (1 - a) + rgb * np.array((0.62, 0.48, 0.58), np.float32) * a
        if "hollow" in tex:
            a = (mb.upscale(tex["hollow"], h, w) * s["hollow"] * 0.4)[..., None]
            rgb = rgb * (1 - a) + rgb * np.array((0.62, 0.58, 0.60), np.float32) * a
        if "flush" in tex:
            a = (mb.upscale(tex["flush"], h, w) * s["flush"] * 0.35)[..., None]
            rgb = rgb * (1 - a) + rgb * np.array((1.12, 0.78, 0.76), np.float32) * a
        if "lips" in tex:
            a = (mb.upscale(tex["lips"], h, w) * 0.6)[..., None]
            rgb = rgb * (1 - a) + rgb * np.asarray(s["lips"], np.float32) * a
        out = px.copy()
        out[..., :3] = np.clip(rgb, 0, 1)
        return out
    return paint
