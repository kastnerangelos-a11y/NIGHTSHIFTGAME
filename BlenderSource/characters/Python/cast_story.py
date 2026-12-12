"""Story characters (13-15), horror characters (17-19; the man in the green raincoat, 16, is in character_registry.py)
and the protagonist (20)."""
import copy
from character_registry import add, STATION_GREEN, CHARACTERS
from cast_customers import jacket, HIP_POCKETS


def fleece(**kw):
    """The Rigiblick station fleece: green, zip, stand collar, logo on the left chest, name tag on the right."""
    d = jacket("StationFleece", STATION_GREEN, logo=True, nametag=True, rough=0.95, weave_depth=0.7, weave_cells=260,
               fold_depth=0.45, collar=0.05, zip_color=(0.05, 0.12, 0.08), pockets=HIP_POCKETS)
    d.update(kw)
    return d


add(num=13, id="sandra", name="Sandra", role="Story: day-shift colleague", group="employee", age=44, height=1.66,
    body=dict(gender=0.0, muscle=0.4, weight=0.55, proportions=0.5, cupsize=0.55),
    targets={"head-round": 0.25, "lr:cheek-volume-incr": 0.3, "nose-scale-horiz-incr": -0.1, "lr:eye-bag-incr": 0.4,
             "mouth-laugh-lines-out": 0.45, "mouth-angles-up": 0.2, "chin-height-incr": -0.15},
    skin=dict(asset="middleage_caucasian_female"),
    skin_fx=dict(tired=0.5, flush=0.6, lips=(0.92, 0.68, 0.7)),
    face=dict(eyes="green", brows="eyebrow009", lashes="eyelashes02", brow_color=(0.28, 0.17, 0.11), rest={"Friendly": 0.3}),
    hair=dict(asset="rehmanpolanski_hair_bun_brown", color=(0.34, 0.19, 0.12)),
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.07, 0.07, 0.09)),
            dict(asset="shoes04", part="Shoes", rough=0.45)],
    tailored=[fleece()],
    personality="Has worked the early shift for fourteen years; trained Lea, trains you. Motherly, practical, changes the subject when 2019 comes up.",
    movement=dict(walk_speed=1.2, posture="busy, upright", stride=0.95, sway=0.4, idle="straightens things, hands on hips"),
    voice="warm Schwyz dialect")

add(num=14, id="marco", name="Marco Achermann", role="Story: store manager", group="employee", age=41, height=1.80,
    body=dict(gender=1.0, muscle=0.4, weight=0.7, proportions=0.45),
    targets={"head-square": 0.3, "stomach-pregnant-incr": 0.28, "nose-scale-vert-incr": 0.25, "nose-scale-horiz-incr": 0.3,
             "chin-width-incr": 0.35, "eyebrows-trans-forward": 0.3, "lr:eye-bag-incr": 0.75, "neck-double-incr": 0.2, "lr:ear-scale-incr": 0.15},
    skin=dict(asset="middleage_caucasian_male", saturation=0.92),
    skin_fx=dict(tired=0.9, stubble=0.65, stubble_color=(0.16, 0.13, 0.11)),
    face=dict(eyes="brownlight", brows="eyebrow003", rest={"Tired": 0.4, "Concerned": 0.15}),
    hair=dict(asset="short01", color=(0.19, 0.15, 0.12)),
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.14, 0.14, 0.16)),
            dict(asset="shoes04", part="Shoes", rough=0.4)],
    tailored=[dict(part="Shirt", color=(0.60, 0.69, 0.80), front="buttons", buttons=7, button_color=(0.85, 0.85, 0.85), hem_rel=0.03,
                   collar=0.035, offset=0.011, smooth=6, rough=0.85, nametag=True, weave_depth=0.2, fold_depth=0.9,
                   pockets=[(0.095, 0.40, 0.10, 0.11, False)])],
    personality="Runs the station on too little sleep and too little staff. Knows more about the missing girl than he says; protects the business first.",
    movement=dict(walk_speed=1.3, posture="tense shoulders", stride=1.0, sway=0.35, idle="checks watch, rubs neck"),
    voice="clipped Schwyz dialect")

