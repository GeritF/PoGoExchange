using PoGoExchange.Models;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

// Rueckfrage beim Speichern von "Erhalten", wenn das Exemplar keine noch
// offene Zeile in "Suche ich" erfuellt
public class ErhaltenRueckfrageTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_rueckfrage_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  private (Datenbestand Bestand, SucheEintrag Shiny, SucheEintrag Hundert) Vorbereiten(
    int shinyAnzahl,
    int shinyVorhanden)
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var pokemon = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 4);
    var form = bestand.Katalog.FormenZuPokemon(pokemon.Guid).First();
    var shiny = new SucheEintrag
    {
      Guid = Guid.NewGuid(), PokemonGuid = pokemon.Guid, FormGuid = form.Guid,
      Shiny = true, Anzahl = shinyAnzahl
    };
    var hundert = new SucheEintrag
    {
      Guid = Guid.NewGuid(), PokemonGuid = pokemon.Guid, FormGuid = form.Guid,
      Shiny = true, Hundert = true, Anzahl = 1
    };
    bestand.Suche.AddRange([shiny, hundert]);
    for (var i = 0; i < shinyVorhanden; i++)
    {
      bestand.Habe.Add(new HabeEintrag
      {
        Guid = Guid.NewGuid(), PokemonGuid = pokemon.Guid, FormGuid = form.Guid,
        Shiny = true, Anzahl = 1
      });
    }

    return (bestand, shiny, hundert);
  }

  // "2x Shiny" ist erledigt, offen ist nur "1x Shiny [100er]"; erhalten wird
  // ein Shiny ohne 100er
  private (HabeNeuViewModel Seite, List<HabeAnlegeErgebnis> Gespeichert, Datenbestand Bestand)
    OhneHundertBeiErledigterGrundzeile()
  {
    var (bestand, _, hundert) = Vorbereiten(shinyAnzahl: 2, shinyVorhanden: 2);
    var gespeichert = new List<HabeAnlegeErgebnis>();
    var seite = HabeNeuViewModel.FuerErhalten(bestand, hundert, gespeichert.Add, new Navigation());
    seite.Merkmale.Hundert = false;
    return (seite, gespeichert, bestand);
  }

  [Fact]
  public void KeineOffeneZeileErfuellt_Rueckfrage_NichtsGespeichert()
  {
    var (seite, gespeichert, bestand) = OhneHundertBeiErledigterGrundzeile();

    seite.SpeichernCommand.Execute(null);

    Assert.True(seite.RueckfrageSichtbar);
    Assert.Contains("offen: Glumanda - Shiny [100er]", seite.RueckfrageText);
    Assert.Empty(gespeichert);
    Assert.Equal(2, bestand.Habe.Count);
  }

  [Fact]
  public void Rueckfrage_TrotzdemSpeichern_Speichert()
  {
    var (seite, gespeichert, bestand) = OhneHundertBeiErledigterGrundzeile();
    seite.SpeichernCommand.Execute(null);

    seite.TrotzdemSpeichernCommand.Execute(null);

    Assert.False(seite.RueckfrageSichtbar);
    Assert.Single(gespeichert);
    Assert.Equal(3, bestand.Habe.Sum(h => h.Anzahl));
  }

  [Fact]
  public void Rueckfrage_NichtSpeichern_NichtsGespeichert()
  {
    var (seite, gespeichert, bestand) = OhneHundertBeiErledigterGrundzeile();
    seite.SpeichernCommand.Execute(null);

    seite.NichtSpeichernCommand.Execute(null);

    Assert.False(seite.RueckfrageSichtbar);
    Assert.Empty(gespeichert);
    Assert.Equal(2, bestand.Habe.Count);
  }

  // "5x Shiny" ist noch offen: ein Shiny ohne 100er zaehlt dort, keine Rueckfrage
  [Fact]
  public void GrundzeileNochOffen_KeineRueckfrage()
  {
    var (bestand, _, hundert) = Vorbereiten(shinyAnzahl: 5, shinyVorhanden: 1);
    var gespeichert = new List<HabeAnlegeErgebnis>();
    var seite = HabeNeuViewModel.FuerErhalten(bestand, hundert, gespeichert.Add, new Navigation());
    seite.Merkmale.Hundert = false;

    seite.SpeichernCommand.Execute(null);

    Assert.False(seite.RueckfrageSichtbar);
    Assert.Single(gespeichert);
  }

  // "Neues Exemplar" (nicht "Erhalten") fragt nie nach
  [Fact]
  public void NeuesExemplar_OhneSuche_KeineRueckfrage()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var gespeichert = new List<HabeAnlegeErgebnis>();
    var seite = new HabeNeuViewModel(bestand, gespeichert.Add) { Suchtext = "4" };
    seite.Auswahl = seite.Ziele.First();

    seite.SpeichernCommand.Execute(null);

    Assert.False(seite.RueckfrageSichtbar);
    Assert.Single(gespeichert);
  }
}
