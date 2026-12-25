using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;

namespace PoGoExchange.Diagnose;

// Notizen fuer ruckler.log (siehe RuckelWaechter), auch aus ViewModels nutzbar.
// Im Release-Build entfernt der Compiler alle Aufrufe von Notiz samt ihren
// Argumenten.
public static class DiagnoseProtokoll
{
  public const string Datei = "ruckler.log";

  private static readonly ConcurrentQueue<string> Notizen = new();

  // Bisheriger Inhalt; der RuckelWaechter haelt die Datei zum Schreiben offen,
  // deshalb muss das Lesen gleichzeitiges Schreiben erlauben
  public static byte[] Lesen(string ordner)
  {
    using var strom = new FileStream(
      Path.Combine(ordner, Datei), FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
    using var puffer = new MemoryStream();
    strom.CopyTo(puffer);
    return puffer.ToArray();
  }

  // Setzt der RuckelWaechter beim Start; ohne ihn (z.B. in Tests) wird nichts gesammelt
  internal static bool Aktiv { get; private set; }

  // Merkt die Notiz nur vor; geschrieben wird sie vom Thread des RuckelWaechters,
  // damit der Dateizugriff die Oberflaeche nicht bremst
  [Conditional("DEBUG")]
  public static void Notiz(string text)
  {
    if (Aktiv)
    {
      Notizen.Enqueue($"{DateTime.Now:HH:mm:ss.fff}          {text}");
    }
  }

  private static long _letzterAbschnitt;

  // Notiert, wie lange der gerade beendete Abschnitt gedauert hat (Zeit seit
  // dem vorigen Aufruf bzw. dem Start des RuckelWaechters). Nur fuer Ablaeufe
  // auf einem Thread gedacht, z.B. den Programmstart.
  [Conditional("DEBUG")]
  public static void Abschnitt(string name)
  {
    if (!Aktiv)
    {
      return;
    }

    var dauer = Stopwatch.GetElapsedTime(_letzterAbschnitt).TotalMilliseconds;
    Notiz($"{dauer,5:F0} ms {name}");
    _letzterAbschnitt = Stopwatch.GetTimestamp();
  }

  internal static void Einschalten()
  {
    _letzterAbschnitt = Stopwatch.GetTimestamp();
    Aktiv = true;
  }

  internal static bool Entnehmen(out string? zeile)
  {
    return Notizen.TryDequeue(out zeile);
  }
}
