"""
The Rigiblick product range: every product sold in the shop (and found at home), with its packaging artwork.
All brands are invented for this game. Variants that only differ in colour / flavour reuse a shape and are
listed in VARIANTS - they fill shelves but are not counted as separate assets.
"""
from products_lib import wrap, pack, art, product, dark, light, mix, MAKER
from label_painter import WHITE, BLACK, CREAM
import label_painter as LP

RED = (0.72, 0.07, 0.08); NAVY = (0.06, 0.12, 0.30); SKY = (0.36, 0.66, 0.86); ICE = (0.80, 0.91, 0.96)
ORANGE = (0.93, 0.47, 0.06); YELLOW = (0.96, 0.78, 0.10); LIME = (0.55, 0.80, 0.12); GREEN = (0.10, 0.42, 0.20)
PEACH = (0.96, 0.62, 0.40); BROWN = (0.30, 0.17, 0.09); GOLD = (0.80, 0.62, 0.22); PURPLE = (0.38, 0.14, 0.46)
PINK = (0.90, 0.36, 0.54); TEAL = (0.05, 0.45, 0.46); CHAR = (0.07, 0.07, 0.08); SILVER = (0.74, 0.76, 0.78)
NEON = (0.62, 0.95, 0.12); WINE = (0.35, 0.05, 0.12); MINT = (0.50, 0.84, 0.70); BLUE = (0.10, 0.30, 0.66)

VARIANTS = set()


def var(pid, *a, **k):
    VARIANTS.add(pid)
    return product(pid, *a, **k)


# ---------------------------------------------------------------------------------------------- drinks
L = wrap("l_kola", "KOLA NOX", "Original", RED, dark(RED, 0.45), WHITE, "star", "band", "impact", weight="33 cl")
product("cola_can", "can330", L, "Kola Nox cola, 33 cl can")
product("cola_pet", "pet05", L, "Kola Nox cola, 50 cl bottle", liquid=(0.07, 0.03, 0.02), cap=RED)
product("cola_pet15", "pet15", L, "Kola Nox cola, 1.5 l bottle", liquid=(0.07, 0.03, 0.02), cap=RED)
L = wrap("l_kola_zero", "KOLA NOX", "Zero Zucker", CHAR, RED, WHITE, "star", "band", "impact", weight="33 cl")
var("cola_zero_can", "can330", L)
var("cola_zero_pet", "pet05", L, liquid=(0.07, 0.03, 0.02), cap=CHAR)
L = wrap("l_zischti_o", "Zischti", "Orange", ORANGE, YELLOW, WHITE, "citrus", "stripe", "script", weight="50 cl")
product("soda_orange_pet", "pet05", L, "Zischti orange soda, 50 cl", liquid=(0.95, 0.50, 0.05), cap=ORANGE)
var("soda_orange_can", "can330", L)
L = wrap("l_zischti_z", "Zischti", "Zitrone", YELLOW, LIME, dark(GREEN, 0.7), "citrus", "stripe", "script", weight="50 cl")
var("soda_lemon_pet", "pet05", L, liquid=(0.93, 0.93, 0.62), cap=LIME)
var("soda_lemon_can", "can330", L)
L = wrap("l_wasser_still", "GLETSCHERLI", "stilles Bergwasser", ICE, SKY, NAVY, "mountain", "window", "cond", weight="50 cl")
product("water_still_pet", "pet05", L, "Gletscherli still water, 50 cl", liquid=(0.78, 0.89, 0.94), cap=SKY)
product("water_still_pet15", "pet15", L, "Gletscherli still water, 1.5 l", liquid=(0.78, 0.89, 0.94), cap=SKY)
L = wrap("l_wasser_laut", "GLETSCHERLI", "mit Kohlensäure", NAVY, SKY, WHITE, "mountain", "badge", "cond", weight="50 cl")
var("water_sparkling_pet", "pet05", L, liquid=(0.74, 0.86, 0.93), cap=NAVY)
var("water_sparkling_pet15", "pet15", L, liquid=(0.74, 0.86, 0.93), cap=NAVY)
L = wrap("l_eistee", "Seebrise", "Eistee Pfirsich", PEACH, TEAL, WHITE, "leaf", "diag", "round", weight="50 cl")
product("icetea_pet", "pet05", L, "Seebrise peach iced tea, 50 cl", liquid=(0.62, 0.33, 0.10), cap=TEAL)
var("icetea_pet15", "pet15", L, liquid=(0.62, 0.33, 0.10), cap=TEAL)
L = wrap("l_eistee_z", "Seebrise", "Eistee Zitrone", YELLOW, TEAL, dark(TEAL, 0.6), "leaf", "diag", "round", weight="50 cl")
var("icetea_lemon_pet", "pet05", L, liquid=(0.66, 0.42, 0.12), cap=YELLOW)
L = wrap("l_nachtfalter", "NACHTFALTER", "Energy Drink", CHAR, NEON, WHITE, "bolt", "dark", "impact", px=(480, 300), weight="25 cl")
product("energy_can", "can250", L, "Nachtfalter energy drink, 25 cl can")
L = wrap("l_foehn", "FÖHN", "Energy  zuckerfrei", SILVER, BLUE, NAVY, "bolt", "diag", "impact", px=(480, 300), weight="25 cl")
var("energy_blue_can", "can250", L)
L = wrap("l_kafichalt", "Kafi Chalt", "Latte Macchiato", (0.86, 0.76, 0.62), BROWN, BROWN, "bean", "window", "serif", px=(480, 300), weight="25 cl")
product("icecoffee_can", "can250", L, "Kafi Chalt iced coffee, 25 cl can")
L = wrap("l_hopfenhans", "HOPFENHANS", "Lager hell", (0.90, 0.84, 0.66), GREEN, dark(GREEN, 0.6), "wheat", "badge", "serif", px=(480, 300), weight="33 cl", smooth=0.4)
product("beer_bottle", "beer033", L, "Hopfenhans lager, 33 cl bottle", glass=(0.20, 0.09, 0.02), cap=GOLD)
product("beer_can", "can500", L, "Hopfenhans lager, 50 cl can")
L = wrap("l_seebock", "SEEBOCK", "Dunkel", (0.16, 0.10, 0.07), GOLD, CREAM, "wheat", "dark", "serif", px=(480, 300), weight="50 cl", smooth=0.4)
var("beer_dark_can", "can500", L)
var("beer_dark_bottle", "beer033", L, glass=(0.14, 0.06, 0.02), cap=CHAR)
L = wrap("l_rebhang_r", "Rebhang", "Merlot  Ticino", CREAM, WINE, WINE, "leaf", "window", "times", px=(480, 340), weight="75 cl", smooth=0.3)
product("wine_red", "wine075", L, "Rebhang Merlot, 75 cl", glass=(0.03, 0.035, 0.02), cap=WINE)
L = wrap("l_rebhang_w", "Rebhang", "Chasselas  La Côte", CREAM, GOLD, dark(GREEN, 0.6), "leaf", "window", "times", px=(480, 340), weight="75 cl", smooth=0.3)
var("wine_white", "wine075", L, glass=(0.30, 0.36, 0.12), cap=GOLD)
L = wrap("l_alpengeist", "ALPENGEIST", "Kräuterbrand 38%", (0.10, 0.16, 0.10), GOLD, CREAM, "leaf", "dark", "serif", px=(480, 340), weight="70 cl", smooth=0.3)
product("spirit_herb", "spirit07", L, "Alpengeist herbal spirit, 70 cl", glass=(0.36, 0.20, 0.05), cap=CHAR)
L = wrap("l_chriesi", "CHRIESIWASSER", "Kirsch 40%", CREAM, RED, dark(RED, 0.6), "cherry", "window", "serif", px=(480, 340), weight="70 cl", smooth=0.3)
var("spirit_kirsch", "spirit07", L, glass=(0.80, 0.84, 0.84), cap=RED)
L = wrap("l_fruchtwerk", "Fruchtwerk", "Beeren Smoothie", PURPLE, PINK, WHITE, "cherry", "badge", "round", px=(420, 260), weight="25 cl")
product("smoothie_berry", "smoothie", L, "Fruchtwerk berry smoothie", liquid=(0.45, 0.10, 0.30), cap=WHITE)
L = wrap("l_fruchtwerk_m", "Fruchtwerk", "Mango Smoothie", ORANGE, YELLOW, WHITE, "sun", "badge", "round", px=(420, 260), weight="25 cl")
var("smoothie_mango", "smoothie", L, liquid=(0.95, 0.62, 0.10), cap=WHITE)

