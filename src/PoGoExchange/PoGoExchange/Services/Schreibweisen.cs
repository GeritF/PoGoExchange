using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace PoGoExchange.Services;

// Merkmale, die in fremden Listen als einzelnes Wort stehen koennen
public enum MerkmalWort
{
  Shiny,
  Weiblich,
  Maennlich,
  Dynamax,
  Gigadynamax
}

// Abweichende Schreibweisen aus schreibweisen.csv fuer das Einlesen fremder
// Listen. Verglichen wird ueber VergleichsSchluessel, also z.B. ohne
// Gross-/Kleinschreibung und mit ae/a fuer Umlaute.
// - Merkmalswoerter (z.B. "schillernd", "weibliches"). Die Texte des eigenen
//   Exports ("Shiny", "Weiblich", ...) gelten immer, auch ohne Tabelle.
// - Pokemon, deren Geschlecht Teil der Art ist (Nidoran): Name und
//   Geschlecht ergeben zusammen das Pokemon.
// - Abschnittswoerter in Ueberschriften (z.B. "biete" fuer "abzugeben").
//   "fehlt" und "abzugeben" gelten immer; "1:1" erkennt der Import selbst.
// Ungueltige Zeilen werden ignoriert; NutzdatenTests prueft die Tabelle.
public sealed class Schreibweisen
{
  public const string BereichMerkmal = "Merkmal";
  public const string BereichPokemon = "Pokemon";
  public const string BereichAbschnitt = "Abschnitt";

  // Nur neben einem Pokemon mit Geschlechtsregel gilt auch "w" bzw. "m"
  private const string KurzWeiblich = "w";
  private const string KurzMaennlich = "m";

  private readonly Dictionary<string, MerkmalWort> _merkmale = new();

  private readonly Dictionary<string, Dictionary<Geschlecht, Pokemon>> _pokemonMitGeschlecht =
    new();

  // Abschnittswort -> Abschnitt der Tauschliste (Tauschliste.Abschnitt...)
  private readonly Dictionary<string, string> _abschnitte = new();

  // Geschlecht, das zur Art gehoert (Nidoran-Weibchen #29: Weiblich)
  private readonly Dictionary<Guid, Geschlecht> _artGeschlecht = new();

  public Schreibweisen(
    IEnumerable<SchreibweisenEintrag> eintraege,
    Func<int, Pokemon?> pokemonZuDex)
  {
    MerkmalHinzufuegen(EintragText.TextShiny, MerkmalWort.Shiny);
    MerkmalHinzufuegen(EintragText.TextWeiblich, MerkmalWort.Weiblich);
    MerkmalHinzufuegen(EintragText.TextMaennlich, MerkmalWort.Maennlich);
    MerkmalHinzufuegen(EintragText.TextDynamax, MerkmalWort.Dynamax);
    MerkmalHinzufuegen(EintragText.TextGigadynamax, MerkmalWort.Gigadynamax);
    AbschnittHinzufuegen(Tauschliste.AbschnittFehlt, Tauschliste.AbschnittFehlt);
    AbschnittHinzufuegen(Tauschliste.AbschnittAbzugeben, Tauschliste.AbschnittAbzugeben);

    foreach (var eintrag in eintraege)
    {
      if (AbschnittLesen(eintrag) is { } abschnitt)
      {
        AbschnittHinzufuegen(eintrag.Schreibweise, abschnitt);
        continue;
      }

      if (MerkmalLesen(eintrag) is { } merkmal)
      {
        MerkmalHinzufuegen(eintrag.Schreibweise, merkmal);
        continue;
      }

      if (PokemonLesen(eintrag, pokemonZuDex) is not { } ziel)
      {
        continue;
      }

      foreach (var schluessel in VergleichsSchluessel.Bilden(eintrag.Schreibweise))
      {
        if (!_pokemonMitGeschlecht.TryGetValue(schluessel, out var nachGeschlecht))
        {
          nachGeschlecht = new Dictionary<Geschlecht, Pokemon>();
          _pokemonMitGeschlecht[schluessel] = nachGeschlecht;
        }

        nachGeschlecht[ziel.Geschlecht] = ziel.Pokemon;
      }

      _artGeschlecht[ziel.Pokemon.Guid] = ziel.Geschlecht;
    }
  }

  // Null, wenn die Zeile gueltig ist, sonst der Grund (fuer Tests)
  public static string? EintragPruefen(
    SchreibweisenEintrag eintrag,
    Func<int, Pokemon?> pokemonZuDex)
  {
    if (eintrag.Schreibweise == "")
    {
      return "Schreibweise fehlt";
    }

    if (Gleich(eintrag.Bereich, BereichMerkmal))
    {
      return MerkmalLesen(eintrag) == null ? $"Unbekanntes Merkmal: {eintrag.Ziel}" : null;
    }

    if (Gleich(eintrag.Bereich, BereichAbschnitt))
    {
      return AbschnittLesen(eintrag) == null ? $"Unbekannter Abschnitt: {eintrag.Ziel}" : null;
    }

    if (Gleich(eintrag.Bereich, BereichPokemon))
    {
      return PokemonLesen(eintrag, pokemonZuDex) == null
        ? $"Unbekannte Dex-Nummer oder Geschlecht: {eintrag.Ziel} {eintrag.Geschlecht}"
        : null;
    }

    return $"Unbekannter Bereich: {eintrag.Bereich}";
  }

