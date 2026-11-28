using PoGoExchange.Models;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

public class AbgleichErgebnisViewModelTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_abgleich_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  // Bestand mit einer Suche nach Glumanda Shiny (optional mit Geschlecht)
  private Datenbestand MitGlumandaSuche(Geschlecht geschlecht = Geschlecht.Unbestimmt)
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var glumanda = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 4);
    var form = bestand.Katalog.FormenZuPokemon(glumanda.Guid).First();
    bestand.Suche.Add(new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = glumanda.Guid,
      FormGuid = form.Guid,
      Shiny = true,
      Geschlecht = geschlecht,
      Anzahl = 2
    });
    return bestand;
  }

  private static AbgleichErgebnisViewModel Abgleichen(Datenbestand bestand, string text)
  {
    var fremd = TauschlistenImport.Einlesen(bestand.Katalog, text);
    var ergebnis = Abgleich.Durchfuehren(fremd, bestand.Suche, bestand.Habe, bestand.Ueber);
    return new AbgleichErgebnisViewModel(bestand, ergebnis);
  }

  [Fact]
  public void Treffer_ZeigtSeineOriginalzeile_UndMeinenEintragMitZaehler()
  {
    var vm = Abgleichen(MitGlumandaSuche(), "Kanto abzugeben:\n- #4 Glumanda - Shiny\n");

    var abschnitt = Assert.Single(vm.Abschnitte);
    Assert.Equal("Er hat, was ich suche (1)", abschnitt.Titel);
    var treffer = Assert.Single(abschnitt.Treffer);
    Assert.Equal("- #4 Glumanda - Shiny", treffer.Er);
    Assert.Equal("#4 Glumanda - Shiny (0/2)", treffer.Ich);
    Assert.False(treffer.IstPruefen);
    Assert.False(treffer.HatZusatz);
  }

  [Fact]
  public void Pruefen_ZeigtHinweise()
  {
    var vm = Abgleichen(
      MitGlumandaSuche(Geschlecht.Weiblich), "Kanto abzugeben:\n- #4 Glumanda - Shiny\n");

    var treffer = vm.Abschnitte.Single().Treffer.Single();
    Assert.True(treffer.IstPruefen);
    Assert.StartsWith("pr\u00fcfen: ", treffer.Zusatz);
    Assert.Contains("Geschlecht", treffer.Zusatz);
  }

  [Fact]
  public void NichtErkannteZeilen_WerdenMitNummerAufgefuehrt()
  {
    var vm = Abgleichen(MitGlumandaSuche(), "Kanto abzugeben:\n- #9999 Unbekannt\n");

    Assert.True(vm.HatFehler);
    Assert.Equal("Nicht erkannte Zeilen (1)", vm.FehlerTitel);
    Assert.StartsWith("Zeile 2: - #9999 Unbekannt", vm.Fehler.Single());
  }

  [Fact]
  public void OhneTreffer_KeineAbschnitte()
  {
    var vm = Abgleichen(MitGlumandaSuche(), "Kanto abzugeben:\n- #25 Pikachu\n");

    Assert.True(vm.KeineTreffer);
    Assert.Empty(vm.Abschnitte);
    Assert.False(vm.HatFehler);
  }

  [Fact]
  public void FalscheDexNummer_WirdUebernommen_UndAlsHinweisGezeigt()
  {
    var vm = Abgleichen(MitGlumandaSuche(), "Kanto abzugeben:\n- #1 Glumanda - Shiny\n");

    Assert.False(vm.HatFehler);
    var treffer = Assert.Single(Assert.Single(vm.Abschnitte).Treffer);
    Assert.Equal("#4 Glumanda - Shiny (0/2)", treffer.Ich);
    Assert.True(vm.HatHinweise);
    var hinweis = Assert.Single(vm.Hinweise);
    Assert.StartsWith("Zeile 2:", hinweis);
    Assert.Contains("verwendet: #4 Glumanda", hinweis);
  }

  private static (AbgleichErgebnisViewModel Vm, Navigation Navigation) MitNavigation(
    Datenbestand bestand,
    string text)
  {
    var fremd = TauschlistenImport.Einlesen(bestand.Katalog, text);
    var ergebnis = Abgleich.Durchfuehren(fremd, bestand.Suche, bestand.Habe, bestand.Ueber);
    var navigation = new Navigation();
    var vm = new AbgleichErgebnisViewModel(bestand, ergebnis, navigation);
    navigation.Oeffnen(vm);
    return (vm, navigation);
  }

  [Fact]
  public void OhneNavigation_KeinButtonErhalten()
  {
    var vm = Abgleichen(MitGlumandaSuche(), "Kanto abzugeben:\n- #4 Glumanda - Shiny\n");

    Assert.False(Assert.Single(Assert.Single(vm.Abschnitte).Treffer).KannErhalten);
  }

  [Fact]
  public void ButtonErhalten_NurWennIchEtwasBekomme()
  {
    var bestand = MitGlumandaSuche();
    var bisasam = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 1);
    bestand.Ueber.Add(new UeberEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = bisasam.Guid,
      FormGuid = bestand.Katalog.FormenZuPokemon(bisasam.Guid).First().Guid
    });

    var (vm, _) = MitNavigation(
      bestand, "Kanto fehlt:\n- #1 Bisasam\nKanto abzugeben:\n- #4 Glumanda - Shiny\n");

    Assert.Equal(2, vm.Abschnitte.Count);
    var erHat = vm.Abschnitte.Single(a => a.Titel.StartsWith("Er hat"));
    var erSucht = vm.Abschnitte.Single(a => a.Titel.StartsWith("Er sucht"));
    Assert.True(Assert.Single(erHat.Treffer).KannErhalten);
    Assert.False(Assert.Single(erSucht.Treffer).KannErhalten);
  }

  // Meine Suche laesst das Geschlecht offen, sein Angebot nennt "Weiblich"
  [Fact]
  public void Erhalten_VorbelegtAusAngebot_DanachNeuerZaehler()
  {
    var (vm, navigation) = MitNavigation(
      MitGlumandaSuche(), "Kanto abzugeben:\n- #4 Glumanda - Shiny - Weiblich\n");
    var treffer = Assert.Single(Assert.Single(vm.Abschnitte).Treffer);

    treffer.ErhaltenCommand.Execute(null);

    var seite = Assert.IsType<HabeNeuViewModel>(navigation.AktuelleSeite);
    Assert.Equal(Geschlecht.Weiblich, seite.Merkmale.Vorlage().Geschlecht);
    Assert.True(seite.Merkmale.Shiny);

    seite.SpeichernCommand.Execute(null);

    Assert.Same(vm, navigation.AktuelleSeite);
    Assert.Equal("#4 Glumanda - Shiny (1/2)", treffer.Ich);
    Assert.Contains("Fortschritt: 1/2", vm.Rueckmeldung);
    Assert.True(vm.HatRueckmeldung);
  }

  // Bei "Form beliebig" ist seine Form vorausgewaehlt
  [Fact]
  public void Erhalten_FormBeliebig_SeineFormVorausgewaehlt()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var vulpix = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 37);
    var alola = bestand.Katalog.FormenZuPokemon(vulpix.Guid).Single(f => f.Region == "Alola");
    bestand.Suche.Add(new SucheEintrag
    {
      Guid = Guid.NewGuid(),
      PokemonGuid = vulpix.Guid,
      Anzahl = 1
    });
    var (vm, navigation) = MitNavigation(bestand, "Kanto abzugeben:\n- #37 Vulpix - Alola\n");
    var treffer = Assert.Single(Assert.Single(vm.Abschnitte).Treffer);

    treffer.ErhaltenCommand.Execute(null);

    var seite = Assert.IsType<HabeNeuViewModel>(navigation.AktuelleSeite);
    Assert.Equal(alola.Guid, seite.Auswahl?.FormGuid);
  }
}
