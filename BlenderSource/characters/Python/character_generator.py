"""
NIGHT SHIFT - character generator (entry point).

  blender -b --factory-startup -P character_generator.py -- --ids kaelin,walter
  blender -b --factory-startup -P character_generator.py -- --all [--no-render]

Per character: body -> rig -> skin/face parts -> hair -> clothes -> tailored garments -> facial shape keys ->
clean-up/merge -> LODs -> validation -> preview renders -> FBX + manifest (Unity) + .blend + metadata.
"""
import bpy, sys, os, json, time, traceback

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import nsc_env as env
import body_builder, rig_builder, face_builder, hair_builder, clothing_builder, material_builder as mb
import unity_exporter, character_validator, preview_renderer
from character_registry import CHARACTERS, ORDER


def expand_targets(t):
    out = {}
    for k, w in t.items():
        if w == 0:
            continue
        if k.startswith("lr:"):
            out["l-" + k[3:]] = w
            out["r-" + k[3:]] = w
        else:
            out[k] = w
    # negative weights use the opposite target of the pair
    fixed = {}
    for k, w in out.items():
        if w < 0:
            for a, b in (("-incr", "-decr"), ("-up", "-down"), ("-out", "-in"), ("-forward", "-backward"), ("-convex", "-concave")):
                if k.endswith(a):
                    k, w = k[:-len(a)] + b, -w
                    break
        fixed[k] = w
    return fixed


