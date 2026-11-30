using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

// Regionen in fremden Listen: "Raichu (Alola)", "Raichu Alola",
// "Laschoking (Kanto)" fuer die normale Form
public class TauschlistenImportRegionenTests
{
  private readonly Dictionary<string, PokemonForm> _formen = new();
  private readonly Katalog _katalog;

  public TauschlistenImportRegionenTests()
  {
    var pokemon = new List<Pokemon>();

    void Anlegen(string schluessel, int dex, string name, string form = "", string region = "")
    {
      var p = pokemon.FirstOrDefault(x => x.DexNr == dex);
      if (p == null)
      {
        p = new Pokemon { Guid = Guid.NewGuid(), DexNr = dex, Name = name };
        pokemon.Add(p);
      }

      _formen[schluessel] = new PokemonForm
      {
        Guid = Guid.NewGuid(), PokemonGuid = p.Guid, Form = form, Region = region
      };
    }

    Anlegen("raichu", 26, "Raichu");
    Anlegen("raichuAlola", 26, "Raichu", region: "Alola");
    Anlegen("mauzi", 52, "Mauzi");
    Anlegen("mauziAlola", 52, "Mauzi", region: "Alola");
    Anlegen("mauziGalar", 52, "Mauzi", region: "Galar");
    Anlegen("tauros", 128, "Tauros");
    Anlegen("taurosGefecht", 128, "Tauros", "Gefechtsvariante", "Paldea");
    Anlegen("taurosFlamme", 128, "Tauros", "Flammenvariante", "Paldea");
    Anlegen("laschoking", 199, "Laschoking");
    Anlegen("laschokingGalar", 199, "Laschoking", region: "Galar");

    _katalog = new Katalog(
      pokemon,
      _formen.Values,
      [
        new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 },
        new RegionBereich { Region = "Johto", DexVon = 152, DexBis = 251 },
        new RegionBereich { Region = "Alola", DexVon = 722, DexBis = 807 },
        new RegionBereich { Region = "Galar", DexVon = 810, DexBis = 898 },
        new RegionBereich { Region = "Paldea", DexVon = 906, DexBis = 1025 }
      ]);
  }

  private ImportErgebnis Einlesen(string zeile)
  {
    return TauschlistenImport.Einlesen(_katalog, "Suche:\n" + zeile + "\n");
  }

  [Theory]
  [InlineData("- Raichu (Alola)", "raichuAlola")]
  [InlineData("- Raichu Alola", "raichuAlola")]
  [InlineData("- Raichu (Alola-Form) - Shiny", "raichuAlola")]
  [InlineData("- Raichu (alola Form)", "raichuAlola")]
  [InlineData("- Raichu - Alola", "raichuAlola")]
  [InlineData("- Raichu - Alola-Form", "raichuAlola")]
  [InlineData("- Mauzi (Galar)", "mauziGalar")]
  [InlineData("- Mauzi (Kanto)", "mauzi")]
  [InlineData("- #52 Mauzi - Kanto", "mauzi")]
  [InlineData("- Tauros (Paldea) Gefechtsvariante", "taurosGefecht")]
  [InlineData("- Galar-Mauzi", "mauziGalar")]
  [InlineData("- Alola Raichu - Shiny", "raichuAlola")]
  [InlineData("- Kanto-Mauzi", "mauzi")]
  [InlineData("- Paldea-Tauros Gefechtsvariante", "taurosGefecht")]
  public void Region_WirdErkannt_OhneHinweis(string zeile, string erwartet)
  {
    var import = Einlesen(zeile);

    Assert.Empty(import.Fehler);
    Assert.Empty(import.Hinweise);
    Assert.Equal(_formen[erwartet].Guid, Assert.Single(import.Eintraege).FormGuid);
  }

  // Eine fremde Region ohne passende Form ist ein Fehler, auch "Kanto" bei
  // einem Pokemon aus Johto (#199), damit solche Angaben auffallen
  [Theory]
  [InlineData("- Raichu (Galar)")]
  [InlineData("- Laschoking (Kanto)")]
  [InlineData("- Galar-Raichu")]
  public void FremdeRegionOhneForm_Fehler(string zeile)
  {
    var import = Einlesen(zeile);

    Assert.Empty(import.Eintraege);
    Assert.Contains("Form nicht gefunden", Assert.Single(import.Fehler).Grund);
  }

  // Drei Paldea-Formen: ohne Formtext ist die Angabe mehrdeutig
  [Fact]
  public void RegionMitMehrerenFormen_OhneFormtext_Fehler()
  {
    var import = Einlesen("- Tauros (Paldea)");

    Assert.Empty(import.Eintraege);
    Assert.Contains("Form nicht gefunden", Assert.Single(import.Fehler).Grund);
  }

  [Fact]
  public void VorsilbeUndAndereRegion_Fehler()
  {
    var import = Einlesen("- Galar-Mauzi - Alola");

    Assert.Empty(import.Eintraege);
    Assert.Contains("Widerspr\u00fcchliche Regionen", Assert.Single(import.Fehler).Grund);
  }
}