# cartons
L = pack("l_muuh", "MUUH!", "Vollmilch 3.5%", SKY, WHITE, WHITE, "cow", "window", "black", px=(220, 520), weight="1 L", atlas="Drinks", side=1.0, text="Pasteurisierte Schweizer Vollmilch.")
product("milk_carton", "carton1l", L, "Muuh! whole milk, 1 l carton", side=1.0, cap=SKY)
L = pack("l_sunnehang", "Sunnehang", "Orangensaft", ORANGE, YELLOW, WHITE, "citrus", "diag", "round", px=(220, 520), weight="1 L", atlas="Drinks", side=1.0, text="100% Fruchtsaft aus Konzentrat.")
product("juice_carton", "carton1l", L, "Sunnehang orange juice, 1 l carton", side=1.0, cap=ORANGE)
L = pack("l_sunnehang_a", "Sunnehang", "Apfelsaft", (0.60, 0.72, 0.16), YELLOW, WHITE, "leaf", "diag", "round", px=(220, 520), weight="1 L", atlas="Drinks", side=1.0, text="100% Apfelsaft, naturtrüb.")
var("juice_apple_carton", "carton1l", L, side=1.0, cap=GREEN)
L = pack("l_schoggimuuh", "SchoggiMuuh", "Schoggidrink", BROWN, YELLOW, WHITE, "cow", "badge", "round", px=(200, 330), weight="25 cl", atlas="Drinks", side=0.63)
product("choco_milk_brick", "brick025", L, "SchoggiMuuh chocolate milk brick", side=0.63)

# ---------------------------------------------------------------------------------------------- snacks
L = pack("l_chips_pap", "Chnusperli", "Paprika Chips", RED, YELLOW, WHITE, "chip", "badge", "round", px=(300, 420), weight="175 g", smooth=0.7, tag="NEU")
product("chips_paprika", "bag_chips", L, "Chnusperli paprika crisps, 175 g")
L = pack("l_chips_nat", "Chnusperli", "Nature gesalzen", BLUE, WHITE, WHITE, "chip", "badge", "round", px=(300, 420), weight="175 g", smooth=0.7)
var("chips_nature", "bag_chips", L)
L = pack("l_flips", "BERGFLIPS", "Erdnuss", YELLOW, ORANGE, dark(BROWN, 0.7), "mountain", "diag", "impact", px=(300, 420), weight="200 g", smooth=0.7)
product("peanut_flips", "bag_chips", L, "Bergflips peanut puffs, 200 g")
L = pack("l_nuessli", "Nüsslihans", "Erdnüsse gesalzen", (0.16, 0.36, 0.22), GOLD, CREAM, "ring", "dark", "serif", px=(260, 360), weight="150 g", smooth=0.65)
product("peanuts_bag", "bag_small", L, "Nüsslihans salted peanuts, 150 g")
L = pack("l_brumm", "Brummbären", "Fruchtgummi", (0.98, 0.84, 0.20), RED, dark(RED, 0.7), "heart", "stripe", "round", px=(240, 380), weight="200 g", smooth=0.7)
product("gummy_bears", "bag_sweets", L, "Brummbären fruit gums, 200 g")
L = pack("l_suuri", "Suuri Zunge", "saure Schnüre", LIME, PINK, PURPLE, "bolt", "diag", "round", px=(240, 380), weight="150 g", smooth=0.7)
var("sour_sweets", "bag_sweets", L)
L = pack("l_gipfel", "GIPFELGLÜCK", "Milchschoggi", (0.35, 0.16, 0.42), GOLD, CREAM, "mountain", "dark", "serif", px=(320, 170), weight="100 g", smooth=0.55, side=0.15)
product("chocolate_bar", "bar", L, "Gipfelglück milk chocolate, 100 g", side=0.15)
L = pack("l_gipfel_d", "GIPFELGLÜCK", "Noir 72%", (0.10, 0.07, 0.06), GOLD, CREAM, "mountain", "dark", "serif", px=(320, 170), weight="100 g", smooth=0.55, side=0.15)
var("chocolate_bar_dark", "bar", L, side=0.15)
L = pack("l_riegu", "RIEGU", "Caramel", ORANGE, BROWN, WHITE, "bolt", "diag", "impact", px=(300, 110), weight="50 g", smooth=0.7, side=0.45)
product("candy_bar", "bar_small", L, "Riegu caramel bar, 50 g", side=0.45)
L = pack("l_riegu_n", "RIEGU", "Haselnuss", GREEN, BROWN, WHITE, "bolt", "diag", "impact", px=(300, 110), weight="50 g", smooth=0.7, side=0.45)
var("candy_bar_nut", "bar_small", L, side=0.45)
L = pack("l_frischluft", "FRISCHLUFT", "Kaugummi Minze", MINT, TEAL, dark(TEAL, 0.5), "snow", "band", "cond", px=(200, 290), weight="24 Stk", side=0.4)
product("gum_pack", "box_small", L, "Frischluft mint chewing gum", side=0.4)
L = pack("l_guetzli", "Guetzli", "Butterherzen", (0.88, 0.70, 0.36), RED, dark(BROWN, 0.8), "heart", "window", "script", px=(380, 160), weight="125 g", side=0.31)
product("biscuits_box", "box_biscuit", L, "Guetzli butter biscuits, 125 g", side=0.31)
L = pack("l_morgerot", "MORGEROT", "Knusper Müesli", ORANGE, YELLOW, WHITE, "sun", "badge", "black", px=(300, 440), weight="500 g", side=0.34, text="Haferflocken, Honig, Haselnüsse, Rosinen.")
product("cereal_box", "box_cereal", L, "Morgerot crunchy muesli, 500 g", side=0.34)
L = pack("l_kraeuter", "Alpkraft", "Alpenkräuter Tee", (0.25, 0.45, 0.25), CREAM, CREAM, "leaf", "window", "serif", px=(330, 190), weight="20 Beutel", side=0.5)
product("tea_box", "box_tea", L, "Alpkraft herbal tea, 20 bags", side=0.5)
L = wrap("l_nudle", "NUDLE BLITZ", "Poulet", (0.95, 0.80, 0.25), RED, dark(RED, 0.7), "noodle", "band", "impact", px=(520, 200), weight="65 g", atlas="Food", smooth=0.4)
product("noodle_cup", "noodle_cup", L, "Nudle Blitz instant noodles")
L = wrap("l_nudle_s", "NUDLE BLITZ", "scharf", RED, YELLOW, WHITE, "flame", "band", "impact", px=(520, 200), weight="65 g", atlas="Food", smooth=0.4)
var("noodle_cup_hot", "noodle_cup", L)
L = wrap("l_ravioli", "DOSECHUCHI", "Ravioli Tomate", (0.80, 0.16, 0.10), YELLOW, WHITE, "sun", "badge", "round", px=(520, 220), weight="400 g", atlas="Food", smooth=0.35)
product("ravioli_tin", "tin400", L, "Dosechuchi ravioli, 400 g tin")
L = wrap("l_suppe", "DOSECHUCHI", "Gulaschsuppe", (0.45, 0.20, 0.10), ORANGE, WHITE, "flame", "badge", "round", px=(520, 220), weight="400 g", atlas="Food", smooth=0.35)
var("soup_tin", "tin400", L)
L = wrap("l_seefang", "SEEFANG", "Thon in Öl", NAVY, YELLOW, WHITE, "drop", "band", "cond", px=(520, 90), weight="160 g", atlas="Food", smooth=0.35)
product("tuna_tin", "tin200", L, "Seefang tuna, 160 g tin")
L = wrap("l_grosi", "Grosi's", "Aprikosen Konfi", CREAM, ORANGE, dark(BROWN, 0.8), "leaf", "window", "script", px=(460, 120), weight="340 g", atlas="Food", smooth=0.3)
product("jam_jar", "jar", L, "Grosi's apricot jam", content=(0.85, 0.42, 0.06), lidc=(0.80, 0.16, 0.12))
L = wrap("l_wachmacher", "WACHMACHER", "Instant Kaffee", CHAR, GOLD, CREAM, "bean", "dark", "cond", px=(420, 160), weight="200 g", atlas="Food", smooth=0.3)
product("instant_coffee_jar", "jar_tall", L, "Wachmacher instant coffee", content=(0.13, 0.07, 0.03), lidc=CHAR)
L = pack("l_roestwerk", "RÖSTWERK", "Crema  ganze Bohnen", (0.13, 0.10, 0.09), GOLD, CREAM, "bean", "dark", "cond", px=(240, 440), weight="500 g", smooth=0.5, side=0.6)
product("coffee_beans_bag", "bag_coffee", L, "Röstwerk coffee beans, 500 g", side=0.6)
L = pack("l_znueni", "Znüni", "Schinken & Ei", CREAM, GREEN, WHITE, "wheat", "sandwich", "round", px=(330, 200), weight="180 g", side=0.45, text="Weizenbrot, Schinken, Ei, Salat. Gekühlt lagern.")
product("sandwich_ham", "wedge", L, "Znüni ham & egg sandwich", side=0.45, fill=("salad", "ham"), fill2=("egg", "ham"))
L = pack("l_znueni_k", "Znüni", "Käse & Gurke", CREAM, ORANGE, WHITE, "wheat", "sandwich", "round", px=(330, 200), weight="180 g", side=0.45, text="Weizenbrot, Bergkäse, Gurke. Gekühlt lagern.")
var("sandwich_cheese", "wedge", L, side=0.45, fill=("cucumber", "cheese"), fill2=("cucumber", "cheese"))
L = pack("l_ofefrisch", "OFEFRISCH", "Pizza Margherita", (0.12, 0.30, 0.16), RED, CREAM, "flame", "badge", "black", px=(360, 360), weight="350 g", side=0.13, text="Tiefgekühlt. Bei -18 °C lagern.")
product("frozen_pizza", "box_pizza", L, "Ofefrisch frozen pizza", side=0.13)
L = pack("l_hoernli", "Hörnli", "Teigwaren", YELLOW, BLUE, NAVY, "wheat", "band", "round", px=(260, 360), weight="500 g", smooth=0.6)
product("pasta_bag", "bag_small", L, "Hörnli pasta, 500 g")
L = wrap("l_joghurt", "MUUH!", "Jogurt Erdbeer", PINK, WHITE, WHITE, "cherry", "band", "black", px=(420, 130), weight="180 g", atlas="Food", smooth=0.4)
product("yoghurt_cup", "yoghurt", L, "Muuh! strawberry yoghurt")
# tobacco behind the counter (plain fictional packs with a large warning panel)
for pid, nm, c, a in (("smokes_red", "NORDWAND", RED, WHITE), ("smokes_blue", "NORDWAND", NAVY, SILVER), ("smokes_gold", "SENTIS", (0.92, 0.90, 0.84), GOLD)):
    L = pack("l_" + pid, nm, "Filter 20", c, a, a if c != (0.92, 0.90, 0.84) else NAVY, None, "plain", "cond", px=(150, 230), weight="20", side=0.41,
             text="Rauchen schadet Ihrer Gesundheit.")
    (product if pid == "smokes_red" else var)(pid, "box_pack", L, "Cigarette pack (fictional brand)", side=0.41)


