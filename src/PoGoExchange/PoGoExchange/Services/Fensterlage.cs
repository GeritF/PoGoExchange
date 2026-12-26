using System;
using System.Collections.Generic;
using System.Globalization;

namespace PoGoExchange.Services;

// Letzte Lage des Hauptfensters (nur Desktop), gespeichert in geraet.csv.
// X und Y in Bildschirmpixeln, Breite und Hoehe in Avalonia-Einheiten.
// Bei Maximiert beschreiben die Werte die Lage im Normalzustand.
public sealed record Fensterlage(int X, int Y, double Breite, double Hoehe, bool Maximiert)
{
  // Vor den Schluesseln in der Datei, z.B. "FensterX"
  private const string Vorsatz = "Fenster";

  // null, wenn die Werte fehlen oder unbrauchbar sind (dann gilt die Standardlage)
  public static Fensterlage? Laden(string ordner)
  {
    var werte = GeraeteEinstellungen.Laden(ordner);
    try
    {
      var lage = new Fensterlage(
        int.Parse(Wert(werte, nameof(X)), CultureInfo.InvariantCulture),
        int.Parse(Wert(werte, nameof(Y)), CultureInfo.InvariantCulture),
        double.Parse(Wert(werte, nameof(Breite)), CultureInfo.InvariantCulture),
        double.Parse(Wert(werte, nameof(Hoehe)), CultureInfo.InvariantCulture),
        Wert(werte, nameof(Maximiert)) == "1");
      return lage is { Breite: >= 1 and <= 100000, Hoehe: >= 1 and <= 100000 } ? lage : null;
    }
    catch (Exception ex) when (ex is FormatException or OverflowException)
    {
      return null;
    }
  }

  // Ein Fehler beim Schreiben wird uebergangen: Die Lage ist nur Komfort und
  // darf das Beenden nicht stoeren
  public void Speichern(string ordner)
  {
    GeraeteEinstellungen.Setzen(
      ordner,
      new Dictionary<string, string> {
        [Vorsatz + nameof(X)] = X.ToString(CultureInfo.InvariantCulture),
        [Vorsatz + nameof(Y)] = Y.ToString(CultureInfo.InvariantCulture),
        [Vorsatz + nameof(Breite)] = Breite.ToString(CultureInfo.InvariantCulture),
        [Vorsatz + nameof(Hoehe)] = Hoehe.ToString(CultureInfo.InvariantCulture),
        [Vorsatz + nameof(Maximiert)] = Maximiert ? "1" : "0"
      });
  }

  private static string Wert(Dictionary<string, string> werte, string name)
  {
    return werte.GetValueOrDefault(Vorsatz + name, "");
  }
}
