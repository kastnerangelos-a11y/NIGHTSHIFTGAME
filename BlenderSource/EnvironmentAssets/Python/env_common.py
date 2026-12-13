"""Paths and scene helpers shared by the environment asset pipeline."""
import bpy, os, sys

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, ".."))                               # BlenderSource/EnvironmentAssets
SOURCE = os.path.abspath(os.path.join(ROOT, ".."))                             # BlenderSource
PROJECT = os.path.abspath(os.path.join(SOURCE, ".."))                          # Unity project
UNITY_ENV_REL = "Assets/_Project/Art/Models/Env"
UNITY_ENV = os.path.join(PROJECT, *UNITY_ENV_REL.split("/"))
EXPORTS = os.path.join(ROOT, "Exports")                                        # previews, metadata
DOCS = os.path.join(ROOT, "Documentation")
sys.path.insert(0, os.path.join(SOURCE, "scripts"))                            # ns_common


def unity_rel(path):
    return os.path.relpath(path, PROJECT).replace("\\", "/")


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.unit_settings.system = 'METRIC'
    sc.unit_settings.scale_length = 1.0
    return sc


def clear_objects():
    for ob in list(bpy.data.objects):
        bpy.data.objects.remove(ob)
    for me in list(bpy.data.meshes):
        if me.users == 0:
            bpy.data.meshes.remove(me)
    bpy.context.view_layer.update()


# category -> source folder (below EnvironmentAssets)
FOLDERS = {
    "apt_bedroom": "Apartment/Bedroom", "apt_living": "Apartment/LivingRoom", "apt_kitchen": "Apartment/Kitchen",
    "apt_bathroom": "Apartment/Bathroom", "apt_entrance": "Apartment/Entrance",
    "shop": "GasStation/Shop", "shelves": "GasStation/Shelves", "products": "GasStation/Products",
    "beverages": "GasStation/Beverages", "refrigeration": "GasStation/Refrigerators", "checkout": "GasStation/Checkout",
    "coffee": "GasStation/CoffeeStation", "office": "GasStation/Office", "storage": "GasStation/Storage",
    "wc": "GasStation/Bathroom", "exterior": "GasStation/Exterior", "architecture": "Architecture",
}
