"""
Entry point of the environment asset pipeline.

  blender -b --factory-startup -P build_env.py -- --all
  blender -b --factory-startup -P build_env.py -- --ids fridge_upright,sofa_two_seat
  blender -b --factory-startup -P build_env.py -- --cat checkout [--no-render] [--no-export]
  blender -b --factory-startup -P build_env.py -- --list
  blender -b --factory-startup -P build_env.py -- --sheet benchmark --ids a,b,c     contact sheet of previews
"""
import sys, os, importlib, glob, time
HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import env_common as E
import numpy as np
import bpy

args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []


def opt(name, default=None):
    if name in args:
        i = args.index(name)
        return args[i + 1] if i + 1 < len(args) and not args[i + 1].startswith("--") else True
    return default


def contact_sheet(ids, out, cols=None, cell=450):
    from ns_common import save_png
    imgs = []
    for i in ids:
        p = os.path.join(E.EXPORTS, "previews", i + ".png")
        if not os.path.exists(p):
            continue
        im = bpy.data.images.load(p)
        im.scale(cell, cell)
        a = np.array(im.pixels[:], np.float32).reshape(cell, cell, 4)[..., :3]
        bpy.data.images.remove(im)
        imgs.append(a)
    if not imgs:
        return
    cols = cols or min(len(imgs), 6)
    rows = (len(imgs) + cols - 1) // cols
    sheet = np.full((rows * cell, cols * cell, 3), 0.5, np.float32)
    for k, a in enumerate(imgs):
        r, c = k // cols, k % cols
        sheet[(rows - 1 - r) * cell:(rows - r) * cell, c * cell:(c + 1) * cell] = a
    os.makedirs(os.path.dirname(out), exist_ok=True)
    save_png(sheet, out)
    print("[env] sheet", out)


def main():
    E.reset_scene()
    import material_library as ML
    import label_painter as LP
    import asset_pipeline as AP
    ML.generate_textures(force=bool(opt("--textures")))
    only = ["assets_" + m for m in opt("--module").split(",")] if opt("--module") else None
    for f in sorted(glob.glob(os.path.join(HERE, "assets_*.py"))):
        name = os.path.splitext(os.path.basename(f))[0]
        if only is None or name in only:          # --module loads only those files (other modules may be mid-edit)
            importlib.import_module(name)
    if opt("--list"):
        for aid in AP.ORDER:
            m = AP.ASSETS[aid]
            print(f"{aid:30s} {m['category']:14s} {m['name']}")
        print(len(AP.ORDER), "assets")
        return
    LP.ensure(force=bool(opt("--labels")))
    ids = []
    if opt("--all"):
        ids = list(AP.ORDER)
    if opt("--cat"):
        cats = opt("--cat").split(",")
        ids += [a for a in AP.ORDER if AP.ASSETS[a]["category"] in cats]
    if opt("--module") and not opt("--ids"):
        ids += [a for a in AP.ORDER if AP.ASSETS[a]["module"] in only]
    if opt("--ids"):
        ids += [a for a in opt("--ids").split(",") if a]
    missing = [a for a in ids if a not in AP.ASSETS]
    if missing:
        print("[env] unknown ids:", missing)
        ids = [a for a in ids if a in AP.ASSETS]
    if opt("--sheet") and opt("--sheet-only"):
        contact_sheet(ids, os.path.join(E.DOCS, "renders", f"sheet_{opt('--sheet')}.png"))
        return
    t0 = time.time()
    for aid in ids:
        AP.build(aid, do_render=not opt("--no-render"), do_export=not opt("--no-export"))
    ML.write_manifest()
    reg = AP.write_registry(prune=only is None)
    ok = sum(1 for a in ids if AP.RESULTS[a]["status"] == "ok")
    print(f"[env] built {len(ids)} assets: {ok} ok, {len(ids) - ok} with problems, {time.time() - t0:.0f} s; registry holds {len(reg)}")
    if opt("--sheet"):
        contact_sheet(ids, os.path.join(E.DOCS, "renders", f"sheet_{opt('--sheet')}.png"))


main()
