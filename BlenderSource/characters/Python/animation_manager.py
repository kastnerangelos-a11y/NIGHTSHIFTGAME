"""
Animation side of the character pipeline.

The clip library itself (Idle, Walk, WalkSlow, WalkFast, TurnStep, CarryWalk, Talk, Phone, Wait, Browse, PickUp,
PlaceItems, Pay, LookAround, OpenDoor, Sit) is authored in BlenderSource/scripts/build_anims.py on a humanoid
skeleton (Anims/NS_AnimRig.fbx) and exported as Anims/NS_Anims.fbx. Unity retargets those clips onto every
character through the Humanoid avatar, so one library serves all body sizes; start/stop/turn-in-place steps and
foot planting are solved at runtime by NpcAnimator (foot IK on the real ground).

What is individual per character lives here: the posture each person carries on top of the shared clips, and the
pace they walk at. Run this file with Blender's Python (or any Python 3) to write movement_styles.json for Unity:

  blender -b --factory-startup -P animation_manager.py
"""
import json, os, sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))

CLIPS = ["Idle", "Walk", "WalkSlow", "WalkFast", "TurnStep", "CarryWalk", "Talk", "Phone", "Wait", "Browse", "PickUp",
         "PlaceItems", "Pay", "LookAround", "OpenDoor", "Sit"]

# lean: forward bend of the spine (degrees, negative = leaning back); head: chin down (+) / up (-);
# tilt: head tilted to the side; arms: 1 = normal arm swing, lower = arms held still; pace: walking-speed factor
STYLES = {
    "urs":        dict(lean=6,  head=8,  tilt=0, arms=0.8, pace=1.05),
    "bruno":      dict(lean=-4, head=0,  tilt=0, arms=1.0, pace=0.9),
    "nico":       dict(lean=2,  head=-3, tilt=0, arms=1.15, pace=1.15),
    "kaelin":     dict(lean=11, head=3,  tilt=0, arms=0.6, pace=0.75),
    "selin":      dict(lean=1,  head=2,  tilt=0, arms=0.9, pace=1.0),
    "reto":       dict(lean=3,  head=2,  tilt=0, arms=1.0, pace=1.0),
    "mirjam":     dict(lean=4,  head=11, tilt=0, arms=0.45, pace=0.88),
    "ulrich":     dict(lean=-5, head=0,  tilt=0, arms=0.85, pace=0.85),
    "hana":       dict(lean=0,  head=-4, tilt=3, arms=1.0, pace=0.98),
    "dario":      dict(lean=5,  head=0,  tilt=0, arms=1.1, pace=1.2),
    "goran":      dict(lean=2,  head=3,  tilt=0, arms=0.95, pace=0.97),
    "jasmin":     dict(lean=-2, head=0,  tilt=2, arms=1.0, pace=1.0),
    "sandra":     dict(lean=1,  head=0,  tilt=0, arms=1.0, pace=0.95),
    "marco":      dict(lean=4,  head=5,  tilt=0, arms=0.8, pace=1.02),
    "zgraggen":   dict(lean=-3, head=-6, tilt=0, arms=0.5, pace=0.98),
    "walter":     dict(lean=0,  head=7,  tilt=0, arms=0.15, pace=0.62),
    "lea":        dict(lean=3,  head=13, tilt=9, arms=0.05, pace=0.55),
    "greycoat":   dict(lean=-2, head=0,  tilt=0, arms=0.0, pace=0.6),
    "reflection": dict(lean=0,  head=0,  tilt=-6, arms=1.0, pace=1.0),
    "player":     dict(lean=0,  head=0,  tilt=0, arms=1.0, pace=1.0),
}


def write():
    here = os.path.dirname(os.path.abspath(__file__))
    out = os.path.abspath(os.path.join(here, "..", "..", "..", "Assets", "_Project", "Art", "Models", "Characters", "movement_styles.json"))
    with open(out, "w", encoding="utf-8") as f:
        json.dump(STYLES, f, indent=1)
    print("[animation] wrote", out, len(STYLES), "styles;", len(CLIPS), "shared clips")


if __name__ == "__main__":
    write()
