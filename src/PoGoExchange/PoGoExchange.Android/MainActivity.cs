using Android.App;
using Android.Content;
using Android.Content.PM;
using Avalonia.Android;
using System.IO;
using System.Threading.Tasks;

namespace PoGoExchange.Android;

[Activity(
  Label = "PoGoExchange.Android",
  Theme = "@style/MyTheme.NoActionBar",
  Icon = "@drawable/app_symbol",
  MainLauncher = true,
  ConfigurationChanges =
    ConfigChanges.Orientation | ConfigChanges.ScreenSize | ConfigChanges.UiMode)]
public class MainActivity : AvaloniaMainActivity
{
  protected override void OnCreate(global::Android.OS.Bundle? savedInstanceState)
  {
    base.OnCreate(savedInstanceState);
    AppActions.CloseApp = () => FinishAndRemoveTask();
    AppActions.Teilen = TextTeilen;
    AppActions.TextdateiTeilen = TextdateiTeilen;
  }

  // Android-Teilen-Menue (Sharesheet) fuer reinen Text: ACTION_SEND mit
  // text/plain ueber Intent.CreateChooser. Der Titel erscheint als Vorschau
  // und dient manchen Apps als Betreff (z.B. E-Mail).
  private Task TextTeilen(string text, string titel)
  {
    var senden = new Intent(Intent.ActionSend);
    senden.SetType("text/plain");
    senden.PutExtra(Intent.ExtraText, text);
    senden.PutExtra(Intent.ExtraTitle, titel);
    senden.PutExtra(Intent.ExtraSubject, titel);
    StartActivity(Intent.CreateChooser(senden, titel));
    return Task.CompletedTask;
  }

  // Wie TextTeilen, aber als Dateianhang. Die Kopie im Cache wird bei jedem
  // Teilen ersetzt, damit sich dort nichts ansammelt.
  private Task TextdateiTeilen(string name, byte[] inhalt, string titel)
  {
    var ordner = Path.Combine(CacheDir!.AbsolutePath, DateiProvider.Ordner);
    if (Directory.Exists(ordner))
    {
      Directory.Delete(ordner, recursive: true);
    }

    Directory.CreateDirectory(ordner);
    var pfad = Path.Combine(ordner, name);
    File.WriteAllBytes(pfad, inhalt);

    var uri = AndroidX.Core.Content.FileProvider.GetUriForFile(
      this, PackageName + DateiProvider.Endung, new Java.IO.File(pfad));
    var senden = new Intent(Intent.ActionSend);
    senden.SetType("text/plain");
    senden.PutExtra(Intent.ExtraStream, uri);
    senden.PutExtra(Intent.ExtraSubject, titel);

    // ClipData, damit das Leserecht auch bei der im Menue gewaehlten App ankommt
    senden.ClipData = ClipData.NewRawUri(titel, uri);
    senden.AddFlags(ActivityFlags.GrantReadUriPermission);
    StartActivity(Intent.CreateChooser(senden, titel));
    return Task.CompletedTask;
  }
}
