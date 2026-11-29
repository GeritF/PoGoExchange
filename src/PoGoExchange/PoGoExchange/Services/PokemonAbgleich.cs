using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.Services;

// Ein eigenes Pokemon und das offizielle Pokemon, das es ersetzt
public sealed record PokemonUebernahme(Pokemon Eigenes, Pokemon Offiziell);

// Abgleich eigener Pokemon mit den offiziellen Nutzdaten: Bringt ein Update
// die Dex-Nummer eines eigenen Pokemon, ersetzt das offizielle Pokemon das
// eigene, egal ob Name oder andere Angaben abweichen. Alle Verweise (Listen
// und eigene Formen) werden auf das offizielle Pokemon umgestellt. Die
// eigenen Formen bleiben dabei erhalten; danach ordnet FormAbgleich sie den
// offiziellen Formen zu (gleicher Form-Text und gleiche Region).
public static class PokemonAbgleich
{
  // Eigene Pokemon, deren Dex-Nummer es offiziell gibt. Eigene Pokemon mit
  // derselben GUID wie ein offizielles bleiben aussen vor.
  public static List<PokemonUebernahme> Finden(
    IEnumerable<Pokemon> eigene,
    IEnumerable<Pokemon> offizielle)
  {
    var offizielleListe = offizielle.ToList();
    var guids = offizielleListe.Select(p => p.Guid).ToHashSet();
    var nachDex = offizielleListe
      .GroupBy(p => p.DexNr)
      .ToDictionary(g => g.Key, g => g.First());

    return
    [
      .. eigene
        .Where(p => !guids.Contains(p.Guid))
        .Where(p => nachDex.ContainsKey(p.DexNr))
        .Select(p => new PokemonUebernahme(p, nachDex[p.DexNr]))
    ];
  }

  // Stellt Verweise in Listen und eigenen Formen um und entfernt die eigenen
  // Pokemon
  public static void Uebernehmen(
    IReadOnlyList<PokemonUebernahme> uebernahmen,
    List<Pokemon> eigenePokemon,
    List<PokemonForm> eigeneFormen,
    List<HabeEintrag> habe,
    List<SucheEintrag> suche,
    List<UeberEintrag> ueber)
  {
    var ziel = uebernahmen.ToDictionary(u => u.Eigenes.Guid, u => u.Offiziell.Guid);
    foreach (var form in eigeneFormen)
    {
      if (ziel.TryGetValue(form.PokemonGuid, out var neu))
      {
        form.PokemonGuid = neu;
      }
    }

    foreach (var eintrag in habe.Cast<ListenEintrag>().Concat(suche).Concat(ueber))
    {
      if (ziel.TryGetValue(eintrag.PokemonGuid, out var neu))
      {
        eintrag.PokemonGuid = neu;
      }
    }

    foreach (var uebernahme in uebernahmen)
    {
      eigenePokemon.Remove(uebernahme.Eigenes);
    }
  }
}
