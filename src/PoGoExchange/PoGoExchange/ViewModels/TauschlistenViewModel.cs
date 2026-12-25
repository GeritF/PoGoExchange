using PoGoExchange.Models;
using PoGoExchange.Services;
using System.Collections.Generic;
using System.Linq;

namespace PoGoExchange.ViewModels;

public sealed class TauschlistenViewModel : SeiteViewModel
{
  private readonly Navigation _navigation;
  private readonly Datenbestand? _bestand;

  public TauschlistenViewModel(
    Navigation navigation,
    Datenbestand? bestand,
    string meldungshinweis)
  {
    _navigation = navigation;
    _bestand = bestand;

    var sucheGesperrt = bestand != null && bestand.IstGesperrt(Dateinamen.Suche);
    var habeGesperrt = bestand != null && bestand.IstGesperrt(Dateinamen.Habe);
    var ueberGesperrt = bestand != null && bestand.IstGesperrt(Dateinamen.Ueber);
    var sucheBearbeitbar = bestand != null && !sucheGesperrt;
    var habeBearbeitbar = bestand != null && !habeGesperrt;
    var ueberBearbeitbar = bestand != null && !ueberGesperrt;

    var hinweis = meldungshinweis;
    if (ueberGesperrt)
    {
      hinweis = $"{Dateinamen.Ueber} enth\u00e4lt Fehler, \"Habe ich \u00fcber\" kann nicht " +
        "bearbeitet werden. " + hinweis;
    }

    if (habeGesperrt)
    {
      hinweis = $"{Dateinamen.Habe} enth\u00e4lt Fehler, \"Habe ich\" kann nicht bearbeitet " +
        "werden. " + hinweis;
    }

    if (sucheGesperrt)
    {
      hinweis = $"{Dateinamen.Suche} enth\u00e4lt Fehler, \"Suche ich\" kann nicht bearbeitet " +
        "werden. " + hinweis;
    }

    Meldungshinweis = hinweis;
    var regionen = bestand?.Katalog.RegionenInReihenfolge() ?? [];

    Suche = new ListenTabViewModel(
      true,
      (filter, region, mitErledigten) =>
        bestand == null
          ? []
          : ListenAnzeige.Suche(
            bestand.Katalog, bestand.Suche, bestand.Habe, mitErledigten, filter, region),
      sucheBearbeitbar ? SucheNeuOeffnen : null,
      sucheBearbeitbar ? SucheZeileOeffnen : null,
      sucheBearbeitbar ? MehrereOeffnen : null,
      regionen,
      habeBearbeitbar ? SucheErhalten : null,
      name: "Suche ich");

    Habe = new ListenTabViewModel(
      false,
      (filter, region, _) =>
        bestand == null
          ? []
          : ListenAnzeige.Habe(bestand.Katalog, bestand.Habe, filter, region),
      habeBearbeitbar ? HabeNeuOeffnen : null,
      habeBearbeitbar ? HabeZeileOeffnen : null,
      regionen: regionen,
      name: "Habe ich");

    Ueber = new ListenTabViewModel(
      false,
      (filter, region, _) =>
        bestand == null
          ? []
          : ListenAnzeige.Ueber(bestand.Katalog, bestand.Ueber, filter, region),
      ueberBearbeitbar ? UeberNeuOeffnen : null,
      ueberBearbeitbar ? UeberZeileOeffnen : null,
      regionen: regionen,
      name: "Habe ich ueber");
  }

  public override string Titel => "Tauschlisten";

  public string Meldungshinweis { get; }

  public bool HatMeldungen => Meldungshinweis != "";

  public ListenTabViewModel Suche { get; }
  public ListenTabViewModel Habe { get; }
  public ListenTabViewModel Ueber { get; }

  // --- Suche ich ---

  private void SucheNeuOeffnen()
  {
    _navigation.Oeffnen(new SucheNeuViewModel(_bestand!, SucheGespeichert, _navigation));
  }

  // Nach dem Anlegen: zurueck zur Liste; gab es die Zeile schon, wird sie geoeffnet
  private void SucheGespeichert(AnlegeErgebnis ergebnis)
  {
    _navigation.Zurueck();
    Suche.Aktualisieren();

    if (ergebnis.Vorher == null)
    {
      Suche.Rueckmeldung = ergebnis.Nachher.Erledigt > 0
        ? $"{ergebnis.Nachher.Erledigt} von {ergebnis.Nachher.Ziel} bereits erledigt"
        : "Gespeichert";
      return;
    }

    var text = $"Diese Zeile gab es bereits: {ergebnis.Vorher}, zusammen jetzt: {ergebnis.Nachher}";
    Suche.Rueckmeldung = text;
    _navigation.Oeffnen(
      new SuchZeileViewModel(_navigation, _bestand!, ergebnis.Eintrag, SucheGeaendert, text));
  }

