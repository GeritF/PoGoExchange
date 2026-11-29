using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace PoGoExchange.Services;

// Ein Eintrag, der nicht exportiert werden konnte (z.B. unbekannte Form)
public sealed record ExportFehler(string Liste, Guid EintragGuid, Guid FormGuid, string Meldung);

public sealed class TauschlistenErgebnis
{
  public required string Text { get; init; }
  public required IReadOnlyList<ExportFehler> Fehler { get; init; }
}

public static class Tauschliste
{
  internal const string AbschnittEinsZuEins = "1:1";
  internal const string AbschnittFehlt = "fehlt";
  internal const string AbschnittAbzugeben = "abzugeben";
  // Kennzeichen in den Listen der App; im Tauschtext stehen Glueck und 100er nicht
  internal const string TextGlueck = "Gl\u00fccks";
  internal const string TextHundert = "100er";

  // Trennlinie vor "Abzugeben"; wird beim Einlesen wie anderer Text ignoriert
  internal const string Trennlinie = "--------------------";

  private static readonly string[] Abschnitte =
  [
    AbschnittEinsZuEins,
    AbschnittFehlt,
    AbschnittAbzugeben
  ];

  // Gliederung: "1:1" und "fehlt" nach Region (siehe Katalog), "Abzugeben"
  // ohne Region gesammelt am Ende; jeweils nach Dex-Nummer und Text sortiert.
  // Leere Abschnitte und Regionen entfallen. Ungueltige Eintraege (siehe
  // Konsistenz) erscheinen nicht im Text, sondern in der Fehlerliste.
  // "Habe ich" wird fuer die Zaehler gebraucht.
  // kopftext und fusstext (aus einstellungen.csv) umrahmen die Liste, siehe
  // MitKopfUndFuss.
  public static TauschlistenErgebnis Erzeugen(
    Katalog katalog,
    IEnumerable<SucheEintrag> suche,
    IEnumerable<HabeEintrag> habe,
    IEnumerable<UeberEintrag> ueber,
    string kopftext = "",
    string fusstext = "")
  {
    var fehler = new List<ExportFehler>();
    var gueltigeSuche = NurGueltige(katalog, suche, ListenNamen.Suche, false, fehler);
    var gueltigeUeber = NurGueltige(katalog, ueber, ListenNamen.Ueber, true, fehler);

    List<ExportZeile> zeilen =
    [
      .. SuchZeilenFuerExport(katalog, gueltigeSuche, habe),
      .. UeberZeilenFuerExport(katalog, gueltigeUeber)
    ];
    zeilen = FormenGruppieren(katalog, zeilen);

    return new TauschlistenErgebnis
    {
      Text = MitKopfUndFuss(Formatieren(katalog, zeilen), kopftext, fusstext),
      Fehler = fehler
    };
  }

  // Kopftext vor und Fusstext nach der Liste, jeweils durch eine Leerzeile
  // getrennt; leere Texte entfallen. Ist die Liste leer, bleibt der Text leer
  // (ein Rahmen ohne Liste ergibt keine Tauschliste).
  private static string MitKopfUndFuss(string liste, string kopftext, string fusstext)
  {
    if (liste == "")
    {
      return "";
    }

    List<string> teile = [kopftext.Trim(), liste.TrimEnd('\n'), fusstext.Trim()];
    return string.Join("\n\n", teile.Where(t => t != "")) + "\n";
  }

  // Liefert die gueltigen Eintraege (Pruefung: Konsistenz.EintragPruefen);
  // jeder ungueltige wird stattdessen als ExportFehler in fehler eingetragen
  private static List<T> NurGueltige<T>(
    Katalog katalog,
    IEnumerable<T> eintraege,
    string liste,
    bool formPflicht,
    List<ExportFehler> fehler)
    where T : ListenEintrag
  {
    var gueltig = new List<T>();
    foreach (var eintrag in eintraege)
    {
      var grund = Konsistenz.EintragPruefen(katalog, eintrag, formPflicht);
      if (grund != null)
      {
        fehler.Add(new ExportFehler(liste, eintrag.Guid, eintrag.FormGuid, grund));
        continue;
      }

      gueltig.Add(eintrag);
    }

    return gueltig;
  }

