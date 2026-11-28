using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.Services;

// Nachschlagewerk fuer Pokemon, Formen und Regionen.
//
// Hinweis zu den Regionen: Sie werden fuer die Gruppierung der Tauschliste
// benoetigt. Jede Ueberschrift der Tauschliste besteht aus Region und
// Abschnitt, z.B. "Kanto 1:1:". Massgeblich ist die Dex-Nummer des Pokemon,
// nicht die Spalte "Region" der Form (Alola-Vulpix steht unter Kanto).
// Regionen ohne Dex-Bereich nehmen alle Dex-Nummern auf, die in keinem
// Bereich liegen (z.B. Meltan und Melmetal unter "Unbekannt").
public sealed class Katalog
{
  // Name der Auffang-Region, falls regionen.csv keine Region ohne Bereich enthaelt
  public const string RegionErsatz = "Unbekannt";

  private readonly Dictionary<Guid, Pokemon> _pokemon;
  private readonly Dictionary<Guid, PokemonForm> _formen;
  private readonly Dictionary<int, Pokemon> _pokemonNachDex;
  private readonly ILookup<Guid, PokemonForm> _formenNachPokemon;

  // Vergleichsschluessel der Namen (siehe VergleichsSchluessel);
  // null bei einem Schluessel, der zu mehreren Pokemon passt
  private readonly Dictionary<string, Pokemon?> _pokemonNachSchluessel = new();

  // Regionen fuer die Gruppierung der Tauschliste (siehe Hinweis oben)
  private readonly List<RegionBereich> _regionenMitBereich;
  private readonly List<string> _regionenReihenfolge;
  private readonly string _auffangRegion;

  public Katalog(
    IEnumerable<Pokemon> pokemon,
    IEnumerable<PokemonForm> formen,
    IEnumerable<RegionBereich> regionen,
    IEnumerable<SchreibweisenEintrag>? schreibweisen = null)
  {
    _pokemon = pokemon.ToDictionary(p => p.Guid);
    _formen = formen.ToDictionary(f => f.Guid);
    _pokemonNachDex = _pokemon.Values
      .GroupBy(p => p.DexNr)
      .ToDictionary(g => g.Key, g => g.First());
    _formenNachPokemon = _formen.Values.ToLookup(f => f.PokemonGuid);
    foreach (var p in _pokemon.Values)
    {
      foreach (var schluessel in VergleichsSchluessel.Bilden(p.Name))
      {
        if (
          !_pokemonNachSchluessel.TryAdd(schluessel, p) &&
          _pokemonNachSchluessel[schluessel] != p
        )
        {
          _pokemonNachSchluessel[schluessel] = null;
        }
      }
    }

    Schreibweisen = new Schreibweisen(schreibweisen ?? [], PokemonZuDex);

    var alle = regionen.ToList();
    _regionenMitBereich =
    [
      .. alle
        .Where(r => r.DexVon != null && r.DexBis != null)
        .OrderBy(r => r.DexVon)
    ];
    var ohneBereich = alle
      .Where(r => r.DexVon == null || r.DexBis == null)
      .Select(r => r.Region)
      .ToList();

    _auffangRegion = ohneBereich.FirstOrDefault() ?? RegionErsatz;
    _regionenReihenfolge =
    [
      .. _regionenMitBereich.Select(r => r.Region),
      .. ohneBereich
    ];
    if (!_regionenReihenfolge.Contains(_auffangRegion))
    {
      _regionenReihenfolge.Add(_auffangRegion);
    }
  }

  // Abweichende Schreibweisen fuer das Einlesen fremder Listen
  public Schreibweisen Schreibweisen { get; }

  // Reihenfolge der Ueberschriften in der Tauschliste (siehe Hinweis oben):
  // Regionen mit Bereich nach Dex-Nummer, Regionen ohne Bereich zuletzt
  public IReadOnlyList<string> RegionenInReihenfolge()
  {
    return _regionenReihenfolge;
  }

  // Region fuer die Gruppierung in der Tauschliste (siehe Hinweis oben)
  public string RegionZuDex(int dexNr)
  {
    var bereich = _regionenMitBereich
      .FirstOrDefault(r => dexNr >= r.DexVon && dexNr <= r.DexBis);
    return bereich?.Region ?? _auffangRegion;
  }

  // Liefert den Regionsnamen in der Schreibweise aus regionen.csv, oder null.
  // Wird beim Einlesen gebraucht, um Regionalformen (z.B. "Alola") zu erkennen.
  public string? RegionsnameFinden(string text)
  {
    return _regionenReihenfolge.FirstOrDefault(r =>
      string.Equals(r, text, StringComparison.OrdinalIgnoreCase));
  }

  // Liefert Pokemon und Form zu einer FormGuid, oder null wenn unbekannt
  public (Pokemon Pokemon, PokemonForm Form)? Aufloesen(Guid formGuid)
  {
    if (!_formen.TryGetValue(formGuid, out var form))
    {
      return null;
    }

    if (!_pokemon.TryGetValue(form.PokemonGuid, out var pokemon))
    {
      return null;
    }

    return (pokemon, form);
  }

  public Pokemon? PokemonZuDex(int dexNr)
  {
    return _pokemonNachDex.TryGetValue(dexNr, out var pokemon) ? pokemon : null;
  }

  // Sucht eine Form ueber Form-Text und Region, ohne Gross-/Kleinschreibung
  public PokemonForm? FormSuchen(Guid pokemonGuid, string form, string region)
  {
    return _formenNachPokemon[pokemonGuid].FirstOrDefault(f =>
      string.Equals(f.Form, form, StringComparison.OrdinalIgnoreCase) &&
      string.Equals(f.Region, region, StringComparison.OrdinalIgnoreCase));
  }

  // Pokemon zu einer Schreibweise aus einer fremden Liste, z.B. "Flabebe"
  // oder "Ho Oh" (siehe VergleichsSchluessel); null, wenn unbekannt oder
  // mehrdeutig
  public Pokemon? PokemonZuSchreibweise(string text)
  {
    foreach (var schluessel in VergleichsSchluessel.Bilden(text))
    {
      if (_pokemonNachSchluessel.TryGetValue(schluessel, out var pokemon) && pokemon != null)
      {
        return pokemon;
      }
    }

    return null;
  }

  // Wie FormSuchen, der Form-Text darf aber abweichend geschrieben sein
  // (z.B. "Groesse M" mit oe). Eine genau passende Form hat Vorrang.
  public PokemonForm? FormZuSchreibweise(Guid pokemonGuid, string form, string region)
  {
    return
      FormSuchen(pokemonGuid, form, region)
      ?? _formenNachPokemon[pokemonGuid].FirstOrDefault(f =>
        string.Equals(f.Region, region, StringComparison.OrdinalIgnoreCase) &&
        VergleichsSchluessel.Passt(f.Form, form));
  }

  public Pokemon? PokemonZuGuid(Guid pokemonGuid)
  {
    return _pokemon.TryGetValue(pokemonGuid, out var pokemon) ? pokemon : null;
  }

  public PokemonForm? FormZuGuid(Guid formGuid)
  {
    return _formen.TryGetValue(formGuid, out var form) ? form : null;
  }

  public IEnumerable<PokemonForm> FormenZuPokemon(Guid pokemonGuid)
  {
    return _formenNachPokemon[pokemonGuid];
  }

  // Alle Pokemon nach Dex-Nummer sortiert
  public IEnumerable<Pokemon> AllePokemon()
  {
    return _pokemon.Values.OrderBy(p => p.DexNr);
  }
}
