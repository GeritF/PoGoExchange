using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace PoGoExchange.Services;

// Eine eingelesene Zeile einer fremden Tauschliste.
// Die Merkmale stehen in den geerbten Spalten von ListenEintrag.
public sealed class ImportEintrag : ListenEintrag
{
  public string Abschnitt { get; set; } = "";
  public int DexNr { get; set; }
  public int ZeilenNummer { get; set; }
  public string Zeile { get; set; } = "";

  // Kopie mit anderer Form (Formgruppen ergeben mehrere Eintraege je Zeile)
  internal ImportEintrag MitForm(Guid formGuid)
  {
    var kopie = (ImportEintrag)MemberwiseClone();
    kopie.FormGuid = formGuid;
    return kopie;
  }
}

// Eine Zeile, die nicht zugeordnet werden konnte
public sealed record ImportFehler(int ZeilenNummer, string Zeile, string Grund);

// Eine uebernommene Zeile, die aber auffaellig war (z.B. Dex-Nummer passt
// nicht zum Namen)
public sealed record ImportHinweis(int ZeilenNummer, string Zeile, string Text);

public sealed class ImportErgebnis
{
  public required IReadOnlyList<ImportEintrag> Eintraege { get; init; }
  public required IReadOnlyList<ImportFehler> Fehler { get; init; }
  public IReadOnlyList<ImportHinweis> Hinweise { get; init; } = [];
}

public static class TauschlistenImport
{
  // Hoechstens so viele Woerter bilden einen Namen (z.B. "Ho Oh", "Typ Null")
  private const int MaxNamensWoerter = 3;

  // Hoechstens so viele Woerter hat eine Ueberschrift ohne Doppelpunkt
  // ("Biete Shinys"); laengere Zeilen sind Text, z.B. eine Begruessung
  private const int MaxUeberschriftWoerter = 3;

  // Aufzaehlungszeichen: - * Punkt (U+2022) Gedankenstrich (U+2013)
  // Mittelpunkt (U+00B7)
  private const string Aufzaehlung = "[-*\u2022\u2013\u00b7]";

  // Eintragszeile: optionales Aufzaehlungszeichen, dann #DexNr und Rest
  private static readonly Regex EintragMuster = new(
    "^(?:" + Aufzaehlung + @"\s*)?#(\d{1,5})\s+(.+)$",
    RegexOptions.CultureInvariant);

  // Eintragszeile ohne Dex-Nummer: Aufzaehlungszeichen und Text mit
  // mindestens einem Buchstaben (eine Trennlinie "-----" ist kein Eintrag)
  private static readonly Regex AufzaehlungMuster = new(
    "^" + Aufzaehlung + @"\s*(.*\p{L}.*)$",
    RegexOptions.CultureInvariant);

