"""Every distinct product of the catalogue as a stand-alone asset (hero quality, 20 segments)."""
from asset_pipeline import asset
import products_lib as PL
import catalog

DRINK_SHAPES = {"pet05", "pet15", "pet033", "beer033", "wine075", "spirit07", "smoothie", "can330", "can250", "can500",
                "carton1l", "carton05", "brick025"}


def _register(pid):
    p = PL.PRODUCTS[pid]
    cat = "beverages" if p["shape"] in DRINK_SHAPES else "products"

    @asset("prod_" + pid, cat, p["name"], dims=p["size"], collider="box", interact="pick up / scan / restock", lod=False,
           tol=0.12, notes="variant" if pid in catalog.VARIANTS else "")
    def build(pid=pid):
        PL.put(pid, (0, 0, 0), seg=20)
    build.__module__ = __name__


for _pid in list(PL.PRODUCTS):
    _register(_pid)