  // Nur fuer bereits gepruefte Eintraege; Form ist null bei "Form beliebig"
  internal static (Pokemon Pokemon, PokemonForm? Form) Aufloesen(
    Katalog katalog,
    ListenEintrag eintrag)
  {
    var pokemon =
      katalog.PokemonZuGuid(eintrag.PokemonGuid)
      ?? throw new InvalidOperationException(
        "Eintrag wurde vor dem Aufloesen nicht geprueft");
    var form = eintrag.FormBeliebig ? null : katalog.FormZuGuid(eintrag.FormGuid);
    return (pokemon, form);
  }

  // Glueck und 100er bestimmt der Tauschpartner nicht (100er wird beim Tausch
  // ausgewuerfelt, Glueck entsteht beim Glueckstausch ohnehin); sie stehen
  // deshalb nicht im Tauschtext. Zeilen, die sich nur darin oder in "1:1"
  // unterscheiden, werden eine Zeile: im Abschnitt 1:1, sobald eine davon 1:1
  // ist. Weil sich Zeilen in "Suche ich" ueberlappen (ein Exemplar zaehlt fuer
  // jede Zeile, die es erfuellt), wird nicht addiert: Es gilt der Zaehler der
  // offenen Zeile mit der groessten Anzahl. Ganz erledigte Gruppen entfallen.
  private static IEnumerable<ExportZeile> SuchZeilenFuerExport(
    Katalog katalog,
    IEnumerable<SucheEintrag> suche,
    IEnumerable<HabeEintrag> habe)
  {
    var gruppen = SuchZeilen.Bilden(suche, habe)
      .Select(z => (Zeile: z, Aufgeloest: Aufloesen(katalog, z.Muster)))
      .Select(x => (
        x.Zeile,
        x.Aufgeloest.Pokemon,
        x.Aufgeloest.Form,
        Text: EintragText.Erzeugen(x.Aufgeloest.Pokemon, x.Aufgeloest.Form, x.Zeile.Muster)))
      .GroupBy(x => (x.Pokemon.DexNr, x.Text));

    foreach (var gruppe in gruppen)
    {
      var offen = gruppe.Where(x => x.Zeile.Offen > 0).ToList();
      if (offen.Count == 0)
      {
        continue;
      }

      var massgeblich = offen
        .OrderByDescending(x => x.Zeile.Ziel)
        .ThenByDescending(x => x.Zeile.Offen)
        .First();
      var einsZuEins = gruppe.Any(x => x.Zeile.Muster.EinsZuEins);
      yield return new ExportZeile(
        katalog.RegionZuDex(massgeblich.Pokemon.DexNr),
        einsZuEins ? AbschnittEinsZuEins : AbschnittFehlt,
        massgeblich.Pokemon.DexNr,
        massgeblich.Text,
        massgeblich.Zeile.Zaehler == "" ? "" : " " + massgeblich.Zeile.Zaehler)
      {
        Gruppe = Gruppierbar(massgeblich.Pokemon, massgeblich.Form, massgeblich.Zeile.Muster)
      };
    }
  }

  // Gleiche Eintraege erscheinen nur einmal
  private static IEnumerable<ExportZeile> UeberZeilenFuerExport(
    Katalog katalog,
    IEnumerable<UeberEintrag> ueber)
  {
    var gesehen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    foreach (var eintrag in ueber)
    {
      var (pokemon, form) = Aufloesen(katalog, eintrag);
      var text = EintragText.Erzeugen(pokemon, form, eintrag);
      if (!gesehen.Add(pokemon.DexNr + " " + text))
      {
        continue;
      }

      yield return new ExportZeile(
        katalog.RegionZuDex(pokemon.DexNr),
        AbschnittAbzugeben,
        pokemon.DexNr,
        text,
        "")
      {
        Gruppe = Gruppierbar(pokemon, form, eintrag)
      };
    }
  }

  // Angaben fuer Formgruppen; null bei "Form beliebig" und Regionalformen
  // (die bleiben eigene Zeilen). Rest: der Text nach Name und Form, z.B.
  // " - Shiny".
  private static GruppenAngaben? Gruppierbar(
    Pokemon pokemon,
    PokemonForm? form,
    ListenEintrag eintrag)
  {
    if (form == null || form.Region != "")
    {
      return null;
    }

    var ohneForm = EintragText.Erzeugen(pokemon, new PokemonForm(), eintrag);
    return new GruppenAngaben(pokemon, form, eintrag.Shiny, ohneForm[pokemon.Name.Length..]);
  }

