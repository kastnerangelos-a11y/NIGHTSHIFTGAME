"""
Back of house, part 1: the employee office of the Rigiblick (desk, chairs, CCTV, lockers, safe, time clock,
wall furniture, staff break corner). Atlas "Office". Helpers of this module are reused by assets_storage / assets_wc.
"""
import math
import numpy as np
from mathutils import Vector
from asset_pipeline import asset
from material_library import M
import mesh_tools as T
import label_painter as LP
from label_painter import WHITE, BLACK
import assets_benchmark as B
from assets_benchmark import offset

A = "Office"
G = (0.07, 0.30, 0.19)
INK = (0.08, 0.09, 0.16)
PAPER = (0.95, 0.95, 0.92)
RED = (0.72, 0.08, 0.07)
YEL = (0.93, 0.86, 0.42)


def L(lid, w, h, el, smooth=0.2):
    return LP.label(lid, w, h, el, smooth, A)


# ================================================================================================ artwork

def _lines(x, y, w, n, dy, c=(0.35, 0.35, 0.4), h=0.006, seed=1):
    rng = np.random.default_rng(seed)
    return [("rect", x, y - i * dy, w * float(rng.uniform(0.55, 1.0)), h, c) for i in range(n)]


_rota = [("fill", PAPER), ("rect", 0, 0.9, 1, 0.1, G), ("text", "DIENSTPLAN  DEZEMBER", 0.5, 0.95, 0.042, WHITE, "bold", "c", 0.9),
         ("text", "Rigiblick Tankstelle & Shop", 0.05, 0.87, 0.02, INK, "regular", "l", 0.6),
         ("text", "Tag", 0.05, 0.83, 0.02, INK, "bold", "l", 0.2), ("text", "Früh", 0.36, 0.83, 0.02, INK, "bold", "c", 0.2),
         ("text", "Spät", 0.58, 0.83, 0.02, INK, "bold", "c", 0.2), ("text", "Nacht", 0.82, 0.83, 0.02, INK, "bold", "c", 0.2),
         ("rect", 0.03, 0.805, 0.94, 0.004, INK)]
for _i, (_d, _a, _b, _c) in enumerate((("Mo 07.12.", "S.B.", "M.R.", "R.G."), ("Di 08.12.", "S.B.", "S.B.", "R.G."), ("Mi 09.12.", "S.B.", "M.R.", "R.G."),
                                       ("Do 10.12.", "M.R.", "S.B.", "R.G."), ("Fr 11.12.", "S.B.", "M.R.", "R.G."), ("Sa 12.12.", "S.B.", "M.R.", "frei"),
                                       ("So 13.12.", "zu", "M.R.", "R.G."), ("Mo 14.12.", "S.B.", "M.R.", "R.G."), ("Di 15.12.", "S.B.", "S.B.", "R.G."),
                                       ("Mi 16.12.", "S.B.", "M.R.", "R.G."), ("Do 17.12.", "M.R.", "S.B.", "R.G."), ("Fr 18.12.", "S.B.", "M.R.", "R.G."))):
    _y = 0.775 - _i * 0.052
    if _i % 2 == 0:
        _rota.append(("rect", 0.03, _y - 0.024, 0.94, 0.05, (0.88, 0.90, 0.86)))
    _rota += [("text", _d, 0.05, _y, 0.021, INK, "regular", "l", 0.25), ("text", _a, 0.36, _y, 0.021, INK, "regular", "c", 0.2),
              ("text", _b, 0.58, _y, 0.021, INK, "regular", "c", 0.2), ("text", _c, 0.82, _y, 0.021, RED if _c == "R.G." else INK, "bold", "c", 0.2)]
_rota += [("line", 0.27, 0.13, 0.27, 0.85, 0.003, INK), ("line", 0.47, 0.13, 0.47, 0.85, 0.003, INK), ("line", 0.69, 0.13, 0.69, 0.85, 0.003, INK),
          ("text", "Schichttausch NUR über Marco!", 0.5, 0.085, 0.024, RED, "hand", "c", 0.9),
          ("text", "Krank melden: Tel. vor 12:00  - M.R.", 0.5, 0.04, 0.02, INK, "hand", "c", 0.9)]
L("off_rota", 420, 594, _rota)
L("off_notice_alk", 300, 424, [("fill", YEL), ("rect", 0.04, 0.82, 0.92, 0.14, RED), ("text", "ALKOHOL & TABAK", 0.5, 0.89, 0.06, WHITE, "black", "c", 0.86),
                               ("text", "AUSWEIS", 0.5, 0.70, 0.11, BLACK, "impact", "c", 0.86), ("text", "VERLANGEN!", 0.5, 0.56, 0.09, BLACK, "impact", "c", 0.86),
                               ("text", "Bier / Wein   16+", 0.5, 0.43, 0.045, BLACK, "bold", "c", 0.8), ("text", "Spirituosen   18+", 0.5, 0.36, 0.045, BLACK, "bold", "c", 0.8),
                               ("text", "Tabak   18+", 0.5, 0.29, 0.045, BLACK, "bold", "c", 0.8),
                               ("text", "Busse bis CHF 1'000.-", 0.5, 0.17, 0.04, RED, "bold", "c", 0.86),
                               ("text", "für DICH, nicht für mich. - M.", 0.5, 0.08, 0.04, INK, "hand", "c", 0.86)])
L("off_note_hand", 300, 212, [("fill", (0.97, 0.96, 0.90)), ("text", "Eigene Tassen", 0.5, 0.78, 0.13, (0.1, 0.15, 0.5), "hand", "c", 0.9),
                              ("text", "SELBER abwaschen!!", 0.5, 0.55, 0.13, (0.1, 0.15, 0.5), "hand", "c", 0.9),
                              ("text", "Ich bin nicht eure Mutter.", 0.5, 0.32, 0.10, (0.1, 0.15, 0.5), "hand", "c", 0.9),
                              ("text", "- S.", 0.8, 0.12, 0.11, (0.1, 0.15, 0.5), "hand", "c", 0.3)])
L("off_notfall", 300, 424, [("fill", PAPER), ("rect", 0, 0.86, 1, 0.14, RED), ("text", "NOTFALL", 0.5, 0.93, 0.08, WHITE, "black", "c", 0.8),
                            ("text", "Polizei", 0.08, 0.76, 0.05, INK, "bold", "l", 0.5), ("text", "117", 0.92, 0.76, 0.07, RED, "black", "r", 0.3),
                            ("text", "Feuerwehr", 0.08, 0.63, 0.05, INK, "bold", "l", 0.5), ("text", "118", 0.92, 0.63, 0.07, RED, "black", "r", 0.3),
                            ("text", "Sanität", 0.08, 0.50, 0.05, INK, "bold", "l", 0.5), ("text", "144", 0.92, 0.50, 0.07, RED, "black", "r", 0.3),
                            ("text", "Tox-Info", 0.08, 0.37, 0.05, INK, "bold", "l", 0.5), ("text", "145", 0.92, 0.37, 0.07, RED, "black", "r", 0.3),
                            ("rect", 0.06, 0.28, 0.88, 0.004, INK), ("text", "Marco (Chef)  079 555 01 47", 0.5, 0.21, 0.04, INK, "hand", "c", 0.88),
                            ("text", "Störung Zapfsäulen  041 555 01 90", 0.5, 0.13, 0.035, INK, "regular", "c", 0.88),
                            ("text", "Hinterausgang BLEIBT ZU.", 0.5, 0.05, 0.04, RED, "hand", "c", 0.88)])
L("off_memo", 300, 424, [("fill", PAPER), ("text", "Lieferzeiten", 0.5, 0.92, 0.05, INK, "bold", "c", 0.8), ("rect", 0.08, 0.87, 0.84, 0.004, INK)]
  + _lines(0.08, 0.80, 0.84, 13, 0.055, seed=3) + [("text", "Di + Fr  04:30 - 05:30", 0.5, 0.06, 0.045, RED, "hand", "c", 0.86)])
_cal = [("fill", (0.96, 0.96, 0.94)), ("grad", (0.55, 0.72, 0.88), (0.20, 0.38, 0.62)), ("view", 0, 0.52, 1, 1),
        ("grad", (0.72, 0.82, 0.92), (0.22, 0.42, 0.68)), ("icon", "mountain", 0.42, 0.42, 0.62, (0.25, 0.32, 0.40), (0.95, 0.97, 1.0)),
        ("icon", "mountain", 0.78, 0.30, 0.40, (0.18, 0.25, 0.32), (0.92, 0.95, 1.0)), ("rect", 0, 0, 1, 0.14, (0.93, 0.95, 0.96)),
        ("view", 0, 0, 1, 0.52), ("fill", (0.96, 0.96, 0.94)), ("rect", 0, 0.84, 1, 0.16, RED), ("text", "DEZEMBER", 0.06, 0.92, 0.09, WHITE, "black", "l", 0.6),
        ("text", "Garage Imfeld  ·  Küssnacht", 0.94, 0.92, 0.05, WHITE, "regular", "r", 0.4)]
for _k, _n in enumerate("Mo Di Mi Do Fr Sa So".split()):
    _cal.append(("text", _n, 0.10 + _k * 0.133, 0.76, 0.055, RED if _k == 6 else INK, "bold", "c", 0.1))
