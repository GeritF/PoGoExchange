using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.Services;

// Selbst freigeschaltete Shinys offizieller Formen (shiny_freischaltungen.csv).
// Nur in eine Richtung: Eine Form wird "Shiny verfuegbar", nie umgekehrt.
// Eine Freischaltung gilt auch als Beleg, dass es das Pokemon in GO gibt
// (InGoVerfuegbar), sonst ueberspringt "+ Mehrere" das Pokemon.
public static class ShinyFreischaltungsRegeln
{
  // Pokemon und Formen fuer den Katalog: freigeschaltete Formen und deren
  // Pokemon als veraenderte Kopien, alle anderen unveraendert. Die
  // uebergebenen Objekte (Nutzdaten) werden nicht veraendert. Unbekannte
  // Form-GUIDs werden ignoriert.
  public static (List<Pokemon> Pokemon, List<PokemonForm> Formen) Anwenden(
    IEnumerable<Pokemon> pokemon,
    IEnumerable<PokemonForm> formen,
    IEnumerable<ShinyFreischaltung> freischaltungen)
  {
    var freigeschaltet = freischaltungen.Select(f => f.FormGuid).ToHashSet();
    var mitShiny = new HashSet<Guid>();

    var neueFormen = new List<PokemonForm>();
    foreach (var form in formen)
    {
      if (form.ShinyVerfuegbar || !freigeschaltet.Contains(form.Guid))
      {
        neueFormen.Add(form);
        continue;
      }

      mitShiny.Add(form.PokemonGuid);
      neueFormen.Add(new PokemonForm
      {
        Guid = form.Guid,
        PokemonGuid = form.PokemonGuid,
        Form = form.Form,
        Region = form.Region,
        ShinyVerfuegbar = true,
        ArchiviertAm = form.ArchiviertAm
      });
    }

    var neuePokemon = pokemon
      .Select(p => p.InGoVerfuegbar || !mitShiny.Contains(p.Guid)
        ? p
        : new Pokemon
        {
          Guid = p.Guid,
          DexNr = p.DexNr,
          Name = p.Name,
          Kategorie = p.Kategorie,
          InGoVerfuegbar = true
        })
      .ToList();

    return (neuePokemon, neueFormen);
  }

  // Entfernt Freischaltungen, die ein Update ueberfluessig gemacht hat (die
  // offizielle Form ist jetzt selbst "Shiny verfuegbar"). Liefert die Anzahl.
  public static int Bereinigen(
    List<ShinyFreischaltung> freischaltungen,
    IEnumerable<PokemonForm> offizielleFormen)
  {
    var offiziellMitShiny = offizielleFormen
      .Where(f => f.ShinyVerfuegbar)
      .Select(f => f.Guid)
      .ToHashSet();
    return freischaltungen.RemoveAll(f => offiziellMitShiny.Contains(f.FormGuid));
  }
}
