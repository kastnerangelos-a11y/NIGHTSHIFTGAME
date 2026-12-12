# NIGHT SHIFT - character production pipeline

All 20 characters of the game are built by the Python scripts in `../Python` with Blender 5.3 and the MPFB 2
(MakeHuman) extension. Nothing is edited by hand: a character is its entry in the registry, and running the
generator again reproduces the same `.blend`, FBX, textures and preview renders.

## Folders

| Folder | Content |
|--------|---------|
| `Python/` | the pipeline (see below) |
| `BaseMeshes/` | note on the human base mesh (it is created by MPFB at build time, not stored) |
| `Customers/`, `Employees/`, `Horror/`, `Player/` | one editable `.blend` per character (rig, meshes, materials, shape keys) |
| `Animations/` | pointer to the shared clip library (`BlenderSource/characters/NS_Anims.blend`) |
| `Materials/`, `Textures/` | notes: materials live in each `.blend`; textures are written to the Unity project |
| `Exports/<id>/` | metadata `<id>.json` and preview renders (`_body`, `_face`, `_expressions`) |
| `Documentation/` | this file, `ROSTER.md` (generated), `LICENSES.md` |

## Setup (once per machine)

1. Blender 5.3.
2. MPFB 2 (v2.0.18) installed as a Blender extension (`bl_ext.user_default.mpfb`). The downloaded zip is kept in
   `BlenderSource/ThirdParty/mpfb_addon/`.
3. MakeHuman asset packs loaded into MPFB (Preferences -> MPFB -> load pack, or `bpy.ops.mpfb.load_pack`): the
   system assets plus the CC0 packs kept in `BlenderSource/ThirdParty/mh_system_assets/` and `mh_packs/`
   (clothes, hair, skins, eyebrows, eyelashes, teeth, `faceunits01`, `visemes01`).

`BlenderSource/ThirdParty/` is not in Git (large downloads); see `LICENSES.md` for the sources.

## Building

```
blender -b --factory-startup -P Python/character_generator.py -- --all              # whole cast, ~20 minutes
blender -b --factory-startup -P Python/character_generator.py -- --ids urs,lea      # some characters
blender -b --factory-startup -P Python/character_generator.py -- --all --no-render  # without preview renders
blender -b --factory-startup -P Python/animation_manager.py                         # movement_styles.json
blender -b --factory-startup -P Python/roster_report.py                             # Documentation/ROSTER.md
```

Then in Unity: menu `NightShift/Characters/Import Blender Characters` (batch: `CharacterAssets.Build`). It turns
every FBX into a Humanoid, builds materials from the manifest, LOD groups and the prefabs in
`Assets/_Project/Resources/Characters/`.

## Modules

| Module | Job |
|--------|-----|
| `character_registry.py`, `cast_customers.py`, `cast_story.py` | the cast: body, face, skin, hair, clothes, personality, movement |
| `character_generator.py` | entry point; runs the steps below for each character |
| `body_builder.py` | MakeHuman body from macro values (age, weight, muscle, ...) and detail targets (nose, chin, ...) |
| `face_builder.py` | eyes, brows, lashes, teeth; 18 shape keys: Blink, MouthOpen, 10 expressions, 6 visemes |
| `hair_builder.py` | hair and headwear; painted skin details (stubble, tired eyes, flush, pallor) |
| `clothing_builder.py` | MakeHuman pack clothes; garments tailored from the body surface (coats, jackets, fleece, scrubs) with painted fabric, seams, pockets, logo |
| `material_builder.py` | texture processing (dye, grade), material manifest for Unity |
| `rig_builder.py` | game rig with Unity Humanoid bone names, eye bones, weight clean-up (max. 4 influences) |
| `animation_manager.py` | clip list and per-character movement styles |
| `character_validator.py` | automatic checks (bones, shape keys, height, ground contact, weights, UVs, triangle budget, textures) |
| `unity_exporter.py` | removes hidden skin, joins meshes, LOD1/LOD2, FBX + manifest, saves the `.blend` |
| `preview_renderer.py` | studio renders for quality control |
| `roster_report.py` | `Documentation/ROSTER.md` |

The first pipeline (primitive bodies, `BlenderSource/scripts/retired/`) is retired and must not be run again.

## In the game

- `NpcBody.ModelFor` maps a customer profile to a character id.
- `NpcAnimator` plays the shared clips and plants the feet; `NpcStyle` adds each character's posture; `NpcFace`
  blinks, shows expressions and moves the mouth while a line is spoken.
- `PlayerBody` is the first-person body (`player`); `ReflectionMimic` moves "the reflection" (scripted, no navigation).
- Developer gallery: start the build with `-nsGallery` (interactive) or `-nsGalleryShots` (writes screenshots to
  `Builds/Windows/gallery/`). Without these flags the gallery does not exist in the game.
