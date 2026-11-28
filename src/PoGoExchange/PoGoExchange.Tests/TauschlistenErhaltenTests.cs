using PoGoExchange.Models;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

// Button "erhalten" direkt in der Liste "Suche ich"
public class TauschlistenErhaltenTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_erhalten_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  private (Datenbestand Bestand, Guid Form) MitGlumandaSuche()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var pokemon = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 4);
    var form = bestand.Katalog.FormenZuPokemon(pokemon.Guid).First();
    bestand.Suche.Add(new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = pokemon.Guid,
      FormGuid = form.Guid,
      Shiny = true,
      Anzahl = 2
    });
    return (bestand, form.Guid);
  }

  [Fact]
  public void HatErhalten_NurInSucheIch()
  {
    var (bestand, _) = MitGlumandaSuche();

    var vm = new TauschlistenViewModel(new Navigation(), bestand, "");

    Assert.True(vm.Suche.HatErhalten);
    Assert.False(vm.Habe.HatErhalten);
    Assert.False(vm.Ueber.HatErhalten);
  }

  [Fact]
  public void Erhalten_OeffnetVorbelegteSeite_SpeichernZurueckZurListe()
  {
    var (bestand, form) = MitGlumandaSuche();
    var navigation = new Navigation();
    var vm = new TauschlistenViewModel(navigation, bestand, "");
    navigation.Oeffnen(vm);
    var zeile = Assert.Single(vm.Suche.Zeilen.OfType<AnzeigeZeile>());

    vm.Suche.ErhaltenCommand.Execute(zeile);

    var seite = Assert.IsType<HabeNeuViewModel>(navigation.AktuelleSeite);
    Assert.Equal("Erhalten", seite.Titel);
    Assert.True(seite.Merkmale.Shiny);
    Assert.Equal(form, seite.Ziel?.FormGuid);

    seite.SpeichernCommand.Execute(null);

    Assert.Same(vm, navigation.AktuelleSeite);
    Assert.Contains("Erhalten: #4 Glumanda", vm.Suche.Rueckmeldung);
    Assert.Contains("Fortschritt: 1/2", vm.Suche.Rueckmeldung);
    Assert.Single(vm.Habe.Zeilen.OfType<AnzeigeZeile>());
    Assert.Single(bestand.Habe);
  }
}
