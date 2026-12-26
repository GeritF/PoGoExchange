# PoGoExchange - Entwicklungsstand und Uebergabe

Diese Datei haelt fest, wo die Entwicklung steht, welche Regeln gelten und
was noch zu tun ist. Sie richtet sich an Gerit und an eine KI, die die
Entwicklung in einem neuen Chat fortsetzt. Was das Programm tut und warum,
steht in der `README.md`; diese Datei wiederholt das nicht, sondern verweist
darauf.

Stand: 2026-12-25, 562 Tests gruen (Debug).

## Inhalt

1. Neuen Chat starten
2. Aktueller Stand
3. Verworfene Entscheidungen
4. Code-Konventionen
5. Arbeitsweise (Anweisungen fuer die KI)
6. Stolpersteine und Erfahrungen
7. Umgebung und Werkzeuge
8. Glossar
9. ToDo-Liste

---

## 1. Neuen Chat starten

1. Aktuellen Stand als Archiv erzeugen (nur committete Dateien):

   ```bash
   cd ~/DEV/3_PoGoExchange
   git archive --format=zip -o ~/PoGoExchange.zip HEAD
   ```

2. Im neuen Chat das Archiv hochladen und etwa so beginnen:

   Hinweis: `git archive HEAD` enthaelt nur Committetes. Fuer den aktuellen
   Arbeitsstand stattdessen:

   ```bash
   cd ~/DEV/3_PoGoExchange
   rm -f ~/PoGoExchange_arbeitsstand.zip
   git ls-files -co --exclude-standard | zip -q ~/PoGoExchange_arbeitsstand.zip -@
   ```

   > Wir entwickeln PoGoExchange weiter. Lies bitte zuerst `ENTWICKLUNG.md`
   > und `README.md` aus dem Archiv und halte dich an die dort beschriebene
   > Arbeitsweise. Danach machen wir mit [naechster Schritt] weiter.

3. Die KI soll Code-Aenderungen immer am Stand aus dem Archiv ausrichten,
   nicht an Annahmen.

## 2. Aktueller Stand

### Phasen

| Phase | Inhalt                                   | Stand                          |
|-------|------------------------------------------|--------------------------------|
| 1     | Grundlagen, Toolchain, Projektaufbau     | fertig                         |
| 2     | Fachlogik (Services, Tests)              | fertig                         |
| 3     | Oberflaeche                              | fertig (siehe Bauschritte)     |
| 4     | Daten und Plattformen                    | weitgehend (Nutzdaten, Export) |
| 5     | Abgleich zwischen Geraeten (WLAN)        | zurueckgestellt                |
| 6     | Windows-Build, Verteilung                | Build geht, Verteilung offen   |

### Bauschritte der Oberflaeche (Phase 3)

| Schritt | Inhalt                                                      | Stand      |
|---------|-------------------------------------------------------------|------------|
| 1       | Geruest: Hauptseite, Navigation, Listen, Verwaltung         | fertig     |
| 2       | "Suche ich": Neu, Bearbeiten, Anzahl, Loeschen              | fertig     |
| 3       | "Habe ich" und "Habe ich ueber", Erhalten, Entwickeln       | fertig     |
| 4       | Import/Export: eigene Tauschliste, fremde Liste abgleichen  | fertig     |
| 5       | "+ Mehrere" (Sammel-Suche), Sicherungen mit Wiederherstellen | fertig     |
| 6       | Formverwaltung (eigene Formen)                              | fertig     |

### Bauschritt 4 (umgesetzt)

- Seite "Import/Export" mit den Registerkarten "Meine Liste" (erzeugen,
  anzeigen, kopieren) und "Abgleichen" (fremde Liste einfuegen, abgleichen);
  kurze Namen, damit auf dem S10 alle drei nebeneinander passen.
  Ergebnisseite "Abgleich" mit "Er:/Ich:"-Darstellung.
- Tauschlisten-Format: "1:1" und "fehlt" nach Region, "Abzugeben:" ohne
  Region gesammelt am Ende hinter einer Trennlinie.
- Die fremde Liste wird nicht gespeichert.

### Echte Nutzdaten (eingebaut)

- `pokemon.csv` mit 1025 Pokemon (Spalte `InGoVerfuegbar`, Kategorie
  `Paradox`), `formen.csv` mit 1262 Formen, `nutzdaten_info.csv` Version 3,
  Stand 2026-11-27. Erstellt in einem eigenen Chat nach Gerits
  `NUTZDATEN_PFLEGE.md` (nicht im Repository). Version 3 kam mit
  `schreibweisen.csv` hinzu (Einlesen fremder Listen, siehe unten); diese
  Datei wird nur ueber Programmaenderungen gepflegt.
- Tests sind entkoppelt: `TestNutzdaten` mit den frueheren 11 Pokemon.
- Eigene Formen, die es offiziell gibt, werden beim Laden uebernommen
  (`FormAbgleich`). Mit Gerits Daten erprobt: Icognito "?" und "!" wurden
  umgestellt, Sicherung angelegt.

### Eigene Listen exportieren und importieren (eingebaut)

- Import/Export > Registerkarte "Eigene Listen". Paket = persoenliche Dateien
  + `paket_info.csv` (Format, Erstellt, NutzdatenVersion), keine Nutzdaten.
- Import ersetzt alles: Pruefung (Paket, Version gleich oder aelter,
  Probeladen in temporaerem Ordner), Rueckfrage, Sicherung, Ersetzen,
  Neuladen. "LetzteAenderung" kommt aus dem Paket.
- Auf Android wird der Dateiname ohne Endung vorgeschlagen, weil das System
  `.zip` selbst anhaengt.

### Regionsfilter (eingebaut)

- Unter jedem Suchfeld eine Auswahl "Region" ("Alle Regionen" oder eine
  Region), zusaetzlich zur Textsuche: in den drei Registerkarten von
  "Tauschlisten" (je Karte eigene Auswahl) und auf allen Seiten mit
  Pokemon-Auswahl (Neuer Sucheintrag, Neues Exemplar, Habe ich ueber > Neu,
  Entwickeln, Neue eigene Form). Beim Erhalten ausgeblendet.
- Regel (`ListenAnzeige.RegionPasst`): Dex-Region oder Spalte `Region` der
  Form, jeweils ganzer Name ohne Gross-/Kleinschreibung. Galar-Zapdos
  erscheint bei Kanto und bei Galar, immer unter der Ueberschrift Kanto.
  Ohne Form ("Form beliebig", Pokemon-Auswahl bei eigenen Formen) nur die
  Dex-Region.
- Baustein `RegionFilterViewModel`/`RegionFilterView`, auch in "+ Mehrere"
  (dort mit `BeschriftungsBreite="100"`, damit die Auswahl unter "Zeilen:"
  ausgerichtet ist). Nach "Form fehlt? Eigene Form anlegen" springt die
  Region auf "Alle Regionen" zurueck.
- **Gewolltes Verhalten:** "+ Mehrere" (`SammelSuche`) filtert die Region nur
  ueber die Dex-Nummer, nicht ueber die Form-Region (Galar-Zapdos gehoert
  dort zu Kanto). Von Gerit so festgelegt; nicht an `RegionPasst` angleichen.
  Verglichen wird wie dort ohne Gross-/Kleinschreibung.
- Bei "Neue eigene Form" stehen zwei Auswahlen "Region:" (Filter fuer die
  Pokemon-Auswahl und Region der neuen Form). Von Gerit geprueft und bewusst
  so belassen.

### Einlesen fremder Listen (eingebaut, drei Runden)

- **Schreibweisen:** `VergleichsSchluessel` macht Namen und Formtexte
  vergleichbar (Klein, ohne Akzente, ss, Umlaute als ae und a, ohne
  Leerzeichen/Bindestrich/Doppelpunkt/Punkt, ohne U+FE0F). `Katalog` baut
  die Schluessel der Namen einmal auf (`PokemonZuSchreibweise`,
  `FormZuSchreibweise`). Ein Name darf auf bis zu drei Woerter verteilt
  sein ("Ho Oh").
