namespace PoGoExchange.Models;

// Eine Zeile in schreibweisen.csv: abweichende Schreibweise in fremden
// Tauschlisten. Bereich "Merkmal": Ziel ist ein Merkmal (z.B. "Shiny").
// Bereich "Pokemon": Ziel ist eine Dex-Nummer, Geschlecht gehoert zur Art
// (z.B. "nidoran" mit Weiblich ergibt #29).
public sealed class SchreibweisenEintrag
{
  public string Bereich { get; set; } = "";
  public string Schreibweise { get; set; } = "";
  public string Ziel { get; set; } = "";
  public string Geschlecht { get; set; } = "";
}