def build(cid, render=True):
    t0 = time.time()
    spec = dict(CHARACTERS[cid])
    spec["targets"] = expand_targets(spec.get("targets", {}))
    env.reset_scene()
    mb._cache.clear()
    manifest = {"id": cid, "num": spec["num"], "name": spec["name"], "role": spec["role"], "group": spec["group"],
                "height": spec["height"], "materials": {}, "objects": [],
                "rest_face": spec["face"].get("rest", {}), "never_blink": bool(spec["face"].get("never_blink", False)),
                "movement": spec.get("movement", {})}
    Human = env.svc("HumanService")

    base = body_builder.build_body(spec)
    rig = rig_builder.build_rig(base)

    # skin
    sk = spec["skin"]
    Human.set_character_skin(env.asset("skins", sk["asset"]), base, skin_type="GAMEENGINE", material_instances=False)
    painter = hair_builder.skin_painter(base, spec)
    mb.export_pack_material(base, cid, "Skin", kind="skin", rough=sk.get("rough", 0.62), tint=sk.get("tint"),
                            saturation=sk.get("saturation", 1.0), brightness=sk.get("brightness", 1.0), painter=painter,
                            mode="opaque", manifest=manifest, unique=True)

    # face parts
    parts = face_builder.add_face_parts(base, spec)
    f = spec["face"]
    eye_tex = os.path.join(os.path.dirname(env.asset("eyemat", f.get("eyes", "brown"))), f.get("eyes", "brown") + "_eye.png")
    if not os.path.exists(eye_tex):
        raise RuntimeError(f"eye texture missing: {eye_tex}")
    for n in parts["Eyes"].data.materials[0].node_tree.nodes:
        if n.type == 'TEX_IMAGE':
            n.image = bpy.data.images.load(eye_tex, check_existing=True)
    mb.export_pack_material(parts["Eyes"], cid, "Eyes", kind="eyes", rough=0.12, mode="opaque", saturation=f.get("eye_saturation", 0.75),
                            manifest=manifest, unique=True)
    mb.export_pack_material(parts["Brows"], cid, "Brows", kind="face", rough=0.7, dye_color=f.get("brow_color"), mode="fade",
                            manifest=manifest, unique=True)
    mb.export_pack_material(parts["Lashes"], cid, "Lashes", kind="face", rough=0.7, mode="fade", manifest=manifest, unique=True)
    mb.export_pack_material(parts["Teeth"], cid, "Teeth", kind="face", rough=0.35, mode="opaque",
                            brightness=f.get("teeth_brightness", 0.92), manifest=manifest, unique=True)

    hair = hair_builder.add_hair(base, cid, spec, manifest)

    clothes = []
    for item in spec.get("outfit", []) + spec.get("accessories", []):
        clothes.append(clothing_builder.add_pack_item(base, cid, item, manifest))
    under = clothes[:len(spec.get("outfit", []))]
    hidden = []
    for g in spec.get("tailored", []):
        ob, region = clothing_builder.tailor(base, rig, cid, dict(g, seed=spec["seed"]), manifest)
        clothes.append(ob)
        hidden += clothing_builder.hidden_body_verts(base, rig, region)
        for u in under:
            n = clothing_builder.trim_under(u, base, rig, region)
            if n:
                print(f"[character] {cid}: {u.name}: {n} vertices under {g['part']} removed")

    # facial shape keys (after everything that reads the base mesh's rest shape)
    keys = face_builder.build_expressions(base)
    for name in ("Brows", "Lashes", "Teeth"):
        face_builder.transfer_keys(base, parts[name], keys)

    # clean-up and merge
    removed = unity_exporter.strip_body(base, hidden)
    rig_builder.bind_eyes(parts["Eyes"])
    base.name = "Body"
    body = unity_exporter.join(base, [parts["Eyes"], parts["Brows"], parts["Lashes"], parts["Teeth"]])
    body.name = "Body"
    meshes = [body]
    if clothes:
        outfit = unity_exporter.join(clothes[0], clothes[1:])
        outfit.name = "Outfit"
        meshes.append(outfit)
    if hair:
        hair.name = "Hair"
        meshes.append(hair)
    rig_builder.rename_for_unity(rig, meshes)
    for m in meshes:
        for md in list(m.modifiers):
            if md.type != 'ARMATURE':
                m.modifiers.remove(md)
        rig_builder.ensure_armature_mod(m, rig)
        rig_builder.clean_weights(m, rig)
        for p in m.data.polygons:
            p.use_smooth = True
    unity_exporter.ground_character(rig, meshes)          # soles (not bare feet) stand on z = 0
    s = spec["height"] / body_builder_height(body)
    unity_exporter.scale_character(rig, meshes, s)
    lods = unity_exporter.make_lods(meshes)

    ok, checks = character_validator.validate(cid, spec, rig, meshes, manifest)
    out_dir = env.ensure_dir(os.path.join(env.EXPORTS, cid))
    if render:
        for o in lods:
            o.hide_render = True
        preview_renderer.render_character(cid, rig, body, spec["height"], out_dir)
        for o in lods:
            o.hide_render = False
    blend = unity_exporter.export(cid, spec, rig, meshes, lods, manifest)
    meta = dict(id=cid, num=spec["num"], name=spec["name"], role=spec["role"], group=spec["group"], age=spec["age"],
                height=spec["height"], personality=spec.get("personality", ""), movement=spec.get("movement", {}),
                voice=spec.get("voice", ""), triangles=manifest["triangles"], triangles_lod=manifest["triangles_lod"],
                meshes=manifest["objects"], materials=sorted(manifest["materials"]),
                textures=sorted({e[k] for e in manifest["materials"].values() for k in ("albedo", "normal") if e.get(k)}),
                shape_keys=keys, bones=len(rig.data.bones), blend=os.path.relpath(blend, env.PROJECT).replace("\\", "/"),
                fbx=f"{env.UNITY_REL}/{cid}.fbx", prefab=f"Assets/_Project/Resources/Characters/{cid}.prefab",
                sources=dict(body=f"MakeHuman base mesh (CC0) via MPFB 2.0.18, skin '{spec['skin']['asset']}'",
                             hair=(spec.get("hair") or {}).get("asset"),
                             clothes=[i["asset"] for i in spec.get("outfit", []) + spec.get("accessories", [])],
                             tailored=[g["part"] for g in spec.get("tailored", [])]),
                skin_vertices_removed=removed, validation=checks, valid=ok, build_seconds=round(time.time() - t0, 1))
    with open(os.path.join(out_dir, f"{cid}.json"), "w", encoding="utf-8") as fh:
        json.dump(meta, fh, indent=1, ensure_ascii=False)
    bad = [c for c in checks if not c["ok"]]
    print(f"[character] {cid}: {manifest['triangles']} tris (LOD {manifest['triangles_lod']}), {len(manifest['materials'])} materials, "
          f"{len(keys)} shape keys, validation {'OK' if ok else 'FAILED'} ({len(checks) - len(bad)}/{len(checks)}), {time.time() - t0:.0f} s")
    for c in bad:
        print(f"[character]   FAILED {c['check']}: {c['detail']}")
    return ok


def body_builder_height(body):
    return max(v.co.z for v in body.data.vertices if True)


def main():
    argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    ids = ORDER if "--all" in argv else []
    if "--ids" in argv:
        ids = argv[argv.index("--ids") + 1].split(",")
    render = "--no-render" not in argv
    results = {}
    for cid in ids:
        try:
            results[cid] = build(cid, render)
        except Exception:
            traceback.print_exc()
            results[cid] = False
            print(f"[character] {cid}: BUILD ERROR")
    print("[characters] " + ", ".join(f"{k}={'ok' if v else 'FAILED'}" for k, v in results.items()))


if __name__ == "__main__":
    main()
