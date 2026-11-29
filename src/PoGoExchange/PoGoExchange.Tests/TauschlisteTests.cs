using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class TauschlisteTests
{
  private readonly Pokemon _glumanda = Pkmn(4, "Glumanda");
  private readonly Pokemon _glurak = Pkmn(6, "Glurak");
  private readonly Pokemon _vulpix = Pkmn(37, "Vulpix");
  private readonly Pokemon _flabebe = Pkmn(669, "Flab\u00e9b\u00e9");
  private readonly Pokemon _meltan = Pkmn(808, "Meltan");

  private readonly PokemonForm _glumandaForm;
  private readonly PokemonForm _glurakForm;
  private readonly PokemonForm _vulpixForm;
  private readonly PokemonForm _vulpixAlola;
  private readonly PokemonForm _flabebeRot;
  private readonly PokemonForm _meltanForm;
  private readonly Katalog _katalog;

  public TauschlisteTests()
  {
    _glumandaForm = Form(_glumanda);
    _glurakForm = Form(_glurak);
    _vulpixForm = Form(_vulpix);
    _vulpixAlola = Form(_vulpix, region: "Alola");
    _flabebeRot = Form(_flabebe, form: "Rot");
    _meltanForm = Form(_meltan);

    _katalog = new Katalog(
      [_glumanda, _glurak, _vulpix, _flabebe, _meltan],
      [_glumandaForm, _glurakForm, _vulpixForm, _vulpixAlola, _flabebeRot, _meltanForm],
      [
        new RegionBereich { Region = "Unbekannt" },
        new RegionBereich { Region = "Kalos", DexVon = 650, DexBis = 721 },
        new RegionBereich { Region = "Kanto", DexVon = 1, DexBis = 151 },
        new RegionBereich { Region = "Alola", DexVon = 722, DexBis = 807 }
      ]);
  }

  private static Pokemon Pkmn(int dex, string name)
  {
    return new Pokemon { Guid = Guid.NewGuid(), DexNr = dex, Name = name };
  }

  private static PokemonForm Form(Pokemon p, string form = "", string region = "")
  {
    return new PokemonForm
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = p.Guid,
      Form = form,
      Region = region
    };
  }

  private static SucheEintrag Suche(
    PokemonForm form,
    bool shiny = true,
    int anzahl = 1,
    bool einsZuEins = false,
    bool glueck = false,
    bool hundert = false)
  {
    return new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = form.PokemonGuid,
      FormGuid = form.Guid,
      Shiny = shiny,
      Anzahl = anzahl,
      EinsZuEins = einsZuEins,
      Glueck = glueck,
      Hundert = hundert
    };
  }

  private static HabeEintrag Habe(PokemonForm form, bool shiny = true)
  {
    return new HabeEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = form.PokemonGuid,
      FormGuid = form.Guid,
      Shiny = shiny
    };
  }

  private static readonly HabeEintrag[] KeinHabe = [];

  private static UeberEintrag Ueber(PokemonForm form, bool shiny = true)
  {
    return new UeberEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = form.PokemonGuid,
      FormGuid = form.Guid,
      Shiny = shiny
    };
  }

  [Fact]
  public void Beispiel_WirdNachRegionUndAbschnittGegliedert()
  {
    var suche = new List<SucheEintrag>
    {
      Suche(_glumandaForm, einsZuEins: true, anzahl: 3),
      Suche(_glurakForm, einsZuEins: true),
      Suche(_glumandaForm, hundert: true),
      Suche(_vulpixAlola),
      Suche(_flabebeRot, shiny: false, anzahl: 2)
    };
    var habe = new[] { Habe(_glumandaForm) };
    var ueber = new List<UeberEintrag>
    {
      Ueber(_glumandaForm),
      Ueber(_glumandaForm),
      Ueber(_vulpixForm, shiny: false)
    };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, habe, ueber);

    var erwartet =
      "Kanto 1:1:\n" +
      "- #4 Glumanda - Shiny (1/3)\n" +
      "- #6 Glurak - Shiny\n" +
      "\n" +
      "Kanto fehlt:\n" +
      "- #37 Vulpix - Shiny - Alola\n" +
      "\n" +
      "Kalos fehlt:\n" +
      "- #669 Flab\u00e9b\u00e9 Rot (0/2)\n" +
      "\n" +
      "--------------------\n" +
      "\n" +
      "Abzugeben:\n" +
      "- #4 Glumanda - Shiny\n" +
      "- #37 Vulpix\n";
    Assert.Equal(erwartet, ergebnis.Text);
    Assert.Empty(ergebnis.Fehler);
  }

  [Fact]
  public void VollstaendigErledigteZeilen_FehlenImExport()
  {
    var suche = new[] { Suche(_glumandaForm, anzahl: 2) };
    var habe = new[] { Habe(_glumandaForm), Habe(_glumandaForm) };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, habe, []);

    Assert.Equal("", ergebnis.Text);
  }

  [Fact]
  public void GlueckUnd100er_StehenNichtImTauschtext()
  {
    var suche = new[] { Suche(_glumandaForm, glueck: true, hundert: true) };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, []);

    Assert.Equal("Kanto fehlt:\n- #4 Glumanda - Shiny\n", ergebnis.Text);
  }

  // "5x Shiny" und "1x Shiny [100er]" ueberlappen sich; ein Shiny ohne 100er
  // zaehlt nur fuer die erste. Eine Zeile mit dem Zaehler der groessten Anzahl.
  [Fact]
  public void NurGlueck100erVerschieden_EineZeile_GroessteAnzahlGewinnt()
  {
    var suche = new[]
    {
      Suche(_glumandaForm, anzahl: 5),
      Suche(_glumandaForm, hundert: true),
      Suche(_glumandaForm, glueck: true, anzahl: 2)
    };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, [Habe(_glumandaForm)], []);

    Assert.Equal("Kanto fehlt:\n- #4 Glumanda - Shiny (1/5)\n", ergebnis.Text);
  }

  // Ist die groessere Zeile erledigt, zaehlt die noch offene
  [Fact]
  public void GroessereZeileErledigt_OffeneZeileBestimmtZaehler()
  {
    var suche = new[] { Suche(_glumandaForm, anzahl: 2), Suche(_glumandaForm, hundert: true) };
    var habe = new[] { Habe(_glumandaForm), Habe(_glumandaForm) };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, habe, []);

    Assert.Equal("Kanto fehlt:\n- #4 Glumanda - Shiny\n", ergebnis.Text);
  }

  // "3x" und "1x 1:1": eine Zeile im Abschnitt 1:1
  [Fact]
  public void EinsZuEinsUndNormal_EineZeileUnter1zu1()
  {
    var suche = new[]
    {
      Suche(_glumandaForm, anzahl: 3),
      Suche(_glumandaForm, einsZuEins: true)
    };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, [Habe(_glumandaForm)], []);

    Assert.Equal("Kanto 1:1:\n- #4 Glumanda - Shiny (1/3)\n", ergebnis.Text);
  }

  [Fact]
  public void DexInLuecke_StehtUnterAuffangRegionAmEnde()
  {
    var suche = new[] { Suche(_meltanForm), Suche(_glumandaForm) };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, []);

    var erwartet =
      "Kanto fehlt:\n" +
      "- #4 Glumanda - Shiny\n" +
      "\n" +
      "Unbekannt fehlt:\n" +
      "- #808 Meltan - Shiny\n";
    Assert.Equal(erwartet, ergebnis.Text);
  }

  [Fact]
  public void UnbekannteFormen_LandenInFehlerliste()
  {
    var defekteSuche = new SucheEintrag { Guid = Guid.NewGuid(), FormGuid = Guid.NewGuid() };
    var defektesUeber = new UeberEintrag { Guid = Guid.NewGuid(), FormGuid = Guid.NewGuid() };
    var suche = new[] { defekteSuche, Suche(_glumandaForm) };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, [defektesUeber]);

    Assert.Equal("Kanto fehlt:\n- #4 Glumanda - Shiny\n", ergebnis.Text);
    Assert.Equal(2, ergebnis.Fehler.Count);

    var fehlerSuche = ergebnis.Fehler.Single(f => f.Liste == "Suche ich");
    Assert.Equal(defekteSuche.Guid, fehlerSuche.EintragGuid);
    Assert.Equal(defekteSuche.FormGuid, fehlerSuche.FormGuid);

    var fehlerUeber = ergebnis.Fehler.Single(f => f.Liste == "Habe ich \u00fcber");
    Assert.Equal(defektesUeber.Guid, fehlerUeber.EintragGuid);
  }

  [Fact]
  public void FormBeliebig_WirdGekennzeichnetExportiert()
  {
    var suche = new[]
    {
      new SucheEintrag { Guid = Guid.NewGuid(), PokemonGuid = _vulpix.Guid, Shiny = true }
    };

    var ergebnis = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, []);

    Assert.Equal("Kanto fehlt:\n- #37 Vulpix - Form (beliebig) - Shiny\n", ergebnis.Text);
    Assert.Empty(ergebnis.Fehler);
  }

  [Fact]
  public void UeberEintragOhneForm_LandetInFehlerliste()
  {
    var ohneForm = new UeberEintrag { Guid = Guid.NewGuid(), PokemonGuid = _glumanda.Guid };

    var ergebnis = Tauschliste.Erzeugen(_katalog, [], KeinHabe, [ohneForm]);

    Assert.Equal("", ergebnis.Text);
    var fehler = Assert.Single(ergebnis.Fehler);
    Assert.Equal("Habe ich \u00fcber", fehler.Liste);
    Assert.Contains("Form fehlt", fehler.Meldung);
  }

  [Fact]
  public void KopfUndFuss_UmrahmenListe_JeweilsMitLeerzeile()
  {
    var suche = new[] { Suche(_glumandaForm) };
    var ohne = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, []).Text;

    var mit = Tauschliste.Erzeugen(
      _katalog, suche, KeinHabe, [], "Trainer: Gerit\nCode: 1234", "Danke!").Text;

    Assert.NotEqual("", ohne);
    Assert.Equal("Trainer: Gerit\nCode: 1234\n\n" + ohne + "\nDanke!\n", mit);
  }

  [Fact]
  public void LeereTexte_AendernNichts_LeereListe_BleibtLeer()
  {
    var suche = new[] { Suche(_glumandaForm) };
    var ohne = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, []).Text;

    var leereTexte = Tauschliste.Erzeugen(_katalog, suche, KeinHabe, [], "  ", "").Text;
    var leereListe = Tauschliste.Erzeugen(_katalog, [], KeinHabe, [], "Kopf", "Fuss").Text;

    Assert.Equal(ohne, leereTexte);
    Assert.Equal("", leereListe);
  }
}