  // "1:1" oder "1 zu 1" in einer Ueberschrift
  private static readonly Regex EinsZuEinsMuster = new(
    @"1\s*(?::|zu)\s*1",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // "1:1" als Kennzeichen an einem Eintrag, auch "(1:1)", "[1:1]" oder
  // "1 zu 1", z.B. "- Icognito T Shiny (1:1)"
  private static readonly Regex EinsZuEinsKennzeichen = new(
    @"(?<![\p{L}\p{N}])[\(\[]?1\s*(?::|zu)\s*1[\)\]]?(?![\p{L}\p{N}])",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // True, wenn der Text "1:1" bzw. "1 zu 1" enthaelt (auch fuer Pruefungen
  // ausserhalb des Imports, z.B. Namen eigener Pokemon)
  internal static bool HatEinsZuEinsKennzeichen(string text)
  {
    return EinsZuEinsKennzeichen.IsMatch(text);
  }

  // Runde Klammer mit Inhalt im ersten Teil (Kandidat fuer eine Formgruppe)
  private static readonly Regex GruppenKlammer = new(
    @"\(([^()]*)\)",
    RegexOptions.CultureInvariant);

  // Erstes Wort und Rest, getrennt durch Bindestrich oder Leerzeichen
  // ("Galar-Smogmog", "Hisui Fukano"); das Wort wird auf eine Region geprueft
  private static readonly Regex RegionsVorsilbe = new(
    @"^\s*(\p{L}+)[\s-]+(.+)$",
    RegexOptions.CultureInvariant);

  // Angehaengtes "Form" hinter einem Regionsnamen ("Alola-Form", "Galar Form")
  private static readonly Regex FormZusatz = new(
    @"[\s-]*form$",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // Teil, der mit "alle" beginnt ("alle", "alle ausser Rot")
  private static readonly Regex GruppenAnfang = new(
    @"^\s*alle\b",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // Trennt eine Ueberschrift in Woerter (Satzzeichen und Sternchen entfallen)
  private static readonly Regex WortTrenner = new(
    @"[^\p{L}\p{N}]+",
    RegexOptions.CultureInvariant);

  // Klammer direkt nach einem Wort, z.B. "Nidoran(w)": davor trennen
  private static readonly Regex KlammerMuster = new(
    @"(?<=\S)(?=[\(\[])",
    RegexOptions.CultureInvariant);

  // Zaehler "(1/3)" am Zeilenende
  private static readonly Regex ZaehlerMuster = new(
    @"\s*\(\d+/\d+\)$",
    RegexOptions.CultureInvariant);

  // Zaehlbedingungen "[Glueck, 100er]" am Zeilenende
  private static readonly Regex BedingungenMuster = new(
    "\\s*\\[[^\\[\\]\"]*\\]$",
    RegexOptions.CultureInvariant);

  public static ImportErgebnis Einlesen(Katalog katalog, string text)
  {
    var eintraege = new List<ImportEintrag>();
    var fehler = new List<ImportFehler>();
    var hinweise = new List<ImportHinweis>();

    // Ohne (erkannte) Ueberschrift gilt "fehlt"
    var abschnitt = Tauschliste.AbschnittFehlt;

    var zeilen = text.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
    for (var i = 0; i < zeilen.Length; i++)
    {
      var nummer = i + 1;
      var zeile = TextBereinigung.Bereinigen(zeilen[i]);
      if (zeile == "")
      {
        continue;
      }

      // Zeile mit #DexNr: immer ein Eintrag
      var dexNr = 0;
      string rest;
      var treffer = EintragMuster.Match(zeile);
      if (treffer.Success)
      {
        dexNr = int.Parse(treffer.Groups[1].Value, CultureInfo.InvariantCulture);
        rest = treffer.Groups[2].Value;
      }
      else if (IstUeberschrift(katalog, zeile))
      {
        abschnitt = AbschnittAusUeberschrift(katalog, zeile);
        continue;
      }
      else if (AufzaehlungMuster.Match(zeile) is { Success: true } aufzaehlung)
      {
        rest = aufzaehlung.Groups[1].Value;
      }
      else
      {
        // Sonstiger Text (z.B. Begruessung) wird ignoriert
        continue;
      }

      var eintrag = new ImportEintrag
      {
        Abschnitt = abschnitt,
        DexNr = dexNr,
        ZeilenNummer = nummer,
        Zeile = zeile
      };

      var grund = Auswerten(katalog, eintrag, rest, out var hinweis, out var weitere);
      if (grund != null)
      {
        fehler.Add(new ImportFehler(nummer, zeile, grund));
        continue;
      }

      if (hinweis != null)
      {
        hinweise.Add(new ImportHinweis(nummer, zeile, hinweis));
      }

      eintraege.Add(eintrag);
      eintraege.AddRange(weitere);
    }

    return new ImportErgebnis { Eintraege = eintraege, Fehler = fehler, Hinweise = hinweise };
  }

  // Ueberschrift ist eine Zeile, die mit ":" endet, oder eine kurze Zeile
  // ohne Pokemon-Namen, die "1:1" oder ein Abschnittswort enthaelt
  // ("Suche", "*Biete Shinys*"). Gilt auch fuer Zeilen mit
  // Aufzaehlungszeichen ("- Biete:").
  private static bool IstUeberschrift(Katalog katalog, string zeile)
  {
    if (zeile.EndsWith(':'))
    {
      return true;
    }

    // "1:1" bzw. "1 zu 1" zaehlt nicht als Wort ("Tausche 1 zu 1")
    var einsZuEins = EinsZuEinsMuster.IsMatch(zeile);
    var woerter = Woerter(EinsZuEinsMuster.Replace(zeile, " "));
    if (woerter.Count > MaxUeberschriftWoerter)
    {
      return false;
    }

    if (woerter.Any(w => katalog.PokemonZuSchreibweise(w) != null))
    {
      return false;
    }

    return einsZuEins || woerter.Any(w => katalog.Schreibweisen.Abschnitt(w) != null);
  }

  // "1:1" irgendwo in der Ueberschrift ergibt "1:1", sonst entscheidet das
  // erste Abschnittswort von links ("Biete" -> abzugeben); ohne Abschnittswort
  // gilt "fehlt". Die Region in der Ueberschrift wird nicht ausgewertet.
  private static string AbschnittAusUeberschrift(Katalog katalog, string zeile)
  {
    if (EinsZuEinsMuster.IsMatch(zeile))
    {
      return Tauschliste.AbschnittEinsZuEins;
    }

    foreach (var wort in Woerter(zeile))
    {
      var abschnitt = katalog.Schreibweisen.Abschnitt(wort);
      if (abschnitt != null)
      {
        return abschnitt;
      }
    }

    return Tauschliste.AbschnittFehlt;
  }

  private static List<string> Woerter(string zeile)
  {
    return [.. WortTrenner.Split(zeile).Where(w => w != "")];
  }

  // Wertet den Text nach "#DexNr" aus.
  // Liefert null bei Erfolg, sonst den Grund fuer die Fehlerliste. Der Name
  // hat Vorrang vor der Dex-Nummer; passt die Nummer nicht dazu, wird der
  // Eintrag uebernommen und hinweis gesetzt.
  private static string? Auswerten(
    Katalog katalog,
    ImportEintrag eintrag,
    string rest,
    out string? hinweis,
    out List<ImportEintrag> weitere)
  {
    hinweis = null;
    weitere = [];
    rest = ZaehlerMuster.Replace(rest, "");
    // Zaehlbedingungen wie "[Glueck]" entfallen; eine eckige Klammer, die ein
    // Merkmalswort ist (z.B. "[m]"), bleibt stehen; enthaelt sie "1:1"
    // (z.B. "[Glueck, 1:1]"), bleibt nur das Kennzeichen "1:1"
    rest = BedingungenMuster.Replace(
      rest,
      treffer => EinsZuEinsKennzeichen.IsMatch(treffer.Value)
        ? " 1:1"
        : katalog.Schreibweisen.Merkmal(treffer.Value.Trim()) == null ? "" : treffer.Value);
    var teile = AnTrennernZerlegen(rest);

    // "1:1" an der Zeile selbst (statt in der Ueberschrift): Kennzeichen
    // herausnehmen, der Eintrag gilt als 1:1 (zugleich Angebot und Suche)
    var mitKennzeichen = teile.Any(t => EinsZuEinsKennzeichen.IsMatch(t));
    if (mitKennzeichen)
    {
      eintrag.Abschnitt = Tauschliste.AbschnittEinsZuEins;
      teile =
      [
        .. teile
          .Select(t => TextBereinigung.Bereinigen(EinsZuEinsKennzeichen.Replace(t, " ")))
          .Where((t, index) => index == 0 || t != "")
      ];
    }

    // Formgruppe ("Purmel (Frost, Polar)" oder Teil "alle ausser Rot")
    var gruppe = GruppeHerausnehmen(katalog, teile);

    // Erster Teil: Name, optional gefolgt von der Form; Merkmalswoerter
    // duerfen darin an beliebiger Stelle stehen ("Weibliches Quabbel")
    var kopfFehler = KopfAufbereiten(katalog, eintrag, teile[0], out var kopf);
    if (kopfFehler != null)
    {
      return kopfFehler;
    }

    var (pokemon, formText) = NameUndForm(katalog, kopf, eintrag.DexNr);

    // Region als Vorsilbe ("Galar-Smogmog", "Hisui Fukano", "Kanto-Voltoball"),
    // nur wenn der Name ohne sie nicht erkannt wird
    string? regionVorsilbe = null;
    if (pokemon == null)
    {
      var vorsilbe = RegionsVorsilbe.Match(kopf);
      if (vorsilbe.Success && Regionsname(katalog, vorsilbe.Groups[1].Value) is { } vorRegion)
      {
        (pokemon, formText) = NameUndForm(katalog, vorsilbe.Groups[2].Value, eintrag.DexNr);
        regionVorsilbe = pokemon == null ? null : vorRegion;
      }
    }
    if (pokemon == null)
    {
      if (eintrag.DexNr == 0)
      {
        return "Name nicht erkannt";
      }

      var zurNummer = katalog.PokemonZuDex(eintrag.DexNr);
      return zurNummer == null
        ? $"Dex-Nummer {eintrag.DexNr} unbekannt"
        : $"Name passt nicht zu #{eintrag.DexNr} ({zurNummer.Name})";
    }

    // Ohne Dex-Nummer (0) gibt es nichts zu vergleichen
    if (eintrag.DexNr != 0 && pokemon.DexNr != eintrag.DexNr)
    {
      var verwendet = $"verwendet: #{pokemon.DexNr} {pokemon.Name}";
      hinweis = katalog.PokemonZuDex(eintrag.DexNr) == null
        ? $"Dex-Nummer {eintrag.DexNr} unbekannt, {verwendet}"
        : $"Nummer #{eintrag.DexNr} passt nicht zum Namen, {verwendet}";
    }

    eintrag.DexNr = pokemon.DexNr;

    var region = "";
    var formBeliebig = false;
    foreach (var teil in teile.Skip(1))
    {
      var teilFehler = MerkmalUebernehmen(katalog, eintrag, teil, ref region, ref formBeliebig);
      if (teilFehler != null)
      {
        return teilFehler;
      }
    }

    if (regionVorsilbe != null)
    {
      if (region != "" && region != regionVorsilbe)
      {
        return $"Widerspr\u00fcchliche Regionen: {regionVorsilbe} und {region}";
      }

      region = regionVorsilbe;
    }

    // Ist der Formtext ein Regionsname ("Raichu Alola"), gilt er als Region
    var regionImText = formText == "" ? null : Regionsname(katalog, formText);
    if (regionImText != null && (region == "" || region == regionImText))
    {
      region = regionImText;
      formText = "";
    }

    var artGeschlecht = katalog.Schreibweisen.ArtGeschlecht(pokemon);
    if (
      artGeschlecht != Geschlecht.Unbestimmt &&
      eintrag.Geschlecht != Geschlecht.Unbestimmt &&
      eintrag.Geschlecht != artGeschlecht
    )
    {
      return $"Geschlecht passt nicht zu {pokemon.Name}";
    }

    eintrag.PokemonGuid = pokemon.Guid;

    if (gruppe != null)
    {
      // Die Region der Dex-Nummer meint die normalen Formen ("Purmel (Kalos)")
      if (region == katalog.RegionZuDex(pokemon.DexNr))
      {
        region = "";
      }

      if (formBeliebig || formText != "" || region != "")
      {
        return "Formgruppe zusammen mit Form, Region oder Form (beliebig) angegeben";
      }

      var (formen, gruppenFehler) =
        FormGruppen.Aufloesen(katalog, pokemon.Guid, eintrag.Shiny, gruppe);
      if (gruppenFehler != null)
      {
        return gruppenFehler;
      }

      eintrag.FormGuid = formen[0].Guid;
      weitere = [.. formen.Skip(1).Select(f => eintrag.MitForm(f.Guid))];
      return null;
    }

    if (formBeliebig)
    {
      if (formText != "" || region != "")
      {
        return "Form (beliebig) zusammen mit Form oder Region angegeben";
      }

      eintrag.FormGuid = Guid.Empty;
      return null;
    }

    var form = katalog.FormZuSchreibweise(pokemon.Guid, formText, region);
    if (
      form == null &&
      region == katalog.RegionZuDex(pokemon.DexNr) &&
      !HatFormMitRegion(katalog, pokemon, region)
    )
    {
      // Die Region der Dex-Nummer ("Mauzi (Kanto)") meint die normale Form.
      // Jede andere Region ohne passende Form bleibt ein Fehler, auch "Kanto"
      // bei einem Pokemon aus einer anderen Region ("Laschoking (Kanto)"),
      // damit solche Angaben in fremden Listen auffallen.
      form = katalog.FormZuSchreibweise(pokemon.Guid, formText, "");
    }

    if (form == null)
    {
      return $"Form nicht gefunden: {pokemon.Name}, Form '{formText}', Region '{region}'";
    }

    eintrag.FormGuid = form.Guid;
    return null;
  }

  // Erkennt im ersten Teil den Namen, der Rest ist der Form-Text. Ein Name
  // darf in fremden Listen auf bis zu MaxNamensWoerter Woerter verteilt sein
  // ("Ho Oh"); Pokemon-Namen selbst enthalten keine Leerzeichen. Passen
  // mehrere Laengen (z.B. "Porygon" und "Porygon 2"), gewinnt die zur
  // Dex-Nummer passende, sonst die laengste.
  private static (Pokemon? Pokemon, string FormText) NameUndForm(
    Katalog katalog,
    string kopf,
    int dexNr)
  {
    var woerter = kopf.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
    Pokemon? gefunden = null;
    var anzahl = 0;
    for (var n = Math.Min(MaxNamensWoerter, woerter.Length); n >= 1; n--)
    {
      var pokemon = katalog.PokemonZuSchreibweise(string.Join(" ", woerter.Take(n)));
      if (pokemon == null)
      {
        continue;
      }

      if (gefunden == null || pokemon.DexNr == dexNr)
      {
        gefunden = pokemon;
        anzahl = n;
      }

      if (pokemon.DexNr == dexNr)
      {
        break;
      }
    }

    return gefunden == null
      ? (null, "")
      : (gefunden, string.Join(" ", woerter.Skip(anzahl)));
  }

  // Nimmt eine Formgruppe aus den Teilen und liefert ihren Text (ohne
  // Klammern), sonst null: im ersten Teil eine runde Klammer, die kein
  // Merkmalswort ist ("Purmel (Frost, Polar)", nicht "Quabbel (w)"), oder ein
  // eigener Teil, der mit "alle" beginnt oder "," bzw. "/" enthaelt (nicht in
  // Anfuehrungszeichen, also nicht Kostuem oder Hintergrund)
  private static string? GruppeHerausnehmen(Katalog katalog, List<string> teile)
  {
    // Region in Klammern ("Raichu (Alola)", "(Galar-Form)") wird ein eigener
    // Teil, wie "Raichu - Alola"; von hinten, damit die Positionen stimmen
    foreach (var klammer in GruppenKlammer.Matches(teile[0]).Reverse())
    {
      var regionsname = Regionsname(katalog, klammer.Groups[1].Value);
      if (regionsname != null)
      {
        teile[0] = TextBereinigung.Bereinigen(teile[0].Remove(klammer.Index, klammer.Length));
        teile.Add(regionsname);
      }
    }

    foreach (Match klammer in GruppenKlammer.Matches(teile[0]))
    {
      var inhalt = klammer.Groups[1].Value.Trim();
      if (inhalt == "" || katalog.Schreibweisen.Merkmal(klammer.Value) != null)
      {
        continue;
      }

      teile[0] = TextBereinigung.Bereinigen(teile[0].Remove(klammer.Index, klammer.Length));
      return inhalt;
    }

    for (var i = 1; i < teile.Count; i++)
    {
      var teil = teile[i];
      if (
        !teil.Contains('"') &&
        (GruppenAnfang.IsMatch(teil) || teil.Contains('/') || teil.Contains(','))
      )
      {
        teile.RemoveAt(i);
        return teil;
      }
    }

    return null;
  }

  private static bool HatFormMitRegion(Katalog katalog, Pokemon pokemon, string region)
  {
    return katalog.FormenZuPokemon(pokemon.Guid)
      .Any(f => string.Equals(f.Region, region, StringComparison.OrdinalIgnoreCase));
  }

  // Regionsname zu "Alola", "Alola-Form", "Alola Form"; sonst null
  private static string? Regionsname(Katalog katalog, string text)
  {
    var ohneForm = FormZusatz.Replace(text.Trim(), "");
    return ohneForm == "" ? null : katalog.RegionsnameFinden(ohneForm);
  }

  // Bereitet den ersten Teil auf: Pokemon mit Geschlecht in der Art (Nidoran)
  // werden zu ihrem Namen aufgeloest, Merkmalswoerter (siehe Schreibweisen)
  // an beliebiger Stelle herausgenommen und gesetzt. kopf enthaelt danach
  // nur noch Name und Form. Liefert null oder den Grund fuer die Fehlerliste.
  // Sicher, weil Namen keine Leerzeichen und Formtexte keine Klammern und
  // keine Merkmalswoerter enthalten (NutzdatenTests).
  private static string? KopfAufbereiten(
    Katalog katalog,
    ImportEintrag eintrag,
    string text,
    out string kopf)
  {
    kopf = "";
    var schreibweisen = katalog.Schreibweisen;
    var woerter = KlammerMuster.Replace(text, " ")
      .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
      .ToList();

    for (var i = 0; i < woerter.Count; i++)
    {
      if (!schreibweisen.HatGeschlechtsRegel(woerter[i]))
      {
        continue;
      }

      var (index, geschlecht) = GeschlechtDaneben(schreibweisen, woerter, i);
      var pokemon = index < 0 ? null : schreibweisen.PokemonMitGeschlecht(woerter[i], geschlecht);
      if (pokemon == null)
      {
        continue;
      }

      woerter[i] = pokemon.Name;
      woerter.RemoveAt(index);
      break;
    }

    var rest = new List<string>();
    foreach (var wort in woerter)
    {
      var merkmal = schreibweisen.Merkmal(wort);
      if (merkmal == null)
      {
        rest.Add(wort);
        continue;
      }

      var fehler = MerkmalSetzen(eintrag, merkmal.Value);
      if (fehler != null)
      {
        return fehler;
      }
    }

    kopf = string.Join(" ", rest);
    return null;
  }

  // Geschlechtswort direkt nach dem Namen (dort auch "w" und "m") oder
  // direkt davor ("Weibliches Nidoran"); Index -1, wenn keins
  private static (int Index, Geschlecht Geschlecht) GeschlechtDaneben(
    Schreibweisen schreibweisen,
    List<string> woerter,
    int name)
  {
    if (name + 1 < woerter.Count)
    {
      var danach = schreibweisen.GeschlechtZuWort(woerter[name + 1], kurzErlaubt: true);
      if (danach != Geschlecht.Unbestimmt)
      {
        return (name + 1, danach);
      }
    }

    if (name > 0)
    {
      var davor = schreibweisen.GeschlechtZuWort(woerter[name - 1], kurzErlaubt: false);
      if (davor != Geschlecht.Unbestimmt)
      {
        return (name - 1, davor);
      }
    }

    return (-1, Geschlecht.Unbestimmt);
  }

  // Setzt ein Merkmal; ein widerspruechliches Geschlecht ist ein Fehler
  private static string? MerkmalSetzen(ImportEintrag eintrag, MerkmalWort merkmal)
  {
    switch (merkmal)
    {
      case MerkmalWort.Shiny:
        eintrag.Shiny = true;
        return null;
      case MerkmalWort.Dynamax:
        eintrag.Dynamax = DynamaxStufe.Dynamax;
        return null;
      case MerkmalWort.Gigadynamax:
        eintrag.Dynamax = DynamaxStufe.Gigadynamax;
        return null;
      case MerkmalWort.Weiblich:
        return GeschlechtSetzen(eintrag, Geschlecht.Weiblich);
      case MerkmalWort.Maennlich:
        return GeschlechtSetzen(eintrag, Geschlecht.Maennlich);
      default:
        return null;
    }
  }

  private static string? GeschlechtSetzen(ImportEintrag eintrag, Geschlecht geschlecht)
  {
    if (eintrag.Geschlecht != Geschlecht.Unbestimmt && eintrag.Geschlecht != geschlecht)
    {
      return "Geschlecht widerspr\u00fcchlich angegeben";
    }

    eintrag.Geschlecht = geschlecht;
    return null;
  }

  // Erkennt einen Bestandteil und setzt das passende Merkmal, die Region
  // oder "Form beliebig". Liefert null oder den Grund fuer die Fehlerliste.
  private static string? MerkmalUebernehmen(
    Katalog katalog,
    ImportEintrag eintrag,
    string teil,
    ref string region,
    ref bool formBeliebig)
  {
    if (Gleich(teil, EintragText.TextForm + " " + EintragText.TextBeliebig))
    {
      formBeliebig = true;
      return null;
    }

    // Shiny, Geschlecht, Dynamax: eigene Texte und Schreibweisen
    var merkmal = katalog.Schreibweisen.Merkmal(teil);
    if (merkmal != null)
    {
      return MerkmalSetzen(eintrag, merkmal.Value);
    }

    if (TextMerkmalLesen(teil, EintragText.TextKostuem, out var kostuem))
    {
      eintrag.KostuemAktiv = true;
      eintrag.KostuemText = kostuem;
      return null;
    }

    if (TextMerkmalLesen(teil, EintragText.TextHintergrund, out var hintergrund))
    {
      eintrag.HintergrundAktiv = true;
      eintrag.HintergrundText = hintergrund;
      return null;
    }

    var regionsname = Regionsname(katalog, teil);
    if (regionsname != null)
    {
      region = regionsname;
      return null;
    }

    return $"Unbekannter Bestandteil: {teil}";
  }

  // "Kostuem (beliebig)" ergibt "", "Kostuem: \"Partyhut\"" ergibt "Partyhut"
  private static bool TextMerkmalLesen(string teil, string bezeichnung, out string beschreibung)
  {
    beschreibung = "";
    if (Gleich(teil, bezeichnung + " " + EintragText.TextBeliebig))
    {
      return true;
    }

    var praefix = bezeichnung + ": \"";
    if (
      teil.Length > praefix.Length &&
      teil.StartsWith(praefix, StringComparison.OrdinalIgnoreCase) &&
      teil.EndsWith('"'))
    {
      var innen = teil.Substring(praefix.Length, teil.Length - praefix.Length - 1);
      beschreibung = TextBereinigung.Bereinigen(innen);
      return true;
    }

    return false;
  }

  // Zerlegt an " - ", aber nicht innerhalb von Anfuehrungszeichen
  private static List<string> AnTrennernZerlegen(string text)
  {
    var trenner = EintragText.Trenner;
    var teile = new List<string>();
    var aktuell = new StringBuilder();
    var inAnfuehrung = false;

    for (var i = 0; i < text.Length; i++)
    {
      if (!inAnfuehrung && string.CompareOrdinal(text, i, trenner, 0, trenner.Length) == 0)
      {
        teile.Add(TextBereinigung.Bereinigen(aktuell.ToString()));
        aktuell.Clear();
        i += trenner.Length - 1;
        continue;
      }

      if (text[i] == '"')
      {
        inAnfuehrung = !inAnfuehrung;
      }

      aktuell.Append(text[i]);
    }

    teile.Add(TextBereinigung.Bereinigen(aktuell.ToString()));
    return teile;
  }

  private static bool Gleich(string a, string b)
  {
    return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
  }
}
