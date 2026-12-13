# Environment asset pipeline

Every prop, appliance, piece of furniture and product of NIGHT SHIFT is built by Python in Blender 5.3 (headless)
and imported into Unity by `Assets/_Project/Scripts/Editor/EnvAssets.cs`.

```
blender -b --factory-startup -P BlenderSource/EnvironmentAssets/Python/build_env.py -- --all
        ... -- --module office              only assets_office.py (loads only that module)
        ... -- --module office --ids desk_office,chair_office --sheet office_test
        ... -- --list
```

Per asset the build writes
* `EnvironmentAssets/<Category folder>/<id>.blend` (source), `Exports/previews/<id>.png` (neutral studio render),
* `Assets/_Project/Art/Models/Env/<category>/<id>.fbx` + `<id>.json` (size, colliders, movable parts, materials),
* an entry in `Assets/_Project/Art/Models/Env/registry.json` and `Documentation/ASSET_REGISTRY.md`.
`--sheet NAME` also writes the contact sheet `Documentation/renders/sheet_NAME.png` of everything just built.

## Files

| file | purpose |
|---|---|
| `build_env.py` | entry point / command line |
| `asset_pipeline.py` | `@asset` registry, finishing (UVs, joining, shading, pivots, LOD1, colliders), validation, studio render, FBX + JSON export |
| `mesh_tools.py` | modelling tools (bevelled boxes, cylinders, lathe, extrusions, tubes, cushions, cloth, quads, grilles, booleans) |
| `material_library.py` | shared PBR material library and its generated tiling textures |
| `label_painter.py` | packaging / sign / screen artwork rendered to texture atlases |
| `products_lib.py`, `catalog.py` | product shapes and the product range with its labels |
| `signage.py` | device screens and printed signs |
| `assets_*.py` | the asset builders, one module per area |

## Conventions

* Metres. Z up. The asset's **front faces -Y**; +X is the viewer's right when looking at the front.
* Origin: on the floor in the middle of the footprint. Wall-mounted assets (`wall=True`): the wall plane is y = 0 and the
  asset extends to -Y; choose z = 0 at the height reference stated in the asset name (usually the asset's bottom edge,
  the validator then skips the floor test). Hanging assets (`hang=True`): the ceiling is z = 0, the asset extends down.
* `dims=(width X, depth Y, height Z)` is validated against the built geometry (tolerance `tol`, default 8 %).
* Real-world sizes. Look them up from experience: a kitchen worktop is 0.90 high, a door 2.0 x 0.8, a chair seat 0.45.

## Writing an asset

```python
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP

@asset("filing_cabinet", "office", "Steel filing cabinet, three drawers", dims=(0.46, 0.62, 1.02),
       interact="drawers slide (parts drawer1..3)", collider="box")
def filing_cabinet():
    steel = M("PaintGrey")
    T.box((0.46, 0.60, 1.02), (0, 0.01, 0.51), steel, bevel=0.004)          # size, centre, material
    for i in range(3):
        p = f"drawer{i + 1}"
        z = 0.18 + i * 0.32
        T.part(p, (0, -0.29, z), slide=(0, -0.42, 0))                       # movable part: slides 0.42 m forward
        T.box((0.42, 0.02, 0.29), (0, -0.30, z), steel, bevel=0.004, part=p)
        T.box((0.14, 0.012, 0.018), (0, -0.316, z + 0.08), M("Chrome"), bevel=0.004, part=p)
```

`@asset(id, category, name, dims, interact="", collider="box"|"compound"|"none", budget=None, wall=False, hang=False,
lod=True, tol=0.08, maxmats=12, notes="", story="")`. Categories: `apt_bedroom apt_living apt_kitchen apt_bathroom
apt_entrance shop shelves products beverages refrigeration checkout coffee office storage wc exterior architecture`.

### mesh_tools (`T`)

All tools take `mat`, `rot=(x, y, z)` degrees, `part="main"`.

