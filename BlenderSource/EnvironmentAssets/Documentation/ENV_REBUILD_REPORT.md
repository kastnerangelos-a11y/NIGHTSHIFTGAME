# NIGHT SHIFT – Abschlussbericht Umgebungs-Neubau (Blender → Unity)

Stand: 14.12.2026. Alle Zahlen stammen aus den Build-Logs und automatischen Tests. **Das Spiel wurde nicht von Hand durchgespielt.** Alle Prüfungen liefen automatisiert.

## 1. Was gebaut wurde

| | Anzahl |
|---|---|
| Assets in der Bibliothek (Blender-Build `--all`: 518 ok, 0 mit Problemen) | **518** |
| davon Nicht-Produkt-Modelle (Möbel, Geräte, Deko, Architektur, Aussenbereich) | 383 |
| davon eigenständig, wenn man Varianten zusammenfasst (`_stocked`, `_night`, `_2`, Türbreiten, Poster a/b/c, doppelt benannte Büro-/WC-Kopien) | **≈ 360** |
| Produkte | 135 = 79 Produkte + 56 Varianten (Geschmack/Farbe/Grösse) |
| davon eigenständige Verpackungsformen | ≈ 65 |

Ehrliche Zählung der wirklich unterschiedlichen Modelle: **etwa 425**. Das Ziel von 200 ist damit ohne Umfärbungen erreicht.

**Entfernt:** 12 Produkt-Aliase. Das waren doppelte Exporte desselben Modells unter einem zweiten Namen. Der Shop-Code nutzt jetzt die echten IDs, und der Generator erzeugt die Aliase nicht mehr.

**Quelle:** Alles ist selbst in Blender per Python erzeugt, unter `BlenderSource/EnvironmentAssets/Python/`.
- Keine fremden Modelle, Texturen oder Marken.
- Alle Markennamen sind erfunden.
- Lizenz: eigenes Werk des Projekts.

**Polygone:**
- Summe LOD0 etwa 1,7 Mio. Dreiecke über alle Assets, LOD1 etwa 0,55 Mio.
- Median pro Asset etwa 2 000 Dreiecke.
- Schwerste Assets: `fridge_double_stocked` 41 k, `gondola_shelf_stocked` 33 k, `fridge_upright_stocked` 29 k.
- Jedes Asset hat LOD0 und LOD1 und einen Kollider.
- Das vollständige Register steht in `Assets/_Project/Art/Models/Env/registry.json` (Masse, Dreiecke, Materialien, Teile, Kollider).

**Ausnahmen beim Materiallimit:** `fridge_freezer_flat` hat 28 und `fridge_mini` 16 Materialien. Das Limit von 24 bzw. 12 wurde dort bewusst angehoben, weil das Atlas-Packing sonst nicht reicht.

## 2. In Unity ersetzt (Generatoren, nicht von Hand)

Alle Szenen entstehen weiterhin aus den Builder-Skripten. Ein Neuaufbau holt also keine alten Modelle zurück.

**Wohnung**
- Dateien: `ApartmentPropsEnv.cs` (Küche, Bad) und `ApartmentPropsLiving.cs` (Wohn-/Schlafraum, Eingang).
- Bedienbar bleiben: Bett/Schlafen, Wecker, Fernseher, PC mit Posteingang, Schlüssel in der Schale (BelongingPickup), Kühlschrank und Gefrierfach zum Öffnen mit Essen zum Mitnehmen, Kleiderschrank, eigener Becher (FamiliarityProp), Schuhe (FamiliarityProp), Sessel (FamiliarityProp), Gegensprechanlage, Sicherungskasten, Kalender.

**Shop**
- Dateien: `VillageShopEnv.cs` und `VillageShopEnv2.cs`.
- Umgebaut: Kühlschrankwand, Gondeln mit Nachfüll-Lücken, Wandregale, Theke, Kasse (CashRegister mit Modell-Schublade), Tabakwand, Kaffeestation (CoffeeMachine), Zeitungsständer (Zeitungstext), Tiefkühltruhe und Lager (Nachfüllkisten, Kaffeebohnen, Notausgang mit ExitDoorExamine).

**Hinterräume** (`VillageBackOfHouseEnv.cs`)
- Korridor, WC, Putzecke mit tragbarem Mopp und Büro.
- Im Büro: CCTV-Wand mit Live-Bild, Büro-PC, Stempeluhr, Spinde, Übergabenotiz, Aktenschrank und Minikühlschrank zum Öffnen.

**Aussenbereich** (`VillageGasStation.cs`, `VillageModels.cs`)
- Zapfsäulen auf Inseln mit Pollern. Die PumpDisplay-Texte laufen im Anzeigefeld.
- Dachstützen, Downlights, Abfall-Einheiten (TrashBin), Container (TrashContainer öffnet den Modelldeckel), Eistruhe, Brennholz, Gasflaschen, Luft/Wasser, Staubsauger, Zeitungsbox und Preistafel.

