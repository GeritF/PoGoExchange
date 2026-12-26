using System.Collections.Generic;

namespace PoGoExchange.Services;

// Laedt und speichert die gewaehlte Darstellung in geraet.csv
public static class DarstellungsWahl
{
  public const string Schluessel = "Darstellung";

  // Ohne Datei oder bei unbekanntem Wert gilt die Vorgabe des Systems
  public static Darstellung Laden(string ordner)
  {
    return GeraeteEinstellungen.Laden(ordner).GetValueOrDefault(Schluessel) switch
    {
      nameof(Darstellung.Hell) => Darstellung.Hell,
      nameof(Darstellung.Dunkel) => Darstellung.Dunkel,
      _ => Darstellung.System
    };
  }

  // Liefert false, wenn das Schreiben scheitert
  public static bool Speichern(string ordner, Darstellung darstellung)
  {
    return GeraeteEinstellungen.Setzen(
      ordner, new Dictionary<string, string> { [Schluessel] = darstellung.ToString() });
  }
}
