using Android.App;
using Android.Content;
using Android.Content.PM;
using Avalonia.Android;
using System.Threading.Tasks;

namespace PoGoExchange.Android;

[Activity(
  Label = "PoGoExchange.Android",
  Theme = "@style/MyTheme.NoActionBar",
  Icon = "@drawable/icon",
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
}
