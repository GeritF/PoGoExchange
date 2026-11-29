using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace PoGoExchange.Services;

// Formgruppen im Tauschtext: Ab MindestGroesse Formen desselben Pokemon mit
// gleichen Merkmalen wird eine Zeile, z.B.
//   #664 Purmel (Frost, Kontinental, Savannen) - Shiny
//   #664 Purmel (alle ausser Polar und Tundra) - Shiny
//   #201 Icognito (alle) - Shiny
// "Alle" sind die nicht archivierten Formen ohne Region (bei Shiny nur die mit
// verfuegbarem Shiny), einschliesslich der Grundform ("Normalform").
// Formnamen werden in Gruppen gekuerzt (gemeinsamer Anfang und gemeinsames
// Ende entfallen), aber nur bei Pokemon mit mindestens KuerzenAb benannten
// Formen; sonst entstuenden Namen wie "We"/"Oe" (Westliches/Oestliches Meer).
public static class FormGruppen
{
  public const int MindestGroesse = 3;
  public const int KuerzenAb = 4;
  public const string TextNormalform = "Normalform";
  public const string TextAlle = "alle";
  public const string TextAlleAusser = "alle au\u00dfer";

  // Beim Einlesen gelten diese Woerter als Grundform (leerer Formtext); kein
  // offizieller Formtext darf so heissen (NutzdatenTests)
  public static IReadOnlyList<string> GrundformWoerter { get; } =
  [
    TextNormalform, "Normal", "Grundform", "Basis", "Basisform", "Base", "Default",
    "Standard", "Standart"
  ];