add(num=15, id="zgraggen", name="Beat Zgraggen", role="Story: station manager (regional, the owner's man)", group="employee", age=58, height=1.78,
    body=dict(gender=1.0, muscle=0.4, weight=0.65, proportions=0.5),
    targets={"head-rectangular": 0.4, "nose-hump-incr": 0.4, "nose-scale-vert-incr": 0.3, "lr:cheek-bones-incr": 0.3,
             "mouth-angles-up": -0.5, "mouth-scale-horiz-incr": -0.2, "chin-cleft-incr": 0.5, "lr:eye-bag-incr": 0.5, "forehead-scale-vert-incr": 0.4},
    skin=dict(asset="old_caucasian_male", saturation=0.95, brightness=1.03),
    skin_fx=dict(tired=0.35),
    face=dict(eyes="blue", brows="eyebrow004", brow_color=(0.5, 0.48, 0.46), rest={"Annoyed": 0.2}),
    hair=dict(asset="short04", color=(0.55, 0.54, 0.52)),
    outfit=[dict(asset="toigo_male_suit_3", part="Suit", rough=0.7),
            dict(asset="shoes01", part="Shoes", rough=0.35)],
    accessories=[dict(asset="frankyaye_glasses_library_male", part="Glasses", rough=0.3)],
    personality="Area manager of the Rigiblick stations. Arrives unannounced, counts the till, talks about 'the incident' only as a liability.",
    movement=dict(walk_speed=1.25, posture="stiff, chin up", stride=1.0, sway=0.15, idle="hands behind back, inspects"),
    voice="formal, cold")

# ------------------------------------------------------------------------------------------------ horror

add(num=17, id="lea", name="Lea Imhof", role="Horror: the former employee (the girl from 2019)", group="horror", age=19, height=1.64,
    body=dict(gender=0.0, muscle=0.3, weight=0.3, proportions=0.6, cupsize=0.35),
    targets={"head-oval": 0.4, "chin-triangle": 0.3, "lr:eye-scale-incr": 0.3, "nose-scale-horiz-incr": -0.2, "lr:cheek-volume-incr": -0.3,
             "mouth-scale-horiz-incr": -0.15},
    skin=dict(asset="young_caucasian_female", saturation=0.35, brightness=1.04, tint=(0.95, 0.98, 1.0)),
    skin_fx=dict(tired=1.0, hollow=0.6, lips=(0.72, 0.68, 0.82)),
    face=dict(eyes="brownlight", eye_saturation=0.3, brows="eyebrow008", lashes="eyelashes01", rest={"Tired": 0.35}, never_blink=True),
    hair=dict(asset="long01", color=(0.045, 0.04, 0.04), brightness=0.9),
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.07, 0.07, 0.08))],
    tailored=[fleece(dirt=1.0, wet=0.9, color=(0.09, 0.22, 0.16), rough=0.7)],
    personality="Worked the night shift in 2019 and never came home. Seen barefoot, wet, in the old station fleece - at the fridge, on the CCTV, by the lake.",
    movement=dict(walk_speed=0.7, posture="arms hanging, head tilted", stride=0.8, sway=0.1, idle="perfectly still; turns only the head"),
    voice="none")