# ---------------------------------------------------------------------------------------------- car, kiosk, household
def kiosk(lid, brand, sub, base, accent, ink=WHITE, icon=None, style="band", font="black", px=(300, 400), weight="", side=0.25, text=None,
          smooth=0.5, tag=None):
    return pack(lid, brand, sub, base, accent, ink, icon, style, font, px=px, smooth=smooth, weight=weight, atlas="Kiosk", side=side, text=text,
                food=False, tag=tag)


OILTXT = "Für Benzin- und Dieselmotoren.|Altöl bei der Sammelstelle abgeben.|Huile moteur - rapporter l'huile usagée.|Ausser Reichweite von Kindern aufbewahren."
L = kiosk("l_oil", "VOLLGAS", "5W-30", (0.13, 0.13, 0.14), SILVER, BLACK, "drop", "sticker", "impact", px=(210, 460), weight="1 L", text=OILTXT)
product("motor_oil", "oil1l", L, "Vollgas 5W-30 motor oil, 1 l bottle", body=(0.13, 0.13, 0.14), cap=RED)
L = kiosk("l_oil_b", "VOLLGAS", "10W-40", (0.72, 0.56, 0.16), CREAM, BLACK, "drop", "sticker", "impact", px=(210, 460), weight="1 L", text=OILTXT)
var("motor_oil_10w40", "oil1l", L, body=(0.72, 0.56, 0.16), cap=CHAR)
WASHTXT = "Scheibenreiniger gebrauchsfertig.|Frostschutz bis -20 °C.|Lave-glace prêt à l'emploi.|Nicht trinken. Enthält Ethanol."
L = kiosk("l_wash", "KLARBLICK", "Winter -20°C", (0.22, 0.52, 0.86), WHITE, NAVY, "snow", "sticker", "cond", px=(330, 420), weight="5 L", text=WASHTXT)
product("screenwash_5l", "jerry5l", L, "Klarblick screen wash -20 °C, 5 l canister", body=(0.22, 0.52, 0.86), cap=NAVY)
L = kiosk("l_wash_s", "KLARBLICK", "Sommer Citrus", (0.55, 0.82, 0.30), WHITE, dark(GREEN, 0.7), "citrus", "sticker", "cond", px=(330, 420), weight="5 L", text=WASHTXT)
var("screenwash_summer_5l", "jerry5l", L, body=(0.55, 0.82, 0.30), cap=GREEN)
L = kiosk("l_noxab", "NOXAB", "Harnstoff 32.5%", (0.90, 0.90, 0.92), (0.10, 0.32, 0.70), WHITE, "drop", "sticker", "impact", px=(360, 430), weight="10 L",
          text="Harnstofflösung für Diesel mit SCR-Kat.|Nur in den blauen Tank füllen!|Solution d'urée pour moteurs diesel.|Vor Frost schützen (-11 °C).")
product("exhaust_fluid_10l", "canister10l", L, "Noxab diesel exhaust fluid, 10 l canister", body=(0.90, 0.90, 0.92), cap=BLUE)
L = wrap("l_deicer", "FROSTFREI", "Scheiben-Enteiser", ICE, BLUE, NAVY, "snow", "diag", "impact", px=(520, 380), weight="400 ml", atlas="Kiosk", smooth=0.75)
product("deicer_spray", "spray_can", L, "Frostfrei windscreen de-icer spray, 400 ml", cap=BLUE)


def _fresh(lid, scent, c1, c2, icon):
    fr = [("grad", dark(c1, 0.75), light(c1, 0.25)), ("rect", -0.02, 0.775, 1.04, 0.25, WHITE), ("text", "DUFTBERG", 0.5, 0.80, 0.045, c2, "black", "c", 0.6),
          ("ellipse", 0.5, 0.38, 0.40, 0.33, c2), ("ellipse", 0.5, 0.38, 0.36, 0.30, light(c1, 0.75)),
          ("icon", icon, 0.5, 0.44, 0.13, c2, c1), ("text", scent, 0.5, 0.24, 0.05, c2, "round", "c", 0.6),
          ("text", "Autoduft", 0.5, 0.165, 0.03, c2, "regular", "c", 0.5)]
    bk = [("fill", light(c1, 0.75)), ("rect", -0.02, 0.775, 1.04, 0.25, WHITE), ("barcode", 0.2, 0.80, 0.6, 0.11),
          ("text", "DUFTBERG", 0.5, 0.56, 0.05, c2, "black", "c", 0.6), ("text", scent, 0.5, 0.46, 0.04, c2, "round", "c", 0.6),
          ("text", "Folie nach und nach", 0.5, 0.33, 0.026, c2, "regular", "c", 0.6), ("text", "abziehen. Hält 6 Wochen.", 0.5, 0.28, 0.026, c2, "regular", "c", 0.6)]
    return art(lid, fr, bk, px=(190, 300), smooth=0.4, side=0.06)


