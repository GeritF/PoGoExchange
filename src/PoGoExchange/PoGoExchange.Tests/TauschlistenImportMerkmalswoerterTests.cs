using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

// Merkmalswoerter an beliebiger Stelle ("Weibliches Quabbel") und Pokemon,
// deren Geschlecht Teil der Art ist (Nidoran). Die Schreibweisen stehen hier
// im Code, damit der Test nicht vom Inhalt von schreibweisen.csv abhaengt.
public class TauschlistenImportMerkmalswoerterTests
{
  private readonly Dictionary<string, PokemonForm> _formen = new();
  private readonly Katalog _katalog;

  public TauschlistenImportMerkmalswoerterTests()
  {
    var pokemon = new List<Pokemon>();

    void Anlegen(string schluessel, int dex, string name, string form = "")
    {
      var p = pokemon.FirstOrDefault(x => x.DexNr == dex);
      if (p == null)
      {
        p = new Pokemon { Guid = Guid.NewGuid(), DexNr = dex, Name = name };
        pokemon.Add(p);
      }

      _formen[schluessel] =
        new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = p.Guid, Form = form };
    }

    Anlegen("glumanda", 4, "Glumanda");
    Anlegen("nidoranw", 29, "Nidoran\u2640");
    Anlegen("nidoranm", 32, "Nidoran\u2642");
    Anlegen("icognitow", 201, "Icognito", "W");
    Anlegen("icognitom", 201, "Icognito", "M");
    Anlegen("quabbel", 592, "Quabbel");
    Anlegen("irrbism", 710, "Irrbis", "Gr\u00f6\u00dfe M");

    List<SchreibweisenEintrag> schreibweisen =
    [
      Merkmal("schillerndes", "Shiny"),
      Merkmal("schillernd", "Shiny"),
      Merkmal("weibliches", "Weiblich"),
      Merkmal("weibchen", "Weiblich"),
      Merkmal("\u2640", "Weiblich"),
      Merkmal("(w)", "Weiblich"),
      Merkmal("m\u00e4nnliches", "Maennlich"),
      Merkmal("[m]", "Maennlich"),
      new() { Bereich = "Pokemon", Schreibweise = "nidoran", Ziel = "29", Geschlecht = "Weiblich" },
      new() { Bereich = "Pokemon", Schreibweise = "nidoran", Ziel = "32", Geschlecht = "Maennlich" }
    ];

    _katalog = new Katalog(
      pokemon,
      _formen.Values,
      [new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 }],
      schreibweisen);
  }

  private static SchreibweisenEintrag Merkmal(string schreibweise, string ziel)
  {
    return new SchreibweisenEintrag
    {
      Bereich = "Merkmal", Schreibweise = schreibweise, Ziel = ziel
    };
  }

  private ImportErgebnis Einlesen(string zeile)
  {
    return TauschlistenImport.Einlesen(_katalog, "Kanto fehlt:\n" + zeile + "\n");
  }

  // geschlecht: "" = Unbestimmt, "w" = Weiblich, "m" = Maennlich
  [Theory]
  [InlineData("- #592 Weibliches Quabbel", "quabbel", "w", false)]
  [InlineData("- #592 Quabbel weiblich", "quabbel", "w", false)]
  [InlineData("- #592 Quabbel (w)", "quabbel", "w", false)]
  [InlineData("- #592 Quabbel(W)", "quabbel", "w", false)]
  [InlineData("- #592 Quabbel [m]", "quabbel", "m", false)]
  [InlineData("- #592 M\u00e4nnliches Quabbel", "quabbel", "m", false)]
  [InlineData("- #592 Maennliches Quabbel", "quabbel", "m", false)]
  [InlineData("- #592 Mannliches Quabbel", "quabbel", "m", false)]
  [InlineData("- #592 Quabbel \u2640\ufe0f", "quabbel", "w", false)]
  [InlineData("- #4 Schillerndes Glumanda", "glumanda", "", true)]
  [InlineData("- #4 Shiny Glumanda", "glumanda", "", true)]
  [InlineData("- #4 Glumanda - Schillernd", "glumanda", "", true)]
  [InlineData("- #4 Glumanda - Weibchen", "glumanda", "w", false)]
  [InlineData("- #4 Weibliches schillerndes Glumanda", "glumanda", "w", true)]
  [InlineData("- #29 Nidoran w", "nidoranw", "", false)]
  [InlineData("- #29 Nidoran (W)", "nidoranw", "", false)]
  [InlineData("- #29 Weibliches Nidoran", "nidoranw", "", false)]
  [InlineData("- #29 Nidoran \u2640", "nidoranw", "", false)]
  [InlineData("- #32 Nidoran m - Shiny", "nidoranm", "", true)]
  [InlineData("- #32 Nidoran m\u00e4nnliches", "nidoranm", "", false)]
  [InlineData("- #201 Icognito W", "icognitow", "", false)]
  [InlineData("- #201 Icognito M", "icognitom", "", false)]
  [InlineData("- #710 Irrbis Gr\u00f6\u00dfe M", "irrbism", "", false)]
  public void Merkmalswoerter_WerdenErkannt(
    string zeile,
    string form,
    string geschlecht,
    bool shiny)
  {
    var import = Einlesen(zeile);

    Assert.Empty(import.Fehler);
    Assert.Empty(import.Hinweise);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal(_formen[form].Guid, eintrag.FormGuid);
    var erwartet = geschlecht switch
    {
      "w" => Geschlecht.Weiblich,
      "m" => Geschlecht.Maennlich,
      _ => Geschlecht.Unbestimmt
    };
    Assert.Equal(erwartet, eintrag.Geschlecht);
    Assert.Equal(shiny, eintrag.Shiny);
  }

  [Fact]
  public void WiderspruechlichesGeschlecht_IstFehler()
  {
    var import = Einlesen("- #592 Weibliches Quabbel - M\u00e4nnlich");

    Assert.Empty(import.Eintraege);
    Assert.Contains("widerspr\u00fcchlich", Assert.Single(import.Fehler).Grund);
  }

  [Fact]
  public void GeschlechtGegenArt_IstFehler()
  {
    var import = Einlesen("- #29 Nidoran w - M\u00e4nnlich");

    Assert.Empty(import.Eintraege);
    Assert.Contains("passt nicht zu Nidoran\u2640", Assert.Single(import.Fehler).Grund);
  }

  [Fact]
  public void NidoranOhneGeschlecht_IstFehler()
  {
    var import = Einlesen("- #29 Nidoran - Shiny");

    Assert.Empty(import.Eintraege);
    Assert.Contains("Name passt nicht zu #29", Assert.Single(import.Fehler).Grund);
  }

  // Der Name hat Vorrang: "Nidoran w" ist #29, auch wenn #32 davorsteht
  [Fact]
  public void NidoranMitFalscherNummer_NameHatVorrang()
  {
    var import = Einlesen("- #32 Nidoran w");

    Assert.Empty(import.Fehler);
    Assert.Equal(_formen["nidoranw"].Guid, Assert.Single(import.Eintraege).FormGuid);
    Assert.Contains("verwendet: #29", Assert.Single(import.Hinweise).Text);
  }
}
