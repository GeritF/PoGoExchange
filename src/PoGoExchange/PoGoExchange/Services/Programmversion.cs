using System;

namespace PoGoExchange.Services;

// Version, Plattform und Art des Builds fuer die Anzeige unter "Systemdaten".
// Die Nummer selbst steht in Directory.Build.props.
public static class Programmversion
{
  public static string Nummer { get; } =
    typeof(Programmversion).Assembly.GetName().Version?.ToString(4) ?? "unbekannt";

  public static string Plattform { get; } =
    OperatingSystem.IsAndroid() ? "Android" :
    OperatingSystem.IsWindows() ? "Windows" :
    OperatingSystem.IsLinux() ? "Linux" :
    "Unbekannte Plattform";

#if DEBUG
  public static bool IstDebug => true;
#else
  public static bool IstDebug => false;
#endif

  public static string Art => IstDebug ? "Debug" : "Release";
}