- **Name vor Nummer** (Gerits Festlegung): Passt die Dex-Nummer nicht zum
  erkannten Namen, gilt der Name; der Eintrag wird uebernommen und als
  Hinweis gemeldet (`ImportHinweis`, auf der Ergebnisseite unter "Nicht
  erkannte Zeilen" als "Hinweise zu erkannten Zeilen").
- **`schreibweisen.csv`** (Nutzdaten, `Schreibweisen`): Merkmalswoerter
  (schillernd, weibliches, (w), ...), Pokemon mit Geschlecht in der Art
  (nidoran -> #29/#32) und Abschnittswoerter (biete, tausche, ueber ->
  abzugeben; suche -> fehlt). Erweiterbar per Programmupdate.
- **Merkmalswoerter an beliebiger Stelle** im ersten Teil ("Weibliches
  Quabbel"). Einzelnes `w`/`m` zaehlt nur bei Nidoran ("Icognito W",
  "Groesse M" bleiben Formen). Widerspruechliches Geschlecht ist ein Fehler.
- **Zeilen ohne Dex-Nummer:** Aufzaehlungszeichen (`-`, `*`, U+2022, U+2013,
  U+00B7) plus Buchstabe. Nicht erkannte Zeilen landen als "Name nicht
  erkannt" in der Fehlerliste.
- **Ueberschriften:** Endung `:` oder hoechstens drei Woerter ohne
  Pokemon-Namen mit "1:1" oder Abschnittswort. "1:1" gewinnt, sonst das
  erste Abschnittswort, sonst "fehlt". Ohne Ueberschrift gilt "fehlt"
  (frueher: Fehler "in keinem bekannten Abschnitt"; eine unbekannte
  Ueberschrift beendete den Abschnitt).
- **"1:1" an einer Zeile** ("(1:1)", "[1:1]", "1 zu 1", auch in
  "[Glueck, 1:1]") macht den Eintrag zu 1:1, unabhaengig von der Ueberschrift
  (Anlass: "Icognito T Shiny (1:1)" wurde nicht erkannt).
- **Bekannte Grenzen, bewusst so gelassen** (Hinweis aus dem Hauptchat):
  Eine kurze Chatzeile mitten in der Liste mit Abschnittswort (z.B. "Habe
  auch doppelte") wird zur Ueberschrift; eine Ueberschrift mit unbekanntem
  Angebotswort ergibt "fehlt" (Eintraege dann in der falschen Richtung,
  sichtbar). Erst reagieren, wenn das in echten Listen auffaellt.
- Einzelheiten und Beispiele: README, Teil 3 "Einlesen von Tauschlisten",
  und Teil 2 "schreibweisen.csv".

### Button "erhalten" in der Liste "Suche ich" (eingebaut)

- An jeder Zeile (auch erledigten, nicht fehlerhaften) oeffnet "erhalten"
  direkt die Seite "Erhalten"; danach zurueck zur Liste mit Rueckmeldung
  und Fortschritt. Kleingeschrieben und ausgeschrieben, weil "+1" fuer
  Anwender nicht klar genug war (Gerits Entscheidung).
- Gemeinsamer Aufbau der Seite: `HabeNeuViewModel.FuerErhalten` (auch von
  der Zeilenseite genutzt; Grundlage fuer den Button im Abgleich-Ergebnis).
- Auf dem S24 geprueft: Der Button oeffnet nicht zusaetzlich die
  Zeilenseite; das Antippen des Texts oeffnet sie weiterhin.

### Button "erhalten" im Abgleich-Ergebnis (eingebaut)

- In "1:1 passt exakt" und "Er hat, was ich suche"; nicht in "Er sucht, was
  ich uebrig habe". Vorbelegung: meine Suche, Offenes aus seiner Zeile
  ergaenzt (`HabeBearbeitung.VorlageAusSucheUndAngebot`, Gerits Beispiel
  "Shiny, Glueck, Maennlich" + "Shiny, Kostuem"); bei "Form beliebig" seine
  Form vorausgewaehlt. Kostuem/Hintergrund mit Haken, aber ohne Text gilt
  als offen (Text aus seiner Zeile); ein Text ohne Haken zaehlt nicht.
- Danach bleibt man auf der Ergebnisseite: Rueckmeldung oben, neuer Zaehler
  in "Ich:"; das Ergebnis wird nicht neu berechnet. Auf dem S24 geprueft.

### Kopf- und Fusszeilen der Tauschliste (eingebaut)

- Verwaltung > "Kopf- und Fusszeilen der Tauschliste" (Gerit: nicht
  "Einstellungen", zu ungenau). Texte vor/nach der Liste mit Leerzeile;
  leere entfallen; bei leerer Liste bleibt alles leer.
- Gespeichert in `einstellungen.csv` (Schluessel-Wert). Datei und Methoden
  bewusst allgemein benannt, weitere Einstellungen kommen als Schluessel
  hinzu. Teil von Sicherungen und Exportpaket (Gerit: alles, was der Nutzer
  selbst eingibt, wird mit exportiert; das vollstaendige Ersetzen beim
  Import ist gewollt). Folge: Ein aelteres Paket bzw. eine aeltere Sicherung
  ohne die Datei loescht beim Einspielen die aktuellen Texte; ein aelterer
  Programmstand uebergeht die Datei in einem neuen Paket.
- `PlatzhalterViewModel`/`PlatzhalterView` sind entfernt.

### Shiny-Freischaltungen und eigene Pokemon (eingebaut, drei Runden)

- **Shiny-Freischaltungen** (Verwaltung > "Shiny-Freischaltungen", nur dort;
  Gerit: nicht zusaetzlich auf "Neuer Sucheintrag", das ueberfuellt die
  Seite). `shiny_freischaltungen.csv`, nur von "nicht verfuegbar" zu
  "verfuegbar", zuruecknehmbar. Wirkung zentral im Katalog
  (`ShinyFreischaltungsRegeln.Anwenden`, Kopien statt Aenderung der
  Nutzdaten). Eine Freischaltung setzt fuer das Pokemon auch
  "InGoVerfuegbar", sonst ueberspringt "+ Mehrere" es. Ueberfluessige
  Freischaltungen entfallen beim Start still.
- **Eigene Pokemon** (Verwaltung > "Eigene Pokemon", Button ueber "Eigene
  Formen"). `eigene_pokemon.csv` nutzt dieselbe Klasse `Pokemon` und
  `PokemonMap` wie `pokemon.csv` (Gerits Wunsch: Struktur nur einmal
  definiert, alle Spalten gefuellt). Nur freie Dex-Nummern (1 bis 99999).
  Name nach denselben Regeln wie offizielle Namen
  (`PokemonVerwaltung.NameFehler`).
  Beim Anlegen entsteht eine eigene Grundform mit "Shiny verfuegbar".
- **Update-Abgleich:** `PokemonAbgleich` vor `FormAbgleich`; massgeblich ist
  die Dex-Nummer, nicht der Name. Eine gemeinsame Sicherung vorher. Eigene
  Formen mit Shiny, deren offizielle Form noch kein Shiny hat, werden dabei
  als Shiny-Freischaltung erhalten (gilt auch fuer alle eigenen Formen;
  vorher ging die Angabe verloren).
- Alle neuen Dateien gehoeren zu Sicherung und Exportpaket.

### Seitenrahmen und Design (eingebaut)

- Gemeinsamer Rahmen in `MainView`: Ueberschrift oben (fett, zentriert,
  mehrzeilig), "< Zurueck" unten ueber die volle Breite; bei offener
  Bildschirmtastatur ist die Fusszeile ausgeblendet (Anlass: abgeschnittene
  Ueberschrift "Kopf- und Fusszeilen der Tauschliste").
- Seiten mit Pokemon-Auswahl: fester Speichern-Bereich unten (Gerit:
  Variante ohne begrenzte Listenhoehe, kein Scrollen im Scrollen).
- Hauptseite: vier gleich grosse Kacheln (`Button.kachel` in
  `HauptseiteView`), "Beenden" fest unten.
- Verwaltung gruppiert (Sicherungen | eigene Daten | Kopf-/Fusszeilen |
  Darstellung), Buttons volle Breite.
- Eigene Seite "Systemdaten" (`SystemdatenViewModel`): Systeminformationen mit
  Nutzdaten-Version, Zaehlern und Lademeldungen, "Kopieren" direkt ueber dem
  Text; Diagnoseprotokoll nur im Debug-Build auf Android.
- Merkmals-Haken im 2x2-Raster; "Glueck" heisst "Gluecks"; in der Oberflaeche
  heisst es "Merkmale" statt "Anforderungen" (Klassennamen bleiben).
- Angezeigte Texte schreiben "Pokemon" mit Akzent (im Code `\u00e9` bzw.
  `&#xE9;`);
  Bezeichner, Dateinamen, der CSV-Wert `Pokemon` in `schreibweisen.csv` und
  die Dokumente bleiben bei "Pokemon".
- Farben und Formen stehen zentral in `Stile/Farben.axaml` und
  `Stile/Formen.axaml` (siehe `DESIGN.md`). Seiten verwenden keine festen
  Farben. Hauptbutton einer Seite: `Classes="accent"`, kleiner Button:
  `Classes="klein"`.
- Schriftgroessen stehen nur in `Views/Schriftgroessen.cs` (Konstanten, in XAML
  ueber `x:Static`; ein Tippfehler faellt beim Bauen auf).
  Gruppenueberschrift: `Classes="gruppe"`, zurueckhaltender Text:
  `Classes="leise"`.
- Auswahl eines Pokemon oder einer Form: `ListBox` mit `Classes="auswahl"`, die
  Eintraege erfuellen `IAuswahlZiel`; Stil und Vorlage stehen in `Formen.axaml`.
- Die Seiten zum Bearbeiten und "Entwickeln" zeigen oben `EintragKarte`; den
  Inhalt liefert `ListenAnzeige.Zeile`, wie in der Liste.
- Tauschlisten: eine Karte je Eintrag (`ListenTabView`). Titel, Marken und
  Fortschritt liefert `ListenAnzeige`; `MarkenZeile` und `Fortschrittsbalken`
  sind je ein selbst gezeichnetes Element, um beim Scrollen Zeit zu sparen.
  Avalonia 12.1.6 baut Karten beim Scrollen laufend neu (auf dem S10 Haenger
  bis 423 ms); deshalb verwendet `KartenVorrat` sie wieder.
- Zeichendaten (`Path`, `Geometry`) prueft der Build nicht: Bei einem Fehler
  bleibt die ganze Seite leer. Nach Aenderungen die Seite ansehen.

### Tauschtext: Gluecks/100er, zusammengefasste Zeilen, Formgruppen (eingebaut)

- Gluecks und 100er stehen nicht im Tauschtext. Zeilen, die sich nur darin
  oder in 1:1 unterscheiden, werden eine Zeile (unter 1:1, wenn eine 1:1
  ist); Zaehler der offenen Zeile mit der groessten Anzahl (Gerit: gut
  kommunizieren, zwei FAQ-Eintraege in der README).
- Formgruppen ab 3 Formen (bis 2 einzeln), auch in "Abzugeben" und bei
  gleichem Zaehler. "alle ausser", wenn weniger fehlen als enthalten sind.
  "Alle" ohne Region und Archiv, bei Shiny nur mit verfuegbarem Shiny,
  einschliesslich Grundform als "Normalform". Kuerzen (gemeinsamer Anfang
  und gemeinsames Ende) erst ab 4 benannten Formen; mit den echten Daten
  geprueft, darunter entstuenden Reste wie "We"/"Oe".
- Einlesen der Gruppen: Klammer oder eigener Teil, "alle/ausser/ohne/bis
  auf", Trenner Komma, "/", "&", "+", "und"; Namen ueber Grundform-Wort,
  vollen Text, Kurzname oder eindeutigen Anfang. Je Form ein Eintrag.
- Formgruppen in der Liste "Suche ich" der App: derzeit nicht gewuenscht,
  aber nicht ausgeschlossen.

### Regionen in fremden Listen (eingebaut)

- Anlass: Hinweis aus dem Hauptchat, dass Listen Regionen oft in Klammern
  schreiben ("Raichu (Alola)", Gerits Excel). Das scheiterte schon vor den
  Formgruppen ("(Alola)" blieb Formtext).
- Erkannt: Region in Klammern, als Teil, direkt hinter dem Namen, jeweils
  auch mit "-Form"; Klammern mit genau einem Regionsnamen sind keine
  Formgruppe. Ausserdem als Vorsilbe ("Galar-Smogmog", "Hisui Fukano",
  "Kanto-Voltoball"; in Gerits Excel ueblich), nur wenn der ganze Text kein
  Name ist. Vorsilbe und andere Region in derselben Zeile: Fehler.
- Bewusst nicht erkannt (Gerit): Adjektive ("alolanisches", "galarisches")
  und englische Formen ("Alolan"). Allgemein gilt: ausser "Shiny" keine
  englischen Begriffe aufnehmen, ohne vorher zu fragen.
- Region der Dex-Nummer = normale Form ("Mauzi (Kanto)"). Jede andere
  Region ohne passende Form ist ein Fehler (Gerit: "Laschoking (Kanto)" ist
  #199 aus Johto und soll auffallen; "Kanto" ist kein "Default").
- Nutzdaten-Test: Kein Formtext heisst wie eine Region.

### Rueckfrage beim Erhalten (eingebaut)

- Erfuellt das erhaltene Exemplar keine noch offene Zeile in "Suche ich",
  fragt die Seite "Erhalten" nach ("Trotzdem speichern" / "Nicht
  speichern"), mit den offenen Zeilen des Pokemon im Text. Geprueft wird
  gegen alle Zeilen (Gerit: "5x Shiny" noch offen genuegt, keine Rueckfrage).
  Nur ueber `FuerErhalten`, nicht bei "Neues Exemplar".

### Teilen auf Android (eingebaut)

- Import/Export > "Meine Liste": Button "Teilen" (ohne Punkte) neben
  "Kopieren", nur auf Android. Avalonia hat keine eigene Teilen-Funktion
  (nur `ILauncher` zum Oeffnen von URIs und Dateien); deshalb Android-Intent
  `ACTION_SEND` mit `text/plain` ueber `Intent.CreateChooser` in
  `MainActivity`, angebunden ueber `AppActions.Teilen`. Titel und Betreff
  "Meine Tauschliste". Nur fuer die Tauschliste (Gerit), nicht fuer die
  Systeminformationen. Auf dem S24 mit WhatsApp und E-Mail geprueft.
- Als Datei: `AppActions.TextdateiTeilen` ueber `DateiProvider`, bisher nur
  fuer das Diagnoseprotokoll im Debug-Build (fuer eine Nachricht zu lang).
  Auf dem S24 geprueft.

### Performance (Analyse abgeschlossen 2026-12-25)

- **Regel (Gerit): Performance vor Schoen.** Sie gilt fuer den ganzen Umbau
  der Oberflaeche; der Waechter bleibt so lange im Debug-Build.
- **Waechter** (`Diagnose/RuckelWaechter.cs`, `DiagnoseProtokoll.cs`): Ein
  Thread stellt laufend einen leeren Auftrag mit niedriger Prioritaet in die
  Warteschlange der Oberflaeche und misst die Wartezeit. Ab 100 ms steht eine
  Zeile in `ruckler.log`, dazu Klicks, Eingaben, Seitenwechsel, Dauer der
  Listenaufbauten und der Startabschnitte. Kleineres Ruckeln (z.B. beim
  Scrollen) sieht er nicht; dort zaehlt der Eindruck. Im Release fehlt er.
- **Umgesetzt:** `Delay=200` an allen Suchfeldern (gedrueckte Loeschtaste
  loest nur noch einen Neuaufbau aus) und ein Register nach Pokemon in
  `SuchZeilen` (Laptop: Berechnen von "Suche ich" 66 auf 15 ms bei 1115
  Zeilen "Habe ich" und 2310 Zeilen "Suche ich").
- **Messwerte** (Debug, Gerits echte Listen: 978 Zeilen "Habe ich", 1117
  Zeilen "Suche ich"; Blockade der Oberflaeche):

  | Aktion                          | Galaxy S24    | Galaxy S10           |
  |---------------------------------|---------------|----------------------|
  | App-Start gesamt                | ca. 1,8 s     | ca. 2,8 s            |
  | Tauschlisten, erstes Oeffnen    | 286 ms        | 468-605 ms           |
  | Tauschlisten, danach            | ca. 150 ms    | 240-275 ms           |
  | "+ Neu" in "Suche ich"          | 214 ms        | 383-506 ms           |
  | Tippen in "Suche ich"           | unter 100 ms  | meist 100-180 ms     |
  | Shiny anhaken ("+ Neu")         | unter 100 ms  | 123-150 ms           |

  Gefuehlt laeuft die App auf beiden Geraeten fluessig, auch beim Scrollen.
- **Nach dem Design-Umbau** (2026-12-26, Galaxy S10, gleiche Listen):

  | Aktion                       | vor den Karten | Karten    | mit `KartenVorrat` |
  |------------------------------|----------------|-----------|--------------------|
  | App-Start gesamt             | ca. 2,8 s      | ca. 2,7 s | ca. 2,7 s          |
  | Tauschlisten, erstes Oeffnen | 465 ms         | 688 ms    | 627 ms             |
  | Tauschlisten, danach         | 254-299 ms     | 256-286 ms| 259-284 ms         |
  | Scrollen, laengster Haenger  | unter 100 ms   | 423 ms    | 301 ms             |

  Die Spalte "vor den Karten" enthaelt schon Farben und Kacheln; gescrollt
  wurde dort nur "Suche ich". Mit `KartenVorrat` lief das Scrollen fuer Gerit
  fluessig. Das erste Oeffnen bleibt langsamer als vorher.

  Endstand mit zentralen Schriftgroessen und Karten in den Auswahllisten: erstes
  Oeffnen der Tauschlisten 717 und 719 ms (zwei Starts), danach 266-276 ms.
  Die rund 90 ms mehr beim ersten Oeffnen sind nicht untersucht. "Zeile
  bearbeiten" 502 ms, danach 268-348 ms; "Neuer Sucheintrag" beim ersten
  Oeffnen 485 ms, Scrollen in der Auswahl ohne Haenger ab 100 ms.
- **App-Start im Release** (2026-12-26, Galaxy S10, je 6 Kaltstarts mit
  `adb shell am start -W`, Wert `TotalTime`): Debug 2,60-2,65 s, Release
  1,48-1,51 s. Das Release ist vorab uebersetzt (AOT) und laesst ungenutzten
  Code weg (80 Module). Aufteilung, gemessen in einer Kopie ausserhalb des
  Projekts mit eingeschaltetem Waechter: Laufzeit bis zu unserem Code 340 ms,
  Thema 220 ms, Darstellung laden 70 ms, Fenster und Uebriges 140 ms, Daten
  250 ms, danach bis zur freien Oberflaeche (vor allem erstes Zeichnen) 570 ms.
  Der normale Release-Build enthaelt keine Messung.
- **CSV-Dateien in einem Durchgang lesen** (eingebaut): Frueher las
  `CsvSpeicher.LesenMitPruefung` jede Datei roh, schrieb sie im Speicher neu
  und las sie noch einmal. Jetzt ordnet `Services/SpaltenParser.cs` die Spalten
  beim Lesen um. Gewinn im Release nur rund 15 ms, aber einfacher.
- **Erstes Zeichnen untersucht** (Release-Messkopie mit Zeitmarken, S10, je 3
  Kaltstarts, mittlerer `TotalTime`): normal 1571 ms, nur Kopfzeile ohne
  Hauptseite 1325 ms, nur ein Text statt `MainView` 1234 ms. Die Hauptseite
  kostet also rund 250 ms (XAML aufbauen 76, Messen 120, Anordnen 34 ms), der
  Rahmen `MainView` rund 90 ms. Der Rest entsteht auch ohne unsere Oberflaeche.
- **Beim Messen beachten:** Das Handy muss entsperrt sein. Gesperrt und mit
  dunklem Bildschirm lief alles etwa dreimal so langsam, und `am start -W`
  lieferte keinen `TotalTime`.
- **Massstab fuer den Umbau:** das S10. Vorschlag (noch nicht von Gerit
  bestaetigt): Tauschlisten dort nach dem ersten Oeffnen unter 300 ms; nach
  jedem groesseren Umbauschritt messen.
- **Messen:** Debug-App per USB installieren, Ablauf durchspielen, dann
  `adb shell "run-as com.GeritF.PoGoExchange cat files/PoGoExchange/ruckler.log"`.
  "Beenden" beendet den Prozess auf Android nicht sicher; fuer einen echten
  Kaltstart die App vorher in den Android-Einstellungen beenden
  ("Stopp erzwingen").

### Versionsnummer (eingebaut)

- Vierstellig "W.X.Y.Z", Beginn mit 1.0.0.0 (Gerit; die Regeln koennen sich noch
  aendern). Steigt eine Stelle, werden alle Stellen rechts davon 0.

  | Stelle | steigt bei                                                         |
  |--------|--------------------------------------------------------------------|
  | W      | anderer Technologie, anderem Basis-Design oder massiv geaenderter Datenstruktur (alte Daten evtl. nicht uebernehmbar) |
  | X      | neuen Daten: Spalten, Listen, Einstellungen                        |
  | Y      | neuen sichtbaren Funktionen, auch neuen Nutzdaten (Vorschlag)      |
  | Z      | Fehlerbehebungen, Performance und Aehnlichem                       |

- Einzige Stelle: `src/PoGoExchange/Directory.Build.props`, gilt fuer alle
  Projekte. Jede Stelle hoechstens 99: Android braucht eine steigende ganze Zahl
  und bekommt sie daraus berechnet (1.2.3.4 wird 1020304).
- Anzeige unter "Systemdaten" fest ueber "Zurueck" (`Services/Programmversion.cs`):
  Version, Plattform und "Release" oder "Debug" ("Debug" in der Warnfarbe). Steht
  auch im Text von "Kopieren", damit sie bei Fehlermeldungen dabei ist.

### Einstellungen des Geraets (eingebaut)

- `geraet.csv` (`Services/GeraeteEinstellungen.cs`), bewusst getrennt von
  `einstellungen.csv`: Die Werte gehoeren zum Geraet und nicht in Sicherung
  und Exportpaket. Weitere solche Werte kommen als neue Schluessel hinzu.
- Desktop: Position, Groesse und "maximiert" (`Services/Fensterlage.cs`).
  Das fruehere `fenster.csv` wird nicht mehr gelesen und kann weg.
- Darstellung hell, dunkel oder wie das System (`Services/DarstellungsWahl.cs`,
  Auswahl in der Verwaltung). `App.axaml.cs` setzt sie vor dem ersten Fenster
  und stellt `AppActions.DarstellungAnwenden` bereit. Der Startbildschirm von
  Android folgt weiter dem System, weil er vor der App erscheint.

### Bildschirmtastatur (eingebaut)

- Zentral in `MainView.axaml.cs` fuer alle Seiten: Bei offener Tastatur
  bekommt der aeussere `DockPanel` (`Inhalt`) unten eine `Margin` in Hoehe
  des verdeckten Teils, beim Schliessen wieder 0. Kein Unit-Test (reiner
  Oberflaechencode), erprobt auf dem Testgeraet mit Gerits Ablauf ("py"
  eingeben, Shiny anhaken, Pygraulon waehlen).
- Messwerte und der Fehler beim ersten Versuch: siehe Stolpersteine.

### App-Symbol (eingebaut)

- Zwei Trainer tauschen; ersetzt das Avalonia-Logo auf Android (App-Symbol,
  Startbildschirm) und auf dem Desktop (Fenster, Taskleiste, Exe). Aufbau,
  rechtliche Regeln und das Programm zum Erzeugen der `.ico`: `APP_SYMBOL.md`.
- Ein vereinfachter Pokeball ist bewusst verworfen (moeglicher Konflikt mit
  Marken- und Urheberrecht bei einer Veroeffentlichung).
- Vor einer Veroeffentlichung auch den Namen pruefen ("PoGo").

### Was die Fachlogik bereits kann

Alle Dienste liegen in `src/PoGoExchange/PoGoExchange/Services/`:

- Laden und Speichern aller Dateien mit Pruefung, Sicherung und Meldungen
  (`Datenbestand`, `CsvSpeicher`)
- Zeilen und Zaehler in "Suche ich" (`SuchZeilen`), Anlegen und Aendern
  (`SuchBearbeitung`), "Habe ich" (`HabeZeilen`, `HabeBearbeitung`),
  "Habe ich ueber" (`UeberBearbeitung`), Entwickeln und Hochziehen
  (`Entwicklung`)
- Tauschliste erzeugen (`Tauschliste`) und einlesen (`TauschlistenImport`,
  mit `VergleichsSchluessel` und `Schreibweisen` auch fuer fremde Listen),
  Abgleich (`Abgleich`, `AngebotsVergleich`)
- "+ Mehrere" (`SammelSuche`, mit Region und Shiny-Verfuegbarkeit)
- Regionsfilter fuer Listen und Auswahlseiten (`ListenAnzeige.RegionPasst`)
- Sicherungen als ZIP mit Aufraeumregeln und Wiederherstellen
  (`Sicherungen`); Reparatur-Kopien `.bak_N` beim Laden (`Datenbestand`)

- Eigene Formen anlegen, aendern, loeschen (`FormVerwaltung`) und beim
  Laden mit offiziellen abgleichen (`FormAbgleich`)
- Exportpaket der eigenen Listen (`Exportpaket`)
- Pruefung der freien Texte fuer Kostuem und Hintergrund (`Freitext`),
  gemeinsam genutzt von "Habe ich" und "Suche ich"

Alle Fachfunktionen haben eine Oberflaeche. Noch nicht gebaut sind das
Update der Nutzdaten fuer entfernte Formen und der Abgleich zwischen Geraeten.

## 3. Verworfene Entscheidungen

Diese Punkte wurden ausfuehrlich besprochen und bewusst verworfen. Sie
sollen nicht erneut vorgeschlagen werden, ausser Gerit fragt danach.

- **`ErledigtAm` pro Sucheintrag** (gespeicherter Erledigt-Status). Ersetzt
  durch eigenstaendige Ziele mit Anzahl; der Fortschritt wird aus "Habe ich"
  berechnet. Begruendung in der README ("Zeilen in 'Suche ich' und ihre
  Zaehler").
- **Ein Datensatz pro gesuchtem bzw. vorhandenem Exemplar.** Ersetzt durch
  Zeilen mit `Anzahl` in "Habe ich" und "Suche ich".
- **`GeaendertAm` und `GeloeschtAm` pro Zeile, 30 Tage Aufbewahrung.**
  Ersetzt durch sofortiges Loeschen und `LetzteAenderung` in
  `abgleich_info.csv`.
- **Plausibilitaetspruefung, Wiederoeffnen, Vorschlaege beim Loeschen.**
  Mit dem Wegfall von `ErledigtAm` ueberfluessig.
- **Anzahl in "Habe ich ueber".** Bewusst nicht; Eintraege bleiben nach
  einem Tausch meist stehen.
- **Entwicklungsketten in den Nutzdaten.** Pflegeaufwand zu hoch; Zielform
  wird von Hand gewaehlt.
- **Mehrere Zeilen auf einmal entfernen** (z.B. "+ Mehrere" zuruecknehmen).
  Nicht vorgesehen, auch nicht in der ToDo-Liste; erst wenn Anwender danach
  fragen. Bis dahin dient die Sicherung vorher.
- **Aufraeumen beim Wiederherstellen ausnehmen.** Wird eine Sicherung vom
  selben Tag wiederhergestellt, verschwindet sie danach (Regel "pro Tag die
  neueste"). Bewusst so gelassen.
- **Shiny-Verfuegbarkeit fuer Kostueme und Hintergruende.** Wird nur pro Form
  gefuehrt; eine Verknuepfung waere kaum zu pflegen. Darauf achten die
  Spieler selbst.
- **Eigene Formen durch Anwender archivieren.** Unbenutzte eigene Formen
  werden geloescht; `ArchiviertAm` dient nur dem Update der Nutzdaten.
- **Freie Texteingabe der Region bei eigenen Formen.** Auswahl aus den
  bekannten Regionen, weil der Import nur diese erkennt.
- **Mehrere Exemplare auf einmal entwickeln.** Es wird immer genau eines
  entwickelt.
- **Merkmale nur fuer einen Teil einer Zeile aendern.** Aenderungen gelten
  fuer die ganze Zeile; fuer Teilmengen Anzahl verringern und neue Zeile
  anlegen.
- **`ViewLocator` per Reflexion.** Seiten werden in `MainView.axaml`
  ausdruecklich zugeordnet; der `ViewLocator` der Projektvorlage ist
  entfernt.
- **Performance, gemessen und verworfen:** Listen in einem Rutsch ersetzen
  statt einzeln fuellen (am Laptop nur 1-2 ms) und eigene Daten im Hintergrund
  laden (nur etwa 110 von 1100 ms Startzeit am Laptop). Kuenstliche
  Bremsen (`Sleep`) sind durch das echte aeltere Handy (S10) ersetzt.
- **Getrennte Test-App** mit eigener `ApplicationId`. Getestet wird mit der
  normalen App und den echten Listen (Gerit); vorher exportieren.
- **Andere Frameworks:** Delphi FMX, Lazarus, Qt, PWA, MAUI, Flutter,
  Kotlin (siehe README, falls dort begruendet).

## 4. Code-Konventionen

### Allgemein

- C# mit .NET 10, Avalonia 12.1.6, CommunityToolkit.Mvvm, xUnit.
- Einrueckung 2 Leerzeichen, geschweifte Klammern bei `if`, `else`, `for`,
  `foreach` und `while` immer. Details zur Formatierung im naechsten
  Abschnitt.
- **Alle Quelltexte und Dokumente in reinem ASCII**, ohne BOM:
  - Umlaute in C#-Strings als `\u00fc` usw.
  - Umlaute in XAML als `&#xFC;` usw.
  - Kommentare auf Deutsch ohne Umlaute (ae, oe, ue, ss).
- Bezeichner auf Deutsch (z.B. `SuchZeile`, `HabeBearbeitung`).
- **Dateiname = Klassenname.** Kleine zugehoerige Typen (Records, Enums)
  duerfen in derselben Datei stehen.
- Neue Views in Rider ueber "Add > Avalonia UserControl" anlegen; dann nur
  die `.axaml` ersetzen.

### Formatierung

- Festgelegt in `src/PoGoExchange/.editorconfig` (fuer `.cs`, `.axaml`,
  `.csproj`, `.props`, `.slnx`). In Rider muss "Enable EditorConfig support"
  aktiv sein.
- In Rider nur mit dem Profil "Built-in: Reformat Code" formatieren. Der
  Code-Cleanup kann Code inhaltlich aendern (siehe Stolpersteine).
- Zeilenlaenge: harte Grenze 100 Zeichen, ab etwa 80 Zeichen nach Ermessen
  umbrechen.
- Folgezeilen stehen 2 Leerzeichen tiefer als die Zeile davor, nicht unter
  dem Ausdruck ausgerichtet (auch nach `+`, `&&`, `||`, `??`).
- Lange Zuweisungen: Umbruch nach `=`, `?? throw` auf eigener Zeile:

  ```csharp
  var pokemon =
    katalog.PokemonZuGuid(eintrag.PokemonGuid)
    ?? throw new InvalidOperationException(
      "Eintrag wurde vor dem Aufloesen nicht geprueft");

  private readonly Pokemon _glumanda =
    new() { Guid = Guid.NewGuid(), DexNr = 4, Name = "Glumanda" };
  ```

- Bedingungen: Bei mehreren booleschen Ausdruecken, bei gemischtem `&&` und
  `||` oder wenn die Zeile zu lang wird, darf die Bedingung zwischen Klammern
  auf eigenen Zeilen stehen. Beide Formen kommen im Code vor; die Form wird
  nicht nachtraeglich vereinheitlicht.

  ```csharp
  if (
    OperatingSystem.IsAndroid() &&
    name.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)
  )
  {
  ```

- Attribute: ein einzelnes Attribut mit kurzem Feld auf einer Zeile
  (`[ObservableProperty] private bool _shiny;`), sonst jedes Attribut und
  das Feld auf einer eigenen Zeile.
- Lange Aufrufe: Ist die Zeile zu lang, duerfen die Argumente und die
  schliessende Klammer auf eigenen Zeilen stehen (wie bei Bedingungen; nach
  Ermessen, wird nicht vereinheitlicht). Beispiel:
  `ListenTabViewModelTests.Suchtext_BautListeNeuAuf_MitUeberschriften`.
- `using` alphabetisch, `System` wird nicht vorgezogen
  (`dotnet_sort_system_directives_first = false`); unbenutzte `using`
  werden entfernt.
- Sammlungsausdruecke statt `new[] { ... }`, `new()` bei Sammlungen,
  `Array.Empty<T>()` und `.ToList()`: `["a", "b"]`, `[]`, `[.. quelle]`.
  Ausnahmen: `var x = new[] { ... }` (kein Zieltyp) und einzelne
  `Assert.Equal(new[] { ... }, ...)`, die Rider nicht umstellt (vermutlich
  mehrdeutig).
- Laengere Texte in XAML als Inhalt des `TextBlock` statt im Attribut
  `Text`; Umbrueche und Einrueckung erscheinen als einfache Leerzeichen
  (Beobachtung auf Android, Stichproben):

  ```xml
  <TextBlock TextWrapping="Wrap">
    Sicherungen enthalten die pers&#xF6;nlichen Listen und eigenen Formen.
    Alte Sicherungen werden automatisch aufger&#xE4;umt.
  </TextBlock>
  ```

- Pruefung: `test/Pruefung_Format.sh` meldet zu lange Zeilen, fehlende
  Klammern, BOM, Einrueckung, Nicht-ASCII-Zeichen, feste Schriftgroessen und
  ausgerichtete Folgezeilen.

### Architektur

- Fachlogik in `Services` als statische Klassen, ohne Oberflaechentypen,
  vollstaendig per Test abgedeckt.
- ViewModels kennen keine Avalonia-Typen. Plattformfunktionen (Beenden,
  Zwischenablage) laufen ueber `AppActions`.
- Navigation ueber den eigenen Seitenstapel `ViewModels/Navigation.cs`;
  jede Seite erbt von `SeiteViewModel`.
- Neue Seiten brauchen einen Eintrag in den `DataTemplates` von
  `Views/MainView.axaml`. Einen `ViewLocator` als Rueckfall gibt es nicht
  mehr (entfernt 2026-11-27). Fehlt der Eintrag, zeigt Avalonia vermutlich
  statt der Seite nur den Klassennamen des ViewModels (nicht beobachtet,
  nur erwartet); beim ersten Oeffnen der Seite auf dem Desktop pruefen.
- Compiled Bindings: jede View hat `x:DataType`.
- Seiten melden Ergebnisse ueber Rueckruf-Funktionen (`Action<...>`) an die
  aufrufende Seite, die dann ihre Listen aktualisiert und eine Rueckmeldung
  setzt.
- Auswahl in Listen mit Suchfeld: getrennte Eigenschaften fuer die Markierung
  in der Liste (`Auswahl`) und die gewaehlte Form (`Ziel`), damit das
  Suchfeld die Auswahl nicht loescht.
- Loeschen ueber Anzahl 0 immer mit Rueckfrage; in "Habe ich ueber" ein
  Loeschen-Button mit Rueckfrage.
- Sicherungen: Der Ausloeser ermittelt den Zeitpunkt (`Sicherungen.Zeitpunkt`)
  und uebergibt ihn; existiert dafuer schon eine Sicherung, passiert still
  nichts.

### Daten (CSV)

- UTF-8 mit BOM, Semikolon, Kopfzeile, Spaltennamen in ASCII.
- Wahrheitswerte `1`/`0`, Zeitstempel ISO 8601 in UTC mit `Z`.
- Schreiben mit CRLF ueber eine Temp-Datei; Lesen akzeptiert LF und CRLF.
- Anzahl ist in Dateien nie 0; geloeschte Zeilen werden entfernt.

### Nutzdaten

- Bei jeder Aenderung an `pokemon.csv` oder `formen.csv` den Wert `Version`
  in `nutzdaten_info.csv` erhoehen (und `Stand` setzen). Der Import von
  Exportpaketen prueft diese Version; ohne Erhoehung wuerde ein Paket aus
  einer neueren Programmversion nicht als solches erkannt.
- `schreibweisen.csv` betrifft Exportpakete nicht; eine Erhoehung ist dafuer
  nicht noetig. Woerter mit Umlaut mit echtem Umlaut eintragen (daraus
  entstehen beide Varianten ae und a).
- Was die `NutzdatenTests` gegen die echten Daten pruefen (Namen ohne
  Leerzeichen, keine Merkmalswoerter in Namen und Formtexten, keine Klammern
  in Formtexten, eindeutige Vergleichsschluessel, gueltige Schreibweisen),
  steht mit den Testnamen in der README unter "schreibweisen.csv". Diese
  Liste ist auch die Grundlage fuer Gerits `NUTZDATEN_PFLEGE.md`; die
  aktuelle Nutzdaten-Version ist 3.
- GUIDs nie neu erzeugen; vorhandene Zeilen nur aendern.

### Tests

- Jede neue Logik bekommt Tests. Tests pruefen gemessene Werte, nie fest
  vorgegebenen Ergebnistext ohne Messung.
- Tests mit Dateien nutzen einen eigenen temporaeren Ordner und raeumen ihn
  in `Dispose` auf.
- Tests, die einen `Datenbestand` laden, nutzen `TestNutzdaten.Laden`, nie
  die echten Nutzdaten. Die Testdaten haben `InGoVerfuegbar=1` fuer alle 11
  Pokemon; Tests, die Pokemon im Code anlegen und "+ Mehrere" nutzen, muessen
  `InGoVerfuegbar = true` setzen.
- Tests, die statische Werte in `AppActions` veraendern, gehoeren in die
  Sammlung `[Collection("Zwischenablage")]`, damit sie nicht parallel laufen.
- Testlauf ueber `test/Test_XUnit.sh` (Auswertung pro Klasse).

## 5. Arbeitsweise (Anweisungen fuer die KI)

- **Sprache:** Deutsch. Antworten kurz und vollstaendig; ausfuehrlich nur auf
  ausdruecklichen Wunsch.
- **Erst besprechen, dann bauen:** Vor jedem Bauschritt einen Entwurf mit
  konkreten Fragen vorlegen. Erst nach Gerits Antwort Code liefern.
- **Kleine Schritte:** Groessere Umbauten in Runden teilen, die jeweils mit
  uebersetzbarem Stand und gruenen Tests enden.
- **Jede Aenderung mit Dateipfad, ungefaehrer Zeilennummer und
  Suchbegriff** angeben. Neue oder stark geaenderte Dateien vollstaendig
  liefern. Mehrere Aenderungen an einer `.cs`-Datei als komplette Datei zum
  Herunterladen.
- **Am echten Stand arbeiten:** Bei Unsicherheit um ein aktuelles Archiv
  (`git archive`) bitten statt zu raten.
- **Erwartete Testanzahl** nach jeder Runde nennen und sorgfaeltig zaehlen
  (jeder `InlineData`-Fall einer Theory zaehlt einzeln).
- **Unsicherheiten kennzeichnen:** Besonders bei Avalonia-12-APIs, die sich
  gegenueber Avalonia 11 geaendert haben koennen, als Vermutung markieren
  und bei Bedarf vorher nachschlagen.
- **Fehler offen benennen:** Liegt ein Fehler im gelieferten Code oder in
  einer falschen Aussage, das klar sagen; Gerits Tippfehler als Nebendetail
  behandeln.
- **Diffs zur Auswertung** ueber `test/Diff_Export.sh` als Datei anfordern,
  nicht aus der Konsole.
- **Skripte:** Bash fuer Linux Mint, immer vollstaendig als Code-Abschnitt
  (keine Teilstuecke zum Einfuegen). Ausgaben mit Ueberschriften
  `=== ... ===` und jedem Wert als `Schluessel: Wert`; leere Ergebnisse
  ausdruecklich melden.
- **Diagnose:** Pro Antwort nur Schritte, die unabhaengig von offenen
  Ergebnissen sinnvoll sind.
- **README** nach jedem abgeschlossenen Bauschritt aktualisieren;
  **diese Datei** bei Aenderungen an Stand, Konventionen oder ToDos.
- **Doku zuletzt:** README und diese Datei erst in einem eigenen Schritt
  aendern, nachdem Gerit die Code-Aenderungen uebernommen hat und die Tests
  gruen sind. Vorher Doku-Aenderungen hoechstens als Vorschau nennen.
- **Inhaltsverzeichnis der README** (zwei Ebenen: Teile `#` und Abschnitte
  `##`, mit Links) bei neuen, umbenannten oder entfernten Ueberschriften
  mitpflegen. Die Anker folgen der GitHub-Schreibweise: Kleinbuchstaben,
  Satzzeichen entfallen, Leerzeichen werden `-`; doppelte Ueberschriften
  bekommen `-1` (z.B. `#sicherungen-1` in Teil 3).
- **Doku als ganze Dateien:** Geaenderte Dokumente immer vollstaendig zum
  Herunterladen bereitstellen, keine Anweisungen der Art "in Zeile x
  folgendes aendern".
- Gerit committet selbst; die KI schlaegt den Zeitpunkt vor.

## 6. Stolpersteine und Erfahrungen

- **Avalonia 12, Zwischenablage:** `SetTextAsync` und `TryGetTextAsync`
  (statt `GetTextAsync`) sind Erweiterungsmethoden; noetig ist
  `using Avalonia.Input.Platform;`.
- **`InitializeComponent` fehlt:** Dateiname, `x:Class` und Klassenname
  passen nicht zusammen (z.B. Tippfehler oder Gross-/Kleinschreibung).
- **CSV mit Komma gespeichert** (z.B. LibreOffice): Wird jetzt gesperrt
  statt "repariert". Wiederherstellung aus der `.bak_N`, die vor der ersten
  Aenderung entstand.
- **NumericUpDown:** Der erste Klick auf die Pfeile holt nur den Fokus ins
  Textfeld, eine Einstellung dagegen gibt es nicht (Avalonia 12.1.6). Fuer
  Mengen deshalb `Views/MengenFeld` mit eigenen Minus- und Plus-Buttons
  verwenden. Ein versehentlicher Klick auf Minus kann 0 setzen; deshalb die
  Rueckfrage bei Anzahl 0.
- **Eigene Farben fuer Hell** in `Stile/Farben.axaml` stehen unter dem
  Schluessel `Default`, nicht `Light`: Mit `Light` blieb die Markierung in
  Listen blau (Avalonia 12.1.6).
- **Test-Hilfsmethoden fuer Rohzeilen** muessen neue Spalten mitfuehren,
  sonst landen Werte in der falschen Spalte. Auch `CsvSpeicherTests` nutzt
  `PokemonMap` als Beispiel: Neue Spalten in Maps aendern dort die erwartete
  Kopfzeile.
- **Neue Spalten in Nutzdaten** als `.Optional()` mappen, sonst scheitert das
  Lesen aelterer Dateien (Testdaten) an der fehlenden Kopfzeile.
- **Sichtbarkeit fuer Tests:** Das Testprojekt sieht nur `public`-Mitglieder
  (kein `InternalsVisibleTo`). Methoden, die ein Test direkt aufruft, muessen
  `public` sein; nur intern genutzte bleiben `internal` oder `private`. Das
  gilt auch fuer Konstanten wie `Tauschliste.AbschnittFehlt`; Tests
  verwenden dort den Text (`"fehlt"`).
- **Zaehlbedingungen am Zeilenende:** Der Import entfernt `[...]` am Ende als
  Zaehlbedingung. "Quabbel [m]" verlor so zunaechst das Geschlecht; jetzt
  bleibt eine Klammer stehen, deren Inhalt ein Merkmalswort ist. Bei neuen
  Schreibweisen mit Klammern daran denken.
- **Testkataloge im Code** enthalten nur die Pokemon, die der Test anlegt.
  Eine Dex-Nummer, die dort fehlt, ist "unbekannt" (anderer Hinweistext als
  "passt nicht zum Namen"); passende Nummer waehlen.
- **Bindung aus einer Zeilenvorlage an das ViewModel der Liste:** Der
  DataContext einer Zeile ist die Zeile selbst. Statt eines langen
  `$parent[...]`-Casts (sprengt die Zeilenlaenge) oder `ReflectionBinding`
  (Trimming im Android-Release) bekommt ein innerer Bereich
  `DataContext="{Binding $parent[ListBox].DataContext}"` und
  `x:DataType` des Listen-ViewModels; die Zeile kommt per
  `$parent[ListBoxItem].DataContext` als CommandParameter (siehe
  `ListenTabView.axaml`).
- **Lokaler Wert ueberschreibt Bindung:** Ein im Code gesetztes `IsVisible`
  ersetzt eine Bindung im XAML. Die Fusszeile in `MainView` wird deshalb ueber
  ein aeusseres `Panel` ausgeblendet; die Bindung an `KannZurueck` sitzt am
  inneren `Border`.
- **Testaussagen zu Texten** an die Anzeige anpassen: Texte mit Akzent-e
  stehen in Tests als `"Pok\u00e9mon"`.
- **Leere `Dictionary` mit `new()`** anlegen; ob ein leerer
  Sammlungsausdruck `[]` fuer `Dictionary` uebersetzt, ist nicht geprueft.
- **Android, Speichern-Dialog:** Android haengt die Dateiendung selbst an
  ("abc.zip.zip"). Deshalb wird dort der Name ohne `.zip` vorgeschlagen
  (`OperatingSystem.IsAndroid()` in `MainView.axaml.cs`). Eine vorhandene
  Datei wird dabei nicht ueberschrieben.
- **Testdaten nie mit den echten Nutzdaten ueberschreiben.**
  `PoGoExchange.Tests/Testdaten/` enthaelt bewusst die 11 Test-Pokemon; ein
  Schutztest meldet "Testdaten wurden ueberschrieben". Einmalige Skripte (z.B.
  das Kopieren der Testdaten) nicht erneut ausfuehren.
- **Inkrementeller Build und eingebettete Ressourcen:** Wird eine Datei durch
  eine mit aelterem Zeitstempel als die fertige DLL ersetzt (`cp -p`,
  Dateimanager mit erhaltenem Datum), bettet der inkrementelle Build sie nicht
  neu ein; Tests laufen dann mit dem alten Inhalt. Frisch heruntergeladene
  Dateien sind unkritisch. `test/Test_XUnit.sh` fuehrt deshalb vor jedem
  Testlauf `dotnet clean` aus (abschaltbar mit `SAUBER=0`). (Gemessen bei den
  Testdaten.)
- **Rider, Code-Cleanup:** Beim Formatieren ging in `SammelSucheTests` die
  Zuweisung `InGoVerfuegbar = true` verloren; 6 Tests lieferten 0 Eintraege.
  Ob Rider oder eine versehentliche Bearbeitung die Ursache war, ist nicht
  geklaert. Deshalb nur "Reformat Code" verwenden und danach inhaltliche
  Aenderungen mit `git diff -w --ignore-blank-lines` pruefen.
- **Rider und `.editorconfig`:** Unbekannte Schluessel meldet Rider
  ("Property ... not supported"). Ob ein Schluessel wirkt, zeigt der
  Code-Style-Dialog mit einem Verweis auf die `.editorconfig`. Wirksam:
  `resharper_csharp_wrap_lines`,
  `resharper_csharp_align_multiline_binary_expressions_chain`. Nicht
  unterstuetzt: `resharper_csharp_align_multiline_binary_expr`.
- **Git, Zwischenstand vormerken:** `git add -A` (grosses A) legt den Stand
  in den Index; danach zeigt `git diff` nur die neuen Aenderungen.
- **`Assert.All` bei leerer Liste** ist immer erfuellt. Wo Eintraege erwartet
  werden, vorher pruefen, dass die Liste nicht leer ist, mit einer Meldung,
  die im Testprotokoll "keine Daten" von "falsche Daten" unterscheidet
  (Beispiel: `SammelSucheTests.Vorlage_WirdVollstaendigUebernommen` mit
  `Assert.True(... .Count > 0, "Keine Eintraege angelegt ...")`). Die
  Meldung erscheint in `Test_XUnit.sh` unter "Fehlermeldung" (geprueft mit
  einem Gegentest).
- **`Test_XUnit.sh` baut Desktop und Android nicht mit.** Aendert sich etwas
  in `PoGoExchange.Desktop` oder `PoGoExchange.Android` (auch durch einen
  Cleanup, z.B. entfernte `using`), zusaetzlich `test/Build_Plattformen.sh`
  ausfuehren.
- **Rider "Fix in solution":** Die Umstellung auf Sammlungsausdruecke liess
  an einigen Stellen ungluecklich verteilte Zeilen zurueck (z.B. `:` allein
  auf einer Zeile, Leerzeile mitten im Ausdruck). Danach den Diff
  (`test/Diff_Export.sh`) auf solche Stellen durchsehen.
- **Rider:** Drag-and-Drop zwischen Projekten erzeugt Verweise statt
  Verschiebungen (mit `git mv` verschieben). "Unload Project" blendet nur aus.
- **Debug-Start auf Android** dauert lange; der Start ueber das App-Symbol
  ist schnell.
- **Neue `ApplicationId`** auf Android bedeutet neue App mit eigenem,
  leerem Datenordner.
- **Android, Bildschirmtastatur (gemessenes Verhalten auf dem Testgeraet):**
  Avalonia verkleinert das Fenster nicht, wenn die Tastatur erscheint
  (Fenster bleibt 411x891, Skalierung 2,63). `TopLevel.InputPane` liefert
  Zustand und verdeckten Bereich zuverlaessig (Tastatur Y=513,9, Hoehe
  329,5; endet bei 843,4 = Fenster minus Navigationsleiste 48). Die
  SafeArea betraegt oben 39,24 und unten 48. Antippen einer CheckBox
  schliesst die Tastatur.
- **NuGet-Restore haengt (Windows-Laptop):** In der NuGet-Konfiguration des
  Rechners steht ein nicht immer erreichbarer Firmenserver. Je Projekt
  einmal `dotnet restore <csproj> --source https://api.nuget.org/v3/index.json`,
  danach mit `--no-restore` bauen und testen.
- **Android-Signatur:** Updates ohne Deinstallation (und damit ohne Verlust
  der Listen) gehen nur mit demselben Schluessel. Debug-Builds nutzen
  `debug.keystore`; dieselbe Datei liegt auf dem Linux-Rechner und unter
  Windows in `%LOCALAPPDATA%\Xamarin\Mono for Android\`. Eine Kopie sicher
  ausserhalb der Rechner ablegen, nie ins Repository. Fuer eine Verteilung
  der App ist ein eigener Release-Schluessel mit Passwort noetig.
- **Linux, Endung ".Desktop":** Der Dateimanager haelt `PoGoExchange.Desktop` fuer
  eine Verknuepfung (`.desktop`) und meldet beim Doppelklick "Beim Starten der
  Anwendung ist ein Fehler aufgetreten". `Release_Bauen.sh` benennt die Datei
  deshalb im Linux-Paket in `PoGoExchange` um.
- **Android-Entwicklerregistrierung:** Google verlangt sie weltweit ab 2027
  (Monat nicht genannt, Stand 2026-12-26). Ohne sie brauchen Anwender den
  "Advanced Flow", beschrieben in der README ("Installation auf Android"). Der
  Ablauf dort stammt aus Googles Hilfe und Presseberichten, er ist nicht auf den
  eigenen Geraeten erprobt; vor jedem Release kurz gegenlesen. `adb` ist
  ausgenommen.
- **`adb install` auf dem S10** meldet "Incremental installation not
  allowed"; das ist harmlos, adb wechselt selbst auf den normalen Weg.
- **`Padding` der `MainView` nicht setzen:** Dort legt Avalonia auf Android
  den Abstand fuer Status- und Navigationsleiste ab (geschlossen aus der
  Beobachtung, nicht im Avalonia-Quelltext geprueft). Der erste Versuch setzte
  den Tastaturabstand dort und schob den Inhalt dauerhaft unter die
  Statusleiste (Zurueck-Button nicht mehr bedienbar). Eigene Abstaende
  deshalb als `Margin` am inneren `DockPanel` (`Inhalt`).

## 7. Umgebung und Werkzeuge

- Testgeraete Android: Samsung Galaxy S24 (Android 17, One UI 9.0) und als
  aelteres Geraet Galaxy S10 (Android 12).
- Zweitrechner: Windows-11-Laptop. Desktop (Debug, Release), Tests und
  Android (Debug) bauen dort fehlerfrei. Eingerichtet sind .NET SDK 11 mit
  Workload `android`, OpenJDK 21 (`winget install Microsoft.OpenJDK.21`) und
  das Android-SDK in `%LOCALAPPDATA%\Android\Sdk` (Target
  `InstallAndroidDependencies` wie unter Linux). Der Android-Build braucht
  dort `-p:AndroidSdkDirectory=...` und `-p:JavaSdkDirectory=...`; der erste
  dauerte rund 4 Minuten. Die Skripte in `test/` sind fuer Linux geschrieben.
- Entwicklungsrechner: Linux Mint 22.3, .NET SDK 10 in `~/.dotnet`, JDK 21,
  Android-SDK in `~/Android/Sdk`, Rider mit "Rider Android Support" und
  "AvaloniaRider". Einrichtung: `install/Entwicklungsumgebung_Linux.md`
  (Stand 2026-11-27: Tests, Skripte in `test/`, aktuelle Versionen). Der
  Ordner `install/Zusatz_fuer_Gerit` ist ein Protokoll der tatsaechlich
  ausgefuehrten Erstinstallation und wird nicht angeglichen.
- Repository: `~/DEV/3_PoGoExchange`, GitHub `GeritF/PoGoExchange` (SSH).
- Projekte unter `src/PoGoExchange/`: `PoGoExchange` (gemeinsam),
  `PoGoExchange.Desktop`, `PoGoExchange.Android`, `PoGoExchange.Tests`.
- Datenordner: Linux `~/.local/share/PoGoExchange`, Windows
  `%LOCALAPPDATA%\PoGoExchange`, Android
  `/data/user/0/com.GeritF.PoGoExchange/files/PoGoExchange`.
- Skripte im Ordner `test/`:
  - `Test_XUnit.sh`: Testlauf mit Auswertung pro Klasse.
  - `Build_Plattformen.sh`: baut Desktop- und Android-Projekt.
  - `Pruefung_Format.sh`: prueft die Formatierungsregeln (nur lesend).
  - `Diff_Export.sh`: schreibt alle Aenderungen nach
    `~/PoGoExchange_diff.txt` (ohne Parameter Vergleich mit dem Index, mit
    `head` mit dem letzten Commit); die Datei wird zur Auswertung
    hochgeladen.
  - `DatenAufsHandy.sh`: persoenliche Daten in die Debug-App kopieren
    (ueberschreibt sie).
- Release bauen (nur Linux): `bash verteilung/Release_Bauen.sh` fragt das Passwort
  ab, laesst die Tests laufen und legt APK, Windows-ZIP, Linux-Archiv und
  Pruefsummen in `../3c_Release_PoGoExchange/<Version>/` ab (neben dem
  Projektordner). Der Schluessel liegt in `../3b_Schluessel_PoGoExchange/`, nie
  im Repository. Das Skript bricht ab, wenn die APK nicht mit ihm signiert ist.
  Kommt eine Bibliothek hinzu, `LIZENZEN_DRITTER.txt` ergaenzen (bewusst UTF-8
  wegen der Eigennamen); das Skript haengt die Hinweise von .NET, SkiaSharp,
  HarfBuzzSharp und ANGLE an und legt die Datei den Paketen bei.
- Nutzdaten: die echten (1025 Pokemon) in `PoGoExchange/Nutzdaten/`;
  Testdaten (11 Pokemon) in `PoGoExchange.Tests/Testdaten/`. Persoenliche
  Beispieldaten nur im Datenordner, nicht im Repository.
- Datenpflege der Nutzdaten geschieht in eigenen Chats nach Gerits
  Arbeitsanweisung `NUTZDATEN_PFLEGE.md`. Sie und die Prueflisten
  (`zu_pruefen_ingo.csv`, `zu_pruefen_formen.csv`) liegen lokal im Ordner
  `Nutzdaten_Pflege/` im Projektverzeichnis, sind aber per `.gitignore`
  ausgeschlossen (nicht im Repository, nicht im Arbeitsstand-ZIP). Regeln:
  GUIDs nie neu erzeugen, vorhandene Zeilen nur aendern; Shiny nur bei
  sicherem Beleg.

## 8. Glossar

| Begriff            | Bedeutung                                                    |
|--------------------|--------------------------------------------------------------|
| Habe ich           | "Fertig"-Liste: vorhandene Exemplare, Zeilen mit Anzahl      |
| Suche ich          | Ziele mit Anzahl; Fortschritt aus "Habe ich" berechnet       |
| Habe ich ueber     | Tauschbare Pokemon, ohne Anzahl, ohne Glueck und 100er       |
| Zeile              | Ein Datensatz; gleiche Merkmale bilden genau eine Zeile      |
| Ziel               | Waehlbare Form oder "Form beliebig" beim Anlegen             |
| Form beliebig      | Suche ohne bestimmte Form (`FormGuid` leer), nur "Suche ich" |
| 1:1                | Man wuerde dasselbe Pokemon im Tausch zurueckgeben           |
| Erhalten           | Erfolgreichen Tausch aus "Suche ich" nach "Habe ich" buchen  |
| Entwickeln         | Ein Exemplar auf eine andere Form umstellen                  |
| Hochziehen         | Beim Entwickeln eine Suchzeile auf die neue Form mitnehmen   |
| passt / pruefen    | Ergebnis des Merkmalsvergleichs mit einer fremden Liste      |
| Nutzdaten          | Pokemon, Formen, Regionen, Schreibweisen; mit dem Programm   |
| + Mehrere          | Viele Suchzeilen auf einmal anlegen (intern `SammelSuche`)   |
| Schreibweise       | Abweichende Schreibung in fremden Listen (schreibweisen.csv) |
| Hinweis (Import)   | Uebernommene, aber auffaellige Zeile einer fremden Liste     |
| Einstellungen      | Schluessel-Wert-Paare in einstellungen.csv (z.B. Kopftext)   |
| Eigenes Pokemon    | Selbst angelegtes Pokemon mit freier Dex-Nummer              |
| Shiny-Freischaltung| Selbst als "Shiny verfuegbar" markierte offizielle Form      |
| Formgruppe         | Mehrere Formen eines Pokemon in einer Zeile des Tauschtexts  |
| Normalform         | Name der Grundform (leerer Formtext) in Formgruppen          |
| Regionsfilter      | Auswahl "Region" unter dem Suchfeld (Dex- oder Form-Region)  |
| Eigene Listen      | Export/Import aller eigenen Daten als Datei (Exportpaket)    |
| Sicherung          | ZIP der eigenen Daten in `sicherungen/`, mit Aufraeumregeln  |
| .bak_N             | Kopie einer Datei vor einer Reparatur beim Laden             |

## 9. ToDo-Liste

### Als Naechstes

- Derzeit keine Punkte. Der Design-Umbau ist eingebaut (siehe "Seitenrahmen und
  Design"). Weiter gilt "Performance vor Schoen": Stile ressourcenschonend
  halten, kein Komponentenpaket, das das Projekt stark vergroessert (z.B. auf
  100 MB).

### Spaeter

- Derzeit keine Punkte.

### Sehr viel spaeter

- **WLAN-Abgleich und Verteilung** (Phasen 5 und 6) sind zurueckgestellt;
  der Austausch per Datei (Eigene Listen exportieren/importieren) reicht
  vorerst. Fuer spaeter:
  - WLAN-Abgleich: ersetzt auf dem Zielgeraet alles (wie der Import), mit
    Rueckfrage "Wirklich ersetzen?"; gleiche Paket- und Versionsregeln.
  - Vorher Testprogramm fuer Ports, Berechtigungen und Broadcast.
  - Verteilung (Windows und Android); der Windows-Build selbst funktioniert.
- **Update der Nutzdaten fuer offiziell entfernte Formen** (archivieren und
  nach `eigene_formen.csv` uebernehmen). Bisher wurde nie eine offizielle
  Form entfernt; erst bauen, wenn der Fall eintritt.

### Ideen fuer spaeter

- **Tauschlisten direkt austauschen:** vor Ort per Bluetooth von Handy zu Handy
  oder per WLAN (Handy und PC, Handy und Handy), statt den Text ueber einen
  Messenger zu schicken. Anders als der WLAN-Abgleich oben ersetzt das keine
  eigenen Daten, sondern uebergibt nur die Tauschliste zum Abgleichen.
- **Berechtigung INTERNET** im Android-Manifest bleibt deshalb bestehen: Sie wird
  heute nicht genutzt, Verbindungen per WLAN brauchen sie aber. Bluetooth braucht
  eigene Berechtigungen. Kommt der Austausch, den Abschnitt "Rechtliche Hinweise"
  der README pruefen.
- **APK verkleinern:** Sie enthaelt auch die Fassung fuer x86_64, die fast nur
  Emulatoren nutzen. Ohne sie waere die APK statt 50 MB etwa halb so gross. Auf
  die Startzeit hat das voraussichtlich keinen Einfluss, denn das Handy laedt nur
  die passende Fassung.

### Aufraeumen bei Gelegenheit

Hier werden kleine Aufraeumpunkte gesammelt, die waehrend anderer Runden
auffallen (z.B. Hinweise aus dem Hauptchat), und bei passender Gelegenheit
nebenbei erledigt.

- Android: Unter dem App-Symbol steht "PoGoExchange.Android" statt "PoGoExchange"
  (`Label` in `MainActivity.cs`).