product("air_freshener", "hang_card", _fresh("l_duft", "Alpenwald", GREEN, dark(GREEN, 0.5), "mountain"), "Duftberg hanging car air freshener", side=0.06)
var("air_freshener_vanilla", "hang_card", _fresh("l_duft_v", "Vanille", YELLOW, BROWN, "sun"), side=0.06)
var("air_freshener_ocean", "hang_card", _fresh("l_duft_o", "Seebrise", SKY, NAVY, "drop"), side=0.06)


def _lighter_art(lid, col):
    ink = WHITE if sum(col) < 1.8 else BLACK
    fr = [("fill", col), ("text", "FLÄMMLI", 0.5, 0.42, 0.11, ink, "impact", "c", 0.62, 90), ("icon", "flame", 0.5, 0.80, 0.07, ink, col)]
    bk = [("fill", col), ("rect", 0.12, 0.2, 0.76, 0.5, WHITE), ("barcode", 0.16, 0.5, 0.68, 0.18),
          ("text", "Von Kindern", 0.5, 0.40, 0.035, BLACK, "regular", "c", 0.68), ("text", "fernhalten", 0.5, 0.33, 0.035, BLACK, "regular", "c", 0.68)]
    return art(lid, fr, bk, px=(64, 170), smooth=0.8, side=0.06)


product("lighter", "lighter", _lighter_art("l_lighter", RED), "Flämmli pocket lighter", side=0.06, col=RED)
for _n, _c in (("blue", BLUE), ("green", GREEN), ("yellow", YELLOW), ("black", CHAR)):
    var("lighter_" + _n, "lighter", _lighter_art("l_lighter_" + _n, _c), side=0.06, col=_c)
L = art("l_lighter_tray", [("grad", dark(RED, 0.6), RED), ("text", "FLÄMMLI", 0.5, 0.80, 0.14, YELLOW, "impact", "c", 0.7),
                           ("icon", "flame", 0.12, 0.80, 0.09, YELLOW, RED), ("icon", "flame", 0.88, 0.80, 0.09, YELLOW, RED),
                           ("text", "Feuerzeug  nachfüllbar", 0.5, 0.56, 0.06, WHITE, "bold", "c", 0.8), ("circle", 0.86, 0.42, 0.09, YELLOW),
                           ("text", "2.50", 0.86, 0.42, 0.055, BLACK, "black", "c", 0.14), ("rect", -0.02, -0.02, 1.04, 0.28, dark(RED, 0.45)),
                           ("text", "FLÄMMLI  ·  FLÄMMLI  ·  FLÄMMLI", 0.5, 0.13, 0.08, YELLOW, "impact", "c", 0.92)],
        [("fill", (0.62, 0.55, 0.45)), ("barcode", 0.3, 0.3, 0.4, 0.3)], px=(430, 250), smooth=0.4, side=0.06)
product("lighter_display", "lighter_tray", L, "Counter display tray with 16 Flämmli lighters", side=0.06)

L = art("l_batt", [("grad", (0.05, 0.05, 0.06), (0.16, 0.16, 0.18)), ("poly", [(-0.02, 0.60), (1.02, 0.72), (1.02, 1.02), (-0.02, 1.02)], ORANGE),
                   ("text", "VOLTAN", 0.5, 0.80, 0.09, BLACK, "impact", "c", 0.6), ("text", "AA  LR6  1.5 V", 0.5, 0.09, 0.045, WHITE, "bold", "c", 0.8),
                   ("icon", "bolt", 0.14, 0.09, 0.04, ORANGE), ("circle", 0.86, 0.70, 0.07, WHITE), ("text", "4x", 0.86, 0.70, 0.05, BLACK, "black", "c", 0.12)],
        [("fill", (0.16, 0.16, 0.18)), ("text", "VOLTAN  Alkaline", 0.5, 0.80, 0.04, ORANGE, "bold", "c", 0.8), ("rect", 0.08, 0.34, 0.84, 0.36, CREAM),
         ("text", "Nicht aufladen. Nicht ins Feuer werfen.", 0.5, 0.62, 0.024, BLACK, "regular", "c", 0.78),
         ("text", "Ne pas recharger ni jeter au feu.", 0.5, 0.55, 0.024, BLACK, "regular", "c", 0.78),
         ("text", "Batterien zurück zur Verkaufsstelle.", 0.5, 0.48, 0.024, BLACK, "regular", "c", 0.78),
         ("text", MAKER, 0.5, 0.40, 0.02, BLACK, "regular", "c", 0.78), ("barcode", 0.2, 0.06, 0.6, 0.2)], px=(230, 340), smooth=0.5, side=0.06)
product("batteries_aa", "blister_batt", L, "Voltan AA batteries, blister of four", side=0.06)
L = art("l_cable", [("grad", (0.80, 0.86, 0.90), WHITE), ("rect", -0.02, 0.78, 1.04, 0.24, TEAL), ("text", "STROMLI", 0.5, 0.875, 0.07, WHITE, "round", "c", 0.6),
                    ("text", "USB-C Ladekabel", 0.5, 0.12, 0.04, TEAL, "bold", "c", 0.84), ("text", "1 m  ·  Schnellladen 3 A", 0.5, 0.055, 0.028, CHAR, "regular", "c", 0.84),
                    ("icon", "bolt", 0.88, 0.70, 0.04, TEAL)],
        [("fill", WHITE), ("rect", -0.02, 0.78, 1.04, 0.24, TEAL), ("text", "STROMLI", 0.5, 0.875, 0.05, WHITE, "round", "c", 0.6),
         ("text", "USB-A auf USB-C, 1 m", 0.5, 0.66, 0.03, CHAR, "bold", "c", 0.84), ("text", "Für Smartphones und Tablets.", 0.5, 0.58, 0.024, CHAR, "regular", "c", 0.84),
         ("text", "2 Jahre Garantie.", 0.5, 0.52, 0.024, CHAR, "regular", "c", 0.84), ("barcode", 0.2, 0.08, 0.6, 0.16)], px=(230, 430), smooth=0.5, side=0.06)
product("phone_cable", "blister_cable", L, "Stromli USB-C charging cable, blister card", side=0.06)
L = art("l_plakette", [("fill", (0.93, 0.93, 0.90)), ("rect", -0.02, 0.82, 1.04, 0.20, NAVY), ("text", "PASSMARKE 2027", 0.5, 0.895, 0.05, WHITE, "black", "c", 0.62),
                       ("circle", 0.5, 0.40, 0.235, (0.85, 0.20, 0.45)), ("circle", 0.5, 0.40, 0.19, (0.95, 0.80, 0.86)), ("icon", "mountain", 0.5, 0.45, 0.10, (0.85, 0.20, 0.45), WHITE),
                       ("text", "27", 0.5, 0.29, 0.085, NAVY, "black", "c", 0.3), ("text", "Jahreskleber Alpenstrassen", 0.5, 0.74, 0.03, NAVY, "bold", "c", 0.9),
                       ("text", "CHF 40.–", 0.5, 0.05, 0.04, NAVY, "black", "c", 0.5)],
        [("fill", (0.93, 0.93, 0.90)), ("text", "Innen an die Frontscheibe kleben.", 0.5, 0.80, 0.028, NAVY, "regular", "c", 0.86),
         ("text", "Nicht übertragbar.", 0.5, 0.73, 0.028, NAVY, "regular", "c", 0.86), ("barcode", 0.2, 0.1, 0.6, 0.18)], px=(220, 320), smooth=0.5, side=0.06)
