"""Artwork that is not packaging: device screens (emissive atlas 'Screens') and printed signs ('Signs')."""
import numpy as np
import label_painter as LP
from label_painter import WHITE, BLACK, CREAM

G = (0.07, 0.30, 0.19)          # Rigiblick green
DARK = (0.05, 0.06, 0.08)


def screen(lid, w, h, el):
    return LP.label(lid, w, h, el, 0.9, "Screens")


def sign(lid, w, h, el, smooth=0.3):
    return LP.label(lid, w, h, el, smooth, "Signs")


def price_strip(lid, n=7, seed=1):
    """Shelf-edge strip with n price tickets."""
    rng = np.random.default_rng(seed)
    el = [("fill", (0.93, 0.93, 0.91))]
    for i in range(n):
        x = (i + 0.08) / n
        w = 0.84 / n
        promo = rng.random() < 0.2
        el += [("rect", x, 0.08, w, 0.84, (0.96, 0.85, 0.12) if promo else WHITE),
               ("text", "%d.%d0" % (rng.integers(1, 9), rng.integers(0, 10)), x + w * 0.62, 0.5, 0.5, (0.75, 0.05, 0.05) if promo else BLACK, "black", "c", w * 0.62),
               ("text", "CHF", x + w * 0.16, 0.66, 0.2, BLACK, "bold", "c", w * 0.26),
               ("barcode", x + w * 0.04, 0.12, w * 0.24, 0.34)]
    return sign(lid, 900, 30, el)


price_strip("price_a", 7, 1)
price_strip("price_b", 6, 2)
price_strip("price_c", 8, 3)
price_strip("price_d", 5, 4)

screen("fridge_header", 640, 150, [("grad", (0.02, 0.16, 0.42), (0.10, 0.42, 0.80), True), ("icon", "snow", 0.11, 0.5, 0.30, WHITE),
                                   ("icon", "snow", 0.89, 0.5, 0.30, WHITE), ("text", "EISCHALT", 0.5, 0.60, 0.34, WHITE, "impact", "c", 0.6),
                                   ("text", "kalte Getränke  ·  boissons fraîches", 0.5, 0.2, 0.12, (0.8, 0.92, 1.0), "bold", "c", 0.62)])
