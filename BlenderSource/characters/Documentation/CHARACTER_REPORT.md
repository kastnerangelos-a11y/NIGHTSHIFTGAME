# NIGHT SHIFT - character rebuild: final report (2026-12-12)

## What exists

- 20 characters, each built in Blender 5.3 by the Python pipeline (`BlenderSource/Characters/Python`) from the
  MakeHuman base mesh (MPFB 2, CC0): 12 customers, 3 story characters, 4 horror characters, the protagonist.
  Roster, triangle counts, materials, textures and file locations: `ROSTER.md` (generated from the metadata).
- Per character: editable `.blend` (`Customers/`, `Employees/`, `Horror/`, `Player/`), FBX + material manifest in
  `Assets/_Project/Art/Models/Characters/`, prefab in `Assets/_Project/Resources/Characters/`, metadata and three
  preview renders in `Exports/<id>/`.
- Every character passed the automatic validation (28-35 checks each): 55-bone humanoid rig, 18 facial shape keys
  that move, height within 1 cm of the registry, soles on the ground, at most 4 bone influences per vertex, UVs,
  materials, textures present, under 90,000 triangles.
- Triangles: 33,932 - 45,286 at full detail; LOD1 about 45 %, LOD2 about 18 %. Textures: skin 2048x2048,
  clothes and hair 1024x1024, small parts 512x512 (198 files, 199 MB as PNG sources).

## In the game (Windows build `Builds/Windows/NightShift.exe`)

- All 20 prefabs import as Unity Humanoid avatars and use the shared animation library (16 clips) by retargeting.
- `NpcBody.ModelFor` maps every customer profile to the new cast; the three old generic models (office, commuter,
  lorry) and all old textures and materials are removed, the old build script is retired.
- Faces: blinking, eye look-at, resting expression per character, expressions with spoken lines (greeting
  friendly, impatient/angry annoyed, farewell smile), mouth shapes while a line is shown.
- Movement style per character (`animation_manager.py` -> `NpcStyle`): stoop, head carriage, arm swing.
- Protagonist: first-person body (`PlayerBody`) - legs and feet when looking down, no head in front of the camera,
  full shadow, right hand reaches for whatever is used, both hands hold carried things and the scooter's
  handlebars, one hand holds the phone. No third-person view.
- The reflection: `ReflectionMimic` copies the player's steps across the shop-front glass, scripted, without
  NavMesh navigation. Appears on night 3 and in free play after night 5 (`HorrorDirector`, beat "reflection").
- Station manager Beat Zgraggen visits once, on night 3 (ordinary customer visit by car).
- Developer gallery: `-nsGallery` (interactive) and `-nsGalleryShots`. Not reachable in a normal start.

## Measured

| Test | Result |
|------|--------|
| Pipeline validation | 20 / 20 characters OK |
| Unity import | 20 / 20 humanoid, 0 unmapped materials |
| Smoke test (`-nsSmokeTest`) | PASS, 138 checks, 0 failed (includes 20/20 prefabs, first-person body, hand reach IK 0.95, reflection at mirror position 0.00 m and without navigation) |
| World test (`-nsWorldTest`) | PASS, 227 checks, 0 failed: navigation, collisions, weather, animation |
| Feet while walking (new cast) | planted 52-67 % of the time, creep 0.9-1.4 cm/s; standing 0.0-1.3 cm in 10-33 s |
| Busy moment | 12 people at the station, nobody through anybody (closest centres 0.51 m) |
| Frame rate, gallery, all 20 at once, 1280x720 | 77 fps (two characters: 165 fps) |
| Frame rate in the game (smoke test) | apartment 164, village 93, shop 133 fps |

Evidence: `Builds/Windows/gallery/` (242 screenshots: front, three-quarter, back, face, talking, shop light, night,
walk, talk, pay, browse per character; `lineup_all.png`), `Builds/Windows/worldtest/` (log, 14 mp4 recordings),
`Builds/Windows/smoke_playerbody_down.png` and `_reach.png`, this folder (`lineup_blender_*.png`,
`faces_blender_*.png`, `compare_old_new_*.png`).

## Limitations - not done, or not as good as the brief asks

- **Clothes.** Suits, jeans, dungarees, shoes, glasses and the hat are real MakeHuman garments. Coats, jackets,
  the station fleece, scrubs and the hoodie are "tailored" by the pipeline from the body surface: they follow the
  body, have painted seams, zips, buttons and pockets, but no modelled lapels, open fronts or cloth simulation.
  Women's jackets show a pronounced waist. This is the weakest part visually.
- **Animations.** No new clips were authored in this pass. Start, stop and turning on the spot are solved at
  runtime (foot planting), not with dedicated clips. There are no employee-specific or horror-specific clips;
  the horror characters differ by posture, pace, stare and never blinking. Lip movement is random mouth shapes
  while a line is shown, not synchronised to audio.
- **Protagonist.** One body (young, male build, station fleece and jeans); the story leaves the gender open, there
  is no choice. Hands reach and hold by IK with a flat hand - fingers do not close around objects, and there are no
  separate animations for till, coffee machine, cleaning or restocking. The body is hidden while crouching.
  The first-person body was checked by the automatic test and two screenshots, not by playing a whole shift.
- **Faces.** No tongue; mouth interior is flat. Eyebrows are thin on some characters. Nico's hair has light tips.
- **The reflection** was verified by the test (position, no navigation, model). Its scheduled appearance on
  night 3 was not watched in a real play-through.
- **Baker and Herr Bühler** share models with the lorry driver and Herr Ulrich.
- **Performance.** 20 characters at full detail cost about half the frame rate of the empty gallery (131 -> 77
  fps). In the shop with customers the frame rate stayed above 90 fps. No GPU profiling beyond that.
- The world test ran 227 checks instead of 239 before the rebuild: twelve per-character foot checks are only
  made when a character walks long enough in view; none failed.
- The video encoder (Blender) crashed on exit after writing all 14 files; the files are complete.
- Nothing was play-tested by hand.
