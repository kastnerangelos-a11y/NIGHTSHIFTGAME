Retired on 2026-12-12: the first character pipeline (hand-built primitive bodies).
It has been replaced by BlenderSource/Characters/Python (MakeHuman/MPFB based).
Do not run build_characters.py again: it would write old models over the new cast.
ns_body.py and ns_rig.py stay in the parent folder because build_anims.py (the shared
animation library and its skeleton) still uses them.
