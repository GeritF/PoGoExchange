#if DEBUG
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using PoGoExchange.Services;
using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace PoGoExchange.Diagnose;

// Protokolliert, wenn die Oberflaeche laenger nicht reagiert, und was der
// Anwender davor getan hat. Nur im Debug-Build enthalten.
//
// Ein eigener Thread stellt laufend einen leeren Auftrag mit niedriger
// Prioritaet in die Warteschlange der Oberflaeche und misst, wann er an die
// Reihe kommt. Das ist erst der Fall, wenn alles Wichtigere (Eingaben, Layout,
// Zeichnen auf dem UI-Thread) erledigt ist. Gemessen wird also die gesamte
// Zeit, in der die Oberflaeche beschaeftigt war, nicht ein einzelner Aufruf.
//
// Grenzen: Beginnt die Blockade waehrend der Pause, fehlen bis zu PauseMs.
// Arbeit ausserhalb des UI-Threads zaehlt nicht mit. Friert Android die App im
// Hintergrund ein, kann danach ein einzelner, zu hoher Wert erscheinen.
//
// Ausgabe: ruckler.log im Datenordner (bei jedem Start neu) und Konsole
// (auf Android im logcat). Die Uhrzeit einer Blockade ist ihr Ende; die
// Ausloeser stehen in den Zeilen darueber.
public static class RuckelWaechter
{
  private const int SchwelleMs = 100;
  private const int PauseMs = 20;
  private const int MaxTextlaenge = 60;

  private static int _gestartet;

  // Name der angezeigten Seite; wird nur auf dem UI-Thread aufgerufen
  public static Func<string?>? Seite { get; set; }

  // Weitere Aufrufe bleiben ohne Wirkung
  public static void Starten()
  {
    if (Interlocked.Exchange(ref _gestartet, 1) != 0)
    {
      return;
    }

    DiagnoseProtokoll.Einschalten();
    VorlaufNotieren();
    new Thread(Ueberwachen) { IsBackground = true, Name = "RuckelWaechter" }.Start();
  }

  // Zeit vom Prozessstart bis hierher (.NET-Laufzeit, Avalonia-Plattform)
  private static void VorlaufNotieren()
  {
    try
    {
      using var prozess = Process.GetCurrentProcess();
      var vorlauf = (DateTime.Now - prozess.StartTime).TotalMilliseconds;
      DiagnoseProtokoll.Notiz($"{vorlauf,5:F0} ms Vorlauf seit Prozessstart");
    }
    catch (Exception)
    {
      // Nicht jede Plattform liefert die Startzeit; Diagnose darf nie stoeren
    }
  }

  // Schreibt Klicks, Eingaben und Auswahlen unterhalb der Wurzel mit. Gilt
  // dadurch ohne weiteres Zutun auch fuer neue Seiten.
  public static void Beobachten(Interactive wurzel)
  {
    wurzel.AddHandler(
      Button.ClickEvent, (_, e) => KlickNotieren(e.Source), handledEventsToo: true);
    wurzel.AddHandler(
      TextBox.TextChangedEvent, (_, e) => EingabeNotieren(e.Source), handledEventsToo: true);
    wurzel.AddHandler(
      SelectingItemsControl.SelectionChangedEvent,
      (_, e) => AuswahlNotieren(e),
      handledEventsToo: true);
  }

  private static void KlickNotieren(object? quelle)
  {
    if (quelle is ToggleButton schalter)
    {
      var zustand = schalter.IsChecked == true ? "an" : "aus";
      DiagnoseProtokoll.Notiz($"Schalter \"{Kurz(schalter.Content)}\": {zustand}");
    }
    else if (quelle is Button button)
    {
      DiagnoseProtokoll.Notiz($"Klick \"{Kurz(button.Content)}\"");
    }
  }

  private static void EingabeNotieren(object? quelle)
  {
    if (quelle is TextBox feld)
    {
      DiagnoseProtokoll.Notiz($"Eingabe \"{Kurz(feld.Text)}\"");
    }
  }

  private static void AuswahlNotieren(SelectionChangedEventArgs e)
  {
    if (e.AddedItems.Count > 0)
    {
      DiagnoseProtokoll.Notiz($"Auswahl \"{Kurz(e.AddedItems[0])}\"");
    }
  }

  private static string Kurz(object? inhalt)
  {
    var text = inhalt switch
    {
      HeaderedContentControl karte => karte.Header?.ToString(),
      ContentControl element => element.Content?.ToString(),
      TextBlock block => block.Text,
      // Kacheln der Hauptseite: Symbol und Beschriftung
      Panel flaeche => flaeche.Children.OfType<TextBlock>().FirstOrDefault()?.Text,
      AnzeigeZeile zeile => zeile.Anzeige,
      SuchZiel ziel => ziel.Anzeige,
      _ => inhalt?.ToString()
    } ?? "";
    text = text.ReplaceLineEndings(" ");
    return text.Length <= MaxTextlaenge ? text : text[..MaxTextlaenge] + "...";
  }

  private static void Ueberwachen()
  {
    using var datei = ProtokollOeffnen();
    Melden(datei, $"Start, Schwelle {SchwelleMs} ms");

    var vorher = "Programmstart";
    using var fertig = new AutoResetEvent(false);
    while (true)
    {
      var nachher = vorher;
      var beginn = Stopwatch.GetTimestamp();
      Dispatcher.UIThread.Post(
        () =>
        {
          nachher = Seite?.Invoke() ?? nachher;
          fertig.Set();
        },
        DispatcherPriority.Background);
      fertig.WaitOne();

      var dauer = (long)Stopwatch.GetElapsedTime(beginn).TotalMilliseconds;
      while (DiagnoseProtokoll.Entnehmen(out var notiz))
      {
        Schreiben(datei, notiz!);
      }

      var ort = vorher == nachher ? nachher : $"{vorher} -> {nachher}";
      if (dauer >= SchwelleMs)
      {
        Melden(datei, $"{dauer,5} ms blockiert: {ort}");
      }
      else if (vorher != nachher)
      {
        Melden(datei, $"         Seite: {ort}");
      }

      vorher = nachher;
      Thread.Sleep(PauseMs);
    }
  }

  // Ohne Datei (z.B. zweites Fenster offen) bleibt die Ausgabe auf der Konsole
  private static StreamWriter? ProtokollOeffnen()
  {
    try
    {
      var ordner = Datenordner.Standard();
      Directory.CreateDirectory(ordner);
      return new StreamWriter(Path.Combine(ordner, DiagnoseProtokoll.Datei)) { AutoFlush = true };
    }
    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
    {
      return null;
    }
  }

  private static void Melden(StreamWriter? datei, string text)
  {
    Schreiben(datei, $"{DateTime.Now:HH:mm:ss.fff} {text}");
  }

  private static void Schreiben(StreamWriter? datei, string zeile)
  {
    Console.WriteLine("Ruckler: " + zeile);
    try
    {
      datei?.WriteLine(zeile);
    }
    catch (IOException)
    {
      // Diagnose darf die App nie stoeren (z.B. Speicher voll)
    }
  }
}
#endif