screen("temp_display", 100, 44, [("fill", (0.01, 0.01, 0.015)), ("text", "3 °C", 0.5, 0.5, 0.5, (0.3, 0.75, 1.0), "mono", "c", 0.8)])
screen("pos_ui", 520, 330, [
    ("fill", (0.10, 0.11, 0.14)), ("rect", 0, 0.9, 1, 0.1, G), ("text", "RIGIBLICK KASSE 1", 0.02, 0.95, 0.045, WHITE, "bold", "l", 0.5),
    ("text", "Bediener: Nachtschicht", 0.98, 0.95, 0.035, WHITE, "regular", "r", 0.4),
    ("rect", 0.02, 0.2, 0.46, 0.68, (0.95, 0.95, 0.93)),
    ("text", "Kola Nox 50 cl", 0.04, 0.82, 0.035, BLACK, "regular", "l", 0.3), ("text", "2.40", 0.46, 0.82, 0.035, BLACK, "regular", "r", 0.1),
    ("text", "Chnusperli Paprika", 0.04, 0.75, 0.035, BLACK, "regular", "l", 0.3), ("text", "3.95", 0.46, 0.75, 0.035, BLACK, "regular", "r", 0.1),
    ("text", "Kaffee Crème gross", 0.04, 0.68, 0.035, BLACK, "regular", "l", 0.3), ("text", "3.80", 0.46, 0.68, 0.035, BLACK, "regular", "r", 0.1),
    ("text", "Bleifrei 95  Säule 2", 0.04, 0.61, 0.035, BLACK, "regular", "l", 0.3), ("text", "54.10", 0.46, 0.61, 0.035, BLACK, "regular", "r", 0.1),
    ("rect", 0.02, 0.2, 0.46, 0.12, (0.85, 0.87, 0.85)), ("text", "TOTAL CHF", 0.04, 0.26, 0.05, BLACK, "bold", "l", 0.2),
    ("text", "64.25", 0.46, 0.26, 0.07, BLACK, "black", "r", 0.2),
    ("rect", 0.02, 0.03, 0.22, 0.13, (0.15, 0.55, 0.25), 0.02), ("text", "BAR", 0.13, 0.095, 0.05, WHITE, "bold", "c", 0.2),
    ("rect", 0.26, 0.03, 0.22, 0.13, (0.15, 0.35, 0.65), 0.02), ("text", "KARTE", 0.37, 0.095, 0.05, WHITE, "bold", "c", 0.2),
] + [("rect", 0.52 + (i % 4) * 0.118, 0.72 - (i // 4) * 0.17, 0.108, 0.15,
      [(0.75, 0.3, 0.1), (0.2, 0.45, 0.7), (0.55, 0.2, 0.5), (0.2, 0.55, 0.4), (0.7, 0.6, 0.15)][i % 5], 0.015) for i in range(20)]
  + [("text", t, 0.574 + (i % 4) * 0.118, 0.795 - (i // 4) * 0.17, 0.03, WHITE, "bold", "c", 0.1) for i, t in enumerate(
      ["Kaffee", "Gipfeli", "Tabak", "Lotto", "Säule 1", "Säule 2", "Säule 3", "Säule 4", "Zeitung", "Vignette", "Depot", "Gas", "Wäsche", "Storno", "Rabatt", "Retour", "Alter 16", "Alter 18", "Schub", "Bon"])])
screen("pos_customer", 320, 96, [("fill", (0.0, 0.03, 0.01)), ("text", "TOTAL CHF", 0.05, 0.72, 0.2, (0.2, 1.0, 0.45), "mono", "l", 0.6),
                                 ("text", "64.25", 0.95, 0.3, 0.34, (0.2, 1.0, 0.45), "mono", "r", 0.6)])
screen("coffee_ui", 400, 260, [("grad", (0.05, 0.04, 0.03), (0.16, 0.11, 0.07)), ("text", "Wähle dein Getränk", 0.5, 0.9, 0.06, CREAM, "bold", "c", 0.8)]
       + [("rect", 0.04 + (i % 3) * 0.32, 0.46 - (i // 3) * 0.40, 0.28, 0.34, (0.26, 0.18, 0.11), 0.03) for i in range(6)]
       + [("icon", "cup", 0.18 + (i % 3) * 0.32, 0.67 - (i // 3) * 0.40, 0.075, CREAM, (0.5, 0.33, 0.18)) for i in range(6)]
       + [("text", t, 0.18 + (i % 3) * 0.32, 0.52 - (i // 3) * 0.40, 0.04, CREAM, "bold", "c", 0.25) for i, t in enumerate(
           ["Kaffee Crème", "Espresso", "Cappuccino", "Latte", "Schoggi", "Heisswasser"])]
       + [("text", "CHF 3.80", 0.18 + (i % 3) * 0.32, 0.72 - (i // 3) * 0.40 + 0.06, 0.028, (0.9, 0.7, 0.3), "regular", "c", 0.2) for i in range(0)])
screen("desktop", 640, 360, [("grad", (0.04, 0.12, 0.22), (0.10, 0.32, 0.46)), ("icon", "mountain", 0.5, 0.42, 0.34, (0.03, 0.09, 0.16), (0.8, 0.9, 0.95)),
                             ("rect", 0, 0, 1, 0.07, (0.04, 0.05, 0.07)), ("rect", 0.01, 0.012, 0.03, 0.046, G, 0.005),
                             ("text", "23:47", 0.985, 0.035, 0.03, WHITE, "ui", "r", 0.1),
                             ("rect", 0.06, 0.30, 0.42, 0.56, (0.93, 0.93, 0.92)), ("rect", 0.06, 0.80, 0.42, 0.06, G),
                             ("text", "Schichtübergabe.txt", 0.08, 0.83, 0.028, WHITE, "ui", "l", 0.3)]
       + [("rect", 0.08, 0.74 - i * 0.045, 0.30 + 0.07 * ((i * 7) % 4) / 3, 0.012, (0.35, 0.35, 0.38)) for i in range(9)]
       + [("rect", 0.9, 0.82 - i * 0.14, 0.05, 0.09, (0.85, 0.75, 0.3), 0.008) for i in range(3)])
sign("coffee_brand", 300, 60, [("fill", (0.02, 0.02, 0.02)), ("text", "BARISTO  S2", 0.5, 0.5, 0.42, (0.8, 0.8, 0.82), "cond", "c", 0.9)], 0.7)
sign("gondola_header", 900, 130, [("fill", G), ("rect", 0, 0, 1, 0.08, (0.9, 0.75, 0.2)), ("text", "SNACKS  &  GETRÄNKE", 0.5, 0.55, 0.42, WHITE, "black", "c", 0.9)])
sign("pc_badge", 120, 40, [("fill", (0.03, 0.03, 0.035)), ("text", "KERNEL", 0.5, 0.5, 0.45, (0.7, 0.7, 0.72), "cond", "c", 0.9)], 0.7)
for i, (v, c) in enumerate((("10", (0.93, 0.80, 0.30)), ("20", (0.80, 0.35, 0.35)), ("50", (0.40, 0.70, 0.45)), ("100", (0.40, 0.55, 0.85)))):
    # invented note design (not a reproduction of real banknotes)
    sign("note_" + v, 200, 100, [("fill", c), ("rect", 0.04, 0.08, 0.92, 0.84, tuple(min(1, x + 0.25) for x in c)), ("icon", "mountain", 0.3, 0.5, 0.28, c),
                                 ("text", v, 0.74, 0.5, 0.5, tuple(x * 0.35 for x in c), "serif", "c", 0.4),
                                 ("text", "FRANKEN  -  FRANCS", 0.5, 0.14, 0.07, tuple(x * 0.35 for x in c), "bold", "c", 0.8)], 0.25)
