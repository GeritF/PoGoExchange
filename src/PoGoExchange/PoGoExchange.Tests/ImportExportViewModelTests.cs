using PoGoExchange.Models;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

// Gemeinsame Sammlung mit anderen Tests, die AppActions veraendern,
// damit diese nicht parallel laufen
[Collection("Zwischenablage")]
public class ImportExportViewModelTests : IDisposable
{
  private readonly string _ordner =
    Path.Combine(Path.GetTempPath(), $"pogo_import_{Guid.NewGuid():N}");

  public void Dispose()
  {
    if (Directory.Exists(_ordner))
    {
      Directory.Delete(_ordner, recursive: true);
    }
  }

  // Bestand mit einer offenen Suche nach Glumanda Shiny
  private Datenbestand MitGlumandaSuche()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);
    var glumanda = bestand.Katalog.AllePokemon().Single(p => p.DexNr == 4);
    var form = bestand.Katalog.FormenZuPokemon(glumanda.Guid).First();
    bestand.Suche.Add(new SucheEintrag
    {
      Guid = Guid.NewGuid(), PokemonGuid = glumanda.Guid, FormGuid = form.Guid, Shiny = true
    });
    return bestand;
  }

  [Fact]
  public void EigeneListe_WirdBeimOeffnenErzeugt()
  {
    var vm = new ImportExportViewModel(new Navigation(), MitGlumandaSuche());

    Assert.Contains("#4 Glumanda - Shiny", vm.EigeneListe);
    Assert.False(vm.ListeLeer);
    Assert.False(vm.HatExportFehler);
  }

  [Fact]
  public void OhneEintraege_IstListeLeer()
  {
    var bestand = TestNutzdaten.Laden(_ordner, DateTime.UtcNow);

    var vm = new ImportExportViewModel(new Navigation(), bestand);

    Assert.Equal("", vm.EigeneListe);
    Assert.True(vm.ListeLeer);
  }

  [Fact]
  public async Task Kopieren_UebergibtEigeneListe()
  {
    var vorher = AppActions.InZwischenablageKopieren;
    string? kopiert = null;
    AppActions.InZwischenablageKopieren = text =>
    {
      kopiert = text;
      return Task.CompletedTask;
    };

    try
    {
      var vm = new ImportExportViewModel(new Navigation(), MitGlumandaSuche());

      await vm.KopierenCommand.ExecuteAsync(null);

      Assert.Equal(vm.EigeneListe, kopiert);
      Assert.Equal("In die Zwischenablage kopiert", vm.ExportRueckmeldung);
    }
    finally
    {
      AppActions.InZwischenablageKopieren = vorher;
    }
  }

  [Fact]
  public async Task Einfuegen_UebernimmtTextAusZwischenablage()
  {
    var vorher = AppActions.AusZwischenablageLesen;
    const string text = "Kanto fehlt:\n- #4 Glumanda\n";
    AppActions.AusZwischenablageLesen = () => Task.FromResult<string?>(text);

    try
    {
      var vm = new ImportExportViewModel(new Navigation(), MitGlumandaSuche());

      await vm.EinfuegenCommand.ExecuteAsync(null);

      Assert.Equal(text, vm.FremderText);
      Assert.False(vm.HatAbgleichMeldung);
    }
    finally
    {
      AppActions.AusZwischenablageLesen = vorher;
    }
  }

  [Fact]
  public void Abgleichen_OhneText_MeldetDas_UndBleibtAufDerSeite()
  {
    var navigation = new Navigation();
    var vm = new ImportExportViewModel(navigation, MitGlumandaSuche());
    navigation.Oeffnen(vm);

    vm.AbgleichenCommand.Execute(null);

    Assert.Contains("einf\u00fcgen", vm.AbgleichMeldung);
    Assert.Same(vm, navigation.AktuelleSeite);
  }

  [Fact]
  public void Abgleichen_OeffnetErgebnisseite()
  {
    var navigation = new Navigation();
    var vm = new ImportExportViewModel(navigation, MitGlumandaSuche());
    navigation.Oeffnen(vm);
    vm.FremderText = "Kanto abzugeben:\n- #4 Glumanda - Shiny\n";

    vm.AbgleichenCommand.Execute(null);

    var ergebnis = Assert.IsType<AbgleichErgebnisViewModel>(navigation.AktuelleSeite);
    var abschnitt = Assert.Single(ergebnis.Abschnitte);
    Assert.Equal("Er hat, was ich suche (1)", abschnitt.Titel);
  }

  [Fact]
  public void EigeneListe_MitKopfUndFusstext()
  {
    var bestand = MitGlumandaSuche();
    bestand.EinstellungenSpeichern(
      (EinstellungsSchluessel.TauschlisteKopftext, "Trainer: Gerit"),
      (EinstellungsSchluessel.TauschlisteFusstext, "Danke!"));

    var vm = new ImportExportViewModel(new Navigation(), bestand);

    Assert.StartsWith("Trainer: Gerit\n\n", vm.EigeneListe);
    Assert.EndsWith("\n\nDanke!\n", vm.EigeneListe);
  }

  [Fact]
  public void OhneTeilen_KeinButton()
  {
    var vorher = AppActions.Teilen;
    AppActions.Teilen = null;
    try
    {
      var vm = new ImportExportViewModel(new Navigation(), MitGlumandaSuche());

      Assert.False(vm.KannTeilen);
    }
    finally
    {
      AppActions.Teilen = vorher;
    }
  }

  [Fact]
  public async Task Teilen_UebergibtEigeneListeUndTitel()
  {
    var vorher = AppActions.Teilen;
    (string Text, string Titel)? geteilt = null;
    AppActions.Teilen = (text, titel) =>
    {
      geteilt = (text, titel);
      return Task.CompletedTask;
    };

    try
    {
      var vm = new ImportExportViewModel(new Navigation(), MitGlumandaSuche());

      await vm.TeilenCommand.ExecuteAsync(null);

      Assert.True(vm.KannTeilen);
      Assert.NotNull(geteilt);
      Assert.Equal(vm.EigeneListe, geteilt.Value.Text);
      Assert.Equal("Meine Tauschliste", geteilt.Value.Titel);
    }
    finally
    {
      AppActions.Teilen = vorher;
    }
  }
}
