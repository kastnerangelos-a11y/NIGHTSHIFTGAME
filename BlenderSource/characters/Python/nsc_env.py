"""
NIGHT SHIFT character pipeline - environment: paths, the MPFB (MakeHuman) add-on and its asset index.

Run through Blender, never standalone:
  blender -b --factory-startup -P character_generator.py -- --ids kaelin,walter
"""
import bpy, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
CHAR_ROOT = os.path.abspath(os.path.join(HERE, ".."))                    # BlenderSource/Characters
SOURCE = os.path.abspath(os.path.join(CHAR_ROOT, ".."))                  # BlenderSource
PROJECT = os.path.abspath(os.path.join(SOURCE, ".."))                    # Unity project
UNITY_CHAR = os.path.join(PROJECT, "Assets", "_Project", "Art", "Models", "Characters")
UNITY_TEX = os.path.join(UNITY_CHAR, "Tex")
UNITY_REL = "Assets/_Project/Art/Models/Characters"
DOCS = os.path.join(CHAR_ROOT, "Documentation")
EXPORTS = os.path.join(CHAR_ROOT, "Exports")                             # metadata + preview renders
GROUP_DIR = {"customer": "Customers", "employee": "Employees", "horror": "Horror", "player": "Player"}

sys.path.insert(0, os.path.join(SOURCE, "scripts"))                      # ns_common (export settings, texture helpers)

MPFB_MODULE = "bl_ext.user_default.mpfb"
_assets = {}


def ensure_dir(p):
    os.makedirs(p, exist_ok=True)
    return p


def enable_mpfb():
    """MPFB is installed as a Blender extension in the user profile; --factory-startup needs it switched on."""
    try:
        bpy.ops.preferences.addon_enable(module=MPFB_MODULE)
        import importlib
        importlib.import_module(MPFB_MODULE + ".services.humanservice")
    except Exception as e:
        raise RuntimeError("MPFB (MakeHuman Plugin for Blender) is not installed in this Blender profile. "
                           "Install add-on-mpfb-v2.0.18.zip and the CC0 asset packs first (see Documentation/SETUP.md). " + str(e))


def svc(name):
    import importlib
    mod = importlib.import_module(f"{MPFB_MODULE}.services.{name.lower()}")
    return getattr(mod, name)


def asset(kind, name):
    """Absolute path of an installed asset: kind = clothes | hair | eyebrows | eyelashes | eyes | teeth | skins | eyemat."""
    if kind not in _assets:
        A = svc("AssetService")
        if kind == "skins":
            lst = A.list_mhmat_assets("skins")
        elif kind == "eyemat":
            lst = A.list_mhmat_assets("eyes")
        else:
            lst = A.list_mhclo_assets(kind)
        _assets[kind] = {os.path.splitext(os.path.basename(str(p)))[0]: str(p) for p in lst}
    table = _assets[kind]
    if name not in table:
        raise KeyError(f"asset '{name}' ({kind}) is not installed; available: {sorted(table)[:60]}")
    return table[name]


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    enable_mpfb()
    _assets.clear()
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    return sc


def activate(ob):
    for o in bpy.context.view_layer.objects:
        o.select_set(False)
    ob.select_set(True)
    bpy.context.view_layer.objects.active = ob