for _d in range(1, 32):
    _k = _d            # 1 December is a Tuesday
    _cal.append(("text", str(_d), 0.10 + (_k % 7) * 0.133, 0.63 - (_k // 7) * 0.125, 0.06, RED if _k % 7 == 6 else INK, "regular", "c", 0.1))
_cal += [("ellipse", 0.10 + 0.133, 0.63 - 0.125, 0.055, 0.058, RED), ("ellipse", 0.10 + 0.133, 0.63 - 0.125, 0.045, 0.047, (0.96, 0.96, 0.94)),
         ("text", "8", 0.10 + 0.133, 0.63 - 0.125, 0.06, INK, "regular", "c", 0.1)]
L("off_calendar", 400, 600, _cal)
L("off_whiteboard", 800, 560, [("fill", (0.95, 0.96, 0.96)), ("text", "DIESE WOCHE", 0.05, 0.90, 0.07, (0.1, 0.2, 0.6), "hand", "l", 0.5),
                               ("line", 0.05, 0.84, 0.50, 0.84, 0.006, (0.1, 0.2, 0.6)),
                               ("text", "- Lieferung Di 04:30  (Hintertür!)", 0.06, 0.74, 0.05, (0.05, 0.05, 0.05), "hand", "l", 0.62),
                               ("text", "- Kasse zählen 03:00 -> Protokoll", 0.06, 0.63, 0.05, (0.05, 0.05, 0.05), "hand", "l", 0.62),
                               ("text", "- Säule 2: Display spinnt, Techniker Do", 0.06, 0.52, 0.05, (0.05, 0.05, 0.05), "hand", "l", 0.62),
                               ("text", "- Kaffeebohnen nachbestellen", 0.06, 0.41, 0.05, (0.05, 0.05, 0.05), "hand", "l", 0.62),
                               ("text", "- Inventur 21.12.", 0.06, 0.30, 0.05, (0.7, 0.1, 0.1), "hand", "l", 0.62),
                               ("rect", 0.70, 0.52, 0.26, 0.40, (0.90, 0.93, 0.93)), ("text", "Umsatz", 0.83, 0.87, 0.04, (0.1, 0.4, 0.2), "hand", "c", 0.2),
                               ("line", 0.72, 0.56, 0.78, 0.66, 0.006, (0.1, 0.4, 0.2)), ("line", 0.78, 0.66, 0.84, 0.62, 0.006, (0.1, 0.4, 0.2)),
                               ("line", 0.84, 0.62, 0.90, 0.74, 0.006, (0.1, 0.4, 0.2)), ("line", 0.90, 0.74, 0.95, 0.70, 0.006, (0.1, 0.4, 0.2)),
                               ("text", "Wer hat die Nachtschicht am 9.?", 0.06, 0.12, 0.045, (0.35, 0.35, 0.38), "hand", "l", 0.7),
                               ("ellipse", 0.87, 0.2, 0.08, 0.1, (0.86, 0.88, 0.88))], 0.6)
SPINES = (("Kasse 2026", (0.12, 0.22, 0.50)), ("Kasse 2025", (0.12, 0.22, 0.50)), ("Lieferscheine", (0.55, 0.10, 0.10)), ("Personal", (0.10, 0.10, 0.11)),
          ("MWST", (0.10, 0.10, 0.11)), ("Tankbuch", (0.12, 0.36, 0.20)), ("Inventur", (0.12, 0.36, 0.20)), ("HACCP Hygiene", (0.80, 0.62, 0.10)),
          ("Verträge", (0.55, 0.10, 0.10)), ("Diverses", (0.12, 0.22, 0.50)))
for _i, (_t, _c) in enumerate(SPINES):
    L("off_spine%d" % _i, 70, 220, [("fill", (0.96, 0.96, 0.93)), ("rect", 0, 0.86, 1, 0.14, _c), ("rect", 0, 0, 1, 0.05, _c),
                                    ("text", _t, 0.5, 0.45, 0.085, INK, "hand" if _i in (3, 7, 9) else "bold", "c", 0.72, 90)])
CARDS = ("S. BRUNNER", "M. RÜEGG", "R. GISLER", "AUSHILFE", "P. ZGRAGGEN", "RESERVE")
for _i, _t in enumerate(CARDS):
    L("off_card%d" % _i, 90, 200, [("fill", (0.93, 0.89, 0.74)), ("rect", 0, 0.86, 1, 0.14, ((0.2, 0.4, 0.8), (0.8, 0.2, 0.2), (0.2, 0.6, 0.3))[_i % 3]),
                                   ("text", _t, 0.5, 0.93, 0.045, WHITE, "bold", "c", 0.9), ("text", "DEZ", 0.5, 0.80, 0.04, INK, "bold", "c", 0.5)]
      + [("line", 0.08, 0.74 - k * 0.045, 0.92, 0.74 - k * 0.045, 0.004, (0.5, 0.45, 0.35)) for k in range(16)]
      + [("line", 0.5, 0.03, 0.5, 0.76, 0.004, (0.5, 0.45, 0.35))]
      + [("text", ("21:58", "22:01", "21:55", "22:03")[k % 4], 0.28, 0.74 - k * 0.045 + 0.022, 0.022, (0.3, 0.1, 0.4), "mono", "c", 0.36) for k in range(0 if _i > 2 else 5 + _i)])
for _i in range(3):
    L("off_locker%d" % (_i + 1), 80, 44, [("fill", (0.90, 0.90, 0.88)), ("text", str(_i + 1), 0.5, 0.5, 0.6, BLACK, "bold", "c", 0.6)], 0.5)
L("off_lcd", 200, 80, [("fill", (0.42, 0.50, 0.36)), ("text", "88:88", 0.5, 0.5, 0.55, (0.37, 0.45, 0.32), "mono", "c", 0.85)], 0.7)
L("off_tc_badge", 200, 40, [("fill", (0.10, 0.10, 0.11)), ("text", "TEMPORA  ZE-200", 0.5, 0.5, 0.42, (0.85, 0.85, 0.85), "cond", "c", 0.9)], 0.5)
L("off_tc_sign", 360, 80, [("fill", G), ("text", "STEMPELN  EIN / AUS", 0.5, 0.5, 0.36, WHITE, "bold", "c", 0.9)], 0.4)
L("off_firstaid", 240, 240, [("fill", (0.05, 0.50, 0.26)), ("rect", 0.40, 0.18, 0.20, 0.64, WHITE), ("rect", 0.18, 0.40, 0.64, 0.20, WHITE)], 0.5)
L("off_firstaid_txt", 240, 50, [("fill", (0.92, 0.92, 0.90)), ("text", "ERSTE HILFE", 0.5, 0.5, 0.5, (0.05, 0.45, 0.24), "black", "c", 0.9)], 0.5)
L("off_fuse_list", 300, 110, [("fill", PAPER), ("text", "UV-1  RIGIBLICK", 0.04, 0.86, 0.14, INK, "bold", "l", 0.6)]
  + [("text", t, 0.04 + (k % 2) * 0.5, 0.66 - (k // 2) * 0.15, 0.085, INK, "hand", "l", 0.44) for k, t in enumerate(
      ("F1 Licht Shop", "F2 Kühlung", "F3 Kasse / EDV", "F4 Kaffee", "F5 Büro / WC", "F6 Lager", "F7 Zapfsäulen", "F8 Reklame"))])
L("off_fuse_warn", 120, 120, [("fill", (0.95, 0.80, 0.08)), ("poly", [(0.5, 0.92), (0.95, 0.10), (0.05, 0.10)], BLACK),
                              ("poly", [(0.5, 0.80), (0.84, 0.16), (0.16, 0.16)], (0.95, 0.80, 0.08)), ("icon", "bolt", 0.5, 0.40, 0.42, BLACK)], 0.5)
L("off_badge_dvr", 200, 40, [("fill", (0.02, 0.02, 0.025)), ("text", "VIGILA  NVR-8", 0.5, 0.5, 0.45, (0.75, 0.75, 0.78), "cond", "c", 0.9)], 0.6)
L("off_badge_printer", 200, 40, [("fill", (0.80, 0.80, 0.78)), ("text", "LASERA 2400", 0.5, 0.5, 0.45, (0.2, 0.2, 0.22), "cond", "c", 0.9)], 0.6)
L("off_badge_safe", 200, 60, [("fill", (0.70, 0.56, 0.24)), ("rect", 0.03, 0.08, 0.94, 0.84, (0.08, 0.08, 0.09)),
                              ("text", "TRESORA", 0.5, 0.60, 0.36, (0.80, 0.64, 0.28), "serif", "c", 0.86),
                              ("text", "LUZERN  ·  KLASSE II", 0.5, 0.22, 0.16, (0.80, 0.64, 0.28), "bold", "c", 0.86)], 0.6)
L("off_badge_net", 160, 40, [("fill", (0.92, 0.92, 0.90)), ("text", "NETZA", 0.5, 0.5, 0.5, (0.1, 0.3, 0.6), "black", "c", 0.8)], 0.6)
L("off_badge_fridge", 160, 40, [("fill", (0.86, 0.86, 0.84)), ("text", "FRIGOLA", 0.5, 0.5, 0.5, (0.3, 0.3, 0.33), "cond", "c", 0.8)], 0.6)
L("off_keypad", 150, 200, [("fill", (0.16, 0.16, 0.17))]
  + [("text", t, 0.1667 + (k % 3) * 0.3333, 0.875 - (k // 3) * 0.25, 0.13, WHITE, "bold", "c", 0.2) for k, t in enumerate("1 2 3 4 5 6 7 8 9 * 0 #".split())], 0.5)
L("off_keys_label", 240, 60, [("fill", (0.92, 0.92, 0.90)), ("text", "SCHLÜSSEL", 0.5, 0.5, 0.5, INK, "bold", "c", 0.9)], 0.5)
L("off_phone_lcd", 160, 60, [("fill", (0.45, 0.52, 0.38)), ("text", "07.12.  23:47", 0.5, 0.68, 0.26, (0.1, 0.13, 0.08), "mono", "c", 0.9),
                             ("text", "1 Anruf verpasst", 0.5, 0.28, 0.22, (0.1, 0.13, 0.08), "mono", "c", 0.9)], 0.7)
_hand = (0.10, 0.14, 0.45)
L("off_handover", 300, 424, [("fill", (0.96, 0.95, 0.90))] + [("line", 0.06, 0.86 - k * 0.058, 0.94, 0.86 - k * 0.058, 0.002, (0.70, 0.78, 0.88)) for k in range(15)]
  + [("line", 0.13, 0.02, 0.13, 0.98, 0.002, (0.9, 0.5, 0.5)), ("text", "Übergabe Tag -> Nacht", 0.16, 0.93, 0.04, _hand, "hand", "l", 0.8)]
  + [("text", t, 0.16, 0.875 - k * 0.058, 0.03, _hand, "hand", "l", 0.8) for k, t in enumerate((
      "Hoi!", "- Chips, Schoggi, Nudeln + Motorenöl leer.", "  4 Kartons im Lager (links).", "- Kaffeemaschine: Bohnen fast leer!",
      "- Cola-Flasche beim Kühler kaputt. Sorry.", "  Mopp ist im Lager.", "- Kübel bei den Säulen sind voll.", "- Kasse zählen um 3. Marco will das Protokoll.",
      "- Säule 2 spinnt. Einfach ignorieren.", "", "- Die Hintertür bleibt ZU.", "  Egal wer klopft.", "", "Gute Nacht!!   - S."))], 0.25)
L("off_lieferschein", 300, 424, [("fill", (0.90, 0.80, 0.83)), ("text", "LIEFERSCHEIN  Nr. 448 712", 0.06, 0.94, 0.03, INK, "bold", "l", 0.8),
                                 ("text", "Grosshandel Zentral AG, Emmen", 0.06, 0.89, 0.024, INK, "regular", "l", 0.8), ("rect", 0.06, 0.85, 0.88, 0.003, INK)]
  + [("text", t, 0.08, 0.80 - k * 0.055, 0.026, INK, "mono", "l", 0.8) for k, t in enumerate((
      "24  KOLA 0.5 l PET", "12  QUELLA prickelnd 0.5 l", "30  Sandwich Schinken/Käse", "20  Gipfeli (tiefgekühlt)", " 6  Scheibenklar -20 °C", " 4  Streusalz 10 kg"))]
  + [("rect", 0.06, 0.42, 0.88, 0.003, INK), ("text", "Lieferung: Di 08.12.  04:30 - 05:30", 0.06, 0.36, 0.026, INK, "regular", "l", 0.86),
     ("text", "Unterschrift Empfänger:", 0.06, 0.16, 0.024, INK, "regular", "l", 0.6), ("rect", 0.06, 0.08, 0.6, 0.003, INK)], 0.25)
L("off_printout", 210, 297, [("fill", PAPER), ("text", "Tagesabschluss  07.12.", 0.08, 0.93, 0.035, INK, "bold", "l", 0.8), ("rect", 0.08, 0.89, 0.84, 0.004, INK)]
  + _lines(0.08, 0.84, 0.84, 14, 0.052, seed=8) + [("text", "TOTAL CHF  4'318.65", 0.92, 0.07, 0.04, INK, "bold", "r", 0.8)])
L("off_postit", 100, 100, [("fill", (0.96, 0.60, 0.74)), ("text", "Wer hat mein", 0.5, 0.76, 0.14, (0.25, 0.05, 0.12), "hand", "c", 0.9),
                           ("text", "Joghurt", 0.5, 0.54, 0.16, (0.25, 0.05, 0.12), "hand", "c", 0.9), ("text", "gegessen??", 0.5, 0.33, 0.14, (0.25, 0.05, 0.12), "hand", "c", 0.9),
                           ("text", "-S.", 0.76, 0.12, 0.14, (0.25, 0.05, 0.12), "hand", "c", 0.3)])
L("off_clock_face", 256, 256, [("fill", (0.95, 0.95, 0.93))]
  + [("line", 0.5 + 0.40 * math.sin(k * math.pi / 30), 0.5 + 0.40 * math.cos(k * math.pi / 30), 0.5 + (0.46 if k % 5 else 0.47) * math.sin(k * math.pi / 30),
      0.5 + (0.46 if k % 5 else 0.47) * math.cos(k * math.pi / 30), 0.022 if k % 5 == 0 else 0.008, BLACK) for k in range(60)]
  + [("text", str(k or 12), 0.5 + 0.33 * math.sin(k * math.pi / 6), 0.5 + 0.33 * math.cos(k * math.pi / 6), 0.07, BLACK, "bold", "c", 0.12) for k in range(12)], 0.6)
L("off_mug_logo", 120, 80, [("fill", (0.86, 0.70, 0.18)), ("icon", "mountain", 0.5, 0.58, 0.5, (0.25, 0.25, 0.28), WHITE),
                            ("text", "RIGI", 0.5, 0.16, 0.2, (0.2, 0.2, 0.22), "black", "c", 0.8)], 0.7)
L("off_mw_lcd", 100, 36, [("fill", (0.02, 0.06, 0.04)), ("text", "23:47", 0.5, 0.5, 0.6, (0.2, 0.9, 0.5), "mono", "c", 0.8)], 0.7)


# ================================================================================================ helpers

def quad(w, h, at=(0, 0, 0), mat=None, uvrect=(0, 0, 1, 1), rot=(0, 0, 0), part="main", name="quad"):
    """T.quad with a guaranteed facing: mesh_tools recalculates normals per piece, which flips single faces at random."""
    ob = T.quad(w, h, at, mat, uvrect, rot=rot, part=part, name=name)
    want = T.xf((0, 0, 0), rot).to_3x3() @ Vector((0, -1, 0))
    if ob.data.polygons[0].normal.dot(want) < 0:
        ob.data.flip_normals()
    return ob


def ring(R, r, at=(0, 0, 0), mat=None, seg=24, rseg=8, rot=(0, 0, 0), part="main", name="ring"):
    """Closed torus about Z (T.torus duplicates the first ring at 360 degrees, which gives degenerate faces)."""
    pts = [(R * math.cos(2 * math.pi * k / seg), R * math.sin(2 * math.pi * k / seg), 0) for k in range(seg)]
    return T.tube(pts, r, at, mat, seg=rseg, rot=rot, part=part, name=name, closed=True, smooth=0)


def cut(target, cutter):
    """T.cut, then every face on material slot 0 (faces coming from the material-less cutter point at a missing slot)."""
    T.cut(target, cutter)
    me = target.data
    for p in me.polygons:
        p.material_index = 0
    while len(me.materials) > 1:
        me.materials.pop(index=len(me.materials) - 1)
    return target


def lab(lid, w, h, at, rot=(0, 0, 0), part="main", balance=False):
    """Printed face in the XZ plane facing -Y. balance adds a hidden opposite face (large prints on thin boards would
    otherwise trip the closed-surface test of the validator)."""
    m, r = LP.use(lid)
    if balance:
        quad(w, h, offset(at, rot, (0, 0.003, 0)), m, LP.sub(r, 0, 0, 0.02, 0.02), rot=(-rot[0], rot[1], rot[2] + 180), part=part, name="label_back")
    return quad(w, h, at, m, r, rot=rot, part=part, name="label")


def flat(lid, w, h, at, yaw=0, part="main", tilt=0):
    """Printed face lying face-up, its top edge towards +Y (readable from the front)."""
    return lab(lid, w, h, at, (-90 + tilt, 0, yaw), part)


def sheet_flat(lid, at, yaw=0, w=0.21, h=0.297, part="main"):
    """A sheet of paper lying on something: thin paper body and the print on top. `at` = centre of the underside."""
    T.box((w, h, 0.0012), (at[0], at[1], at[2] + 0.0006), M("Paper"), bevel=0, rot=(0, 0, yaw), part=part, name="sheet")
    flat(lid, w, h, (at[0], at[1], at[2] + 0.0014), yaw, part)


def sheet_wall(lid, w, h, at, roll=0, part="main", pin=None):
    """A sheet pinned to a board: `at` = centre, on the board surface (y = at[1])."""
    T.box((w, 0.0008, h), (at[0], at[1] - 0.0004, at[2]), M("Paper"), bevel=0, rot=(0, roll, 0), part=part, name="sheet")
    lab(lid, w, h, (at[0], at[1] - 0.001, at[2]), (0, roll, 0), part)
    if pin:
        p = offset(at, (0, roll, 0), (0, -0.001, h / 2 - 0.018))
        T.cyl(0.0055, 0.006, (p[0], p[1] - 0.004, p[2]), M(pin), seg=10, axis='y', bevel=0.0015, part=part, name="pin")
        T.cyl(0.0012, 0.006, (p[0], p[1], p[2]), M("Chrome"), seg=5, axis='y', bevel=0, part=part, name="pin")


def screen_part(p, w, h, at, rot=(0, 0, 0)):
    """A display the game renders onto: own part, one rectangular face with UV 0..1 (plus a hidden back face)."""
    T.part(p, at, (0, 0, 1), angle=0)
    m = M("ScreenOff")
    quad(w, h, at, m, rot=rot, part=p, name="screen")
    quad(w, h, offset(at, rot, (0, 0.0008, 0)), m, rot=(-rot[0], rot[1], rot[2] + 180), part=p, name="screen_back")


def castor(at, yaw=0, r=0.025, part="main", mat="PlasticBlack"):
    """Twin-wheel castor, `at` = floor contact point; total height 2 r + 0.03."""
    x, y, z = at
    blk = M(mat)
    rot = (0, 0, yaw)
    for s in (-1, 1):
        T.cyl(r, 0.014, offset((x, y, z + r), rot, (s * 0.011, 0, 0)), blk, seg=12, axis='x', bevel=0.004, rot=rot, part=part, name="wheel")
    T.box((0.01, 2 * r + 0.008, r + 0.012), offset((x, y, z + r * 1.5 + 0.004), rot, (0, 0.004, 0)), blk, bevel=0.004, rot=rot, part=part, name="fork")
    T.cyl(0.006, 0.03, offset((x, y, z + 2 * r + 0.015), rot, (0, 0.016, 0)), M("SteelDark"), seg=8, bevel=0.001, part=part, name="stem")


def feet(xs, ys, z=0.0, r=0.016, h=0.012, mat="PlasticBlack", part="main"):
    for x in xs:
        for y in ys:
            T.cyl(r, h, (x, y, z + h / 2), M(mat), seg=10, bevel=0.002, part=part, name="foot")


def drawer(p, w, h, d, at, front, travel, inner="PaintGrey", handle="bar", holder=False):
    """Sliding drawer: front panel + tray. `at` = centre of the outer face of the front panel."""
    x, y, z = at
    inn = M(inner)
    T.part(p, (x, y, z), slide=(0, -travel, 0))
    T.box((w, 0.018, h), (x, y + 0.009, z), front, bevel=0.003, part=p, name="front")
    iw, ih = w - 0.05, h - 0.05
    T.box((iw, d, 0.004), (x, y + 0.018 + d / 2, z - ih / 2), inn, bevel=0.001, part=p)
    for sx in (-1, 1):
        T.box((0.004, d, ih), (x + sx * iw / 2, y + 0.018 + d / 2, z), inn, bevel=0.001, part=p)
    T.box((iw, 0.004, ih), (x, y + 0.018 + d, z), inn, bevel=0.001, part=p)
    if handle == "bar":
        for sx in (-1, 1):
            T.cyl(0.004, 0.02, (x + sx * 0.05, y - 0.01, z + h * 0.22), M("Chrome"), seg=8, axis='y', bevel=0.001, part=p)
        T.cyl(0.005, 0.13, (x, y - 0.02, z + h * 0.22), M("Chrome"), seg=10, axis='x', bevel=0.002, part=p)
    else:                                                                                   # recessed pull
        T.box((0.14, 0.006, 0.03), (x, y + 0.001, z + h * 0.25), M("SteelDark"), bevel=0.002, part=p)
        T.box((0.14, 0.012, 0.008), (x, y - 0.004, z + h * 0.25 + 0.013), M("Aluminium"), bevel=0.002, part=p)
    if holder:
        T.frame((0.09, 0.036), 0.004, 0.003, (x, y - 0.0015, z - h * 0.05), M("Aluminium"), bevel=0.0008, part=p)
        T.box((0.082, 0.001, 0.028), (x, y - 0.0005, z - h * 0.05), M("Paper"), bevel=0, part=p)


def crumple(at, r, seed, mat="Paper"):
    rng = np.random.default_rng(seed)
    T.soft((r * 2, r * 2, r * 1.7), at, M(mat), puff=1.0, wrinkle=r * 0.28, seed=seed, res=6, pinch=0.96,
           rot=(float(rng.uniform(0, 360)), float(rng.uniform(0, 360)), 0), name="crumple")


def mug(at, mat, logo=None, yaw=0, part="main"):
    x, y, z = at
    T.lathe([(0, 0), (0.034, 0), (0.038, 0.004), (0.04, 0.09), (0.037, 0.09), (0.035, 0.008), (0, 0.008)], at, mat, seg=18, part=part, name="mug")
    a = math.radians(yaw)
    ring(0.024, 0.006, (x + math.cos(a) * 0.045, y + math.sin(a) * 0.045, z + 0.048), mat, seg=12, rseg=6, rot=(90, 0, yaw), part=part)
    if logo:
        m, r = LP.use(logo)
        quad(0.045, 0.03, (x, y - 0.0405, z + 0.048), m, r, part=part)


# ================================================================================================ desk and seating

@asset("desk_office", "office", "Office desk 1.80 m with drawer pedestal, cable hole and modesty panel", dims=(1.80, 0.80, 0.755), collider="compound",
       budget=9000, interact="three drawers slide (parts drawer1..3, 0.38 m); things stand on top at z = 0.75",
       notes="pedestal on the left (x < 0), knee space on the right; cable grommet at (0.55, 0.28)")
def desk_office():
    top, steel, grey = M("LaminateBeech"), M("PaintAnthracite"), M("PaintGrey")
    t = T.box((1.80, 0.80, 0.028), (0, 0, 0.736), top, bevel=0.003)
    cut(t, T.cutter_cyl(0.03, 0.1, (0.55, 0.28, 0.736), axis='z', seg=20))
    ring(0.031, 0.005, (0.55, 0.28, 0.75), M("PlasticBlack"), seg=20, rseg=6)
    T.tube([(0.55, 0.275, 0.77), (0.55, 0.28, 0.72), (0.56, 0.30, 0.55), (0.60, 0.33, 0.30), (0.66, 0.36, 0.02)], 0.004, (0, 0, 0), M("Rubber"), seg=6)
    # pedestal carcass (hollow) on the left
    px, pw, pd = -0.62, 0.43, 0.60
    for sx in (-1, 1):
        T.box((0.018, pd, 0.66), (px + sx * (pw / 2 - 0.009), 0.07, 0.392), grey, bevel=0.002)
    T.box((pw - 0.036, 0.012, 0.66), (px, 0.07 + pd / 2 - 0.006, 0.392), grey, bevel=0.001)
    T.box((pw - 0.036, pd, 0.018), (px, 0.07, 0.071), grey, bevel=0.001)
    T.box((pw - 0.036, pd, 0.018), (px, 0.07, 0.713), grey, bevel=0.001)
    feet((px - 0.17, px + 0.17), (-0.18, 0.32), h=0.062, r=0.018)
    for i, (z, h) in enumerate(((0.622, 0.15), (0.462, 0.15), (0.232, 0.29))):
        drawer(f"drawer{i + 1}", pw - 0.044, h, 0.50, (px, -0.248, z), grey, 0.38, handle="pull")
    T.cyl(0.008, 0.004, (px + 0.16, -0.25, 0.675), M("Chrome"), seg=12, axis='y', bevel=0.001, part="drawer1")           # central lock
    # T-leg on the right, modesty panel, cable tray
    T.box((0.07, 0.72, 0.03), (0.82, 0, 0.025), steel, bevel=0.006)
    T.box((0.06, 0.09, 0.69), (0.82, 0.05, 0.375), steel, bevel=0.004)
    T.box((0.07, 0.66, 0.02), (0.82, 0, 0.712), steel, bevel=0.003)
    feet((0.82,), (-0.32, 0.32), h=0.01, r=0.02)
    T.box((1.20, 0.018, 0.36), (0.20, 0.30, 0.50), M("LaminateGrey"), bevel=0.002)
    T.box((1.0, 0.11, 0.004), (0.25, 0.235, 0.655), steel, bevel=0.001)
    T.box((1.0, 0.004, 0.065), (0.25, 0.18, 0.688), steel, bevel=0.001)
    T.box((0.30, 0.055, 0.04), (0.20, 0.235, 0.678), M("PlasticWhite"), bevel=0.006)                                     # power strip in the tray
    T.collider((0, 0, 0.736), (1.80, 0.80, 0.03))
    T.collider((px, 0.06, 0.36), (pw, 0.62, 0.72))
    T.collider((0.82, 0, 0.36), (0.07, 0.72, 0.72))
    T.collider((0.20, 0.30, 0.50), (1.20, 0.02, 0.36))


@asset("chair_office_swivel", "office", "Swivel office chair with worn fabric, armrests and five-star base", dims=(0.66, 0.68, 0.98), tol=0.1,
       collider="compound", budget=14000, notes="front faces -Y (the sitter looks towards -Y)")
def chair_office_swivel():
    blk, dark = M("PlasticBlack"), M("PlasticDark")
    fab = M.fabric("OfficeChairBlue", (0.12, 0.16, 0.25))
    worn = M.fabric("OfficeChairWorn", (0.20, 0.24, 0.32))
    for i in range(5):
        a = 90 + i * 72
        ca, sa = math.cos(math.radians(a)), math.sin(math.radians(a))
        T.box((0.27, 0.048, 0.03), (ca * 0.17, sa * 0.17, 0.097), blk, bevel=0.01, rot=(0, 4, a))
        castor((ca * 0.295, sa * 0.295, 0), yaw=a + 110)
    T.cyl(0.052, 0.055, (0, 0, 0.105), blk, seg=16, bevel=0.01)
    T.cyl(0.027, 0.17, (0, 0, 0.215), blk, seg=14, bevel=0.003)
    T.cyl(0.015, 0.12, (0, 0, 0.35), M("Chrome"), seg=12, bevel=0.001)
    T.box((0.19, 0.25, 0.05), (0, 0.02, 0.42), dark, bevel=0.012)
    T.tube([(0.09, -0.02, 0.41), (0.19, -0.03, 0.405), (0.25, -0.03, 0.41)], 0.006, (0, 0, 0), blk, seg=6)
    T.box((0.03, 0.05, 0.014), (0.26, -0.03, 0.41), blk, bevel=0.005)
    T.box((0.47, 0.45, 0.022), (0, -0.01, 0.455), blk, bevel=0.01)
    T.soft((0.50, 0.48, 0.09), (0, -0.01, 0.505), worn, puff=0.45, wrinkle=0.003, seed=4, res=12, pinch=0.5)
    T.tube([(0, 0.10, 0.43), (0, 0.25, 0.435), (0, 0.30, 0.49), (0, 0.315, 0.66)], 0.02, (0, 0, 0), blk, seg=8)
    T.soft((0.45, 0.50, 0.08), (0, 0.275, 0.725), fab, puff=0.5, wrinkle=0.003, seed=9, res=12, pinch=0.55, rot=(82, 0, 0))
    T.box((0.40, 0.02, 0.44), (0, 0.315, 0.72), blk, bevel=0.012, rot=(-8, 0, 0))
    for sx in (-1, 1):
        T.tube([(sx * 0.10, 0.03, 0.44), (sx * 0.24, 0.03, 0.445), (sx * 0.285, 0.03, 0.50), (sx * 0.285, 0.03, 0.645)], 0.014, (0, 0, 0), blk, seg=8)
        T.box((0.065, 0.25, 0.03), (sx * 0.285, 0.0, 0.66), dark, bevel=0.012, seg=3)
    T.collider((0, 0, 0.27), (0.62, 0.62, 0.54))
    T.collider((0, 0.29, 0.74), (0.48, 0.14, 0.48))


def _tube_chair_legs(w, d, seat_z, back_top, mat, r=0.011):
    """Four-leg steel tube frame: two side frames (front leg - seat rail - back leg rising to the backrest)."""
    for sx in (-1, 1):
        x = sx * w / 2
        T.tube([(x, -d / 2, 0.006), (x, -d / 2 + 0.01, seat_z - 0.03), (x, -d / 2 + 0.05, seat_z), (x, d / 2 - 0.06, seat_z), (x, d / 2 - 0.01, seat_z - 0.03), (x, d / 2 + 0.03, 0.006)],
               r, (0, 0, 0), mat, seg=8, smooth=3)
        T.tube([(x, d / 2 - 0.05, seat_z - 0.005), (x, d / 2 + 0.01, seat_z + 0.12), (x, d / 2 + 0.035, back_top)], r, (0, 0, 0), mat, seg=8, smooth=3)
        for y in (-d / 2, d / 2 + 0.03):
            T.cyl(r + 0.003, 0.012, (x, y, 0.006), M("PlasticBlack"), seg=8, bevel=0.002)
    T.tube([(-w / 2, -d / 2 + 0.06, seat_z - 0.012), (w / 2, -d / 2 + 0.06, seat_z - 0.012)], r * 0.8, (0, 0, 0), mat, seg=6, smooth=0)
    T.tube([(-w / 2, d / 2 - 0.08, seat_z - 0.012), (w / 2, d / 2 - 0.08, seat_z - 0.012)], r * 0.8, (0, 0, 0), mat, seg=6, smooth=0)


@asset("chair_visitor", "office", "Visitor chair: chrome tube frame, upholstered seat and back", dims=(0.52, 0.56, 0.82), tol=0.1, collider="compound", budget=7000)
def chair_visitor():
    fab = M.fabric("OfficeVisitorGrey", (0.25, 0.26, 0.27))
    _tube_chair_legs(0.47, 0.44, 0.42, 0.78, M("Chrome"))
    T.box((0.44, 0.42, 0.016), (0, 0, 0.432), M("PlasticBlack"), bevel=0.006)
    T.soft((0.46, 0.44, 0.07), (0, 0, 0.475), fab, puff=0.4, wrinkle=0.002, seed=2, res=10, pinch=0.45)
    T.box((0.44, 0.014, 0.26), (0, 0.262, 0.68), M("PlasticBlack"), bevel=0.006, rot=(-9, 0, 0))
    T.soft((0.45, 0.27, 0.05), (0, 0.238, 0.68), fab, puff=0.45, wrinkle=0.002, seed=3, res=10, pinch=0.5, rot=(81, 0, 0))
    T.collider((0, 0, 0.25), (0.50, 0.50, 0.50))
    T.collider((0, 0.25, 0.66), (0.48, 0.10, 0.32))


@asset("chair_stacking", "office", "Stacking chair: moulded plastic shell on a steel tube frame", dims=(0.50, 0.48, 0.80), tol=0.1, collider="compound", budget=7000)
def chair_stacking():
    shell = M.plastic("OfficeShellGreen", (0.16, 0.30, 0.24))
    _tube_chair_legs(0.44, 0.42, 0.43, 0.70, M("PaintGrey"), r=0.01)

    def seat(u, v):
        return 0.012 * (u * u) + 0.02 * max(0.0, v) ** 2 - 0.012 * max(0.0, -v - 0.6) * 3
    T.sheet(0.44, 0.42, seat, (0, -0.005, 0.44), shell, res=(10, 10), thickness=0.008)

    def back(u, v):
        return (0, 0.035 * u * u + 0.02 * v, 0)
    b = T.sheet(0.42, 0.30, back, (0, 0.225, 0.645), shell, res=(10, 8), thickness=0.008, rot=(-82, 0, 0))
    cut(b, T.cutter_box((0.12, 0.2, 0.035), (0, 0.25, 0.72)))                                                        # hand hole
    for sx in (-1, 1):
        T.box((0.03, 0.02, 0.10), (sx * 0.20, 0.235, 0.56), shell, bevel=0.006, rot=(-8, 0, 0))
    T.collider((0, 0, 0.23), (0.48, 0.48, 0.46))
    T.collider((0, 0.24, 0.63), (0.44, 0.08, 0.34))


# ================================================================================================ desk things

@asset("office_desk_lamp", "office", "Articulated desk lamp with weighted base", dims=(0.17, 0.44, 0.47), tol=0.12, collider="box", budget=5000,
       interact="switch on/off (emissive bulb inside the shade; place a spot light at (0, -0.20, 0.36) pointing down)")
def desk_lamp():
    blk, chrome = M("PaintBlack"), M("Chrome")
    T.lathe([(0, 0), (0.082, 0), (0.085, 0.006), (0.082, 0.018), (0.03, 0.026), (0, 0.026)], (0, 0.13, 0), blk, seg=24)
    T.cyl(0.012, 0.03, (0, 0.13, 0.038), chrome, seg=10, bevel=0.002)
    j0, j1, j2 = (0, 0.13, 0.055), (0, 0.19, 0.30), (0, -0.10, 0.415)
    for a, b in ((j0, j1), (j1, j2)):
        for sx in (-1, 1):
            T.tube([(sx * 0.011, a[1], a[2]), (sx * 0.011, b[1], b[2])], 0.0045, (0, 0, 0), chrome, seg=6, smooth=0)
    for j in (j0, j1, j2):
        T.cyl(0.013, 0.036, j, blk, seg=12, axis='x', bevel=0.003)
        T.cyl(0.009, 0.012, (0.022, j[1], j[2]), M("PlasticDark"), seg=8, axis='x', bevel=0.002)
    # tension spring along the lower arm
    T.tube([(0, 0.15, 0.10), (0, 0.185, 0.24)], 0.004, (0, 0, 0), M("SteelDark"), seg=6, smooth=0)
    rot = (-28, 0, 0)
    h = (0, -0.135, 0.40)
    T.cyl(0.02, 0.05, offset(h, rot, (0, 0, 0.02)), blk, seg=12, bevel=0.004, rot=rot)
    T.lathe([(0, 0.0), (0.03, 0.0), (0.038, -0.02), (0.08, -0.115), (0.076, -0.115), (0.034, -0.022), (0, -0.006)], h, blk, seg=24, rot=rot)
    T.lathe([(0, -0.02), (0.016, -0.03), (0.027, -0.06), (0.022, -0.085), (0, -0.095)], h, M("LightWarm"), seg=12, rot=rot)
    T.box((0.012, 0.006, 0.006), offset(h, rot, (0, -0.02, 0.03)), M("PlasticRed"), bevel=0.002, rot=rot)
    T.tube([(0, 0.20, 0.012), (0.02, 0.215, 0.004), (0.05, 0.218, 0.004)], 0.003, (0, 0, 0), M("Rubber"), seg=5)


@asset("desk_phone", "office", "Desk telephone with handset, coiled cord and keypad", dims=(0.21, 0.23, 0.10), tol=0.15, collider="box", budget=6000,
       interact="rings / can be answered (story)")
def desk_phone():
    body, dark = M.plastic("OfficePhoneGrey", (0.13, 0.13, 0.14)), M("PlasticBlack")
    T.extrude([(-0.11, 0), (0.11, 0), (0.11, 0.062), (-0.11, 0.026)], 0.20, (0, 0, 0), body, bevel=0.006, rot=(0, 0, 90))
    tilt = 9.3

    def on(u, v, dz=0.0):          # point on the sloping top: u across (x), v along the slope from the front edge
        return (u, -0.11 + v * math.cos(math.radians(tilt)), 0.026 + v * math.sin(math.radians(tilt)) + dz)
    rot = (tilt, 0, 0)
    # cradle with the handset on the left
    for v in (0.035, 0.185):
        T.box((0.062, 0.04, 0.012), on(-0.062, v, 0.004), dark, bevel=0.005, rot=rot)
    T.box((0.046, 0.20, 0.022), on(-0.062, 0.11, 0.032), body, bevel=0.01, seg=3, rot=rot)
    for v in (0.035, 0.185):
        T.box((0.052, 0.052, 0.03), on(-0.062, v, 0.022), body, bevel=0.012, seg=3, rot=rot)
    # display, keys, function keys, speaker grille
    T.box((0.10, 0.045, 0.006), on(0.035, 0.18, 0.002), dark, bevel=0.002, rot=rot)
    flat("off_phone_lcd", 0.088, 0.033, on(0.035, 0.18, 0.0056), tilt=tilt)
    key = M("PlasticLight")
    for r in range(4):
        for c in range(3):
            T.box((0.02, 0.014, 0.006), on(0.012 + c * 0.025, 0.125 - r * 0.021, 0.002), key, bevel=0.002, rot=rot, name="key")
    for r in range(4):
        T.box((0.012, 0.012, 0.005), on(0.086, 0.125 - r * 0.021, 0.002), M("PlasticGrey"), bevel=0.002, rot=rot, name="key")
    T.box((0.008, 0.004, 0.003), on(0.086, 0.148, 0.002), M("LedRed"), bevel=0, rot=rot)
    T.grille(0.07, 0.022, 5, on(0.035, 0.032, 0.001), dark, depth=0.003, rot=(tilt - 90, 0, 0), tilt=0)
    # coiled cord from the handset to the left side of the base
    pts = []
    p0, p1 = np.array(on(-0.062, 0.02, 0.03)), np.array((-0.105, -0.02, 0.012))
    for k in range(61):
        t = k / 60
        c = p0 * (1 - t) + p1 * t + np.array((-0.05 * math.sin(t * math.pi), -0.07 * math.sin(t * math.pi), -0.012 * math.sin(t * math.pi)))
        a = k * math.pi / 2.5
        pts.append((c[0] + 0.006 * math.cos(a), c[1], max(0.004, c[2] + 0.006 * math.sin(a))))
    T.tube(pts, 0.0018, (0, 0, 0), dark, seg=4, smooth=0)
    feet((-0.08, 0.08), (-0.09, 0.09), h=0.003, r=0.008)


@asset("paper_trays", "office", "Stacked letter trays with delivery note and printouts", dims=(0.26, 0.345, 0.12), tol=0.1, collider="box", budget=3000,
       notes="top sheet is the delivery note (Lieferschein); readable target for the story")
def paper_trays():
    smoke = M("PlasticDark")
    for i, z in enumerate((0.0, 0.07)):
        T.box((0.255, 0.335, 0.004), (0, 0, z + 0.002), smoke, bevel=0.001)
        for sx in (-1, 1):
            T.box((0.004, 0.335, 0.045), (sx * 0.1255, 0, z + 0.0245), smoke, bevel=0.0015)
        T.box((0.255, 0.004, 0.045), (0, 0.1655, z + 0.0245), smoke, bevel=0.0015)
        for sx in (-1, 1):
            T.box((0.07, 0.004, 0.02), (sx * 0.09, -0.1655, z + 0.012), smoke, bevel=0.0015)
            if i == 0:
                for y in (-0.12, 0.13):
                    T.cyl(0.004, 0.03, (sx * 0.12, y, 0.06), M("Chrome"), seg=6, bevel=0.0005)
    T.box((0.21, 0.297, 0.018), (0.003, 0.005, 0.013), M("Paper"), bevel=0.001)
    sheet_flat("off_printout", (0.003, 0.005, 0.022), yaw=-2)
    T.box((0.21, 0.297, 0.008), (-0.002, 0.004, 0.078), M("Paper"), bevel=0.001)
    sheet_flat("off_lieferschein", (0.002, 0.0, 0.082), yaw=5)


@asset("clipboard_handover", "office", "Clipboard with the hand-written shift handover note", dims=(0.235, 0.33, 0.022), tol=0.15, collider="box", budget=1500,
       interact="read the handover note (HandoverNote target)", notes="lies flat; the text reads from the -Y side")
def clipboard_handover():
    T.box((0.23, 0.325, 0.004), (0, 0, 0.002), M("PaperBrown"), bevel=0.0015)
    T.box((0.21, 0.297, 0.002), (0, -0.008, 0.005), M("Paper"), bevel=0)
    flat("off_handover", 0.21, 0.297, (0, -0.008, 0.0062))
    T.box((0.10, 0.03, 0.008), (0, 0.145, 0.009), M("Chrome"), bevel=0.003)
    T.box((0.12, 0.012, 0.012), (0, 0.128, 0.011), M("Chrome"), bevel=0.004)
    T.cyl(0.004, 0.10, (0, 0.152, 0.014), M("SteelDark"), seg=8, axis='x', bevel=0.001)
    # ball pen clipped to the side
    T.cyl(0.0045, 0.135, (0.118, -0.03, 0.0085), M("PlasticBlue"), seg=8, axis='y', bevel=0.001)
    T.cyl(0.0045, 0.012, (0.118, -0.1035, 0.0085), M("Chrome"), seg=8, axis='y', bevel=0.001, r2=0.001)


@asset("desk_fan", "office", "Desk fan with wire guard", dims=(0.31, 0.25, 0.44), tol=0.12, collider="box", budget=9000, interact="switch; blades spin (part blades about Y)")
def desk_fan():
    body = M("PlasticLight")
    T.lathe([(0, 0), (0.10, 0), (0.105, 0.006), (0.10, 0.02), (0.035, 0.032), (0, 0.032)], (0, 0.04, 0), body, seg=24, scale=(1, 0.95, 1))
    for i in range(3):
        T.box((0.018, 0.012, 0.006), (-0.025 + i * 0.025, -0.035, 0.022), M("PlasticGrey"), bevel=0.002, rot=(18, 0, 0))
    T.cyl(0.017, 0.20, (0, 0.06, 0.13), body, seg=12, bevel=0.003)
    c = (0, 0, 0.285)
    T.lathe([(0, 0.0), (0.04, 0.0), (0.052, 0.02), (0.05, 0.09), (0.03, 0.12), (0, 0.125)], (0, -0.005, 0.285), body, seg=18, rot=(-90, 0, 0))
    T.cyl(0.02, 0.05, (0, 0.06, 0.245), body, seg=10, bevel=0.004, rot=(20, 0, 0))
    # guard: two rings, radial wires front and back, rim band
    wire = M("Chrome")
    R = 0.15
    for y in (-0.03, -0.09):
        ring(R, 0.003, (0, y, 0.285), wire, seg=28, rseg=5, rot=(90, 0, 0))
    ring(R + 0.002, 0.006, (0, -0.06, 0.285), M("PlasticGrey"), seg=28, rseg=6, rot=(90, 0, 0))
    for k in range(28):
        a = k * 2 * math.pi / 28
        ca, sa = math.cos(a), math.sin(a)
        T.tube([(0.03 * ca, -0.105, 0.285 + 0.03 * sa), (0.10 * ca, -0.102, 0.285 + 0.10 * sa), (R * ca, -0.09, 0.285 + R * sa), (R * ca, -0.06, 0.285 + R * sa)],
               0.0014, (0, 0, 0), wire, seg=3, smooth=0)
        if k % 2 == 0:
            T.tube([(0.05 * ca, -0.012, 0.285 + 0.05 * sa), (R * ca, -0.03, 0.285 + R * sa), (R * ca, -0.06, 0.285 + R * sa)], 0.0014, (0, 0, 0), wire, seg=3, smooth=0)
    T.cyl(0.032, 0.006, (0, -0.106, 0.285), body, seg=16, axis='y', bevel=0.002)
    T.part("blades", (0, -0.06, 0.285), (0, 1, 0), angle=360)
    T.cyl(0.024, 0.04, (0, -0.06, 0.285), M("PlasticGrey"), seg=14, axis='y', bevel=0.006, part="blades")
    for k in range(3):
        ob = T.extrude([(-0.028, 0.02), (0.0, 0.015), (0.035, 0.03), (0.05, 0.10), (0.02, 0.135), (-0.03, 0.125), (-0.045, 0.07)], 0.003, (0, -0.06, 0.285),
                       M.plastic("OfficeFanBlade", (0.30, 0.42, 0.55)), bevel=0.001, rot=(0, 0, 22), part="blades")
        T.move(ob, rot=(0, k * 120, 0), about=(0, -0.06, 0.285))


# ================================================================================================ computer components (benchmark geometry)

@asset("pc_monitor", "office", "24 inch office monitor on a tilt stand", dims=(0.545, 0.20, 0.48), tol=0.1, collider="box", budget=3000,
       interact="screen shows the back-office UI (OfficeComputer)", notes="component of office_pc")
def pc_monitor():
    B.monitor((0, 0.02, 0))


@asset("pc_tower", "office", "Mid-tower office PC", dims=(0.184, 0.425, 0.405), tol=0.08, collider="box", budget=5000, notes="component of office_pc")
def pc_tower():
    B.pc_tower((0, 0, 0))


@asset("pc_keyboard", "office", "Full-size keyboard, every key modelled", dims=(0.46, 0.14, 0.035), tol=0.2, collider="box", budget=9000, notes="component of office_pc")
def pc_keyboard():
    T.move(B.keyboard((0, 0, 0)), by=(0, 0, -0.0043))


@asset("pc_mouse", "office", "Optical mouse with cable", dims=(0.07, 0.34, 0.037), tol=0.25, collider="box", budget=2000, notes="component of office_pc; cable runs to +Y")
def pc_mouse():
    B.mouse((0, -0.11, 0))


# ================================================================================================ CCTV

def _wall_monitor(c, idx, w=0.50, h=0.31):
    """One 21 inch surveillance monitor on a VESA arm; c = centre of the housing front, wall at y = 0."""
    x, y, z = c
    blk = M("PlasticBlack")
    T.box((w, 0.04, h), (x, y + 0.02, z), blk, bevel=0.005)
    T.box((w * 0.62, 0.03, h * 0.66), (x, y + 0.05, z), M("PlasticDark"), bevel=0.012)
    T.grille(w * 0.4, 0.03, 5, (x, y + 0.066, z + h * 0.2), M("PlasticDark"), depth=0.003, rot=(0, 0, 180))
    T.box((0.11, 0.012, 0.11), (x, y + 0.071, z), M("SteelDark"), bevel=0.002)
    T.box((0.05, 0.03, 0.05), (x, y + 0.09, z), M("SteelDark"), bevel=0.004)
    T.box((w - 0.016, 0.002, h - 0.016), (x, y - 0.001, z), M("PlasticGlossBlack"), bevel=0.0005)
    screen_part("screen%d" % idx, w - 0.036, h - 0.05, (x, y - 0.0026, z + 0.007))
    T.box((0.004, 0.002, 0.004), (x + w / 2 - 0.03, y - 0.0022, z - h / 2 + 0.014), M("LedGreen"), bevel=0)
    for i in range(3):
        T.box((0.008, 0.003, 0.004), (x + w / 2 - 0.06 - i * 0.016, y - 0.0015, z - h / 2 + 0.014), M("PlasticDark"), bevel=0.0008)


@asset("cctv_monitor_wall", "office", "CCTV wall: four surveillance monitors on a steel bracket", dims=(1.04, 0.145, 0.72), tol=0.08, wall=True, collider="box",
       budget=8000, interact="watch the cameras; the game renders the feeds onto parts screen1..screen4 (rectangular faces, UV 0..1)",
       notes="z = 0 is the bottom edge, mount at about 1.15 m; screens: 1 top left, 2 top right, 3 bottom left, 4 bottom right; visible screen 0.464 x 0.26 m")
def cctv_monitor_wall():
    steel = M("PaintAnthracite")
    for x in (-0.26, 0.26):
        T.box((0.05, 0.022, 0.70), (x, -0.011, 0.36), steel, bevel=0.003)
        for z in (0.06, 0.36, 0.66):
            T.cyl(0.007, 0.004, (x, -0.024, z), M("Chrome"), seg=8, axis='y', bevel=0.001)
    for z in (0.195, 0.525):
        T.box((0.96, 0.02, 0.045), (0, -0.032, z), steel, bevel=0.003)
    k = 1
    for z in (0.525, 0.195):
        for x in (-0.26, 0.26):
            _wall_monitor((x, -0.142, z), k)
            k += 1
    # cable loom down to a short trunking
    for x in (-0.26, 0.26):
        T.tube([(x - 0.06, -0.06, 0.52), (x - 0.10, -0.03, 0.40), (x - 0.09, -0.03, 0.25), (x - 0.06, -0.06, 0.20)], 0.005, (0, 0, 0), M("Rubber"), seg=6)
    T.box((0.06, 0.03, 0.36), (0, -0.015, 0.18), M("PlasticWhite"), bevel=0.003)
    T.tube([(-0.2, -0.05, 0.19), (-0.08, -0.035, 0.12), (0, -0.032, 0.06)], 0.006, (0, 0, 0), M("Rubber"), seg=6)
    T.tube([(0.2, -0.05, 0.19), (0.08, -0.035, 0.14), (0, -0.032, 0.09)], 0.006, (0, 0, 0), M("Rubber"), seg=6)


@asset("cctv_recorder", "office", "CCTV network recorder with status LEDs", dims=(0.38, 0.28, 0.068), tol=0.12, collider="box", budget=4000, maxmats=14,
       notes="stands on the desk or a shelf under the CCTV wall")
def cctv_recorder():
    case = M("PaintBlack")
    T.box((0.38, 0.25, 0.052), (0, 0.01, 0.036), case, bevel=0.003)
    T.box((0.38, 0.012, 0.056), (0, -0.12, 0.036), M("PlasticBlack"), bevel=0.004)
    feet((-0.16, 0.16), (-0.08, 0.10), h=0.01, r=0.012)
    lab("off_badge_dvr", 0.08, 0.016, (-0.13, -0.1265, 0.048))
    for i, c in enumerate(("LedGreen", "LedRed", "LedAmber", "LedGreen", "LedGreen", "LedGreen", "LedBlue")):
        T.box((0.006, 0.002, 0.003), (-0.165 + i * 0.014, -0.1265, 0.026), M(c), bevel=0)
    T.box((0.11, 0.003, 0.03), (0.02, -0.1262, 0.036), M("PlasticGlossBlack"), bevel=0.001)          # hard-disk bay door
    T.cyl(0.004, 0.003, (0.065, -0.127, 0.03), M("Chrome"), seg=8, axis='y', bevel=0.0005)
    for i in range(2):
        T.box((0.013, 0.004, 0.0055), (0.10 + i * 0.02, -0.126, 0.03), M("ScreenOff"), bevel=0.0008)
    for i in range(4):
        T.cyl(0.006, 0.004, (0.115 + (i % 2) * 0.022, -0.127, 0.05 - (i // 2) * 0.0), M("PlasticDark"), seg=10, axis='y', bevel=0.001)
    T.cyl(0.011, 0.005, (0.165, -0.127, 0.034), M("Chrome"), seg=14, axis='y', bevel=0.0015)
    T.grille(0.12, 0.03, 6, (-0.191, 0.02, 0.036), M("PlasticDark"), depth=0.003, rot=(0, 0, -90))
    T.grille(0.12, 0.03, 6, (0.191, 0.02, 0.036), M("PlasticDark"), depth=0.003, rot=(0, 0, 90))
    # rear: camera inputs with cables
    for i in range(4):
        x = -0.14 + i * 0.035
        T.cyl(0.006, 0.014, (x, 0.14, 0.04), M("Brass"), seg=8, axis='y', bevel=0.001)
    T.tube([(-0.14, 0.145, 0.04), (-0.15, 0.155, 0.02), (-0.17, 0.15, 0.006)], 0.003, (0, 0, 0), M("Rubber"), seg=5)
    T.tube([(-0.105, 0.145, 0.04), (-0.10, 0.155, 0.02), (-0.08, 0.15, 0.006)], 0.003, (0, 0, 0), M("Rubber"), seg=5)
    T.box((0.03, 0.006, 0.02), (0.12, 0.137, 0.036), M("SteelBrushed"), bevel=0.001)


# ================================================================================================ filing and paper

@asset("filing_cabinet", "office", "Steel filing cabinet, three drawers with label holders", dims=(0.46, 0.64, 1.02), collider="box", budget=6000,
       interact="drawers slide (parts drawer1..3, 0.42 m); drawer1 is the top one")
def filing_cabinet():
    steel = M.paint("OfficeCabinetGrey", (0.56, 0.57, 0.56))
    for sx in (-1, 1):
        T.box((0.015, 0.61, 1.0), (sx * 0.2225, 0.015, 0.52), steel, bevel=0.003)
    T.box((0.43, 0.012, 1.0), (0, 0.314, 0.52), steel, bevel=0.001)
    T.box((0.46, 0.62, 0.02), (0, 0.01, 1.01), steel, bevel=0.004)
    T.box((0.43, 0.61, 0.04), (0, 0.015, 0.04), steel, bevel=0.002)
    T.box((0.44, 0.02, 0.02), (0, -0.28, 0.01), M("PlasticBlack"), bevel=0.002)
    T.box((0.44, 0.02, 0.02), (0, 0.30, 0.01), M("PlasticBlack"), bevel=0.002)
    for i in range(3):
        z = 0.84 - i * 0.31
        if i:
            T.box((0.43, 0.58, 0.008), (0, 0.02, z + 0.155), steel, bevel=0.001)
        drawer(f"drawer{i + 1}", 0.426, 0.30, 0.55, (0, -0.31, z), steel, 0.42, handle="pull", holder=True)
    T.cyl(0.009, 0.005, (0.17, -0.3115, 0.96), M("Chrome"), seg=12, axis='y', bevel=0.001, part="drawer1")
    T.box((0.002, 0.003, 0.008), (0.17, -0.3145, 0.96), M("SteelDark"), bevel=0, part="drawer1")


def _binder(x, w, k, y=0.0, z=0.0):
    """Lever-arch file standing with its spine to the front; x = left edge."""
    name, col = SPINES[k % len(SPINES)]
    mat = M.plastic("OfficeBinder%d" % [c for _, c in SPINES].index(col), col, rough=0.55)
    T.box((w - 0.003, 0.285, 0.318), (x + w / 2, y, z + 0.159), mat, bevel=0.003)
    T.box((w - 0.012, 0.275, 0.300), (x + w / 2, y + 0.006, z + 0.159), M("Paper"), bevel=0.001)
    lab("off_spine%d" % (k % len(SPINES)), w - 0.022, 0.19, (x + w / 2, y - 0.1432, z + 0.20))
    T.cyl(0.011, 0.003, (x + w / 2, y - 0.1425, z + 0.055), M("Chrome"), seg=12, axis='y', bevel=0.001)
    T.cyl(0.0075, 0.004, (x + w / 2, y - 0.1428, z + 0.055), M("ScreenOff"), seg=10, axis='y', bevel=0)
    T.box((w - 0.004, 0.012, 0.004), (x + w / 2, y - 0.138, z + 0.002), M("Aluminium"), bevel=0.001)


@asset("binder_row", "office", "Row of lever-arch files with hand-labelled spines", dims=(0.66, 0.29, 0.325), tol=0.1, collider="box", budget=5000,
       notes="stands on wall_shelf_office or the filing cabinet; the last file leans")
def binder_row():
    x = -0.33
    for k, w in enumerate((0.08, 0.08, 0.055, 0.08, 0.055, 0.08, 0.08)):
        _binder(x, w, k)
        x += w
    mk = T.mark()
    _binder(x + 0.062, 0.08, 7)
    T.move(T.since(mk), rot=(0, -10.5, 0), about=(x + 0.062, 0, 0))


@asset("wall_shelf_office", "office", "Wall shelf on steel brackets, 1.20 m", dims=(1.20, 0.27, 0.24), tol=0.08, wall=True, collider="compound", budget=2500,
       notes="z = 0 is the bottom of the brackets; the shelf surface is at z = 0.24; mount at about 1.45 m; carries binder_row")
def wall_shelf_office():
    T.box((1.20, 0.265, 0.022), (0, -0.1345, 0.229), M("LaminateWhite"), bevel=0.003)
    for x in (-0.45, 0.45):
        T.box((0.03, 0.004, 0.22), (x, -0.002, 0.11), M("PaintGrey"), bevel=0.001)
        T.box((0.03, 0.22, 0.004), (x, -0.11, 0.216), M("PaintGrey"), bevel=0.001)
        T.extrude([(0, 0), (0.20, 0.20), (0.20, 0.214), (0, 0.02)], 0.004, (x, -0.004, 0.0), M("PaintGrey"), bevel=0.0008, rot=(0, 0, -90))
        for z in (0.04, 0.17):
            T.cyl(0.005, 0.003, (x, -0.0055, z), M("Chrome"), seg=8, axis='y', bevel=0.001)
    T.collider((0, -0.1345, 0.229), (1.20, 0.265, 0.022))
    T.collider((0, -0.06, 0.11), (0.95, 0.12, 0.2))


@asset("printer_laser", "office", "Laser printer with paper cassette and printed sheets in the output tray", dims=(0.40, 0.44, 0.29), tol=0.1, collider="box", budget=6000,
       interact="paper cassette slides out (part paper_tray, 0.25 m)")
def printer_laser():
    body, dark = M("PlasticLight"), M("PlasticDark")
    T.box((0.40, 0.40, 0.08), (0, 0.0, 0.05), body, bevel=0.01, seg=3)
    T.box((0.40, 0.40, 0.17), (0, 0.0, 0.185), body, bevel=0.014, seg=3)
    T.box((0.39, 0.39, 0.012), (0, 0, 0.095), dark, bevel=0.002)
    feet((-0.16, 0.16), (-0.15, 0.15), h=0.01, r=0.014)
    # output tray: recess on top with a stack of sheets, paper stop
    T.box((0.25, 0.23, 0.006), (-0.04, -0.01, 0.272), dark, bevel=0.002, rot=(8, 0, 0))
    T.box((0.21, 0.24, 0.004), (-0.04, -0.03, 0.279), M("Paper"), bevel=0.0005, rot=(8, 0, 0))
    flat("off_printout", 0.21, 0.24, offset((-0.04, -0.03, 0.279), (8, 0, 0), (0, 0, 0.0025)), tilt=8)
    T.box((0.10, 0.012, 0.03), (-0.04, -0.155, 0.275), dark, bevel=0.004, rot=(-30, 0, 0))
    T.box((0.26, 0.012, 0.03), (-0.04, 0.115, 0.285), body, bevel=0.004)
    # control panel
    T.box((0.085, 0.16, 0.008), (0.145, -0.06, 0.273), dark, bevel=0.003)
    lab("off_mw_lcd", 0.05, 0.02, (0.145, -0.02, 0.2775), rot=(-90, 0, 0))
    for i in range(4):
        T.cyl(0.008, 0.005, (0.125 + (i % 2) * 0.04, -0.07 - (i // 2) * 0.03, 0.2785), M("PlasticGrey"), seg=10, bevel=0.0015)
    T.cyl(0.011, 0.005, (0.145, -0.125, 0.2785), M("LedGreen"), seg=12, bevel=0.0015)
    lab("off_badge_printer", 0.09, 0.018, (-0.10, -0.2005, 0.22))
    T.box((0.30, 0.003, 0.012), (0, -0.2005, 0.14), dark, bevel=0.001)                            # front door seam / manual feed
    T.grille(0.14, 0.06, 7, (-0.2005, 0.05, 0.19), dark, depth=0.004, rot=(0, 0, -90))
    T.tube([(0.12, 0.20, 0.05), (0.13, 0.225, 0.02), (0.16, 0.235, 0.005)], 0.004, (0, 0, 0), M("Rubber"), seg=6)
    # cassette
    p = "paper_tray"
    T.part(p, (0, -0.20, 0.05), slide=(0, -0.25, 0))
    T.box((0.34, 0.016, 0.062), (0, -0.203, 0.05), body, bevel=0.005, part=p)
    T.box((0.12, 0.008, 0.016), (0, -0.212, 0.04), dark, bevel=0.004, part=p)
    T.box((0.32, 0.36, 0.004), (0, -0.015, 0.024), dark, bevel=0.001, part=p)
    for sx in (-1, 1):
        T.box((0.004, 0.36, 0.045), (sx * 0.16, -0.015, 0.046), dark, bevel=0.001, part=p)
    T.box((0.32, 0.004, 0.045), (0, 0.165, 0.046), dark, bevel=0.001, part=p)
    T.box((0.21, 0.297, 0.028), (0, -0.04, 0.04), M("Paper"), bevel=0.001, part=p)
    T.box((0.008, 0.003, 0.03), (0.15, -0.2115, 0.05), M("ClearPlastic"), bevel=0, part=p)       # level window


@asset("wastepaper_basket", "office", "Waste-paper basket with crumpled paper", dims=(0.29, 0.29, 0.34), tol=0.1, collider="box", budget=5000)
def wastepaper_basket():
    T.lathe([(0, 0), (0.105, 0), (0.112, 0.008), (0.142, 0.325), (0.146, 0.33), (0.142, 0.335), (0.136, 0.326), (0.107, 0.012), (0, 0.012)], (0, 0, 0),
            M("PlasticDark"), seg=24)
    for k in range(6):
        a = k * 1.05 + 0.3
        r = 0.05 if k < 5 else 0.0
        crumple((r * math.cos(a), r * math.sin(a), 0.10 + 0.07 * (k % 3) + (0.05 if k == 5 else 0)), 0.045 + 0.006 * (k % 2), 11 + k)
    crumple((0.03, -0.04, 0.30), 0.05, 31)
    crumple((-0.05, 0.03, 0.29), 0.045, 32, "PaperBrown")


# ================================================================================================ lockers and safe

@asset("locker_bank_3", "office", "Staff lockers, bank of three with vents, number plates and one padlock", dims=(0.90, 0.50, 1.80), collider="box", budget=12000,
       interact="doors open on the left hinge (parts door1..door3, 110 deg); locker 3 (right) is the player's, locker 2 has a padlock",
       notes="hollow compartments with hat shelf and hook rail")
def locker_bank_3():
    body = M.paint("OfficeLockerGrey", (0.50, 0.52, 0.52))
    door = M.paint("OfficeLockerBlue", (0.20, 0.31, 0.46))
    H, D, W = 1.80, 0.48, 0.30
    for i in range(4):
        T.box((0.012, D, H - 0.10), (-0.45 + i * W + (0.006 if i == 0 else (-0.006 if i == 3 else 0)), 0.01, 0.10 + (H - 0.10) / 2), body, bevel=0.002)
    T.box((0.90, 0.01, H - 0.10), (0, 0.245, 0.10 + (H - 0.10) / 2), body, bevel=0.001)
    T.box((0.90, D, 0.012), (0, 0.01, H - 0.006), body, bevel=0.002)
    T.box((0.90, D, 0.012), (0, 0.01, 0.106), body, bevel=0.002)
    for x in (-0.44, -0.15, 0.15, 0.44):
        for y in (-0.19, 0.22):
            T.box((0.02, 0.02, 0.10), (x, y, 0.05), body, bevel=0.002)
            T.cyl(0.014, 0.008, (x, y, 0.004), M("PlasticBlack"), seg=8, bevel=0.002)
    T.box((0.86, 0.012, 0.06), (0, -0.20, 0.07), M("PaintAnthracite"), bevel=0.002)
    for i in range(3):
        cx = -0.30 + i * W
        T.box((W - 0.014, D - 0.03, 0.008), (cx, 0.02, 1.52), body, bevel=0.001)                      # hat shelf
        T.cyl(0.006, W - 0.014, (cx, 0.03, 1.47), M("Chrome"), seg=8, axis='x', bevel=0.001)        # hanging rail
        p = f"door{i + 1}"
        hx = cx - W / 2 + 0.008
        T.part(p, (hx, -0.232, 0), (0, 0, 1), angle=-110)
        T.box((W - 0.012, 0.014, H - 0.124), (cx, -0.237, 0.112 + (H - 0.124) / 2), door, bevel=0.003, part=p)
        T.frame((W - 0.05, H - 0.17), 0.012, 0.003, (cx, -0.2455, 0.112 + (H - 0.124) / 2), door, bevel=0.001, part=p)
        for z in (1.60, 0.30):
            T.box((0.17, 0.002, 0.085), (cx, -0.2445, z), M("ScreenOff"), bevel=0, part=p)
            T.grille(0.17, 0.085, 6, (cx, -0.2475, z), door, depth=0.005, part=p)
        T.box((0.075, 0.003, 0.04), (cx, -0.2455, 1.45), M("Aluminium"), bevel=0.001, part=p)
        lab("off_locker%d" % (i + 1), 0.066, 0.032, (cx, -0.2472, 1.45), part=p)
        for z in (0.35, 0.95, 1.55):
            T.cyl(0.006, 0.06, (hx, -0.246, z), M("SteelDark"), seg=8, bevel=0.001, part=p)
        # turn latch with hasp
        lx = cx + W / 2 - 0.045
        T.box((0.034, 0.006, 0.10), (lx, -0.247, 0.98), M("Chrome"), bevel=0.002, part=p)
        T.cyl(0.014, 0.012, (lx, -0.253, 1.0), M("Chrome"), seg=12, axis='y', bevel=0.002, part=p)
        T.box((0.008, 0.018, 0.036), (lx, -0.262, 1.0), M("Chrome"), bevel=0.003, part=p)
        ring(0.008, 0.0025, (lx, -0.253, 0.948), M("Chrome"), seg=10, rseg=5, rot=(0, 90, 0), part=p)
        if i == 1:                                                                               # padlock
            ring(0.011, 0.003, (lx, -0.253, 0.934), M("Chrome"), seg=12, rseg=5, rot=(90, 0, 0), part=p)
            T.box((0.036, 0.016, 0.03), (lx, -0.253, 0.91), M("Brass"), bevel=0.004, part=p)
            T.cyl(0.004, 0.002, (lx, -0.262, 0.905), M("SteelDark"), seg=8, axis='y', bevel=0, part=p)
    # a forgotten umbrella handle and a bag on top make it lived-in
    T.box((0.34, 0.26, 0.11), (0.22, 0.05, 1.855), M("Cardboard"), bevel=0.004, rot=(0, 0, 8))
    T.box((0.05, 0.262, 0.002), (0.22, 0.05, 1.911), M("TapeBrown"), bevel=0, rot=(0, 0, 8))


@asset("safe_office", "office", "Office safe with keypad, handle wheel and cash boxes inside", dims=(0.50, 0.545, 0.60), tol=0.08, collider="box", budget=12000, maxmats=14,
       interact="door opens on the right hinge (part door, 115 deg); handle wheel turns (part wheel, about Y); keypad keys are separate boxes",
       notes="stands under the counter end (old 'Safe' prop) or in the office; hollow with a shelf and two cash boxes")
def safe_office():
    steel = M.paint("OfficeSafeGrey", (0.19, 0.21, 0.22))
    inner = M("PaintGrey")
    W, D, H, t = 0.50, 0.46, 0.60, 0.045
    for sx in (-1, 1):
        T.box((t, D, H), (sx * (W / 2 - t / 2), 0.04, H / 2), steel, bevel=0.006)
    T.box((W - 2 * t, t, H), (0, 0.04 + D / 2 - t / 2, H / 2), steel, bevel=0.004)
    T.box((W - 2 * t, D, t), (0, 0.04, t / 2), steel, bevel=0.004)
    T.box((W - 2 * t, D, t), (0, 0.04, H - t / 2), steel, bevel=0.004)
    T.box((W - 2 * t, D - 0.08, 0.006), (0, 0.06, 0.33), inner, bevel=0.001)                          # shelf
    # contents: two cash boxes, coin rolls, a ledger
    for x, z, c in ((-0.09, t, "PaintRed"), (0.09, 0.333, "PaintBlue")):
        T.box((0.20, 0.15, 0.075), (x, 0.03, z + 0.0375), M(c), bevel=0.006)
        T.box((0.202, 0.152, 0.004), (x, 0.03, z + 0.05), M("PlasticBlack"), bevel=0.0005)
        T.tube([(x - 0.03, 0.03, z + 0.075), (x - 0.03, 0.03, z + 0.09), (x + 0.03, 0.03, z + 0.09), (x + 0.03, 0.03, z + 0.075)], 0.003, (0, 0, 0), M("Chrome"), seg=6, smooth=2)
        T.cyl(0.006, 0.004, (x, -0.046, z + 0.03), M("Chrome"), seg=8, axis='y', bevel=0.001)
    for k in range(5):
        T.cyl(0.012, 0.07, (0.10 + (k % 3) * 0.026 - 0.01, -0.02 + (k // 3) * 0.04, t + 0.012 + (0.0 if k < 3 else 0.0)), M("PaperBrown"), seg=8, axis='y', bevel=0.002)
    T.box((0.15, 0.21, 0.02), (-0.10, 0.05, 0.346), M("LeatherBlack"), bevel=0.003, rot=(0, 0, 6))
    # door
    p = "door"
    hx = W / 2 - 0.012
    T.part(p, (hx, -0.20, 0), (0, 0, 1), angle=115)
    T.box((W - 0.012, 0.05, H - 0.012), (0, -0.215, H / 2), steel, bevel=0.007, part=p)
    T.box((W - 2 * t - 0.012, 0.03, H - 2 * t - 0.012), (0, -0.176, H / 2), inner, bevel=0.003, part=p)
    for z in (0.14, 0.30, 0.46):
        T.cyl(0.011, 0.03, (-(W / 2 - t - 0.004), -0.172, z), M("Chrome"), seg=10, axis='x', bevel=0.002, part=p)   # locking bolts
    for z in (0.13, 0.47):
        T.cyl(0.014, 0.08, (hx + 0.004, -0.238, z), steel, seg=12, bevel=0.003, part=p)                              # hinges
    T.frame((W - 0.09, H - 0.09), 0.006, 0.003, (0, -0.2405, H / 2), M("SteelDark"), bevel=0.001, part=p)
    lab("off_badge_safe", 0.13, 0.039, (-0.01, -0.2412, 0.50), part=p)
    # keypad
    T.box((0.085, 0.012, 0.125), (-0.12, -0.246, 0.36), M("PlasticBlack"), bevel=0.003, part=p)
    m, r = LP.use("off_keypad")
    for k in range(12):
        c, rw = k % 3, k // 3
        kx, kz = -0.12 + (c - 1) * 0.024, 0.385 - rw * 0.024
        T.box((0.019, 0.006, 0.019), (kx, -0.254, kz), M("PlasticDark"), bevel=0.002, part=p, name="key")
        quad(0.016, 0.016, (kx, -0.2573, kz), m, LP.sub(r, c / 3 + 0.04, 1 - (rw + 1) / 4 + 0.03, (c + 1) / 3 - 0.04, 1 - rw / 4 - 0.03), part=p)
    T.box((0.05, 0.003, 0.012), (-0.12, -0.2525, 0.408), M("ScreenOff"), bevel=0.0005, part=p)
    T.box((0.005, 0.003, 0.005), (-0.09, -0.2525, 0.31), M("LedRed"), bevel=0, part=p)
    T.box((0.005, 0.003, 0.005), (-0.10, -0.2525, 0.31), M("LedGreen"), bevel=0, part=p)
    # handle wheel
    q = "wheel"
    wc = (0.06, -0.24, 0.30)
    T.part(q, wc, (0, 1, 0), angle=-90)
    T.cyl(0.03, 0.02, (wc[0], -0.25, wc[2]), M("Chrome"), seg=16, axis='y', bevel=0.004, part=q)
    T.cyl(0.014, 0.03, (wc[0], -0.27, wc[2]), M("Chrome"), seg=12, axis='y', bevel=0.003, part=q)
    for k in range(3):
        a = math.radians(90 + k * 120)
        T.tube([(wc[0], -0.272, wc[2]), (wc[0] + 0.075 * math.cos(a), -0.272, wc[2] + 0.075 * math.sin(a))], 0.006, (0, 0, 0), M("Chrome"), seg=8, smooth=0, part=q)
        T.cyl(0.011, 0.02, (wc[0] + 0.082 * math.cos(a), -0.272, wc[2] + 0.082 * math.sin(a)), M("PlasticBlack"), seg=10, axis='y', bevel=0.004, part=q)
    for x in (-0.19, 0.19):
        for y in (-0.12, 0.2):
            T.cyl(0.012, 0.006, (x, y, t + 0.003), M("Chrome"), seg=6, bevel=0.001)                  # anchor bolts


# ================================================================================================ time clock and wall cabinets

@asset("time_clock", "office", "Time clock (punch clock) with card slot, display and keys", dims=(0.24, 0.125, 0.31), tol=0.1, wall=True, collider="box", budget=4000,
       interact="clock in / out (TimeClock); the display face is part 'display' (0.15 x 0.05 m LCD, the game writes the time onto it)",
       notes="z = 0 is the bottom edge, mount at 1.25 m; the card is pushed into the slot on top")
def time_clock():
    beige = M.plastic("OfficeBeige", (0.78, 0.74, 0.64))
    dark = M("PlasticDark")
    T.box((0.24, 0.02, 0.30), (0, -0.01, 0.15), M("PaintGrey"), bevel=0.003)
    T.extrude([(0, 0), (0.105, 0), (0.105, 0.20), (0.07, 0.29), (0, 0.29)], 0.23, (0, -0.02, 0.005), beige, bevel=0.006, rot=(0, 0, -90))
    # card slot on the sloping top
    rot = (-69.3, 0, 0)
    sc = (0, -0.108, 0.25)
    T.box((0.13, 0.012, 0.03), offset(sc, (0, 0, 0), (0, 0.022, 0.035)), dark, bevel=0.002)
    T.box((0.10, 0.004, 0.04), (0, -0.068, 0.292), M("ScreenOff"), bevel=0.0005)
    for sx in (-1, 1):
        T.box((0.008, 0.02, 0.022), (sx * 0.058, -0.068, 0.30), beige, bevel=0.003)
    # display window, badge, keys, LEDs
    T.box((0.17, 0.006, 0.065), (0, -0.1265, 0.155), dark, bevel=0.003)
    T.part("display", (0, -0.1305, 0.155), (0, 0, 1), angle=0)
    m, r = LP.use("off_lcd")
    quad(0.15, 0.05, (0, -0.1305, 0.155), m, r, part="display", name="screen")
    quad(0.15, 0.05, (0, -0.1298, 0.155), m, r, rot=(0, 0, 180), part="display", name="screen_back")
    lab("off_tc_badge", 0.09, 0.018, (-0.04, -0.1255, 0.215))
    for i, c in enumerate(("PlasticGreen", "PlasticRed", "PlasticGrey", "PlasticGrey")):
        T.box((0.034, 0.008, 0.022), (-0.066 + i * 0.044, -0.128, 0.085), M(c), bevel=0.003, name="key")
    T.box((0.006, 0.003, 0.006), (0.085, -0.1255, 0.215), M("LedGreen"), bevel=0)
    T.box((0.006, 0.003, 0.006), (0.072, -0.1255, 0.215), M("LedRed"), bevel=0)
    T.grille(0.12, 0.03, 5, (0, -0.126, 0.04), dark, depth=0.003)
    T.cyl(0.008, 0.004, (0.095, -0.127, 0.04), M("Chrome"), seg=10, axis='y', bevel=0.001)       # key lock
    T.tube([(0.05, -0.03, 0.005), (0.05, -0.02, -0.0), (0.05, -0.006, 0.0)], 0.004, (0, 0, 0), M("PlasticWhite"), seg=6, smooth=0)


@asset("timecard_rack", "office", "Punch-card rack with the staff's time cards", dims=(0.30, 0.04, 0.56), tol=0.12, wall=True, collider="box", budget=5000,
       interact="take your card (part card3 = R. GISLER slides up 0.12 m)", notes="z = 0 is the bottom edge, mount at 1.10 m next to the time clock")
def timecard_rack():
    steel = M("PaintGrey")
    T.box((0.30, 0.006, 0.52), (0, -0.003, 0.26), steel, bevel=0.002)
    lab("off_tc_sign", 0.20, 0.044, (0, -0.0065, 0.49))
    for x in (-0.13, 0.13):
        for z in (0.03, 0.50):
            T.cyl(0.005, 0.003, (x, -0.007, z), M("Chrome"), seg=8, axis='y', bevel=0.001)
    k = 0
    for row in range(4):
        for col in range(2):
            x, z = -0.07 + col * 0.14, 0.34 - row * 0.105
            T.box((0.115, 0.022, 0.006), (x, -0.017, z - 0.045), steel, bevel=0.001)
            T.box((0.115, 0.004, 0.06), (x, -0.028, z - 0.018), steel, bevel=0.001, rot=(-8, 0, 0))
            for sx in (-1, 1):
                T.box((0.004, 0.022, 0.05), (x + sx * 0.0575, -0.017, z - 0.022), steel, bevel=0.001)
            if k < len(CARDS) and (row, col) != (2, 1):
                part = "card3" if k == 2 else "main"
                if k == 2:
                    T.part("card3", (x, -0.016, z + 0.04), slide=(0, 0, 0.12))
                T.box((0.085, 0.0012, 0.19), (x, -0.016, z + 0.05), M("PaperBrown"), bevel=0, rot=(-4, 0, 0), part=part)
                lab("off_card%d" % k, 0.085, 0.19, (x, -0.0168, z + 0.05), rot=(-4, 0, 0), part=part)
                if k == 2:
                    lab("off_card%d" % k, 0.085, 0.19, offset((x, -0.016, z + 0.05), (-4, 0, 0), (0, 0.0008, 0)), rot=(4, 0, 180), part=part)
                k += 1


def _key(at, tag, part, seed):
    x, y, z = at
    rng = np.random.default_rng(seed)
    sw = float(rng.uniform(-8, 8))
    ring(0.009, 0.0012, (x, y - 0.004, z - 0.008), M("Chrome"), seg=10, rseg=4, rot=(90, 0, 0), part=part)
    T.cyl(0.009, 0.002, (x, y - 0.004, z - 0.026), M("Brass" if seed % 3 else "Chrome"), seg=10, axis='y', bevel=0.0005, part=part)
    T.box((0.005, 0.002, 0.03), (x, y - 0.004, z - 0.048), M("Brass" if seed % 3 else "Chrome"), bevel=0.0005, rot=(0, sw * 0.3, 0), part=part)
    T.box((0.022, 0.003, 0.04), (x + 0.004, y - 0.008, z - 0.04), M(tag), bevel=0.003, rot=(0, sw, 0), part=part)
    T.box((0.016, 0.0005, 0.02), (x + 0.004, y - 0.0098, z - 0.042), M("Paper"), bevel=0, rot=(0, sw, 0), part=part)


@asset("key_cabinet", "office", "Key cabinet with tagged keys on hook rails", dims=(0.30, 0.085, 0.40), tol=0.1, wall=True, collider="box", budget=9000, maxmats=14,
       interact="door opens on the left hinge (part door, 120 deg); keys hang on two rails inside",
       notes="z = 0 is the bottom edge, mount at 1.30 m")
def key_cabinet():
    steel = M.paint("OfficeKeyCabGrey", (0.62, 0.63, 0.62))
    T.box((0.30, 0.004, 0.40), (0, -0.002, 0.20), steel, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.006, 0.07, 0.40), (sx * 0.147, -0.037, 0.20), steel, bevel=0.002)
    for z in (0.003, 0.397):
        T.box((0.288, 0.07, 0.006), (0, -0.037, z), steel, bevel=0.002)
    tags = ("PlasticRed", "PlasticBlue", "PlasticYellow", "PlasticGreen", "PlasticWhite", "PlasticOrange")
    n = 0
    for z in (0.33, 0.17):
        T.box((0.27, 0.006, 0.02), (0, -0.007, z), M("PaintWhite"), bevel=0.002)
        for i in range(6):
            x = -0.11 + i * 0.044
            T.tube([(x, -0.01, z), (x, -0.022, z - 0.004), (x, -0.024, z + 0.004)], 0.0015, (0, 0, 0), M("Chrome"), seg=4, smooth=2)
            if (i + n) % 5 != 3:
                _key((x, -0.018, z - 0.002), tags[(i * 2 + n) % 6], "main", 7 * i + n)
        n += 1
    p = "door"
    T.part(p, (-0.147, -0.074, 0), (0, 0, 1), angle=-120)
    T.box((0.30, 0.01, 0.40), (0, -0.078, 0.20), steel, bevel=0.003, part=p)
    T.frame((0.26, 0.36), 0.01, 0.002, (0, -0.0835, 0.20), steel, bevel=0.0008, part=p)
    lab("off_keys_label", 0.12, 0.03, (0, -0.0836, 0.32), part=p)
    T.cyl(0.011, 0.006, (0.115, -0.085, 0.20), M("Chrome"), seg=12, axis='y', bevel=0.0015, part=p)
    T.box((0.002, 0.003, 0.009), (0.115, -0.0885, 0.20), M("SteelDark"), bevel=0, part=p)
    for z in (0.08, 0.32):
        T.cyl(0.004, 0.04, (-0.149, -0.08, z), M("SteelDark"), seg=8, bevel=0.001, part=p)


@asset("first_aid_cabinet", "office", "First-aid wall cabinet", dims=(0.32, 0.125, 0.42), tol=0.1, wall=True, collider="box", budget=4000,
       interact="door opens on the left hinge (part door, 110 deg); shelves with dressings inside", notes="z = 0 is the bottom edge, mount at 1.35 m")
def first_aid_cabinet():
    white = M("PaintWhite")
    T.box((0.32, 0.004, 0.42), (0, -0.002, 0.21), white, bevel=0.001)
    for sx in (-1, 1):
        T.box((0.008, 0.105, 0.42), (sx * 0.156, -0.0545, 0.21), white, bevel=0.003)
    for z in (0.004, 0.416, 0.21):
        T.box((0.304, 0.105 if z != 0.21 else 0.09, 0.008 if z != 0.21 else 0.004), (0, -0.0545 if z != 0.21 else -0.05, z), white, bevel=0.002)
    for i, (x, z, c, s) in enumerate(((-0.09, 0.008, "PaintWhite", (0.10, 0.07, 0.12)), (0.03, 0.008, "PaintRed", (0.09, 0.06, 0.07)), (0.11, 0.008, "PlasticBlue", (0.045, 0.045, 0.14)),
                                      (-0.08, 0.212, "PaintGreen", (0.12, 0.07, 0.09)), (0.07, 0.212, "PaintWhite", (0.11, 0.06, 0.05)))):
        T.box(s, (x, -0.05, z + s[2] / 2), M(c), bevel=0.004)
    p = "door"
    T.part(p, (-0.156, -0.108, 0), (0, 0, 1), angle=-110)
    T.box((0.32, 0.014, 0.42), (0, -0.115, 0.21), white, bevel=0.005, part=p)
    lab("off_firstaid", 0.16, 0.16, (0, -0.1222, 0.235), part=p)
    lab("off_firstaid_txt", 0.16, 0.033, (0, -0.1222, 0.075), part=p)
    T.box((0.014, 0.012, 0.05), (0.14, -0.126, 0.21), M("Chrome"), bevel=0.004, part=p)
    for z in (0.08, 0.34):
        T.cyl(0.005, 0.045, (-0.159, -0.116, z), M("Chrome"), seg=8, bevel=0.001, part=p)


@asset("office_fuse_box", "office", "Electrical distribution board with breakers behind a smoked door", dims=(0.42, 0.125, 0.62), tol=0.1, wall=True, collider="box", budget=9000,
       interact="door opens on the right hinge (part door, 120 deg); breakers are levers (story: power cut)",
       notes="z = 0 is the bottom edge of the box (conduits rise above), mount at 1.20 m")
def fuse_box():
    white, dark = M("PaintWhite"), M("PlasticDark")
    T.box((0.42, 0.10, 0.58), (0, -0.05, 0.29), white, bevel=0.006)
    T.box((0.37, 0.004, 0.52), (0, -0.101, 0.29), M("PlasticLight"), bevel=0.002)
    rng = np.random.default_rng(5)
    for row, z in enumerate((0.43, 0.27)):
        T.box((0.33, 0.004, 0.058), (0, -0.103, z), dark, bevel=0.001)
        x = -0.155
        for k in range(14):
            if row == 0 and k < 2:                                                            # main switch + RCD, double width
                T.box((0.034, 0.016, 0.085), (x + 0.018, -0.108, z), M("PlasticWhite"), bevel=0.002)
                T.box((0.02, 0.012, 0.02), (x + 0.018, -0.118, z + (0.008 if k else 0.008)), M("PlasticRed" if k == 0 else "PlasticDark"), bevel=0.003)
                if k:
                    T.box((0.008, 0.004, 0.008), (x + 0.026, -0.117, z - 0.025), M("PlasticYellow"), bevel=0.001)
                x += 0.037
                continue
            if x > 0.15:
                break
            T.box((0.0165, 0.016, 0.085), (x + 0.009, -0.108, z), M("PlasticWhite"), bevel=0.0015)
            off = rng.random() < 0.15
            T.box((0.009, 0.012, 0.018), (x + 0.009, -0.118, z + (-0.008 if off else 0.008)), M("PlasticBlue" if (k + row) % 5 == 0 else "PlasticDark"), bevel=0.002)
            x += 0.0185
    lab("off_fuse_list", 0.30, 0.11, (0, -0.1035, 0.115))
    lab("off_fuse_warn", 0.05, 0.05, (-0.15, -0.1035, 0.52))
    for x in (-0.12, 0.0, 0.10):                                                              # conduits to the ceiling
        T.cyl(0.011, 0.045, (x, -0.035, 0.60), M("PlasticGrey"), seg=10, bevel=0.001)
        T.cyl(0.015, 0.012, (x, -0.035, 0.584), M("PlasticGrey"), seg=10, bevel=0.002)
    p = "door"
    T.part(p, (0.20, -0.106, 0), (0, 0, 1), angle=120)
    T.frame((0.40, 0.56), 0.028, 0.014, (0, -0.117, 0.29), white, bevel=0.004, part=p)
    T.box((0.35, 0.003, 0.51), (0, -0.119, 0.29), M("ClearSmoke"), bevel=0, part=p)
    T.box((0.012, 0.01, 0.05), (-0.185, -0.127, 0.29), M("PlasticGrey"), bevel=0.003, part=p)
    for z in (0.10, 0.48):
        T.cyl(0.005, 0.05, (0.203, -0.112, z), M("PlasticGrey"), seg=8, bevel=0.001, part=p)


# ================================================================================================ wall boards

@asset("noticeboard_cork", "office", "Cork noticeboard with rota, notices and a hand-written note", dims=(1.20, 0.035, 0.80), tol=0.1, wall=True, collider="box", budget=3000,
       interact="read the rota (Dienstplan, left) - Readable target", notes="z = 0 is the bottom edge, mount at 1.10 m")
def noticeboard_cork():
    cork = M.fabric("OfficeCork", (0.62, 0.45, 0.27), rough=0.95)
    T.box((1.17, 0.012, 0.77), (0, -0.006, 0.40), cork, bevel=0.001)
    T.frame((1.20, 0.80), 0.026, 0.022, (0, -0.011, 0.40), M("Aluminium"), bevel=0.003)
    for sx in (-1, 1):
        for sz in (-1, 1):
            T.box((0.03, 0.024, 0.03), (sx * 0.585, -0.012, 0.40 + sz * 0.385), M("PlasticGrey"), bevel=0.004)
    y = -0.0125
    sheet_wall("off_rota", 0.297, 0.42, (-0.39, y, 0.44), roll=-1.5, pin="PlasticRed")
    sheet_wall("off_notice_alk", 0.21, 0.297, (-0.07, y, 0.52), roll=2, pin="PlasticBlue")
    sheet_wall("off_notfall", 0.21, 0.297, (0.20, y, 0.50), roll=-1, pin="PlasticYellow")
    sheet_wall("off_memo", 0.21, 0.297, (0.44, y, 0.46), roll=3, pin="PlasticGreen")
    sheet_wall("off_note_hand", 0.15, 0.106, (-0.04, y - 0.001, 0.20), roll=-6, pin="PlasticRed")
    sheet_wall("off_postit", 0.076, 0.076, (0.26, y - 0.001, 0.22), roll=5)
    sheet_wall("off_postit", 0.076, 0.076, (0.51, y - 0.0012, 0.17), roll=-8)
    for k, (x, z, c) in enumerate(((0.36, 0.14, "PlasticBlue"), (0.40, 0.17, "PlasticYellow"), (-0.52, 0.10, "PlasticGreen"), (0.10, 0.12, "PlasticRed"))):
        T.cyl(0.0055, 0.006, (x, y - 0.004, z), M(c), seg=10, axis='y', bevel=0.0015, name="pin")


@asset("whiteboard", "office", "Whiteboard with marker tray, markers and eraser", dims=(1.20, 0.075, 0.91), tol=0.1, wall=True, collider="box", budget=3000,
       notes="z = 0 is the bottom edge of the tray, mount at 0.95 m")
def whiteboard():
    T.box((1.18, 0.012, 0.88), (0, -0.006, 0.46), M("PaintWhite"), bevel=0.001)
    lab("off_whiteboard", 1.15, 0.85, (0, -0.0125, 0.46), balance=True)
    T.frame((1.20, 0.90), 0.022, 0.02, (0, -0.01, 0.46), M("Aluminium"), bevel=0.003)
    for sx in (-1, 1):
        for sz in (-1, 1):
            T.box((0.026, 0.022, 0.026), (sx * 0.588, -0.011, 0.46 + sz * 0.438), M("PlasticGrey"), bevel=0.004)
    T.box((0.60, 0.06, 0.006), (0, -0.045, 0.003), M("Aluminium"), bevel=0.002)
    T.box((0.60, 0.006, 0.016), (0, -0.072, 0.008), M("Aluminium"), bevel=0.002)
    T.box((0.60, 0.006, 0.02), (0, -0.018, 0.012), M("Aluminium"), bevel=0.002)
    for i, c in enumerate(("PlasticBlue", "PlasticRed", "PlasticBlack", "PlasticGreen")):
        x = -0.20 + i * 0.075
        T.cyl(0.008, 0.11, (x, -0.045 + (i % 2) * 0.012, 0.014), M("PlasticWhite"), seg=8, axis='x', bevel=0.002, rot=(0, 0, (i - 1.5) * 5))
        T.cyl(0.0085, 0.03, (x + 0.055, -0.045 + (i % 2) * 0.012 + math.sin(math.radians((i - 1.5) * 5)) * 0.055, 0.014), M(c), seg=8, axis='x', bevel=0.002,
              rot=(0, 0, (i - 1.5) * 5))
    T.box((0.11, 0.045, 0.028), (0.20, -0.045, 0.02), M("PlasticBlue"), bevel=0.006)
    T.box((0.11, 0.045, 0.008), (0.20, -0.045, 0.009), M("FabricDark"), bevel=0.002)
    for k, (x, z, c) in enumerate(((-0.20, 0.84, "PlasticRed"), (0.52, 0.82, "PlasticBlue"), (0.45, 0.30, "PlasticGreen"))):
        T.cyl(0.012, 0.007, (x, -0.016, z), M(c), seg=12, axis='y', bevel=0.002)             # magnets
    sheet_wall("off_printout", 0.148, 0.21, (0.45, -0.0135, 0.21), roll=2)


@asset("office_calendar", "office", "Wall calendar (December) with a mountain photo", dims=(0.30, 0.012, 0.465), tol=0.15, wall=True, collider="none", budget=1500,
       notes="z = 0 is the bottom edge, mount at 1.30 m; the 8th is circled")
def calendar_wall():
    T.box((0.30, 0.004, 0.45), (0, -0.002, 0.225), M("Paper"), bevel=0.0005)
    lab("off_calendar", 0.30, 0.45, (0, -0.0045, 0.225), balance=True)
    T.box((0.30, 0.008, 0.012), (0, -0.004, 0.444), M("PlasticWhite"), bevel=0.002)
    for i in range(14):
        ring(0.005, 0.0008, (-0.13 + i * 0.02, -0.005, 0.447), M("Chrome"), seg=8, rseg=3, rot=(0, 90, 0))
    T.tube([(-0.02, -0.004, 0.45), (0, -0.003, 0.462), (0.02, -0.004, 0.45)], 0.001, (0, 0, 0), M("Chrome"), seg=4, smooth=3)
    T.cyl(0.003, 0.006, (0, -0.003, 0.462), M("SteelDark"), seg=6, axis='y', bevel=0.0005)


@asset("wall_clock_office", "office", "Round office wall clock", dims=(0.32, 0.045, 0.32), tol=0.1, wall=True, collider="none", budget=2500,
       interact="hands are parts (hand_hour, hand_minute, hand_second rotate about Y) so the game can show the shift time",
       notes="z = 0 is the bottom edge, mount at 2.20 m (above the door)")
def wall_clock_office():
    c = (0, 0, 0.16)
    T.lathe([(0, 0), (0.15, 0), (0.16, 0.008), (0.16, 0.036), (0.15, 0.042), (0.145, 0.03), (0, 0.03)], c, M("PlasticBlack"), seg=36, rot=(90, 0, 0))
    m, r = LP.use("off_clock_face")
    quad(0.204, 0.204, (0, -0.0305, 0.16), m, r)
    T.lathe([(0.102, 0.0296), (0.145, 0.0296), (0.145, 0.031), (0.102, 0.031)], c, M("PlasticWhite"), seg=36, rot=(90, 0, 0))
    for name, ln, w, ang, y, mat in (("hand_hour", 0.07, 0.009, -352, -0.033, "PlasticBlack"), ("hand_minute", 0.105, 0.006, -282, -0.035, "PlasticBlack"),
                                     ("hand_second", 0.115, 0.002, -130, -0.037, "PlasticRed")):
        T.part(name, (0, y, 0.16), (0, 1, 0), angle=360)
        ob = T.box((w, 0.0015, ln + 0.02), (0, y, 0.16 + ln / 2 - 0.01), M(mat), bevel=0.0005, part=name)
        T.move(ob, rot=(0, ang, 0), about=(0, y, 0.16))
    T.cyl(0.008, 0.01, (0, -0.036, 0.16), M("PlasticBlack"), seg=12, axis='y', bevel=0.002)
    T.lathe([(0, 0.046), (0.06, 0.045), (0.12, 0.042), (0.148, 0.038), (0.148, 0.0365), (0.12, 0.0405), (0, 0.0445)], c, M("GlassClear"), seg=36, rot=(90, 0, 0))


# ================================================================================================ coats

@asset("coat_hooks", "office", "Coat rail with a hi-vis vest and a work jacket", dims=(1.00, 0.17, 0.93), tol=0.12, wall=True, collider="box", budget=9000,
       notes="z = 0 is the lowest hem; the rail is at z = 0.84..0.93 - mount so that the rail sits at 1.70 m (z0 = 0.83 m above the floor)")
def coat_hooks():
    zr = 0.885
    T.box((1.00, 0.02, 0.09), (0, -0.01, zr), M("WoodOak"), bevel=0.004)
    for i in range(5):
        x = -0.40 + i * 0.20
        T.cyl(0.014, 0.008, (x, -0.024, zr), M("Chrome"), seg=12, axis='y', bevel=0.002)
        T.tube([(x, -0.024, zr), (x, -0.07, zr - 0.006), (x, -0.095, zr + 0.01), (x, -0.10, zr + 0.035)], 0.005, (0, 0, 0), M("Chrome"), seg=8)
        T.cyl(0.008, 0.008, (x, -0.10, zr + 0.038), M("Chrome"), seg=10, bevel=0.003)
    for x in (-0.46, 0.46):
        T.cyl(0.005, 0.003, (x, -0.0215, zr), M("Brass"), seg=8, axis='y', bevel=0.001)
    # hi-vis vest on hook 2
    hv = M.fabric("OfficeHiVis", (0.80, 0.88, 0.08))
    refl = M.paint("OfficeReflective", (0.78, 0.79, 0.80), rough=0.3, metal=0.5)
    x = -0.20
    v = T.box((0.44, 0.045, 0.62), (x, -0.085, 0.53), hv, bevel=0.018, seg=3)
    cut(v, T.cutter_box((0.13, 0.2, 0.13), (x, -0.085, 0.86), rot=(0, 45, 0)))
    for sx in (-1, 1):
        cut(v, T.cutter_cyl(0.085, 0.2, (x + sx * 0.25, -0.085, 0.73), axis='y', seg=14))
    for z in (0.33, 0.43):
        T.box((0.444, 0.049, 0.045), (x, -0.085, z), refl, bevel=0.002)
    for sx in (-1, 1):
        T.box((0.04, 0.049, 0.30), (x + sx * 0.115, -0.085, 0.60), refl, bevel=0.002)
    T.tube([(x, -0.10, zr + 0.01), (x, -0.09, 0.85)], 0.004, (0, 0, 0), hv, seg=5, smooth=0)
    # work jacket on hook 4
    jk = M.fabric("OfficeJacketNavy", (0.09, 0.12, 0.20))
    x = 0.20
    T.soft((0.50, 0.74, 0.085), (x, -0.085, 0.47), jk, puff=0.45, wrinkle=0.0025, seed=5, res=12, pinch=0.5, rot=(90, 0, 0))
    for sx in (-1, 1):
        T.soft((0.14, 0.64, 0.075), (x + sx * 0.265, -0.07, 0.47), jk, puff=0.6, wrinkle=0.002, seed=7 + sx, res=7, pinch=0.6, rot=(90, -sx * 7, 0))
        T.box((0.14, 0.03, 0.05), (x + sx * 0.30, -0.07, 0.165), M("FabricDark"), bevel=0.012, rot=(0, -sx * 7, 0))
    ring(0.07, 0.022, (x, -0.095, 0.845), jk, seg=14, rseg=7, rot=(-20, 0, 0))
    T.box((0.006, 0.006, 0.66), (x, -0.129, 0.47), M("SteelDark"), bevel=0.001)                  # zip
    T.box((0.10, 0.004, 0.035), (x + 0.12, -0.124, 0.60), M("PaintGreen"), bevel=0.001)          # name badge
    T.box((0.13, 0.006, 0.012), (x - 0.12, -0.122, 0.33), M("FabricDark"), bevel=0.002, rot=(0, 10, 0))   # pocket flap


# ================================================================================================ network, break corner, light

@asset("network_router_switch", "office", "Router and network switch with patch cables", dims=(0.38, 0.22, 0.20), tol=0.15, collider="box", budget=6000, maxmats=16,
       notes="stands on a shelf or the filing cabinet; LEDs emissive")
def network_router_switch():
    T.box((0.28, 0.16, 0.042), (0, 0.02, 0.026), M("PaintAnthracite"), bevel=0.003)                # switch
    feet((-0.12, 0.12), (-0.04, 0.08), h=0.005, r=0.008)
    cols = ("PlasticBlue", "PlasticYellow", "PlasticGrey", "PlasticRed")
    for i in range(8):
        x = -0.115 + i * 0.027
        T.box((0.016, 0.004, 0.013), (x, -0.0595, 0.024), M("ScreenOff"), bevel=0.0008)
        T.box((0.004, 0.002, 0.003), (x - 0.004, -0.0605, 0.038), M("LedGreen" if i % 3 else "LedAmber"), bevel=0)
        if i in (0, 1, 3, 4, 6):
            T.box((0.012, 0.014, 0.01), (x, -0.066, 0.024), M("ClearPlastic"), bevel=0.002)
            T.tube([(x, -0.07, 0.024), (x + 0.004, -0.10, 0.018), (x + 0.02 * (i - 3), -0.105, 0.006), (x + 0.03 * (i - 3) + 0.05, -0.07, 0.004), (0.15, 0.0 + i * 0.012, 0.004)],
                   0.0028, (0, 0, 0), M(cols[i % 4]), seg=5)
    T.box((0.004, 0.002, 0.003), (0.125, -0.0605, 0.03), M("LedGreen"), bevel=0)
    # router on top
    white = M("PlasticWhite")
    T.box((0.20, 0.13, 0.03), (-0.03, 0.025, 0.064), white, bevel=0.008, seg=3)
    lab("off_badge_net", 0.05, 0.0125, (-0.08, -0.0405, 0.064))
    for i in range(5):
        T.box((0.004, 0.002, 0.003), (-0.02 + i * 0.012, -0.0405, 0.064), M("LedGreen" if i != 3 else "LedBlue"), bevel=0)
    for sx in (-1, 1):
        T.cyl(0.006, 0.014, (-0.03 + sx * 0.08, 0.085, 0.07), M("PlasticDark"), seg=8, bevel=0.001)
        T.box((0.012, 0.007, 0.12), (-0.03 + sx * 0.08, 0.087, 0.136), M("PlasticDark"), bevel=0.003, rot=(0, sx * 8, 0))
    T.grille(0.12, 0.06, 7, (-0.03, 0.025, 0.0795), M("PlasticLight"), depth=0.002, rot=(-90, 0, 0), tilt=0)
    T.tube([(0.02, 0.09, 0.062), (0.05, 0.105, 0.03), (0.10, 0.10, 0.005)], 0.003, (0, 0, 0), M("Rubber"), seg=5)


@asset("fridge_mini", "office", "Staff mini fridge with a pink post-it", dims=(0.48, 0.54, 0.845), tol=0.08, collider="box", budget=6000, maxmats=16,
       interact="door opens on the right hinge (part door, 110 deg); shelves with staff food inside",
       notes="the top is a worktop for kettle_mug_set / microwave_staff")
def fridge_mini():
    white, liner = M("EnamelWhite"), M("PlasticWhite")
    W, H = 0.48, 0.80
    for sx in (-1, 1):
        T.box((0.03, 0.47, H), (sx * (W / 2 - 0.015), 0.035, 0.04 + H / 2), white, bevel=0.005)
    T.box((W - 0.06, 0.03, H), (0, 0.255, 0.04 + H / 2), white, bevel=0.003)
    T.box((W - 0.06, 0.47, 0.03), (0, 0.035, 0.055), white, bevel=0.003)
    T.box((W, 0.50, 0.03), (0, 0.02, 0.04 + H - 0.01), M("LaminateWhite"), bevel=0.006)
    feet((-0.19, 0.19), (-0.15, 0.22), h=0.04, r=0.018)
    T.box((W - 0.064, 0.44, 0.003), (0, 0.03, 0.072), liner, bevel=0)
    for z in (0.33, 0.56):
        T.box((W - 0.064, 0.36, 0.006), (0, 0.06, z), M("GlassClear"), bevel=0.001)
    T.box((W - 0.07, 0.12, 0.11), (0, 0.17, 0.75), liner, bevel=0.01)                            # freezer flap
    import products_lib as PL
    import catalog  # noqa
    for pid, x, y, z in (("yoghurt_cup", -0.12, -0.02, 0.336), ("yoghurt_cup", -0.04, -0.02, 0.336), ("milk_carton", 0.12, 0.05, 0.075), ("cola_can", -0.10, 0.0, 0.075),
                         ("sandwich_ham", 0.06, 0.0, 0.566), ("juice_carton", -0.13, 0.08, 0.075)):
        PL.put(pid, (x, y, z), seg=8)
    p = "door"
    T.part(p, (W / 2 - 0.012, -0.20, 0), (0, 0, 1), angle=110)
    T.box((W, 0.05, H - 0.035), (0, -0.228, 0.04 + (H - 0.035) / 2), white, bevel=0.012, seg=3, part=p)
    T.frame((W - 0.03, H - 0.07), 0.02, 0.008, (0, -0.2, 0.04 + (H - 0.035) / 2), M("RubberGrey"), bevel=0.002, part=p)
    T.box((0.03, 0.03, 0.26), (-W / 2 + 0.045, -0.262, 0.62), M("PlasticLight"), bevel=0.01, seg=3, part=p)
    lab("off_badge_fridge", 0.08, 0.02, (0.13, -0.2535, 0.76), part=p)
    T.box((0.076, 0.0006, 0.076), (0.04, -0.2536, 0.52), M("Paper"), bevel=0, rot=(0, 4, 0), part=p)
    lab("off_postit", 0.076, 0.076, (0.04, -0.2542, 0.52), rot=(0, 4, 0), part=p)
    T.cyl(0.014, 0.004, (-0.10, -0.2545, 0.40), M("PlasticRed"), seg=12, axis='y', bevel=0.001, part=p)     # magnet
    for z in (0.06, 0.80):
        T.cyl(0.01, 0.025, (W / 2 - 0.012, -0.215, z), M("PlasticWhite"), seg=8, bevel=0.002, part=p)


@asset("kettle_mug_set", "office", "Break-corner tray: electric kettle, mugs, instant coffee and sugar", dims=(0.42, 0.29, 0.25), tol=0.12, collider="box", budget=8000,
       maxmats=16, notes="stands on fridge_mini or a shelf; the yellow RIGI mug is the player's (story: turns up at work)")
def kettle_mug_set():
    T.box((0.42, 0.28, 0.006), (0, 0, 0.003), M("PlasticDark"), bevel=0.002)
    T.frame((0.42, 0.28), 0.008, 0.016, (0, 0, 0.01), M("PlasticDark"), bevel=0.003, rot=(90, 0, 0))
    # kettle on its base
    kx, ky = -0.12, 0.03
    T.cyl(0.075, 0.018, (kx, ky, 0.015), M("PlasticBlack"), seg=20, bevel=0.004)
    T.lathe([(0, 0.024), (0.07, 0.024), (0.074, 0.03), (0.07, 0.12), (0.058, 0.20), (0.054, 0.205), (0, 0.205)], (kx, ky, 0), M("SteelBrushed"), seg=24)
    T.lathe([(0, 0.205), (0.052, 0.205), (0.05, 0.215), (0.02, 0.222), (0, 0.222)], (kx, ky, 0), M("PlasticBlack"), seg=20)
    T.cyl(0.012, 0.016, (kx, ky, 0.23), M("PlasticBlack"), seg=10, bevel=0.004)
    T.tube([(kx + 0.05, ky, 0.195), (kx + 0.10, ky, 0.19), (kx + 0.115, ky, 0.14), (kx + 0.10, ky, 0.07), (kx + 0.07, ky, 0.05)], 0.011, (0, 0, 0), M("PlasticBlack"), seg=8)
    T.extrude([(0, 0), (0.035, 0.012), (0.035, 0.02), (0, 0.03)], 0.03, (kx - 0.052, ky, 0.172), M("SteelBrushed"), bevel=0.002, rot=(0, 0, 180))
    T.box((0.008, 0.004, 0.05), (kx - 0.068, ky - 0.02, 0.11), M("Water"), bevel=0.001, rot=(0, 0, 30))
    T.box((0.012, 0.008, 0.012), (kx + 0.085, ky, 0.045), M("LedBlue"), bevel=0.003)
    T.tube([(kx, ky + 0.07, 0.012), (kx + 0.02, ky + 0.11, 0.01), (kx + 0.10, ky + 0.125, 0.012), (0.18, ky + 0.105, 0.012)], 0.003, (0, 0, 0), M("Rubber"), seg=5)
    # mugs
    mug((0.03, -0.06, 0.006), M.gloss("OfficeMugYellow", (0.86, 0.70, 0.18), rough=0.15), logo="off_mug_logo", yaw=20)
    mug((0.12, -0.07, 0.006), M("Ceramic"), yaw=-30)
    mug((0.035, 0.05, 0.006), M.gloss("OfficeMugBlue", (0.12, 0.22, 0.42), rough=0.15), yaw=160)
    T.cyl(0.0335, 0.002, (0.12, -0.07, 0.075), M.gloss("OfficeCoffee", (0.10, 0.05, 0.02), rough=0.1), seg=14, bevel=0)
    import products_lib as PL
    import catalog  # noqa
    PL.put("instant_coffee_jar", (0.15, 0.06, 0.006), seg=10)
    # sugar tin with spoon
    T.box((0.07, 0.045, 0.05), (0.115, 0.0, 0.031), M("PaperBrown"), bevel=0.004, rot=(0, 0, -12))     # sugar sachet box
    T.box((0.066, 0.041, 0.004), (0.115, 0.0, 0.056), M("Paper"), bevel=0.001, rot=(0, 0, -12))
    T.tube([(-0.02, -0.11, 0.009), (0.04, -0.118, 0.009)], 0.002, (0, 0, 0), M("Chrome"), seg=5, smooth=0)
    T.lathe([(0, 0), (0.011, 0.002), (0.012, 0.004), (0, 0.003)], (0.05, -0.119, 0.007), M("Chrome"), seg=8, scale=(1.4, 1, 1))


@asset("microwave_staff", "office", "Staff microwave oven", dims=(0.46, 0.36, 0.27), tol=0.1, collider="box", budget=5000,
       interact="door opens on the left hinge (part door, 100 deg)", notes="stands on fridge_mini")
def microwave_staff():
    body = M.paint("OfficeMicrowaveSilver", (0.56, 0.57, 0.58), rough=0.35)
    T.box((0.46, 0.33, 0.255), (0, 0.015, 0.1375), body, bevel=0.006)
    feet((-0.19, 0.19), (-0.11, 0.14), h=0.01, r=0.014)
    T.box((0.115, 0.012, 0.25), (0.17, -0.156, 0.1375), M("PlasticBlack"), bevel=0.003)
    lab("off_mw_lcd", 0.075, 0.027, (0.17, -0.1625, 0.225))
    for i in range(2):
        T.cyl(0.021, 0.016, (0.17, -0.17, 0.16 - i * 0.07), M("Chrome"), seg=16, axis='y', bevel=0.004)
        T.box((0.004, 0.004, 0.02), (0.17, -0.179, 0.168 - i * 0.07), M("PlasticBlack"), bevel=0.001, rot=(0, 30 * i, 0))
    T.box((0.07, 0.008, 0.022), (0.17, -0.163, 0.035), M("PlasticDark"), bevel=0.004)
    for sx in (-1, 1):
        T.grille(0.10, 0.12, 8, (sx * 0.2305, 0.06, 0.15), M("PlasticDark"), depth=0.003, rot=(0, 0, sx * 90))
    # cavity suggested behind the window
    T.box((0.30, 0.004, 0.19), (-0.06, -0.148, 0.1375), M("ScreenOff"), bevel=0)
    T.cyl(0.11, 0.004, (-0.06, -0.02, 0.03), M("GlassClear"), seg=20, bevel=0.001)
    p = "door"
    T.part(p, (-0.225, -0.152, 0), (0, 0, 1), angle=-100)
    T.frame((0.335, 0.25), 0.04, 0.016, (-0.06, -0.158, 0.1375), M("PlasticBlack"), bevel=0.004, part=p)
    T.box((0.26, 0.006, 0.175), (-0.06, -0.160, 0.1375), M("GlassDark"), bevel=0, part=p)
    T.box((0.014, 0.022, 0.20), (0.09, -0.176, 0.1375), M("Chrome"), bevel=0.006, part=p)
    T.tube([(0.06, 0.18, 0.06), (0.08, 0.2, 0.03), (0.12, 0.195, 0.005)], 0.004, (0, 0, 0), M("Rubber"), seg=6)


@asset("ceiling_light_office", "office", "Surface-mounted twin-tube office luminaire with louvre", dims=(1.26, 0.30, 0.085), tol=0.1, hang=True, collider="none", budget=5000,
       interact="light source: two emissive tubes (flicker / power cut)", notes="ceiling at z = 0; replaces LuminaireMesh(…, 2) 'OfficeTube'")
def ceiling_light_office():
    white = M("PaintWhite")
    T.box((1.26, 0.30, 0.012), (0, 0, -0.006), white, bevel=0.002)
    for sy in (-1, 1):
        T.box((1.26, 0.012, 0.072), (0, sy * 0.144, -0.046), white, bevel=0.003)
    for sx in (-1, 1):
        T.box((0.012, 0.28, 0.072), (sx * 0.624, 0, -0.046), white, bevel=0.003)
    T.box((1.22, 0.05, 0.03), (0, 0, -0.026), white, bevel=0.004)
    for sy in (-1, 1):
        T.cyl(0.013, 1.16, (0, sy * 0.075, -0.045), M("LightCool"), seg=10, axis='x', bevel=0.002)
        for sx in (-1, 1):
            T.box((0.02, 0.035, 0.04), (sx * 0.595, sy * 0.075, -0.034), M("PlasticWhite"), bevel=0.003)
        T.box((1.20, 0.07, 0.003), (0, sy * 0.075, -0.0135), M("Aluminium"), bevel=0)            # reflector
    alu = M("Aluminium")
    for i in range(13):
        T.box((0.003, 0.276, 0.03), (-0.54 + i * 0.09, 0, -0.068), alu, bevel=0)
    T.box((1.236, 0.003, 0.03), (0, 0, -0.068), alu, bevel=0)
