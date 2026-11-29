using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.Services;

// Anlegen, Aendern und Loeschen eigener Pokemon (eigene_pokemon.csv, gleiche
// Struktur wie pokemon.csv: Klasse Pokemon, PokemonMap). Nur freie
// Dex-Nummern. Beim Anlegen entsteht eine eigene Grundform (eigene_formen.csv).
// Nach jeder Aenderung den Katalog neu aufbauen (Datenbestand.KatalogAufbauen).
public static class PokemonVerwaltung
{
  // Der Import erkennt Dex-Nummern mit hoechstens fuenf Ziffern
  public const int MaxDexNr = 99999;

  // Werte der Spalte Kategorie wie in pokemon.csv
  public static IReadOnlyList<string> Kategorien { get; } =
    ["", "Legendaer", "Mysterioes", "Ultrabestie", "Paradox"];

  // Die Regeln entsprechen denen fuer offizielle Namen (NutzdatenTests), weil
  // das Einlesen fremder Listen darauf aufbaut. Liefert null oder den Grund.
  public static string? NameFehler(Katalog katalog, string name, Guid? ausser)
  {
    var text = TextBereinigung.Bereinigen(name);
    if (text == "")
    {
      return "Bitte einen Namen eingeben.";
    }

    if (text.Any(char.IsWhiteSpace))
    {
      return "Der Name muss ein Wort sein (ohne Leerzeichen), z.B. \"Ho-Oh\".";
    }

    if (text.IndexOfAny(['"', '[', ']', '(', ')']) >= 0)
    {
      return "Im Namen nicht erlaubt: Anf\u00fchrungszeichen, eckige und runde Klammern.";
    }

    if (
      katalog.Schreibweisen.Merkmal(text) != null ||
      katalog.Schreibweisen.Abschnitt(text) != null ||
      TauschlistenImport.HatEinsZuEinsKennzeichen(text)
    )
    {
      return "Dieses Wort hat beim Einlesen von Tauschlisten eine andere Bedeutung " +
        "(z.B. \"Shiny\", \"Biete\", \"1:1\") und ist als Name nicht m\u00f6glich.";
    }

    var vorhanden = katalog.PokemonZuSchreibweise(text);
    if (vorhanden != null && vorhanden.Guid != ausser)
    {
      return $"Den Namen gibt es schon: #{vorhanden.DexNr} {vorhanden.Name}.";
    }

    return null;
  }

  // Nur freie Dex-Nummern. Liefert null oder den Grund.
  public static string? DexFehler(Katalog katalog, int dexNr, Guid? ausser)
  {
    if (dexNr < 1 || dexNr > MaxDexNr)
    {
      return $"Die Dex-Nummer muss zwischen 1 und {MaxDexNr} liegen.";
    }

    var vorhanden = katalog.PokemonZuDex(dexNr);
    if (vorhanden != null && vorhanden.Guid != ausser)
    {
      return $"Die Dex-Nummer #{dexNr} ist schon vergeben ({vorhanden.Name}).";
    }

    return null;
  }

  // Legt ein eigenes Pokemon und seine Grundform an (leerer Form-Text, ohne
  // Region). Liefert das Pokemon oder den Grund.
  public static (Pokemon? Pokemon, string? Fehler) Anlegen(
    List<Pokemon> eigenePokemon,
    List<PokemonForm> eigeneFormen,
    Katalog katalog,
    int dexNr,
    string name,
    string kategorie,
    bool inGoVerfuegbar,
    bool shinyVerfuegbar)
  {
    var fehler = DexFehler(katalog, dexNr, null) ?? NameFehler(katalog, name, null);
    if (fehler != null)
    {
      return (null, fehler);
    }

    var pokemon = new Pokemon
    {
      Guid = Guid.NewGuid(),
      DexNr = dexNr,
      Name = TextBereinigung.Bereinigen(name),
      Kategorie = kategorie,
      InGoVerfuegbar = inGoVerfuegbar
    };
    eigenePokemon.Add(pokemon);
    eigeneFormen.Add(new PokemonForm
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = pokemon.Guid,
      ShinyVerfuegbar = shinyVerfuegbar
    });
    return (pokemon, null);
  }

  // Aendert ein eigenes Pokemon. Liefert null oder den Grund.
  public static string? Aendern(
    Katalog katalog,
    Pokemon eigenes,
    int dexNr,
    string name,
    string kategorie,
    bool inGoVerfuegbar)
  {
    var fehler = DexFehler(katalog, dexNr, eigenes.Guid) ?? NameFehler(katalog, name, eigenes.Guid);
    if (fehler != null)
    {
      return fehler;
    }

    eigenes.DexNr = dexNr;
    eigenes.Name = TextBereinigung.Bereinigen(name);
    eigenes.Kategorie = kategorie;
    eigenes.InGoVerfuegbar = inGoVerfuegbar;
    return null;
  }

  // Namen der Listen, die das Pokemon verwenden; leer, wenn unbenutzt
  public static List<string> Verwendung(
    Pokemon pokemon,
    IEnumerable<HabeEintrag> habe,
    IEnumerable<SucheEintrag> suche,
    IEnumerable<UeberEintrag> ueber)
  {
    var listen = new List<string>();
    if (habe.Any(e => e.PokemonGuid == pokemon.Guid))
    {
      listen.Add(ListenNamen.Habe);
    }

    if (suche.Any(e => e.PokemonGuid == pokemon.Guid))
    {
      listen.Add(ListenNamen.Suche);
    }

    if (ueber.Any(e => e.PokemonGuid == pokemon.Guid))
    {
      listen.Add(ListenNamen.Ueber);
    }

    return listen;
  }

  // Entfernt ein eigenes Pokemon samt seinen eigenen Formen, sofern keine
  // Liste es verwendet. Liefert null oder den Grund.
  public static string? Loeschen(
    List<Pokemon> eigenePokemon,
    List<PokemonForm> eigeneFormen,
    Pokemon pokemon,
    IEnumerable<HabeEintrag> habe,
    IEnumerable<SucheEintrag> suche,
    IEnumerable<UeberEintrag> ueber)
  {
    var verwendung = Verwendung(pokemon, habe, suche, ueber);
    if (verwendung.Count > 0)
    {
      return "Das Pok\u00e9mon wird noch verwendet in: " + string.Join(", ", verwendung) +
        ". Erst dort entfernen oder \u00e4ndern.";
    }

    eigenePokemon.Remove(pokemon);
    eigeneFormen.RemoveAll(f => f.PokemonGuid == pokemon.Guid);
    return null;
  }
}
