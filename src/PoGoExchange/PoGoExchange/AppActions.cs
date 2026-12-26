using PoGoExchange.Services;
using System;
using System.Threading.Tasks;

namespace PoGoExchange;

public static class AppActions
{
  // Wird vom jeweiligen Plattformprojekt gesetzt
  public static Action? CloseApp { get; set; }

  // Helles oder dunkles Aussehen sofort anwenden; wird von App gesetzt
  public static Action<Darstellung>? DarstellungAnwenden { get; set; }

  // Text in die Zwischenablage kopieren; wird von der Oberflaeche (MainView) gesetzt
  public static Func<string, Task>? InZwischenablageKopieren { get; set; }

  // Text aus der Zwischenablage lesen; wird von der Oberflaeche (MainView) gesetzt
  public static Func<Task<string?>>? AusZwischenablageLesen { get; set; }

  // Datei ueber die Dateiauswahl speichern (Vorschlag fuer den Namen, Inhalt);
  // liefert false, wenn der Anwender abbricht
  public static Func<string, byte[], Task<bool>>? DateiSpeichern { get; set; }

  // Datei ueber die Dateiauswahl oeffnen; liefert null, wenn der Anwender abbricht
  public static Func<Task<byte[]?>>? DateiOeffnen { get; set; }

  // Text ueber das Teilen-Menue des Systems weitergeben (Text, Titel); wird nur
  // vom Android-Projekt gesetzt (MainActivity), sonst null
  public static Func<string, string, Task>? Teilen { get; set; }

  // Textdatei ueber das Teilen-Menue weitergeben (Dateiname, Inhalt, Titel),
  // z.B. wenn der Text fuer eine Nachricht zu lang ist; wie Teilen nur auf Android
  public static Func<string, byte[], string, Task>? TextdateiTeilen { get; set; }
}
