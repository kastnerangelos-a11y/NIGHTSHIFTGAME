"""
NIGHT SHIFT - shared humanoid animation library.

  blender -b --factory-startup -P build_anims.py

Bakes every clip in ns_rig.CLIPS onto a reference skeleton (same bone names / T pose as every character) and exports
an armature-only FBX. Unity imports it as Humanoid and retargets the clips onto all characters.

Outputs
  BlenderSource/characters/NS_Anims.blend
  Assets/_Project/Art/Models/Characters/Anims/NS_Anims.fbx
  BlenderSource/previews/anim_<clip>.png   (pose strips for checking)
"""
import sys, os, json
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from ns_common import *
from ns_body import *
from ns_rig import *

OUT = os.path.join(ASSETS, "Characters", "Anims")


def main():
    reset()
    P = dict(height=1.78, female=False)
    J = joints(P)
    body = build_body(P, J)
    c, hs = head_frame(P, J)
    L = head_landmarks(P, hs)
    eye_l = c + Vector((L['eye'].x, L['eye'].y, L['eye'].z))
    eye_r = c + Vector((-L['eye'].x, L['eye'].y, L['eye'].z))
    arm = build_armature(J, P['height'], eye_l, eye_r, name="NS_Anim")
    auto_weights(body, arm)          # parents with an Armature modifier already
    if body.parent != arm:
        bind(body, arm)
    acts = bake_clips(arm)
    meta = {a.name: dict(frames=int(a.frame_range[1] - a.frame_range[0]), loop=CLIPS[a.name][1]) for a in acts}

    # pose strips for visual checks (body mesh only, never exported)
    cam = preview_setup(P['height'])
    out = ensure_dir(PREVIEWS)
    for a in acts:
        arm.animation_data.action = a
        frames, loop, _ = CLIPS[a.name]
        shots = []
        for k, f in enumerate((0.0, 0.25, 0.5, 0.75)):
            bpy.context.scene.frame_set(int(1 + f * frames))
            shots += render_views(cam, f"{out}/anim_{a.name}_{k}", P['height'], views=(("tq", 35),))
        contact_sheet(shots, f"{out}/anim_{a.name}.png")
        for s in shots:
            try:
                os.remove(s)
            except OSError:
                pass
    arm.animation_data.action = None
    for pb in arm.pose.bones:
        pb.rotation_quaternion = (1, 0, 0, 0)
        pb.location = (0, 0, 0)

    ensure_dir(OUT)
    # armature-only export: Unity builds the humanoid avatar from the skeleton
    export_fbx(os.path.join(OUT, "NS_Anims.fbx"), [arm], anim=True)
    with open(os.path.join(OUT, "NS_Anims.json"), "w") as f:
        json.dump(meta, f, indent=1)
    ensure_dir(os.path.join(SOURCE, "characters"))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE, "characters", "NS_Anims.blend"))
    print("[anims]", ", ".join(f"{k}({v['frames']})" for k, v in meta.items()))


if __name__ == "__main__":
    main()