product("toll_sticker", "sticker_pack", L, "Passmarke annual road sticker (invented), in film sleeve", side=0.06)
L = art("l_map", [("fill", (0.16, 0.42, 0.30)), ("rect", -0.02, 0.70, 1.04, 0.32, (0.95, 0.80, 0.16)), ("text", "WEGWEISER", 0.5, 0.90, 0.045, BLACK, "black", "c", 0.84),
                  ("text", "Zentralschweiz", 0.5, 0.80, 0.055, BLACK, "serif", "c", 0.86), ("text", "Strassenkarte 1:100 000", 0.5, 0.735, 0.026, BLACK, "bold", "c", 0.86),
                  ("rect", 0.10, 0.14, 0.80, 0.48, (0.86, 0.90, 0.78)), ("poly", [(0.10, 0.30), (0.34, 0.42), (0.52, 0.36), (0.70, 0.50), (0.90, 0.44), (0.90, 0.14), (0.10, 0.14)], (0.50, 0.72, 0.88)),
                  ("line", 0.12, 0.56, 0.44, 0.44, 0.012, (0.85, 0.25, 0.15)), ("line", 0.44, 0.44, 0.88, 0.58, 0.012, (0.85, 0.25, 0.15)),
                  ("line", 0.30, 0.62, 0.44, 0.44, 0.007, (0.95, 0.75, 0.15)), ("icon", "mountain", 0.70, 0.56, 0.035, (0.45, 0.42, 0.36), WHITE),
                  ("circle", 0.44, 0.44, 0.014, BLACK), ("text", "Luzern · Zug · Schwyz · Rigi · Gotthard", 0.5, 0.07, 0.022, WHITE, "regular", "c", 0.9)],
        [("fill", (0.16, 0.42, 0.30)), ("text", "WEGWEISER Karten", 0.5, 0.88, 0.035, (0.95, 0.80, 0.16), "black", "c", 0.84), ("rect", 0.1, 0.36, 0.8, 0.42, (0.86, 0.90, 0.78)),
         ("text", "Mit Ortsverzeichnis,", 0.5, 0.66, 0.026, BLACK, "regular", "c", 0.74), ("text", "Pässen und Tankstellen.", 0.5, 0.60, 0.026, BLACK, "regular", "c", 0.74),
         ("text", "Ausgabe 2026", 0.5, 0.50, 0.026, BLACK, "bold", "c", 0.74), ("barcode", 0.2, 0.08, 0.6, 0.18)], px=(220, 390), smooth=0.35, side=0.06)
product("road_map", "map_folded", L, "Wegweiser folded road map of central Switzerland", side=0.06)


def _news(lid, title, head, sub, mast=BLACK, font="times", paper=(0.86, 0.85, 0.80), band=None, photo=(0.36, 0.44, 0.50), seed=1):
    G = (0.42, 0.42, 0.41)
    fr = [("fill", paper)]
    if band:
        fr += [("rect", -0.02, 0.83, 1.04, 0.19, band)]
    fr += [("text", title, 0.5, 0.905, 0.10, mast, font, "c", 0.9), ("rect", 0.04, 0.825, 0.92, 0.006, BLACK),
           ("text", "Unabhängige Zeitung für Küssnacht, Merlischachen und die Rigi-Region   ·   Fr. 3.50", 0.5, 0.80, 0.016, G, "regular", "c", 0.9),
           ("rect", 0.04, 0.78, 0.92, 0.003, BLACK), ("text", head, 0.05, 0.705, 0.058, BLACK, "serif", "l", 0.58),
           ("text", sub, 0.05, 0.625, 0.026, G, "regular", "l", 0.58), ("rect", 0.66, 0.50, 0.30, 0.26, photo),
           ("icon", "mountain", 0.81, 0.60, 0.09, dark(photo, 0.55), light(photo, 0.7)), ("rect", 0.66, 0.47, 0.22, 0.008, G)]
    for cl in range(4):
        y = 0.56 if cl < 3 else 0.43
        k = 0
        while y > 0.05:
            wd = 0.205 * (1.0 if (k * 7 + cl * 3 + seed) % 6 else 0.6)
            fr.append(("rect", 0.05 + cl * 0.23, y, wd, 0.007, G))
            y -= 0.024
            k += 1
    bk = [("fill", paper), ("rect", 0.05, 0.52, 0.90, 0.42, (0.90, 0.80, 0.25)), ("text", "RIGIBLICK TANKSTELLE & SHOP", 0.5, 0.82, 0.06, BLACK, "impact", "c", 0.84),
          ("text", "24 Stunden für Sie da  ·  Kaffee, Gipfeli, Znüni", 0.5, 0.70, 0.032, BLACK, "bold", "c", 0.84),
          ("text", "Luzernerstrasse, Merlischachen", 0.5, 0.60, 0.028, BLACK, "regular", "c", 0.84),
          ("text", "Wetter: Hochnebel, oben sonnig", 0.05, 0.42, 0.034, BLACK, "serif", "l", 0.5), ("icon", "sun", 0.86, 0.36, 0.07, G)]
    for k in range(10):
        bk.append(("rect", 0.05, 0.34 - k * 0.028, 0.60 * (1.0 if k % 4 else 0.7), 0.007, G))
    return art(lid, fr, bk, px=(480, 350), smooth=0.08, side=0.06)


product("newspaper_rigibote", "newspaper", _news("l_news", "Rigi-Bote", "Nebel am See: Fähre fällt aus", "Seit drei Nächten kein Kursschiff ab Merlischachen"),
        "Rigi-Bote local newspaper, folded", side=0.06)
var("newspaper_tagespost", "newspaper", _news("l_news_t", "Zentralschweizer Tagespost", "Gotthard: Stau bis Erstfeld", "Geduld gefragt am Wochenende",
                                              font="serif", photo=(0.50, 0.40, 0.34), seed=3), side=0.06)
var("newspaper_blitz", "newspaper", _news("l_news_b", "BLITZ", "Wer klopft nachts ans Fenster?", "Anwohner in Angst – die Polizei schweigt", mast=WHITE,
                                          font="impact", band=RED, paper=(0.90, 0.89, 0.85), photo=(0.20, 0.20, 0.24), seed=5), side=0.06)


def _mag(lid, title, c1, c2, icon, lines, font="impact", price="CHF 6.90"):
    fr = [("grad", dark(c1, 0.55), c1), ("text", title, 0.5, 0.895, 0.085, c2, font, "c", 0.9), ("rect", 0.05, 0.825, 0.90, 0.005, c2),
          ("circle", 0.56, 0.47, 0.20, light(c1, 0.35)), ("icon", icon, 0.56, 0.47, 0.15, c2, c1)]
    for k, ln in enumerate(lines):
        fr.append(("text", ln, 0.06, 0.76 - k * 0.055 if k < 2 else 0.24 - (k - 2) * 0.05, 0.032 if k else 0.04, WHITE if k % 2 == 0 else c2, "bold", "l", 0.6))
    fr += [("barcode", 0.70, 0.03, 0.25, 0.085), ("text", price, 0.06, 0.05, 0.026, WHITE, "bold", "l", 0.4), ("text", "Nr. 12 / 2026", 0.94, 0.80, 0.018, WHITE, "regular", "r", 0.4)]
    bk = [("fill", light(c1, 0.8)), ("rect", 0.08, 0.30, 0.84, 0.56, c1), ("text", "ABO", 0.5, 0.70, 0.10, c2, "impact", "c", 0.7),
          ("text", "12 Ausgaben für CHF 69.–", 0.5, 0.52, 0.035, WHITE, "bold", "c", 0.74), ("text", "Jetzt bestellen!", 0.5, 0.42, 0.035, WHITE, "script", "c", 0.74),
          ("text", MAKER, 0.5, 0.12, 0.016, dark(c1, 0.5), "regular", "c", 0.8)]
    return art(lid, fr, bk, px=(310, 420), smooth=0.85, side=0.06)


