using PoGoExchange.Models;
using PoGoExchange.Services;

namespace PoGoExchange.Tests;

public class HabeBearbeitungTests
{
  private readonly Pokemon _glumanda = Pkmn(4, "Glumanda");
  private readonly Pokemon _vulpix = Pkmn(37, "Vulpix");

  private readonly PokemonForm _glumandaForm;
  private readonly PokemonForm _vulpixKanto;
  private readonly PokemonForm _vulpixAlola;
  private readonly PokemonForm _vulpixArchiviert;
  private readonly Katalog _katalog;

  public HabeBearbeitungTests()
  {
    _glumandaForm = Form(_glumanda);
    _vulpixKanto = Form(_vulpix);
    _vulpixAlola = Form(_vulpix, region: "Alola");
    _vulpixArchiviert = Form(_vulpix, form: "Alt");
    _vulpixArchiviert.ArchiviertAm = DateTime.UtcNow;

    _katalog = new Katalog(
      [_glumanda, _vulpix],
      [_glumandaForm, _vulpixKanto, _vulpixAlola, _vulpixArchiviert],
      []);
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

  private static HabeEintrag Zeile(PokemonForm form, int anzahl = 1, bool glueck = false)
  {
    return new HabeEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = form.PokemonGuid,
      FormGuid = form.Guid,
      Shiny = true,
      Glueck = glueck,
      Anzahl = anzahl
    };
  }

  private static FormZiel ZielFuer(PokemonForm form)
  {
    return new FormZiel(form.PokemonGuid, form.Guid, 0, "");
  }

  private static readonly HabeEintrag NurShiny = new() { Shiny = true };

  [Fact]
  public void Ziele_NurBestimmteFormen_OhneArchivierte()
  {
    var ziele = HabeBearbeitung.Ziele(_katalog, "vulpix");

    Assert.Equal(["#37 Vulpix", "#37 Vulpix - Alola"], ziele.Select(z => z.Anzeige));
  }

  [Fact]
  public void Anlegen_NeueZeile()
  {
    var habe = new List<HabeEintrag>();

    var ergebnis = HabeBearbeitung.Anlegen(habe, NurShiny, ZielFuer(_glumandaForm), 3);

    Assert.Null(ergebnis.Vorher);
    Assert.Equal(3, ergebnis.Nachher);
    var zeile = Assert.Single(habe);
    Assert.Same(zeile, ergebnis.Eintrag);
    Assert.True(zeile.Shiny);
    Assert.Equal(_glumandaForm.Guid, zeile.FormGuid);
  }

  [Fact]
  public void Anlegen_InVorhandeneZeile_ErhoehtAnzahl()
  {
    var habe = new List<HabeEintrag> { Zeile(_glumandaForm, anzahl: 2) };

    var ergebnis = HabeBearbeitung.Anlegen(habe, NurShiny, ZielFuer(_glumandaForm), 1);

    Assert.Equal(2, ergebnis.Vorher);
    Assert.Equal(3, ergebnis.Nachher);
    Assert.Equal(3, Assert.Single(habe).Anzahl);
  }

  [Fact]
  public void Konflikt_ErkenntGleicheZeile_UndUnveraenderteMerkmale()
  {
    var mitGlueck = Zeile(_glumandaForm, glueck: true);
    var ohneGlueck = Zeile(_glumandaForm);
    var habe = new List<HabeEintrag> { mitGlueck, ohneGlueck };

    Assert.Same(ohneGlueck, HabeBearbeitung.Konflikt(habe, mitGlueck, NurShiny));
    Assert.Null(HabeBearbeitung.Konflikt(
      habe, mitGlueck, new HabeEintrag { Shiny = true, Glueck = true }));
  }

