using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class ShinyFreischaltungsRegelnTests
{
  private static Pokemon Pkmn(bool inGo)
  {
    return new Pokemon { Guid = Guid.NewGuid(), DexNr = 999, Name = "Test", InGoVerfuegbar = inGo };
  }

  private static PokemonForm Form(Pokemon p, bool shiny)
  {
    return new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = p.Guid, ShinyVerfuegbar = shiny };
  }

  [Fact]
  public void Anwenden_FormWirdShiny_PokemonInGo_OriginaleUnveraendert()
  {
    var pokemon = Pkmn(inGo: false);
    var form = Form(pokemon, shiny: false);
    var freischaltung = new ShinyFreischaltung { FormGuid = form.Guid };

    var (neuePokemon, neueFormen) =
      ShinyFreischaltungsRegeln.Anwenden([pokemon], [form], [freischaltung]);

    Assert.True(Assert.Single(neueFormen).ShinyVerfuegbar);
    Assert.True(Assert.Single(neuePokemon).InGoVerfuegbar);
    Assert.False(form.ShinyVerfuegbar);
    Assert.False(pokemon.InGoVerfuegbar);
  }

  [Fact]
  public void Anwenden_OhnePassendeFreischaltung_GleicheObjekte()
  {
    var pokemon = Pkmn(inGo: true);
    var form = Form(pokemon, shiny: false);
    var unbekannt = new ShinyFreischaltung { FormGuid = Guid.NewGuid() };

    var (neuePokemon, neueFormen) =
      ShinyFreischaltungsRegeln.Anwenden([pokemon], [form], [unbekannt]);

    Assert.Same(form, Assert.Single(neueFormen));
    Assert.Same(pokemon, Assert.Single(neuePokemon));
  }

  [Fact]
  public void Bereinigen_EntferntNurOffiziellSchonVerfuegbare()
  {
    var pokemon = Pkmn(inGo: true);
    var jetztShiny = Form(pokemon, shiny: true);
    var nochNicht = Form(pokemon, shiny: false);
    var liste = new List<ShinyFreischaltung>
    {
      new() { FormGuid = jetztShiny.Guid },
      new() { FormGuid = nochNicht.Guid }
    };

    var entfernt = ShinyFreischaltungsRegeln.Bereinigen(liste, [jetztShiny, nochNicht]);

    Assert.Equal(1, entfernt);
    Assert.Equal(nochNicht.Guid, Assert.Single(liste).FormGuid);
  }
}