product("magazine_auto", "magazine", _mag("l_mag_auto", "AUTO & ALP", RED, YELLOW, "bolt", ["Test: 9 Winterreifen", "Pässe im Schnee", "Occasionen", "ab CHF 5000"]),
        "Auto & Alp car magazine", side=0.06)
var("magazine_landfrau", "magazine", _mag("l_mag_land", "Landfrau", (0.20, 0.50, 0.30), CREAM, "wheat", ["Zopf wie vom Grosi", "Garten im Advent", "Stricken:", "warme Socken"], font="serif",
                                          price="CHF 5.50"), side=0.06)
var("magazine_raetsel", "magazine", _mag("l_mag_raetsel", "RÄTSEL-SPASS", YELLOW, NAVY, "star", ["150 Kreuzworträtsel", "Sudoku extra", "Gewinnen:", "1000 Franken"], font="black",
                                         price="CHF 3.90"), side=0.06)
var("magazine_tv", "magazine", _mag("l_mag_tv", "TV-WOCHE", BLUE, WHITE, "sun", ["Das ganze Programm", "13.–19. Dezember", "Krimi-Tipp:", "Die Nachtschicht"], font="black",
                                    price="CHF 2.80"), side=0.06)

L = art("l_scratch", [("grad", (0.75, 0.10, 0.12), (0.95, 0.60, 0.10)), ("text", "GLÜCKSRAPPEN", 0.5, 0.90, 0.055, YELLOW, "impact", "c", 0.9),
                      ("text", "Rubbeln & gewinnen", 0.5, 0.82, 0.03, WHITE, "script", "c", 0.8), ("rect", 0.10, 0.30, 0.80, 0.44, (0.70, 0.71, 0.73), 0.03),
                      ("icon", "star", 0.27, 0.62, 0.05, (0.55, 0.56, 0.58)), ("icon", "star", 0.50, 0.62, 0.05, (0.55, 0.56, 0.58)), ("icon", "star", 0.73, 0.62, 0.05, (0.55, 0.56, 0.58)),
                      ("icon", "star", 0.27, 0.42, 0.05, (0.55, 0.56, 0.58)), ("icon", "star", 0.50, 0.42, 0.05, (0.55, 0.56, 0.58)), ("icon", "star", 0.73, 0.42, 0.05, (0.55, 0.56, 0.58)),
                      ("text", "3 gleiche Beträge = Gewinn", 0.5, 0.23, 0.026, WHITE, "bold", "c", 0.84), ("text", "bis CHF 50 000.–", 0.5, 0.15, 0.05, YELLOW, "black", "c", 0.84),
                      ("circle", 0.86, 0.065, 0.05, YELLOW), ("text", "5.–", 0.86, 0.065, 0.04, BLACK, "black", "c", 0.12), ("text", "Ab 18 Jahren", 0.30, 0.06, 0.022, WHITE, "regular", "c", 0.4)],
        [("fill", WHITE), ("text", "Spielregeln", 0.5, 0.88, 0.04, BLACK, "bold", "c", 0.8), ("text", "Feld freirubbeln. Gewinne bis CHF 50.–", 0.5, 0.78, 0.022, BLACK, "regular", "c", 0.86),
         ("text", "zahlt die Verkaufsstelle sofort aus.", 0.5, 0.73, 0.022, BLACK, "regular", "c", 0.86), ("barcode", 0.2, 0.1, 0.6, 0.14)], px=(230, 345), smooth=0.75, side=0.06)
product("scratch_cards", "scratch_pad", L, "Glücksrappen scratch cards, counter pad", side=0.06)
L = art("l_mints", [("fill", (0.90, 0.92, 0.94)), ("rect", 0.08, 0.06, 0.84, 0.88, NAVY, 0.08), ("rect", 0.12, 0.085, 0.76, 0.83, (0.90, 0.92, 0.94), 0.065),
                    ("text", "BISE", 0.5, 0.66, 0.13, NAVY, "serif", "c", 0.62), ("icon", "snow", 0.5, 0.44, 0.08, SKY), ("text", "Pfefferminz", 0.5, 0.26, 0.05, NAVY, "script", "c", 0.6),
                    ("text", "extra stark  ·  ohne Zucker", 0.5, 0.15, 0.026, NAVY, "regular", "c", 0.62)],
        [("fill", (0.74, 0.75, 0.76)), ("nutri", 0.12, 0.42, 0.76, 0.44, BLACK, (0.86, 0.87, 0.88)), ("barcode", 0.2, 0.10, 0.6, 0.2)], px=(170, 270), smooth=0.85, side=0.06)
product("mints_tin", "tin_flat", L, "Bise peppermints, pocket tin", side=0.06)
L = art("l_gum_disp", [("grad", dark(TEAL, 0.7), MINT), ("text", "FRISCHLUFT", 0.5, 0.80, 0.13, WHITE, "cond", "c", 0.86), ("icon", "snow", 0.10, 0.80, 0.07, WHITE),
                       ("icon", "snow", 0.90, 0.80, 0.07, WHITE), ("text", "Kaugummi  ·  zuckerfrei", 0.5, 0.60, 0.06, dark(TEAL, 0.45), "bold", "c", 0.8),
                       ("circle", 0.87, 0.42, 0.085, YELLOW), ("text", "1.90", 0.87, 0.42, 0.05, BLACK, "black", "c", 0.14),
                       ("rect", -0.02, -0.02, 1.04, 0.28, dark(TEAL, 0.5)), ("text", "FRISCHLUFT  Minze", 0.5, 0.13, 0.085, WHITE, "cond", "c", 0.9)],
        [("grad", dark(TEAL, 0.8), MINT), ("rect", -0.02, 0.32, 1.04, 0.40, WHITE), ("text", "FRISCHLUFT", 0.5, 0.52, 0.11, TEAL, "cond", "c", 0.2, 90),
         ("icon", "snow", 0.5, 0.86, 0.06, WHITE), ("text", "Minze", 0.5, 0.14, 0.06, WHITE, "bold", "c", 0.8)], px=(330, 250), smooth=0.45, side=0.06)
product("gum_display", "display_box", L, "Counter display box of Frischluft chewing gum", side=0.06)
L = wrap("l_shot", "NACHTFALTER", "Wach-Shot  Guarana", CHAR, NEON, WHITE, "bolt", "dark", "impact", px=(300, 170), weight="60 ml", atlas="Kiosk", smooth=0.8)
product("energy_shot", "shot", L, "Nachtfalter energy shot, 60 ml", cap=CHAR)
L = kiosk("l_tissues", "Nastüechli", "4-lagig  10 Stück", SKY, WHITE, WHITE, "drop", "badge", "round", px=(260, 130), weight="10 Stk", side=0.3, smooth=0.8,
          text="Taschentücher aus Zellstoff.|Mouchoirs en papier, 4 épaisseurs.")
product("tissues_pocket", "tissue_pack", L, "Nastüechli pocket tissues", side=0.3)
L = kiosk("l_tp", "WULCHE", "WC-Papier 3-lagig", (0.60, 0.74, 0.90), WHITE, NAVY, "drop", "window", "round", px=(330, 220), weight="4 Rollen", smooth=0.8,
          text="Toilettenpapier, 3-lagig, 150 Blatt.|Papier hygiénique 3 épaisseurs.|100% Recyclingpapier.")
product("toilet_paper_4", "tp4", L, "Wulche toilet paper, pack of four rolls")
L = kiosk("l_kroll", "WÜSCH & WEG", "Haushaltpapier", (0.95, 0.50, 0.20), YELLOW, WHITE, "sun", "badge", "round", px=(330, 270), weight="2 Rollen", smooth=0.8,
          text="Haushaltpapier, extra saugstark.|Essuie-tout, 2 rouleaux.")