add(num=18, id="greycoat", name="The man in the grey coat", role="Horror: the silent visitor", group="horror", age=60, height=1.92,
    body=dict(gender=1.0, muscle=0.3, weight=0.25, proportions=0.7),
    targets={"head-rectangular": 0.7, "head-scale-vert-incr": 0.4, "lr:cheek-bones-incr": 0.8, "lr:cheek-volume-incr": -0.6, "nose-scale-vert-incr": 0.6,
             "chin-height-incr": 0.5, "chin-jaw-drop-incr": 0.4, "lr:eye-height2-incr": -0.3, "mouth-scale-horiz-incr": 0.35,
             "neck-scale-vert-incr": 0.5, "forehead-scale-vert-incr": 0.5, "lr:eye-bag-incr": 0.6},
    skin=dict(asset="old_caucasian_male", saturation=0.25, brightness=1.02, tint=(0.96, 0.97, 1.0)),
    skin_fx=dict(tired=1.0, hollow=1.0, lips=(0.7, 0.68, 0.75)),
    face=dict(eyes="grey", eye_saturation=0.1, brows="eyebrow004", brow_color=(0.3, 0.3, 0.3), rest={"Stare": 0.6}, never_blink=True),
    hair=None,
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.10, 0.10, 0.11)),
            dict(asset="shoes04", part="Shoes", rough=0.3)],
    tailored=[dict(part="GreyCoat", color=(0.33, 0.33, 0.35), front="buttons", buttons=4, button_color=(0.1, 0.1, 0.1), offset=0.022,
                   smooth=16, skirt_to=-0.14, skirt_flare=0.03, collar=0.06, rough=0.92, weave_depth=0.35, fold_depth=0.5,
                   pockets=[(0.15, -0.06, 0.15, 0.16, True)])],
    accessories=[dict(asset="fedora01", part="Hat", dye=(0.2, 0.2, 0.21), rough=0.9)],
    personality="Orders a coffee and does not drink it. Never the same night twice, never on the camera. Too tall for the door.",
    movement=dict(walk_speed=0.75, posture="too upright, glides", stride=0.8, sway=0.0, idle="does not move at all"),
    voice="one word at most")

# ------------------------------------------------------------------------------------------------ protagonist + reflection

PLAYER = dict(
    age=24, height=1.76,
    body=dict(gender=0.72, muscle=0.45, weight=0.42, proportions=0.55),
    targets={"head-oval": 0.3, "nose-scale-vert-incr": 0.15, "chin-prominent-incr": 0.15, "lr:cheek-bones-incr": 0.2},
    hair=dict(asset="short02", color=(0.22, 0.15, 0.10)),
    outfit=[dict(asset="male_casualsuit06", part="TeeJeans"),
            dict(asset="shoes02", part="Sneakers", rough=0.6)],
)

add(num=20, id="player", name="The protagonist", role="Player character (first person)", group="player",
    skin=dict(asset="young_caucasian_male"), skin_fx=dict(tired=0.5, stubble=0.2),
    face=dict(eyes="brownlight", brows="eyebrow005", rest={"Tired": 0.2}),
    tailored=[fleece(offset=0.02)],
    personality="New on the night shift at the Rigiblick station; moved into the Imhofs' building. Needs the money, asks too many questions.",
    movement=dict(walk_speed=1.4, posture="first person", stride=1.0, sway=0.4, idle="-"),
    voice="(the player)", **copy.deepcopy(PLAYER))

add(num=19, id="reflection", name="The reflection", role="Horror: the reflection (the protagonist, wrong)", group="horror",
    skin=dict(asset="young_caucasian_male", saturation=0.3, brightness=1.03, tint=(0.94, 0.98, 1.0)),
    skin_fx=dict(tired=1.0, hollow=0.7, stubble=0.2, lips=(0.7, 0.66, 0.78)),
    face=dict(eyes="brownlight", eye_saturation=0.0, brows="eyebrow005", rest={"Grin": 0.55, "Stare": 0.7}, never_blink=True),
    tailored=[fleece(offset=0.02, wet=0.6, color=(0.08, 0.26, 0.17))],
    personality="Wears your face in the shop window and the bathroom mirror. Smiles when you do not. Moves a moment late - or not at all.",
    movement=dict(walk_speed=0.0, posture="mirrors the player, delayed", stride=0.0, sway=0.0, idle="scripted only; never uses the navigation mesh"),
    voice="none", **copy.deepcopy(PLAYER))
