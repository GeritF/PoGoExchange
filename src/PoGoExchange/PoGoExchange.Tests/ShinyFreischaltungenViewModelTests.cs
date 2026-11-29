using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

// Testdaten: Flabebe "Blau" ist die einzige Form ohne Shiny
public class ShinyFreischaltungenViewModelTests : IDisposable
{
  private static readonly Guid FlabebeBlau = Guid.Parse("42cfeac1-fbdd-4cb6-b10f-0c342f7a8067");

  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_shiny_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  [Fact]
  public void Liste_NurFormenOhneShiny()
  {
    var vm = new ShinyFreischaltungenViewModel(TestNutzdaten.Laden(_ordner, DateTime.UtcNow));

    var zeile = Assert.Single(vm.Zeilen);
    Assert.Equal(FlabebeBlau, zeile.FormGuid);
    Assert.False(zeile.Freigeschaltet);
    Assert.Equal("freischalten", zeile.ButtonText);
  }

  [Fact]
  public void Freischalten_UndZuruecknehmen_WirkenImKatalog()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var vm = new ShinyFreischaltungenViewModel(bestand);

    Assert.Single(vm.Zeilen).UmschaltenCommand.Execute(null);

    Assert.True(Assert.Single(vm.Zeilen).Freigeschaltet);
    Assert.StartsWith("Shiny freigeschaltet", vm.Meldung);
    Assert.True(bestand.Katalog.FormZuGuid(FlabebeBlau)?.ShinyVerfuegbar);

    Assert.Single(vm.Zeilen).UmschaltenCommand.Execute(null);

    Assert.False(Assert.Single(vm.Zeilen).Freigeschaltet);
    Assert.False(bestand.Katalog.FormZuGuid(FlabebeBlau)?.ShinyVerfuegbar);
  }
}