product("kitchen_roll_2", "kroll2", L, "Wüsch & Weg kitchen roll, pack of two")
L = wrap("l_dish", "GLANZLI", "Abwaschmittel Zitrone", YELLOW, GREEN, dark(GREEN, 0.6), "citrus", "badge", "round", px=(380, 280), weight="500 ml", atlas="Kiosk", smooth=0.7)
product("dish_soap", "squeeze_dish", L, "Glanzli washing-up liquid, 500 ml", liquid=(0.62, 0.84, 0.16), cap=(0.93, 0.93, 0.92))
L = kiosk("l_miauz", "MIAUZ", "Rind in Sauce", PURPLE, PINK, WHITE, "heart", "badge", "round", px=(230, 340), weight="85 g", smooth=0.8,
          text="Alleinfuttermittel für ausgewachsene Katzen.|Aliment complet pour chats adultes.")
product("cat_food_pouch", "pouch", L, "Miauz cat food pouch, 85 g")
L = kiosk("l_waudi", "WAUDI", "Kaustängeli Poulet", (0.75, 0.16, 0.12), YELLOW, WHITE, "heart", "diag", "black", px=(270, 400), weight="200 g", smooth=0.75,
          text="Ergänzungsfuttermittel für Hunde.|Bâtonnets à mâcher pour chiens.|Wiederverschliessbar.")
product("dog_treats", "pouch_big", L, "Waudi dog chew sticks, 200 g zip pouch")

# ---------------------------------------------------------------------------------------------- fresh, frozen, pantry
L = wrap("l_glace", "Schlecki", "Vanille Rahmglace", (0.98, 0.92, 0.70), BLUE, NAVY, "snow", "window", "script", px=(520, 150), weight="500 ml", atlas="Food", smooth=0.6)
product("icecream_tub", "tub500", L, "Schlecki vanilla ice cream, 500 ml tub", lidc=(0.20, 0.36, 0.70))
L = wrap("l_glace_s", "Schlecki", "Schoggi Rahmglace", (0.42, 0.25, 0.14), GOLD, CREAM, "snow", "badge", "script", px=(520, 150), weight="500 ml", atlas="Food", smooth=0.6)
var("icecream_tub_choco", "tub500", L, lidc=(0.30, 0.17, 0.09))
L = wrap("l_glace_e", "Schlecki", "Erdbeer Rahmglace", PINK, WHITE, WHITE, "cherry", "badge", "script", px=(520, 150), weight="500 ml", atlas="Food", smooth=0.6)
var("icecream_tub_strawberry", "tub500", L, lidc=(0.80, 0.20, 0.36))
L = wrap("l_cornet", "Schlecki", "Cornet Vanille-Schoggi", BLUE, YELLOW, WHITE, "star", "diag", "script", px=(420, 300), weight="120 ml", atlas="Food", smooth=0.5)
product("icecream_cone", "cone_wrap", L, "Schlecki Cornet ice-cream cone in wrapper", lidc=(0.96, 0.82, 0.20))
L = pack("l_lolly", "RAKETE", "Wasserglace Orange", ORANGE, BLUE, WHITE, "bolt", "diag", "impact", px=(340, 112), weight="70 ml", smooth=0.75, side=0.3)
product("ice_lolly", "lolly", L, "Rakete orange ice lolly in flow wrap", side=0.3)
L = pack("l_frites", "OFEFRISCH", "Pommes Frites", YELLOW, RED, dark(RED, 0.75), "snow", "band", "black", px=(300, 410), weight="750 g", smooth=0.7,
         text="Tiefgekühlt. Bei -18 °C lagern. Im Ofen 20 Min. bei 220 °C.")
product("frozen_fries", "bag_frozen", L, "Ofefrisch frozen oven fries, 750 g bag")
KRAFT = (0.72, 0.56, 0.38)
L = pack("l_brot", "Rigi-Beck", "Ruchbrot  500 g", KRAFT, dark(BROWN, 0.9), dark(BROWN, 0.6), "wheat", "kraft", "serif", px=(410, 260), weight="500 g", smooth=0.12,
         text="Täglich frisch aus Küssnacht. Weizenmehl, Wasser, Hefe, Salz.")
product("bread_loaf", "bread_bag", L, "Rigi-Beck loaf of bread in a paper bag")
LP.label("l_gipfeli", 96, 48, [("fill", (0.84, 0.58, 0.24)), ("stripes", -0.05, 0, 1.1, 1, 11, (0.66, 0.38, 0.12), 0.03),
                               ("rect", 0, 0, 1, 0.22, (0.90, 0.70, 0.36)), ("rect", 0, 0.82, 1, 0.18, (0.90, 0.70, 0.36))], 0.45, "Food")
product("gipfeli", "croissant", "l_gipfeli", "Gipfeli (butter croissant), unwrapped")
LP.label("l_buerli", 64, 64, [("fill", (0.50, 0.29, 0.12)), ("ellipse", 0.30, 0.55, 0.20, 0.30, (0.74, 0.62, 0.46)), ("ellipse", 0.70, 0.45, 0.20, 0.30, (0.74, 0.62, 0.46)),
                              ("ellipse", 0.30, 0.55, 0.12, 0.20, (0.88, 0.82, 0.70)), ("ellipse", 0.70, 0.45, 0.12, 0.20, (0.88, 0.82, 0.70)),
                              ("ellipse", 0.5, 0.5, 0.05, 0.42, (0.36, 0.19, 0.07))], 0.15, "Food")
product("buerli", "bread_roll", "l_buerli", "Bürli (rustic bread roll), unwrapped")
product("pretzel", "pretzel", "l_buerli", "Laugenbrezel (lye pretzel) with coarse salt, unwrapped")
LP.label("l_apple", 128, 64, [("grad", (0.80, 0.62, 0.20), (0.66, 0.07, 0.08)), ("rect", -0.02, 0.45, 1.04, 0.6, (0.70, 0.08, 0.08)), ("ellipse", 0.42, 0.40, 0.10, 0.22, (0.84, 0.50, 0.18))], 0.75, "Food")
product("apple", "apple", "l_apple", "Apple (single fruit)")
LP.label("l_apple_g", 128, 64, [("grad", (0.70, 0.82, 0.30), (0.46, 0.68, 0.16)), ("ellipse", 0.5, 0.5, 0.14, 0.3, (0.80, 0.84, 0.36))], 0.75, "Food")
var("apple_green", "apple", "l_apple_g")
LP.label("l_banana", 48, 48, [("fill", BLUE), ("ellipse", 0.5, 0.5, 0.42, 0.30, YELLOW), ("text", "RIGI", 0.5, 0.5, 0.26, BLUE, "black", "c", 0.7)], 0.7, "Food")
product("banana", "banana", "l_banana", "Banana (single fruit) with a sticker")
L = pack("l_eier", "Hofglück", "6 Freilandeier", (0.96, 0.88, 0.60), GREEN, dark(GREEN, 0.6), "sun", "window", "serif", px=(200, 270), weight="6 Stk", smooth=0.2,
         text="Schweizer Eier aus Freilandhaltung. Kühl lagern.")
product("eggs_6", "eggbox", L, "Hofglück free-range eggs, carton of six")
L = pack("l_kaese", "Rigi Bergkäse", "rezent  45% F.i.T.", (0.96, 0.84, 0.40), RED, dark(RED, 0.7), "mountain", "window", "serif", px=(240, 140), weight="200 g", smooth=0.8,
         text="Schweizer Halbhartkäse aus Rohmilch.")
product("cheese_wedge", "cheese_wedge", L, "Rigi Bergkäse cheese wedge, 200 g")
L = pack("l_salami", "Bergmetzg", "Salami geschnitten", (0.70, 0.10, 0.10), GOLD, CREAM, "mountain", "dark", "serif", px=(240, 340), weight="100 g", smooth=0.6, side=0.06,
         text="Rohwurst aus Schweine- und Rindfleisch. Bei max. 5 °C lagern.")
