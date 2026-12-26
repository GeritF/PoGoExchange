using PoGoExchange.Services;
using System.IO.Compression;

namespace PoGoExchange.Tests;

public class GeraeteEinstellungenTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_test_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  [Fact]
  public void FensterlageUndDarstellung_UeberschreibenSichNicht()
  {
    var lage = new Fensterlage(1, 2, 400, 800, false);
    DarstellungsWahl.Speichern(_ordner, Darstellung.Dunkel);
    lage.Speichern(_ordner);
    DarstellungsWahl.Speichern(_ordner, Darstellung.Hell);

    Assert.Equal(lage, Fensterlage.Laden(_ordner));
    Assert.Equal(Darstellung.Hell, DarstellungsWahl.Laden(_ordner));
  }

  [Fact]
  public void Darstellung_OhneDatei_FolgtDemSystem()
  {
    Assert.Equal(Darstellung.System, DarstellungsWahl.Laden(_ordner));
  }

  [Theory]
  [InlineData("")]
  [InlineData("kein CSV")]
  [InlineData("Schluessel;Wert\r\nDarstellung;Bunt\r\n")]
  public void Darstellung_UnbrauchbareDatei_FolgtDemSystem(string inhalt)
  {
    Directory.CreateDirectory(_ordner);
    File.WriteAllText(Path.Combine(_ordner, GeraeteEinstellungen.Datei), inhalt);

    Assert.Equal(Darstellung.System, DarstellungsWahl.Laden(_ordner));
  }

  [Fact]
  public void Sicherung_EnthaeltGeraeteEinstellungenNicht()
  {
    DarstellungsWahl.Speichern(_ordner, Darstellung.Dunkel);
    File.WriteAllText(Path.Combine(_ordner, Dateinamen.Habe), "Guid\r\n");

    Sicherungen.Anlegen(_ordner, Sicherungen.Zeitpunkt(DateTime.UtcNow));

    var datei = Directory.GetFiles(_ordner, "*.zip", SearchOption.AllDirectories).Single();
    using var zip = ZipFile.OpenRead(datei);
    var namen = zip.Entries.Select(e => e.Name).ToList();
    Assert.Contains(Dateinamen.Habe, namen);
    Assert.DoesNotContain(GeraeteEinstellungen.Datei, namen);
  }
}