  // Ab FormGruppen.MindestGroesse Formen desselben Pokemon mit gleichem Rest,
  // gleichem Zaehler und im selben Abschnitt wird eine Zeile, z.B.
  // "Purmel (alle ausser Polar und Tundra) - Shiny (0/2)"
  private static List<ExportZeile> FormenGruppieren(Katalog katalog, List<ExportZeile> zeilen)
  {
    var ergebnis = zeilen.Where(z => z.Gruppe == null).ToList();
    var gruppen = zeilen
      .Where(z => z.Gruppe != null)
      .GroupBy(z => (
        z.Region, z.Abschnitt, z.Gruppe!.Pokemon.Guid, z.Gruppe.Rest, z.Gruppe.Shiny, z.Zusatz));

    foreach (var gruppe in gruppen)
    {
      var liste = gruppe.ToList();
      if (liste.Count < FormGruppen.MindestGroesse)
      {
        ergebnis.AddRange(liste);
        continue;
      }

      var angaben = liste[0].Gruppe!;
      var pokemonGuid = angaben.Pokemon.Guid;
      var reihenfolge = katalog.FormenZuPokemon(pokemonGuid).Select(f => f.Guid).ToList();
      var enthalten = liste
        .Select(z => z.Gruppe!.Form)
        .OrderBy(f => reihenfolge.IndexOf(f.Guid))
        .ToList();
      var klammer = FormGruppen.Klammertext(
        enthalten,
        FormGruppen.Alle(katalog, pokemonGuid, angaben.Shiny),
        FormGruppen.Namen(katalog, pokemonGuid));
      ergebnis.Add(liste[0] with
      {
        Text = $"{angaben.Pokemon.Name} ({klammer}){angaben.Rest}",
        Gruppe = null
      });
    }

    return ergebnis;
  }

  private static string Formatieren(Katalog katalog, List<ExportZeile> zeilen)
  {
    var ausgabe = new StringBuilder();
    foreach (var region in katalog.RegionenInReihenfolge())
    {
      foreach (var abschnitt in new[] { AbschnittEinsZuEins, AbschnittFehlt })
      {
        var liste = Sortiert(
          zeilen.Where(z => z.Region == region && z.Abschnitt == abschnitt));
        if (liste.Count == 0)
        {
          continue;
        }

        if (ausgabe.Length > 0)
        {
          ausgabe.Append('\n');
        }

        ausgabe.Append(region).Append(' ').Append(abschnitt).Append(":\n");
        ZeilenAnhaengen(ausgabe, liste);
      }
    }

    var abzugeben = Sortiert(zeilen.Where(z => z.Abschnitt == AbschnittAbzugeben));
    if (abzugeben.Count > 0)
    {
      if (ausgabe.Length > 0)
      {
        ausgabe.Append('\n').Append(Trennlinie).Append("\n\n");
      }

      ausgabe.Append("Abzugeben:\n");
      ZeilenAnhaengen(ausgabe, abzugeben);
    }

    return ausgabe.ToString();
  }

  private static List<ExportZeile> Sortiert(IEnumerable<ExportZeile> zeilen)
  {
    return
    [
      .. zeilen
        .OrderBy(z => z.DexNr)
        .ThenBy(z => z.Text, StringComparer.OrdinalIgnoreCase)
        .ThenBy(z => z.Zusatz, StringComparer.Ordinal)
    ];
  }

  private static void ZeilenAnhaengen(StringBuilder ausgabe, List<ExportZeile> liste)
  {
    foreach (var z in liste)
    {
      ausgabe
        .Append("- #").Append(z.DexNr).Append(' ')
        .Append(z.Text).Append(z.Zusatz).Append('\n');
    }
  }

  private sealed record ExportZeile(
    string Region,
    string Abschnitt,
    int DexNr,
    string Text,
    string Zusatz)
  {
    // Fuer Formgruppen; null, wenn die Zeile nicht gruppiert werden kann
    public GruppenAngaben? Gruppe { get; init; }
  }

  private sealed record GruppenAngaben(Pokemon Pokemon, PokemonForm Form, bool Shiny, string Rest);
}
