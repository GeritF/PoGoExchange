using PoGoExchange.Models;
using PoGoExchange.Services;
using PoGoExchange.ViewModels;

namespace PoGoExchange.Tests;

public class ListenTabViewModelTests
{
  [Fact]
  public void ErledigteEinblenden_ErstNachRueckfrage_AusblendenSofort()
  {
    var aufrufe = new List<bool>();
    var tab = new ListenTabViewModel(true, (_, _, mitErledigten) =>
    {
      aufrufe.Add(mitErledigten);
      return [];
    });

    tab.ErledigtUmschaltenCommand.Execute(null);
    Assert.True(tab.RueckfrageSichtbar);
    Assert.False(tab.ErledigteAnzeigen);

    tab.RueckfrageJaCommand.Execute(null);
    Assert.False(tab.RueckfrageSichtbar);
    Assert.True(tab.ErledigteAnzeigen);
    Assert.Equal("Erledigte werden angezeigt", tab.ErledigtStatus);
    Assert.True(aufrufe.Last());

    tab.ErledigtUmschaltenCommand.Execute(null);
    Assert.False(tab.RueckfrageSichtbar);
    Assert.False(tab.ErledigteAnzeigen);
    Assert.False(aufrufe.Last());
  }

  [Fact]
  public void Suchtext_BautListeNeuAuf_MitUeberschriften()
  {
    var tab =
      new ListenTabViewModel(
        false,
        (filter, _, _) =>
          filter == ""
            ? []
            :
            [
              new(
                "Kanto",
                [
                  new AnzeigeZeile(
                    "Kanto",
                    4,
                    "Glumanda",
                    "",
                    false,
                    false
                  )
                ]
              )
            ]
      );

    Assert.True(tab.IstLeer);

    tab.Suchtext = "glu";

    Assert.False(tab.IstLeer);
    Assert.IsType<RegionKopf>(tab.Zeilen[0]);
    Assert.IsType<AnzeigeZeile>(tab.Zeilen[1]);
  }

  [Fact]
  public void AntippenEinerZeile_OeffnetSie_UndHebtAuswahlAuf()
  {
    AnzeigeZeile? geoeffnet = null;
    var zeile = new AnzeigeZeile("Kanto", 4, "Glumanda", "", false, false, new SucheEintrag());
    var tab = new ListenTabViewModel(
      false,
      (_, _, _) => [new("Kanto", [zeile])],
      oeffnen: z => geoeffnet = z);

    tab.Ausgewaehlt = zeile;

    Assert.Same(zeile, geoeffnet);
    Assert.Null(tab.Ausgewaehlt);
  }

  [Fact]
  public void Region_BautListeNeuAuf_ZusammenMitSuchtext()
  {
    var aufrufe = new List<(string Filter, string? Region)>();
    var tab = new ListenTabViewModel(
      false,
      (filter, region, _) =>
      {
        aufrufe.Add((filter, region));
        return [];
      },
      regionen: ["Kanto", "Galar"]);

    Assert.Equal("", aufrufe.Last().Filter);
    Assert.Null(aufrufe.Last().Region);

    tab.Suchtext = "zap";
    tab.RegionFilter.RegionIndex = 2;

    Assert.Equal("zap", aufrufe.Last().Filter);
    Assert.Equal("Galar", aufrufe.Last().Region);
  }

  private static AnzeigeZeile Zeile(bool fehlerhaft = false)
  {
    return new AnzeigeZeile("Kanto", 4, "Glumanda", "", false, fehlerhaft);
  }

  [Fact]
  public void OhneErhalten_KeinButton()
  {
    var tab = new ListenTabViewModel(false, (_, _, _) => []);

    Assert.False(tab.HatErhalten);
  }

  [Fact]
  public void Erhalten_RuftAktionMitZeileAuf()
  {
    var aufgerufen = new List<AnzeigeZeile>();
    var tab = new ListenTabViewModel(false, (_, _, _) => [], erhalten: aufgerufen.Add);
    var zeile = Zeile();

    tab.ErhaltenCommand.Execute(zeile);

    Assert.True(tab.HatErhalten);
    Assert.Same(zeile, Assert.Single(aufgerufen));
  }

  [Fact]
  public void Erhalten_FehlerhafteZeile_KeinAufruf()
  {
    var aufgerufen = new List<AnzeigeZeile>();
    var tab = new ListenTabViewModel(false, (_, _, _) => [], erhalten: aufgerufen.Add);

    tab.ErhaltenCommand.Execute(Zeile(fehlerhaft: true));

    Assert.Empty(aufgerufen);
  }
}
