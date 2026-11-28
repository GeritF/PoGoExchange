using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

// Abweichende Schreibweisen in fremden Listen (siehe VergleichsSchluessel)
// und Vorrang des Namens vor der Dex-Nummer
public class TauschlistenImportSchreibweisenTests
{
  private readonly Dictionary<string, PokemonForm> _formen = new();
  private readonly Katalog _katalog;

  public TauschlistenImportSchreibweisenTests()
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
    Anlegen("glurak", 6, "Glurak");
    Anlegen("nidoranw", 29, "Nidoran\u2640");
    Anlegen("porygon", 137, "Porygon");
    Anlegen("icognitow", 201, "Icognito", "W");
    Anlegen("icognitofrage", 201, "Icognito", "?");
    Anlegen("porygon2", 233, "Porygon2");
    Anlegen("hooh", 250, "Ho-Oh");
    Anlegen("unratuetox", 568, "Unrat\u00fctox");
    Anlegen("furnifrass", 631, "Furnifra\u00df");
    Anlegen("flabeberot", 669, "Flab\u00e9b\u00e9", "Rot");
    Anlegen("irrbism", 710, "Irrbis", "Gr\u00f6\u00dfe M");
    Anlegen("typnull", 772, "Typ:Null");

    _katalog = new Katalog(
      pokemon,
      _formen.Values,
      [new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 }]);
  }

  private ImportErgebnis Einlesen(string zeile)
  {
    return TauschlistenImport.Einlesen(_katalog, "Kanto fehlt:\n" + zeile + "\n");
  }

  [Theory]
  [InlineData("- #4 GLUMANDA", "glumanda")]
  [InlineData("- #669 Flabebe Rot", "flabeberot")]
  [InlineData("- #669 Flab\u00e8b\u00e8 rot", "flabeberot")]
  [InlineData("- #568 Unratuetox", "unratuetox")]
  [InlineData("- #568 Unratutox", "unratuetox")]
  [InlineData("- #631 Furnifrass", "furnifrass")]
  [InlineData("- #250 Ho Oh", "hooh")]
  [InlineData("- #250 HoOh", "hooh")]
  [InlineData("- #772 Typ: Null", "typnull")]
  [InlineData("- #772 Typ Null", "typnull")]
  [InlineData("- #233 Porygon 2", "porygon2")]
  [InlineData("- #137 Porygon", "porygon")]
  [InlineData("- #29 Nidoran\u2640\ufe0f", "nidoranw")]
  [InlineData("- #29 Nidoran \u2640", "nidoranw")]
  [InlineData("- #710 Irrbis Groesse M", "irrbism")]
  [InlineData("- #201 Icognito W", "icognitow")]
  [InlineData("- #201 Icognito ?", "icognitofrage")]
  public void AbweichendeSchreibweise_WirdErkannt(string zeile, string erwartet)
  {
    var import = Einlesen(zeile);

    Assert.Empty(import.Fehler);
    Assert.Empty(import.Hinweise);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal(_formen[erwartet].Guid, eintrag.FormGuid);
  }

  [Fact]
  public void FalscheNummer_NameHatVorrang_MitHinweis()
  {
    // #4 gibt es im Katalog (Glumanda), passt aber nicht zum Namen
    var import = Einlesen("- #4 Glurak - Shiny");

    Assert.Empty(import.Fehler);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal(_formen["glurak"].Guid, eintrag.FormGuid);
    Assert.Equal(6, eintrag.DexNr);
    Assert.True(eintrag.Shiny);
    var hinweis = Assert.Single(import.Hinweise);
    Assert.Equal(2, hinweis.ZeilenNummer);
    Assert.Contains("Nummer #4 passt nicht zum Namen", hinweis.Text);
    Assert.Contains("verwendet: #6 Glurak", hinweis.Text);
  }

  [Fact]
  public void UnbekannteNummer_NameHatVorrang_MitHinweis()
  {
    var import = Einlesen("- #9999 Glumanda");

    Assert.Empty(import.Fehler);
    Assert.Equal(_formen["glumanda"].Guid, Assert.Single(import.Eintraege).FormGuid);
    Assert.Contains("Dex-Nummer 9999 unbekannt", Assert.Single(import.Hinweise).Text);
  }

  [Fact]
  public void UnbekannterName_BleibtFehler()
  {
    var import = Einlesen("- #4 Xyz");

    Assert.Empty(import.Eintraege);
    Assert.Empty(import.Hinweise);
    Assert.Contains("Name passt nicht zu #4 (Glumanda)", Assert.Single(import.Fehler).Grund);
  }

  // Scheitert die Zeile spaeter, gibt es nur den Fehler, keinen Hinweis
  [Fact]
  public void FalscheNummer_UndFehler_NurFehler()
  {
    var import = Einlesen("- #4 Glurak - Glitzer");

    Assert.Empty(import.Eintraege);
    Assert.Empty(import.Hinweise);
    Assert.Contains("Glitzer", Assert.Single(import.Fehler).Grund);
  }
}
