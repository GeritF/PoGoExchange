# Design

Entscheidungen, Farben und Masse der Oberflaeche. Gewaehlt ist der Farbstil
**Neutral**. Der Farbstil **Farbig** ist hier vollstaendig mit festgehalten,
damit ein spaeterer Wechsel ohne neue Entwuerfe moeglich ist.

Zum Anschauen und Herumzeigen: `design/entwuerfe.html` im Browser oeffnen. Die
Datei zeigt alle Seiten in beiden Farbstilen, hell und dunkel. Sie gehoert nicht
zur App.

Stand 2026-12-26: Farben, Buttons, Eingabefelder und Haken sind umgesetzt
(`Stile/Farben.axaml`, `Stile/Formen.axaml` im Hauptprojekt), ebenso die
Kacheln der Hauptseite (`Views/HauptseiteView.axaml`), die Seite "Systemdaten"
und die Karten der Tauschlisten (`Views/ListenTabView.axaml`). Marken und Balken
zeichnen sich selbst (`Views/MarkenZeile.cs`, `Views/Fortschrittsbalken.cs`),
damit eine Karte aus moeglichst wenigen Elementen besteht. Die Seiten zum
Bearbeiten und "Entwickeln" zeigen oben dieselbe Karte einzeln
(`Views/EintragKarte.axaml`); wo ein Pokemon oder eine Form gewaehlt wird, steht
jedes Ziel auf einer eigenen Karte (`ListBox` mit `Classes="auswahl"`).

Alle Schriftgroessen stehen als Konstanten in `Views/Schriftgroessen.cs`. Seiten
verwenden keine festen Zahlen; `test/Pruefung_Format.sh` meldet Verstoesse.
Gruppenueberschriften bekommen `Classes="gruppe"`, zurueckhaltender Text
`Classes="leise"`.

## Entscheidungen (Gerit, 2026-12-26)

| Thema               | Entscheidung                                                 |
|---------------------|--------------------------------------------------------------|
| Farbstil            | Neutral; Farbig bleibt als Alternative dokumentiert          |
| Hell/Dunkel         | Waehlbar: System (Vorgabe beim ersten Start), Hell, Dunkel   |
| Hauptseite          | Vier gleich grosse Kacheln, keine hervorgehoben              |
| Reihenfolge         | Oben Tauschlisten, Import/Export; unten Verwaltung, Systemdaten |
| App-Symbol          | Auf der Kachel "Import/Export" (Text-Export ist am wichtigsten) |
| Systemdaten         | Eigene Seite, getrennt von der Verwaltung                    |
| Reiter Tauschlisten | Alle drei nebeneinander, Schrift noetigenfalls kleiner       |
| Suchfeld und Region | Untereinander, nicht nebeneinander                           |
| Erledigte           | Button "Erledigte anzeigen" und Hinweistext daneben bleiben  |
| Listen              | Eine eigene Karte je Pokemon, keine zusammenhaengende Liste  |
| Fortschritt         | Balken, keine Baelle                                         |
| Eingabefelder       | Leicht abgerundete Ecken, keine Halbkreise an den Seiten     |
| Haken, Plus, Minus  | Eckig mit leicht runden Ecken, keine Kreise                  |
| Zeile bearbeiten    | Ruhiger Stil mit flachen Buttons                             |

Seite "Systemdaten": oben "Systeminformationen" mit "Kopieren" direkt ueber dem
Text, darunter ein eigener Abschnitt "Diagnoseprotokoll" (nur Debug), spaeter
evtl. die Versionsnummer.

Es gilt weiter "Performance vor Schoen": keine Schatten, keine Farbverlaeufe,
kein Komponentenpaket. Die Karten der Tauschlisten kommen zuletzt und werden auf
dem S10 vorher und nachher gemessen. Reicht die Leistung nicht, werden zuerst
Marken und Balken vereinfacht.

## Farben

Die Rolle beschreibt den Zweck. In der App steht jede Rolle genau einmal in
`Stile/Farben.axaml`, je mit einem Wert fuer Hell und Dunkel; die Seiten
verwenden nur die Rollen (z.B. `{DynamicResource FehlerBrush}`), nie feste
Farben.

### Neutral (gewaehlt)

| Rolle                              | Hell      | Dunkel    |
|------------------------------------|-----------|-----------|
| Hintergrund der Seite              | `#F4F6F9` | `#11161F` |
| Kopfzeile, Flaeche                 | `#F4F6F9` | `#11161F` |
| Kopfzeile, Text                    | `#1B2638` | `#E8ECF3` |
| Kopfzeile, Linie unten             | `#D3DAE4` | `#354156` |
| Karte, Button, Eingabefeld         | `#FFFFFF` | `#1C2431` |
| Rand, Trennlinie, Balken leer      | `#D3DAE4` | `#354156` |
| Untere Kante der Kacheln           | `#C3CCD8` | `#0A0E15` |
| Text                               | `#1B2638` | `#E8ECF3` |
| Text, zurueckhaltend               | `#566277` | `#A3AEC0` |
| Hauptfarbe (Hauptbutton, Haken an) | `#1B7568` | `#4FC3B0` |
| Text auf der Hauptfarbe            | `#FFFFFF` | `#0F1A24` |
| Marke, Flaeche                     | `#E3F2EF` | `#1D3B3B` |
| Marke, Text                        | `#155E53` | `#8CE0D2` |

Die Linie unter der Kopfzeile ist 1 Einheit dick.

### Farbig (Alternative)