  // "alle", "alle ausser ...", "alle ohne ...", "alle bis auf ..."
  private static readonly Regex AlleMuster = new(
    @"^\s*alle\b(?:\s*(?:au(?:ss|\u00df)er|ohne|bis\s+auf)\b)?\s*(.*)$",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // Trenner in Aufzaehlungen: Komma, "/", "&", "+", "und"
  private static readonly Regex NamenTrenner = new(
    @"\s*(?:,|/|&|\+|\bund\b)\s*",
    RegexOptions.CultureInvariant | RegexOptions.IgnoreCase);

  // Formen, die zu "alle" gehoeren
  public static List<PokemonForm> Alle(Katalog katalog, Guid pokemonGuid, bool shiny)
  {
    return
    [
      .. katalog.FormenZuPokemon(pokemonGuid)
        .Where(f => f.ArchiviertAm == null && f.Region == "")
        .Where(f => !shiny || f.ShinyVerfuegbar)
    ];
  }

  // Name je Form fuer Gruppen: Grundform "Normalform", sonst gekuerzt (siehe
  // Kuerzen) oder der volle Formtext
  public static Dictionary<Guid, string> Namen(Katalog katalog, Guid pokemonGuid)
  {
    var formen = katalog.FormenZuPokemon(pokemonGuid)
      .Where(f => f.ArchiviertAm == null && f.Region == "")
      .ToList();
    var benannt = formen.Where(f => f.Form != "").ToList();
    var kurz = Kuerzen(benannt.Select(f => f.Form).ToList());

    var namen = new Dictionary<Guid, string>();
    foreach (var form in formen)
    {
      namen[form.Guid] = form.Form == ""
        ? TextNormalform
        : kurz?[benannt.IndexOf(form)] ?? form.Form;
    }

    return namen;
  }

  // Kuerzt Formnamen um gemeinsamen Anfang und gemeinsames Ende. Liefert null,
  // wenn es weniger als KuerzenAb Namen sind oder das Ergebnis nicht taugt
  // (leer oder doppelt); dann gelten die vollen Namen.
  public static List<string>? Kuerzen(IReadOnlyList<string> namen)
  {
    if (namen.Count < KuerzenAb)
    {
      return null;
    }

    var anfang = GemeinsamerAnfang(namen);
    var ende = Math.Min(
      GemeinsamerAnfang([.. namen.Select(Umgekehrt)]),
      namen.Min(n => n.Length) - anfang);
    var kurz = namen
      .Select(n => n.Substring(anfang, n.Length - anfang - ende).Trim())
      .ToList();
    var gueltig =
      kurz.All(k => k != "") &&
      kurz.Distinct(StringComparer.OrdinalIgnoreCase).Count() == kurz.Count;
    return gueltig ? kurz : null;
  }

  // Text in Klammern: Aufzaehlung, "alle ausser ..." oder "alle".
  // "alle ausser", wenn weniger Formen fehlen als enthalten sind.
  public static string Klammertext(
    IReadOnlyList<PokemonForm> enthalten,
    IReadOnlyList<PokemonForm> alle,
    IReadOnlyDictionary<Guid, string> namen)
  {
    var enthaltenGuids = enthalten.Select(f => f.Guid).ToHashSet();
    var fehlend = alle.Where(f => !enthaltenGuids.Contains(f.Guid)).ToList();
    string Name(PokemonForm f) => namen.TryGetValue(f.Guid, out var n) ? n : f.Form;

    if (fehlend.Count == 0)
    {
      return TextAlle;
    }

    if (fehlend.Count < enthalten.Count)
    {
      return TextAlleAusser + " " + MitUnd([.. fehlend.Select(Name)]);
    }

    return string.Join(", ", enthalten.Select(Name));
  }

  // "A", "A und B", "A, B und C"
  private static string MitUnd(List<string> teile)
  {
    return teile.Count <= 1
      ? string.Join("", teile)
      : string.Join(", ", teile.Take(teile.Count - 1)) + " und " + teile[^1];
  }

  private static int GemeinsamerAnfang(IReadOnlyList<string> namen)
  {
    var laenge = namen.Min(n => n.Length);
    var i = 0;
    while (i < laenge && namen.All(n => n[i] == namen[0][i]))
    {
      i++;
    }

    return i;
  }

  private static string Umgekehrt(string text)
  {
    var zeichen = text.ToCharArray();
    Array.Reverse(zeichen);
    return new string(zeichen);
  }

  // Einlesen: Text einer Formgruppe (ohne Klammern) in Formen aufloesen, z.B.
  // "Rot, gelb, blau", "Frost/Kontinental", "alle", "alle ausser Polar und
  // Tundra". Liefert die Formen in Katalog-Reihenfolge oder den Grund.
  public static (List<PokemonForm> Formen, string? Fehler) Aufloesen(
    Katalog katalog,
    Guid pokemonGuid,
    bool shiny,
    string text)
  {
    var alle = Alle(katalog, pokemonGuid, shiny);
    var alleTreffer = AlleMuster.Match(text);
    var namen = NamenTrenner
      .Split(alleTreffer.Success ? alleTreffer.Groups[1].Value : text)
      .Select(n => n.Trim())
      .Where(n => n != "")
      .ToList();

    var genannt = new List<PokemonForm>();
    foreach (var name in namen)
    {
      var form = FormZuName(katalog, pokemonGuid, name);
      if (form == null)
      {
        return ([], $"Form in Gruppe nicht erkannt: {name}");
      }

      genannt.Add(form);
    }

    var reihenfolge = katalog.FormenZuPokemon(pokemonGuid).Select(f => f.Guid).ToList();
    var ergebnis = alleTreffer.Success
      ? alle.Where(f => genannt.All(g => g.Guid != f.Guid)).ToList()
      : genannt.DistinctBy(f => f.Guid).OrderBy(f => reihenfolge.IndexOf(f.Guid)).ToList();
    if (ergebnis.Count == 0)
    {
      return ([], "Formgruppe ohne Formen");
    }

    return (ergebnis, null);
  }

  // Eine Form der Gruppe ueber ihren Namen: Grundform-Wort, voller Formtext,
  // gekuerzter Name (siehe Namen) oder eindeutiger Anfang (mindestens zwei
  // Zeichen, z.B. "Kont" oder "Savanne"); null, wenn unbekannt oder mehrdeutig
  public static PokemonForm? FormZuName(Katalog katalog, Guid pokemonGuid, string name)
  {
    var kandidaten = katalog.FormenZuPokemon(pokemonGuid)
      .Where(f => f.ArchiviertAm == null && f.Region == "")
      .ToList();
    if (GrundformWoerter.Any(w => VergleichsSchluessel.Passt(w, name)))
    {
      return kandidaten.FirstOrDefault(f => f.Form == "");
    }

    var benannt = kandidaten.Where(f => f.Form != "").ToList();
    var kurz = Namen(katalog, pokemonGuid);
    List<Func<PokemonForm, bool>> stufen =
    [
      f => VergleichsSchluessel.Passt(f.Form, name),
      f => VergleichsSchluessel.Passt(kurz[f.Guid], name),
      f => BeginntMit(f.Form, name)
    ];
    foreach (var passt in stufen)
    {
      var treffer = benannt.Where(passt).ToList();
      if (treffer.Count == 1)
      {
        return treffer[0];
      }

      if (treffer.Count > 1)
      {
        return null;
      }
    }

    return null;
  }

  private static bool BeginntMit(string formText, string anfang)
  {
    var anfaenge = VergleichsSchluessel.Bilden(anfang).Where(a => a.Length >= 2).ToList();
    return VergleichsSchluessel.Bilden(formText)
      .Any(f => anfaenge.Any(a => f.StartsWith(a, StringComparison.Ordinal)));
  }
}
