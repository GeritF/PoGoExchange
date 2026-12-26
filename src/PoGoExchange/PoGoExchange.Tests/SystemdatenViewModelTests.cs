using PoGoExchange.Diagnose;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

[Collection("Zwischenablage")]
public class SystemdatenViewModelTests
{
  [Fact]
  public async Task Kopieren_UebergibtStatusText()
  {
    var vorher = AppActions.InZwischenablageKopieren;
    string? kopiert = null;
    AppActions.InZwischenablageKopieren = text =>
    {
      kopiert = text;
      return Task.CompletedTask;
    };

    try
    {
      var vm = new SystemdatenViewModel(null, "/test/ordner", "");

      await vm.KopierenCommand.ExecuteAsync(null);

      Assert.Equal(vm.Status, kopiert);
      Assert.Contains("/test/ordner", kopiert);
      Assert.Equal("In die Zwischenablage kopiert", vm.Rueckmeldung);
    }
    finally
    {
      AppActions.InZwischenablageKopieren = vorher;
    }
  }

  [Fact]
  public async Task Kopieren_OhneZwischenablage_MeldetDas()
  {
    var vorher = AppActions.InZwischenablageKopieren;
    AppActions.InZwischenablageKopieren = null;

    try
    {
      var vm = new SystemdatenViewModel(null, "/test/ordner", "");

      await vm.KopierenCommand.ExecuteAsync(null);

      Assert.Contains("nicht verf\u00fcgbar", vm.Rueckmeldung);
    }
    finally
    {
      AppActions.InZwischenablageKopieren = vorher;
    }
  }

#if DEBUG
  // Der Button gehoert nur zum Debug-Build
  [Fact]
  public async Task ProtokollTeilen_UebergibtInhaltAuchBeiOffenerDatei()
  {
    var vorher = AppActions.TextdateiTeilen;
    var ordner = Path.Combine(Path.GetTempPath(), $"pogo_systemdaten_{Guid.NewGuid():N}");
    Directory.CreateDirectory(ordner);
    string? name = null;
    byte[]? inhalt = null;
    AppActions.TextdateiTeilen = (n, i, _) =>
    {
      name = n;
      inhalt = i;
      return Task.CompletedTask;
    };

    try
    {
      // Wie im RuckelWaechter: Datei bleibt waehrend des Teilens offen
      using var datei =
        new StreamWriter(Path.Combine(ordner, DiagnoseProtokoll.Datei)) { AutoFlush = true };
      datei.Write("Testzeile");
      var vm = new SystemdatenViewModel(null, ordner, "");

      await vm.ProtokollTeilenCommand.ExecuteAsync(null);

      Assert.True(vm.KannProtokollTeilen);
      Assert.Equal("", vm.ProtokollFehler);
      Assert.EndsWith(".txt", name);
      Assert.Equal("Testzeile"u8.ToArray(), inhalt);
    }
    finally
    {
      AppActions.TextdateiTeilen = vorher;
      Directory.Delete(ordner, recursive: true);
    }
  }
#endif

  [Fact]
  public void ProtokollTeilen_OhneTeilenMenue_KeinButton()
  {
    var vorher = AppActions.TextdateiTeilen;
    AppActions.TextdateiTeilen = null;
    try
    {
      Assert.False(new SystemdatenViewModel(null, "/test/ordner", "").KannProtokollTeilen);
    }
    finally
    {
      AppActions.TextdateiTeilen = vorher;
    }
  }

  [Fact]
  public void Status_EnthaeltNutzdatenVersionUndEigeneDaten()
  {
    var ordner = Path.Combine(Path.GetTempPath(), $"pogo_systemdaten_{Guid.NewGuid():N}");
    try
    {
      var bestand = TestNutzdaten.Laden(ordner, DateTime.UtcNow);

      var vm = new SystemdatenViewModel(bestand, ordner, "");

      Assert.Contains("Nutzdaten-Version: ", vm.Status);
      Assert.Contains("Eigene Pok\u00e9mon: 0", vm.Status);
      Assert.Contains("Shiny-Freischaltungen: 0", vm.Status);
    }
    finally
    {
      Directory.Delete(ordner, recursive: true);
    }
  }

  [Fact]
  public void Version_VierStellig_AuchImKopiertenText()
  {
    var vm = new SystemdatenViewModel(null, "/test/ordner", "");

    Assert.Matches(@"^Version [1-9]\d?(\.\d{1,2}){3} \S+ (Windows|Linux) \S+ $", vm.Version);
    Assert.Equal(vm.IstDebug ? "Debug" : "Release", vm.BuildArt);
    Assert.StartsWith($"Version: {Programmversion.Nummer} (", vm.Status);
  }

  [Fact]
  public void Hauptseite_Ladefehler_VerweistAufSystemdatenMitDetails()
  {
    var navigation = new Navigation();
    var hauptseite =
      new HauptseiteViewModel(navigation, null, "/test/ordner", "Datei defekt");
    navigation.Ersetzen(hauptseite);

    hauptseite.SystemdatenOeffnenCommand.Execute(null);

    Assert.Contains("Systemdaten", hauptseite.Meldungshinweis);
    var seite = Assert.IsType<SystemdatenViewModel>(navigation.AktuelleSeite);
    Assert.Contains("Datei defekt", seite.Status);
  }
}