| Rolle                              | Hell      | Dunkel    |
|------------------------------------|-----------|-----------|
| Hintergrund der Seite              | `#E6F5F2` | `#17213A` |
| Kopfzeile, Flaeche                 | `#22304A` | `#0F172B` |
| Kopfzeile, Text                    | `#FFFFFF` | `#FFFFFF` |
| Kopfzeile, Linie unten             | `#FFB84D` | `#FFB84D` |
| Karte, Button, Eingabefeld         | `#FFFFFF` | `#24345A` |
| Rand, Trennlinie, Balken leer      | `#BCDCD6` | `#40547F` |
| Untere Kante der Kacheln           | `#A5D2C9` | `#0F172B` |
| Text                               | `#1B2638` | `#E8ECF3` |
| Text, zurueckhaltend               | `#566277` | `#B3BFD8` |
| Hauptfarbe (Hauptbutton, Haken an) | `#1B7568` | `#4FC3B0` |
| Text auf der Hauptfarbe            | `#FFFFFF` | `#0F1A24` |
| Marke, Flaeche                     | `#FFE7C2` | `#FFB84D` |
| Marke, Text                        | `#633A00` | `#3B2300` |

Die Linie unter der Kopfzeile ist 4 Einheiten dick.

### Meldungen (beide Farbstile)

In den Entwuerfen nicht zu sehen. Ersetzen die frueheren festen Farben `Red`,
`Green` und `DarkOrange`, die im dunklen Thema schlecht lesbar sein koennen.

| Rolle                  | Hell      | Dunkel    |
|------------------------|-----------|-----------|
| Fehler, Loeschfrage    | `#B3261E` | `#FF8A80` |
| Rueckmeldung, Erfolg   | `#1B6E3C` | `#7DDC9A` |
| Hinweis, Warnung       | `#9A5600` | `#FFB84D` |

## Formen und Masse (beide Farbstile)

Angaben in Avalonia-Einheiten; das S10 ist 360 Einheiten breit.

| Element                 | Werte                                                    |
|-------------------------|----------------------------------------------------------|
| Seitenrand, Abstand     | 14 seitlich, 12 oben; 10 zwischen den Elementen          |
| Ueberschrift der Seite  | Schrift 20, fett, zentriert                              |
| Gruppenueberschrift     | Schrift 16, fett (Region, "Merkmale", "Anzahl")          |
| Text                    | Schrift 15; zurueckhaltender Text 13                     |
| Kachel                  | Hoehe 158, Ecken 20, Rand 1, Kante unten 5, Abstand 12   |
| Kachel, Inhalt          | Symbol 72, darunter Schrift 17 fett, zentriert           |
| Button                  | Hoehe mind. 44, Ecken 10, Rand 1, Schrift 15 halbfett    |
| Kleiner Button          | Hoehe 38, Schrift 13,5 ("erhalten", "Erledigte anzeigen")|
| Hauptbutton             | Flaeche in der Hauptfarbe ("+ Neu", "Erhalten", "Speichern") |
| Eingabefeld, Auswahl    | Hoehe mind. 42, Ecken 10, Rand 1                         |
| Reiter                  | Schrift 15 halbfett; aktiv: Hauptfarbe, Linie unten 3    |
| Karte je Pokemon        | Ecken 14, Rand 1, Innenabstand 9 oben/unten, 12 seitlich |
| Karte, einzeln          | wie oben, Name in Schrift 17 ("Zeile bearbeiten")        |
| Karte in der Auswahl    | wie oben, Innenabstand 10 oben/unten; gewaehlt: Flaeche der Marke, Rand in der Hauptfarbe |
| Marke                   | Schrift 12 halbfett, Ecken 6, Innenabstand 1 und 7       |
| Balken                  | Hoehe 5, Ecken 3                                         |
| Haken                   | 20 x 20 (vom Thema vorgegeben), Ecken 6, Rand 2          |
| Plus und Minus          | 44 x 44, sonst wie Button                                |

Symbole der Kacheln: einfache Linien (Dicke 1,8 bei 24 Einheiten) in der
Hauptfarbe. Die Pfaddaten stehen am Anfang des Skriptteils in
`design/entwuerfe.html` (Liste, Regler, Info). Das App-Symbol behaelt seine
eigenen Farben, siehe `APP_SYMBOL.md`.

## Wechsel auf "Farbig"

Aufbau und Formen sind in beiden Farbstilen gleich. Zu aendern sind nur, beides
in `Stile/Farben.axaml`:

1. die Farbwerte der Rollen, Hell und Dunkel (Tabelle "Farbig")
2. die Dicke der Linie unter der Kopfzeile (`KopfLinieStaerke`, 4 statt 1)

Danach die Entscheidung oben in der Tabelle anpassen und alle Seiten in Hell und
Dunkel ansehen.

## Verworfen (erste Runde)

Zuerst gab es zwei staerker verschiedene Stile. Aus beiden ist der heutige
Entwurf entstanden:

- **A, ruhig:** Hauptseite als zusammenhaengende Liste mit kurzen Erklaerungen
  unter den Namen, Listen ebenfalls zusammenhaengend, flache Buttons.
- **B, verspielt:** "Tauschlisten" als grosse tuerkise Kachel mit App-Symbol, die
  anderen klein darunter. Alle Buttons mit Ecken 16 und dicker Kante unten (4),
  Eingabefelder als Halbkreis, runde Haken, runde Plus- und Minus-Buttons,
  Reiter als orange Flaeche, Fortschritt als Baelle (bis 5 gesuchte).
  Hauptbutton in Hell und Dunkel `#4FC3B0` mit Text `#17233A` und Kante
  `#2F9786` (hell) bzw. `#2A8678` (dunkel); zweite Buttonfarbe `#FFB84D` mit
  Kante `#D38A1C` bzw. `#B87512`.

Gruende: Die grosse Kachel "Tauschlisten" betont das Falsche, wichtiger ist der
Export als Text. Balken, eckige Haken und flache Felder gefielen besser, ebenso
die einzelnen Karten und die Kacheln aus B.
