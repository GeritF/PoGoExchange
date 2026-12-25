using PoGoExchange.Services;
using System.IO.Compression;

namespace PoGoExchange.Tests;

public class FensterlageTests : IDisposable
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
  public void SpeichernUndLaden_LiefertDieselbeLage()
  {
    // Negative Position: Bildschirm links vom Hauptbildschirm
    var lage = new Fensterlage(-1200, 40, 411.5, 891.25, true);

    lage.Speichern(_ordner);

    Assert.Equal(lage, Fensterlage.Laden(_ordner));
  }

  [Fact]
  public void Laden_OhneDatei_LiefertNull()
  {
    Assert.Null(Fensterlage.Laden(_ordner));
  }

  [Theory]
  [InlineData("")]
  [InlineData("Schluessel;Wert\r\nX;abc\r\nY;1\r\nBreite;400\r\nHoehe;800\r\n")]
  [InlineData("Schluessel;Wert\r\nX;1\r\nY;1\r\nBreite;0\r\nHoehe;800\r\n")]
  [InlineData("Schluessel;Wert\r\nX;1\r\nY;1\r\nBreite;NaN\r\nHoehe;800\r\n")]
  public void Laden_UnbrauchbareDatei_LiefertNull(string inhalt)
  {
    Directory.CreateDirectory(_ordner);
    File.WriteAllText(Path.Combine(_ordner, Fensterlage.Datei), inhalt);

    Assert.Null(Fensterlage.Laden(_ordner));
  }

  [Fact]
  public void Sicherung_EnthaeltFensterlageNicht()
  {
    new Fensterlage(1, 2, 400, 800, false).Speichern(_ordner);
    File.WriteAllText(Path.Combine(_ordner, Dateinamen.Habe), "Guid\r\n");

    Sicherungen.Anlegen(_ordner, Sicherungen.Zeitpunkt(DateTime.UtcNow));

    var datei = Directory.GetFiles(_ordner, "*.zip", SearchOption.AllDirectories).Single();
    using var zip = ZipFile.OpenRead(datei);
    var namen = zip.Entries.Select(e => e.Name).ToList();
    Assert.Contains(Dateinamen.Habe, namen);
    Assert.DoesNotContain(Fensterlage.Datei, namen);
  }
}