  [Fact]
  public void MerkmaleAendern_GiltFuerGanzeZeile_PokemonUndFormBleiben()
  {
    var zeile = Zeile(_glumandaForm, anzahl: 3);
    var habe = new List<HabeEintrag> { zeile };
    var neu = new HabeEintrag
    {
      Shiny = true,
      Hundert = true,
      HintergrundAktiv = true,
      HintergrundText = "  Paris  ",
      PokemonGuid = Guid.NewGuid(),
      FormGuid = Guid.NewGuid()
    };

    var ergebnis = HabeBearbeitung.MerkmaleAendern(habe, zeile, neu);

    Assert.Same(zeile, ergebnis);
    Assert.True(zeile.Hundert);
    Assert.Equal("Paris", zeile.HintergrundText);
    Assert.Equal(3, zeile.Anzahl);
    Assert.Equal(_glumandaForm.Guid, zeile.FormGuid);
    Assert.Equal(_glumanda.Guid, zeile.PokemonGuid);
  }

  [Fact]
  public void MerkmaleAendern_MitKonflikt_FuehrtZusammen()
  {
    var mitGlueck = Zeile(_glumandaForm, anzahl: 2, glueck: true);
    var ohneGlueck = Zeile(_glumandaForm, anzahl: 3);
    var habe = new List<HabeEintrag> { mitGlueck, ohneGlueck };

    var ergebnis = HabeBearbeitung.MerkmaleAendern(habe, mitGlueck, NurShiny);

    Assert.Same(mitGlueck, ergebnis);
    Assert.Equal(5, ergebnis.Anzahl);
    Assert.False(ergebnis.Glueck);
    Assert.Single(habe);
  }

  [Fact]
  public void AnzahlSetzen_UeberschreibtAnzahl()
  {
    var zeile = Zeile(_glumandaForm, anzahl: 2);
    var habe = new List<HabeEintrag> { zeile };

    HabeBearbeitung.AnzahlSetzen(habe, zeile, 5);

    Assert.Equal(5, zeile.Anzahl);
  }

  [Fact]
  public void AnzahlSetzen_Null_EntferntZeile()
  {
    var zeile = Zeile(_glumandaForm, anzahl: 2);
    var habe = new List<HabeEintrag> { zeile };

    HabeBearbeitung.AnzahlSetzen(habe, zeile, 0);

    Assert.Empty(habe);
  }

  [Fact]
  public void Ziele_NurPokemon_LiefertNurDessenFormen()
  {
    var ziele = HabeBearbeitung.Ziele(_katalog, "", nurPokemon: _vulpix.Guid);

    Assert.Equal(2, ziele.Count);
    Assert.All(ziele, z => Assert.Equal(_vulpix.Guid, z.PokemonGuid));
  }

  [Fact]
  public void VorlageAusSuche_UebernimmtAnforderungen()
  {
    var suche = new SucheEintrag
    {
      Geschlecht = Geschlecht.Weiblich,
      Shiny = true,
      Dynamax = DynamaxStufe.Dynamax,
      KostuemAktiv = true,
      KostuemText = "Partyhut",
      Glueck = true,
      Hundert = true,
      EinsZuEins = true
    };

    var vorlage = HabeBearbeitung.VorlageAusSuche(suche);

    Assert.Equal(Geschlecht.Weiblich, vorlage.Geschlecht);
    Assert.True(vorlage.Shiny);
    Assert.Equal(DynamaxStufe.Dynamax, vorlage.Dynamax);
    Assert.Equal("Partyhut", vorlage.KostuemText);
    Assert.True(vorlage.Glueck);
    Assert.True(vorlage.Hundert);
  }

  // Gerits Beispiel: Suche "Shiny, Glueck, Maennlich" + Angebot "Shiny,
  // Kostuem" ergibt "Shiny, Glueck, Maennlich, Kostuem"
  [Fact]
  public void VorlageAusSucheUndAngebot_ErgaenztOffenes()
  {
    var suche = new SucheEintrag { Shiny = true, Glueck = true, Geschlecht = Geschlecht.Maennlich };
    var angebot = new ImportEintrag { Shiny = true, KostuemAktiv = true, KostuemText = "Partyhut" };

    var vorlage = HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);