**Entwickler-Galerie**
- Szene: `Assets/_Project/Scenes/Dev/EnvGallery.unity`. Sie ist nicht im Spiel-Build.
- Bilder: 51 Stück mit allen 518 Assets in `C:\Users\angel\Nigthshift\Screenshots\EnvGallery`.

## 3. Tests (alle automatisiert)

| Test | Ergebnis |
|---|---|
| Platzierung/Kollision `EnvChecks.Run` (schwebend > 3 cm, Durchdringung > 3 cm, Shop-Wege auf dem Laufzeit-NavMesh, Weg zur Kasse frei) | **0 Probleme** in Wohnung (95 Assets) und Dorf. Alle 8 Kundenwege begehbar, Kassenzugang frei. Bericht: `Documentation/PLACEMENT_REPORT.md` |
| Smoke-Test (`-nsSmokeTest`, Windows-Build) | **PASS** (Nachfüllen 4/4, Horror-Ereignisse, Speichern/Laden, Heimweg) |
| Welttest (`-nsWorldTest`) | **PASS**, 0 FAIL. Kein Regen in Wohnung, Verkaufsraum, Kasse, Lager, Korridor, WC und Büro. Kunden ohne Wand-/Regalkollision |
| Unabhängige Platzierungsprüfung | `EnvChecks` ist ein eigener Physik-Test, getrennt vom Generator |

**Hinweis Welttest:** 4 NavMesh-Fehlschläge (PathPartial), alle wurden aufgefangen:
- 2× Sandra an der abgeschlossenen Bürotür. Das ist so gewollt.
- 2× Kunde „Baker“ an einer Stelle im Shop. Das sollte noch untersucht werden.

## 4. Leistung (Smoke-Test, 1920×1080, gleiche Maschine)

| Ort | vorher | nachher |
|---|---|---|
| Wohnung | 165 fps | 165 fps |
| Dorf | 142 fps | 153 fps |
| Shop | 165 fps | **131 fps** |

Der Shop ist langsamer geworden. Hauptursache sind die zusammengeführten Regalwaren: etwa 0,64 Mio. Dreiecke in den Kühlschränken und 0,66 Mio. in den Gondeln, schon auf 2 Reihen Tiefe begrenzt. Möglicher nächster Schritt wäre ein gröberes LOD für die Ware oder Culling pro Regal.

Der „Vorher“-Build stammt vom 07.12. und enthält auch andere Änderungen. Die Messung ist deshalb nur ein grober Vergleich.

## 5. Screenshots

- Vorher: `Screenshots\EnvBefore`
- Nachher: `Screenshots\EnvAfter`
- Vergleiche neutral und nachts: `Screenshots\EnvCompare` (Wohnung, Shop, Räume, Vorplatz)

## 6. Was noch nicht ersetzt ist / bekannte Schwächen

- **Türblätter, Leuchten und Saloon-Tür im Shop** (`VillageBackOfHouse.cs`) sind weiterhin Code-Modelle. Das Horror-Rig sucht die Leuchten über ihre Namen, deshalb wurden sie bewusst nicht angefasst.
- **Wohnungs-Rohbau** (Türen, Heizkörper, Fenster, Deckenleuchte) ist noch Code-Geometrie. Die Architektur-Assets dafür existieren bereits.
- **Weitere Code-Reste:** der Roller (`VillageScooter`, Fahrzeug, ausserhalb des Auftrags), die alte Kaffeemaschinen-Funktion `BuildCoffeeMachine` (nicht mehr aufgerufen) sowie Story-Zettel und Strickjacke als einfache Boxen.
- **Schwächen in der Modell-Qualität (Agentenprüfung und eigene Sichtung):**
  - Jacken an Haken und Bademantel wirken steif, der Kleiderhaufen ist flach.
  - Einfache Kartonprodukte; Salami-Etiketten teils verdeckt; Pappbecher sehen fast gleich aus.
  - Zapfsäulen sind mit 22 k Dreiecken schwer und haben statische Schläuche.
  - Deckenelemente wurden kaum von unten geprüft.
  - WC-Treteimer mit zu starker Riffelung.
- **Pumpen-LCD:** Die Pumpenanzeige zeigt den Text in einem hellen Feld über dem gedruckten Display. Aus der Nähe nicht von Hand geprüft.
- **CCTV-Wand:** Nur der obere linke Monitor zeigt das Live-Bild, die anderen drei zeigen gedruckte Standbilder.

## 7. Build

`C:\Users\angel\Nigthshift\Builds\Windows\NightShift.exe` (Build erfolgreich, 0 Fehler, 1347 MB). Alle Schritte sind auf GitHub committet und gepusht.
