using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

[Collection("Zwischenablage")]
public class VerwaltungViewModelTests
{
  [Fact]
  public void Darstellung_WirktSofortUndBleibtGespeichert()
  {
    var vorher = AppActions.DarstellungAnwenden;
    var ordner = Path.Combine(Path.GetTempPath(), $"pogo_verwaltung_{Guid.NewGuid():N}");
    var angewendet = new List<Darstellung>();
    AppActions.DarstellungAnwenden = angewendet.Add;
    try
    {
      var vm = new VerwaltungViewModel(null, ordner);
      Assert.Equal("Wie das System", vm.DarstellungAuswahl[vm.DarstellungIndex]);

      vm.DarstellungIndex = vm.DarstellungAuswahl.ToList().IndexOf("Dunkel");
      vm.DarstellungIndex = -1;

      Assert.Equal([Darstellung.Dunkel], angewendet);
      Assert.False(vm.HatDarstellungFehler);
      var neu = new VerwaltungViewModel(null, ordner);
      Assert.Equal("Dunkel", neu.DarstellungAuswahl[neu.DarstellungIndex]);
    }
    finally
    {
      AppActions.DarstellungAnwenden = vorher;
      if (Directory.Exists(ordner))
      {
        Directory.Delete(ordner, recursive: true);
      }
    }
  }

  [Fact]
  public void TauschlistenTexte_OhneDaten_KeinButton()
  {
    var vm = new VerwaltungViewModel(null, "/test/ordner");

    Assert.False(vm.HatTauschlistenTexte);
  }
}