product("salami_sliced", "sliced_pack", L, "Bergmetzg sliced salami, 100 g pack", side=0.06, meat="salami")
L = pack("l_schinken", "Bergmetzg", "Hinterschinken", (0.86, 0.50, 0.52), WHITE, WHITE, "mountain", "band", "serif", px=(240, 340), weight="120 g", smooth=0.6, side=0.06,
         text="Gekochter Schinken. Bei max. 5 °C lagern.")
var("ham_sliced", "sliced_pack", L, side=0.06, meat="ham")
L = pack("l_butter", "Alpgold", "Butter", (0.96, 0.86, 0.46), BLUE, NAVY, "cow", "window", "serif", px=(270, 200), weight="250 g", smooth=0.8, text="Schweizer Butter aus pasteurisiertem Rahm.")
product("butter_block", "butter", L, "Alpgold butter, 250 g block")
for _pid, _b, _s, _c, _a, _i, _nm, _v in (
        ("sugar_bag", "Chrischtall", "Feinzucker", (0.95, 0.95, 0.93), BLUE, "snow", "Chrischtall sugar, 1 kg paper bag", False),
        ("flour_bag", "Müllerli", "Weissmehl", (0.94, 0.90, 0.80), RED, "wheat", "Müllerli white flour, 1 kg paper bag", True),
        ("rice_bag", "Körnli", "Langkornreis", (0.90, 0.92, 0.80), GREEN, "leaf", "Körnli long-grain rice, 1 kg paper bag", True)):
    L = pack("l_" + _pid, _b, _s, _c, _a, dark(_a, 0.6), _i, "kraft", "serif", px=(230, 400), weight="1 kg", smooth=0.12, side=0.6)
    (var if _v else product)(_pid, "paper_bag1kg", L, _nm, side=0.6, body=_c)
L = pack("l_spaghetti", "Hörnli", "Spaghetti", BLUE, YELLOW, WHITE, "wheat", "band", "round", px=(110, 430), weight="500 g", smooth=0.7)
product("spaghetti", "bag_spaghetti", L, "Hörnli spaghetti, 500 g")
L = wrap("l_ketchup", "TOMATLI", "Tomaten Ketchup", (0.80, 0.10, 0.08), GREEN, WHITE, "sun", "badge", "round", px=(420, 220), weight="500 ml", atlas="Food", smooth=0.6)
product("ketchup", "squeeze", L, "Tomatli ketchup, squeeze bottle", liquid=(0.70, 0.07, 0.05), cap=(0.93, 0.93, 0.92))
L = pack("l_senf", "SENFLI", "mild", YELLOW, BLUE, NAVY, "sun", "band", "black", px=(150, 380), weight="200 g", smooth=0.8)
product("mustard_tube", "tube", L, "Senfli mild mustard, 200 g tube", cap=BLUE)
L = pack("l_mayo", "MAYOLI", "Mayonnaise", (0.96, 0.94, 0.80), RED, dark(RED, 0.7), "sun", "band", "black", px=(150, 380), weight="265 g", smooth=0.8)
var("mayonnaise_tube", "tube", L, cap=RED)
L = pack("l_suppe_beutel", "SUPPEHANS", "Buchstabensuppe", (0.95, 0.60, 0.15), RED, WHITE, "noodle", "badge", "round", px=(250, 320), weight="4 Teller", smooth=0.7)
product("soup_sachet", "sachet", L, "Suppehans alphabet soup, instant sachet")
L = pack("l_husten", "Alpkraft", "Kräuterbonbons", (0.20, 0.46, 0.28), YELLOW, CREAM, "leaf", "badge", "serif", px=(240, 380), weight="125 g", smooth=0.7)
product("cough_drops", "bag_sweets", L, "Alpkraft herbal cough drops, 125 g bag")
L = pack("l_protein", "KRAFTWERK", "Protein Schoko", CHAR, NEON, WHITE, "bolt", "diag", "impact", px=(330, 100), weight="55 g", smooth=0.75, side=0.3)
product("protein_bar", "flowwrap", L, "Kraftwerk chocolate protein bar, 55 g", side=0.3)
# drinks that are more than a bottle
L = wrap("l_kafi_becher", "Kafi Chalt", "Cappuccino", (0.90, 0.82, 0.70), BROWN, BROWN, "bean", "window", "serif", px=(420, 220), weight="230 ml", smooth=0.5)
product("icecoffee_cup", "cup_straw", L, "Kafi Chalt cappuccino, chilled cup with dome lid and straw")
L = wrap("l_iso", "ISOFIT", "Sport  Blue Ice", (0.10, 0.34, 0.78), WHITE, WHITE, "bolt", "diag", "impact", px=(420, 110), weight="50 cl")
product("sports_drink", "pet_sport", L, "Isofit sports drink, 50 cl sport-cap bottle", liquid=(0.20, 0.62, 0.92), cap=CHAR)
L = wrap("l_iso_o", "ISOFIT", "Sport  Orange", ORANGE, WHITE, WHITE, "bolt", "diag", "impact", px=(420, 110), weight="50 cl")
var("sports_drink_orange", "pet_sport", L, liquid=(0.96, 0.56, 0.10), cap=CHAR)
L = pack("l_sixpack", "KOLA NOX", "6 x 33 cl", RED, dark(RED, 0.45), WHITE, "star", "band", "impact", px=(360, 170), weight="6 x 33 cl", atlas="Drinks", smooth=0.85, side=0.67)
product("cola_sixpack", "sixpack", L, "Kola Nox cola, six-pack of cans in shrink film", side=0.67)
L = pack("l_sixpack_b", "HOPFENHANS", "Lager hell  6 x 33 cl", (0.90, 0.84, 0.66), GREEN, dark(GREEN, 0.6), "wheat", "badge", "serif", px=(360, 170), weight="6 x 33 cl", atlas="Drinks",
         smooth=0.85, side=0.67)
var("beer_sixpack", "sixpack", L, side=0.67)
CRATE = (0.86, 0.66, 0.08)
L = pack("l_crate", "HOPFENHANS", "Lager hell", CRATE, dark(GREEN, 0.8), dark(GREEN, 0.6), "wheat", "plain", "serif", px=(480, 150), weight="20 x 33 cl", atlas="Drinks", smooth=0.5,
         side=0.75, food=False, text="Mehrwegflaschen. Harass Depot CHF 10.–|Bitte leer zurückbringen.")
product("beer_crate", "crate20", L, "Hopfenhans crate (Harass) with 20 bottles", side=0.75, col=CRATE, glass=(0.20, 0.09, 0.02), cap=GOLD)
L = pack("l_bagbox", "Rebhang", "Dôle  3 Liter", (0.38, 0.06, 0.13), GOLD, CREAM, "leaf", "dark", "times", px=(300, 355), weight="3 L", atlas="Drinks", smooth=0.35, side=0.55,
         text="Schweizer Rotwein. Nach Anbruch 6 Wochen haltbar.")
product("wine_bagbox", "bagbox3l", L, "Rebhang Dôle red wine, 3 l bag-in-box", side=0.55)
L = wrap("l_miauz_tin", "MIAUZ", "Pastete Lachs", PURPLE, PINK, WHITE, "heart", "badge", "round", px=(520, 150), weight="200 g", atlas="Kiosk", smooth=0.4)
product("cat_food_tin", "tin_pet", L, "Miauz cat food pâté, 200 g ring-pull tin", ringpull=True)

# ids the Unity shelf code asks for: same model as an existing product (kept as separate assets, not counted as distinct)
from products_lib import alias
for _new, _old in (("wine_box", "wine_bagbox"), ("salami_pack", "salami_sliced"), ("instant_soup_sachet", "soup_sachet"),
                   ("cough_drops_bag", "cough_drops"), ("screenwash_can", "screenwash_5l"), ("adblue_can", "exhaust_fluid_10l"),
                   ("batteries_blister", "batteries_aa"), ("phone_cable_blister", "phone_cable"), ("toilet_paper_pack", "toilet_paper_4"),
                   ("kitchen_roll", "kitchen_roll_2"), ("tissues_pack", "tissues_pocket"), ("ketchup_bottle", "ketchup")):
    alias(_new, _old)
