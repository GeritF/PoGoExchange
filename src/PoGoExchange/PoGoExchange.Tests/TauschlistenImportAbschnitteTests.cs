using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

// Ueberschriften fremder Listen ("Biete:", "Tausche 1:1") und Zeilen ohne
// Dex-Nummer. Die Schreibweisen stehen hier im Code, damit der Test nicht
// vom Inhalt von schreibweisen.csv abhaengt.
public class TauschlistenImportAbschnitteTests
{
  private readonly Pokemon _glumanda = Pkmn(4, "Glumanda");
  private readonly Pokemon _glurak = Pkmn(6, "Glurak");
  private readonly Pokemon _mew = Pkmn(151, "Mew");
  private readonly Pokemon _icognito = Pkmn(201, "Icognito");
  private readonly Pokemon _quabbel = Pkmn(592, "Quabbel");
  private readonly PokemonForm _icognitoT;
  private readonly Katalog _katalog;

  public TauschlistenImportAbschnitteTests()
  {
    List<SchreibweisenEintrag> schreibweisen =
    [
      Zeile("Merkmal", "weibliches", "Weiblich"),
      Zeile("Abschnitt", "biete", "abzugeben"),
      Zeile("Abschnitt", "tausche", "abzugeben"),
      Zeile("Abschnitt", "\u00fcber", "abzugeben"),
      Zeile("Abschnitt", "doppelte", "abzugeben"),
      Zeile("Abschnitt", "suche", "fehlt"),
      Zeile("Abschnitt", "wunschliste", "fehlt")
    ];

    _icognitoT = new PokemonForm
    {
      Guid = Guid.NewGuid(), PokemonGuid = _icognito.Guid, Form = "T"
    };

    _katalog = new Katalog(
      [_glumanda, _glurak, _mew, _icognito, _quabbel],
      [Form(_glumanda), Form(_glurak), Form(_mew), _icognitoT, Form(_quabbel)],
      [new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 }],
      schreibweisen);
  }

  private static Pokemon Pkmn(int dex, string name)
  {
    return new Pokemon { Guid = Guid.NewGuid(), DexNr = dex, Name = name };
  }

  private static PokemonForm Form(Pokemon p)
  {
    return new PokemonForm { Guid = Guid.NewGuid(), PokemonGuid = p.Guid };
  }

  private static SchreibweisenEintrag Zeile(string bereich, string schreibweise, string ziel)
  {
    return new SchreibweisenEintrag { Bereich = bereich, Schreibweise = schreibweise, Ziel = ziel };
  }

  private ImportErgebnis Einlesen(string text)
  {
    return TauschlistenImport.Einlesen(_katalog, text);
  }

  [Theory]
  [InlineData("Kanto 1:1:", "1:1")]
  [InlineData("Tausche 1:1", "1:1")]
  [InlineData("*Tausche 1 zu 1*", "1:1")]
  [InlineData("Biete:", "abzugeben")]
  [InlineData("Biete Shinys", "abzugeben")]
  [InlineData("- Biete:", "abzugeben")]
  [InlineData("Habe ich \u00fcber:", "abzugeben")]
  [InlineData("Tausche", "abzugeben")]
  [InlineData("Doppelte:", "abzugeben")]
  [InlineData("Kanto abzugeben:", "abzugeben")]
  [InlineData("Suche:", "fehlt")]
  [InlineData("Wunschliste", "fehlt")]
  [InlineData("Irgendwas:", "fehlt")]
  [InlineData("Suche und biete:", "fehlt")]
  public void Ueberschrift_BestimmtAbschnitt(string ueberschrift, string abschnitt)
  {
    var import = Einlesen(ueberschrift + "\n- Glumanda\n");

    Assert.Empty(import.Fehler);
    Assert.Equal(abschnitt, Assert.Single(import.Eintraege).Abschnitt);
  }

  [Theory]
  [InlineData("- Glumanda")]
  [InlineData("* Glumanda")]
  [InlineData("\u2022 Glumanda")]
  [InlineData("\u2013 Glumanda")]
  [InlineData("\u00b7 Glumanda")]
  [InlineData("-Glumanda")]
  public void Aufzaehlungszeichen_OhneNummer_IstEintrag(string zeile)
  {
    var import = Einlesen("Suche:\n" + zeile + "\n");

    Assert.Empty(import.Fehler);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal(_glumanda.Guid, eintrag.PokemonGuid);
    Assert.Equal(4, eintrag.DexNr);
  }

  [Fact]
  public void OhneUeberschrift_GiltFehlt()
  {
    var import = Einlesen("- Glumanda\n#6 Glurak\n");

    Assert.Empty(import.Fehler);
    Assert.Equal(2, import.Eintraege.Count);
    Assert.All(import.Eintraege, e => Assert.Equal("fehlt", e.Abschnitt));
  }

  [Fact]
  public void NaechsteUeberschrift_WechseltAbschnitt()
  {
    var import = Einlesen("Suche:\n- Glumanda\nBiete:\n- Glurak\n");

    Assert.Empty(import.Fehler);
    Assert.Equal(2, import.Eintraege.Count);
    Assert.Equal("fehlt", import.Eintraege[0].Abschnitt);
    Assert.Equal("abzugeben", import.Eintraege[1].Abschnitt);
  }

  // Ein Satz mit mehr als drei Woertern ist keine Ueberschrift
  [Fact]
  public void LangerSatz_IstKeineUeberschrift()
  {
    var import = Einlesen("Biete:\n- Glumanda\nIch suche vor allem Shinys\n- Glurak\n");

    Assert.Empty(import.Fehler);
    Assert.Equal(2, import.Eintraege.Count);
    Assert.All(import.Eintraege, e => Assert.Equal("abzugeben", e.Abschnitt));
  }

  // Eine kurze Zeile mit Pokemon-Namen ist keine Ueberschrift
  [Fact]
  public void ZeileMitName_IstKeineUeberschrift()
  {
    var import = Einlesen("Biete:\nSuche Mew\n- Glurak\n");

    Assert.Empty(import.Fehler);
    Assert.Equal("abzugeben", Assert.Single(import.Eintraege).Abschnitt);
  }

  [Fact]
  public void Trennlinie_IstKeinEintrag()
  {
    var import = Einlesen("Suche:\n- Glumanda\n--------------------\n- Glurak\n");

    Assert.Empty(import.Fehler);
    Assert.Equal(2, import.Eintraege.Count);
  }

  [Fact]
  public void OhneNummer_NichtErkannt_LandetInFehlerliste()
  {
    var import = Einlesen("Suche:\n- Tausche nur gegen Gl\u00fcck\n");

    Assert.Empty(import.Eintraege);
    var fehler = Assert.Single(import.Fehler);
    Assert.Equal(2, fehler.ZeilenNummer);
    Assert.Contains("Name nicht erkannt", fehler.Grund);
  }

  [Fact]
  public void OhneNummer_MitMerkmalen_OhneHinweis()
  {
    var import = Einlesen("Suche:\n- Weibliches Quabbel - Shiny\n");

    Assert.Empty(import.Fehler);
    Assert.Empty(import.Hinweise);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal(_quabbel.Guid, eintrag.PokemonGuid);
    Assert.Equal(592, eintrag.DexNr);
    Assert.Equal(Geschlecht.Weiblich, eintrag.Geschlecht);
    Assert.True(eintrag.Shiny);
  }

  // "1:1" an der Zeile selbst macht den Eintrag zu 1:1, auch unter "Biete:"
  [Theory]
  [InlineData("- Icognito T Shiny (1:1)", "icognitoT", true)]
  [InlineData("- Glumanda - Shiny - 1:1", "glumanda", true)]
  [InlineData("- Glumanda [1:1]", "glumanda", false)]
  [InlineData("- Glumanda 1 zu 1", "glumanda", false)]
  [InlineData("- #4 Glumanda (1:1) - Shiny", "glumanda", true)]
  public void EinsZuEinsAnDerZeile_MachtEintragZu1zu1(string zeile, string pokemon, bool shiny)
  {
    var import = Einlesen("Biete:\n" + zeile + "\n");

    Assert.Empty(import.Fehler);
    var eintrag = Assert.Single(import.Eintraege);
    Assert.Equal("1:1", eintrag.Abschnitt);
    Assert.Equal(shiny, eintrag.Shiny);
    if (pokemon == "icognitoT")
    {
      Assert.Equal(_icognitoT.Guid, eintrag.FormGuid);
    }
    else
    {
      Assert.Equal(_glumanda.Guid, eintrag.PokemonGuid);
    }
  }
}
