using CsvHelper;
using PoGoExchange.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace PoGoExchange.Services;

// Einstellungen dieses Geraets als Schluessel-Wert-Paare in geraet.csv, z.B.
// Fensterlage und Darstellung.
//
// Eigene Datei statt einstellungen.csv: Diese Werte sollen nicht in Sicherungen
// und Exportpakete gelangen (ein Handy soll nicht die Einstellungen vom Desktop
// uebernehmen). Speichern zaehlt auch nicht als "letzte Aenderung" der Listen.
public static class GeraeteEinstellungen
{
  public const string Datei = "geraet.csv";

  // Leer, wenn die Datei fehlt oder unlesbar ist (dann gelten die Vorgaben)
  public static Dictionary<string, string> Laden(string ordner)
  {
    var werte = new Dictionary<string, string>();
    var pfad = Path.Combine(ordner, Datei);
    if (!File.Exists(pfad))
    {
      return werte;
    }

    try
    {
      var zeilen = CsvSpeicher.LesenMitPruefung<SchluesselWert, SchluesselWertMap>(pfad).Eintraege;
      foreach (var zeile in zeilen)
      {
        werte[zeile.Schluessel] = zeile.Wert;
      }
    }
    catch (Exception ex) when (
      ex is IOException or UnauthorizedAccessException or CsvHelperException)
    {
      // Bewusst ohne Meldung: Es sind nur Einstellungen fuer den Komfort
    }

    return werte;
  }

  // Setzt nur die uebergebenen Schluessel, alle anderen bleiben erhalten.
  // Liefert false, wenn das Schreiben scheitert.
  public static bool Setzen(string ordner, IReadOnlyDictionary<string, string> neu)
  {
    var werte = Laden(ordner);
    foreach (var (schluessel, wert) in neu)
    {
      werte[schluessel] = wert;
    }

    try
    {
      Directory.CreateDirectory(ordner);
      CsvSpeicher.Schreiben<SchluesselWert, SchluesselWertMap>(
        Path.Combine(ordner, Datei),
        werte.Select(w => new SchluesselWert { Schluessel = w.Key, Wert = w.Value }));
      return true;
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return false;
    }
  }
}
