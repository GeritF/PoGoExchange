using System;

namespace PoGoExchange.Models;

// Eine Zeile in shiny_freischaltungen.csv: Der Spieler hat das Shiny einer
// offiziellen Form selbst als verfuegbar markiert, bevor ein Update der
// Nutzdaten es mitbringt.
public sealed class ShinyFreischaltung
{
  public Guid FormGuid { get; set; }
  public DateTime FreigeschaltetAm { get; set; }
}
