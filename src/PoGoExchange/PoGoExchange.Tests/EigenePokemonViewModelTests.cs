using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

public class EigenePokemonViewModelTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_eigenepokemon_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  [Fact]
  public void Neu_Speichern_ZurueckZurListeMitEintrag()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var navigation = new Navigation();
    var verwaltung = new VerwaltungViewModel(bestand, _ordner, "", navigation);
    navigation.Oeffnen(verwaltung);
    verwaltung.EigenePokemonOeffnenCommand.Execute(null);
    var liste = Assert.IsType<EigenePokemonViewModel>(navigation.AktuelleSeite);
    Assert.True(liste.KeineVorhanden);

    liste.NeuCommand.Execute(null);
    var seite = Assert.IsType<EigenesPokemonViewModel>(navigation.AktuelleSeite);
    seite.DexText = "#1026";
    seite.Name = "Neumon";
    seite.ShinyVerfuegbar = true;
    Assert.Equal("Region: Unbekannt", seite.RegionText);
    seite.SpeichernCommand.Execute(null);

    Assert.Same(liste, navigation.AktuelleSeite);
    Assert.Equal("#1026 Neumon", Assert.Single(liste.Liste).Text);
    Assert.Equal("Pok\u00e9mon angelegt", liste.Rueckmeldung);
    var form = Assert.Single(bestand.EigeneFormen);
    Assert.True(bestand.Katalog.FormZuGuid(form.Guid)?.ShinyVerfuegbar);
  }

  [Theory]
  [InlineData("abc", "Neumon", "als Zahl")]
  [InlineData("4", "Neumon", "schon vergeben")]
  [InlineData("1026", "Ho Oh", "ein Wort")]
  public void Speichern_Ungueltig_Meldung(string dex, string name, string erwartet)
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var aufgerufen = false;
    var seite = new EigenesPokemonViewModel(bestand, _ => aufgerufen = true)
    {
      DexText = dex,
      Name = name
    };

    seite.SpeichernCommand.Execute(null);

    Assert.False(aufgerufen);
    Assert.Contains(erwartet, seite.Meldung);
    Assert.Empty(bestand.EigenePokemon);
  }
}