  // Merkmal zu einem einzelnen Wort, oder null
  public MerkmalWort? Merkmal(string wort)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(wort))
    {
      if (_merkmale.TryGetValue(schluessel, out var merkmal))
      {
        return merkmal;
      }
    }

    return null;
  }

  // Abschnitt der Tauschliste zu einem Wort einer Ueberschrift, oder null
  public string? Abschnitt(string wort)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(wort))
    {
      if (_abschnitte.TryGetValue(schluessel, out var abschnitt))
      {
        return abschnitt;
      }
    }

    return null;
  }

  // Geschlecht zu einem Wort; kurzErlaubt laesst zusaetzlich "w" und "m" zu
  public Geschlecht GeschlechtZuWort(string wort, bool kurzErlaubt)
  {
    var merkmal = Merkmal(wort);
    if (merkmal == MerkmalWort.Weiblich)
    {
      return Geschlecht.Weiblich;
    }

    if (merkmal == MerkmalWort.Maennlich)
    {
      return Geschlecht.Maennlich;
    }

    if (kurzErlaubt && Gleich(wort, KurzWeiblich))
    {
      return Geschlecht.Weiblich;
    }

    if (kurzErlaubt && Gleich(wort, KurzMaennlich))
    {
      return Geschlecht.Maennlich;
    }

    return Geschlecht.Unbestimmt;
  }

  // True, wenn das Wort ein Name mit Geschlechtsregel ist (z.B. "nidoran")
  public bool HatGeschlechtsRegel(string wort)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(wort))
    {
      if (_pokemonMitGeschlecht.ContainsKey(schluessel))
      {
        return true;
      }
    }

    return false;
  }

  // Pokemon zu Name und Geschlecht (z.B. "nidoran" + Weiblich), oder null
  public Pokemon? PokemonMitGeschlecht(string wort, Geschlecht geschlecht)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(wort))
    {
      if (
        _pokemonMitGeschlecht.TryGetValue(schluessel, out var nachGeschlecht) &&
        nachGeschlecht.TryGetValue(geschlecht, out var pokemon)
      )
      {
        return pokemon;
      }
    }

    return null;
  }

  // Geschlecht, das zur Art gehoert, sonst Unbestimmt
  public Geschlecht ArtGeschlecht(Pokemon pokemon)
  {
    return _artGeschlecht.TryGetValue(pokemon.Guid, out var geschlecht)
      ? geschlecht
      : Geschlecht.Unbestimmt;
  }

  private void MerkmalHinzufuegen(string schreibweise, MerkmalWort merkmal)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(schreibweise))
    {
      _merkmale[schluessel] = merkmal;
    }
  }

  private void AbschnittHinzufuegen(string schreibweise, string abschnitt)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(schreibweise))
    {
      _abschnitte[schluessel] = abschnitt;
    }
  }

  // Ziel "fehlt" oder "abzugeben" (1:1 ergibt sich aus der Ueberschrift)
  private static string? AbschnittLesen(SchreibweisenEintrag eintrag)
  {
    if (!Gleich(eintrag.Bereich, BereichAbschnitt))
    {
      return null;
    }

    if (Gleich(eintrag.Ziel, Tauschliste.AbschnittFehlt))
    {
      return Tauschliste.AbschnittFehlt;
    }

    return Gleich(eintrag.Ziel, Tauschliste.AbschnittAbzugeben)
      ? Tauschliste.AbschnittAbzugeben
      : null;
  }

  private static MerkmalWort? MerkmalLesen(SchreibweisenEintrag eintrag)
  {
    if (
      Gleich(eintrag.Bereich, BereichMerkmal) &&
      Enum.TryParse<MerkmalWort>(eintrag.Ziel, ignoreCase: true, out var merkmal) &&
      Enum.IsDefined(merkmal) &&
      !int.TryParse(eintrag.Ziel, out _)
    )
    {
      return merkmal;
    }

    return null;
  }

  private static (Pokemon Pokemon, Geschlecht Geschlecht)? PokemonLesen(
    SchreibweisenEintrag eintrag,
    Func<int, Pokemon?> pokemonZuDex)
  {
    if (
      !Gleich(eintrag.Bereich, BereichPokemon) ||
      !int.TryParse(eintrag.Ziel, NumberStyles.None, CultureInfo.InvariantCulture, out var dex) ||
      !Enum.TryParse<Geschlecht>(eintrag.Geschlecht, ignoreCase: true, out var geschlecht) ||
      geschlecht == Geschlecht.Unbestimmt ||
      int.TryParse(eintrag.Geschlecht, out _)
    )
    {
      return null;
    }

    var pokemon = pokemonZuDex(dex);
    return pokemon == null ? null : (pokemon, geschlecht);
  }

  private static bool Gleich(string a, string b)
  {
    return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
  }
}
