using PoGoExchange.Services;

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
  [InlineData("", "1", "400", "800")]
  [InlineData("abc", "1", "400", "800")]
  [InlineData("1", "1", "0", "800")]
  [InlineData("1", "1", "NaN", "800")]
  public void Laden_UnbrauchbareWerte_LiefertNull(string x, string y, string breite, string hoehe)
  {
    GeraeteEinstellungen.Setzen(
      _ordner,
      new Dictionary<string, string> {
        ["FensterX"] = x, ["FensterY"] = y, ["FensterBreite"] = breite, ["FensterHoehe"] = hoehe
      });

    Assert.Null(Fensterlage.Laden(_ordner));
  }
}