  private void MehrereOeffnen()
  {
    _navigation.Oeffnen(new MehrereSuchenViewModel(_bestand!, MehrereGespeichert));
  }

  private void MehrereGespeichert(SammelErgebnis ergebnis)
  {
    _navigation.Zurueck();
    Suche.Aktualisieren();
    Suche.Rueckmeldung =
      $"Neue Zeilen: {ergebnis.NeueEintraege.Count}, " +
      $"\u00fcbersprungen: {ergebnis.Uebersprungen}, " +
      $"davon bereits erledigt: {ergebnis.SofortErledigt}";
  }

  private void SucheZeileOeffnen(AnzeigeZeile zeile)
  {
    if (zeile.Eintrag is not SucheEintrag eintrag)
    {
      return;
    }

    _navigation.Oeffnen(new SuchZeileViewModel(_navigation, _bestand!, eintrag, SucheGeaendert));
  }

  // Button "erhalten" in der Liste: wie auf der Zeilenseite, danach zurueck
  // zur Liste. Schreibt nur in "Habe ich", deshalb genuegt dort Schreibrecht.
  private void SucheErhalten(AnzeigeZeile zeile)
  {
    if (zeile.Eintrag is not SucheEintrag eintrag)
    {
      return;
    }

    _navigation.Oeffnen(HabeNeuViewModel.FuerErhalten(
      _bestand!, eintrag, _ => SucheErhaltenGespeichert(zeile, eintrag), _navigation));
  }

  private void SucheErhaltenGespeichert(AnzeigeZeile zeile, SucheEintrag eintrag)
  {
    _navigation.Zurueck();
    var schluessel = SuchZeilen.Schluessel(eintrag);
    var nachher = SuchZeilen.Bilden(_bestand!.Suche, _bestand.Habe)
      .FirstOrDefault(z => SuchZeilen.Schluessel(z.Muster) == schluessel);
    var fortschritt = nachher == null ? "" : $". Fortschritt: {nachher.Erledigt}/{nachher.Ziel}";
    SucheGeaendert($"Erhalten: #{zeile.DexNr} {zeile.Text}{fortschritt}");
  }

  // Auch "Habe ich" neu aufbauen: beim Erhalten kommt dort ein Exemplar hinzu
  private void SucheGeaendert(string rueckmeldung)
  {
    Suche.Aktualisieren();
    Habe.Aktualisieren();
    Suche.Rueckmeldung = rueckmeldung;
  }

  // --- Habe ich ---
  // Aenderungen in "Habe ich" veraendern auch die Zaehler in "Suche ich"

  private void HabeNeuOeffnen()
  {
    _navigation.Oeffnen(
      new HabeNeuViewModel(_bestand!, HabeGespeichert, navigation: _navigation));
  }

  private void HabeGespeichert(HabeAnlegeErgebnis ergebnis)
  {
    _navigation.Zurueck();
    Habe.Aktualisieren();
    Suche.Aktualisieren();
    Habe.Rueckmeldung = ergebnis.Vorher == null
      ? "Gespeichert"
      : $"Diese Zeile gab es bereits: {ergebnis.Vorher}x, jetzt {ergebnis.Nachher}x";
  }

  private void HabeZeileOeffnen(AnzeigeZeile zeile)
  {
    if (zeile.Eintrag is not HabeEintrag eintrag)
    {
      return;
    }

    _navigation.Oeffnen(new HabeZeileViewModel(_navigation, _bestand!, eintrag, HabeGeaendert));
  }

  private void HabeGeaendert(string rueckmeldung)
  {
    Habe.Aktualisieren();
    Suche.Aktualisieren();
    Habe.Rueckmeldung = rueckmeldung;
  }

  // --- Habe ich ueber ---

  private void UeberNeuOeffnen()
  {
    _navigation.Oeffnen(new UeberNeuViewModel(_bestand!, UeberGespeichert));
  }

  private void UeberGespeichert(UeberEintrag eintrag, bool neu)
  {
    _navigation.Zurueck();
    Ueber.Aktualisieren();
    Ueber.Rueckmeldung = neu ? "Gespeichert" : "Diesen Eintrag gibt es bereits";
  }

  private void UeberZeileOeffnen(AnzeigeZeile zeile)
  {
    if (zeile.Eintrag is not UeberEintrag eintrag)
    {
      return;
    }

    _navigation.Oeffnen(new UeberZeileViewModel(_navigation, _bestand!, eintrag, UeberGeaendert));
  }

  private void UeberGeaendert(string rueckmeldung)
  {
    Ueber.Aktualisieren();
    Ueber.Rueckmeldung = rueckmeldung;
  }
}