    Assert.True(vorlage.Shiny);
    Assert.True(vorlage.Glueck);
    Assert.Equal(Geschlecht.Maennlich, vorlage.Geschlecht);
    Assert.True(vorlage.KostuemAktiv);
    Assert.Equal("Partyhut", vorlage.KostuemText);
  }

  [Fact]
  public void VorlageAusSucheUndAngebot_MeineAngabenHabenVorrang()
  {
    var suche = new SucheEintrag
    {
      Geschlecht = Geschlecht.Maennlich,
      Dynamax = DynamaxStufe.Gigadynamax,
      KostuemAktiv = true,
      KostuemText = "Hut"
    };
    var angebot = new ImportEintrag
    {
      Geschlecht = Geschlecht.Weiblich,
      Dynamax = DynamaxStufe.Dynamax,
      KostuemAktiv = true,
      KostuemText = "Brille"
    };

    var vorlage = HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);

    Assert.Equal(Geschlecht.Maennlich, vorlage.Geschlecht);
    Assert.Equal(DynamaxStufe.Gigadynamax, vorlage.Dynamax);
    Assert.Equal("Hut", vorlage.KostuemText);
  }

  [Fact]
  public void VorlageAusSucheUndAngebot_GeschlechtDynamaxHintergrundAusAngebot()
  {
    var suche = new SucheEintrag();
    var angebot = new ImportEintrag
    {
      Geschlecht = Geschlecht.Weiblich,
      Dynamax = DynamaxStufe.Dynamax,
      HintergrundAktiv = true,
      HintergrundText = "GO Fest"
    };

    var vorlage = HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);

    Assert.Equal(Geschlecht.Weiblich, vorlage.Geschlecht);
    Assert.Equal(DynamaxStufe.Dynamax, vorlage.Dynamax);
    Assert.True(vorlage.HintergrundAktiv);
    Assert.Equal("GO Fest", vorlage.HintergrundText);
    Assert.False(vorlage.Shiny);
  }

  // Kostuem bzw. Hintergrund ohne Text heisst in der Suche "beliebig": der
  // Text des Angebots wird uebernommen
  [Fact]
  public void VorlageAusSucheUndAngebot_LeererTextBeiGesetztemHaken_AusAngebot()
  {
    var suche = new SucheEintrag { KostuemAktiv = true, HintergrundAktiv = true };
    var angebot = new ImportEintrag
    {
      KostuemAktiv = true,
      KostuemText = "Partyhut",
      HintergrundAktiv = true,
      HintergrundText = "GO Fest"
    };

    var vorlage = HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);

    Assert.True(vorlage.KostuemAktiv);
    Assert.Equal("Partyhut", vorlage.KostuemText);
    Assert.True(vorlage.HintergrundAktiv);
    Assert.Equal("GO Fest", vorlage.HintergrundText);
  }

  // Ohne Kostuem im Angebot bleibt "Kostuem beliebig" ohne Text; ein alter
  // Text ohne gesetzten Haken zaehlt nicht und wird ersetzt
  [Fact]
  public void VorlageAusSucheUndAngebot_OhneAngebotsText_UndTextOhneHaken()
  {
    var suche = new SucheEintrag
    {
      KostuemAktiv = true,
      HintergrundAktiv = false,
      HintergrundText = "alt"
    };
    var angebot = new ImportEintrag { HintergrundAktiv = true, HintergrundText = "GO Fest" };

    var vorlage = HabeBearbeitung.VorlageAusSucheUndAngebot(suche, angebot);

    Assert.True(vorlage.KostuemAktiv);
    Assert.Equal("", vorlage.KostuemText);
    Assert.True(vorlage.HintergrundAktiv);
    Assert.Equal("GO Fest", vorlage.HintergrundText);
  }
}
