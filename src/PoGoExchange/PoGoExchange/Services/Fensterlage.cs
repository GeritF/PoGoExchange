using CsvHelper;
using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;

namespace PoGoExchange.Services;

// Letzte Lage des Hauptfensters (nur Desktop), gespeichert in fenster.csv.
// X und Y in Bildschirmpixeln, Breite und Hoehe in Avalonia-Einheiten.
// Bei Maximiert beschreiben die Werte die Lage im Normalzustand.
//
// Eigene Datei statt einstellungen.csv: Die Lage gehoert zu diesem Geraet und
// darf nicht in Sicherungen und Exportpakete gelangen. Speichern zaehlt auch
// nicht als "letzte Aenderung" der Listen.
public sealed record Fensterlage(int X, int Y, double Breite, double Hoehe, bool Maximiert)
{
  public const string Datei = "fenster.csv";

  // null, wenn die Datei fehlt oder unbrauchbar ist (dann gilt die Standardlage)
  public static Fensterlage? Laden(string ordner)
  {
    var pfad = Path.Combine(ordner, Datei);
    if (!File.Exists(pfad))
    {
      return null;
    }

    try
    {
      var werte = CsvSpeicher.LesenMitPruefung<SchluesselWert, SchluesselWertMap>(pfad).Eintraege;
      var lage = new Fensterlage(
        int.Parse(Wert(werte, nameof(X)), CultureInfo.InvariantCulture),
        int.Parse(Wert(werte, nameof(Y)), CultureInfo.InvariantCulture),
        double.Parse(Wert(werte, nameof(Breite)), CultureInfo.InvariantCulture),
        double.Parse(Wert(werte, nameof(Hoehe)), CultureInfo.InvariantCulture),
        Wert(werte, nameof(Maximiert)) == "1");
      return lage is { Breite: >= 1 and <= 100000, Hoehe: >= 1 and <= 100000 } ? lage : null;
    }
    catch (Exception ex) when (
      ex is IOException or UnauthorizedAccessException or CsvHelperException
        or FormatException or OverflowException)
    {
      return null;
    }
  }

  // Ein Fehler beim Schreiben wird uebergangen: Die Lage ist nur Komfort und
  // darf das Beenden nicht stoeren
  public void Speichern(string ordner)
  {
    List<SchluesselWert> werte =
    [
      new() { Schluessel = nameof(X), Wert = X.ToString(CultureInfo.InvariantCulture) },
      new() { Schluessel = nameof(Y), Wert = Y.ToString(CultureInfo.InvariantCulture) },
      new() { Schluessel = nameof(Breite), Wert = Breite.ToString(CultureInfo.InvariantCulture) },
      new() { Schluessel = nameof(Hoehe), Wert = Hoehe.ToString(CultureInfo.InvariantCulture) },
      new() { Schluessel = nameof(Maximiert), Wert = Maximiert ? "1" : "0" }
    ];

    try
    {
      Directory.CreateDirectory(ordner);
      CsvSpeicher.Schreiben<SchluesselWert, SchluesselWertMap>(Path.Combine(ordner, Datei), werte);
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      // Bewusst ignoriert, siehe Kommentar oben
    }
  }

  private static string Wert(List<SchluesselWert> werte, string schluessel)
  {
    return werte.FirstOrDefault(w => w.Schluessel == schluessel)?.Wert ?? "";
  }
}
