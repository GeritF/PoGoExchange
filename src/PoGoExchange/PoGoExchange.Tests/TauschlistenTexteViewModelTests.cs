using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

public class TauschlistenTexteViewModelTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_texte_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  [Fact]
  public void Speichern_UebernimmtTexte_UndZeigtSieBeimNaechstenOeffnen()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var vm = new TauschlistenTexteViewModel(bestand)
    {
      Kopftext = "Trainer: Gerit",
      Fusstext = "Danke!"
    };

    vm.SpeichernCommand.Execute(null);

    Assert.Equal("Gespeichert", vm.Meldung);
    var neu = new TauschlistenTexteViewModel(TestNutzdaten.Laden(_ordner, DateTime.UtcNow));
    Assert.Equal("Trainer: Gerit", neu.Kopftext);
    Assert.Equal("Danke!", neu.Fusstext);
  }

  [Fact]
  public void Verwaltung_OeffnetSeite()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var navigation = new Navigation();
    var vm = new VerwaltungViewModel(bestand, _ordner, "", navigation);

    vm.TauschlistenTexteOeffnenCommand.Execute(null);

    Assert.True(vm.HatTauschlistenTexte);
    Assert.IsType<TauschlistenTexteViewModel>(navigation.AktuelleSeite);
  }
}
