using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class PokemonAbgleichTests
{
  private static Pokemon Pkmn(int dex, string name)
  {
    return new Pokemon { Guid = Guid.NewGuid(), DexNr = dex, Name = name };
  }

  // Massgeblich ist die Dex-Nummer, nicht der Name
  [Fact]
  public void Finden_UeberDexNummer_AuchBeiAnderemNamen()
  {
    var eigenes = Pkmn(1026, "Neumon");
    var anderes = Pkmn(1027, "Zweimon");
    var offiziell = Pkmn(1026, "Offimon");

    var uebernahmen = PokemonAbgleich.Finden([eigenes, anderes], [offiziell]);

    var u = Assert.Single(uebernahmen);
    Assert.Same(eigenes, u.Eigenes);
    Assert.Same(offiziell, u.Offiziell);
  }

  [Fact]
  public void Uebernehmen_StelltListenUndFormenUm_EntferntEigenes()
  {
    var eigenes = Pkmn(1026, "Neumon");
    var offiziell = Pkmn(1026, "Offimon");
    var form = new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = eigenes.Guid };
    var eigenePokemon = new List<Pokemon> { eigenes };
    var eigeneFormen = new List<PokemonForm> { form };
    var habe = new List<HabeEintrag>
    {
      new() { Guid = Guid.NewGuid(), PokemonGuid = eigenes.Guid, FormGuid = form.Guid }
    };
    var suche = new List<SucheEintrag>
    {
      new() { Guid = Guid.NewGuid(), PokemonGuid = eigenes.Guid }
    };
    var ueber = new List<UeberEintrag>
    {
      new() { Guid = Guid.NewGuid(), PokemonGuid = eigenes.Guid, FormGuid = form.Guid }
    };

    PokemonAbgleich.Uebernehmen(
      [new PokemonUebernahme(eigenes, offiziell)], eigenePokemon, eigeneFormen, habe, suche, ueber);

    Assert.Empty(eigenePokemon);
    Assert.Equal(offiziell.Guid, Assert.Single(eigeneFormen).PokemonGuid);
    Assert.Equal(offiziell.Guid, Assert.Single(habe).PokemonGuid);
    Assert.Equal(offiziell.Guid, Assert.Single(suche).PokemonGuid);
    Assert.Equal(offiziell.Guid, Assert.Single(ueber).PokemonGuid);
    Assert.Equal(form.Guid, Assert.Single(habe).FormGuid);
  }
}
