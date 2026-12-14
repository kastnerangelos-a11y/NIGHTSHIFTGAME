"""Every product of the catalogue as a stand-alone asset (hero quality, 20 segments). Flavour / colour variants are
built too (shelves need them) and carry notes="variant"."""
from asset_pipeline import asset
import products_lib as PL
import catalog

DRINK_SHAPES = {"pet05", "pet15", "pet033", "beer033", "wine075", "spirit07", "smoothie", "can330", "can250", "can500",
                "carton1l", "carton05", "brick025", "pet_sport", "cup_straw", "sixpack", "crate20", "bagbox3l", "shot"}
FLAT = {"hang_card", "sticker_pack", "magazine", "newspaper", "scratch_pad", "lighter", "map_folded", "sachet", "blister_batt",
        "blister_cable", "sliced_pack", "tin_flat", "tin_pet", "bar", "bar_small", "flowwrap", "lolly", "tissue_pack", "banana", "croissant",
        "bread_roll", "pretzel", "apple", "butter", "cheese_wedge"}


def _register(pid):
    p = PL.PRODUCTS[pid]
    cat = "beverages" if p["shape"] in DRINK_SHAPES else "products"

    @asset("prod_" + pid, cat, p["name"], dims=p["size"], collider="box",
           interact="pick up / scan / restock", lod=False, tol=0.12, budget=9000 if p["shape"] in ("crate20", "lighter_tray") else None,
           notes=("alias of prod_" + PL.ALIASES[pid]) if pid in PL.ALIASES else ("variant" if pid in catalog.VARIANTS else ""))
    def build(pid=pid):
        PL.put(pid, (0, 0, 0), seg=20)
    build.__module__ = __name__


for _pid in list(PL.PRODUCTS):
    _register(_pid)
