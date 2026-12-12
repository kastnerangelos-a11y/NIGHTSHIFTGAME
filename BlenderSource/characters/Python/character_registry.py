"""
The cast of NIGHT SHIFT: one reproducible configuration per character.

Fields
  num, id, name, role, group (customer | employee | horror | player), age, height (m)
  body      MakeHuman macros: gender 0 (female) .. 1 (male), muscle, weight, proportions, cupsize (age is derived)
  targets   detail targets (data/targets of MPFB); "lr:<name>" applies the l- and r- variant
  skin      CC0 skin + grading; skin_fx paints stubble / tired eyes / flush / hollow cheeks / lips
  face      eye colour, brows, lashes, teeth; rest = the expression mix the face returns to
  hair      asset + dye colour
  outfit    pack garments (CC0 MakeHuman clothes), optionally re-dyed
  tailored  garments cut by clothing_builder.tailor (coat, jacket, vest ...)
  personality, movement, voice   used by the game (exported in the metadata)
"""

def age_macro(years):
    if years >= 25:
        return min(1.0, 0.5 + (years - 25) / 130.0)
    return max(0.19, 0.5 - (25 - years) / 15.0 * 0.3125)


STATION_GREEN = (0.10, 0.33, 0.22)

CHARACTERS = {}


def add(**c):
    c.setdefault("targets", {})
    c.setdefault("skin_fx", {})
    c.setdefault("outfit", [])
    c.setdefault("tailored", [])
    c.setdefault("accessories", [])
    c.setdefault("seed", c["num"])
    c["body"]["age"] = age_macro(c["age"])
    CHARACTERS[c["id"]] = c


# ============================================================================================ ordinary customers

add(num=4, id="kaelin", name="Frau Kälin", role="Elderly regular", group="customer", age=72, height=1.58,
    body=dict(gender=0.0, muscle=0.3, weight=0.62, proportions=0.45, cupsize=0.55, firmness=0.3),
    targets={"head-round": 0.35, "lr:cheek-volume-incr": 0.35, "nose-point-up": 0.3, "nose-scale-horiz-incr": 0.2,
             "mouth-scale-horiz-incr": -0.0, "chin-width-incr": 0.2, "neck-double-incr": 0.35, "lr:eye-bag-incr": 0.5,
             "mouth-laugh-lines-out": 0.6, "mouth-angles-up": 0.25, "lr:ear-lobe-incr": 0.3},
    skin=dict(asset="old_caucasian_female", saturation=0.95, brightness=1.03),
    skin_fx=dict(flush=0.7, tired=0.25, lips=(0.92, 0.72, 0.74)),
    face=dict(eyes="grey", brows="eyebrow009", lashes="eyelashes02", brow_color=(0.62, 0.60, 0.58), rest={"Friendly": 0.35}),
    hair=dict(asset="short04", color=(0.78, 0.77, 0.75)),
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.24, 0.22, 0.21)),
            dict(asset="toigo_ankle_boots_female", part="Boots", dye=(0.20, 0.13, 0.09), rough=0.5)],
    tailored=[dict(part="Coat", color=(0.60, 0.52, 0.40), front="buttons", buttons=5, button_color=(0.28, 0.2, 0.14), offset=0.024, smooth=18,
                   skirt_to=-0.07, skirt_flare=0.03, collar=0.03, rough=0.9, weave_cells=220, weave_depth=0.35, fold_depth=0.4,
                   pockets=[(0.14, -0.04, 0.14, 0.15, True)])],
    accessories=[dict(asset="kwnet_at_optical_glasses", part="Glasses", rough=0.3, dye=(0.35, 0.25, 0.2))],
    personality="Warm, talkative, knows everybody in the village; buys the paper every night because she cannot sleep.",
    movement=dict(walk_speed=0.95, posture="slightly stooped", stride=0.9, sway=0.35, idle="shifts weight, clasps handbag"),
    voice="soft, slow Luzern dialect")

# ============================================================================================ horror

add(num=16, id="walter", name="The man in the green raincoat", role="Horror: the man in the green raincoat", group="horror",
    age=78, height=1.86,
    body=dict(gender=1.0, muscle=0.35, weight=0.3, proportions=0.6),
    targets={"head-rectangular": 0.5, "lr:cheek-bones-incr": 0.7, "lr:cheek-volume-incr": -0.0, "nose-hump-incr": 0.6,
             "nose-scale-vert-incr": 0.45, "chin-prominent-incr": 0.3, "chin-jaw-drop-incr": 0.35, "lr:eye-bag-incr": 0.8,
             "lr:ear-scale-incr": 0.5, "lr:ear-lobe-incr": 0.5, "forehead-temple-incr": -0.0, "mouth-scale-horiz-incr": 0.25,
             "mouth-upperlip-volume-incr": -0.0, "lr:eye-height2-incr": -0.0, "neck-scale-horiz-incr": -0.0},
    skin=dict(asset="old_caucasian_male", saturation=0.55, brightness=0.97, tint=(0.97, 0.99, 1.0)),
    skin_fx=dict(tired=0.9, hollow=0.9, stubble=0.45, stubble_color=(0.62, 0.62, 0.60), lips=(0.78, 0.72, 0.80)),
    face=dict(eyes="ice", brows="eyebrow004", lashes="eyelashes01", brow_color=(0.66, 0.66, 0.64), rest={"Stare": 0.35}, never_blink=True),
    hair=None,
    outfit=[dict(asset="toigo_wool_pants", part="Trousers", dye=(0.17, 0.17, 0.18)),
            dict(asset="toigo_ankle_boots_male", part="Boots", dye=(0.07, 0.08, 0.07), rough=0.35)],
    tailored=[dict(part="Raincoat", color=(0.13, 0.22, 0.12), front="buttons", buttons=6, button_color=(0.05, 0.07, 0.05),
                   offset=0.024, skirt_to=-0.03, skirt_flare=0.06, collar=0.045, rough=0.45, weave_depth=0.05, fold_depth=0.8,
                   wet=0.8, dirt=0.5, normal_strength=6.0, pockets=[(0.15, -0.05, 0.16, 0.17, True)])],
    accessories=[dict(asset="donitz_monk_robe_hood", part="Hood", dye=(0.13, 0.22, 0.12), rough=0.4)],
    personality="Never speaks more than a word. Pays in old coins. Stands too still. Is seen where nobody can be.",
    movement=dict(walk_speed=0.8, posture="upright, rigid", stride=0.85, sway=0.05, idle="motionless, no weight shift, no blinking"),
    voice="almost none")

# the rest of the cast
import cast_customers, cast_story   # noqa: E402  (they call add())

ORDER = sorted(CHARACTERS, key=lambda k: CHARACTERS[k]["num"])
