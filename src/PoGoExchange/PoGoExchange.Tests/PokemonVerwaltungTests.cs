using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class PokemonVerwaltungTests
{
  private readonly Pokemon _glumanda =
    new() { Guid = Guid.NewGuid(), DexNr = 4, Name = "Glumanda" };
  private readonly Katalog _katalog;

  public PokemonVerwaltungTests()
  {
    _katalog = new Katalog(
      [_glumanda],
      [new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = _glumanda.Guid }],
      [new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 }],
      [
        new SchreibweisenEintrag
        {
          Bereich = "Abschnitt", Schreibweise = "biete", Ziel = "abzugeben"
        }
      ]);
  }

  [Theory]
  [InlineData("", "Namen eingeben")]
  [InlineData("Ho Oh", "ein Wort")]
  [InlineData("Xy(z)", "Klammern")]
  [InlineData("Shiny", "andere Bedeutung")]
  [InlineData("Biete", "andere Bedeutung")]
  [InlineData("1:1", "andere Bedeutung")]
  [InlineData("GLUMANDA", "gibt es schon")]
  [InlineData("Gl\u00fcmanda", "gibt es schon")]
  public void NameFehler_Ungueltig(string name, string erwartet)
  {
    var fehler = PokemonVerwaltung.NameFehler(_katalog, name, null);

    Assert.NotNull(fehler);
    Assert.Contains(erwartet, fehler);
  }

  [Fact]
  public void NameFehler_GueltigerName_UndEigenerNameBeimBearbeiten()
  {
    Assert.Null(PokemonVerwaltung.NameFehler(_katalog, "Neumon", null));
    Assert.Null(PokemonVerwaltung.NameFehler(_katalog, "Glumanda", _glumanda.Guid));
  }

  [Theory]
  [InlineData(0, "zwischen")]
  [InlineData(100000, "zwischen")]
  [InlineData(4, "schon vergeben")]
  public void DexFehler_Ungueltig(int dex, string erwartet)
  {
    var fehler = PokemonVerwaltung.DexFehler(_katalog, dex, null);

    Assert.NotNull(fehler);
    Assert.Contains(erwartet, fehler);
  }

  [Fact]
  public void DexFehler_FreieNummer_Null()
  {
    Assert.Null(PokemonVerwaltung.DexFehler(_katalog, 1026, null));
  }

  [Fact]
  public void Anlegen_ErzeugtPokemonUndGrundform()
  {
    var pokemon = new List<Pokemon>();
    var formen = new List<PokemonForm>();

    var (neu, fehler) = PokemonVerwaltung.Anlegen(
      pokemon, formen, _katalog, 1026, " Neumon ", "Legendaer", true, true);

    Assert.Null(fehler);
    Assert.Same(neu, Assert.Single(pokemon));
    Assert.Equal("Neumon", neu!.Name);
    Assert.Equal("Legendaer", neu.Kategorie);
    Assert.True(neu.InGoVerfuegbar);
    var grundform = Assert.Single(formen);
    Assert.Equal(neu.Guid, grundform.PokemonGuid);
    Assert.Equal("", grundform.Form);
    Assert.True(grundform.ShinyVerfuegbar);
  }

  [Fact]
  public void Loeschen_Verwendet_Fehler()
  {
    var neumon = new Pokemon { Guid = Guid.NewGuid(), DexNr = 1026, Name = "Neumon" };
    var pokemon = new List<Pokemon> { neumon };
    var suche = new[] { new SucheEintrag { Guid = Guid.NewGuid(), PokemonGuid = neumon.Guid } };

    var fehler = PokemonVerwaltung.Loeschen(pokemon, [], neumon, [], suche, []);

    Assert.NotNull(fehler);
    Assert.Contains(ListenNamen.Suche, fehler);
    Assert.Single(pokemon);
  }

  [Fact]
  public void Loeschen_Unbenutzt_EntferntAuchEigeneFormen()
  {
    var neumon = new Pokemon { Guid = Guid.NewGuid(), DexNr = 1026, Name = "Neumon" };
    var anderes = new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = _glumanda.Guid };
    var pokemon = new List<Pokemon> { neumon };
    var formen = new List<PokemonForm>
    {
      new() { Guid = Guid.NewGuid(), PokemonGuid = neumon.Guid },
      anderes
    };

    var fehler = PokemonVerwaltung.Loeschen(pokemon, formen, neumon, [], [], []);

    Assert.Null(fehler);
    Assert.Empty(pokemon);
    Assert.Same(anderes, Assert.Single(formen));
  }
}