| tool | makes |
|---|---|
| `T.box(size, at, mat, bevel=0.003, seg=2)` | bevelled box, `at` = centre |
| `T.boxb(size, at, mat)` | same, `at` = bottom centre |
| `T.rbox(size, at, mat, radius)` | box with a rounded outline as seen from the front (XZ), extruded along Y |
| `T.frame((w, h), bar, depth, at, mat)` | rectangular frame in the XZ plane (door frames, picture frames, gaskets) |
| `T.cyl(r, h, at, mat, seg=24, r2=None, axis='z')` | cylinder / cone, centred on `at`, bevelled rims |
| `T.lathe(profile, at, mat, seg=28, scale=(1,1,1))` | surface of revolution from `[(radius, z), ...]`; start and end with radius 0 to close it |
| `T.torus(R, r, at, mat, arc=360)` | ring or arc |
| `T.extrude(outline, depth, at, mat)` | 2D outline `[(x, z), ...]` (counter-clockwise) extruded along Y |
| `T.rounded_rect(w, h, r)` | outline for `extrude` |
| `T.tube(points, r, at, mat, seg=8, closed=False, smooth=5)` | round tube along a path (cables, hoses, wire, frames); `smooth=0` keeps corners |
| `T.soft(size, at, mat, puff, pinch, wrinkle, seed)` | cushion / pillow / lump; `pinch=1` closes the edges like a pillow, lower values give boxier cushions |
| `T.sheet(w, d, fn, at, mat, res, thickness)` | cloth from a height function `fn(u, v)` with u, v in -1..1, may return `(dx, dy, z)` |
| `T.quad(w, h, at, mat, uvrect)` | flat printed face in the XZ plane facing -Y (labels, screens, posters) |
| `T.grille(w, h, n, at, mat, depth, tilt=25, vertical=False)` | louvre slats |
| `T.mapped_box(size, at, mat, rects)` | printed box, one atlas rectangle per face |
| `T.cut(target, T.cutter_box(size, at))`, `T.cutter_cyl(r, h, at, axis)` | boolean difference (real openings) |
| `T.mark()`, `T.since(mark)`, `T.move(objs, by, rot, about)`, `T.copy(objs, by, rot, about, mirror_x)` | build a group once, then move or repeat it |
| `T.part(name, pivot, axis=(0,0,1), angle=deg)` / `slide=(x, y, z)` | declares a movable part; build its pieces with `part=name` |
| `T.collider(centre, size)` | compound collider boxes (use with `collider="compound"`); `T.no_collider()` |

A flat face rotated to lie on a table: `rot=(-90, 0, yaw)` turns something built in the XZ plane so that it faces up, with its text readable from the front (`rot=(90, 0, 0)` makes it face down). `T.quad` keeps its built winding (front = -Y); normals of loose single faces are not recalculated.
To place a child on a tilted parent use `offset(at, rot, local)` from `assets_benchmark.py`.

### Materials (`M`)

`M("SteelBrushed")` returns a library material - see the list at the top of `material_library.py` (metals, paints,
plastics, rubber, glass and clear plastic, woods, laminates, fabrics, leather, paper, cardboard, ceramic, concrete,
lights and LEDs). Need another colour? `M.paint("OfficeBlueDoor", (r, g, b))`, `M.plastic(...)`, `M.fabric(...)`,
`M.gloss(...)`, `M.glow(name, colour)`, `M.clear(name, colour, alpha)` create a variant - prefix the name with your
area so it cannot collide. Colours are sRGB 0..1. Stay within 12 materials per asset (shared materials batch in Unity).

### Printed artwork (`LP`)

```python
LP.label("off_rota", 300, 420, [("fill", WHITE), ("text", "DIENSTPLAN", 0.5, 0.92, 0.05, BLACK, "bold"), ...],
         smooth=0.2, atlas="Office")          # module level, executed at import
m, r = LP.use("off_rota")                      # inside the builder
T.quad(0.21, 0.297, at, m, r)
```

Elements (coordinates 0..1 of the label, y up, sizes relative to the label height):
`("fill", c)`, `("grad", bottom, top[, horizontal])`, `("rect", x, y, w, h, c[, radius])`, `("ellipse", cx, cy, rx, ry, c)`,
`("circle", cx, cy, r, c)`, `("poly", [(x, y)...], c)`, `("line", x0, y0, x1, y1, width, c)`,
`("text", s, x, y, cap_height, c[, font, align "c"/"l"/"r", max_width, rotation])`, `("icon", kind, cx, cy, size, c[, c2])`,
`("barcode", x, y, w, h)`, `("nutri", x, y, w, h, ink[, paper])`, `("stripes", x, y, w, h, n, c[, slant])`,
`("view", x0, y0, x1, y1)` (lay the following elements out inside this part of the label).
Fonts: bold black regular impact serif cond script mono hand round ui uib verdana times.
Icons: mountain sun leaf drop bean star flame bolt snow wheat cherry citrus cup plus chip heart cow arrow ring noodle.

**Use one atlas name per module** (for example `atlas="Office"`) - an atlas is repacked when its labels change.
The atlas `Screens` is emissive (device displays). Existing labels of `signage.py` and `catalog.py` may be used anywhere.
All brands, logos and texts are invented; never reproduce a real brand, logo or banknote.

### Products

`import products_lib as PL, catalog` - `PL.put("cola_can", (x, y, z), seg=10)` stamps a product;
`PL.row([ids], x0, x1, y_front, z, depth, max_deep, seed, fill)` stocks a shelf run. `PL.size(id)` = (w, d, h).

## Quality rules (enforced by review of the renders, partly by the validator)

* No bare primitives. Model what makes the object recognisable: thickness, bevels, feet, handles, hinges, seams, gaps,
  vents, cables, buttons, labels, rims. An asset below 40 triangles fails validation.
* Movable things are separate parts with the pivot on the real hinge or slide axis.
* Distinct assets only: a recolour is a variant, not a new asset.
* Budgets (triangles): small prop <= 3000, furniture <= 9000-22000, large stocked assets by explicit `budget=`.
* Look at every preview render. Fix what looks wrong before moving on.
