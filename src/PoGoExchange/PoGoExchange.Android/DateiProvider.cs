using Android.App;
using Android.Content;

namespace PoGoExchange.Android;

// Gibt Dateien fuer das Teilen-Menue frei. Android erlaubt keine direkten
// Dateipfade an andere Apps, nur content-URIs eines Providers. Erreichbar ist
// ausschliesslich der Ordner "teilen" im Cache (Resources/xml/teilen_pfade.xml),
// nicht der Datenordner; andere Apps duerfen nur die geteilte Datei lesen.
// Der Name haengt an der ApplicationId, damit zwei Fassungen der App (z.B. eine
// Test-App) nebeneinander installiert sein koennen.
[ContentProvider(
  ["${applicationId}" + Endung],
  Name = "com.GeritF.PoGoExchange.DateiProvider",
  Exported = false,
  GrantUriPermissions = true)]
[MetaData("android.support.FILE_PROVIDER_PATHS", Resource = "@xml/teilen_pfade")]
public class DateiProvider : AndroidX.Core.Content.FileProvider
{
  public const string Endung = ".dateien";
  public const string Ordner = "teilen";
}
